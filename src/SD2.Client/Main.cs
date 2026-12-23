// SPDX-License-Identifier: Apache-2.0
using Godot;
using SD2.Core.Identity;
using SD2.Presentation;
using SD2.Simulation;
using System.Diagnostics;
using System.Globalization;
using N = System.Numerics.Vector2;

namespace SD2.Client;

public partial class Main : Control
{
    private static Color C(string value)=>new(value);
    private static readonly Color Ink=C("e3eaf0"), Muted=C("92a6b0"), Teal=C("70dfce"), Copper=C("f5b269");
    private Control map=null!;
    private Node2D terrain=null!;
    private BatchLayer towers=null!, agents=null!;
    private SelectionRing marker=null!;
    private Label tickLabel=null!, modeLabel=null!, detail=null!, selectedText=null!, stateText=null!, walletText=null!, receiptText=null!;
    private Button pauseButton=null!;
    private ProgressBar progress=null!;
    private StrategicCamera camera=null!;
    private RenderPlanner planner=new();
    private ClientScenarioSession? scenario;
    private VisualFrame frame=null!;
    private RenderStatistics stats;
    private EntityId selected;
    private bool dragging, forceIndividuals, smoke, liveSmoke, failed, snapUntilAdvance;
    private BoundaryChain? liveChain;
    private int liveFrames;
    private double refresh, stepMs, drawMs;
    private float alpha=1;
    private static Vector2 G(N v)=>new(v.X,v.Y);
    private static N V(Vector2 v)=>new(v.X,v.Y);

