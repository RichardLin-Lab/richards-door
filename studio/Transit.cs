using System;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal sealed partial class Studio {
    readonly Dictionary<string,Process> additional=new Dictionary<string,Process>();
    bool AnyCast{get{return mirror!=null||additional.Count!=0;}}
    Process ExtraFor(Device d){Process p;return d!=null&&additional.TryGetValue(d.Id,out p)?p:null;}
    Process CastFor(Device d){return d!=null&&d.Id==mirroringId?mirror:ExtraFor(d);}
    Process[] Casts(){return additional.Values.Concat(new[]{mirror}).Where(x=>x!=null).ToArray();}
    bool Tracked(Process p){return p!=null&&(p==mirror||additional.ContainsValue(p));}
    int pairRevision;
    async void SyncPair(bool layout){
        int revision=++pairRevision;
        var sessions=Casts();
        if(sessions.Length==0)return;
        var ready=new bool[sessions.Length];
        try{
            for(int attempt=0;attempt<90&&!closing&&revision==pairRevision;attempt++){
                for(int i=0;i<sessions.Length;i++){
                    if(ready[i])continue;
                    var p=sessions[i];if(!Tracked(p))return;
                    p.Refresh();if(p.HasExited)return;
                    ready[i]=PortalHost.PairNotice(p.MainWindowHandle,sessions.Length!=2?0:p==mirror?1:2);
                }
                if(ready.All(x=>x)){
                    if(layout&&sessions.Length==2&&mirror!=null)AlignPair(mirror.MainWindowHandle,sessions.First(p=>p!=mirror).MainWindowHandle);
                    return;
                }
                await Task.Delay(85);
            }
        }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
    }
    void AlignPair(IntPtr first,IntPtr second){
        PortalHost.Box a,b;int head;
        if(IsZoomed(first)||IsZoomed(second)||!PortalHost.GetArea(first,out a,out head,1)||!PortalHost.GetArea(second,out b,out head,1))return;
        var area=System.Windows.Forms.Screen.FromHandle(second).WorkingArea;
        var primary=System.Windows.Forms.Screen.FromHandle(first).WorkingArea;
        if(area!=primary)return;
        int inset=(int)(FrameInset()*Math.Max(1,VisualTreeHelper.GetDpi(w).DpiScaleX));
        int width=a.Width+b.Width+4*inset;
        if(a.R+2*inset<=b.L||b.R+2*inset<=a.L)return;
        int right=area.Right-inset-b.Width;
        if(width<=area.Width){
            int left=area.Left+(area.Width-width)/2+inset;
            right=left+a.Width+2*inset;
            SetWindowPos(first,IntPtr.Zero,left,a.T,0,0,0x15);
        }
        SetWindowPos(second,IntPtr.Zero,Math.Max(area.Left,right),b.T,0,0,0x15);
    }
    bool Online(Device d){return d!=null&&d.Ready&&devices.Any(x=>x.Id==d.Id&&x.Ready);}
    ComboBox kitList;
    bool settingKit;
    void BuildWorkshop(){
        kitList=new ComboBox{MinWidth=110,MaxWidth=205};
        var tools=Row();
        tools.Children.Add(kitList);
        var editor=Path.Combine(DoorType.Assets,"DoorStudio.html");
        if(File.Exists(editor)){
            var make=Link("制作",()=>Open(editor));
            make.Margin=new Thickness(12,0,0,0);tools.Children.Add(make);
            kitList.MaxWidth=155;
        }
        var load=Link("导入",()=>{
            var dialog=new OpenFileDialog{InitialDirectory=DoorType.Assets,Filter="传送门主题|*.door",Title="导入传送门"};
            if(dialog.ShowDialog(w)==true)InstallKit(dialog.FileName);
        });
        load.Margin=new Thickness(12,0,0,0);tools.Children.Add(load);
        kitList.ToolTip="选择已导入的 .door 主题，或切回内置门";
        panes[1].Children.Add(Surface(SettingLine("\uE790","主题工坊",tools),11));
        UpdateKits();
        kitList.SelectionChanged+=(s,e)=>{
            if(settingKit||kitList.SelectedIndex<0)return;
            try{ApplyKit(kitList.SelectedItem as DoorKit);}
            catch(Exception){Tell("无法读取主题，请重新导入");UpdateKits();}
        };
    }
    void UpdateKits(){
        if(kitList==null)return;
        settingKit=true;
        try{
            kitList.Items.Clear();kitList.Items.Add("内置主题");int k=0;
            if(Directory.Exists(DoorKit.Folder)){
                foreach(var f in Directory.GetFiles(DoorKit.Folder,"*.door")){
                    if(!Regex.IsMatch(Path.GetFileNameWithoutExtension(f),"^[A-F0-9]{64}$"))continue;
                    try{
                        var item=DoorKit.Read(f,true);
                        int at=kitList.Items.Add(item);
                        if(DoorKit.Active!=null&&item.Key==DoorKit.Active.Key)k=at;
                    }catch(Exception){}
                }
            }
            kitList.SelectedIndex=k;
        }catch(IOException){}catch(UnauthorizedAccessException){}
        finally{settingKit=false;}
    }
    bool UseBuiltin(){
        try{
            DoorKit.Select(null);
            if(kitList!=null){settingKit=true;kitList.SelectedIndex=0;settingKit=false;}
            return true;
        }catch(Exception){Tell("无法切换主题");return false;}
    }
    void ApplyKit(DoorKit k){
        if(k!=null)k=DoorKit.Read(Path.Combine(DoorKit.Folder,k.Key+".door"));
        DoorKit.Select(k);
        if(k!=null)appearance.selected=k.Skin;
        appearance.SaveLook(true);
        appearance.Sample();
    }
    void InstallKit(string path){
        try{var kit=DoorKit.Import(path);ApplyKit(kit);UpdateKits();Tell("已应用 "+kit.Name);}
        catch(InvalidDataException ex){Tell("无法导入  ·  "+ex.Message);}
        catch(Exception){Tell("主题格式错误，请检查 .door 文件");}
    }
    bool TryKitDrop(string[] paths){
        if(P("Prefs").Visibility!=Visibility.Visible||settingsTab!=1||paths.Length!=1||
            !String.Equals(Path.GetExtension(paths[0]),".door",StringComparison.OrdinalIgnoreCase))return false;
        InstallKit(paths[0]);return true;
    }

    // Transfer feedback is deliberately independent of the copy. A failed shell
    // preview must not cancel a file, and a success halo requires a completed write.
    readonly Dictionary<string,DateTime> lastSend=new Dictionary<string,DateTime>();
    void PulseTransfer(Device device,int action,string file){
        if(!appearance.Animating||!SystemParameters.ClientAreaAnimation)return;
        try{
            var p=CastFor(device);IntPtr h=IntPtr.Zero;
            if(p!=null){p.Refresh();if(!p.HasExited)h=p.MainWindowHandle;}
            if(action==3){PortalHost.ParcelNotice(h,3);return;}
            DateTime last;string key=device.Id+"-"+action;
            if(lastSend.TryGetValue(key,out last)&&(DateTime.UtcNow-last).TotalMilliseconds<780)return;
            lastSend[key]=DateTime.UtcNow;
            if(h==IntPtr.Zero&&!shelf.IsVisible)return;
            Rect dest;
            if(h!=IntPtr.Zero){
                PortalHost.Box r;int head;
                if(!PortalHost.GetArea(h,out r,out head,1))return;
                dest=new Rect(r.L,r.T,r.Width,r.Height);
            }else{
                var xy=shelf.PointToScreen(new Point(shelf.ActualWidth*.5,shelf.ActualHeight*.5));
                dest=new Rect(xy.X-103,xy.Y-38,206,76);
            }
            var v=new Flight{mode=action,id=appearance.selected};
            if(file!=null&&Regex.IsMatch(file,@"\.(png|jpe?g|bmp)$",RegexOptions.IgnoreCase)&&new FileInfo(file).Length<16777216){
                try{
                    var bmp=new BitmapImage();bmp.BeginInit();bmp.DecodePixelWidth=160;bmp.DecodePixelHeight=120;
                    bmp.CacheOption=BitmapCacheOption.OnLoad;bmp.UriSource=new Uri(Path.GetFullPath(file));bmp.EndInit();
                    bmp.Freeze();v.thumbnail=bmp;
                }catch(Exception){}
            }
            var layer=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowInTaskbar=false,
                ShowActivated=false,Background=Brushes.Transparent,Focusable=false,IsHitTestVisible=false,
                ResizeMode=ResizeMode.NoResize,Content=v,Width=1,Height=1,Left=-20000,Top=-20000};
            var helper=new WindowInteropHelper(layer);
            helper.Owner=h!=IntPtr.Zero?h:new WindowInteropHelper(w).Handle;
            var wnd=helper.EnsureHandle();var src=HwndSource.FromHwnd(wnd);double k=src.CompositionTarget.TransformToDevice.M11;
            var style=GetWindowLong(wnd,-20);
            SetFlightStyle(wnd,-20,style|0x080000A0);
            if((GetWindowLong(wnd,-20)&0x08000020)!=0x08000020){layer.Close();return;}
            double ww=Math.Min(430,dest.Width/k),width=ww*.65+217;
            v.box=new Rect(width-90-ww*.5,105,ww,40);
            layer.Width=width;layer.Height=262;
            layer.Left=(dest.X+dest.Width*.5)/k-width+90;
            layer.Top=(dest.Y+dest.Height*.53)/k-126;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(14)};
            var clock=Stopwatch.StartNew();
            timer.Tick+=(s,e)=>{
                v.stamp=clock.Elapsed.TotalSeconds;
                if(v.stamp>.81){timer.Stop();layer.Close();}
                else v.InvalidateVisual();
            };
            layer.Closed+=(s,e)=>timer.Stop();
            layer.Show();timer.Start();
        }catch(Exception){}
    }
    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SetWindowLongW")]
    static extern int SetFlightStyle(IntPtr h,int index,int bits);
    sealed class Flight:FrameworkElement{
        public int mode,id;public double stamp;public Rect box;public ImageSource thumbnail;
        protected override void OnRender(DrawingContext d){PortalArt.Parcel(d,box,id,stamp,mode,thumbnail);}
    }
    // Only fetch a file on an explicit drag, Save As or send command.
    sealed class PocketEntry{
        public string name,path;public bool folder;
        public override string ToString(){return name;}
    }
    static readonly string[] roots={"Download","Pictures","DCIM","Movies","Music","Documents"};
    static void EnsureOpen(string id){
        var info=new Device{Id=id};Bridge.Screen(info);
        if(info.Locked!=false||info.Sleeping!=false)throw new IOException("请先在设备上解锁，再取文件");
    }
    static bool ValidName(string name){
        return name.Length>0&&name.Length<=200&&!name.StartsWith(".")&&name==name.Trim()&&!name.EndsWith(".")&&
            name.IndexOfAny(Path.GetInvalidFileNameChars())<0&&
            !Regex.IsMatch(name,@"^(con|prn|aux|nul|com[0-9]|lpt[0-9])(\.|$)",RegexOptions.IgnoreCase);
    }
    static string SafeRemote(string path){
        var bits=path.Split('/');
        if(bits.Length<3||bits[0]!=""||bits[1]!="sdcard"||!roots.Contains(bits[2])||bits.Skip(3).Any(x=>!ValidName(x)))
            throw new IOException("不支持这个路径");
        return "'"+path.Replace("'","'\\''")+"'";
    }
    static List<PocketEntry> Browse(string id,string folder){
        string safe=SafeRemote(folder);
        EnsureOpen(id);
        var result=new List<PocketEntry>();
        foreach(bool sub in new[]{true,false}){
            string query="find "+safe+" -mindepth 1 -maxdepth 1 -type "+(sub?"d":"f")+" -print0";
            string data=Bridge.Run(Bridge.SelectDevice(id)+"shell "+Bridge.Q(query),18000);
            foreach(string path in data.Split('\0')){
                if(!path.StartsWith(folder+"/",StringComparison.Ordinal))continue;
                string name=path.Substring(folder.Length+1);if(!ValidName(name))continue;
                result.Add(new PocketEntry{name=name,path=path,folder=sub});
            }
        }
        return result.OrderByDescending(x=>x.folder).ThenBy(x=>x.name,StringComparer.CurrentCultureIgnoreCase).ToList();
    }
    readonly string pocketDir=Path.Combine(Path.GetTempPath(),"Richard-"+Guid.NewGuid().ToString("N"));
    readonly Dictionary<string,string> sources=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    bool OriginatesHere(string file,string id){string origin;return sources.TryGetValue(file,out origin)&&id==origin;}
    static void Discard(string path){
        try{if(File.Exists(path))File.Delete(path);Directory.Delete(Path.GetDirectoryName(path),false);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void PurgePocket(){
        foreach(var name in sources.Keys.ToArray())Discard(name);
        sources.Clear();
        try{Directory.Delete(pocketDir,false);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    async Task<string> ReceiveFile(Device d,PocketEntry item){
        if(item.folder||!ValidName(item.name)||!item.path.EndsWith("/"+item.name,StringComparison.Ordinal))throw new IOException("请选择一个文件");
        SafeRemote(item.path);
        if(!Online(d))throw new IOException("来源设备已断开");
        var dir=Path.Combine(pocketDir,Guid.NewGuid().ToString("N"));
        string local=Path.Combine(dir,item.name);
        try{
            await Task.Run(()=>{
                EnsureOpen(d.Id);
                Directory.CreateDirectory(dir);
                Bridge.Run(Bridge.SelectDevice(d.Id)+"pull "+Bridge.Q(item.path)+" "+Bridge.Q(local),3600000);
                if(!File.Exists(local))throw new IOException("未收到文件");
                EnsureOpen(d.Id);
            });
            if(!Online(d))throw new IOException("设备已断开");
            sources.Add(local,d.Id);return local;
        }catch{Discard(local);throw;}
    }
    Window pocket;
    string pocketDevice;
    void OpenPocket(Device requested=null){
        Device source=requested??current;
        if(!Online(source)){Tell("请先选择已授权的手机");return;}
        if(pocket!=null&&pocketDevice!=source.Id)pocket.Close();
        if(pocket!=null){pocket.Activate();return;}
        pocketDevice=source.Id;
        var sheet=new Window{Owner=w,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,
            Width=435,Height=Math.Min(522,SystemParameters.WorkArea.Height),ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,
            WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=w.FontFamily};
        sheet.Resources.MergedDictionaries.Add(w.Resources);
        pocket=sheet;
#if LENS_FIXTURE
        sheet.ShowActivated=false;sheet.WindowStartupLocation=WindowStartupLocation.Manual;sheet.Left=-24000;sheet.Top=-24000;
#endif
        if(requested!=null){
            try{
                var host=CastFor(source);host.Refresh();
                var h=host.MainWindowHandle;
                PortalHost.Box region;int head;
                if(h!=IntPtr.Zero&&PortalHost.GetArea(h,out region,out head,1)){
                    var bounds=System.Windows.Forms.Screen.FromHandle(h).WorkingArea;
                    var src=PresentationSource.FromVisual(w);
                    double dpi=src==null?1:src.CompositionTarget.TransformToDevice.M11;
                    sheet.WindowStartupLocation=WindowStartupLocation.Manual;
                    double x=region.L/dpi-sheet.Width-44;
                    if(x<bounds.Left/dpi)x=region.R/dpi+44;
                    if(Casts().Length>1)x=(region.L+region.Width*.5)/dpi-sheet.Width*.5;
                    sheet.Left=Math.Max(bounds.Left/dpi,Math.Min(x,bounds.Right/dpi-sheet.Width));
                    sheet.Top=Math.Max(bounds.Top/dpi,Math.Min(region.T/dpi+20,bounds.Bottom/dpi-sheet.Height));
                    sheet.Topmost=pinCast.IsChecked==true;
                }
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
        var stack=new DockPanel();
        sheet.Content=new Border{Child=stack,Background=B("#131419"),BorderBrush=B("#494047"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(21),Padding=new Thickness(21,15,21,16)};
        var header=new DockPanel{Margin=new Thickness(0,0,0,9)};
        var close=Btn("","\uE8BB",()=>sheet.Close(),"flat");DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
        var display=T("从 "+(source.Name??source.Id)+" 取文件",18,paper,true);display.TextTrimming=TextTrimming.CharacterEllipsis;display.ToolTip=source.Id;
        header.Children.Add(display);header.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)sheet.DragMove();};
        DockPanel.SetDock(header,Dock.Top);stack.Children.Add(header);
        var folders=new ComboBox{ItemsSource=new[]{"下载","图片","相机","视频","音乐","文档"},Width=108};
        var pathText=T("",13,dim);pathText.TextTrimming=TextTrimming.CharacterEllipsis;
        var hint=T("拖到电脑或另一扇门  ·  双击保存",12,dim);hint.Margin=new Thickness(0,11,0,0);
        DockPanel.SetDock(hint,Dock.Bottom);stack.Children.Add(hint);
        var list=new ListBox{Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=B(paper)};
        ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
        string folder="";int version=0;bool running=false,closed=false;
        PocketEntry cached=null;string staged=null;
        Action<string> show=async path=>{
            if(running||closed)return;
            int ticket=++version;folder=path;
            pathText.Text=path.Count(c=>c=='/')>2?path.Substring(path.LastIndexOf('/')+1):"";pathText.ToolTip=path;
            hint.Text="正在读取…";list.Items.Clear();
            try{
                var items=await Task.Run(()=>Browse(source.Id,path));
                if(closed||ticket!=version)return;
                foreach(var entry in items){
                    var row=new DockPanel();
                    var symbol=Icon(entry.folder?"\uE8B7":"\uE8A5",entry.folder?warm:"#98ADC2",16);
                    symbol.Margin=new Thickness(3,0,13,0);row.Children.Add(symbol);
                    var label=T(entry.name,14,paper);label.TextTrimming=TextTrimming.CharacterEllipsis;
                    label.MaxWidth=300;row.Children.Add(label);
                    var line=new ListBoxItem{Content=row,Tag=entry,ToolTip=entry.name,Height=39,HorizontalContentAlignment=HorizontalAlignment.Stretch};
                    line.Selected+=(s,e)=>label.Foreground=B("#20202A");
                    line.Unselected+=(s,e)=>label.Foreground=B(paper);
                    list.Items.Add(line);
                }
                sheet.Height=Math.Min(Math.Min(522,SystemParameters.WorkArea.Height),185+Math.Max(3,items.Count)*39);
                hint.Text=items.Count==0?"文件夹为空":"拖到电脑或另一扇门  ·  双击保存  ·  右键发送";
            }catch(Exception ex){if(ticket==version)hint.Text=ex.Message;}
        };
        var bar=new DockPanel{Margin=new Thickness(0,0,0,10)};
        bar.Children.Add(folders);
        bar.Children.Add(Btn("","\uE74A",()=>{if(folder.Count(c=>c=='/')>2)show(folder.Substring(0,folder.LastIndexOf('/')));else show(folder);},"flat"));
        bar.Children.Add(pathText);DockPanel.SetDock(bar,Dock.Top);stack.Children.Add(bar);stack.Children.Add(list);
        folders.SelectionChanged+=(s,e)=>{if(folders.SelectedIndex>=0)show("/sdcard/"+roots[folders.SelectedIndex]);};
        Action<PocketEntry,int,Device> take=async (item,mode,target)=>{
            if(running||closed||busy){hint.Text="请等这次传送完成";return;}
            if(item.folder){show(item.path);return;}
            string save=null;
            if(mode==1){
                var picker=new SaveFileDialog{FileName=item.name,Title="保存到电脑",OverwritePrompt=true};
                if(picker.ShowDialog(sheet)!=true)return;save=picker.FileName;
            }
            running=true;busy=true;folders.IsEnabled=false;bool handedOff=false;
            try{
                hint.Text="正在取出，文件较大时可松手，准备好再拖";
                if(cached!=item||staged==null||!File.Exists(staged)){
                    staged=await ReceiveFile(source,item);cached=item;
                }else await Task.Run(()=>EnsureOpen(source.Id));
                if(closed)return;
                PulseTransfer(source,2,staged);
                if(target!=null){
                    if(!Online(target))throw new IOException("目标设备已断开");
                    handedOff=true;busy=false;SendFiles(new[]{staged},target);
                    hint.Text="请在主页查看进度";return;
                }
                if(mode==1){
                    await Task.Run(()=>File.Copy(staged,save,true));
                    hint.Text="已保存到电脑";
                }else{
                    hint.Text="已准备好，再拖一次即可";
                    if(Mouse.LeftButton==MouseButtonState.Pressed){
                        var data=new DataObject(DataFormats.FileDrop,new[]{staged});
                        handedOff=true;busy=false;var result=DragDrop.DoDragDrop(list,data,DragDropEffects.Copy);
                        if(result==DragDropEffects.Copy)hint.Text="已交给目标窗口";
                    }
                }
            }catch(Exception ex){hint.Text=ex.Message;}
            finally{if(!handedOff)busy=false;running=false;folders.IsEnabled=true;}
        };
        Point down=new Point();PocketEntry drag=null;
        list.PreviewMouseLeftButtonDown+=(s,e)=>{
            var line=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
            drag=line==null?null:line.Tag as PocketEntry;down=e.GetPosition(list);
            if(e.ClickCount==2&&drag!=null){var item=drag;drag=null;e.Handled=true;take(item,1,null);}
        };
        list.PreviewMouseLeftButtonUp+=(s,e)=>drag=null;
        list.PreviewMouseMove+=(s,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed){drag=null;return;}
            if(drag==null||drag.folder||(e.GetPosition(list)-down).Length<6)return;
            var item=drag;drag=null;take(item,0,null);
        };
        list.PreviewMouseRightButtonUp+=(s,e)=>{
            var line=ItemsControl.ContainerFromElement(list,e.OriginalSource as DependencyObject) as ListBoxItem;
            if(line==null)return;
            var item=line.Tag as PocketEntry;if(item==null||item.folder)return;
            var menu=new ContextMenu();
            var keep=new MenuItem{Header="保存到电脑"};keep.Click+=(a,b)=>take(item,1,null);menu.Items.Add(keep);
            foreach(var target in devices.Where(x=>x.Id!=source.Id&&x.Ready)){
                var peer=target;var action=new MenuItem{Header="发到 "+(peer.Name??peer.Id)+"  ·  "+peer.Id};
                action.Click+=(a,b)=>take(item,2,peer);menu.Items.Add(action);
            }
            menu.PlacementTarget=line;menu.IsOpen=true;e.Handled=true;
        };
        sheet.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape&&!running)sheet.Close();};
        sheet.Closing+=(s,e)=>{if(running){e.Cancel=true;hint.Text="取出完成后再关闭";}};
        sheet.Closed+=(s,e)=>{closed=true;version++;pocket=null;};
        sheet.Show();folders.SelectedIndex=0;
    }
}
