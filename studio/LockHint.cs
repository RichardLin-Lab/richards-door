using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

internal sealed partial class Studio {
    // The panel is purely informational. Only the native scrcpy window receives keys.
    Window hint;
    IntPtr hintOwner;
    TextBlock hintHeading,hintLine;
    DispatcherTimer follow;
    [StructLayout(LayoutKind.Sequential)]struct Bounds{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Bounds bounds);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h,int index,int value);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetProp(IntPtr h,string name);
    static bool Opening(IntPtr h){return h!=IntPtr.Zero&&GetProp(h,"Relay.Opening.v2")!=IntPtr.Zero;}
    void StartHint(){
        follow=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};
        follow.Tick+=FollowTick;
        follow.Start();
    }
    static void ReportHintFailure(Exception ex){
        // A transient WPF failure must never take down the phone session.
        try{
            File.WriteAllText(Path.Combine(Path.GetTempPath(),"YingZhou-overlay.log"),
                DateTime.Now.ToString("s")+" "+ex.GetType().Name+Environment.NewLine+ex.StackTrace);
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void FollowTick(object sender,EventArgs args){
        if(sender!=follow)return;
        SyncControl();
        CheckPrompt();
        try{PositionHint();}
        catch(Exception ex){
            ReleaseHint();
            hintDisabled=true;
            ReportHintFailure(ex);
        }
    }
    void ReleaseHint(){
        var old=hint;
        hint=null;hintOwner=IntPtr.Zero;hintHeading=null;hintLine=null;
        if(old==null)return;
        try{old.Close();}
        catch(InvalidOperationException){} // Native owner already closed.
        catch(Exception ex){ReportHintFailure(ex);}
    }
    void StopFollowing(){
        if(follow!=null){follow.Stop();follow.Tick-=FollowTick;follow=null;}
        ReleaseHint();
    }
    bool hintDisabled;
    void StopHint(){
        StopFollowing();
        hintDisabled=false;
    }
    void InitHint(IntPtr parent){
        var root=new StackPanel();
        hintHeading=T("",14,"White",true);
        hintLine=T("",12,"#E4E4FF");
        hintLine.Margin=new Thickness(0,5,0,0);
        hintLine.LineHeight=18;
        root.Children.Add(hintHeading);root.Children.Add(hintLine);
        var panel=new Border{Padding=new Thickness(15,11,15,12),Background=B("#F128294D"),CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1),BorderBrush=B("#638D88FF"),Child=root};
        hint=new Window{Title="投屏提示",ShowInTaskbar=false,ShowActivated=false,WindowStyle=WindowStyle.None,
            Focusable=false,IsHitTestVisible=false,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,
            Width=270,Height=100,Content=panel,FontFamily=DoorType.Body};
        hintOwner=parent;
        hint.Closed+=(sender,e)=>{
            if(sender==hint){hint=null;hintOwner=IntPtr.Zero;hintHeading=null;hintLine=null;}
        };
        var helper=new WindowInteropHelper(hint){Owner=parent};
        var handle=helper.EnsureHandle();
        SetWindowLong(handle,-20,GetWindowLong(handle,-20)|0x08000000|0x20|0x80);
    }
    void HideHint(){
        var panel=hint;
        if(panel!=null&&panel.IsVisible)panel.Hide();
    }
    void PositionHint(){
        var process=mirror;var device=mirrored;
        if(process==null||device==null||closing||process.HasExited){
            StopFollowing();return;
        }
        if(hintDisabled)return;
        string title=HoldTitle(device);
        if(title==""||title=="正在确认画面"){HideHint();return;}
        var h=process.MainWindowHandle;
        Bounds r;
        if(h==IntPtr.Zero||Opening(h)||!IsWindowVisible(h)||IsIconic(h)||!GetWindowRect(h,out r)
            ||r.Right-r.Left<215||r.Bottom-r.Top<235){HideHint();return;}
        if(hintOwner!=h)ReleaseHint();
        if(hint==null)InitHint(h);
        var panel=hint;
        if(panel==null||hintHeading==null||hintLine==null)return;
        var handle=new WindowInteropHelper(panel).Handle;
        if(handle==IntPtr.Zero){ReleaseHint();return;}

        // EnsureHandle creates the HWND before the WPF visual is attached.
        // Query DPI on the handle, never through a possibly detached visual.
        var source=HwndSource.FromHwnd(handle);
        if(source==null||source.IsDisposed){ReleaseHint();return;}
        var target=source.CompositionTarget;
        if(target==null){HideHint();return;}
        double scale=target.TransformToDevice.M11;
        if(!(scale>0)||double.IsInfinity(scale))scale=1;
        hintHeading.Text=title;
        hintLine.Text=HoldText(device);
        int width=Math.Min(r.Right-r.Left-34,(int)(302*scale));
        var content=(FrameworkElement)panel.Content;
        content.Measure(new Size(width/scale,Double.PositiveInfinity));
        int height=(int)Math.Ceiling(content.DesiredSize.Height*scale)+2;
        int x=r.Left+(r.Right-r.Left-width)/2,y=r.Top+(int)(50*scale);
        if(width/scale<164||y+height>r.Bottom-10){HideHint();return;}
        if(!panel.IsVisible){
            panel.Left=x/scale;panel.Top=y/scale;
            panel.Width=width/scale;panel.Height=height/scale;
            panel.Show();
        }
        if(hint==panel&&!SetWindowPos(handle,IntPtr.Zero,x,y,width,height,0x0014))ReleaseHint();
    }
}


