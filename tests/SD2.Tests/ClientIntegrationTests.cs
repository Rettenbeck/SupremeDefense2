// SPDX-License-Identifier: Apache-2.0
using System.Numerics;
using SD2.Core.Identity;
using SD2.Core.Time;
using SD2.Presentation;
using SD2.Simulation;

namespace SD2.Tests;

public sealed class ClientIntegrationTests
{
    [Fact]
    public void LocalSessionVsDirectBatchesEveryBoundary()
    {
        using var session=new ClientScenarioSession();
        using var direct=ClientScenario.StartReference();
        Assert.Equal(direct.CurrentFrame.StateHash,session.Current.StateHash);
        Assert.Equal(1042,VisualFrame.Project(session.Previous,session.Current).Entities.Length);
        for(ulong t=1;t<=ClientScenario.LastTick;t++)
        {
            if(t==218){Assert.True(session.SetPaused(true));var held=session.Current;Assert.False(session.Advance());Assert.Same(held,session.Current);Assert.True(session.SetPaused(false));}
            var batch=ClientScenario.CommandAt(t) is {} command?new CommandBatch(new(t),[new(1,command)]):CommandBatch.Empty(new(t));
            var step=direct.Step(batch);
            Assert.True(session.Advance());
            Assert.Equal(t,session.Current.Tick.Value);
            Assert.Equal(step.Frame.StateHash,session.Current.StateHash);
            Assert.Equal(t-1,session.Previous.Tick.Value);
        }
        Assert.True(session.Complete);Assert.False(session.Advance());
        Assert.Equal(CommandError.InsufficientResources,session.LastReceipt!.Value.Error);
        Assert.Equal(1045,VisualFrame.Project(session.Previous,session.Current).Entities.Length);
    }

    [Fact]
    public void ProjectionUsesRealStableIdAndPositionAndSnapsNewEntities()
    {
        using var s=new ClientScenarioSession();
        for(int t=0;t<30;t++)Assert.True(s.Advance());
        var frame=VisualFrame.Project(s.Previous,s.Current);
        Assert.Equal(s.Current.Entities.Count(x=>x.Spec.Position.HasValue),frame.Entities.Length);
        foreach(var e in frame.Entities)
        {
            Assert.True(s.Current.TryInspect(e.Id,out var src));
            Assert.Equal((float)((double)src.Spec.Position!.Value.X.Raw/1_000_000),e.Current.X);
            Assert.Equal((float)((double)src.Spec.Position!.Value.Y.Raw/1_000_000),e.Current.Y);
        }
        var id=s.LastReceipt!.Value.Entity;
        Assert.True(frame.TryGet(id,out var born));Assert.Equal(born.Current,born.Previous);
        var moving=frame.Entities.ToArray().First(x=>x.Moving);
        Assert.NotEqual(moving.Previous,moving.Current);
        Assert.Equal(moving.Previous,moving.Position(0));
        Assert.Equal(moving.Current,moving.Position(1));
        var snap=VisualFrame.Project(s.Current,s.Current);
        Assert.True(snap.TryGet(moving.Id,out var snapped));
        Assert.Equal(snapped.Previous,snapped.Current);
        Assert.False(frame.TryGet(new EntityId(999999),out _));
    }

    [Fact]
    public void OverviewAndZoomAnchorAndResize()
    {
        var c=new StrategicCamera(new(900,600));
        Assert.True(c.View.Contains(Vector2.Zero));Assert.True(c.View.Contains(new(4096,4096)));
        var point=new Vector2(510,330);var world=c.ToWorld(point);
        c.ZoomAt(point,8);
        Assert.InRange(Vector2.Distance(world,c.ToWorld(point)),0,.002f);
        Assert.InRange(Vector2.Distance(point,c.ToScreen(world)),0,.002f);
        c.Pan(new(1e6f,1e6f));Assert.True(c.View.Left>=-.001f&&c.View.Top>=-.001f);
        c.Overview();c.ZoomAt(point,.001f);
        Assert.Equal(c.MinZoom,c.Zoom);
        c.Resize(new(640,920));Assert.True(c.View.Contains(Vector2.Zero));Assert.True(c.View.Contains(new(4096,4096)));
        c.ZoomAt(new(320,460),1e5f);Assert.Equal(StrategicCamera.MaxZoom,c.Zoom);
    }

    [Fact]
    public void LodAndPickCannotMutateState()
    {
        using var s=new ClientScenarioSession();
        Assert.True(s.Advance());
        var hash=s.Current.StateHash;
        var f=VisualFrame.Project(s.Previous,s.Current);
        var c=new StrategicCamera(new(900,600));var planner=new RenderPlanner();
        var overview=planner.Build(f,c.View,c.Zoom,.5f);
        Assert.True(overview.Aggregating);Assert.Equal(f.Entities.Length,overview.Visible);Assert.Equal(overview.Visible,overview.Represented);
        Assert.True(overview.Instances<overview.Visible);
        Assert.All(planner.Items.Where(x=>x.Aggregate),x=>Assert.True(x.Id.IsNone));
        Assert.Equal(18,planner.Items.Count(x=>x.Kind==EntityKind.Tower));
        var individuals=planner.Build(f,c.View,c.Zoom,.5f,true);
        Assert.Equal(overview.Visible,individuals.Instances);
        var item=f.Entities.ToArray().First(e=>e.Moving);
        Assert.Equal(item.Id,RenderPlanner.Pick(f,item.Position(.5f),0,.5f));
        c.ZoomAt(new(450,300),10);var near=planner.Build(f,c.View,c.Zoom,1);
        Assert.True(near.Visible<overview.Visible);
        Assert.Equal(f.Entities.ToArray().Count(x=>c.View.Contains(x.Current)),near.Visible);
        Assert.Equal(near.Visible,near.Represented);
        Assert.Equal(hash,s.Current.StateHash);
    }

    [Fact]
    public void TwoSessionsRestartWithoutSharingState()
    {
        using var a=new ClientScenarioSession();using var b=new ClientScenarioSession();
        string initial=b.Current.StateHash;
        Assert.Equal(initial,a.Current.StateHash);Assert.True(a.Advance());
        Assert.Equal(initial,b.Current.StateHash);
        Assert.NotEqual(initial,a.Current.StateHash);
        using var c=new ClientScenarioSession();Assert.Equal(initial,c.Current.StateHash);
    }
}
