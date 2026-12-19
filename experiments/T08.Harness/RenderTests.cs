using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using SD2.Experiments.Rendering;

namespace SD2.Experiments.Testing;
internal static class RenderTests
{
    internal static void Check(bool success,string message) { if(!success)throw new InvalidOperationException(message); }
    private static void Close(Vector2 a,Vector2 b,string msg)=>Check(Vector2.Distance(a,b)<0.002f,msg);
    public static void Run()
    {
        var c=new StrategicCamera(new(900,660));
        foreach(Vector2 p in new Vector2[]{Vector2.Zero,new(4096,0),new(0,4096),new(4096)})
        {
            var screen=c.ToScreen(p);Check(screen.X>=0&&screen.Y>=0&&screen.X<=c.Size.X&&screen.Y<=c.Size.Y,"map fit");
            Close(c.ToWorld(screen),p,"roundtrip");
        }
        c.Focus(new(2048),1);var cursor=new Vector2(300,220);var anchor=c.ToWorld(cursor);c.ZoomAt(cursor,1.25f);Close(c.ToWorld(cursor),anchor,"cursor zoom");
        c.Pan(new(1e6f));Check(c.View.Left>=-48.001f&&c.View.Top>=-48.001f,"left clamp");
        c.Pan(new(-1e6f));Check(c.View.Right<=4144.001f&&c.View.Bottom<=4144.001f,"right clamp");
        c.Overview();c.Resize(new(1920,1080));Check(c.Zoom==c.Fit&&c.View.Contains(new(4095)),"resize maintains fit");
        c.ZoomAt(c.Size/2,1e6f);Check(c.Zoom==StrategicCamera.MaxZoom,"zoom max");c.ZoomAt(c.Size/2,1e-6f);Check(c.Zoom==c.Fit,"zoom min");
        Console.WriteLine("CAMERA_PASS map corners, roundtrip, anchor, pan, resize, zoom bounds");
        var random=new Random(703);int oracleCases=0;
        foreach(var n in new[]{1000,10000,50000})
        foreach(bool crowded in new[]{false,true})
        {
            var w=new DemoWorld(n,42,crowded);var control=new DemoWorld(n,42,crowded);
            var f=new RenderSnapshot(n);var p=new RenderPlanner(n);
            for(int t=0;t<45;t++)
            {
                w.Step();control.Step();w.Publish(f);p.Index(f);
                if(t%3!=0)continue;
                float zoom=t%2==0?1.5f:0.6f;
                c.Focus(new(random.Next(4096),random.Next(4096)),zoom);
                float alpha=(float)random.NextDouble();
                var a=p.Build(c.View,c.Zoom,alpha,true);
                var actual=p.Items.ToArray().OrderBy(x=>x.Id).ToArray();
                var b=p.Build(c.View,c.Zoom,alpha,true,true);
                var expected=p.Items.ToArray().OrderBy(x=>x.Id).ToArray();
                Check(actual.SequenceEqual(expected)&&a.VisibleAgents==b.VisibleAgents,"culling oracle");oracleCases++;
                var independent=f.Agents.ToArray().Where(a=>c.View.Contains(a.Position(alpha))).Select(a=>a.Id).ToArray();
                Check(actual.Select(a=>a.Id).SequenceEqual(independent),"independent IDs");
                c.Overview();
                var agg=p.Build(c.View,c.Zoom,alpha);
                Check(agg.Detail==Detail.Aggregate&&agg.VisibleAgents==n&&p.Items.ToArray().Sum(x=>x.Represented)==n,"aggregate conservation");
                Check(p.Items.ToArray().All(x=>x.Id==0&&x.Represented>0),"aggregate is not real entity");
                var first=f.Agents[0];Check(p.Pick(first.Current,0,1)==1,"stable pick");
                // View may cut exactly at a chunk boundary; interpolation can cross chunk boundary.
                var v=new ViewRect(128,0,256,4096);
                var left=p.Build(v,1,0,true);var leftIds=p.Items.ToArray().OrderBy(x=>x.Id).ToArray();
                var right=p.Build(v,1,0,true,true);
                Check(left.VisibleAgents==right.VisibleAgents&&leftIds.SequenceEqual(p.Items.ToArray().OrderBy(x=>x.Id)),"chunk edge");oracleCases++;
            }
            Check(w.Hash()==control.Hash(),"presentation changed simulation");
            Check(f.Tick==45&&f.Count==n,"publication tick/count");
            var oldHash=w.Hash();w.Step();w.Publish(f);
            try {p.Build(c.View,c.Zoom,1);throw new Exception("stale index accepted");}
            catch(InvalidOperationException){}
            Check(oldHash!=w.Hash(),"step advances hash");
            Console.WriteLine($"RENDER_MODEL_PASS agents={n} crowded={crowded} ticks=45");
        }
        Console.WriteLine($"T07_MODEL_PASS oracleCases={oracleCases} countVariants=3 distributionVariants=2");
    }
}
internal static class CpuBench
{
    private const int Warm=90,Samples=300;
    private static double Ms(long t)=>Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    private static object Stats(double[] data)
    {
        var sorted=data.Order().ToArray();double P(double p)=>sorted[Math.Clamp((int)Math.Ceiling(p*sorted.Length)-1,0,sorted.Length-1)];
        return new{min=sorted[0],p50=P(.5),p95=P(.95),p99=P(.99),max=sorted[^1],mean=data.Average()};
    }
    public static void Run(string output)
    {
#if DEBUG
        Console.WriteLine("WARNING: Debug benchmark; do not compare with Release");
        const string config="Debug";
#else
        const string config="Release";
#endif
        Directory.CreateDirectory(output);
        var cases=new List<object>();
        using var csv=new StreamWriter(Path.Combine(output,"render-samples.csv"));
        csv.WriteLine("agents,distribution,view,method,sample,step_publish_index_ms,plan_ms,visible,instances,candidates,allocated_bytes");
        foreach(int n in new[]{1000,10000,50000})
        foreach(var variant in new[]{("uniform","overview","scan"),("uniform","overview","chunks"),("uniform","overview","aggregate"),("uniform","near","scan"),("uniform","near","chunks"),("crowded","near","chunks")})
        {
            var world=new DemoWorld(n,42,variant.Item1=="crowded");var control=new DemoWorld(n,42,variant.Item1=="crowded");
            var frame=new RenderSnapshot(n);var planner=new RenderPlanner(n);var camera=new StrategicCamera(new(900,660));
            if(variant.Item2=="near")camera.Focus(new(1500,1500),2);
            var step=new double[Samples];var plan=new double[Samples];long bytes=0;int vs=0,ins=0,cand=0;long sumV=0,sumI=0,sumC=0;
            var raw=new (double step,double plan,int vis,int inst,int can,long bytes)[Samples];
            for(int i=-Warm;i<Samples;i++)
            {
                long alloc=GC.GetAllocatedBytesForCurrentThread(), t=Stopwatch.GetTimestamp();
                world.Step();world.Publish(frame);planner.Index(frame);
                double st=Ms(t);t=Stopwatch.GetTimestamp();
                var r=planner.Build(camera.View,camera.Zoom,.5f,variant.Item3!="aggregate",variant.Item3=="scan");
                double pl=Ms(t);long a=GC.GetAllocatedBytesForCurrentThread()-alloc;
                if(i>=0)
                {
                    step[i]=st;plan[i]=pl;bytes+=a;vs=r.VisibleAgents;ins=r.Instances;cand=r.Candidates;
                    sumV+=vs;sumI+=ins;sumC+=cand;raw[i]=(st,pl,vs,ins,cand,a);
                }
            }
            for(int i=0;i<Warm+Samples;i++)control.Step();
            RenderTests.Check(world.Hash()==control.Hash(),"benchmark world hash");
            for(int i=0;i<Samples;i++){var r=raw[i];csv.WriteLine(FormattableString.Invariant($"{n},{variant.Item1},{variant.Item2},{variant.Item3},{i},{r.step:F6},{r.plan:F6},{r.vis},{r.inst},{r.can},{r.bytes}"));}
            var row=new{agents=n,distribution=variant.Item1,view=variant.Item2,method=variant.Item3,seed=42,warmup=Warm,samples=Samples,
                stepPublishIndexMs=Stats(step),planMs=Stats(plan),visibleMean=(double)sumV/Samples,instancesMean=(double)sumI/Samples,candidatesMean=(double)sumC/Samples,
                allocatedBytes=bytes,finalHash=world.Hash(),managedBytes=GC.GetTotalMemory(false),workingSetBytes=Process.GetCurrentProcess().WorkingSet64};
            cases.Add(row);Console.WriteLine(JsonSerializer.Serialize(row));
        }
        File.WriteAllText(Path.Combine(output,"render-benchmark.json"),JsonSerializer.Serialize(new{schema=1,configuration=config,os=RuntimeInformation.OSDescription,
            runtime=RuntimeInformation.FrameworkDescription,architecture=RuntimeInformation.ProcessArchitecture.ToString(),processors=Environment.ProcessorCount,
            gpuMeasured=false,viewport=new{width=900,height=660},scope="CPU only; synthetic integer step+snapshot+index and separate visibility/interpolation/LOD planning, no Godot submission",
            clock=Stopwatch.Frequency,cases},new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"T08_BENCH_PASS cases={cases.Count} samples={cases.Count*Samples}");
    }
}
