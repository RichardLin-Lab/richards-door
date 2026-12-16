using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

using System.Collections.Generic;
using System.Linq;

internal sealed partial class Studio {
    ComboBox typeChoice;
    TextBlock typeExample;
    List<string> typeNames;
    void FitModel(double width,bool compact){
        var title=Get<TextBlock>("Phone");
        double max=compact?39:Math.Min(86,width*(styleId==7?.054:styleId==2?.073:.062));
        double space=Math.Max(160,PanelWidth(width)-14);
        if(!String.IsNullOrWhiteSpace(title.Text)&&space>0){
            var face=new Typeface(title.FontFamily,title.FontStyle,title.FontWeight,FontStretches.Normal);
            var measure=new FormattedText(title.Text,System.Globalization.CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,face,max,title.Foreground,1.0);
            if(measure.Width>space)max=Math.Max(compact?25:29,Math.Floor(max*space/measure.Width));
        }
        title.FontSize=max;
    }

    readonly System.Diagnostics.Stopwatch entrance=new System.Diagnostics.Stopwatch();
    bool firstHome=true;
    double entranceDuration;
    Brush curtain;
    readonly TranslateTransform heroLift=new TranslateTransform(),dockLift=new TranslateTransform();
    void PrepareHome(){
        var root=Get<Grid>("Dashboard");
        Action corners=()=>{
            double r=w.WindowState==WindowState.Maximized?0:22;
            root.Clip=r>0?new RectangleGeometry(new Rect(0,0,root.ActualWidth,root.ActualHeight),r,r):null;
        };
        root.SizeChanged+=(s,e)=>corners();
        P("HeroContent").RenderTransform=heroLift;
        P("HomeDrop").RenderTransform=dockLift;
        w.Loaded+=(s,e)=>{if(firstHome&&w.WindowState!=WindowState.Minimized)EnterHome(true);};
        w.StateChanged+=(s,e)=>{
            corners();
            if(w.WindowState==WindowState.Minimized)FinishHome();
            else if(firstHome&&w.IsLoaded)EnterHome(true);
        };
        w.Closed+=(s,e)=>FinishHome();
    }
    void EnterHome(bool first){
        FinishHome();
        firstHome=false;
        if(appearance==null||!appearance.Animating||!SystemParameters.ClientAreaAnimation)return;
        entranceDuration=transitionId==BlackHole?(first?1.22:1.05):(first?.94:.76);
        entrance.Restart();HomeStep(0);
        CompositionTarget.Rendering+=HomeTick;
    }
    void HomeTick(object sender,EventArgs e){
        double t=entrance.Elapsed.TotalSeconds/entranceDuration;
        if(t>=1)FinishHome();else HomeStep(t);
    }
    static double Ease(double t){
        t=Math.Min(1,Math.Max(0,t));return 1-(1-t)*(1-t)*(1-t);
    }
    void FinishHome(){
        if(entrance.IsRunning){CompositionTarget.Rendering-=HomeTick;entrance.Reset();}
        if(curtain==null)return;
        Get<Grid>("Scenery").OpacityMask=null;curtain=null;
        Get<Border>("DevicePanel").Opacity=Get<DockPanel>("Toolbar").Opacity=P("HeroContent").Opacity=P("HomeDrop").Opacity=1;
        heroLift.X=heroLift.Y=dockLift.X=dockLift.Y=0;Get<Grid>("Scenery").Opacity=1;
    }
    void ApplyType(){
        w.FontFamily=DoorType.Body;
        foreach(string id in new[]{"Wordmark","Phone"}){
            var block=Get<TextBlock>(id);
            block.FontFamily=DoorType.Headline;
            block.FontWeight=DoorType.Styled?FontWeights.Normal:FontWeights.Bold;
        }
        if(typeExample!=null){
            typeExample.FontFamily=DoorType.Headline;
            typeExample.FontWeight=DoorType.Styled?FontWeights.Normal:FontWeights.Bold;
        }
        if(w.IsLoaded)FitModel(w.ActualWidth,w.ActualWidth<785||w.ActualHeight<553);
        if(appearance!=null)appearance.InvalidateVisual();
        if(hint!=null)hint.FontFamily=DoorType.Body;
    }
    HomeLight embers;
    LiveLens liveLens;
    void SyncBackdrop(){
        bool motion=P("Home").Visibility==Visibility.Visible&&appearance!=null&&appearance.Animating;
        if(embers!=null)embers.Enable(motion&&styleId!=BlackHole);
        if(liveLens!=null)liveLens.Enable(motion&&styleId==BlackHole&&SystemParameters.ClientAreaAnimation);
    }
    void LoadLook(){
        DoorType.Read();ApplyType();
        LoadDesign();
        liveLens=new LiveLens(w,Get<Image>("Horizon"));
        embers=new HomeLight(w);
        Get<Grid>("Scenery").Children.Add(embers);
    }
    void FontSettings(StackPanel panel){
        typeNames=DoorType.Available();
        typeChoice=new ComboBox{ItemsSource=typeNames.Select(DoorType.Label).ToArray(),Width=146,Margin=new Thickness(18,0,12,0),
                    SelectedIndex=Math.Max(0,typeNames.IndexOf(DoorType.Key)),ToolTip="选择后立即生效，自动保存"};
        typeChoice.FontFamily=new FontFamily("Microsoft YaHei UI");
        var row=Row();row.Margin=new Thickness(0,12,0,0);
        row.Children.Add(T("界面字体",14,ink,true));row.Children.Add(typeChoice);
        typeExample=T("Richard的门",20,"#FFCCA4");row.Children.Add(typeExample);
        panel.Children.Add(row);
        ApplyType();
        typeChoice.SelectionChanged+=(s,e)=>{
            if(typeChoice.SelectedIndex<0)return;
            string next=typeNames[typeChoice.SelectedIndex];
            try{DoorType.Save(next);}
            catch(Exception){DoorType.Apply(next);Tell("本次字体已切换，无法保存到本机");}
            ApplyType();
        };
    }
    void WindowAction(int n){
        try{
            var active=CastFor(current);
            if(active!=null&&!active.HasExited){
                active.Refresh();var h=active.MainWindowHandle;
                if(h!=IntPtr.Zero){
                    int action=n==0?0xF020:n==2?0xF060:IsZoomed(h)||IsIconic(h)?0xF120:0xF030;
                    PostMessage(h,0x112,new IntPtr(action),IntPtr.Zero);return;
                }
            }
        }catch(InvalidOperationException){}
        Tell("当前没有投屏窗口");
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
}

// A separate passive visual: the wallpaper and controls are never re-rasterized by this code.
internal sealed class HomeLight : FrameworkElement {
    readonly Window owner;
    readonly System.Windows.Threading.DispatcherTimer timer;
    readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
    bool enabled;
    public HomeLight(Window window){
        owner=window;
        IsHitTestVisible=false;HorizontalAlignment=HorizontalAlignment.Stretch;VerticalAlignment=VerticalAlignment.Stretch;
        timer=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background);
        timer.Interval=TimeSpan.FromMilliseconds(33);
        timer.Tick+=(s,e)=>InvalidateVisual();
        window.Activated+=(s,e)=>Sync();
        window.Deactivated+=(s,e)=>Sync();
        window.StateChanged+=(s,e)=>Sync();
        window.Closed+=(s,e)=>timer.Stop();
    }
    public void Enable(bool on){enabled=on;Visibility=on?Visibility.Visible:Visibility.Collapsed;Sync();}
    void Sync(){timer.IsEnabled=enabled&&owner.IsActive&&owner.WindowState!=WindowState.Minimized;}
    static double Frac(double x){return x-Math.Floor(x);}
    internal int Theme;
    protected override void OnRender(DrawingContext d){
        if(!enabled||Theme==10||ActualWidth<2||ActualHeight<2)return;
        double t=clock.Elapsed.TotalSeconds;
        int id=Theme;
        string[] tones={"A7FCFF","EB4725","FFF43C","FFAAFC","FFE29C","FFFFFF","ADB2FF","FF66B9","8E5AFF","FFAE53"};
        string c=tones[id];
        for(int i=0;i<40;i++){
            double f=Frac(i*.7548777),q=Frac(i*.31843),u=Frac(t*(.054+.12*q)+i*.86123);
            double x=ActualWidth*(.025+.95*f),y=ActualHeight*(.08+.84*(1-u)),z=Math.Sin(u*Math.PI);
            if((id==1||id==3||id==5||id==8)?f>.50:id!=7&&f<.48)continue;
            if(id==2||id==8){
                x=ActualWidth*(1-u);y=ActualHeight*f;
                PortalArt.Line(d,"88"+c,1.25,x,y,x+46,y-18);
            }else if(id==1||id==5||id==9){
                d.PushTransform(new TranslateTransform(x+24*Math.Sin(u*5+i),ActualHeight-y));d.PushTransform(new RotateTransform(u*390));
                d.DrawEllipse(PortalArt.B("BF"+c),null,new Point(0,0),2*z,6*z);d.Pop();d.Pop();
            }else if(id==3)PortalArt.R(d,"CE"+c,x,y,4*z,4*z);
            else{
                double a=z*(1+2*q);
                PortalArt.Glow(d,x,y,5*a,5*a,"A0"+c);
                PortalArt.Line(d,"FF"+c,.95,x-a,y,x+a,y);PortalArt.Line(d,"FF"+c,.95,x,y-a*1.6,x,y+a*1.6);
            }
        }
    }
}
