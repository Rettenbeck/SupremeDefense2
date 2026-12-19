using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Xml.Linq;
using SD2.Experiments.Testing;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            if(args.Length>0 && args[0]=="--child")
            {
                if(args[1]=="timeout"){await Task.Delay(60_000);return 0;}
                if(args[1]=="fail"){Console.WriteLine("EXAMPLE_PASS");return 9;}
                Console.WriteLine(args[1]=="missing"?"NO_MARKER":"EXAMPLE_PASS");return 0;
            }
            if(args.Length>0&&args[0]=="--model"){RenderTests.Run();return 0;}
            if(args.Length==2&&args[0]=="--benchmark"){CpuBench.Run(Path.GetFullPath(args[1]));return 0;}
            string root=Directory.GetCurrentDirectory(),suite="all",config="Release",output="",godot="";
            for(int i=0;i<args.Length;i+=2)
            {
                if(i+1==args.Length)throw new ArgumentException("Expected option and value");
                switch(args[i])
                {
                    case "--root":root=args[i+1];break;case "--suite":suite=args[i+1];break;case "--config":config=args[i+1];break;
                    case "--out":output=args[i+1];break;case "--godot":godot=Path.GetFullPath(args[i+1]);break;
                    default:throw new ArgumentException($"Unknown argument {args[i]}");
                }
            }
            root=Path.GetFullPath(root);
            if(!File.Exists(Path.Combine(root,"VERSION"))||!Directory.Exists(Path.Combine(root,"experiments")))throw new ArgumentException("Run from repository root or use --root");
            if(suite is not ("all" or "render")||config is not ("Debug" or "Release"))throw new ArgumentException("suite all/render; config Debug/Release");
            output=Path.GetFullPath(output.Length==0?Path.Combine(root,"artifacts","T08",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")):output);
            Directory.CreateDirectory(output);
            return await new Suite(root,output,config,godot).Run(suite);
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}

internal sealed record Outcome(string Name,string Status,double Seconds,int? ExitCode,string Log,string Detail);
internal sealed record ProcessResult(int ExitCode,bool TimedOut,string Stdout,string Stderr,double Seconds);
internal sealed class Suite(string root,string output,string config,string godot)
{
    private readonly List<Outcome> results=[];
    private string Dotnet=>Environment.GetEnvironmentVariable("DOTNET_HOST_PATH")??"dotnet";
    private string Self=>Assembly.GetExecutingAssembly().Location;
    private static string[] Lines(string s)=>s.Split('\n',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
    private static bool Exact(string s,string marker)=>Lines(s).Contains(marker,StringComparer.Ordinal);
    private static bool Prefix(string s,string marker)=>Lines(s).Any(x=>x.StartsWith(marker,StringComparison.Ordinal));
    private static bool IncludesHash(string s,string marker,string hash)=>Lines(s).Any(x=>x.StartsWith(marker,StringComparison.Ordinal)&&x.EndsWith(hash,StringComparison.Ordinal));
    private const string RuntimeHash="D3C61576D53F025E4CB8050B2691D999BF94B6DB93611A2278BF3CA9DF6E1CA3";
    private const string EcsHash="C992E8C0E7B19FC41054138A7C1EC141821D5F775247C0CFBB61ED9D186B6EDE";
    private const string T03Hash="ED7C6E6E3BDD2DFFE61466876B51AC22C7C8333527EBF5C8C347AF46A71426CD";
    private const string RulesHash="A9C48C65F4459949777790D5FA850D812F1DAAC259846D7F079E392BD86507B2";
    private const string NetHash="DB0DA153394F61899AF6E5677C68584293D458815E4ACD197BD3295687BEFE46";
    private async Task<ProcessResult> Execute(string exe,IEnumerable<string> args,int seconds=180)
    {
        var info=new ProcessStartInfo(exe){WorkingDirectory=root,RedirectStandardOutput=true,RedirectStandardError=true,UseShellExecute=false,CreateNoWindow=true};
        foreach(string arg in args)info.ArgumentList.Add(arg);
        using var p=new Process{StartInfo=info};
        long start=Stopwatch.GetTimestamp();p.Start();
        var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
        bool timed=false;
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        try{await p.WaitForExitAsync(cts.Token);}
        catch(OperationCanceledException)
        {
            timed=true;
            if(!p.HasExited){try{p.Kill(entireProcessTree:true);}catch(InvalidOperationException){}}
            await p.WaitForExitAsync();
        }
        // Timeout also covers descendants which keep pipes open after the parent exits.
        string o=await stdout.WaitAsync(TimeSpan.FromSeconds(10));
        string e=await stderr.WaitAsync(TimeSpan.FromSeconds(10));
        return new(p.ExitCode,timed,o,e,Stopwatch.GetElapsedTime(start).TotalSeconds);
    }
    private static string Validate(ProcessResult r,Func<string,bool> validator)
        =>r.TimedOut?"timeout":r.ExitCode!=0?$"exit code {r.ExitCode}":!validator(r.Stdout)?"expected marker/hash/fixture missing":"";
    private async Task<bool> Case(string name,string exe,string[] args,Func<string,bool> validator,int seconds=180,bool engineLog=false)
    {
        string log=Path.Combine(output,name+".log");long t=Stopwatch.GetTimestamp();
        try
        {
            var r=await Execute(exe,args,seconds);
            File.WriteAllText(log,"STDOUT\n"+r.Stdout+"\nSTDERR\n"+r.Stderr);
            string detail=Validate(r,validator);
            if(detail==""&&engineLog&&Lines(r.Stdout+"\n"+r.Stderr).Any(l=>l.StartsWith("ERROR:")||l.StartsWith("SCRIPT ERROR:")))detail="Godot error in log";
            results.Add(new(name,detail==""?"passed":"failed",r.Seconds,r.ExitCode,Path.GetFileName(log),detail));
            Console.WriteLine($"{results[^1].Status.ToUpperInvariant()} {name} ({r.Seconds:F2}s) {detail}");
            return detail=="";
        }
        catch(Exception e)
        {
            File.WriteAllText(log,e.ToString());results.Add(new(name,"failed",Stopwatch.GetElapsedTime(t).TotalSeconds,null,Path.GetFileName(log),e.Message));
            Console.WriteLine($"FAILED {name}: {e.Message}");return false;
        }
    }
    private void Skip(string name,string reason){results.Add(new(name,"skipped",0,null,"",reason));Console.WriteLine($"SKIPPED {name}: {reason}");}
    private async Task<bool> Build(string name,string project,string? overrideConfig=null)
    {
        string path=Path.Combine(root,"experiments",project+".csproj");
        bool restored=await Case(name+"-restore",Dotnet,["restore",path,"--locked-mode","-m:1","/nodeReuse:false"],_=>true,300);
        if(!restored){Skip(name+"-build","restore failed");return false;}
        return await Case(name+"-build",Dotnet,["build",path,"-c",overrideConfig??config,"--no-restore","-m:1","/nodeReuse:false"],_=>true,180);
    }
    private string Dll(string project)=>Path.Combine(root,"experiments",project,"bin",config,"net10.0",Path.GetFileName(project)+".dll");
    private Task<bool> DllCase(string name,string project,string[] args,Func<string,bool> validator,int seconds=180)
        =>Case(name,Dotnet,[Dll(project),..args],validator,seconds);
    private static bool Runtime(string s)=>Exact(s,"SD2_PROBE_HASH="+RuntimeHash)&&Exact(s,"SD2_ARCH_HASH="+RuntimeHash);
    private static JsonElement[] JsonRows(string s)=>Lines(s).Where(x=>x.StartsWith("{\"candidate\":",StringComparison.Ordinal)).Select(x=>{using var d=JsonDocument.Parse(x);return d.RootElement.Clone();}).ToArray();
    private async Task Previous()
    {
        if(await Build("T01-cli","T01.Runtime/ProbeCli/ProbeCli"))await DllCase("T01-runtime","T01.Runtime/ProbeCli",[],Runtime);
        else Skip("T01-runtime","build failed");
        bool ecs=await Build("T02-ecs","T02.Ecs/T02.Ecs");
        bool mod2=await Build("T02-mod","T02.Mod/T02.Mod");
        if(ecs)
        {
            await DllCase("T02-candidates","T02.Ecs",[],s=>
            {
                var j=JsonRows(s);return j.Length==4&&j.Select(x=>x.GetProperty("candidate").GetString()).Distinct().Count()==4&&
                    j.All(x=>x.GetProperty("hash").GetString()==EcsHash&&x.GetProperty("roundtrip").GetBoolean());
            });
            foreach(var candidate in new[]{"Arch","Friflo","Flecs.NET"})foreach(var order in new[]{"before","after"})
            {
                var name=$"T02-mod-{candidate}-{order}";
                if(!mod2){Skip(name,"mod build failed");continue;}
                bool expected=!(candidate=="Friflo"&&order=="after");
                await DllCase(name,"T02.Ecs",["--mod",candidate,order,Dll("T02.Mod")],s=>
                {
                    var j=JsonRows(s);return j.Length==1&&j[0].GetProperty("candidate").GetString()==candidate&&j[0].GetProperty("order").GetString()==order&&j[0].GetProperty("success").GetBoolean()==expected;
                });
            }
        }else Skip("T02-candidates-and-mods","ECS build failed");
        string t3=Path.Combine(output,"T03");
        if(await Build("T03","T03.Determinism/T03.Determinism"))
        {
            bool run=await DllCase("T03-determinism","T03.Determinism",[t3],s=>Prefix(s,"NUMERIC_PASS")&&Prefix(s,"COMMAND_PASS")&&IncludesHash(s,"SIM_PASS",T03Hash)&&IncludesHash(s,"REPLAY_PASS",T03Hash)&&Prefix(s,"DESYNC_PASS"));
            if(run)await DllCase("T03-replay","T03.Determinism",["--replay",Path.Combine(t3,"replay.json")],s=>Exact(s,"REPLAY_PASS ticks=600 hash="+T03Hash));else Skip("T03-replay","run failed");
        }else Skip("T03-determinism-and-replay","build failed");
        if(await Build("T04","T04.Navigation/T04.Navigation"))await DllCase("T04-navigation","T04.Navigation",[],s=>Exact(s,"NAVIGATION_PASS"));else Skip("T04-navigation","build failed");
        bool mod=await Build("T05-mod","T05.Mod/T05.Mod"), rules=await Build("T05-rules","T05.Rules/T05.Rules");
        string t5=Path.Combine(output,"T05");
        if(mod&&rules)
        {
            if(await DllCase("T05-rules-persistence","T05.Rules",[Dll("T05.Mod"),t5],s=>Exact(s,"T05_PASS")&&Prefix(s,"MOD_STATE_PASS")&&s.Contains(RulesHash,StringComparison.Ordinal)))
            {
                await DllCase("T05-replay","T05.Rules",["--verify",Dll("T05.Mod"),Path.Combine(t5,"replay.json")],s=>Prefix(s,"MOD_REPLAY_PASS"));
                var extract=Path.Combine(t5,"extracted.json");
                await DllCase("T05-extract","T05.Rules",["--extract",Path.Combine(t5,"replay.json"),extract],s=>Prefix(s,"EXTRACT_PASS")&&File.ReadAllBytes(extract).SequenceEqual(File.ReadAllBytes(Path.Combine(t5,"effective-rules.json"))));
            }else Skip("T05-replay-and-extract","run failed");
        }else Skip("T05-rules-persistence","build failed");
        string t6=Path.Combine(output,"T06");
        if(await Build("T06","T06.Network/T06.Network"))
        {
            if(await DllCase("T06-network","T06.Network",[t6],s=>Exact(s,"T06_PASS")&&IncludesHash(s,"RESUME_REPLAY_PASS",NetHash)&&Prefix(s,"DESYNC_DETECTED"),240))
                await DllCase("T06-replay","T06.Network",["--verify-replay",Path.Combine(t6,"network-replay.json")],s=>Exact(s,"NETWORK_REPLAY_PASS ticks=120 hash="+NetHash));
            else Skip("T06-replay","run failed");
        }else Skip("T06-network","build failed");
        await Godot("T01-godot","T01.Runtime/ProbeGodot","ProbeGodot",Runtime);
    }
    private async Task Godot(string name,string folder,string project,Func<string,bool> validator)
    {
        if(godot==""){Skip(name,"no --godot supplied; graphics/runtime not verified");return;}
        string path=Path.Combine(root,"experiments",folder);
        if(!await Build(name,folder+"/"+project,"Debug")){Skip(name,"build failed");return;}
        // Godot editor and project runtime use Debug assembly. CLI --config controls non-Godot projects only.
        if(!await Case(name+"-import",godot,["--headless","--path",path,"--editor","--import"],_=>true,engineLog:true))
        {Skip(name,"Godot import failed");return;}
        await Case(name,godot,["--headless","--path",path,"--quit-after","600","--","--smoke"],validator,engineLog:true);
    }
    private async Task SelfCheck()
    {
        long t=Stopwatch.GetTimestamp();string log="runner-selftest.log";
        try
        {
            foreach(var (mode,expected) in new[]{("ok",""),("fail","exit code 9"),("missing","expected marker/hash/fixture missing"),("timeout","timeout")})
            {
                var r=await Execute(Dotnet,[Self,"--child",mode],mode=="timeout"?1:20);
                var outcome=Validate(r,s=>Exact(s,"EXAMPLE_PASS"));
                RenderTests.Check(outcome==expected,$"selftest {mode}: {outcome} != {expected}");
                File.AppendAllText(Path.Combine(output,log),$"{mode}: expected '{expected}', got '{outcome}'\n");
            }
            results.Add(new("runner-selftest","passed",Stopwatch.GetElapsedTime(t).TotalSeconds,0,log,"expected nonzero/missing-marker/timeout correctly rejected"));
            Console.WriteLine("PASSED runner-selftest");
        }catch(Exception e){results.Add(new("runner-selftest","failed",Stopwatch.GetElapsedTime(t).TotalSeconds,null,log,e.Message));}
    }
    public async Task<int> Run(string suite)
    {
        await SelfCheck();
        if(suite=="all")await Previous();
        await Case("T07-model-tests",Dotnet,[Self,"--model"],s=>Exact(s,"T07_MODEL_PASS oracleCases=180 countVariants=3 distributionVariants=2"));
        await Godot("T07-godot","T07.Rendering","T07.Rendering",s=>Exact(s,"T07_GODOT_PASS")&&Lines(s).Count(x=>x.StartsWith("GODOT_RENDER_PASS"))==3&&
            IncludesHash(s,"GODOT_RENDER_PASS agents=1000 ","897D413BA6E9E101F9A69ABF988DECBDDCA324AA823DCBB5706D0A5E93529108")&&
            IncludesHash(s,"GODOT_RENDER_PASS agents=10000 ","C17344B8CA3DE6357D5C0AA10C08E22870DB08562E4C8C289396AB43C7F1904D")&&
            IncludesHash(s,"GODOT_RENDER_PASS agents=50000 ","11E987D2417505E9FE5579112139CD7AEB8E05C215065CC168EDA57FBD5E829D"));
        int failed=results.Count(x=>x.Status=="failed"),passed=results.Count(x=>x.Status=="passed"),skipped=results.Count(x=>x.Status=="skipped");
        File.WriteAllText(Path.Combine(output,"test-report.json"),JsonSerializer.Serialize(new{schema=1,version=File.ReadAllText(Path.Combine(root,"VERSION")).Trim(),
            config,godotConfig="Debug",suite,utc=DateTime.UtcNow,os=RuntimeInformation.OSDescription,runtime=RuntimeInformation.FrameworkDescription,passed,failed,skipped,results},new JsonSerializerOptions{WriteIndented=true}));
        var xml=new XElement("testsuite",new XAttribute("name","SD2 technical probes"),new XAttribute("tests",results.Count),new XAttribute("failures",failed),new XAttribute("skipped",skipped),
            results.Select(r=>new XElement("testcase",new XAttribute("name",r.Name),new XAttribute("classname","SD2.Probes"),new XAttribute("time",r.Seconds.ToString("F6",System.Globalization.CultureInfo.InvariantCulture)),
                r.Status=="failed"?new XElement("failure",r.Detail):r.Status=="skipped"?new XElement("skipped",r.Detail):null,new XElement("system-out",r.Log))));
        new XDocument(xml).Save(Path.Combine(output,"test-report.xml"));
        Console.WriteLine($"T08_SUITE_{(failed==0?"PASS":"FAIL")} passed={passed} failed={failed} skipped={skipped}");return failed==0?0:1;
    }
}
