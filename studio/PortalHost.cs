using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Threading;

internal sealed class PortalHost:IDisposable {
    [StructLayout(LayoutKind.Sequential)] internal struct Box{
        public int L,T,R,B;
        public int Width{get{return R-L;}}
        public int Height{get{return B-T;}}
    }
    [StructLayout(LayoutKind.Sequential)] struct XY{public int x,y;}
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h,ref XY xy);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h,out Box r);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box r);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool SetProp(IntPtr h,string name,IntPtr value);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr h,string name);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h,string name);
    const int PositionMessage=0x84a1,RevealMessage=0x84a2;
    const int GripMessage=0x84a3,SlideMessage=0x84a4,FoldMessage=0x84a5,CoverMessage=0x84a6,ReplayMessage=0x84a7;
    readonly Stopwatch fold=new Stopwatch();
    bool covered,closingCue;
    const int WarpMessage=0x84ab;
    int warpStep;
    void Warp(int step){
        if(step==warpStep)return;
        if(PostMessage(owner,WarpMessage,new IntPtr(step),rimId))warpStep=step;
    }
    int partialHeight=-1;
    const string GripProperty="Relay.Grip.v1";
    int gripMetrics;
    const string RimProperty="Relay.Rim.v2";
    static readonly string preferences=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YingZhou","portal.txt");
#if LENS_FIXTURE
    internal static string Prefs=preferences;
#else
    internal static string Prefs{get{return preferences;}}
