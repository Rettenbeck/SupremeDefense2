using System.Numerics;
using System.Security.Cryptography;
using System.Buffers.Binary;

namespace SD2.Experiments.Rendering;

public readonly record struct ViewRect(float Left, float Top, float Right, float Bottom)
{
    public bool Contains(Vector2 p) => p.X >= Left && p.Y >= Top && p.X < Right && p.Y < Bottom;
    public ViewRect Expand(float d) => new(Left-d, Top-d, Right+d, Bottom+d);
}
public sealed class StrategicCamera
{
    public Vector2 Size { get; private set; }
    public Vector2 Center { get; private set; } = new(DemoWorld.Extent/2);
    public float Zoom { get; private set; }
    public float Fit => Math.Min(Size.X, Size.Y) / (DemoWorld.Extent + 96);
    public const float MaxZoom = 6f;
    public ViewRect View
    {
        get { var half = Size / (2 * Zoom); return new(Center.X-half.X,Center.Y-half.Y,Center.X+half.X,Center.Y+half.Y); }
    }
    public StrategicCamera(Vector2 size) { Resize(size); Overview(); }
    public void Resize(Vector2 size)
    {
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X <= 0 || size.Y <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        bool wasFit = Zoom <= Fit + 0.00001f; Size=size; Zoom=wasFit ? Fit : Math.Clamp(Zoom,Fit,Math.Max(MaxZoom,Fit)); Clamp();
    }
    public void Overview() { Zoom=Fit; Center=new(DemoWorld.Extent/2); }
    public Vector2 ToWorld(Vector2 pixel) => Center+(pixel-Size/2)/Zoom;
    public Vector2 ToScreen(Vector2 world) => (world-Center)*Zoom+Size/2;
    public void ZoomAt(Vector2 pixel,float factor)
    {
        if (!float.IsFinite(factor) || factor <= 0) throw new ArgumentOutOfRangeException(nameof(factor));
        Vector2 anchor=ToWorld(pixel);
        Zoom=Math.Clamp(Zoom*factor,Fit,Math.Max(MaxZoom,Fit));
        Center=anchor-(pixel-Size/2)/Zoom; Clamp();
    }
    public void Pan(Vector2 pixelDelta) { Center-=pixelDelta/Zoom; Clamp(); }
    public void Focus(Vector2 world,float zoom) { Center=world; Zoom=Math.Clamp(zoom,Fit,Math.Max(MaxZoom,Fit)); Clamp(); }
    private void Clamp()
    {
        Vector2 half=Size/(2*Zoom);
        Center=new(ClampAxis(Center.X,half.X),ClampAxis(Center.Y,half.Y));
    }
    private static float ClampAxis(float value,float half)
        => half >= (DemoWorld.Extent+96)/2f ? DemoWorld.Extent/2f : Math.Clamp(value,half-48,DemoWorld.Extent+48-half);
}

// Synthetic deterministic workload, NOT the production ECS or navigation system.
// Only the demo world mutates these integer positions; presentation never writes to the world.
public sealed class DemoWorld
{
    public const int Extent=4096, Scale=16, MaxAgents=50_000, TickRate=30, MaxStep=4;
    private readonly Agent[] agents;
    public int Count => agents.Length;
    public int Tick { get; private set; }
    public readonly uint Seed;
    private struct Agent { public int X,Y,PreviousX,Direction,Speed,Min,Max,Kind; }
    public DemoWorld(int count,uint seed=42,bool crowded=false)
    {
        if (count < 1 || count > MaxAgents) throw new ArgumentOutOfRangeException(nameof(count));
        Seed=seed; agents=new Agent[count]; uint rng=seed==0?1:seed;
        uint Next() { rng^=rng<<13; rng^=rng>>17; rng^=rng<<5; return rng; }
        for(int i=0;i<count;i++)
        {
            int sector=crowded?5:i%16, sx=(sector%4)*1024, sy=(sector/4)*1024;
            int lane=(int)(Next()%4), min=(sx+96)*Scale, max=(sx+928)*Scale;
            int x=min+(int)(Next()%(uint)(max-min));
            int y=(sy+236+lane*174+(int)(Next()%49)-24)*Scale;
            agents[i]=new(){X=x,PreviousX=x,Y=y,Min=min,Max=max,Direction=(Next()&1)==0?1:-1,Speed=(1+(int)(Next()%MaxStep))*Scale,Kind=(int)(Next()%3)};
        }
    }
    public void Step()
    {
        for(int i=0;i<agents.Length;i++)
        {
            ref Agent a=ref agents[i]; a.PreviousX=a.X; a.X+=a.Direction*a.Speed;
            if(a.X>a.Max) { a.X=2*a.Max-a.X; a.Direction=-1; }
            if(a.X<a.Min) { a.X=2*a.Min-a.X; a.Direction=1; }
        }
        Tick++;
    }
    public void Publish(RenderSnapshot outFrame)
    {
        if(outFrame.Count!=Count) throw new ArgumentException("Snapshot size");
        for(int i=0;i<Count;i++)
        {
            ref Agent a=ref agents[i];
            outFrame.Set(i,new(i+1,new((float)a.PreviousX/Scale,(float)a.Y/Scale),new((float)a.X/Scale,(float)a.Y/Scale),a.Kind));
        }
        outFrame.Finish(Tick);
    }
    public string Hash()
    {
        byte[] bytes=new byte[12+Count*28]; int at=0;
        void Write(int n) { BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(at,4),n);at+=4; }
        Write(Tick); Write(unchecked((int)Seed)); Write(Count);
        foreach(var a in agents) { Write(a.X);Write(a.Y);Write(a.Direction);Write(a.Speed);Write(a.Min);Write(a.Max);Write(a.Kind); }
        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}

