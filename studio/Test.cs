using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Reflection;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Linq;
internal static class Check {
 [STAThread]static void Main(string[] args){
    if(args.Contains("hint-host")){Studio.RunFixture();return;}
    try{new Studio().Check(args);}catch(Exception ex){File.WriteAllText(args.Contains("overlay")?"overlay.log":args.Contains("panel")?"panel.log":args.Contains("session")?"session.log":"check.log",ex.ToString());Environment.Exit(1);}
 }
}
internal sealed partial class Studio {
 void Dump(FrameworkElement el,string name){
    w.UpdateLayout();var b=new RenderTargetBitmap((int)el.ActualWidth,(int)el.ActualHeight,96,96,PixelFormats.Pbgra32);
    b.Render(el);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(b));
    using(var f=File.Create(name+".png"))png.Save(f);
 }
 internal void Check(string[] args){
    if(args.Contains("offline")){
        if(args.Length!=1)throw new Exception("offline test cannot run device tests");
        Bridge.Bin=Path.GetFullPath("fixtures");
        PortalHost.Prefs=Path.Combine(Bridge.Bin,"portal-offline.txt");
        File.WriteAllText(PortalHost.Prefs,"7,1,0,0");
        DoorKit.Folder=Path.Combine(Bridge.Bin,"kits35");
        DoorType.Preference=Path.Combine(Bridge.Bin,"typeface-"+Guid.NewGuid().ToString("N")+".txt");
        Bridge.Config=Path.Combine(Bridge.Bin,"richard-test-prefs.txt");
        File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"usb");
    }
    new Application();System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext());startFiles=new string[0];
    using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(f);
    Build();loading=true;automatic.IsChecked=false;
    if(args.Contains("overlay")){CheckHint();return;}
    if(args.Contains("session")){CheckSession(args.Contains("panel"));return;}
    var deviceTest=new Device();
    const string prompt="  mKeyguardOccluded=false\r\nisPrimaryBouncerShowingOrWillBeShowing=true\nisAlternateBouncerShowing=false\nmBouncerVisible=true\nshadeFocused=true\n";
    if(!Bridge.PromptReported(prompt)||Bridge.PromptReported(prompt+"mBouncerVisible=false")
        ||Bridge.PromptReported(prompt.Replace("shadeFocused=true","shadeFocused=false"))
        ||Bridge.PromptReported(prompt.Replace("mKeyguardOccluded=false","mKeyguardOccluded=true"))
        ||Bridge.PromptReported(prompt.Replace("mBouncerVisible=true",""))||Bridge.PromptReported(""))
        throw new Exception("ambiguous system UI status");
    Bridge.ParseScreen(deviceTest,"  mWakefulness=Dozing\n    showing=true\n secure=true");
    if(deviceTest.Locked!=true||deviceTest.Sleeping!=true||!deviceTest.ScreenHint.Contains("休眠"))throw new Exception("sleep");
    Bridge.ParseScreen(deviceTest,"  mWakefulness=Awake\n    mIsShowing=true\n secure=true");
    if(deviceTest.Locked!=true||deviceTest.Sleeping!=false||!deviceTest.ScreenHint.Contains("锁屏"))throw new Exception("lock");
    Bridge.ParseScreen(deviceTest,"  mWakefulness=Awake\n    showing=false\n secure=true");
    if(deviceTest.Locked!=false||deviceTest.Sleeping!=false)throw new Exception("unlocked");
    Bridge.ParseScreen(deviceTest,"secure=true");
    if(deviceTest.Locked!=null||deviceTest.Sleeping!=null)throw new Exception("unknown");
    Bridge.ParseScreen(deviceTest,"mWakefulness=Awake\nshowing=false\nmIsShowing=true");
    if(deviceTest.Locked!=true||CanAct(deviceTest))throw new Exception("conflicting keyguard reports");
    if(!MirrorArgs("test").Contains("--hwdec=disabled"))throw new Exception("luma buffer missing");
    string flags=MirrorArgs("test");
    if(!flags.Contains("--window-borderless")||!flags.Contains("--keep-active")||!flags.Contains("--keyboard=uhid")||!flags.Contains("--no-power-on")
        ||flags.Contains("--turn-screen-off")||flags.Contains("--power-off-on-close"))throw new Exception("unexpected default power or keyboard options");
    var screen=(Grid)w.Content;
    screen.Measure(new Size(798,536));screen.Arrange(new Rect(0,0,798,536));screen.UpdateLayout();
    FitHome(798,536);Dump(screen,"empty");var mark=Get<Border>("Brand");var ico=new RenderTargetBitmap(152,152,384,384,PixelFormats.Pbgra32);ico.Render(mark);
    var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(ico));using(var f=File.Create("icon.png"))enc.Save(f);
    devices=Bridge.Find();current=devices.FirstOrDefault(d=>d.Ready);
    if(Ready()){Bridge.Update(current);Bridge.Screen(current);State();}
    for(int i=0;i<pages.Length;i++){Page(i);screen.Measure(new Size(798,536));screen.Arrange(new Rect(0,0,798,536));screen.UpdateLayout();Dump(screen,"p"+i);}
    if(Ready()&&current.Name!=null&&Get<TextBlock>("Phone").Text!=current.Name)throw new Exception("wrong model on home");
    if(args.Contains("offline")){
        if(current.Name!="Pixel 9 Pro"||current.Info!="Android 16   ·   电量 65%")throw new Exception("market model + battery "+current.Name+" "+current.Info);
        var example=new Device{ListedModel="Example Tablet"};
        Bridge.ParseDetails(example,"ro.vendor.oplus.market.name=真我GT Neo5\nro.product.model=EX1234\nro.build.version.release=15\nlevel: 19");
        if(example.Name!="真我 GT Neo5"||!example.Info.Contains("19%"))throw new Exception("model display "+example.Name);
        Bridge.ParseDetails(example,"ro.product.marketname=unknown\nro.product.model=AB1234\nro.product.brand=Example\nlevel: 0");
        if(example.Name!="Example AB1234"||!example.Info.Contains("0%"))throw new Exception("model fallback");
        Bridge.ParseDetails(example,"ro.product.model=null");
        if(example.Name!="Example Tablet")throw new Exception("listed fallback");
        Page(0);
        var actual=current.Name;
        current.Name="Android Tablet Professional Edition 12.4";State();FitHome(680,512);
        if(Get<TextBlock>("Phone").FontSize>30||Get<TextBlock>("Phone").ToolTip.ToString()!=current.Name)throw new Exception("long model");
        current.Name=actual;State();
    }
    for(int i=0;i<3;i++){
        Page(i);FitHome(880,608);
        screen.Measure(new Size(880,608));screen.Arrange(new Rect(0,0,880,608));screen.UpdateLayout();Dump(screen,"new"+i);
    }
    Page(0);FitHome(680,512);screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();Dump(screen,"small");
    if(args.Contains("offline")){
        if(Get<Image>("Horizon").Source==null)throw new Exception("missing artwork");
        if(typeNames.Count<3||!DoorType.Styled)throw new Exception("font defaults");
        var heading=Get<TextBlock>("Phone");
        var typefaces=heading.FontFamily.GetTypefaces();
        if(!typefaces.Any(tf=>tf.FontFamily.Source.Contains("Smiley")))throw new Exception("missing bundled font");
        try{
            typeChoice.SelectedIndex=1;
            if(!w.FontFamily.Source.Contains("Smiley")||File.ReadAllText(DoorType.Preference)!="smiley")throw new Exception("custom typeface");
            Page(0);FitHome(960,614);screen.Measure(new Size(960,614));screen.Arrange(new Rect(0,0,960,614));screen.UpdateLayout();Dump(screen,"all-smiley");
            Page(2);FitHome(680,512);screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();Dump(screen,"small-settings");
            typeChoice.SelectedIndex=2;
            if(!heading.FontFamily.Source.Contains("YaHei"))throw new Exception("font switch");
            typeChoice.SelectedIndex=0;
            if(!DoorType.Styled||File.ReadAllText(DoorType.Preference)!="studio")throw new Exception("restore default");
            File.WriteAllText("type-test.log","OK  "+String.Join("  /  ",typeNames.Select(DoorType.Label)));
        }finally{File.Delete(DoorType.Preference);}
        Page(2);
        for(int tab=0;tab<5;tab++){
            ShowSection(tab);FitHome(960,614);
            screen.Measure(new Size(960,614));screen.Arrange(new Rect(0,0,960,614));screen.UpdateLayout();
            Dump(screen,"settings34-"+tab);
        }
        ShowSection(4);FitHome(680,512);
        screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();
        var tributePanel=(StackPanel)((Border)panes[4].Children[panes[4].Children.Count-1]).Child;
        var worksPanel=(WrapPanel)tributePanel.Children[1];
        if(worksPanel.Children.Count!=(PortalArt.Names.Length>9?10:9))throw new Exception("about credits missing");
        foreach(TextBlock name in worksPanel.Children)
            if(name.TranslatePoint(new Point(name.ActualWidth,0),worksPanel).X>worksPanel.ActualWidth+1)
                throw new Exception("about credits overflow");
        Dump(screen,"about-compact");
        ShowSection(1);FitHome(680,512);
        if(args.Contains("offline")){
            if(appearance.View.Children.Count!=PortalArt.Order.Length)throw new Exception("door tiles missing");
            if(PortalArt.Order.Length>9){
                for(int n=9;n<PortalArt.Order.Length;n++){
                    var card=(Button)appearance.View.Children[n];
                    card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if(appearance.selected!=PortalArt.Order[n]||!PortalHost.ReadStyle().StartsWith(PortalArt.Order[n]+","))throw new Exception("local selection failed");
                    if(appearance.FireChoices.Visibility==Visibility.Visible)throw new Exception("fire buttons leaked");
                }
                screen.Measure(new Size(880,670));screen.Arrange(new Rect(0,0,880,670));screen.UpdateLayout();
                Directory.CreateDirectory("study37");Dump(screen,"study37/local-reel");
            }
            appearance.Pick(0);
            if(appearance.FireChoices.Visibility!=Visibility.Visible)throw new Exception("missing entrance selector");
            var choices=(System.Windows.Controls.Primitives.UniformGrid)appearance.FireChoices.Child;
            for(int index=0;index<3;index++){
                var button=(Button)choices.Children[index];
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(PortalHost.ReadFire(PortalHost.ReadStyle())!=index)throw new Exception("style save failed");
            }
            screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();
            Directory.CreateDirectory("study37");Dump(screen,"study37/settings");
            appearance.Pick(7);
            if(appearance.FireChoices.Visibility!=Visibility.Collapsed)throw new Exception("selector leaked");
            appearance.Pick(0);appearance.Refresh();
            if(PortalArt.FireStyle!=2)throw new Exception("style lost");
            ((Button)choices.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            appearance.Pick(7);
        }
        screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();
        Dump(screen,"small-workshop35");
        ShowSection(0);FitHome(960,614);
        if(Environment.GetEnvironmentVariable("RICHARD_SIZE_PREVIEW")=="1"){
            Directory.CreateDirectory("richard/scale34");
            int[] sizes={78,35,100,78};
            int start=openingSize;
            for(int frame=0;frame<210;frame++){
                int segment=Math.Min(frame/70,2);
                double u=Math.Max(0,Math.Min(1,(frame-segment*70-10)/48.0));
                u=.5-.5*Math.Cos(u*Math.PI);
                sizeView.Value=Math.Round(sizes[segment]+(sizes[segment+1]-sizes[segment])*u);
                screen.UpdateLayout();Dump(screen,"richard/scale34/s"+frame.ToString("D4"));
            }
            sizeView.Value=start;
        }
        if(endCast.Visibility!=Visibility.Collapsed||P("HeroButtons").Children.Count!=2)throw new Exception("idle buttons");
        using(var fake=new Process()){
            mirror=fake;mirrored=current;mirroringId=current.Id;State();Page(0);
            foreach(int wide in new[]{680,960}){
                int high=wide==680?512:614;FitHome(wide,high);screen.Measure(new Size(wide,high));
                screen.Arrange(new Rect(0,0,wide,high));screen.UpdateLayout();Dump(screen,"home34-"+wide);
            }
            mirror=null;mirrored=null;mirroringId=null;State();
        }
        string originalConfig=Bridge.Config;
        Bridge.Config=Path.Combine(Bridge.Bin,Guid.NewGuid().ToString());
        try{
            ReadWindow();
            if(pinCast.IsChecked!=true||openingSize!=78||!MirrorArgs("fixture").Contains("--always-on-top"))throw new Exception("default pin");
            using(var owner=Fixture()){
                mirror=owner;mirrored=current;mirroringId=current.Id;
                try{
                    State();
                    foreach(bool pin in new[]{true,false,true}){
                        pinCast.IsChecked=pin;ApplyPin(owner);Pump(30);
                        if(((GetWindowLong(owner.MainWindowHandle,-20)&8)!=0)!=pin)throw new Exception("owner pin");
                    }
                    endCast.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    endCast.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    for(int spin=0;spin<60&&!owner.HasExited;spin++)Pump(30);
                    if(!owner.HasExited||closing||!stoppingCast||endCast.IsEnabled)throw new Exception("close only mirror");
                }finally{mirror=null;mirrored=null;mirroringId=null;stoppingCast=false;State();}
            }
            var probe=new Window {ShowInTaskbar=false,ShowActivated=false};
            var handle=new System.Windows.Interop.WindowInteropHelper(probe).EnsureHandle();
            try{
                foreach(bool pin in new[]{true,false}){
                    if(!PinWindow(handle,pin)||((GetWindowLong(handle,-20)&8)!=0)!=pin)throw new Exception("native pin");
                    foreach(int pct in new[]{35,78,100}){
                        sizeView.Value=pct;pinCast.IsChecked=pin;
                        loading=false;SaveWindow();loading=true;
                        pinCast.IsChecked=!pin;openingSize=0;ReadWindow();
                        var psi=new ProcessStartInfo{UseShellExecute=false};ApplyStartSize(psi);
                        if(psi.EnvironmentVariables["YZ_INITIAL_PERCENT"]!=pct.ToString()||MirrorArgs("fixture").Contains("--always-on-top")!=pin)throw new Exception("window prefs");
                    }
                }
            }finally{probe.Close();}
        }finally{loading=true;File.Delete(WindowFile);Bridge.Config=originalConfig;ReadWindow();sizeView.Value=openingSize;}
        for(int page=0;page<3;page++){
            Page(page);FitHome(960,614);
            screen.Measure(new Size(960,614));screen.Arrange(new Rect(0,0,960,614));screen.UpdateLayout();
            Dump(screen,"door"+page);
        }
        Page(0);screen.UpdateLayout();
        if(screen.Clip==null||screen.Clip.FillContains(new Point(1,1)))throw new Exception("rounded corners");
        HomeStep(.22);screen.UpdateLayout();Dump(screen,"entering");
        if(P("HeroContent").Opacity<=0||P("HeroContent").Opacity>=1||curtain==null)throw new Exception("entrance tween");
        FinishHome();
        if(curtain!=null||P("HeroContent").Opacity!=1||dockLift.Y!=0)throw new Exception("animation cleanup");
        Directory.CreateDirectory("richard");
        bool movies=Environment.GetEnvironmentVariable("RICHARD_PREVIEW")=="1";
        if(movies)Directory.CreateDirectory("richard/homes");
        for(int i=0;i<DesignCount;i++){
            ChangeDesign(i);
            State();FitHome(960,614);
            screen.Measure(new Size(960,614));screen.Arrange(new Rect(0,0,960,614));screen.UpdateLayout();
            if(Get<Image>("Horizon").Source==null||Get<Image>("Mark").Source==null)throw new Exception("missing design "+i);
            Dump(screen,"richard/home"+i);
            HomeStep(.24);screen.UpdateLayout();Dump(screen,"richard/step"+i);FinishHome();
            if(i==BlackHole){
                liveLens.Sample(0);
                var sample0=new int[1440*900];var sample1=new int[1440*900];
                ((BitmapSource)Get<Image>("Horizon").Source).CopyPixels(sample0,1440*4,0);
                liveLens.Sample(.82);
                ((BitmapSource)Get<Image>("Horizon").Source).CopyPixels(sample1,1440*4,0);
                int moving=0;
                for(int j=0;j<sample0.Length;j++)if(Math.Abs((sample0[j]&255)-(sample1[j]&255))>8)moving++;
                if(moving<30000||liveLens.Presented<2)throw new Exception("disk not flowing "+moving);
                File.WriteAllText("lens-test.log",moving+" blue-channel differences > 8");
                screen.UpdateLayout();Dump(screen,"richard/home10");
            }
            if(i==BlackHole&&Environment.GetEnvironmentVariable("RICHARD_LENS")=="1"){
                Directory.CreateDirectory("richard/lens32");
                for(int frame=0;frame<360;frame++){
                    liveLens.Sample(frame/60.0);
                    HomeStep(Math.Min(1,frame/73.2));screen.UpdateLayout();
                    Dump(screen,"richard/lens32/h"+frame.ToString("D4"));
                }
                FinishHome();
            }
            if(movies&&i<10){
                for(int frame=0;frame<43;frame++){
                    if(embers!=null)embers.InvalidateVisual();
                    HomeStep(Math.Min(1,frame/28.2));screen.UpdateLayout();
                    Dump(screen,"richard/homes/f"+(i*43+frame).ToString("D4"));
                }
                FinishHome();
            }
            FitHome(680,512);screen.Measure(new Size(680,512));screen.Arrange(new Rect(0,0,680,512));screen.UpdateLayout();
            Dump(screen,"richard/tiny"+i);
        }
        markId=5;transitionId=6;Remember();
        styleId=markId=transitionId=0;LoadDesign();
        if(styleId!=BlackHole||markId!=5||transitionId!=6)throw new Exception("independent settings");
        ChangeDesign(BlackHole);File.Delete(designPath);
        FitHome(960,614);screen.Measure(new Size(960,614));screen.Arrange(new Rect(0,0,960,614));screen.UpdateLayout();
    }
    var sample=Assembly.GetExecutingAssembly().Location;
    if(Studio.ReadDrop("TAG:"+sample,"TAG:")!=sample||Studio.ReadDrop("BAD:"+sample,"TAG:")!=null)throw new Exception("drop");
    if(Bridge.Address("192.168.2.2:12345")!="192.168.2.2:12345")throw new Exception("address");
    foreach(string bad in new[]{"1.2.3.4:0","1.2.3.4:70000","bad","127.0.0.1:1;test"}){try{Bridge.Address(bad);throw new Exception("accepted "+bad);}catch(IOException){}}
    if(Bridge.Destination("x.APK")!="安装应用"||Bridge.Destination("x.jpg")!="图片"||Bridge.Destination("x.mp4")!="视频")throw new Exception("router");
    if(args.Contains("usb")&&Ready()){
        var id=current.Id;
        string f="Richard的门测试 空格'"+Guid.NewGuid().ToString("N")+".txt";
        File.WriteAllText(f,"transfer verified");
        try{
            if(Bridge.Send(id,f)!="已存入下载")throw new Exception("transfer");
            var remote="/sdcard/Download/"+f;
            try{
                if(Bridge.Run(Bridge.SelectDevice(id)+"shell cat "+Bridge.Q("'"+remote.Replace("'","'\\''")+"'"))!="transfer verified")throw new Exception("verification");
                try{Bridge.Send(id,f);throw new Exception("overwrote file");}catch(IOException ex){if(!ex.Message.Contains("同名"))throw;}
            }finally{Bridge.Run(Bridge.SelectDevice(id)+"shell rm -f "+Bridge.Q("'"+remote.Replace("'","'\\''")+"'"));}
        }finally{File.Delete(f);}
        using(var p=Process.Start(Bridge.StartInfo("yingzhou-screen.exe",MirrorArgs(id).Replace(" --keep-active","").Replace(" --keyboard=uhid","")+" --no-control --time-limit=2 --window-x=-4000"))){
          p.BeginOutputReadLine();var err=p.StandardError.ReadToEndAsync();p.WaitForExit();
          if(p.ExitCode!=0)throw new Exception("video "+err.Result);
          File.WriteAllText("stream.log",err.Result);
        }
    }
    string real=Ready()?current.Name:"offline";
    Bridge.Bin=Path.GetFullPath("fixtures");
    SetState("noauth");if(Ready()||!Get<TextBlock>("Phone").Text.Contains("调试"))throw new Exception("unauthorized "+Get<TextBlock>("Phone").Text+" "+Bridge.Run("devices -l")+" "+Get<TextBlock>("ToastText").Text);
    SetState("usb");if(!Ready()||current.Wireless)throw new Exception("connect");
    CheckControlState();
    if(args.Contains("offline"))CheckTransit();
    string trace=Path.Combine(Bridge.Bin,"calls.txt");
    File.WriteAllText(trace,"");
    Bridge.PrepareDisplay("fixture001");
    if(File.ReadAllText(trace)!="")throw new Exception("disturbed active phone");
    File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"sleep");
    var locked=Bridge.PrepareDisplay("fixture001");
    if(locked.Locked!=true||locked.Sleeping!=false||File.ReadAllText(trace)!="wake,system,")throw new Exception("wake flow");
    File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"trusted");
    var trusted=Bridge.PrepareDisplay("fixture001");
    if(trusted.Locked!=false||File.ReadAllText(trace)!="wake,system,system,")throw new Exception("trusted");
    File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"usb");
    // Test a real WPF click against a stub mirror, with no access to a device.
    var stub=Path.Combine(Bridge.Bin,"yingzhou-screen.exe");
    File.Copy(Path.Combine(Bridge.Bin,"adb.exe"),stub,true);
    File.WriteAllText(trace,"");
    File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"sleep");
    Page(0);
    cast.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    if(!waking||cast.IsEnabled)throw new Exception("cast button did not start");
    cast.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for(int i=0;i<140&&(waking||mirror!=null);i++)Pump(50);
    if(waking||mirror!=null||!cast.IsEnabled||File.ReadAllText(trace)!="wake,system,cast,")
        throw new Exception("duplicate or missing cast "+File.ReadAllText(trace));
    SetState("none");if(Ready())throw new Exception("disconnect");
    SetState("usb");if(!Ready())throw new Exception("reconnect");
    if(File.ReadAllText(trace)!="wake,system,cast,")throw new Exception("spurious wake on USB reconnect");
    SetState("none");
    pairAddr.Text="192.168.1.5:44444";code.Password="123456";Network(true);AwaitIdle();
    if(!pairInfo.Text.Contains("配对成功")||code.Password!="")throw new Exception(pairInfo.Text);
    connAddr.Text="192.168.1.5:40000";Network(false);AwaitIdle();
    if(!Ready()||!current.Wireless)throw new Exception(connectInfo.Text);
    if(Get<TextBlock>("Phone").Text!="Pixel Tablet")throw new Exception("stale model after switch "+Get<TextBlock>("Phone").Text);
    if(args.Contains("offline"))CheckCorners();
    File.WriteAllText("check.log","OK two devices, file receive and send, no overwrite, scoped close, kit import, pin, saved sizes, close only mirror, 11 scenes, marks, entries, separate preferences, model, switch, radius, gradient / "+real+" / WPF click, duplicate click suppressed, wake, system prompt, focus return, stale focus, trusted, lock, sleep, unknown, black, resume, physical panel, stale session, simulated authorization, unplug, reconnect, pair and connect OK");
 }
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int x,int y,int r,int b);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int GetWindowRgn(IntPtr h,IntPtr region);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool PtInRegion(IntPtr region,int x,int y);
 [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr value);
 void CheckCorners(){
    w.ShowActivated=false;w.ShowInTaskbar=false;w.WindowStartupLocation=WindowStartupLocation.Manual;
    w.Left=-15000;w.Top=-15000;w.Show();Pump(120);
    var h=new System.Windows.Interop.WindowInteropHelper(w).Handle;
    IntPtr test=CreateRectRgn(0,0,1,1);
    try{
        if(GetWindowRgn(h,test)==0||PtInRegion(test,0,0)||!PtInRegion(test,110,100))throw new Exception("native window corners");
        w.Width=760;
        for(int j=0;j<40&&entrance.IsRunning;j++)Pump(40);
        Pump(80);
        if(entrance.IsRunning||curtain!=null||GetWindowRgn(h,test)==0||PtInRegion(test,0,0))throw new Exception("window after resize / entrance");
        if(styleId==BlackHole&&appearance.Animating&&SystemParameters.ClientAreaAnimation){
            int count=liveLens.Presented;Pump(460);
            if(liveLens.Presented<count+3)throw new Exception("inactive window lost its live disk");
            Page(2);Pump(90);int still=liveLens.Presented;Pump(150);
            if(still!=liveLens.Presented)throw new Exception("background was not paused");
            Page(0);Pump(280);
            if(liveLens.Presented<=still)throw new Exception("background failed to restart");
            File.AppendAllText("lens-test.log","; presentation + pause + resume OK");
        }
        SetState("dual");OpenPocket();Pump(900);
        if(pocket==null)throw new Exception("receiver UI");
        Dump((FrameworkElement)pocket.Content,"pocket35");pocket.Close();
    }finally{DeleteObject(test);w.Close();}
 }
 void CheckTransit(){
    string path=Path.Combine(Bridge.Bin,"delivered");File.Delete(path);
    SetState("dual");
    if(devices.Count!=2)throw new Exception("dual discovery");
    var source=devices[0];var target=devices[1];
    var found=Browse(source.Id,"/sdcard/Download");
    if(found.Count!=2||!found[0].folder||found[1].name!="合照 2.png")throw new Exception("listing "+found.Count+" "+string.Join(" / ",found.Select(x=>x.name)));
    var job=ReceiveFile(source,found[1]);
    for(int n=0;n<120&&!job.IsCompleted;n++)Pump(50);
    if(!job.IsCompleted)throw new Exception("pull timeout");
    string local=job.GetAwaiter().GetResult();
    if(!OriginatesHere(local,source.Id)||OriginatesHere(local,target.Id))throw new Exception("source mapping");
    SendFiles(new[]{local},target);
    for(int n=0;n<120&&(busy||refreshing);n++)Pump(50);
    if(!File.Exists(path)||File.ReadAllText(path)!="fixture002:fixture-payload-612"||busy)throw new Exception("relay to 2nd device "+queueInfo.Text);
    bool protectedName=false;
    try{Bridge.Send(target.Id,local);}catch(IOException ex){protectedName=ex.Message.Contains("同名");}
    if(!protectedName)throw new Exception("would replace another file");
    PurgePocket();if(File.Exists(local))throw new Exception("file cleanup");File.Delete(path);
    using(var left=Fixture())using(var right=Fixture()){
        mirror=left;mirrored=source;mirroringId=source.Id;additional.Add(target.Id,right);
        current=target;State();
        if(Casts().Length!=2||CastFor(source)!=left||CastFor(target)!=right||endCast.Visibility!=Visibility.Visible)throw new Exception("pair routing");
        RequestEndCast();
        for(int i=0;i<80&&!right.HasExited;i++)Pump(25);
        if(!right.HasExited||left.HasExited)throw new Exception("ended wrong device");
        additional.Clear();stoppingCast=false;current=source;State();
        RequestEndCast();
        for(int i=0;i<80&&!left.HasExited;i++)Pump(25);
        if(!left.HasExited)throw new Exception("close original");
        mirror=null;mirrored=null;mirroringId=null;stoppingCast=false;State();
    }
    SetState("usb");
    var sample=DoorKit.Import(Path.Combine(DoorType.Assets,"萤火海.door"));
    DoorKit.Select(sample);DoorKit.Active=null;DoorKit.Sync();
    if(DoorKit.Active==null||DoorKit.Active.Name!="萤火海"||DoorKit.Active.Sound==null)throw new Exception("kit restore");
    var visual=new DrawingVisual();using(var dc=visual.RenderOpen())DoorKit.Active.Draw(dc,new Rect(40,40,272,556),.56);
    var pic=new RenderTargetBitmap(352,636,96,96,PixelFormats.Pbgra32);pic.Render(visual);
    byte[] center=new byte[272*556*4];pic.CopyPixels(new Int32Rect(40,40,272,556),center,272*4,0);
    if(center.Any(x=>x!=0))throw new Exception("kit covered the screen");
    var file=new PngBitmapEncoder();file.Frames.Add(BitmapFrame.Create(pic));using(var output=File.Create("kit35.png"))file.Save(output);
    DoorKit.Select(null);UpdateKits();
    bool blocked=false;using(var stream=new MemoryStream()){
        using(var zip=new System.IO.Compression.ZipArchive(stream,System.IO.Compression.ZipArchiveMode.Create,true))zip.CreateEntry("../oops.ps1");
        try{DoorKit.Load(stream.ToArray());}catch(InvalidDataException){blocked=true;}
    }
    if(!blocked)throw new Exception("unsafe kit");
    SetState("locked");
    bool locked=false;try{Browse(source.Id,"/sdcard/Download");}catch(IOException){locked=true;}
    if(!locked)throw new Exception("locked browsing");
    SetState("usb");
 }
 void CheckControlState(){
    using(var host=new Process()){
        // No OS window and no real phone: feed only synthetic protocol messages.
        mirror=host;mirrored=current;mirroringId=current.Id;
        ResetControl();
        if(CanAct(current))throw new Exception("missing handshake");
        ReceiveStatus(host,"[server] YZ_GUARD UNLOCKED");
        if(CanAct(current))throw new Exception("no video yet");
        ReceiveStatus(host,"YZ_FRAME VISIBLE");
        if(CanAct(current))throw new Exception("no acknowledgement");
        ReceiveStatus(host,"YZ_CONTROL READY");
        State();
        if(!CanAct(current)||P("HeroButtons").Children.Count!=2||endCast.Visibility!=Visibility.Visible||!endCast.IsEnabled)throw new Exception("ready");
        ReceiveStatus(host,"[server] YZ_DISPLAY OFF");
        if(!CanAct(current)||!panelOff)throw new Exception("panel off");
        ReceiveStatus(host,"[server] YZ_DISPLAY ON");
        foreach(var state in new[]{"LOCKED","ASLEEP","UNKNOWN"}){
            ReceiveStatus(host,"[server] YZ_GUARD "+state);
            ReceiveStatus(host,"YZ_CONTROL READY");
            if(CanAct(current)||HoldTitle(current)=="")throw new Exception("gate "+state);
            ReceiveStatus(host,"[server] YZ_GUARD UNLOCKED");
            ReceiveStatus(host,"YZ_CONTROL READY");
            if(!CanAct(current))throw new Exception("resume "+state);
        }
        ReceiveStatus(host,"YZ_FRAME BLACK");
        if(CanAct(current)||!HoldTitle(current).Contains("全黑"))throw new Exception("frame");
        using(var old=new Process())ReceiveStatus(old,"YZ_FRAME VISIBLE");
        if(CanAct(current))throw new Exception("stale callback");
        ReceiveStatus(host,"YZ_FRAME VISIBLE");
        if(!CanAct(current))throw new Exception("frame live");
        
        ReceiveStatus(host,"[server] YZ_KEYS ATTACHED");
        ReceiveStatus(host,"[server] YZ_GUARD LOCKED");
        ReceiveStatus(host,"YZ_CONTROL PAUSED");
        ReceiveStatus(host,"YZ_FRAME BLACK");
        if(!keyboardAttached||KeysPending()||ManualKeys(current))throw new Exception("missing keyboard action");
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        if(ManualKeys(current))throw new Exception("accepted unsolicited enable");
        keysStarting=true;
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        if(!ManualKeys(current)||!HoldText(current).Contains("确认")||CanAct(current))throw new Exception("keyboard only");
        verifiedUntil=DateTime.UtcNow.AddSeconds(2);
        if(!HoldTitle(current).Contains("解锁页已显示")||!HoldText(current).Contains("电脑键盘")||CanAct(current))
            throw new Exception("prompt should not unlock controls");
        ReceiveStatus(host,"[server] YZ_KEYS DELIVERED");
        if(!HoldTitle(current).Contains("送达手机驱动")||CanAct(current))throw new Exception("transport receipt is not authentication");
        verifiedUntil=DateTime.UtcNow.AddSeconds(-1);
        if(PromptShown(current))throw new Exception("stale prompt indication");
        verifiedUntil=DateTime.UtcNow.AddSeconds(2);
        ReceiveStatus(host,"YZ_KEYS BLUR");
        ReceiveStatus(host,"[server] YZ_KEYS OFF");
        if(!CanResumeKeyboard(current)||PromptShown(current)||ManualKeys(current))throw new Exception("focus lost");
        int session=keyboardGeneration;
        ReceiveStatus(host,"[server] YZ_KEYS DELIVERED");
        if(keyboardDelivered)throw new Exception("late delivery after blur");
        ResumeKeyboardIfFocused(current,session,false,true);
        ResumeKeyboardIfFocused(current,session,true,false);
        ResumeKeyboardIfFocused(current,session-1,true,true);
        if(KeysPending())throw new Exception("background, hidden prompt or stale session");
        ResumeKeyboardIfFocused(current,session,true,true);
        if(!KeysPending()||ManualKeys(current))throw new Exception("focus return");
        keysStarting=true;
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        if(!ManualKeys(current)||CanAct(current))throw new Exception("focus confirmation");
        ReceiveStatus(host,"YZ_KEYS BLUR");
        ReceiveStatus(host,"YZ_KEYS REJOIN");
        ReceiveStatus(host,"[server] YZ_KEYS OFF");
        if(!keysStarting||ManualKeys(current))throw new Exception("rejoin without server confirmation");
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        if(!ManualKeys(current)||CanAct(current)||keyboardDelivered)throw new Exception("focus rejoin");
        ReceiveStatus(host,"[server] YZ_KEYS WRITE_FAILED");
        if(ManualKeys(current)||!HoldText(current).Contains("未送达"))throw new Exception("failed write");
        keysStarting=true;
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        ReceiveStatus(host,"YZ_KEYS BLUR");
        ReceiveStatus(host,"[server] YZ_GUARD ASLEEP");
        if(resumeOnFocus||KeysPending()||ManualKeys(current))throw new Exception("sleep after focus loss");
        ReceiveStatus(host,"[server] YZ_GUARD LOCKED");
        ReceiveStatus(host,"YZ_CONTROL PAUSED");
        keysStarting=true;
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        ReceiveStatus(host,"[server] YZ_KEYS OFF");
        if(ManualKeys(current)||!cast.IsEnabled||verifiedUntil!=DateTime.MinValue||resumeOnFocus)throw new Exception("keyboard off");
        ReceiveStatus(host,"YZ_KEYS RECHECK");
        if(!CanResumeKeyboard(current)||ManualKeys(current)||CanAct(current)||KeysPending())
            throw new Exception("click must wait for the confirmed prompt and foreground window");
        ReceiveStatus(host,"[server] YZ_GUARD ASLEEP");
        ReceiveStatus(host,"YZ_KEYS RECHECK");
        if(resumeOnFocus||KeysPending())throw new Exception("click while asleep");
        ReceiveStatus(host,"[server] YZ_GUARD LOCKED");
        ReceiveStatus(host,"YZ_CONTROL PAUSED");
        keysStarting=true;
        ReceiveStatus(host,"[server] YZ_KEYS ON");
        ReceiveStatus(host,"[server] YZ_GUARD UNLOCKED");
        ReceiveStatus(host,"YZ_CONTROL READY");
        if(ManualKeys(current)||CanAct(current))throw new Exception("keyboard leaked after unlock");
        var due=refreshAfterUnlock;
        if(due==DateTime.MinValue||!HoldTitle(current).Contains("正在恢复")||TakeVideoRefresh(due.AddMilliseconds(-1)))
            throw new Exception("premature video refresh");
        if(!TakeVideoRefresh(due)||TakeVideoRefresh(due.AddSeconds(3))||CanAct(current)||!HoldTitle(current).Contains("全黑"))
            throw new Exception("video refresh must fire once and keep black frame paused");
        ReceiveStatus(host,"[server] YZ_GUARD LOCKED");
        ReceiveStatus(host,"[server] YZ_GUARD UNLOCKED");
        ReceiveStatus(host,"YZ_CONTROL READY");
        ReceiveStatus(host,"[server] YZ_GUARD LOCKED");
        if(refreshAfterUnlock!=DateTime.MinValue||TakeVideoRefresh(DateTime.MaxValue))throw new Exception("refresh after relock");
        ReceiveStatus(host,"[server] YZ_GUARD UNLOCKED");
        ReceiveStatus(host,"YZ_CONTROL READY");
        ReceiveStatus(host,"YZ_FRAME VISIBLE");
        if(!CanAct(current)||!cast.IsEnabled||TakeVideoRefresh(DateTime.MaxValue)||HoldTitle(current)!="")throw new Exception("back to live");
        mirror=null;mirrored=null;mirroringId=null;ResetControl();State();
    }
 }
 void CheckSession(bool testPanel){
    // Integration probe: no user input, recording or file transfers.
    // The optional panel check requests off and on only on an unlocked device.
    Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
    var d=Bridge.Find().Single(x=>x.Ready&&!x.Wireless);
    Bridge.Screen(d);current=d;
    if(testPanel&&!CanAct(d))throw new Exception("Skip panel test while locked");
    State();
    audio.IsChecked=clip.IsChecked=false;
    quality.SelectedIndex=1;fps.SelectedIndex=1;
    var info=Bridge.StartInfo("yingzhou-screen.exe",MirrorArgs(d.Id).Replace(" --keep-active","").Replace(" --keyboard=uhid","")+
        " --window-x=-12000 --window-y=-12000 --time-limit="+(testPanel?"8":"5"));
    info.EnvironmentVariables["YZ_DROP_TAG"]="YZ_DROP_readonly_probe:";
    using(var p=Process.Start(info)){
        mirror=p;mirrored=d;mirroringId=d.Id;StartHint();
        var summary=new System.Collections.Generic.List<string>();
        p.OutputDataReceived+=(s,e)=>{
            string line=e.Data;
            if(StatusLine(line))w.Dispatcher.BeginInvoke(new Action(()=>{summary.Add(line);ReceiveStatus(p,line);}));
        };
        p.BeginOutputReadLine();p.BeginErrorReadLine();
        var time=Stopwatch.StartNew();
        bool confirmed=false,cycle=false,roundTrip=false;
        while(!p.HasExited&&time.ElapsedMilliseconds<17000){
            Pump(80);
            // --no-power-on leaves a sleeping device asleep. Some phones
            // produce no frames at all in that state. The explicit wake /
            // keyboard action must still be usable; ordinary control must not.
            if(!testPanel&&gate=="ASLEEP"&&controlReady==false&&frameVisible==null){
                if(CanAct(current)||!cast.IsEnabled||KeysPending())
                    throw new Exception("sleep before first frame");
                if(!confirmed)summary.Add("sleep without video: cast action available, normal input paused");
                confirmed=true;
            }
            if(gate!=null&&controlReady==(gate=="UNLOCKED")&&frameVisible!=null){
                bool allow=gate=="UNLOCKED"&&frameVisible==true;
                if(CanAct(current)!=allow||!cast.IsEnabled)throw new Exception("guard UI disagrees");
                confirmed=true;
                if(!testPanel&&allow&&!roundTrip){
                    // Pause this test window only. The phone stays unlocked.
                    // No mouse, key, clipboard or power commands are sent.
                    roundTrip=true;
                    ReceiveStatus(p,"[server] YZ_GUARD LOCKED");
                    for(int i=0;controlReady!=false&&i<20;i++)Pump(40);
                    if(controlReady!=false||CanAct(current))throw new Exception("pause not acknowledged");
                    ReceiveStatus(p,"[server] YZ_GUARD UNLOCKED");
                    for(int i=0;controlReady!=true&&i<20;i++)Pump(40);
                    if(controlReady!=true)throw new Exception("resume not acknowledged");
                    summary.Add("simulated pause and resume");
                }
                if(testPanel&&allow&&!cycle&&time.ElapsedMilliseconds<5000){
                    cycle=true;
                    try{
                        SendMirrorCommand(DisplayOff);
                        for(int i=0;!panelOff&&i<24;i++)Pump(50);
                        Pump(420);
                        if(!panelOff||!CanAct(current))throw new Exception("no active mirror with phone panel off "+String.Join(", ",summary));
                        var check=new Device{Id=d.Id,State="device"};
                        Bridge.Screen(check);
                        if(check.Locked!=false||check.Sleeping!=false)throw new Exception("phone stopped being interactive");
                        summary.Add("awake, unlocked, visible while panel off");
                    }finally{
                        SendMirrorCommand(DisplayOn);
                        for(int i=0;panelOff&&i<28;i++)Pump(50);
                    }
                    if(panelOff||!summary.Contains("[server] YZ_DISPLAY ON"))throw new Exception("restore "+String.Join(", ",summary));
                }
            }
        }
        StopHint();
        if(!p.HasExited||p.ExitCode!=0||!confirmed)throw new Exception("session failed "+String.Join(", ",summary));
        if(testPanel&&!cycle)throw new Exception("panel test skipped "+String.Join(", ",summary));
        File.WriteAllText(testPanel?"panel.log":"session.log","OK "+String.Join(", ",summary));
        mirror=null;mirrored=null;mirroringId=null;ResetControl();
    }
 }
 void SetState(string value){File.WriteAllText(Path.Combine(Bridge.Bin,"state"),value);Refresh(false);AwaitIdle();}
 void AwaitIdle(){
    var timer=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};
    var frame=new System.Windows.Threading.DispatcherFrame();int loops=0;
    timer.Tick+=(s,e)=>{if((!refreshing&&!connecting&&!readingScreen&&(!Ready()||current.Info!=null))||++loops>110){timer.Stop();frame.Continue=false;}};
    timer.Start();System.Windows.Threading.Dispatcher.PushFrame(frame);if(loops>110)throw new Exception("timeout");

 }
}