#endif
    internal bool showBar;
    bool syncing,released;
    long checkAfter;
    string lastStyle;
    int completionFrame=-1;
    internal bool Released{get{return released;}}
    internal int Moves;
    internal void ShowControls(bool value){showBar=value;old=new Box();Sync();if(opened)PrepareMotion();}
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int attr);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int attr,int style);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out XY pt);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    const int SC_CLOSE=0xF060,SC_MIN=0xF020,SC_MAX=0xF030,SC_RESTORE=0xF120;

    readonly IntPtr owner;
    readonly DispatcherTimer tick;
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Window rim,bar;
    readonly FrameSurface frame=new FrameSurface();
    readonly Caption caption;
    readonly Picks picker;
    internal readonly Popup popup;
    internal int theme;
    internal bool animate=true;
    readonly bool testing;
    Mutex claim;
    internal double scale=1;
    Box old;
    readonly PortalAudio audio;
    bool sound=true,rendering,opened;
    bool skipIntro,holdCurtain;
    double leadOut;
    double Phase{get{
        if(fold.IsRunning)return PortalArt.FoldPhase(theme,fold.Elapsed.TotalSeconds);
        if(!animate||skipIntro)return Math.Max(2,PortalArt.CurtainEnd(theme))+(animate?audio.Elapsed:0);
        double elapsed=audio.Elapsed;
        if(holdCurtain){
            double cue=PortalArt.Duration(theme);
            if(!released||GetProp(owner,"Relay.Opening.v2")!=IntPtr.Zero)return Math.Min(elapsed,cue);
            leadOut=Math.Max(0,elapsed-cue);holdCurtain=false;
        }
        return Math.Max(0,elapsed-leadOut);}}
    void StartIntro(bool audible){
        completionFrame=-1;skipIntro=false;PauseTrail();
        Warp(0);
        frame.ExitTime=-1;
        if(theme>=9&&animate&&bar.IsVisible)bar.Hide();
        if(theme==11)PortalArt.NextLanding();
        // A live theme change uses the same client mask as first launch.
        if(released&&animate&&audible&&
           PostMessage(owner,ReplayMessage,IntPtr.Zero,rimId))released=false;
        if(!released&&partialHeight>0)PostMessage(owner,SlideMessage,IntPtr.Zero,rimId);
        partialHeight=-1;
        holdCurtain=animate&&!released&&PortalArt.HasCurtain(theme);
        leadOut=0;
        frame.Complete=false;
        if(!hidden&&!wasMax){
            frame.Prepare();PrepareMotion();
            frame.Step(animate?0:Math.Max(2,PortalArt.CurtainEnd(theme)));
        }
        audio.Play(theme,!testing&&sound&&audible);
    }
    TimeSpan lastPaint=TimeSpan.MinValue;
    internal int Renders{get{return frame.Renders;}}
    internal const int MotionItem=100,SoundItem=101;
    bool wasMax,hidden=true,disposed;
    readonly IntPtr rimId,barId;
    internal IntPtr RimHandle{get{return rimId;}}
    internal IntPtr BarHandle{get{return barId;}}
    internal static string baseDir{get{return AppDomain.CurrentDomain.BaseDirectory;}}
    const int ParcelMessage=0x84a8,PairMessage=0x84a9;
    internal static bool PairNotice(IntPtr hwnd,int side){
        if(hwnd==IntPtr.Zero)return false;
        var layer=GetProp(hwnd,RimProperty);
        return layer!=IntPtr.Zero&&PostMessage(layer,PairMessage,hwnd,new IntPtr(side));
    }
    internal static void ParcelNotice(IntPtr hwnd,int value){
        if(hwnd==IntPtr.Zero)return;
        var layer=GetProp(hwnd,RimProperty);
        if(layer!=IntPtr.Zero)PostMessage(layer,ParcelMessage,hwnd,new IntPtr(value));
    }
    readonly PortalArt.Trail trail=new PortalArt.Trail();
    Window spray;
    IntPtr sprayHandle;
    Rect sprayBounds;
    void PauseTrail(){
        trail.Clear();frame.LocalTrail=null;
        if(spray!=null&&spray.IsVisible)spray.Hide();
        sprayBounds=Rect.Empty;
    }
    void PaintTrail(){
        if(hidden||wasMax||!animate||!SystemParameters.ClientAreaAnimation||!released||theme>=9)return;
        var b=new Rect(old.L/scale,old.T/scale,old.Width/scale,old.Height/scale);
        if(b.IsEmpty||b.Width<=0||b.Height<=0)return;
        if(b!=lastTrail&&(!Compact||shelfY==0)){
            lastTrail=b;
            shelfY=System.Windows.Forms.Screen.FromHandle(owner).WorkingArea.Bottom/scale-3;
        }
        trail.Advance(b,theme,clock.Elapsed.TotalSeconds,shelfY);
        // During a fast drag the existing frame carries the particles. Avoid
        // repositioning and repainting a second large layered window in lockstep.
        if(Compact){
            if(spray!=null&&spray.IsVisible)spray.Hide();
            frame.LocalTrail=trail;frame.TrailX=b.X;frame.TrailY=b.Y;return;
        }
        frame.LocalTrail=null;
        if(!trail.Active){if(spray!=null&&spray.IsVisible)spray.Hide();return;}
        if(spray==null)spray=Make(trail,true,out sprayHandle);
        if(!spray.IsVisible||sprayBounds!=b){
            sprayBounds=b;
            int mx=(int)(255*scale),mt=(int)(124*scale);
            trail.left=(old.L-mx)/scale;trail.top=(old.T-mt)/scale;
            // Keep a stable backing store while the owner is being resized. Rebuilding a
            // layered surface per mouse event stalls the native move/size loop.
            int width=old.Width+2*mx,height=old.Height+mt+(int)((theme==0?502:264)*scale);
            if(width>bufferW||height>bufferH||bufferW-width>720||bufferH-height>800){
                bufferW=((width+319)/320)*320;bufferH=((height+479)/480)*480;
            }
            Place(spray,sprayHandle,old.L-mx,old.T-mt,bufferW,bufferH,scale);
        }
        trail.InvalidateVisual();
    }
    Rect lastTrail;double shelfY;int bufferW,bufferH;
    long movingUntil,resizeUntil,lastTrailSample,lastRedraw;
    bool Compact{get{return !parked&&clock.ElapsedMilliseconds<movingUntil;}}
    const string Fast="Relay.Fast.v1",Atlas="Relay.Atlas.v1";
    bool parked;int serial;
    System.IO.MemoryMappedFiles.MemoryMappedFile motionMap;
    void PrepareMotion(){
        // Publish only our own trim. Never sample the phone or the desktop.
        try{
            var v=new DrawingVisual();var b=new Rect(78,78,268,556);
            using(var dc=v.RenderOpen()){
                PortalArt.Paint(dc,b,theme,2.15,true,animate);
                if(DoorKit.Active!=null&&DoorKit.Active.Skin==theme)DoorKit.Active.Draw(dc,b,2);
                if(showBar){
                    dc.PushTransform(new TranslateTransform(78,78));
                    PortalArt.Header(dc,268,31,theme,-1);dc.Pop();
                }
            }
            const int width=636,height=1068;
            var bmp=new RenderTargetBitmap(width,height,144,144,PixelFormats.Pbgra32);
            bmp.Render(v);
            byte[] pixels=new byte[width*height*4];bmp.CopyPixels(pixels,width*4,0);
            if(motionMap==null)motionMap=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(
                @"Local\Richard.Motion.1."+Process.GetCurrentProcess().Id+"."+rimId.ToInt64(),pixels.Length);
            RemoveProp(rimId,Atlas);
            using(var view=motionMap.CreateViewStream())view.Write(pixels,0,pixels.Length);
            SetProp(rimId,"Relay.Bar.v1",barId);
            SetProp(rimId,Atlas,new IntPtr(++serial));
        }catch(Exception){RemoveProp(rimId,Atlas);}
    }
    // Native move requests run inside the caller's window procedure. Keep the
    // synchronous path to positioning only; layout and painting run once per frame.
    bool FastMove(){
        if(parked||hidden||wasMax||!released||fold.IsRunning||old.Width<=0||popup.IsOpen||IsZoomed(owner))return false;
        Box b;int header;
        if(!GetArea(owner,out b,out header,scale))return false;
        if(showBar&&b.Width>=120*scale){header=(int)Math.Round(31*scale);b.T-=header;}
        bool size=b.Width!=old.Width||b.Height!=old.Height;
        if(!size&&old.L==b.L&&old.T==b.T)return true;
        long stamp=clock.ElapsedMilliseconds;
        movingUntil=stamp+112;
        if(size)resizeUntil=stamp+145;
        int p=(int)Math.Ceiling(PortalArt.Pad*scale);
        uint flags=0x0614u|(size?0u:1u);
        if(!SetWindowPos(rimId,IntPtr.Zero,b.L-p,b.T-p,b.Width+p*2,b.Height+p*2,flags))return false;
        if(header>0)SetWindowPos(barId,IntPtr.Zero,b.L,b.T,b.Width,header,flags);
        old=b;
        if(size)frame.SetRect(new Rect(p/scale,p/scale,b.Width/scale,b.Height/scale),theme,scale);
        return true;
    }
    IntPtr Passive(IntPtr h,int msg,IntPtr w,IntPtr l,ref bool handled){
        if(msg==PairMessage&&h==rimId&&w==owner&&!disposed&&l.ToInt64()>=0&&l.ToInt64()<=2){
            if(PortalArt.PairSide!=(int)l){
                PortalArt.PairSide=(int)l;
                if(theme==4){frame.Skin(theme);frame.Step(Phase);PrepareMotion();}
            }
            handled=true;return new IntPtr(1);
        }
        if(msg==ParcelMessage&&h==rimId&&w==owner&&animate&&!hidden&&!disposed&&l.ToInt64()>=1&&l.ToInt64()<=3){
            trail.Notify(theme,clock.Elapsed.TotalSeconds,(int)l.ToInt64());handled=true;return new IntPtr(1);
        }
        if(msg==FoldMessage&&h==rimId&&w==owner&&released&&!hidden&&!disposed&&
           animate&&SystemParameters.ClientAreaAnimation&&!wasMax&&!fold.IsRunning&&Phase>=PortalArt.Duration(theme)){
            // Never perform work that can block the owner while it is dispatching WM_CLOSE.
            if(theme<9)trail.Notify(theme,clock.Elapsed.TotalSeconds,9);
            fold.Start();handled=true;
            return new IntPtr((int)(PortalArt.CloseDuration(theme)*1000));
        }
        if(msg==PositionMessage&&w==owner&&h==rimId&&!disposed&&!syncing){
            handled=true;Moves++;
            if(l==new IntPtr(1))parked=true;
            syncing=true;bool moved=false;
            try{moved=FastMove();}finally{syncing=false;}
            if(!moved)Tick(null,EventArgs.Empty);
            return new IntPtr(1);
        }
        if(msg==0x21){handled=true;return new IntPtr(3);}
        return IntPtr.Zero;
    }
    Window Make(FrameworkElement content,bool passive,out IntPtr handle){
        var window=new Window{Title=passive?"门框":"主题栏",WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            ShowActivated=false,AllowsTransparency=true,Background=Brushes.Transparent,Focusable=false,IsHitTestVisible=!passive,Width=2,Height=2,
            Left=-24000,Top=-24000,Content=content,WindowStartupLocation=WindowStartupLocation.Manual,UseLayoutRounding=false};
        var helper=new WindowInteropHelper(window){Owner=owner};
        handle=helper.EnsureHandle();
        var source=HwndSource.FromHwnd(handle);
        scale=source.CompositionTarget.TransformToDevice.M11;
        if(!(scale>0)||Double.IsInfinity(scale))scale=1;
        // Hit-testing of the physical trim belongs to the native mirror.
        // Sparks, petals and the rest of the painter stay click-through.
        SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000000|0x80|(passive?0x20:0));
        source.AddHook(Passive);
        return window;
    }
    public PortalHost(IntPtr h,bool isTest){
        owner=h;testing=isTest;
        if(!testing){
            // Prevent two frames if a previous desktop session overlaps an update.
            bool available;
            claim=new Mutex(false,@"Local\YingZhou.Portal.Window."+h.ToInt64(),out available);
            if(!available){claim.Dispose();claim=null;throw new InvalidOperationException("Window already decorated");}
            Load();
        }
        caption=new Caption(this);picker=new Picks(this);
        audio=new PortalAudio();
        rim=Make(frame,true,out rimId);bar=Make(caption,false,out barId);
        popup=new Popup{PlacementTarget=caption,Placement=PlacementMode.Bottom,HorizontalOffset=0,VerticalOffset=3,AllowsTransparency=true,
            StaysOpen=false,PopupAnimation=PopupAnimation.None,Child=picker,Focusable=false};
        SetProp(owner,RimProperty,rimId);
        tick=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(16)};
        tick.Tick+=Tick;
        tick.Start();
    }
    internal static string ReadStyle(){
        try{return File.Exists(Prefs)?File.ReadAllText(Prefs).Trim():"";}
        catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}
    }
    internal static bool Decode(string text,out int skin,out bool motion,out bool speaker,out bool title){
        string[] v=text.Split(',');
        skin=0;motion=speaker=true;title=false;
        int i;
        if(v.Length<2||!int.TryParse(v[0],out i)||i<0)return false;
        // 3.9 stored the transit theme as 12. Retired local slots also
        // land on it, without rewriting an older running instance's file.
        if(i>=12&&i<=14)i=11;
        if(i>=PortalArt.Names.Length)i=0;
        skin=i;motion=v[1]!="0";speaker=v.Length<3||v[2]!="0";title=v.Length>=4&&v[3]=="1";return true;
    }
    // Preserve the four legacy fields and the optional replay token. The
    // sixth field stores the last selected fire entrance across theme changes.
    internal static int ReadFire(string text){
        string[] v=text.Split(',');int n;
        return v.Length>5&&int.TryParse(v[5],out n)&&n>=0&&n<PortalArt.FireNames.Length?n:0;
    }
    internal static string StyleText(int skin,bool motion,bool speaker,bool title,bool replay,int fire){
        string value=skin+","+(motion?"1":"0")+","+(speaker?"1":"0")+","+(title?"1":"0");
        if(replay||fire!=0)value+=","+(replay?Guid.NewGuid().ToString("N"):"");
        if(fire!=0)value+=","+fire;
        return value;
    }
    internal static string WriteStyle(int skin,bool motion,bool speaker,bool title,bool replay=false){
        Directory.CreateDirectory(Path.GetDirectoryName(Prefs));
        string value=StyleText(skin,motion,speaker,title,replay,PortalArt.FireStyle);
        string tmp=Prefs+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp,value);
        if(File.Exists(Prefs))File.Replace(tmp,Prefs,null);else File.Move(tmp,Prefs);
        return value;
    }
    void Load(){
        var text=ReadStyle();
        if(DoorType.Read()&&opened){caption.InvalidateVisual();picker.InvalidateVisual();}
        if(lastStyle==text)return;
        DoorKit.Sync();
        int skin;bool motion,speaker,title;
        if(!Decode(text,out skin,out motion,out speaker,out title))return;
        lastStyle=text;
        string[] fields=text.Split(',');
        int fire=ReadFire(text);
        bool change=theme!=skin||(fields.Length>=5&&fields[4].Length!=0)||(skin==0&&fire!=PortalArt.FireStyle);
        PortalArt.FireStyle=fire;
        bool toggle=animate!=motion;
        bool changedBar=showBar!=title;
        theme=skin;animate=motion;sound=speaker;showBar=title;
        if(opened&&changedBar&&!change)PrepareMotion();
        if(!opened)return;
        if(!sound)audio.Stop();
        if(change){
            frame.Skin(theme);caption.InvalidateVisual();
            StartIntro(!hidden&&!wasMax);
        }else if(toggle){skipIntro=true;audio.Stop();}
        old=new Box();picker.InvalidateVisual();
    }
    void Save(){
        if(testing)return;
        try{lastStyle=WriteStyle(theme,animate,sound,showBar);}
        catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal void Pick(int n){
        if(n>=0&&n<PortalArt.Names.Length){
            if(!testing)try{DoorKit.Select(null);}catch(IOException){}catch(UnauthorizedAccessException){}
            theme=n;popup.IsOpen=false;
            frame.Skin(theme);caption.InvalidateVisual();
            StartIntro(!hidden&&!wasMax);
        }else if(n==MotionItem){
            animate=!animate;skipIntro=true;audio.Stop();
        }else if(n==SoundItem){
            if(testing)return;
            sound=!sound;
            if(!sound)audio.Stop();
        }else return;
        Save();picker.InvalidateVisual();
        UpdateDrawing(!hidden&&!wasMax);
        frame.Step(Phase);
    }
    void UpdateDrawing(bool visible){
        bool run=visible&&animate&&!disposed;
        if(run==rendering)return;
        rendering=run;
        if(!run)PauseTrail();
        if(run)CompositionTarget.Rendering+=Repaint;
        else CompositionTarget.Rendering-=Repaint;
    }
    bool trailQueued;
    void Repaint(object sender,EventArgs e){
        var now=((RenderingEventArgs)e).RenderingTime;
        if(!rendering||now==lastPaint)return;
        lastPaint=now;
        double phase=Phase;
        long stamp=clock.ElapsedMilliseconds;
        if(released&&!fold.IsRunning&&Compact&&stamp-lastRedraw<(stamp<resizeUntil?33:16))return;
        lastRedraw=stamp;
        if(theme<9&&!trailQueued&&stamp-lastTrailSample>=(Compact?24:14)){
            lastTrailSample=stamp;
            trailQueued=true;
            rim.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>{
                trailQueued=false;
                if(!disposed&&rendering)try{PaintTrail();}catch(InvalidOperationException){PauseTrail();}
            }));
        }
        if(parked&&!fold.IsRunning)return;
        if(fold.IsRunning&&!closingCue){
            closingCue=true;
            if(bar.IsVisible)bar.Hide();
            if(popup.IsOpen)popup.IsOpen=false;
            audio.Play(theme,!testing&&sound,true);
        }
        if(fold.IsRunning)frame.ExitTime=fold.Elapsed.TotalSeconds;
        if(theme>=9&&fold.IsRunning){
            double elapsed=frame.ExitTime;
            bool hide;
            if(theme==10){
                int step=PortalArt.WarpStep(PortalArt.WarpExitTime(elapsed));
                Warp(step);
                hide=step==0;
            }else hide=elapsed>=PortalArt.HideAt(theme);
            if(!covered&&hide){
                covered=true;PostMessage(owner,CoverMessage,IntPtr.Zero,rimId);
            }
            frame.Step(phase);return;
        }
        if(theme==10&&!released&&!skipIntro&&animate)Warp(PortalArt.WarpStep(phase));
        if(theme>=9&&released&&phase>=PortalArt.CurtainEnd(theme)&&frame.Cleared)return;
        if(fold.IsRunning&&!covered){
            if(phase<PortalArt.Duration(theme)&&(theme!=4||PortalArt.Slide(phase)<=0)){
                covered=true;
                PostMessage(owner,CoverMessage,IntPtr.Zero,rimId);
            }
        }
        if(theme==4&&!covered&&(!released||fold.IsRunning)){
            double u=PortalArt.Slide(phase);
            // The optional caption is above the native client.
            int pixels=showBar?(int)Math.Round(31*scale):0;
            int portion=(int)Math.Round(10000*Math.Max(0,(u*old.Height-pixels)/Math.Max(1.0,old.Height-pixels)));
            if(portion>0&&portion<10000&&portion!=partialHeight){
                PostMessage(owner,SlideMessage,new IntPtr(portion),rimId);
                partialHeight=portion;
            }
        }
        frame.Step(phase);
    }
    internal void ToggleMenu(){
        if(popup.IsOpen){popup.IsOpen=false;return;}
        picker.Hover=-1;picker.InvalidateVisual();popup.IsOpen=true;
    }
    internal void Action(int code){
        if(!IsWindow(owner))return;
        if(code==1){ToggleMenu();return;}
        int action=code==2?SC_MIN:code==3?(IsZoomed(owner)?SC_RESTORE:SC_MAX):SC_CLOSE;
        if(code>=2&&code<=4)PostMessage(owner,0x112,new IntPtr(action),IntPtr.Zero);
    }
    internal void Drag(){
        if(!IsWindow(owner))return;
        XY pt;if(!GetCursorPos(out pt))return;
        ReleaseCapture();SetForegroundWindow(owner);
        PostMessage(owner,0xA1,new IntPtr(2),new IntPtr((pt.y<<16)|(pt.x&65535)));
    }
    void Grip(int head,bool visible){
        int band=Math.Min(255,(int)Math.Ceiling(PortalArt.GripWidth(theme)*scale));
        int dpi=(int)Math.Round(96*scale);
        int value=visible?band|(Math.Min(255,head)<<8)|(dpi<<16):0;
        if(value==gripMetrics)return;
        if(value==0)RemoveProp(rimId,GripProperty);
        else if(!SetProp(rimId,GripProperty,new IntPtr(value)))return;
        gripMetrics=value;
        if(IsWindow(owner))PostMessage(owner,GripMessage,IntPtr.Zero,IntPtr.Zero);
    }
    void Hide(){
        if(hidden)return;
        popup.IsOpen=false;
        Grip(0,false);bar.Hide();rim.Hide();hidden=true;UpdateDrawing(false);audio.Stop();
    }
    internal static bool GetArea(IntPtr h,out Box b,out int head,double scale){
        b=new Box();head=0;Box client;
        if(!IsWindowVisible(h)||IsIconic(h)||!GetClientRect(h,out client)||client.Width<2||client.Height<2)return false;
        XY pt=new XY();if(!ClientToScreen(h,ref pt))return false;
        b=new Box{L=pt.x,T=pt.y,R=pt.x+client.Width,B=pt.y+client.Height};
        return true;
    }
    static void Place(Window w,IntPtr handle,int x,int y,int width,int height,double k){
        if(!w.IsVisible){
            w.Width=width/k;w.Height=height/k;w.Left=x/k;w.Top=y/k;w.Show();
        }
        SetWindowPos(handle,IntPtr.Zero,x,y,width,height,0x0014);
    }
    void Tick(object sender,EventArgs e){
        if(syncing||disposed)return;
        try{
            if(sender!=null&&!testing&&!fold.IsRunning&&clock.ElapsedMilliseconds>=checkAfter){
                Load();checkAfter=clock.ElapsedMilliseconds+70;
            }
            Sync();
        }catch(Exception ex){Error(ex);Dispose();}
    }
    internal void Sync(){
        if(syncing||disposed)return;
        syncing=true;
        try{Position();}finally{syncing=false;}
    }
    void Reveal(){
        if(released)return;
        if((testing&&GetProp(owner,"Relay.Opening.v2")==IntPtr.Zero)||PostMessage(owner,RevealMessage,IntPtr.Zero,IntPtr.Zero)){
            released=true;warpStep=0;
            if(theme>=9&&showBar)old=new Box();
        }
    }
    void Position(){
        if(!IsWindow(owner)){Dispose();return;}
        Box b;int head;
        if(!GetArea(owner,out b,out head,scale)){Hide();return;}
        bool max=IsZoomed(owner);
        var display=System.Windows.Forms.Screen.FromHandle(owner).Bounds;
        if(b.L==display.Left&&b.T==display.Top&&b.Width==display.Width&&b.Height==display.Height)max=true;
        if(showBar&&!max&&b.Width>=120*scale){
            head=(int)Math.Round(31*scale);

            b.T-=head;
        }
        bool wasParked=parked;
        if(!max&&released&&!fold.IsRunning&&GetProp(owner,Fast)!=IntPtr.Zero){
            if(popup.IsOpen)popup.IsOpen=false;
            parked=true;old=b;return;
        }
        parked=false;
        bool changed=wasParked||hidden||old.L!=b.L||old.T!=b.T||old.R!=b.R||old.B!=b.B||max!=wasMax;
        if(changed){
            if(popup.IsOpen)popup.IsOpen=false;
            int p=(int)Math.Ceiling(PortalArt.Pad*scale);
            if(!max){
                frame.SetRect(new Rect(p/scale,p/scale,b.Width/scale,b.Height/scale),theme,scale);
                Place(rim,rimId,b.L-p,b.T-p,b.Width+2*p,b.Height+2*p,scale);
            }else if(rim.IsVisible)rim.Hide();
            if(head>0&&(theme<9||released||!animate)&&!fold.IsRunning)Place(bar,barId,b.L,b.T,b.Width,head,scale);
            else if(bar.IsVisible)bar.Hide();
            old=b;hidden=false;wasMax=max;
            if(!opened){
                opened=true;
                StartIntro(!max);
            }
            UpdateDrawing(!max);
            if(!max)frame.Step(Phase);
        }
        Grip(head,!max);
        if(wasParked)PostMessage(owner,0x84aa,IntPtr.Zero,rimId);
        if(!released){
            if(max)Reveal();
            else if(frame.Complete){
                // Allow composition to submit the fully open frame first.
                if(completionFrame<0)completionFrame=frame.Renders;
                else if(frame.Renders>completionFrame||!rendering)Reveal();
            }
        }
    }
    public void Dispose(){
        if(disposed)return;
        disposed=true;Grip(0,false);
        if(GetProp(owner,RimProperty)==rimId)RemoveProp(owner,RimProperty);
        tick.Stop();tick.Tick-=Tick;UpdateDrawing(false);audio.Dispose();
        if(motionMap!=null)motionMap.Dispose();
        if(spray!=null)try{spray.Close();}catch(InvalidOperationException){}
        popup.IsOpen=false;
        try{bar.Close();}catch(InvalidOperationException){}
        try{rim.Close();}catch(InvalidOperationException){}
        if(claim!=null){claim.Dispose();claim=null;}
    }
    internal bool IsDone{get{return disposed;}}
    static void Error(Exception ex){
        try{File.WriteAllText(Path.Combine(Path.GetTempPath(),"YingZhou-portal.log"),DateTime.Now.ToString("s")+"\n"+ex);}catch{}
    }

    // A process started by the desktop client owns only this session's artwork.
    // A currently running 1.4.x window can use the same renderer without a reconnect.
    static Process FindMirror(string engine){
        foreach(var p in Process.GetProcessesByName("yingzhou-screen")){
            try{
                if(String.Equals(p.MainModule.FileName,engine,StringComparison.OrdinalIgnoreCase))return p;
            }catch(Exception){}
            p.Dispose();
        }
        return null;
    }
    [STAThread] public static void Main(string[] args){
        int id;
        if(args.Length!=2||!int.TryParse(args[1],out id)||id<=0)return;
        bool follow=args[0]=="--follow";
        if(!follow&&args[0]!="--mirror")return;
        try{
            string engine=Path.Combine(baseDir,"yingzhou-screen.exe");
            string expected=follow?Path.Combine(Directory.GetParent(baseDir.TrimEnd('\\')).FullName,"Richard的门.exe"):engine;
            using(var parent=Process.GetProcessById(id)){
                if(!String.Equals(parent.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase))return;
                bool created;
                using(var mutex=new Mutex(true,@"Local\YingZhou.Portal."+id,out created)){
                    if(!created)return;
                    var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                    PortalHost portal=null;
                    Process child=null;
                    var watch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(60)};
                    watch.Tick+=(s,e)=>{
                        try{
                            if(parent.HasExited){app.Shutdown();return;}
                            if(child!=null&&child.HasExited){
                                if(portal!=null){portal.Dispose();portal=null;}
                                child.Dispose();child=null;
                            }
                            if(portal!=null&&!portal.IsDone)return;
                            if(portal!=null){portal.Dispose();portal=null;if(!follow){app.Shutdown();return;}}
                            if(follow&&child==null)child=FindMirror(engine);
                            var mirror=follow?child:parent;
                            if(mirror==null)return;
                            mirror.Refresh();
                            var h=mirror.MainWindowHandle;
                            int pid;
                            if(h==IntPtr.Zero||GetWindowThreadProcessId(h,out pid)==0||pid!=mirror.Id)return;
                            portal=new PortalHost(h,false);
                        }catch(InvalidOperationException){app.Shutdown();}
                        catch(Exception ex){Error(ex);app.Shutdown();}
                    };
                    watch.Start();app.Run();
                    watch.Stop();
                    if(portal!=null)portal.Dispose();
                    if(child!=null)child.Dispose();
                }
            }
        }catch(ArgumentException){}catch(InvalidOperationException){}catch(Exception ex){Error(ex);}
    }

    sealed class FrameSurface:FrameworkElement {
        Rect b;int skin=-1;double phase,dpi;
        BitmapSource shell;
        public PortalArt.Trail LocalTrail;
        public double TrailX,TrailY;
        public int Renders;
        public bool Complete,Cleared;
        public double ExitTime=-1;
        Rect baked;
        DispatcherTimer settle;
        public void SetRect(Rect rect,int id,double k){
            if(rect==b&&id==skin&&dpi==k)return;
            b=rect;dpi=k;
            if(skin!=id||shell==null){Skin(id);return;}
            // Reuse the previous static layer during a live resize. Only
            // rasterise the detailed stonework once the size settles.
            if(settle==null){
                settle=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(105)};
                settle.Tick+=(s,e)=>{settle.Stop();shell=null;InvalidateVisual();};
            }
            settle.Stop();settle.Start();InvalidateVisual();
        }
        // Stretch only along each edge. The corners and the grip thickness
        // stay at their original DPI while a new full-resolution shell bakes.
        void DrawShell(DrawingContext d){
            double w=b.Width+2*b.Left,h=b.Height+2*b.Top;
            if(b==baked){d.DrawImage(shell,new Rect(0,0,w,h));return;}
            double[] xs={0,b.Left,b.Right,w},ys={0,b.Top,b.Bottom,h};
            double[] bx={0,baked.Left,baked.Right,baked.Right+baked.Left};
            double[] by={0,baked.Top,baked.Bottom,baked.Bottom+baked.Top};
            for(int i=0;i<3;i++)for(int j=0;j<3;j++){
                if(i==1&&j==1)continue;
                double sx=(xs[i+1]-xs[i])/(bx[i+1]-bx[i]);
                double sy=(ys[j+1]-ys[j])/(by[j+1]-by[j]);
                d.PushClip(new RectangleGeometry(new Rect(xs[i],ys[j],xs[i+1]-xs[i],ys[j+1]-ys[j])));
                d.DrawImage(shell,new Rect(xs[i]-bx[i]*sx,ys[j]-by[j]*sy,bx[3]*sx,by[3]*sy));
                d.Pop();
            }
        }
        public void Skin(int n){Complete=Cleared=false;skin=n;shell=null;InvalidateVisual();}
        public void Step(double t){phase=t;Cleared=false;InvalidateVisual();}
        public void Prepare(){
            if(b.Width<=0||b.Height<=0||skin<0)return;
            if(shell==null){
                var v=new DrawingVisual();
                using(var dc=v.RenderOpen())PortalArt.Paint(dc,b,skin,0,true,false);
                int width=(int)Math.Round((b.Right+b.Left)*dpi),height=(int)Math.Round((b.Bottom+b.Top)*dpi);
                if(width<=0||height<=0||((long)width*height)>20000000)return;
                var img=new RenderTargetBitmap(width,height,96*dpi,96*dpi,PixelFormats.Pbgra32);
                img.Render(v);img.Freeze();shell=img;baked=b;
            }
        }
        protected override void OnRender(DrawingContext d){
            if(b.Width<=0||b.Height<=0||ActualWidth<=1||ActualHeight<=1||skin<0)return;
            Prepare();
            if(shell==null)return;
            Renders++;
            if(ExitTime>=0&&skin>=9){PortalArt.ExitEffect(d,b,skin,ExitTime);return;}
            Complete=PortalArt.DrawOpening(d,b,skin,phase,()=>DrawShell(d),ExitTime);
            Cleared=phase>=PortalArt.CurtainEnd(skin);
            if(LocalTrail!=null&&LocalTrail.Active){
                d.PushTransform(new TranslateTransform(b.Left-TrailX,b.Top-TrailY));
                LocalTrail.PaintScene(d);d.Pop();
            }
            var kit=DoorKit.Active;
            if(kit!=null&&kit.Skin==skin){
                d.PushOpacity(Math.Max(0,Math.Min(1,phase/Math.Max(.1,PortalArt.Duration(skin)))));
                kit.Draw(d,b,phase);d.Pop();
            }
        }
    }
    sealed class Caption:FrameworkElement{
        readonly PortalHost host;
        int hover,down;
        Point start;
        public Caption(PortalHost p){host=p;Focusable=false;}
        int Hit(double x){
            double w=ActualWidth,b=PortalArt.ControlWidth(w);
            if(x>=w-b)return 4;if(x>=w-2*b)return 3;if(x>=w-3*b)return 2;
            if(x<PortalArt.MenuWidth(w))return 1;
            return 0;
        }
        protected override void OnRender(DrawingContext dc){PortalArt.Header(dc,ActualWidth,ActualHeight,host.theme,hover);}
        protected override void OnMouseMove(MouseEventArgs e){
            Point p=e.GetPosition(this);
            if(IsMouseCaptured&&down<2&&e.LeftButton==MouseButtonState.Pressed&&(p-start).Length>3){
                ReleaseMouseCapture();down=-1;host.Drag();return;
            }
            int n=Hit(p.X);
            if(n!=hover){hover=n;Cursor=n==0?Cursors.SizeAll:Cursors.Hand;InvalidateVisual();}
        }
        protected override void OnMouseLeave(MouseEventArgs e){hover=0;InvalidateVisual();}
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e){
            start=e.GetPosition(this);down=Hit(start.X);e.Handled=true;
            if(e.ClickCount==2&&down==0){host.Action(3);down=-1;return;}
            CaptureMouse();
        }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){
            var p=e.GetPosition(this);int action=down;down=-1;
            if(!IsMouseCaptured)return;
            ReleaseMouseCapture();
            if(p.Y>=0&&p.Y<ActualHeight&&p.X>=0&&p.X<ActualWidth&&Hit(p.X)==action)host.Action(action);
            e.Handled=true;
        }
        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e){host.ToggleMenu();e.Handled=true;}
    }
    internal sealed class Picks:FrameworkElement{
        readonly PortalHost host;
        public int Hover=-1;
        static readonly int[] order=PortalArt.Order;
        public const int W=384;
        internal static readonly int More=(int)Math.Ceiling(order.Length/3.0)*83-249;
        public static readonly int H=346+More;
        public Picks(PortalHost p){host=p;Width=W;Height=H;Focusable=false;}
        static Rect TileBox(int i){return new Rect(13+i%3*122,42+i/3*83,114,76);}
        internal static int Hit(Point p){
            for(int i=0;i<order.Length;i++)if(TileBox(i).Contains(p))return order[i];
            if(p.Y>=294+More&&p.Y<343+More)return p.X<180?MotionItem:SoundItem;
            return -1;
        }
        static void Toggle(DrawingContext d,int theme,int x,bool enabled){
            PortalArt.R(d,enabled?PortalArt.Accent[theme]:"454658",x,307,37,21,11);
            PortalArt.R(d,enabled?"201D2C":"F9F9FF",x+(enabled?19:3),310,15,15,8);
        }
        internal static void Draw(DrawingContext d,int theme,bool animate,int hover,bool sound=true){
            PortalArt.R(d,"303846",0,0,W,H,16);PortalArt.R(d,"171B25",1,1,W-2,H-2,13);
            PortalArt.Text(d,"投屏外观",15,22,15,"FFF7F1",true);

            for(int j=0;j<order.Length;j++){
                int n=order[j];PortalArt.Tile(d,TileBox(j),n,theme==n,hover==n);
            }
            d.PushTransform(new TranslateTransform(0,More));
            PortalArt.Line(d,"39383E",1,15,294,369,294);
            PortalArt.Text(d,"动态特效",16,317,13,"E8E9F3");
            Toggle(d,theme,122,animate);
            PortalArt.Line(d,"39383E",1,180,307,180,328);
            PortalArt.Text(d,"传送门音效",205,317,13,"E8E9F3");
            Toggle(d,theme,331,sound);d.Pop();
        }
        protected override void OnRender(DrawingContext d){
            Draw(d,host.theme,host.animate,Hover,host.sound);
        }
        protected override void OnMouseMove(MouseEventArgs e){
            int h=Hit(e.GetPosition(this));
            if(h!=Hover){Hover=h;Cursor=h>=0?Cursors.Hand:Cursors.Arrow;InvalidateVisual();}
        }
        protected override void OnMouseLeave(MouseEventArgs e){Hover=-1;InvalidateVisual();}
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e){host.Pick(Hit(e.GetPosition(this)));e.Handled=true;}
    }
}