public readonly record struct AgentView(int Id, Vector2 Previous,Vector2 Current,int Kind)
{
    public Vector2 Position(float alpha) => Vector2.Lerp(Previous,Current,Math.Clamp(alpha,0,1));
}
// Owned by publisher; synchronous handoff and read-only public access. Not safe for concurrent publication.
public sealed class RenderSnapshot(int count)
{
    private readonly AgentView[] values=new AgentView[count];
    public int Count=>values.Length;
    public int Tick{get;private set;}
    public ReadOnlySpan<AgentView> Agents=>values;
    internal void Set(int i,AgentView value)=>values[i]=value;
    internal void Finish(int tick)=>Tick=tick;
}
public enum Detail { Tactical, Symbols, Aggregate }
public readonly record struct RenderItem(Vector2 Position,float Size,int Kind,int Id,int Represented);
public readonly record struct PlanResult(Detail Detail,int VisibleAgents,int Instances,int Candidates);
public sealed class RenderPlanner
{
    public const int Chunk=128, Grid=DemoWorld.Extent/Chunk;
    private readonly int[] head=new int[Grid*Grid], next;
    private readonly RenderItem[] items;
    private RenderSnapshot? snapshot;
    private int indexedTick=-1;
    public ReadOnlySpan<RenderItem> Items=>items.AsSpan(0,Result.Instances);
    public PlanResult Result{get;private set;}
    public RenderPlanner(int capacity){next=new int[capacity];items=new RenderItem[capacity];}
    public void Index(RenderSnapshot frame)
    {
        if(frame.Count!=next.Length)throw new ArgumentException("Capacity");
        Array.Fill(head,-1);snapshot=frame;indexedTick=frame.Tick;
        for(int i=frame.Count-1;i>=0;i--)
        {
            var p=frame.Agents[i].Current;
            int key=Cell(p.Y)*Grid+Cell(p.X);
            next[i]=head[key];head[key]=i;
        }
    }
    private static int Cell(float p)=>Math.Clamp((int)MathF.Floor(p/Chunk),0,Grid-1);
    public PlanResult Build(ViewRect view,float zoom,float alpha,bool forceIndividuals=false,bool scanAll=false)
    {
        if(snapshot is null||snapshot.Tick!=indexedTick)throw new InvalidOperationException("Reindex after publication");
        alpha=Math.Clamp(alpha,0,1);
        bool wholeMap=view.Left<=0&&view.Top<=0&&view.Right>=DemoWorld.Extent&&view.Bottom>=DemoWorld.Extent;
        Detail detail=forceIndividuals ? (zoom>=0.65f?Detail.Tactical:Detail.Symbols)
            : wholeMap||zoom<0.24f?Detail.Aggregate:zoom>=0.65f?Detail.Tactical:Detail.Symbols;
        // Exact inclusion uses interpolated centers in half-open view; candidate cells include maximum tick movement.
        ViewRect search=view.Expand(DemoWorld.MaxStep);
        int x0=Cell(search.Left),x1=Cell(search.Right),y0=Cell(search.Top),y1=Cell(search.Bottom);
        int candidates=0,visible=0,used=0;
        var agents=snapshot.Agents;
        if(scanAll)
        {
            if(detail==Detail.Aggregate)throw new ArgumentException("Oracle scan compares individual visibility only");
            foreach(var a in agents)
            {
                candidates++;var p=a.Position(alpha);if(!view.Contains(p))continue;
                visible++;items[used++]=Individual(a,p,zoom,detail);
            }
        }
        else
        for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
        {
            int n=0;Vector2 sum=default;
            for(int i=head[y*Grid+x];i>=0;i=next[i])
            {
                candidates++;var a=agents[i];var p=a.Position(alpha);
                if(!view.Contains(p))continue;
                visible++;
                if(detail==Detail.Aggregate){n++;sum+=p;}
                else items[used++]=Individual(a,p,zoom,detail);
            }
            if(n>0)items[used++]=new(sum/n,Math.Clamp(3.5f+MathF.Sqrt(n)*0.7f,4,15)/zoom,3,0,n);
        }
        return Result=new(detail,visible,used,candidates);
    }
    private static RenderItem Individual(AgentView a,Vector2 p,float zoom,Detail detail)
        =>new(p,detail==Detail.Tactical?8+2*a.Kind:Math.Max(8,2.1f/zoom),a.Kind,a.Id,1);

    // Independent of LOD: selects real stable IDs, with explicit nearest/tie rule.
    public int Pick(Vector2 point,float radius,float alpha)
    {
        if(snapshot is null||snapshot.Tick!=indexedTick)throw new InvalidOperationException("Reindex before pick");
        float best=radius*radius;int id=0;
        foreach(var a in snapshot.Agents)
        {
            float d=Vector2.DistanceSquared(point,a.Position(alpha));
            if(d<best||(d==best&&(id==0||a.Id<id))){best=d;id=a.Id;}
        }
        return id;
    }
}
