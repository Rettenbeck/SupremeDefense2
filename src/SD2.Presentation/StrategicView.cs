// SPDX-License-Identifier: Apache-2.0
using System.Numerics;
using SD2.Core.Identity;
using SD2.Core.Numerics;
using SD2.Simulation;

namespace SD2.Presentation;

public readonly record struct ViewRect(float Left,float Top,float Right,float Bottom)
{
    public bool Contains(Vector2 p)=>p.X>=Left&&p.X<=Right&&p.Y>=Top&&p.Y<=Bottom;
}

/// <summary>All values are presentation-only. World coordinates are not changed.</summary>
public sealed class StrategicCamera
{
    public const float MaxZoom=5f;
    private Vector2 viewport;
    public Vector2 Center {get;private set;}
    public float Zoom {get;private set;}
    public float MinZoom=>MathF.Min(viewport.X,viewport.Y)/ClientScenario.Extent;
    public ViewRect View
    {
        get {var a=ToWorld(Vector2.Zero);var b=ToWorld(viewport);return new(a.X,a.Y,b.X,b.Y);}
    }
    public StrategicCamera(Vector2 size){Validate(size);viewport=size;Overview();}
    private static void Validate(Vector2 size)
    {if(!float.IsFinite(size.X)||!float.IsFinite(size.Y)||size.X<=0||size.Y<=0||size.X>20000||size.Y>20000)throw new ArgumentOutOfRangeException(nameof(size));}
    public void Resize(Vector2 size)
    {
        Validate(size);bool overview=Zoom<=MinZoom+1e-6f;viewport=size;
        if(overview)Overview();else {Zoom=Math.Clamp(Zoom,MinZoom,MathF.Max(MaxZoom,MinZoom));Clamp();}
    }
    public void Overview(){Zoom=MinZoom;Center=new(ClientScenario.Extent/2f);}
    public Vector2 ToScreen(Vector2 world)=>(world-Center)*Zoom+viewport/2;
    public Vector2 ToWorld(Vector2 screen)=>(screen-viewport/2)/Zoom+Center;
    public void ZoomAt(Vector2 screen,float factor)
    {
        if(!float.IsFinite(factor)||factor<=0)throw new ArgumentOutOfRangeException(nameof(factor));
        var world=ToWorld(screen);
        Zoom=Math.Clamp(Zoom*factor,MinZoom,MathF.Max(MaxZoom,MinZoom));
        Center=world-(screen-viewport/2)/Zoom;
        Clamp();
    }
    public void Pan(Vector2 screenDelta){Center-=screenDelta/Zoom;Clamp();}
    private void Clamp()
    {
        float e=ClientScenario.Extent;
        Vector2 half=viewport/(2*Zoom);
        Center=new(half.X>=e/2?e/2:Math.Clamp(Center.X,half.X,e-half.X),
                   half.Y>=e/2?e/2:Math.Clamp(Center.Y,half.Y,e-half.Y));
    }
}

public readonly record struct VisualEntity(EntityId Id, EntityKind Kind, Vector2 Previous, Vector2 Current, bool Moving)
{
    public Vector2 Position(float alpha)=>Vector2.Lerp(Previous,Current,Math.Clamp(alpha,0,1));
}
public sealed class VisualFrame
{
    private readonly VisualEntity[] rows;
    public ulong Tick {get;}
    public ReadOnlySpan<VisualEntity> Entities=>rows;
    private VisualFrame(ulong tick,VisualEntity[] rows){Tick=tick;this.rows=rows;}
    private static Vector2 Convert(Vec2 p)=>new((float)((double)p.X.Raw/Fixed6.Scale),(float)((double)p.Y.Raw/Fixed6.Scale));
    public static VisualFrame Project(SimulationFrame previous,SimulationFrame current)
    {
        // Only actual positioned entities. Adjacent committed frames, stable ID
        // and same definition; absent/new entity snaps, never interpolates from origin.
        bool adjacent=previous.Tick.Value<ulong.MaxValue&&previous.Tick.Value+1==current.Tick.Value;
        var list=new List<VisualEntity>();
        foreach(var row in current.Entities)
        {
            if(row.Spec.Position is not {} p)continue;
            var now=Convert(p);var old=now;
            if(adjacent&&previous.TryInspect(row.Id,out var prior)&&prior.Spec.Definition==row.Spec.Definition&&prior.Spec.Position is {} q)
                old=Convert(q);
            list.Add(new(row.Id,row.Spec.Kind,old,now,row.Spec.Motion is not null));
        }
        return new(current.Tick.Value,list.ToArray());
    }
    public bool TryGet(EntityId id,out VisualEntity entity)
    {
        int lo=0,hi=rows.Length-1;
        while(lo<=hi){int m=lo+(hi-lo)/2;int c=rows[m].Id.CompareTo(id);if(c==0){entity=rows[m];return true;}if(c<0)lo=m+1;else hi=m-1;}
        entity=default;return false;
    }
}
public readonly record struct DrawItem(EntityId Id, Vector2 Position,float Size,EntityKind Kind,int Count,bool Aggregate);
public readonly record struct RenderStatistics(int Visible,int Instances,int Represented,bool Aggregating);
/// <summary>Center-based culling, aggregate only moving generic entities.
/// Aggregate IDs are None and never substitute for genuine selection IDs.</summary>
public sealed class RenderPlanner
{
    public const float AggregateThreshold=.36f;
    private readonly List<DrawItem> items=[];
    private readonly Dictionary<(int X,int Y), (Vector2 Sum,int Count)> groups=[];
    public IReadOnlyList<DrawItem> Items=>items;
    public RenderStatistics Build(VisualFrame frame,ViewRect view,float zoom,float alpha,bool forceIndividuals=false)
    {
        items.Clear();groups.Clear();int visible=0;bool aggregate=!forceIndividuals&&zoom<AggregateThreshold;
        foreach(var row in frame.Entities)
        {
            var p=row.Position(alpha);
            if(!view.Contains(p))continue;
            visible++;
            if(aggregate&&row.Moving&&row.Kind==EntityKind.Generic)
            {
                var cell=((int)MathF.Floor(p.X/128),(int)MathF.Floor(p.Y/128));
                groups.TryGetValue(cell,out var g);groups[cell]=(g.Sum+p,g.Count+1);
            }
            else
            {
                float size=row.Kind==EntityKind.Tower?30:12;
                size=MathF.Max(size,(row.Kind==EntityKind.Tower?7:4)/zoom);
                items.Add(new(row.Id,p,size,row.Kind,1,false));
            }
        }
        foreach(var g in groups.OrderBy(p=>p.Key.Y).ThenBy(p=>p.Key.X).Select(p=>p.Value))
            items.Add(new(EntityId.None,g.Sum/g.Count,Math.Clamp(5+MathF.Sqrt(g.Count)*2,7,18)/zoom,EntityKind.Generic,g.Count,true));
        return new(visible,items.Count,items.Sum(x=>x.Count),aggregate);
    }
    public static EntityId Pick(VisualFrame frame,Vector2 point,float radius,float alpha)
    {
        float best=radius*radius;var id=EntityId.None;
        foreach(var row in frame.Entities)
        {
            float d=Vector2.DistanceSquared(point,row.Position(alpha));
            if(d<best||(d==best&&(id.IsNone||row.Id<id))){best=d;id=row.Id;}
        }
        return id;
    }
}
