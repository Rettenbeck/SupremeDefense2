using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Xml.Linq;
using SD2.Release;

internal static class Program
{
    private const string Engine="4.8.stable.mono.official.6b1d9928d", Runtime="10.0.16", Sdk="10.0.405";
    private static string Root=>Directory.GetCurrentDirectory();
    private static string Dotnet=>Environment.GetEnvironmentVariable("DOTNET_HOST_PATH")??"dotnet";
    private static readonly JsonSerializerOptions Json=new(){WriteIndented=true};
    private sealed record Result(int Exit,string Stdout,string Stderr);
    private static async Task<Result> Run(string exe,string[] args,string work,int timeout=300)
    {
        var info=new ProcessStartInfo(exe){WorkingDirectory=work,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
        foreach(var arg in args)info.ArgumentList.Add(arg);
        // Keep Godot paths and SDK configuration explicit, never forward credentials as arguments.
        using var p=Process.Start(info)??throw new InvalidOperationException("process start failed");
        var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
        using var cts=new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
        try{await p.WaitForExitAsync(cts.Token);}catch(OperationCanceledException){if(!p.HasExited)p.Kill(true);await p.WaitForExitAsync();throw new TimeoutException(exe);}
        return new(p.ExitCode,await stdout.WaitAsync(TimeSpan.FromSeconds(15)),await stderr.WaitAsync(TimeSpan.FromSeconds(15)));
    }
    private static string CheckedResult(Result r,string step,bool godot=false)
    {
        var text=r.Stdout+"\n"+r.Stderr;
        // Godot has returned 0 even after an export error. Check both exit and content.
        Archive.Check(r.Exit==0&&(!godot||!text.Contains("ERROR:",StringComparison.Ordinal)),step+" failed: "+text[^Math.Min(text.Length,3000)..]);
        return r.Stdout.Trim();
    }
    private static async Task<string> Git(params string[] args)=>CheckedResult(await Run("git",args,Root),"git");
    private static async Task<(string version,string commit)> CleanRepo()
    {
        Archive.Check(File.Exists(Path.Combine(Root,"VERSION"))&&Directory.Exists(Path.Combine(Root,"experiments")),"run from repository root");
        Archive.Check((await Git("status","--porcelain","--untracked-files=normal")).Length==0,"tracked/untracked worktree changes: commit or use a clean checkout before export");
        return (File.ReadAllText("VERSION").Trim(),await Git("rev-parse","HEAD"));
    }
    private static string NewOutput(string path)
    {
        path=Path.GetFullPath(path);Archive.Check(!Directory.Exists(path)&&!File.Exists(path),"output exists; use fresh directory");
        // Do not write into the Godot source project or root checkout except ignored artifacts/dist.
        string project=Path.Combine(Root,"experiments")+Path.DirectorySeparatorChar;
        Archive.Check(!path.StartsWith(project,StringComparison.OrdinalIgnoreCase),"output cannot be inside experiments");
        Directory.CreateDirectory(path);return path;
    }
    private static string Cache()
    {
        string? v=Environment.GetEnvironmentVariable("NUGET_PACKAGES");if(!string.IsNullOrWhiteSpace(v))return Path.GetFullPath(v);
        string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);return Path.Combine(home,".nuget","packages");
    }
    private static void Notice(string source,string dest){Archive.Check(File.Exists(source),"required notice missing: "+source);Directory.CreateDirectory(Path.GetDirectoryName(dest)!);File.Copy(source,dest);}
    private static void AddProjectNotices(string payload)
    {
        foreach(var f in new[]{"LICENSE","LICENSE-SCOPE.md"})
            Notice(Path.Combine(Root,f),Path.Combine(payload,"LICENSES","SD2",f));
    }
    private static void ProjectNoticeSelfTest(string root)
    {
        var payload=Path.Combine(root,"project-notices");
        AddProjectNotices(payload);
        foreach(var f in new[]{"LICENSE","LICENSE-SCOPE.md"})
            Archive.Check(Archive.FileDigest(Path.Combine(Root,f))==Archive.FileDigest(Path.Combine(payload,"LICENSES","SD2",f)),"project notice copy differs: "+f);
        Console.WriteLine("T09_PROJECT_NOTICE_PASS files=2");
    }
    private static void AddDotnetNotices(string payload,string rid)
    {
        string dotnet=Path.Combine(payload,"LICENSES","dotnet");
        var pack=Path.Combine(Cache(),"microsoft.netcore.app.runtime."+rid,Runtime);
        foreach(var f in new[]{"LICENSE.TXT","THIRD-PARTY-NOTICES.TXT"})Notice(Path.Combine(pack,f),Path.Combine(dotnet,f));
        File.WriteAllText(Path.Combine(dotnet,"ORIGIN.txt"),$"Microsoft.NETCore.App.Runtime.{rid} {Runtime}, exact upstream package notices.\nhttps://www.nuget.org/packages/Microsoft.NETCore.App.Runtime.{rid}/{Runtime}\n");
    }
    private static void AddNotices(string payload,string rid,bool client)
    {
        string godot=Path.Combine(payload,"LICENSES","Godot");
        foreach(var f in new[]{"LICENSE.txt","COPYRIGHT.txt","ORIGIN.md"})Notice(Path.Combine(Root,"licenses","Godot",f),Path.Combine(godot,f));
        AddProjectNotices(payload);
        AddDotnetNotices(payload,rid);
        if(client)
        {
            AddEcsNotices(payload);
            File.WriteAllText(Path.Combine(payload,"START-HERE.txt"),$"""
              Supreme Defense 2 {File.ReadAllText("VERSION").Trim()} - Simulation Client (03.1)
              Extract all files together. No Godot editor or .NET SDK needed; system graphics prerequisites apply.
              Windows: double-click SD2.Client.exe. Linux: ./SD2.Client.x86_64.
              Wheel zoom at cursor; right/middle mouse pan; left click selects an actual ECS ID.
              Pause freezes ticks; Overview fits the entire map; Restart creates a new local session.
              Auto LOD groups moving fixture entities when zoomed out; Individuals disables aggregation.
              Scenario completes at tick 600. No navigation, fighting, waves or building UI yet.
              Windows console smoke: .\SD2.Client.console.exe --headless --quit-after 600 -- --smoke
              Expected SD2_CLIENT_CHAIN_PASS, SD2_CLIENT_RENDER_PASS, SD2_CLIENT_SMOKE_PASS.
              Linux: ./SD2.Client.x86_64 --headless --quit-after 600 -- --smoke
              Tick hashes compare to SD2.Headless --client-chain. Manifest is integrity only, not a signature.
              Code Apache-2.0; licenses and third-party notices under LICENSES.
              """);
            return;
        }
        File.WriteAllText(Path.Combine(payload,"START-HERE.txt"),$"""
          Supreme Defense 2 – Rendering Lab (private technical test)
          Not the final game. Original SD2 program code is Apache-2.0; scope and license under LICENSES/SD2. No public release or Steam integration has been performed.
          All original game content is placeholder code-generated geometry; third-party notices under LICENSES.
          
          Target: {rid}. Godot .NET {Engine}; bundled .NET {Runtime}.
          Extract the entire ZIP into one directory. Do not start the executable inside the ZIP.
          Keep the .pck and data_T07.Rendering_* folder alongside the main executable.
          On Windows double-click SD2.RenderingLab.exe; do not install Godot or the .NET SDK for this self-contained export.
          A compatible Windows version, graphics driver and OS prerequisites are still needed.
          Console smoke (from PowerShell in extracted folder):
            .\SD2.RenderingLab.console.exe --headless --quit-after 600 -- --smoke
          Expected T07_GODOT_PASS and three GODOT_RENDER_PASS lines.
          Windows runtime/GUI of each new export must be validated on Windows, not inferred from a Linux cross-build.
          Linux verification: ./SD2.RenderingLab.x86_64 --headless --quit-after 600 -- --smoke
          1k/10k/50k agents, wheel zoom, right/middle mouse pan, left inspect, Overview fit map.
          No gameplay, no network, no mods, no Steam account required.
          release-manifest.json: version, Git commit, toolchain, file SHA-256. Integrity only, not a signature.
          """);
    }
    private static async Task Export(string rid,string godot,string outPath,bool client=false)
    {
        Archive.Check(rid is "win-x64" or "linux-x64","target");
        var (version,commit)=await CleanRepo();string outDir=NewOutput(outPath);
        godot=Path.GetFullPath(godot);Archive.Check(File.Exists(godot),"Godot executable missing");
        string sdk=CheckedResult(await Run(Dotnet,["--version"],Root),"dotnet version");
        Archive.Check(sdk==Sdk,"export SDK must be "+Sdk);
        string engine=CheckedResult(await Run(godot,["--version"],Root),"Godot version");
        Archive.Check(engine==Engine,"export requires pinned Godot .NET: "+Engine);
        string payload=Path.Combine(outDir,"payload");Directory.CreateDirectory(payload);
        string project=client?Path.Combine(Root,"src","SD2.Client"):Path.Combine(Root,"experiments","T07.Rendering");
        string name=client?"SD2.Client":"SD2.RenderingLab";
        string csproj=client?"SD2.Client.csproj":"T07.Rendering.csproj";
        async Task Step(string name,string executable,string[] args,bool engineLog=false)
        {
            var r=await Run(executable,args,Root);
            File.WriteAllText(Path.Combine(outDir,name+".log"),"STDOUT\n"+r.Stdout+"\nSTDERR\n"+r.Stderr);
            CheckedResult(r,name,engineLog);Console.WriteLine("BUILD_PASS "+name);
        }
        await Step("restore",Dotnet,["restore",Path.Combine(project,csproj),"-p:Configuration=ExportRelease","-p:SelfContained=true","-p:RuntimeIdentifier="+rid,"--locked-mode","-m:1","/nodeReuse:false"]);
        await Step("import",godot,["--headless","--path",project,"--editor","--import"],true);
        string exe=Path.Combine(payload,name+(rid=="win-x64"?".exe":".x86_64"));
        await Step("export",godot,["--headless","--path",project,"--export-release",rid=="win-x64"?"Windows x64":"Linux x64 verification",exe],true);
        AddNotices(payload,rid,client);
        Archive.ValidatePayload(payload,rid,Runtime,client);
        // Recheck no lock drift. Output location must be ignored or outside the checkout.
        Archive.Check((await Git("status","--porcelain","--untracked-files=normal")).Length==0,"export changed tracked/untracked source; inspect locks/output");
        string path=Path.Combine(outDir,$"SupremeDefense2-{(client?"Client":"RenderingLab")}-v{version}-{rid}.zip");
        var m=Archive.Pack(payload,path,new(1,client?"client":"rendering-lab",version,commit,rid,sdk,engine,Runtime,"private technical test; export+static validation only; platform runtime test separate",[]));
        Console.WriteLine($"T09_EXPORT_PASS target={rid} files={m.Files.Length} bytes={new FileInfo(path).Length} sha256={Archive.FileDigest(path)} archive={path}");
    }
    private static void AddEcsNotices(string payload)
    {
        string root=Path.Combine(Root,"third_party","ecs");
        foreach(var directory in Directory.GetDirectories(root).Order(StringComparer.Ordinal))
        {
            string key=Path.GetFileName(directory);
            using var origin=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,"ORIGIN.json")));
            var row=origin.RootElement;
            string id=row.GetProperty("id").GetString()!.ToLowerInvariant(),version=row.GetProperty("version").GetString()!;
            Archive.Check(key==id+"."+version,"ECS notice directory mismatch");
            string pkg=Path.Combine(Cache(),id,version,key+".nupkg");
            using(var f=File.OpenRead(pkg))
                Archive.Check(Convert.ToHexString(SHA512.HashData(f)).Equals(row.GetProperty("nupkg_sha512").GetString(),StringComparison.OrdinalIgnoreCase),
                    "ECS notice package digest mismatch "+key);
            foreach(var file in Directory.GetFiles(directory))
                Notice(file,Path.Combine(payload,"LICENSES","ECS",key,Path.GetFileName(file)));
        }
    }

    private static async Task Headless(string rid,string outPath)
    {
        Archive.Check(rid is "win-x64" or "linux-x64","unsupported headless target");
        var (version,commit)=await CleanRepo();string outDir=NewOutput(outPath);
        string sdk=CheckedResult(await Run(Dotnet,["--version"],Root),"dotnet version");
        Archive.Check(sdk==Sdk,"release SDK must be "+Sdk);
        string payload=Path.Combine(outDir,"payload");
        string project=Path.Combine(Root,"src","SD2.Headless","SD2.Headless.csproj");
        async Task Step(string name,string[] args)
        {
            var r=await Run(Dotnet,args,Root);
            File.WriteAllText(Path.Combine(outDir,name+".log"),"STDOUT\n"+r.Stdout+"\nSTDERR\n"+r.Stderr);
            CheckedResult(r,name);Console.WriteLine("BUILD_PASS "+name);
        }
        await Step("restore",["restore",project,"-p:RuntimeIdentifier="+rid,"-p:SelfContained=true","--locked-mode","-m:1","/nodeReuse:false"]);
        await Step("publish",["publish",project,"-c","Release","--no-restore","-p:RuntimeIdentifier="+rid,"-p:SelfContained=true",
            "-p:DebugType=None","-p:DebugSymbols=false","-o",payload,"-m:1","/nodeReuse:false"]);
        AddProjectNotices(payload);AddDotnetNotices(payload,rid);AddEcsNotices(payload);
        File.WriteAllText(Path.Combine(payload,"START-HERE.txt"),$"""
          Supreme Defense 2 {version} - Headless (03.1)
          Private technical build, not a playable game or the Rendering Lab.
          Platform {rid}, bundled .NET {Runtime}; no SDK or Godot required.
          Extract the entire ZIP into one directory. Keep all files together.
          Windows: double-click Run Demo.cmd (keeps the console open).
          PowerShell in extracted directory: .\SD2.Headless.exe --replay-demo
          Linux: chmod +x SD2.Headless if needed, then ./SD2.Headless --replay-demo
          Expected last program line: SD2_REPLAY_PASS with exit code 0.
          Integration reference: .\SD2.Headless.exe --client-chain (601 boundaries).
          Record full replay: .\SD2.Headless.exe --replay-demo replay.json
          Record from save: .\SD2.Headless.exe --replay-demo --from-save suffix.json
          Verify: .\SD2.Headless.exe --replay-check replay.json
          Extract rules: .\SD2.Headless.exe --replay-extract-rules replay.json extracted.json
          Full tick hash list: .\SD2.Headless.exe --replay-chain replay.json
          Save a demo fixture: .\SD2.Headless.exe --snapshot-demo save.json (new filename only).
          Check: .\SD2.Headless.exe --snapshot-check save.json
          Extract effective Rules: .\SD2.Headless.exe --snapshot-extract-rules save.json extracted.json
          Continue with empty batches: .\SD2.Headless.exe --snapshot-resume save.json 383
          Embedded defaults work without external files. Optional RulesExamples/patch-a.json and patch-b.json, SessionExamples/session-patch.json.
          Export: SD2.Headless.exe --rules-export rules.json (new filename only).
          Apply: SD2.Headless.exe --rules-export effective.json --base rules.json --patch RulesExamples/patch-a.json --patch RulesExamples/patch-b.json
          Run: SD2.Headless.exe --rules-run core:fixture_agent --base effective.json
          Optional: --session-demo, --rules-demo, --rules-schema rules.schema.json, --rules-check, --validate, --bench --json.
          Previous demos: --sim [--seed 99], --ecs and --demo [--seed 99].
          This ZIP is unsigned. Windows launch needs user verification; no sandbox or security guarantee.
          CODE LICENSE: Apache-2.0; scope and upstream notices in LICENSES.
          Manifest SHA-256 integrity is not a signature.
          """);
        if(rid=="win-x64")File.WriteAllText(Path.Combine(payload,"Run Demo.cmd"),
          "@echo off\r\nsetlocal\r\n\"%~dp0SD2.Headless.exe\" --replay-demo\r\nset \"result=%errorlevel%\"\r\necho Exit code: %result%\r\npause\r\nexit /b %result%\r\n");
        Archive.Check((await Git("status","--porcelain","--untracked-files=normal")).Length==0,"publish changed repo");
        string path=Path.Combine(outDir,$"SupremeDefense2-Headless-v{version}-{rid}.zip");
        var m=Archive.Pack(payload,path,new(1,"headless",version,commit,rid,sdk,"none",Runtime,"private replay foundation; static validation; runtime separately tested",[]));
        Console.WriteLine($"T09_HEADLESS_PASS target={rid} files={m.Files.Length} bytes={new FileInfo(path).Length} sha256={Archive.FileDigest(path)} archive={path}");
    }

    private static async Task Source(string tag,string output)
    {
        var (version,commit)=await CleanRepo();Archive.Check(tag=="v"+version&&await Git("rev-list","-n","1",tag)==commit,"tag must match clean checkout");
        string outDir=NewOutput(output),stage=Path.Combine(outDir,"stage"),clone=Path.Combine(stage,"SupremeDefense2");Directory.CreateDirectory(stage);
        CheckedResult(await Run("git",["clone","--no-local","--branch",tag,"--quiet",Root,clone],Root),"clone");
        CheckedResult(await Run("git",["remote","remove","origin"],clone),"remove origin");
        // ZIP stores files, not empty directories. A loose branch ref is necessary for Git discovery after extraction.
        CheckedResult(await Run("git",["checkout","-b","main"],clone),"create local branch");
        CheckedResult(await Run("git",["reflog","expire","--expire=now","--all"],clone),"expire reflog");
        Archive.Check(CheckedResult(await Run("git",["status","--porcelain"],clone),"clone status").Length==0,"source clone dirty");
        CheckedResult(await Run("git",["fsck","--full","--no-dangling"],clone),"git fsck");
        string zip=Path.Combine(outDir,$"SupremeDefense2-v{version}.zip");
        var m=Archive.Pack(stage,zip,new(1,"source",version,commit,"source","n/a","n/a","n/a","full Git source repository; code Apache-2.0 (see scope); no binaries",[]));
        Console.WriteLine($"T09_SOURCE_PASS files={m.Files.Length} bytes={new FileInfo(zip).Length} sha256={Archive.FileDigest(zip)} archive={zip}");
    }

    private sealed record PackageInfo(string Id,string Version,string NuGetContentHash,string ArchiveSha512,string LicenseType,string License,string ProjectUrl,string[] Lockfiles);
    private static void Audit(string path)
    {
        var packages=new Dictionary<(string,string),(string hash,SortedSet<string> files)>();
        foreach(var file in new[]{"experiments","src","tests"}.SelectMany(folder=>Directory.Exists(Path.Combine(Root,folder))?Directory.GetFiles(Path.Combine(Root,folder),"packages*.lock.json",SearchOption.AllDirectories):Array.Empty<string>())
            .Where(x=>!x.Split(Path.DirectorySeparatorChar).Any(y=>y is "obj" or "bin" or ".godot")))
        {
            using var j=JsonDocument.Parse(File.ReadAllText(file));
            foreach(var tfm in j.RootElement.GetProperty("dependencies").EnumerateObject())foreach(var package in tfm.Value.EnumerateObject())
            {
                if(!package.Value.TryGetProperty("resolved",out var resolved))continue;
                string v=resolved.GetString()!,h=package.Value.GetProperty("contentHash").GetString()!;
                var key=(package.Name,v);
                if(!packages.TryGetValue(key,out var row)){row=(h,new(StringComparer.Ordinal));packages[key]=row;}
                Archive.Check(row.hash==h,"lockfile hash conflict");row.files.Add(Path.GetRelativePath(Root,file).Replace('\\','/'));
            }
        }
        var rows=new List<PackageInfo>();
        foreach(var (key,value) in packages.OrderBy(x=>x.Key.Item1,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Key.Item2))
        {
            var (id,v)=key;string name=id.ToLowerInvariant(),dir=Path.Combine(Cache(),name,v);
            string pkg=Path.Combine(dir,name+"."+v+".nupkg");
            using var metadata=JsonDocument.Parse(File.ReadAllText(Path.Combine(dir,".nupkg.metadata")));
            Archive.Check(metadata.RootElement.GetProperty("contentHash").GetString()==value.hash,"NuGet contentHash mismatch "+id);
            string raw;using(var f=File.OpenRead(pkg))raw=Convert.ToBase64String(SHA512.HashData(f));
            Archive.Check(raw==File.ReadAllText(pkg+".sha512").Trim(),"cached archive byte hash mismatch "+id);
            using var nupkg=ZipFile.OpenRead(pkg);
            using var nuspec=nupkg.Entries.Single(e=>e.FullName.EndsWith(".nuspec",StringComparison.OrdinalIgnoreCase)).Open();
            var x=XDocument.Load(nuspec);var meta=x.Descendants().First(e=>e.Name.LocalName=="metadata");
            XElement? l=meta.Elements().FirstOrDefault(e=>e.Name.LocalName=="license");
            string? url=meta.Elements().FirstOrDefault(e=>e.Name.LocalName=="licenseUrl")?.Value;
            string project=meta.Elements().FirstOrDefault(e=>e.Name.LocalName=="projectUrl")?.Value??"";
            rows.Add(new(id,v,value.hash,raw,l?.Attribute("type")?.Value??"legacy-url-or-missing",l?.Value??url??"UNDECLARED",project,value.files.ToArray()));
        }
        File.WriteAllText(path,JsonSerializer.Serialize(new{schema=1,scope="NuGet locked-restore contentHash compared to cache metadata; actual archive SHA-512 compared to cache sidecar; signed-package raw vs content hashes may differ; not independent signature/security audit; license is publisher metadata, not legal clearance; runtime packs and SDK separately",packages=rows},Json));
        Console.WriteLine($"T09_AUDIT_PASS packages={rows.Count} report={path}");
    }

    private static async Task<int> Main(string[] args)
    {
        try
        {
            if(args is ["selftest",var root]){var output=NewOutput(root);Archive.SelfTest(output);ProjectNoticeSelfTest(output);}
            else if(args is ["verify",var path])
            {var m=Archive.Verify(path);Console.WriteLine($"T09_VERIFY_PASS kind={m.Kind} target={m.Target} files={m.Files.Length} sha256={Archive.FileDigest(path)}");}
            else if(args is ["export",var rid,var godot,var dir])await Export(rid,godot,dir);
            else if(args is ["client",var clientRid,var clientGodot,var clientDir])await Export(clientRid,clientGodot,clientDir,true);
            else if(args is ["headless",var target,var directory])await Headless(target,directory);
            else if(args is ["source",var tag,var dir2])await Source(tag,dir2);
            else if(args is ["audit",var report])Audit(Path.GetFullPath(report));
            else throw new ArgumentException("commands: selftest <new-dir> | verify <zip> | export <win-x64|linux-x64> <Godot-exe> <new-dir> | client <win-x64|linux-x64> <Godot-exe> <new-dir> | headless <win-x64|linux-x64> <new-dir> | source <version-tag> <new-dir> | audit <json-path>");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
