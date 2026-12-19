using Godot;
using System;
using System.Diagnostics;
using SD2.Experiments.Rendering;
using N = System.Numerics.Vector2;

public partial class Main : Control
{
    private static Color C(string hex)=>new(hex);
    private static readonly Color Ink=C("deebf3"), Muted=C("8da5b8"), Teal=C("51d8c6"), Amber=C("ffb663");
    private static readonly Color[] Colors=[C("ff9966"),C("ffd08b"),C("e26d76"),C("efad68")];
    private Control map=null!; private Node2D terrain=null!; private MultiMeshInstance2D batch=null!;
    private Marker marker=null!;
    private Label metrics=null!, selection=null!, modeLabel=null!, title=null!;
    private Button pauseButton=null!;
    private StrategicCamera camera=null!; private DemoWorld sim=null!; private RenderSnapshot snapshot=null!;
    private RenderPlanner planner=null!; private float[] buffer=[];
    private bool paused,full,perInstance,dragging,smoke;
    private int selected; private float alpha=1;
    private double simMs,planMs,submitMs,refresh;
    private Label help=null!;
    private readonly double[] frameTimes=new double[120];private int frameAt,frameCount;
    private static Vector2 G(N v)=>new(v.X,v.Y);
    private static N V(Vector2 v)=>new(v.X,v.Y);
    public override void _Ready()
    {
        smoke=Array.Exists(OS.GetCmdlineUserArgs(),a=>a=="--smoke");
        var shell=new VBoxContainer();shell.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);shell.AddThemeConstantOverride("separation",0);AddChild(shell);
        var header=new PanelContainer();header.AddThemeStyleboxOverride("panel",Style("142331", "24394b",0));shell.AddChild(header);
        var bar=new HBoxContainer();bar.AddThemeConstantOverride("separation",12);header.AddChild(bar);
        var brand=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};bar.AddChild(brand);
        title=Label("SUPREME DEFENSE 2",23,Ink);brand.AddChild(title);
        brand.AddChild(Label("Rendering lab  /  Phase 00.3.4",13,Muted));
        var count=new OptionButton{CustomMinimumSize=new(128,36)};foreach(int n in new[]{1000,10000,50000})count.AddItem(n.ToString("N0")+" agents",n);
        count.Select(1);count.ItemSelected+=i=>Reset(count.GetItemId((int)i));bar.AddChild(count);
        var mode=new OptionButton{CustomMinimumSize=new(136,36)};mode.AddItem("Auto LOD");mode.AddItem("All visible agents");mode.ItemSelected+=i=>full=i==1;bar.AddChild(mode);
        var upload=new OptionButton{CustomMinimumSize=new(120,36)};upload.AddItem("Bulk buffer");upload.AddItem("Per instance");upload.ItemSelected+=i=>perInstance=i==1;bar.AddChild(upload);
        pauseButton=Button("Pause",()=>{paused=!paused;pauseButton.Text=paused?"Resume":"Pause";});bar.AddChild(pauseButton);
        bar.AddChild(Button("Overview",()=>camera.Overview()));
        var body=new HBoxContainer{SizeFlagsVertical=SizeFlags.ExpandFill};body.AddThemeConstantOverride("separation",0);shell.AddChild(body);
        map=new Control{SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill,ClipContents=true,MouseFilter=MouseFilterEnum.Stop};body.AddChild(map);
        map.Draw+=()=>map.DrawRect(new Rect2(Vector2.Zero,map.Size),C("0b151e"));
        terrain=new MapArtwork();map.AddChild(terrain);
        batch=new MultiMeshInstance2D{Texture=Glyph()};terrain.AddChild(batch);
        marker=new Marker();terrain.AddChild(marker);
        camera=new(new(900,660));map.Resized+=()=>{if(map.Size.X>0&&map.Size.Y>0)camera.Resize(V(map.Size));map.QueueRedraw();};
        map.GuiInput+=OnMapInput;
        var panel=new PanelContainer{CustomMinimumSize=new(270,0)};panel.AddThemeStyleboxOverride("panel",Style("101f2c","284052",0));body.AddChild(panel);
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=SizeFlags.ExpandFill};panel.AddChild(scroll);
        var side=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};side.AddThemeConstantOverride("separation",12);scroll.AddChild(side);
        side.AddChild(Label("LIVE TELEMETRY",17,Teal));
        modeLabel=Label("AUTO LOD",16,Amber);side.AddChild(modeLabel);
        metrics=Label("",15,Ink);side.AddChild(metrics);
        side.AddChild(new HSeparator());
        side.AddChild(Label("SELECTED AGENT",17,Teal));
        selection=Label("Click an agent to inspect it.",14,Muted);side.AddChild(selection);
        side.AddChild(new Control{SizeFlagsVertical=SizeFlags.ExpandFill});
        side.AddChild(Label("CONTROLS",17,Teal));
        help=Label("Wheel    Zoom at cursor\nRMB / MMB    Pan\nLMB    Inspect nearest agent\nOverview    Fit entire map\nBulk / Per instance    Compare CPU\nAuto LOD    Aggregate at distance",13,Muted);
        side.AddChild(help);
        var footer=new PanelContainer();footer.AddThemeStyleboxOverride("panel",Style("142331","24394b",0));shell.AddChild(footer);
        footer.AddChild(Label("4096 × 4096 world   •   30 fixed ticks/s   •   16 synthetic sectors   •   visual experiment, not gameplay",13,Muted));
        Reset(10000);
        if(smoke)CallDeferred(MethodName.RunSmoke);
    }
    private static StyleBoxFlat Style(string bg,string border,int radius)
    {
        var s=new StyleBoxFlat{BgColor=C(bg),BorderColor=C(border),BorderWidthBottom=1,BorderWidthTop=1};
        s.ContentMarginLeft=14;s.ContentMarginRight=14;s.ContentMarginTop=12;s.ContentMarginBottom=12;
        s.CornerRadiusTopLeft=radius;s.CornerRadiusTopRight=radius;s.CornerRadiusBottomLeft=radius;s.CornerRadiusBottomRight=radius;return s;
    }
    private static Label Label(string t,int size,Color color)
    {var l=new Label{Text=t,MouseFilter=MouseFilterEnum.Ignore};l.AddThemeFontSizeOverride("font_size",size);l.AddThemeColorOverride("font_color",color);return l;}
    private static Button Button(string t,Action handler){var b=new Button{Text=t};b.CustomMinimumSize=new(83,36);b.Pressed+=handler;return b;}
    private static Texture2D Glyph()
    {
        var im=Image.CreateEmpty(32,32,false,Image.Format.Rgba8);
        for(int y=0;y<32;y++)for(int x=0;x<32;x++)
        {float d=(new Vector2(x,y)-new Vector2(15.5f,15.5f)).Length();float a=Mathf.Clamp(15.5f-d,0,1);float shade=d>12?0.48f:1f;im.SetPixel(x,y,new Color(shade,shade,shade,a));}
        return ImageTexture.CreateFromImage(im);
    }
    private void Reset(int n)
    {
        sim=new(n);snapshot=new(n);planner=new(n);sim.Publish(snapshot);planner.Index(snapshot);selected=0;alpha=1;
        var m=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform2D,UseColors=true,Mesh=new QuadMesh{Size=Vector2.One}};
        m.InstanceCount=1;m.VisibleInstanceCount=0;m.CustomAabb=new Aabb(new(-256,-256,-1),new(4608,4608,2));batch.Multimesh=m;
        buffer=new float[12];camera.Overview();
        frameAt=frameCount=0;
    }
    private void OnMapInput(InputEvent e)
    {
        if(e is InputEventMouseButton m)
        {
            if(m.Pressed && m.ButtonIndex==MouseButton.WheelUp)camera.ZoomAt(V(m.Position),1.25f);
            else if(m.Pressed && m.ButtonIndex==MouseButton.WheelDown)camera.ZoomAt(V(m.Position),0.8f);
            else if(m.ButtonIndex is MouseButton.Right or MouseButton.Middle)dragging=Input.IsMouseButtonPressed(MouseButton.Right)||Input.IsMouseButtonPressed(MouseButton.Middle);
            else if(m.Pressed && m.ButtonIndex==MouseButton.Left)selected=planner.Pick(camera.ToWorld(V(m.Position)),12/camera.Zoom,alpha);
            map.AcceptEvent();
        }
        else if(e is InputEventMouseMotion motion && dragging)
        {
            dragging=(motion.ButtonMask&(MouseButtonMask.Right|MouseButtonMask.Middle))!=0;
            if(dragging){camera.Pan(V(motion.Relative));map.AcceptEvent();}
        }
    }
    public override void _PhysicsProcess(double delta)
    {
        if(paused||smoke)return;
        long start=Stopwatch.GetTimestamp();sim.Step();sim.Publish(snapshot);planner.Index(snapshot);simMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    public override void _Process(double delta)
    {
        if(smoke)return;
        alpha=paused?1:Mathf.Clamp((float)Engine.GetPhysicsInterpolationFraction(),0,1);
        DrawFrame();
        frameTimes[frameAt++%frameTimes.Length]=delta*1000;frameCount=Math.Min(frameCount+1,frameTimes.Length);
        refresh+=delta;if(refresh>=0.25){refresh=0;UpdateLabels();}
    }
    private void DrawFrame()
    {
        terrain.Scale=new(camera.Zoom,camera.Zoom);terrain.Position=G(camera.ToScreen(N.Zero));
        long t=Stopwatch.GetTimestamp();var view=camera.View;
        bool whole=view.Left<=0&&view.Top<=0&&view.Right>=DemoWorld.Extent&&view.Bottom>=DemoWorld.Extent;
        planner.Build(view,camera.Zoom,alpha,full,full&&whole);planMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        t=Stopwatch.GetTimestamp();Submit();submitMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        marker.Selected=selected>0;marker.Zoom=camera.Zoom;
        if(selected>0)marker.Location=G(snapshot.Agents[selected-1].Position(alpha));
        marker.QueueRedraw();
    }
    private void Submit()
    {
        var m=batch.Multimesh;var items=planner.Items;
        int needed=Math.Max(1,items.Length);
        int capacity=m.InstanceCount;
        if(needed>capacity || needed<=capacity/4)
        {
            int newCapacity=1;
            while(newCapacity<needed)newCapacity*=2;
            m.InstanceCount=Math.Min(newCapacity,sim.Count);
            buffer=new float[m.InstanceCount*12];
        }
        if(perInstance)
        {
            for(int i=0;i<items.Length;i++)
            {
                var a=items[i];m.SetInstanceTransform2D(i,new Transform2D(new(a.Size,0),new(0,a.Size),G(a.Position)));
                m.SetInstanceColor(i,Colors[a.Kind]);
            }
        }
        else
        {
            // Row-major 2D transform + RGBA; full capacity required by Godot.
            // Tail is not visible; zero all unused fields on first allocation, then overwrite used prefix.
            for(int i=0;i<items.Length;i++)
            {
                var a=items[i];int b=i*12;var color=Colors[a.Kind];
                buffer[b]=a.Size;buffer[b+1]=0;buffer[b+2]=0;buffer[b+3]=a.Position.X;
                buffer[b+4]=0;buffer[b+5]=a.Size;buffer[b+6]=0;buffer[b+7]=a.Position.Y;
                buffer[b+8]=color.R;buffer[b+9]=color.G;buffer[b+10]=color.B;buffer[b+11]=color.A;
            }
            m.Buffer=buffer;
        }
        m.VisibleInstanceCount=items.Length;
    }
    private void UpdateLabels()
    {
        var r=planner.Result;modeLabel.Text=r.Detail.ToString().ToUpperInvariant()+(full?"  /  forced":"");
        double sum=0;for(int i=0;i<frameCount;i++)sum+=frameTimes[i];double mean=frameCount>0?sum/frameCount:0;
        metrics.Text=$"World size        4096²\nActive agents    {sim.Count:N0}\nOn-screen         {r.VisibleAgents:N0}\nInstances           {r.Instances:N0}\nCandidates        {r.Candidates:N0}\nBuffer capacity  {batch.Multimesh.InstanceCount:N0}\n\nTick                     {sim.Tick:N0}\nZoom                 {camera.Zoom:F3}×\nFPS                    {Engine.GetFramesPerSecond():F0}\nFrame mean       {mean:F2} ms\n\nSim + index        {simMs:F3} ms\nPlan                    {planMs:F3} ms\nSubmit CPU       {submitMs:F3} ms\nDraw calls*        {RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame)}\n\n*Whole viewport, previous frame";
        selection.Text=selected==0?"Click an agent to inspect it.":$"ID {selected:N0}\nType {snapshot.Agents[selected-1].Kind+1}\nPosition {snapshot.Agents[selected-1].Current.X:F1}, {snapshot.Agents[selected-1].Current.Y:F1}\nState is read-only.";
    }
    private void RunSmoke()
    {
        try
        {
            foreach(int n in new[]{1000,10000,50000})
            {
                Reset(n);for(int i=0;i<30;i++){sim.Step();sim.Publish(snapshot);planner.Index(snapshot);}
                var hash=sim.Hash();camera.Overview();full=false;perInstance=false;DrawFrame();
                if(planner.Result.VisibleAgents!=n||planner.Result.Detail!=Detail.Aggregate||batch.Multimesh.VisibleInstanceCount!=planner.Result.Instances)throw new Exception("overview");
                int aggregate=planner.Result.Instances;
                full=true;DrawFrame();if(planner.Result.Instances!=n)throw new Exception("full");
                // Exercise both Godot update paths at actual instance count.
                perInstance=true;DrawFrame();if(batch.Multimesh.VisibleInstanceCount!=n)throw new Exception("per-instance");
                camera.Focus(new(1500,1500),2);full=false;DrawFrame();
                var near=planner.Result.VisibleAgents;
                if(near>=n||sim.Hash()!=hash)throw new Exception("near or state affected");
                selected=planner.Pick(snapshot.Agents[0].Current,0,1);if(selected!=1)throw new Exception("pick");
                GD.Print($"GODOT_RENDER_PASS agents={n} aggregate={aggregate} near={near} hash={hash}");
            }
            GD.Print("T07_GODOT_PASS");GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    private partial class Marker : Node2D
    {
        public bool Selected;public Vector2 Location;public float Zoom=1;
        public override void _Draw(){if(Selected){float r=Mathf.Max(10,9/Zoom);DrawArc(Location,r,0,Mathf.Tau,40,Teal,1.8f/Zoom,true);DrawLine(Location+new Vector2(-r-3/Zoom,0),Location+new Vector2(-r,0),Teal,1.8f/Zoom);}}
    }
    private partial class MapArtwork : Node2D
    {
        public override void _Draw()
        {
            DrawRect(new Rect2(0,0,4096,4096),C("142833"));
            for(int i=0;i<16;i++)
            {
                int x=(i%4)*1024,y=(i/4)*1024;var origin=new Vector2(x,y);
                DrawRect(new Rect2(origin+new Vector2(18,18),new Vector2(988,988)),i%2==0?C("172e38"):C("19323c"));
                DrawRect(new Rect2(origin+new Vector2(18,18),new Vector2(988,988)),C("34505a"),false,5);
                for(int l=0;l<4;l++)
                {
                    float ly=y+236+l*174;var a=new Vector2(x+72,ly);var b=new Vector2(x+952,ly);
                    DrawLine(a,b,C("29434e"),68);DrawLine(a,b,C("59727a"),2);
                    for(int t=0;t<6;t++)
                    {
                        float tx=x+160+t*140;var p=new Vector2(tx,ly-63);
                        DrawRect(new Rect2(p-new Vector2(15,15),new Vector2(30,30)),C("29666d"));
                        DrawRect(new Rect2(p-new Vector2(15,15),new Vector2(30,30)),C("75d1c5"),false,2);
                        DrawLine(p,p+new Vector2(0,21),Teal,6);
                    }
                }
                DrawRect(new Rect2(x+40,y+40,112,112),C("254c5c"));DrawRect(new Rect2(x+40,y+40,112,112),Teal,false,5);
                DrawCircle(new Vector2(x+96,y+96),28,Teal);
                DrawRect(new Rect2(x+872,y+40,112,112),C("634b38"));DrawRect(new Rect2(x+872,y+40,112,112),Amber,false,5);
            }
            for(int i=0;i<=4096;i+=128){DrawLine(new(i,0),new(i,4096),new Color(.38f,.56f,.6f,.12f),1);DrawLine(new(0,i),new(4096,i),new Color(.38f,.56f,.6f,.12f),1);}
            DrawRect(new Rect2(0,0,4096,4096),Teal,false,5);
        }
    }
}