    public override void _Ready()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        smoke=OS.GetCmdlineUserArgs().Contains("--smoke");
        liveSmoke=!smoke&&OS.GetCmdlineUserArgs().Contains("--live-smoke");
        var shell=new VBoxContainer();shell.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        shell.AddThemeConstantOverride("separation",0);AddChild(shell);
        shell.AddChild(TopBar());
        var body=new HBoxContainer{SizeFlagsVertical=SizeFlags.ExpandFill};
        body.AddThemeConstantOverride("separation",0);shell.AddChild(body);
        map=new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,ClipContents=true,MouseFilter=MouseFilterEnum.Stop};
        body.AddChild(map);
        map.Draw+=()=>map.DrawRect(new Rect2(Vector2.Zero,map.Size),C("0a141b"));
        terrain=new MapArtwork();map.AddChild(terrain);
        towers=new BatchLayer(false);terrain.AddChild(towers.Node);
        agents=new BatchLayer(true);terrain.AddChild(agents.Node);
        marker=new SelectionRing();terrain.AddChild(marker);
        camera=new(new(900,620));
        map.Resized+=()=>{if(map.Size.X>0&&map.Size.Y>0){camera.Resize(V(map.Size));map.QueueRedraw();}};
        map.GuiInput+=OnMapInput;
        body.AddChild(Sidebar());
        var bottom=new PanelContainer();bottom.AddThemeStyleboxOverride("panel",Panel("12212b",10));shell.AddChild(bottom);
        bottom.AddChild(Text("Wheel  Zoom at cursor    •    RMB / MMB  Pan    •    LMB  Select    •    Overview  Fit entire board",13,Muted));
        Reset();
        if(smoke)CallDeferred(MethodName.RunSmoke);
        if(liveSmoke){liveChain=new BoundaryChain(Console.Out);liveChain.Add(scenario!.Current);}
    }
    private Control TopBar()
    {
        var panel=new PanelContainer();panel.AddThemeStyleboxOverride("panel",Panel("152631",14));
        var row=new HBoxContainer();row.AddThemeConstantOverride("separation",12);panel.AddChild(row);
        var brand=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};brand.AddChild(Text("SUPREME DEFENSE 2",23,Ink));
        brand.AddChild(Text("Simulation client   /   v0.3.0",13,Teal));row.AddChild(brand);
        modeLabel=Text("STRATEGIC",15,Teal);row.AddChild(modeLabel);
        var mode=new OptionButton{CustomMinimumSize=new(128,36)};mode.AddItem("Auto LOD");mode.AddItem("Individuals");
        mode.ItemSelected+=i=>forceIndividuals=i==1;row.AddChild(mode);
        pauseButton=ActionButton("Pause",TogglePause);row.AddChild(pauseButton);
        row.AddChild(ActionButton("Overview",()=>camera.Overview()));
        var restart=ActionButton("Restart",Reset);restart.Disabled=liveSmoke;row.AddChild(restart);
        return panel;
    }
    private Control Sidebar()
    {
        var panel=new PanelContainer{CustomMinimumSize=new(278,0)};
        panel.AddThemeStyleboxOverride("panel",Panel("101f29",16));
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=SizeFlags.ExpandFill};panel.AddChild(scroll);
        var col=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};col.AddThemeConstantOverride("separation",10);scroll.AddChild(col);
        col.AddChild(Text("SIMULATION",14,Teal));
        tickLabel=Text("",24,Ink);col.AddChild(tickLabel);
        stateText=Text("",13,Muted);col.AddChild(stateText);
        progress=new ProgressBar{MinValue=0,MaxValue=600,ShowPercentage=false,CustomMinimumSize=new(0,7)};
        progress.AddThemeStyleboxOverride("background",Panel("253744",0));
        progress.AddThemeStyleboxOverride("fill",Panel("44bcae",0));
        col.AddChild(progress);
        col.AddChild(new HSeparator());col.AddChild(Text("READ MODEL",14,Teal));
        detail=Text("",14,Ink);col.AddChild(detail);
        col.AddChild(new HSeparator());col.AddChild(Text("PLAYER  #2",14,Teal));
        walletText=Text("",15,Ink);col.AddChild(walletText);
        receiptText=Text("",13,Muted);receiptText.AutowrapMode=TextServer.AutowrapMode.WordSmart;col.AddChild(receiptText);
        col.AddChild(new HSeparator());col.AddChild(Text("SELECTION",14,Teal));
        selectedText=Text("",14,Ink);selectedText.AutowrapMode=TextServer.AutowrapMode.WordSmart;col.AddChild(selectedText);
        col.AddChild(new HSeparator());
        col.AddChild(Text("●  Moving fixture entity",13,Copper));
        col.AddChild(Text("■  Tower / deploy source",13,Teal));
        var note=Text("Demo board: 4096² units\nNo navigation, combat or waves yet.",12,Muted);col.AddChild(note);
        return panel;
    }
    private static StyleBoxFlat Panel(string bg,int margin)
    {
        return new StyleBoxFlat{BgColor=C(bg),ContentMarginLeft=margin,ContentMarginRight=margin,
            ContentMarginTop=margin,ContentMarginBottom=margin};
    }
    private static Label Text(string text,int size,Color color)
    {
        var l=new Label{Text=text,MouseFilter=MouseFilterEnum.Ignore};
        l.AddThemeFontSizeOverride("font_size",size);l.AddThemeColorOverride("font_color",color);return l;
    }
    private static Button ActionButton(string text,Action action)
    {
        var b=new Button{Text=text,CustomMinimumSize=new(86,36)};b.Pressed+=action;return b;
    }
    private void Reset()
    {
        scenario?.Dispose();scenario=new();failed=false;selected=EntityId.None;alpha=1;snapUntilAdvance=true;
        frame=VisualFrame.Project(scenario.Previous,scenario.Current);
        camera.Overview();pauseButton.Text="Pause";pauseButton.Disabled=false;refresh=.25;
        Render();UpdateLabels();
    }
    private void TogglePause()
    {
        if(liveSmoke||scenario is null||scenario.Complete||failed)return;
        if(!scenario.SetPaused(!scenario.Paused))return;
        alpha=1;snapUntilAdvance=true;pauseButton.Text=scenario.Paused?"Resume":"Pause";RefreshNow();
    }
    private void RefreshNow(){Render();UpdateLabels();}
    private void OnMapInput(InputEvent e)
    {
        if(e is InputEventMouseButton m)
        {
            if(m.Pressed&&m.ButtonIndex==MouseButton.WheelUp)camera.ZoomAt(V(m.Position),1.25f);
            else if(m.Pressed&&m.ButtonIndex==MouseButton.WheelDown)camera.ZoomAt(V(m.Position),.8f);
            else if(m.ButtonIndex is MouseButton.Right or MouseButton.Middle)
                dragging=Input.IsMouseButtonPressed(MouseButton.Right)||Input.IsMouseButtonPressed(MouseButton.Middle);
            else if(m.Pressed&&m.ButtonIndex==MouseButton.Left)
                selected=RenderPlanner.Pick(frame,camera.ToWorld(V(m.Position)),12/camera.Zoom,alpha);
            map.AcceptEvent();refresh=.25;
        }
        else if(e is InputEventMouseMotion motion&&dragging)
        {
            dragging=(motion.ButtonMask&(MouseButtonMask.Right|MouseButtonMask.Middle))!=0;
            if(dragging){camera.Pan(V(motion.Relative));map.AcceptEvent();}
        }
    }

    private bool Advance()
    {
        if(scenario is null||!scenario.Advance())return false;
        frame=VisualFrame.Project(scenario.Previous,scenario.Current);snapUntilAdvance=false;return true;
    }
    // Fixed physics callback drives a single authoritative tick. Process never
    // advances simulation; under overload the demo slows rather than skipping ticks.
    public override void _PhysicsProcess(double delta)
    {
        if(smoke||failed||scenario is null||scenario.Paused||scenario.Complete)return;
        try
        {
            long start=Stopwatch.GetTimestamp();
            if(Advance())liveChain?.Add(scenario.Current);
            stepMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        catch(Exception ex){failed=true;GD.PushError(ex.ToString());pauseButton.Disabled=true;if(liveSmoke)GetTree().Quit(1);}
    }
    public override void _Process(double delta)
    {
        if(smoke||scenario is null)return;
        alpha=failed||scenario.Paused||scenario.Complete||snapUntilAdvance?1:Mathf.Clamp((float)Engine.GetPhysicsInterpolationFraction(),0,1);
        Render();refresh+=delta;
        if(liveSmoke)
        {
            liveFrames++;
            if(scenario.Complete&&liveChain is not null)
            {
                if(liveFrames==0||stats.Visible!=stats.Represented){GD.PushError("Live callback accounting");GetTree().Quit(1);return;}
                liveChain.Finish();liveChain.Dispose();liveChain=null;
                GD.Print($"SD2_CLIENT_LIVE_PASS ticks={scenario.Current.Tick} rendered_frames={liveFrames} final_hash={scenario.Current.StateHash}");
                GetTree().Quit();
            }
        }
        if(refresh>=.25){refresh=0;UpdateLabels();}
    }
    private void Render()
    {
        terrain.Scale=new(camera.Zoom,camera.Zoom);terrain.Position=G(camera.ToScreen(N.Zero));
        long start=Stopwatch.GetTimestamp();
        stats=planner.Build(frame,camera.View,camera.Zoom,alpha,forceIndividuals);
        towers.Upload(planner.Items, tower:true);
        agents.Upload(planner.Items, tower:false);
        marker.Visible=frame.TryGet(selected,out var row);
        if(marker.Visible){marker.Location=G(row.Position(alpha));marker.Radius=MathF.Max(row.Kind==EntityKind.Tower?22:12,10/camera.Zoom);marker.Zoom=camera.Zoom;marker.QueueRedraw();}
        drawMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    private void UpdateLabels()
    {
        if(scenario is null)return;
        var current=scenario.Current;
        tickLabel.Text=$"Tick {current.Tick} / 600";
        progress.Value=current.Tick.Value;
        pauseButton.Disabled=scenario.Complete||failed;
        stateText.Text=failed?"FAULTED  •  see console":scenario.Complete?"COMPLETE  •  Restart to run again":scenario.Paused?"PAUSED  •  state frozen":"RUNNING  •  30 fixed ticks/s";
        modeLabel.Text=stats.Aggregating?"STRATEGIC":"TACTICAL";
        detail.Text=$"ECS entities     {current.Entities.Count:N0}\nPositioned      {frame.Entities.Length:N0}\nVisible             {stats.Visible:N0}\nDraw instances   {stats.Instances:N0}\nZoom                {camera.Zoom:F3}×\nFPS                   {Engine.GetFramesPerSecond():F0}\nStep + view       {stepMs:F2} ms\nPlan + upload    {drawMs:F2} ms\n\nState SHA256\n{current.StateHash[..16]}…";
        walletText.Text=string.Join("\n",current.Wallets.Single(x=>x.Player==ClientScenario.Player).Balances.Items.Select(x=>$"{x.Resource}   {x.Amount}"));
        receiptText.Text=scenario.LastReceipt is {} r?(r.Succeeded?$"Last command: deployed #{r.Entity}":$"Last command: {r.Error}"):"Automatic deployment at tick 30";
        selectedText.Text=current.TryInspect(selected,out var entity)&&entity.Spec.Position is {} p
            ?$"#{entity.Id}  /  {entity.Spec.Kind}\n{entity.Spec.Definition}\nX {p.X}   Y {p.Y}\nRead-only committed state"
            :"Click a visible entity.";
    }

    private void RunSmoke()
    {
        try
        {
            if(scenario is null)throw new InvalidOperationException("No session.");
            // Actual Godot scene, actual session and MultiMesh upload path. Full
            // reference comparison is performed externally against --client-chain.
            using var chain=new BoundaryChain(Console.Out);
            chain.Add(scenario.Current);camera.Overview();alpha=1;forceIndividuals=false;Render();
            int initialInstances=stats.Instances;
            if(stats.Visible!=frame.Entities.Length||stats.Represented!=stats.Visible||initialInstances>=stats.Visible)throw new Exception("Overview accounting");
            forceIndividuals=true;Render();if(stats.Instances!=stats.Visible)throw new Exception("Individuals accounting");
            forceIndividuals=false;camera.ZoomAt(new N(400,300),10);Render();
            if(stats.Visible>=frame.Entities.Length)throw new Exception("Culling not exercised");
            for(int t=1;t<=ClientScenario.LastTick;t++)
            {
                if(t==218)
                {
                    var before=scenario.Current;
                    TogglePause();if(Advance()||!ReferenceEquals(before,scenario.Current))throw new Exception("Pause advanced");
                    TogglePause();
                }
                if(!Advance())throw new Exception("Tick not advanced");
                chain.Add(scenario.Current);
                if(t%30==0){camera.Overview();camera.ZoomAt(new(340,300),t%60==0?1:9);alpha=t%60==0?1:.5f;Render();
                    if(stats.Represented!=stats.Visible||towers.Count+agents.Count!=stats.Instances)throw new Exception("Instance accounting");}
            }
            camera.Overview();alpha=1;Render();
            if(!scenario.Complete||scenario.LastReceipt?.Error!=CommandError.InsufficientResources)throw new Exception("Final state");
            chain.Finish();
            GD.Print($"SD2_CLIENT_RENDER_PASS tick={scenario.Current.Tick} overview_instances={initialInstances} positioned={frame.Entities.Length} final_hash={scenario.Current.StateHash}");
            GD.Print("SD2_CLIENT_SMOKE_PASS");
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    public override void _ExitTree(){liveChain?.Dispose();scenario?.Dispose();scenario=null;}

    private sealed class BatchLayer
    {
        public MultiMeshInstance2D Node {get;}
        private readonly MultiMesh mesh;
        private float[] buffer=[];
        private readonly bool circle;
        public int Count=>mesh.VisibleInstanceCount;
        public BatchLayer(bool circle)
        {
            this.circle=circle;
            var image=Image.CreateEmpty(32,32,false,Image.Format.Rgba8);
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float dist=circle?new Vector2(x-15.5f,y-15.5f).Length():MathF.Max(MathF.Abs(x-15.5f),MathF.Abs(y-15.5f));
                float a=Math.Clamp(15.5f-dist,0,1),shade=dist>12?.55f:1;
                image.SetPixel(x,y,new Color(shade,shade,shade,a));
            }
            mesh=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform2D,UseColors=true,Mesh=new QuadMesh{Size=Vector2.One}};
            mesh.InstanceCount=1;mesh.VisibleInstanceCount=0;buffer=new float[12];
            mesh.CustomAabb=new Aabb(new(-256,-256,-1),new(4608,4608,2));
            Node=new MultiMeshInstance2D{Texture=ImageTexture.CreateFromImage(image),Multimesh=mesh};
        }
        public void Upload(IReadOnlyList<DrawItem> items,bool tower)
        {
            int need=items.Count(i=>(i.Kind==EntityKind.Tower)==tower);
            int capacity=mesh.InstanceCount;
            if(need>capacity||(need<=capacity/4&&capacity>1))
            {
                capacity=1;while(capacity<need)capacity*=2;
                mesh.InstanceCount=capacity;buffer=new float[capacity*12];
            }
            int at=0;
            foreach(var item in items)
            {
                if((item.Kind==EntityKind.Tower)!=tower)continue;
                int b=at++*12;var color=circle?(item.Aggregate?C("ffd08b"):Copper):Teal;
                buffer[b]=item.Size;buffer[b+1]=0;buffer[b+2]=0;buffer[b+3]=item.Position.X;
                buffer[b+4]=0;buffer[b+5]=item.Size;buffer[b+6]=0;buffer[b+7]=item.Position.Y;
                buffer[b+8]=color.R;buffer[b+9]=color.G;buffer[b+10]=color.B;buffer[b+11]=color.A;
            }
            mesh.Buffer=buffer;mesh.VisibleInstanceCount=need;
        }
    }
    private partial class SelectionRing : Node2D
    {
        public Vector2 Location;public float Radius,Zoom=1;
        public override void _Draw(){DrawArc(Location,Radius,0,Mathf.Tau,40,Colors.White,1.8f/Zoom,true);}
    }
    private partial class MapArtwork : Node2D
    {
        public override void _Draw()
        {
            DrawRect(new Rect2(0,0,4096,4096),C("142c35"));
            for(int y=0;y<4;y++)for(int x=0;x<4;x++)
            {
                var rect=new Rect2(x*1024+10,y*1024+10,1004,1004);
                DrawRect(rect,(x+y)%2==0?C("19343e"):C("1b3741"));
                DrawRect(rect,C("2c4c57"),false,5);
            }
            for(int i=0;i<=4096;i+=128)
            {
                var c=i%1024==0?C("365961"):new Color(.4f,.55f,.6f,.13f);
                DrawLine(new(i,0),new(i,4096),c,i%1024==0?5:1);
                DrawLine(new(0,i),new(4096,i),c,i%1024==0?5:1);
            }
            DrawRect(new Rect2(0,0,4096,4096),C("70b5b1"),false,6);
        }
    }
}
