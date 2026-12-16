using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Diagnostics;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Reflection;
using Microsoft.Win32;

[assembly: AssemblyTitle("Richard的门")]
[assembly: AssemblyProduct("Richard的门")]
[assembly: AssemblyDescription("安卓手机与平板投屏、文件投送")]
[assembly: AssemblyVersion("3.18.0.0")]
[assembly: AssemblyFileVersion("3.18.0.0")]
[assembly: AssemblyInformationalVersion("3.18.0")]

internal sealed partial class Studio {
    Window w;
    T Get<T>(string id) where T:FrameworkElement{return (T)w.FindName(id);}
    StackPanel P(string name){return Get<StackPanel>(name);}
    Brush B(string color){return (Brush)new BrushConverter().ConvertFromString(color);}
    const string ink="#FAF6F1", muted="#C4B9B2", accent="#85E7FF", line="#303846";
    string[] pages={"Home","Wireless","Prefs"};
    List<Device> devices=new List<Device>();
    Device current;
    ComboBox selector=new ComboBox(),quality=new ComboBox(),fps=new ComboBox();
    CheckBox audio=new CheckBox(),clip=new CheckBox(),automatic=new CheckBox();
    TextBox pairAddr=new TextBox(),connAddr=new TextBox();
    PasswordBox code=new PasswordBox();
    TextBlock pairInfo,connectInfo,queueInfo;
    ProgressBar progress=new ProgressBar();
    Button cast,endCast,disconnect,wifi,preferences,back;
    Process mirror;
    string mirroringId;
    bool readingScreen,waking;
    Device mirrored;
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr wparam, string value, uint flags, uint timeout, out IntPtr result);
    int polls=0;
    bool busy,refreshing,selecting,loading=true,connecting,closing;
    DispatcherTimer poll=new DispatcherTimer(),messageTimer=new DispatcherTimer();
    string[] startFiles;
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hWnd,uint Msg,IntPtr wParam,IntPtr lParam);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr hWnd,int nCmdShow);
    TextBlock T(string s,double size=14,string color=ink,bool bold=false){
        return new TextBlock{Text=s,FontSize=size,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    }
    StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
    TextBlock Icon(string glyph,string color,double size=18){
        var t=T(glyph,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");t.TextWrapping=TextWrapping.NoWrap;return t;
    }
    Border Card(UIElement child,int padding=20){
        return new Border{Child=child,Background=B("#171B25"),CornerRadius=new CornerRadius(15),Padding=new Thickness(padding),
            BorderThickness=new Thickness(1),BorderBrush=B(line)};
    }
    Button Btn(string title,string symbol,Action action,string style="normal"){
        var btn=new Button{VerticalAlignment=VerticalAlignment.Center};
        string color=ink;
        if(style=="main"){color="#061A30";btn.Background=B(accent);btn.BorderThickness=new Thickness(0);}
        if(style=="link"||style=="flat"){color=style=="link"?accent:muted;btn.Background=Brushes.Transparent;btn.BorderThickness=new Thickness(0);btn.Padding=new Thickness(10,7,10,7);}
        if(style=="hero"){
            color="#210E04";btn.Background=PortalArt.Grad("FFAF62","FF6928",25);btn.BorderThickness=new Thickness(1);
            btn.BorderBrush=B("#55FFDEBA");btn.Padding=new Thickness(24,14,24,14);
        }
        if(style=="ghost"){color="White";btn.BorderBrush=B("#65FFFFFF");btn.Background=B("#15FFFFFF");}
        var r=Row();
        if(symbol!=""){var i=Icon(symbol,color,16);i.Margin=new Thickness(0,0,title==""?0:9,0);r.Children.Add(i);}
        if(title!="")r.Children.Add(T(title,style=="hero"?16:14,color,style=="main"||style=="hero"));
        if(style=="hero")r.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M0,6 H17 M11,0 L17,6 11,12"),StrokeThickness=1.7,Stroke=B(color),StrokeLineJoin=PenLineJoin.Round,Margin=new Thickness(28,0,0,0),VerticalAlignment=VerticalAlignment.Center});
        btn.Content=r;btn.Click+=(s,e)=>action();return btn;
    }
    StackPanel Box(string page,string title,string description){
        var p=new StackPanel();var card=Card(p,22);card.Margin=new Thickness(0,0,0,16);P(page).Children.Add(card);
        p.Children.Add(T(title,17,ink,true));
        if(description!=""){var t=T(description,13,muted);t.Margin=new Thickness(0,9,0,5);t.LineHeight=23;p.Children.Add(t);}
        return p;
    }
    void Page(int id){
        if(id!=0)FinishHome();
        bool returning=id==0&&P("Home").Visibility!=Visibility.Visible;
        for(int i=0;i<pages.Length;i++)P(pages[i]).Visibility=i==id?Visibility.Visible:Visibility.Collapsed;
        wifi.Visibility=preferences.Visibility=id==0?Visibility.Visible:Visibility.Collapsed;
        back.Visibility=id==0?Visibility.Collapsed:Visibility.Visible;
        Get<TextBlock>("Heading").Text=id==0?"":id==1?"无线连接":"设置";
        Get<Grid>("Scenery").Opacity=id==0?1:.045;
        StyleToolbar(id==0);
        if(appearance!=null)appearance.Refresh();
        if(id==2)ShowSection(settingsTab);
        SyncBackdrop();
        Get<ScrollViewer>("Scroll").ScrollToHome();
        if(returning&&w.IsLoaded)EnterHome(false);
    }
    void Build(){
        LoadLook();
        PrepareHome();
        w.SizeChanged+=(s,e)=>FitHome(w.ActualWidth,w.ActualHeight);
        var keys=P("WindowKeys");
        Action toggle=()=>w.WindowState=w.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        foreach(var b in new[]{Btn("","\uE921",()=>w.WindowState=WindowState.Minimized,"flat"),Btn("","\uE922",toggle,"flat"),Btn("","\uE8BB",()=>w.Close(),"flat")}){
            b.Width=36;b.Height=32;b.Padding=new Thickness(0);((TextBlock)((StackPanel)b.Content).Children[0]).FontSize=12;keys.Children.Add(b);
        }
        selector.MinWidth=115;selector.MaxWidth=182;selector.Margin=new Thickness(0,0,10,0);selector.Padding=new Thickness(8,6,8,6);selector.Visibility=Visibility.Collapsed;
        selector.SelectionChanged+=(s,e)=>{if(!selecting&&selector.SelectedItem!=null)Select((Device)selector.SelectedItem);};P("HeaderActions").Children.Add(selector);
        wifi=Btn("无线连接","\uE701",()=>Page(1),"flat");
        preferences=Btn("","\uE713",()=>Page(2),"flat");preferences.ToolTip="设置";preferences.Margin=new Thickness(9,0,0,0);
        back=Btn("返回","\uE72B",()=>Page(0));
        foreach(var item in new[]{wifi,preferences,back})P("HeaderActions").Children.Add(item);
        cast=Btn("打开投屏","\uE7F4",OpenCast,"hero");
        P("HeroButtons").Children.Add(cast);
        endCast=Btn("关闭投屏","\uE71A",RequestEndCast,"ghost");
        endCast.Visibility=Visibility.Collapsed;endCast.ToolTip="关闭投屏，保留主窗口";
        endCast.Margin=new Thickness(11,0,0,0);
        System.Windows.Automation.AutomationProperties.SetName(endCast,"关闭投屏");
        P("HeroButtons").Children.Add(endCast);
        BuildShelf();
        shelf.ToolTip="拖入或点击发送   ·   右键从手机取文件";
        shelf.MouseRightButtonUp+=(s,e)=>{e.Handled=true;OpenPocket();};
        w.Closed+=(s,e)=>PurgePocket();
        queueInfo=T("",13,muted);P("Queue").Children.Add(queueInfo);
        progress.Height=5;progress.Margin=new Thickness(0,8,0,0);progress.Foreground=B(accent);P("Queue").Children.Add(progress);
        WirelessPage();Preferences();ApplyStyle();Page(0);State();FitHome(w.Width,w.Height);
    }
    void WirelessPage(){
        var first=Box("Wireless","1    首次配对","同一网络下，在手机的「无线调试」里选「使用配对码配对设备」。");
        var r=Row();pairAddr.Width=222;pairAddr.ToolTip="配对弹窗中的 IP 地址和端口";r.Children.Add(pairAddr);
        code.Width=118;code.Padding=new Thickness(10,9,10,9);code.MaxLength=6;code.Foreground=B(ink);code.Background=B("#10151B");code.BorderBrush=B(line);code.Margin=new Thickness(10,0,10,0);
        code.ToolTip="六位配对码";r.Children.Add(code);r.Children.Add(Btn("配对","",()=>Network(true),"main"));
        var labels=Row();var addressLabel=T("配对地址和端口",13,muted);addressLabel.Width=232;labels.Children.Add(addressLabel);labels.Children.Add(T("六位配对码",13,muted));first.Children.Add(labels);r.Margin=new Thickness(0,8,0,10);first.Children.Add(r);
        pairInfo=T("地址格式示例  192.168.1.8:37123",13,accent);first.Children.Add(pairInfo);
        var second=Box("Wireless","2    连接手机","已配对的设备直接填「无线调试」主页上的地址和端口。");
        var rr=Row();connAddr.Width=222;connAddr.Margin=new Thickness(0,0,10,0);rr.Children.Add(connAddr);
        rr.Children.Add(Btn("连接设备","\uE701",()=>Network(false),"main"));
        disconnect=Btn("断开无线","",Disconnect);disconnect.Margin=new Thickness(10,0,0,0);rr.Children.Add(disconnect);
        rr.Margin=new Thickness(0,8,0,10);second.Children.Add(rr);connectInfo=T("校园网无法互连时可用 USB 线。",13,accent);second.Children.Add(connectInfo);
    }
    void Save(){
        if(loading)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(Bridge.Config));string v=quality.SelectedIndex.ToString()+fps.SelectedIndex;
            v+=(audio.IsChecked==true?"1":"0")+"00"+(clip.IsChecked==true?"1":"0")+(automatic.IsChecked==true?"1":"0")+"11";
            File.WriteAllText(Bridge.Config,v);
        }catch{Tell("无法写入偏好设置");}
    }
    void Tell(string s){
        Get<TextBlock>("ToastText").Text=s;Get<Border>("Toast").Visibility=Visibility.Visible;messageTimer.Stop();messageTimer.Start();
    }
    bool Ready(){return current!=null&&current.Ready;}
    void Label(Button b,string s){((TextBlock)((StackPanel)b.Content).Children.OfType<TextBlock>().Last()).Text=s;}
    void State(){
        var d=current;bool ready=Ready();
        var phone=Get<TextBlock>("Phone");
        phone.Text=ready?(d.Name??"设备已就绪"):(d==null?"连接你的设备":d.State=="unauthorized"?"请允许 USB 调试":"设备已离线");
        phone.ToolTip=ready?d.Name:null;
        double width=w.ActualWidth>0?w.ActualWidth:w.Width;
        FitModel(width,width<785||(w.ActualHeight>0?w.ActualHeight:w.Height)<553);
        string info=ready?(d.Info??"正在读取设备信息…"):"用 USB 数据线连接安卓手机或平板，或选择无线连接。";
        bool live=InSession(d);bool other=ExtraFor(d)!=null;
        string hold=live?HoldTitle(d):"";
        if(live&&hold!="")info=HoldText(d);
        Get<TextBlock>("Info").Text=info;
        Get<TextBlock>("Info").ToolTip=hold!=""?info:null;
        Get<TextBlock>("Info").FontSize=hold!=""?13:15;
        string status=other?"正在投屏":live?(hold!=""?hold:panelOff?"仅电脑显示":"正在投屏"):ready?d.ScreenHint:"";
        Get<TextBlock>("Badge").Text=ready?(d.Mode+" 已连接"+(status==""?"":"    /    "+status)):"等待连接";
        ColorBadge(ready);
        Label(cast,waking?"正在打开…":!ready?"重新检测":live&&d.Sleeping==true?"唤醒并投屏":live&&d.Locked==true?"唤起解锁":(live||other)?"查看投屏":"打开投屏");
        cast.IsEnabled=!waking&&!closing&&!stoppingCast;
        endCast.Visibility=CastFor(d)==null?Visibility.Collapsed:Visibility.Visible;
        endCast.IsEnabled=!closing&&!stoppingCast;
        FitActions(width);
        disconnect.IsEnabled=!connecting&&d!=null&&d.Wireless;
    }
    async void OpenCast(){
        if(waking||closing)return;
        if(!Ready()){Refresh(true);return;}
        var d=current;var owner=CastFor(d);
        waking=true;State();
        try{
            if(owner!=null&&owner==mirror&&panelOff)SendMirrorCommand(DisplayOn);
            var state=await Task.Run(()=>Bridge.PrepareDisplay(d.Id));
            if(closing||d!=current||owner!=CastFor(d)||(w.IsLoaded&&!w.IsActive))return;
            d.Sleeping=state.Sleeping;d.Locked=state.Locked;
            if(owner==null)Mirror(true);
            else{
                owner.Refresh();if(owner.HasExited)return;
                var h=owner.MainWindowHandle;
                if(h!=IntPtr.Zero){if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);}
                if(owner==mirror&&state.Locked==true&&!keyboardActive){
                    resumeOnFocus=false;
                    keyDeadline=DateTime.UtcNow.AddSeconds(8);
                    SyncControl();
                }
            }
        }catch(Exception){if(!closing)Tell("未能打开投屏，请检查手机连接");}
        finally{waking=false;if(!closing)State();}
    }
    void UpdateCaption(){
        if(mirror==null||mirrored==null)return;
        try{
            mirror.Refresh();if(mirror.HasExited||mirror.MainWindowHandle==IntPtr.Zero)return;
            string title="投屏";
            string hold=HoldTitle(mirrored);
            if(hold!="")title+="   |   "+hold;
            else if(panelOff)title+="   |   仅手机屏幕已关闭";
            if(title!=mirror.MainWindowTitle){
                IntPtr result;
                SendMessageTimeout(mirror.MainWindowHandle,12,IntPtr.Zero,title,2,180,out result);
            }
        }catch(InvalidOperationException){}
        catch(System.ComponentModel.Win32Exception){}
    }
    async void CheckScreen(){
        if(readingScreen||closing||waking||!Ready())return;
        if(InSession(current)&&gate!=null){ApplyGate(current);State();UpdateCaption();return;}
        readingScreen=true;var d=current;var other=mirrored;
        try{
            await Task.Run(()=>Bridge.Screen(d));
            if(other!=null&&other!=d&&other.Id!=d.Id&&other==mirrored)await Task.Run(()=>Bridge.Screen(other));
            if(other!=null&&other!=d&&other.Id==d.Id){other.Locked=d.Locked;other.Sleeping=d.Sleeping;}
            if(mirrored!=null&&gate!=null){ApplyGate(mirrored);if(InSession(current))ApplyGate(current);}
            if(d==current){
                State();UpdateCaption();
            }
        }catch{d.Sleeping=null;d.Locked=null;if(current==d)State();}
        finally{readingScreen=false;}
    }
    async void Refresh(bool manual){
        if(refreshing||closing)return;refreshing=true;
        try{
            var next=await Task.Run(()=>Bridge.Find());
            string old=String.Join("|",devices.Select(x=>x.Id+" "+x.State));string now=String.Join("|",next.Select(x=>x.Id+" "+x.State));
            if(old!=now){
                var prior=current;devices=next;selecting=true;
                selector.ItemsSource=next;selector.Visibility=next.Count>1?Visibility.Visible:Visibility.Collapsed;
                var pick=next.Find(x=>prior!=null&&x.Id==prior.Id&&x.Ready)??next.Find(x=>x.Ready)??next.FirstOrDefault();
                selector.SelectedItem=pick;selecting=false;Select(pick);
            }else if(Ready()){
                ++polls;
                if(manual||polls%10==0)await Details(current);
                else if(mirror!=null||polls%3==0)CheckScreen();
            }
            if(startFiles.Length!=0&&(devices.Count!=1||!Ready())){startFiles=new string[0];Tell("请先选择已授权的手机，然后重新拖入文件");}
            if(manual)Tell(Ready()?"设备信息已更新":"请检查数据线和手机调试授权");
        }catch(Exception ex){if(manual||current!=null)Tell(ex.Message);current=null;devices.Clear();selector.Visibility=Visibility.Collapsed;State();}
        finally{refreshing=false;}
    }
    int detailRequest;
    async Task Details(Device d){
        int ticket=++detailRequest;
        // The worker must not mutate the selected Device. Publish name and
        // details together with their controls, and discard obsolete replies.
        var sample=new Device{Id=d.Id,State=d.State,ListedModel=d.ListedModel,Name=d.Name};
        try{
            await Task.Run(()=>Bridge.Update(sample));
            if(current!=d||ticket!=detailRequest)return;
            d.Name=sample.Name;d.Info=sample.Info;
            State();CheckScreen();
        }catch{
            if(current==d&&ticket==detailRequest)Get<TextBlock>("Info").Text="暂时无法读取设备信息";
        }
    }
    async void Select(Device d){
        var prev=current;current=d;State();
        if(!Ready())return;
        bool changed=prev==null||!prev.Ready||prev.Id!=d.Id;
        await Details(d);if(d!=current||closing)return;
        if(!waking&&changed&&devices.Count==1&&automatic.IsChecked==true&&!d.Wireless&&CastFor(d)==null)Mirror(false);
        if(startFiles.Length!=0&&devices.Count==1){var initial=startFiles;startFiles=new string[0];SendFiles(initial);}
    }
    async void Network(bool pairing){
        if(connecting)return;
        var info=pairing?pairInfo:connectInfo;
        try{
            connecting=true;State();
            var address=Bridge.Address(pairing?pairAddr.Text:connAddr.Text);
            var secret=pairing?code.Password:null;
            if(pairing&&!Regex.IsMatch(secret,@"^[0-9]{6}$"))throw new IOException("请输入手机上的六位配对码");
            if(pairing)code.Clear();
            info.Text=pairing?"正在配对…":"正在尝试连接…";
            var r=await Task.Run(()=>Bridge.Run((pairing?"pair ":"connect ")+address,25000,secret));
            if(pairing&&!r.Contains("Successfully paired"))throw new IOException("配对未完成，请重新获取配对码");
            if(!pairing&&!r.Contains("connected to"))throw new IOException("连接未完成，请检查端口");
            info.Text=pairing?"配对成功。若未自动连接，请填写下方的连接地址。":"已连接。";
            Refresh(false);if(!pairing&&r.Contains("connected to"))Page(0);
        }catch(Exception ex){info.Text=ex.Message;}
        finally{connecting=false;State();}
    }
    async void Disconnect(){
        var d=current;if(d==null||!d.Wireless||connecting)return;
        try{connecting=true;State();Bridge.SelectDevice(d.Id);await Task.Run(()=>Bridge.Run("disconnect "+Bridge.Q(d.Id)));connectInfo.Text="已发出断开请求。如需停止自动重连，请在手机上关闭无线调试。";Refresh(false);}
        catch(Exception ex){Tell(ex.Message);}finally{connecting=false;State();}
    }

    void Open(string file){try{Process.Start(new ProcessStartInfo(file){UseShellExecute=true});}catch{Tell("无法打开 "+file);}}
    void Choose(){
        if(!Ready()){Tell("请先接入 USB 设备或使用无线连接");return;}
        var dlg=new OpenFileDialog{Title="向手机发送文件",Multiselect=true,Filter="全部文件|*.*|图片和视频|*.png;*.jpg;*.jpeg;*.webp;*.mov;*.mp4;*.mkv|安卓应用|*.apk"};
        if(dlg.ShowDialog(w)==true)SendFiles(dlg.FileNames);
    }
    async void SendFiles(string[] paths,Device receiver=null){
        var d=receiver??current;
        if(!Online(d)){Tell("请先连接并授权一台安卓设备");return;}
        if(busy){Tell("请等当前一批文件传输完成");return;}
        paths=paths.Where(x=>!OriginatesHere(x,d.Id)).ToArray();
        if(paths.Length==0){Tell("文件已经在这台设备上");return;}
        var apk=paths.Where(x=>Bridge.Destination(x)=="安装应用").ToArray();
        if(apk.Length>0){
            string names=String.Join("\n",apk.Take(4).Select(x=>Path.GetFileName(x)));
            if(MessageBox.Show(w,"是否在 "+(d.Name??d.Id)+" 上安装这 "+apk.Length+" 个 APK？\n\n"+names+
                "\n\n仅安装可信来源的应用。若已安装同名应用，可能会更新现有版本。选择“否”将跳过安装包。","确认安装",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)
                paths=paths.Except(apk).ToArray();
        }
        if(paths.Length==0)return;
        if(!Online(d)){Tell("接收设备已断开");return;}
        busy=true;Page(0);P("Queue").Visibility=Visibility.Visible;string failure=null;progress.Maximum=paths.Length;progress.Value=0;progress.Visibility=Visibility.Visible;
        int sent=0,done=0;
        try{
            foreach(var path in paths){
                string name=Path.GetFileName(path);string dest=Bridge.Destination(path);
                queueInfo.Text=String.Format("{0} / {1}    {2}    ·    {3}  →  {4}",done+1,paths.Length,d.Name??d.Id,name,dest);
                try{
                    if(!Online(d))break;
                    PulseTransfer(d,1,path);
                    await Task.Run(()=>Bridge.Send(d.Id,path));sent++;
                    PulseTransfer(d,3,null);
                }
                catch(Exception ex){failure=name+" · "+ex.Message;}
                progress.Value=++done;
                if(!devices.Any(x=>x.Id==d.Id&&x.Ready))break;
            }
            if(sent==paths.Length){P("Queue").Visibility=Visibility.Collapsed;Tell("已传送 "+sent+" 个文件");}
            else{queueInfo.Text="已传送 "+sent+" / "+paths.Length+"    "+(failure??"设备已断开");}
        }finally{busy=false;progress.Visibility=Visibility.Collapsed;Refresh(false);}
    }
    bool stoppingCast;
    void RequestEndCast(){
        if(closing||stoppingCast)return;
        var active=CastFor(current);if(active==null)return;
        stoppingCast=true;State();EndMirror(active);
    }
    async void EndMirror(Process process){
        if(process==null)return;
        try{
            // A close request may arrive before SDL has created its first window.
            for(int i=0;i<30&&Tracked(process);i++){
                process.Refresh();
                if(process.HasExited)return;
                var handle=process.MainWindowHandle;
                if(handle!=IntPtr.Zero&&PostMessage(handle,0x0010,IntPtr.Zero,IntPtr.Zero)){
                    // A delayed window must leave a way to retry.
                    await Task.Delay(3200);break;
                }
                await Task.Delay(100);
            }
        }catch(InvalidOperationException){return;}
        catch(System.ComponentModel.Win32Exception){}
        if(Tracked(process)){closing=stoppingCast=false;State();Tell("投屏窗口尚未响应，请稍后重试");}
    }
    internal static string ReadDrop(string message,string tag){
        if(message==null||!message.StartsWith(tag,StringComparison.Ordinal))return null;
        var file=message.Substring(tag.Length);
        return Path.IsPathRooted(file)&&File.Exists(file)?file:null;
    }
    string MirrorArgs(string id){
        string args=Bridge.SelectDevice(id)+" --window-title="+Bridge.Q("投屏")+" --window-borderless --no-power-on"+
          " --hwdec=disabled --window-height="+FallbackHeight()+" --max-fps="+new[]{"30","60","90","120"}[fps.SelectedIndex];
        if(pinCast.IsChecked==true)args+=" --always-on-top";
        if(quality.SelectedIndex<3)args+=" --max-size="+new[]{"1024","1600","1920"}[quality.SelectedIndex];
        if(audio.IsChecked!=true)args+=" --no-audio";
        args+=" --keep-active --keyboard=uhid";


        if(clip.IsChecked!=true)args+=" --no-clipboard-autosync";
        return args;
    }
    // Window decorations are optional. A theme or rendering failure never
    // terminates a running cast, captures input or changes the video stream.
    static void StartPortal(Process owner){
        var path=Path.Combine(Bridge.Bin,"YingZhou.Portal.exe");
        if(!File.Exists(path))return;
        try{
            using(var child=Process.Start(new ProcessStartInfo(path,"--mirror "+owner.Id){
                WorkingDirectory=Bridge.Bin,UseShellExecute=false,CreateNoWindow=true
            })){}
        }catch(System.ComponentModel.Win32Exception){}
        catch(InvalidOperationException){}
    }
    async void Mirror(bool manual){
        if(!Ready()||CastFor(current)!=null||closing)return;
        var d=current;bool extra=mirror!=null;
        Process process=null;
        try{
            if(!extra)ResetControl();

            if(!extra&&manual&&d.Locked!=false)keyDeadline=DateTime.UtcNow.AddSeconds(12);
            var psi=Bridge.StartInfo("yingzhou-screen.exe",MirrorArgs(d.Id));
            ApplyStartSize(psi);
            var tag="YZ_DROP_"+Guid.NewGuid().ToString("N")+":";
            psi.EnvironmentVariables["YZ_DROP_TAG"]=tag;
            if(File.Exists(Path.Combine(Bridge.Bin,"YingZhou.Portal.exe")))psi.EnvironmentVariables["YZ_PORTAL_V2"]="1";
            // Position the second mirror only once both native client sizes are known.
            process=Process.Start(psi);
            var pending=new List<string>();
            var collect=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(260)};
            collect.Tick+=(s,e)=>{
                collect.Stop();var batch=pending.ToArray();pending.Clear();
                if(batch.Length>0&&Tracked(process)&&Online(d))SendFiles(batch,d);
                else if(batch.Length>0)Tell("投屏已结束，请重新选择接收设备");
            };
            process.OutputDataReceived+=(s,e)=>{
                string data=e.Data;
                if(StatusLine(data)){
                    if(!extra&&!w.Dispatcher.HasShutdownStarted)w.Dispatcher.BeginInvoke(new Action(()=>ReceiveStatus(process,data)));
                    return;
                }
                if(data==tag+"@pocket"){
                    if(!w.Dispatcher.HasShutdownStarted)w.Dispatcher.BeginInvoke(new Action(()=>{
                        if(Tracked(process)&&Online(d))OpenPocket(d);
                    }));
                    return;
                }
                var path=ReadDrop(data,tag);
                if(path!=null)w.Dispatcher.BeginInvoke(new Action(()=>{pending.Add(path);collect.Stop();collect.Start();}));
            };
            if(extra)additional.Add(d.Id,process);
            else{mirror=process;mirrored=d;mirroringId=d.Id;StartHint();}
            State();
            process.BeginOutputReadLine();process.BeginErrorReadLine();
            StartPortal(process);ApplyPin(process);SyncPair(extra);
            await Task.Run(()=>process.WaitForExit());
            bool good=process.ExitCode==0;
            if(!good&&!closing&&!stoppingCast)Tell("投屏中断，请检查连接或降低清晰度");
        }catch(Exception ex){Tell("投屏启动失败 "+ex.Message);}
        finally{
            if(extra)additional.Remove(d.Id);
            else if(ReferenceEquals(process,mirror)){
                StopHint();ResetControl();mirror=null;mirrored=null;mirroringId=null;
            }
            stoppingCast=false;
            if(process!=null)process.Dispose();
            if(!closing)SyncPair(false);
            State();if(closing&&!AnyCast)w.Close();
        }
    }
    void Run(string[] args){
        bool quiet=args.Length==1&&args[0]=="--start-minimized";
        startFiles=quiet?new string[0]:args;
        var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
        using(var f=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(f);
        w.MinWidth=Math.Min(w.MinWidth,SystemParameters.WorkArea.Width);w.MinHeight=Math.Min(w.MinHeight,SystemParameters.WorkArea.Height);
        w.Width=Math.Min(w.Width,SystemParameters.WorkArea.Width);w.Height=Math.Min(w.Height,SystemParameters.WorkArea.Height);
        w.MinHeight=Math.Min(w.MinHeight,w.Height);w.MinWidth=Math.Min(w.MinWidth,w.Width);
        Build();
        w.PreviewDragOver+=(s,e)=>{e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        w.PreviewDrop+=(s,e)=>{if(e.Data.GetDataPresent(DataFormats.FileDrop)){e.Handled=true;var files=(string[])e.Data.GetData(DataFormats.FileDrop);if(!TryKitDrop(files))SendFiles(files);}};
        messageTimer.Interval=TimeSpan.FromSeconds(4);messageTimer.Tick+=(s,e)=>{Get<Border>("Toast").Visibility=Visibility.Collapsed;messageTimer.Stop();};
        poll.Interval=TimeSpan.FromSeconds(3);poll.Tick+=(s,e)=>Refresh(false);
        w.Closing+=(s,e)=>{
            if(busy){Tell("文件正在传输，请完成后关闭");e.Cancel=true;return;}
            if(AnyCast){
                e.Cancel=true;
                if(!closing){closing=true;foreach(var process in Casts())EndMirror(process);}
                else Tell("正在结束投屏");
                return;
            }
            poll.Stop();
        };
        if(quiet){
            // After an idle update, wait for the user to bring the app back.
            // Do not start ADB, mirror the phone, or take the foreground.
            w.ShowActivated=false;w.WindowState=WindowState.Minimized;
            EventHandler restored=null;
            restored=(s,e)=>{
                if(w.WindowState==WindowState.Minimized)return;
                w.StateChanged-=restored;Refresh(false);poll.Start();
            };
            w.StateChanged+=restored;
        }else w.Loaded+=(s,e)=>{Refresh(false);poll.Start();};
        app.Run(w);
    }
    [STAThread] public static void Main(string[] args){
        var studio=new Studio();
        try{studio.Run(args);}
        catch(Exception ex){
            string msg=studio.w!=null&&studio.w.IsLoaded?"Richard的门运行时发生错误。":"Richard的门未能正常启动。";
            try{
                var file=Path.Combine(Path.GetTempPath(),"YingZhou-startup.log");
                File.WriteAllText(file,DateTime.Now.ToString("s")+"  3.18.0\n"+ex);
                msg+="\n错误日志已保存至 "+file;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            MessageBox.Show(msg+"\n"+ex.Message,"Richard的门");
        }
    }
}
