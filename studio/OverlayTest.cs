using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

// A disposable mirror-sized test process. No interaction with the actual phone.
internal sealed partial class Studio {
    internal static void RunFixture(){
        var host=new Window{Title="YingZhou test host",ShowInTaskbar=true,ShowActivated=false,
            Width=355,Height=736,Left=-12000,Top=-12000,WindowStartupLocation=WindowStartupLocation.Manual};
        var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
        timer.Tick+=(s,e)=>{timer.Stop();host.Close();};
        timer.Start();
        new Application().Run(host);
    }
    static void Pump(int ms){
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        var frame=new DispatcherFrame();
        timer.Tick+=(s,e)=>{timer.Stop();frame.Continue=false;};
        timer.Start();Dispatcher.PushFrame(frame);
    }
    static Process Fixture(){
        var info=new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"hint-host"){UseShellExecute=false};
        var host=Process.Start(info);
        for(int i=0;i<60;i++){
            host.Refresh();
            if(host.HasExited)throw new Exception("test host exited");
            if(host.MainWindowHandle!=IntPtr.Zero)return host;
            Thread.Sleep(50);
        }
        host.Kill();host.Dispose();
        throw new Exception("test host did not create a window");
    }
    static void AssertOverlay(bool ok,string why){
        if(!ok)throw new InvalidOperationException(why);
    }
    string Diagnostic(int round,int i,IntPtr owner){
        Bounds bounds;GetWindowRect(owner,out bounds);
        return String.Format("round {0} step {1}, hint={2}, title={3}, owner={4}x{5}, shown={6}, iconic={7}, exit={8}, follow={9}",
            round,i,hint==null?"none":hint.IsVisible.ToString(),hintHeading==null?"none":hintHeading.Text,
            bounds.Right-bounds.Left,bounds.Bottom-bounds.Top,IsWindowVisible(owner),IsIconic(owner),mirror.HasExited,follow!=null);
    }
    void CheckHint(){
        Application.Current.ShutdownMode=ShutdownMode.OnExplicitShutdown;
        int transitions=0;
        for(int round=0;round<3;round++)using(var host=Fixture()){
            try{
                mirror=host;
                mirrored=new Device{Id="fixture001",State="device",Locked=true,Sleeping=false};
                StartHint();
                // Direct call: the timer's fail-safe cannot accidentally mask this assertion.
                PositionHint();
                Pump(280);
                AssertOverlay(hint!=null&&hint.IsVisible,"lock hint missing "+Diagnostic(round,0,host.MainWindowHandle));
                AssertOverlay(!hint.Focusable&&!hint.ShowActivated&&!hint.IsHitTestVisible,"hint steals input");
                var owner=host.MainWindowHandle;
                // Match the narrow portrait window in the field report (physical pixels).
                AssertOverlay(SetWindowPos(owner,IntPtr.Zero,-11500,-11500,352,815,0x14),"fixture resize");
                Pump(100);PositionHint();Pump(80);
                AssertOverlay(hint!=null&&hint.IsVisible,"portrait "+Diagnostic(round,-1,owner));
                if(round==0){
                    Dump((FrameworkElement)hint.Content,"overlay-portrait");
                    ShowWindow(owner,6);Pump(120);PositionHint();
                    AssertOverlay(IsIconic(owner)&&!hint.IsVisible,"minimized "+Diagnostic(round,-1,owner));
                    ShowWindow(owner,4);Pump(160);PositionHint();
                    AssertOverlay(!IsIconic(owner)&&hint.IsVisible,"restored "+Diagnostic(round,-1,owner));
                    mirroringId=mirrored.Id;
                    gate="LOCKED";keyboardActive=true;
                    PositionHint();Pump(50);
                    AssertOverlay(hintHeading.Text.Contains("已锁屏")&&hintLine.Text.Contains("确认")&&!CanAct(mirrored),"manual keyboard");
                    Dump((FrameworkElement)hint.Content,"overlay-manual");
                    verifiedUntil=DateTime.UtcNow.AddSeconds(2);
                    PositionHint();
                    hint.UpdateLayout();
                    AssertOverlay(hintHeading.Text.Contains("解锁页已显示")&&hintLine.Text.Contains("电脑键盘")&&!CanAct(mirrored),"confirmed prompt");
                    Dump((FrameworkElement)hint.Content,"overlay-prompt");
                    verifiedUntil=DateTime.MinValue;
                    keyboardActive=false;
                    gate="UNLOCKED";frameVisible=false;controlReady=true;
                    mirrored.Locked=false;
                    refreshAfterUnlock=DateTime.UtcNow.AddSeconds(5);
                    PositionHint();Pump(55);
                    AssertOverlay(hintHeading.Text.Contains("正在恢复")&&hintLine.Text.Contains("无需再次解锁")&&!CanAct(mirrored),"unlock waiting");
                    Dump((FrameworkElement)hint.Content,"overlay-resuming");
                    refreshAfterUnlock=DateTime.MinValue;
                    PositionHint();Pump(55);
                    AssertOverlay(hintHeading.Text.Contains("全黑")&&!CanAct(mirrored),"missing black-frame pause");
                    Dump((FrameworkElement)hint.Content,"overlay-black");
                    gate="UNKNOWN";PositionHint();Pump(55);
                    AssertOverlay(hintHeading.Text.Contains("无法确认")&&!CanAct(mirrored),"unknown state");
                    gate="UNLOCKED";frameVisible=true;PositionHint();
                    AssertOverlay(!hint.IsVisible&&CanAct(mirrored),"resume when visible");
                    ResetControl();mirroringId=null;mirrored.Locked=true;
                    PositionHint();
                    AssertOverlay(SetWindowPos(owner,IntPtr.Zero,-11500,-11500,200,235,0x14),"shrink");
                    Pump(70);PositionHint();
                    AssertOverlay(hint==null||!hint.IsVisible,"hint should be hidden on a tiny window");
                    AssertOverlay(SetWindowPos(owner,IntPtr.Zero,-11500,-11500,352,815,0x14),"restore");
                    Pump(70);PositionHint();Pump(50);
                    AssertOverlay(hint!=null&&hint.IsVisible,"restore "+Diagnostic(round,-1,owner));
                }
                for(int i=0;i<12;i++){
                    mirrored.Locked=false;
                    PositionHint();
                    AssertOverlay(hint==null||!hint.IsVisible,"hint visible after unlock");
                    mirrored.Sleeping=true;
                    PositionHint();
                    AssertOverlay(hint!=null&&hint.IsVisible&&hintHeading.Text.Contains("休眠"),"sleep text "+Diagnostic(round,i,owner));
                    mirrored.Sleeping=false;mirrored.Locked=true;
                    PositionHint();Pump(18);
                    AssertOverlay(hint!=null&&hint.IsVisible&&hintHeading.Text.Contains("已锁屏")&&hintLine.Text.Contains("手机上解锁"),"lock label "+Diagnostic(round,i,owner));
                    if(round==0&&i==2)Dump((FrameworkElement)hint.Content,"overlay-locked");
                    Bounds win,child;
                    AssertOverlay(GetWindowRect(owner,out win),"parent bounds");
                    AssertOverlay(GetWindowRect(new WindowInteropHelper(hint).Handle,out child),"hint bounds");
                    AssertOverlay(child.Left>=win.Left&&child.Top>=win.Top&&child.Right<=win.Right&&child.Bottom<=win.Bottom,
                        "hint out of bounds");
                    if(i%3==0){hint.Close();Pump(10);PositionHint();AssertOverlay(hint!=null&&hint.IsVisible,"recreate "+Diagnostic(round,i,owner));}
                    transitions++;
                }
                if(round==0){
                    closing=true;PositionHint();closing=false;
                }else if(round==1){
                    host.CloseMainWindow();
                    for(int i=0;!host.HasExited&&i<60;i++)Pump(40);
                    AssertOverlay(host.HasExited,"owner would not close");
                    Pump(280);PositionHint();
                }else{
                    host.Kill();Pump(400);PositionHint();
                }
                AssertOverlay(follow==null&&hint==null,"stale overlay or timer");
                StopHint();
                StopHint();
            }finally{
                if(!host.HasExited){host.CloseMainWindow();for(int i=0;!host.HasExited&&i<45;i++)Pump(40);if(!host.HasExited)host.Kill();}
                mirror=null;mirrored=null;
            }
        }
        File.WriteAllText("overlay.log","OK: "+transitions+" cycles of unlock/sleep/lock, overlay recreation, session close, owner close, abrupt exit and restart");
    }
}
