using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

internal sealed partial class Studio {
    const string warm="#FFB47C",paper="#F8F6F3",dim="#A5A4AD";
    readonly StackPanel[] panes=new StackPanel[5];
    readonly Button[] topics=new Button[5];
    int settingsTab;
    Appearance appearance;
    CheckBox titleRow,pinCast,doorMotion,doorSound;
    Grid castControls;
    ScalePreview sizeView;
    int pinnedRequest;
    const int defaultSize=78;
    int openingSize=defaultSize;
    string WindowFile{get{return Bridge.Config+".window";}}
    void FitActions(double width){
        if(cast==null||endCast==null)return;
        bool paired=endCast.Visibility==Visibility.Visible;
        bool tight=PanelWidth(width)<320;
        var inside=(StackPanel)cast.Content;
        inside.Children[2].Visibility=paired?Visibility.Collapsed:Visibility.Visible;
        inside.Children[0].Visibility=paired&&tight?Visibility.Collapsed:Visibility.Visible;
        ((StackPanel)endCast.Content).Children[0].Visibility=tight?Visibility.Collapsed:Visibility.Visible;
        if(paired){
            double padding=tight?11:18;
            cast.Padding=endCast.Padding=new Thickness(padding,12,padding,12);
            cast.Height=endCast.Height=tight?44:50;
            cast.HorizontalContentAlignment=endCast.HorizontalContentAlignment=HorizontalAlignment.Center;
            foreach(TextBlock child in inside.Children.OfType<TextBlock>())child.FontSize=tight?14:15;
            foreach(TextBlock child in ((StackPanel)endCast.Content).Children.OfType<TextBlock>())child.FontSize=tight?14:15;
        }else{
            cast.Height=double.NaN;
            bool compact=width<785||(w.ActualHeight>0?w.ActualHeight:w.Height)<553;
            cast.Padding=styleId==2||styleId==3||styleId==8?new Thickness(compact?18:24,13,compact?18:24,13):new Thickness(23,compact?12:15,23,compact?12:15);
            foreach(TextBlock child in inside.Children.OfType<TextBlock>())child.FontSize=16;
        }
        if(castControls!=null)castControls.Visibility=paired?Visibility.Visible:Visibility.Collapsed;
    }
    void ReadWindow(){
        bool pin=true;openingSize=defaultSize;
        try{
            if(File.Exists(WindowFile)){
                string[] parts=File.ReadAllText(WindowFile).Trim().Split(',');
                int n;
                if(parts.Length==2&&(parts[0]=="0"||parts[0]=="1")&&int.TryParse(parts[1],out n)&&n>=35&&n<=100){
                    pin=parts[0]=="1";openingSize=n;
                }
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        pinCast.IsChecked=pin;
    }
    void SaveWindow(){
        if(loading)return;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(WindowFile));
            File.WriteAllText(WindowFile,(pinCast.IsChecked==true?"1,":"0,")+openingSize);
        }catch(Exception){Tell("无法保存窗口设置");}
    }
    int FrameInset(){return Math.Max(50,PortalArt.GripWidth(appearance.selected)+6)+(appearance.controls?31:0);}
    int FallbackHeight(){
        return Math.Max(120,(int)Math.Round((SystemParameters.WorkArea.Height-2*FrameInset())*openingSize*.01));
    }
    void ApplyStartSize(ProcessStartInfo psi){
        psi.EnvironmentVariables["YZ_INITIAL_PERCENT"]=openingSize.ToString(System.Globalization.CultureInfo.InvariantCulture);
        psi.EnvironmentVariables["YZ_FRAME_MARGIN"]=FrameInset().ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    // SWP_NOACTIVATE, SWP_NOSIZE and SWP_NOMOVE. Pin only the native owner.
    internal static bool PinWindow(IntPtr handle,bool pin){
        return handle!=IntPtr.Zero&&SetWindowPos(handle,new IntPtr(pin?-1:-2),0,0,0,0,0x13);
    }
    async void ApplyPin(Process process){
        int revision=pinnedRequest;
        if(process==null)return;
        try{
            for(int i=0;i<65&&revision==pinnedRequest&&Tracked(process)&&!stoppingCast&&!closing;i++){
                process.Refresh();if(process.HasExited)return;
                IntPtr handle=process.MainWindowHandle;
                if(handle!=IntPtr.Zero){
                    bool pin=pinCast.IsChecked==true;
                    if(((GetWindowLong(handle,-20)&8)!=0)==pin||PinWindow(handle,pin))return;
                }
                await Task.Delay(100);
            }
        }catch(InvalidOperationException){return;}
        catch(System.ComponentModel.Win32Exception){}
        if(Tracked(process)&&revision==pinnedRequest&&!stoppingCast&&!closing)Tell("置顶设置将在下次投屏时生效");
    }
    void ShowSection(int index){
        settingsTab=index;
        for(int i=0;i<panes.Length;i++){
            var section=panes[i];bool on=i==index;
            section.Visibility=on?Visibility.Visible:Visibility.Collapsed;
            topics[i].Background=on?B("#32261F"):Brushes.Transparent;
            foreach(var t in ((StackPanel)topics[i].Content).Children.OfType<TextBlock>())
                t.Foreground=B(on?warm:"#B8B8C0");
        }
        Get<ScrollViewer>("Scroll").ScrollToHome();
        if(w.IsLoaded&&appearance!=null&&appearance.Animating&&SystemParameters.ClientAreaAnimation)
            panes[index].BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(.45,1,TimeSpan.FromMilliseconds(185)){FillBehavior=FillBehavior.Stop});
    }
    Border Surface(UIElement child,int top=13){
        return new Border{Background=B("#19191D"),BorderBrush=B("#2C2C31"),BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(17),Padding=new Thickness(18,0,18,0),Child=child,Margin=new Thickness(0,top,0,0)};
    }
    Grid SettingLine(string glyph,string title,FrameworkElement control,string detail=null){
        var g=new Grid{MinHeight=detail==null?57:71};
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(33)});
        g.ColumnDefinitions.Add(new ColumnDefinition());
        g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        g.Children.Add(Icon(glyph,"#D3C5BA",17));
        var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,7,8,7)};
        text.Children.Add(T(title,14,paper,true));
        if(detail!=null){
            var note=T(detail,12,dim);note.Margin=new Thickness(0,4,0,0);text.Children.Add(note);
        }
        Grid.SetColumn(text,1);g.Children.Add(text);
        Grid.SetColumn(control,2);g.Children.Add(control);
        control.Margin=new Thickness();control.VerticalAlignment=VerticalAlignment.Center;
        AutomationProperties.SetName(control,title);
        return g;
    }
    Border Rows(int gap,params Grid[] rows){
        var group=new StackPanel();
        foreach(var g in rows){
            if(group.Children.Count>0)group.Children.Add(new Border{Height=1,Background=B("#2C2C31"),Margin=new Thickness(32,0,0,0)});
            group.Children.Add(g);
        }
        return Surface(group,gap);
    }
    Button Link(string text,Action cmd){
        var b=Btn(text,"",cmd,"flat");b.Padding=new Thickness(4,5,4,5);return b;
    }
    void Preferences(){
        var body=new Grid();
        P("Prefs").Children.Add(body);
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(145)});
        body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(23)});
        body.ColumnDefinitions.Add(new ColumnDefinition());
        var rail=new StackPanel{Margin=new Thickness(0,4,0,0)};
        body.Children.Add(rail);
        var names=new[]{"投屏窗口","传送门","画面与声音","主页外观","关于"};
        var symbols=new[]{"\uE7F4","\uE8B9","\uE9E9","\uE790","\uE946"};
        for(int i=0;i<names.Length;i++){
            int number=i;
            var btn=Btn(names[i],symbols[i],()=>ShowSection(number),"flat");
            btn.Margin=new Thickness(0,0,0,5);btn.Padding=new Thickness(15,0,5,0);btn.Height=44;
            if(i==4)rail.Children.Add(new Border{Height=1,Background=B("#303035"),Margin=new Thickness(13,11,14,16)});
            ((TextBlock)((StackPanel)btn.Content).Children[0]).Margin=new Thickness(0,0,13,0);
            topics[i]=btn;rail.Children.Add(btn);
            var page=new StackPanel{Visibility=Visibility.Collapsed};
            Grid.SetColumn(page,2);panes[i]=page;body.Children.Add(page);
            if(i!=0){
                var heading=T(names[i],23,paper,true);heading.Margin=new Thickness(0,4,0,15);page.Children.Add(heading);
            }
        }
        pinCast=new CheckBox();ReadWindow();
        titleRow=new CheckBox();doorMotion=new CheckBox();doorSound=new CheckBox();
        appearance=new Appearance(this);
        sizeView=new ScalePreview(this,openingSize);
        panes[0].Children.Add(sizeView);
        panes[0].Children.Add(Rows(14,
            SettingLine("\uE718","自动置顶",pinCast,"投屏窗口保持在其他窗口前面"),
            SettingLine("\uE8A7","显示投屏标题栏",titleRow,"隐藏后仍可拖动门框，拉动四角缩放")));
        pinCast.Click+=(s,e)=>{SaveWindow();pinnedRequest++;foreach(var process in Casts())ApplyPin(process);};
        titleRow.Click+=(s,e)=>{appearance.controls=titleRow.IsChecked==true;appearance.SaveLook();};
        var actions=Row();
        actions.Children.Add(Link("最小化",()=>WindowAction(0)));
        var expand=Link("最大化 / 还原",()=>WindowAction(1));expand.Margin=new Thickness(12,0,0,0);actions.Children.Add(expand);
        castControls=SettingLine("\uE740","当前投屏",actions);
        castControls.Margin=new Thickness(18,0,18,0);panes[0].Children.Add(castControls);
        panes[1].Children.Add(appearance.View);
        panes[1].Children.Add(appearance.FireChoices);
        var soundGrid=new UniformGrid{Columns=2,Rows=1};
        var motionLine=SettingLine("\uE768","动态特效",doorMotion);motionLine.Margin=new Thickness(0,0,22,0);
        var soundLine=SettingLine("\uE995","传送门音效",doorSound);soundLine.Margin=new Thickness(22,0,0,0);
        soundGrid.Children.Add(motionLine);soundGrid.Children.Add(soundLine);panes[1].Children.Add(Surface(soundGrid));
        BuildWorkshop();
        doorMotion.Click+=(s,e)=>appearance.ToggleMotion();
        doorSound.Click+=(s,e)=>appearance.ToggleSound();
        quality.ItemsSource=new[]{"流畅 · 1024","均衡 · 1600","高清 · 1920","原始分辨率"};
        fps.ItemsSource=new[]{"30 帧","60 帧","90 帧","120 帧"};
        foreach(var combo in new[]{quality,fps}){combo.Width=149;combo.SelectionChanged+=(s,e)=>Save();}
        foreach(var c in new[]{audio,clip,automatic}){c.Checked+=(s,e)=>Save();c.Unchecked+=(s,e)=>Save();}
        panes[2].Children.Add(Rows(0,SettingLine("\uE7F4","画面长边",quality),SettingLine("\uE9D9","最高帧率",fps),
            SettingLine("\uE767","手机声音转到电脑",audio)));
        panes[2].Children.Add(Rows(14,SettingLine("\uE8C8","同步剪贴板",clip),
            SettingLine("\uE88E","连接 USB 后自动投屏",automatic,"仅在连接一台已授权设备时启动")));
        var next=T("画质和声音设置将在下次投屏时生效。",12,dim);
        next.Margin=new Thickness(3,12,0,0);panes[2].Children.Add(next);
        string value="110000011";
        if(File.Exists(Bridge.Config)){
            string v=File.ReadAllText(Bridge.Config).Trim();
            if(Regex.IsMatch(v,@"^[0-3]{2}[01]{5}$"))v+="11";
            if(Regex.IsMatch(v,@"^[0-3]{2}[01]{7}$"))value=v;
        }
        quality.SelectedIndex=value[0]-'0';fps.SelectedIndex=value[1]-'0';
        audio.IsChecked=value[2]=='1';clip.IsChecked=value[5]=='1';automatic.IsChecked=value[6]=='1';
        Catalogue();
        var title=T("Richard的门",34,paper,true);title.FontFamily=DoorType.Headline;
        var stamp=Row();stamp.Margin=new Thickness(2,12,0,20);
        var appMark=new Image{Width=61,Height=61,Margin=new Thickness(0,0,15,0)};
        appMark.SetBinding(Image.SourceProperty,new System.Windows.Data.Binding("Source"){Source=Get<Image>("Mark")});
        stamp.Children.Add(appMark);
        var brand=new StackPanel();brand.Children.Add(title);brand.Children.Add(T("3.18.0    /    Windows x64",13,dim));stamp.Children.Add(brand);
        panes[4].Children.Add(stamp);
        panes[4].Children.Add(Rows(0,SettingLine("\uE943","开源许可",Link("查看  ↗",()=>Open(Path.Combine(Bridge.Bin,"LICENSE.txt")))),
            SettingLine("\uE8D6","音效来源",Link("查看  ↗",()=>Open(Path.Combine(Bridge.Bin,"sounds","来源.txt")))),
            SettingLine("\uE8D2","字体许可",Link("查看  ↗",()=>Open(Path.Combine(DoorType.Assets,"SmileySans-LICENSE.txt"))))));
        var tribute=new StackPanel{Margin=new Thickness(0,15,0,16)};
        var tributeTitle=Row();
        var star=Icon("\uE734",warm,15);
        star.Margin=new Thickness(0,0,10,0);
        tributeTitle.Children.Add(star);
        tributeTitle.Children.Add(T("致敬这些作品的创作者",14,warm,true));
        tribute.Children.Add(tributeTitle);
        var works=new WrapPanel{Margin=new Thickness(19,7,0,0)};
        string[] credits={"奇异博士","我的世界","瑞克和莫蒂","JOJO 的奇妙冒险","鬼灭之刃",
            "传送门 2","钢之炼金术师","瑞奇与叮当","铃芽之旅","火影忍者"};
        foreach(string work in credits){
            if(work=="火影忍者"&&PortalArt.Names.Length<=9)continue;
            var label=T("《"+work+"》",13,"#D1CED0");
            label.LineHeight=23;
            label.Margin=new Thickness(0,0,6,0);
            works.Children.Add(label);
        }
        tribute.Children.Add(works);
        panes[4].Children.Add(Surface(tribute));
        loading=false;
    }
    sealed class Appearance {
        readonly Studio app;
        readonly PortalAudio clips;
        public readonly UniformGrid View=new UniformGrid{Rows=0,Columns=3,Margin=new Thickness(-5,-5,-5,-5)};
        readonly Button[] buttons=new Button[PortalArt.Names.Length];
        readonly Border[] checks=new Border[PortalArt.Names.Length];
        public readonly Border FireChoices;
        readonly Button[] fireButtons=new Button[PortalArt.FireNames.Length];
        readonly DoorSample sample;
        int preview=-1;
        internal int selected;
        internal bool motion,speaker,controls;
        internal bool Animating{get{return motion;}}
        public Appearance(Studio parent){
            sample=new DoorSample(this);app=parent;clips=new PortalAudio(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"core","sounds"));
            app.w.Closed+=(s,e)=>clips.Dispose();
            View.IsVisibleChanged+=(s,e)=>{if(!View.IsVisible)clips.Stop();};
            var choices=new UniformGrid{Rows=1,Columns=3};
            FireChoices=new Border{Child=choices,Margin=new Thickness(0,12,0,0),Padding=new Thickness(4),
                Background=PortalArt.B("181719"),BorderBrush=PortalArt.B("332922"),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(13)};
            AutomationProperties.SetName(FireChoices,"奇异博士传送门开场");
            for(int i=0;i<fireButtons.Length;i++){
                int n=i;
                var btn=app.Btn(PortalArt.FireNames[n],"",()=>PickFire(n),"flat");
                btn.Padding=new Thickness(5,4,5,4);btn.Height=33;
                btn.Tag=new CornerRadius(9);btn.HorizontalContentAlignment=HorizontalAlignment.Center;
                string[] glyphs={"M12,2 A7,7 0 1 1 6,2 M8,1 L12,2 10,5",
                    "M6,4 A5,5 0 1 1 5.99,4 M13,4 A5,5 0 1 1 12.99,4",
                    "M1,2 H17 M3,5 V12 M7,5 V9 M11,5 V16 M15,5 V11"};
                var g=new System.Windows.Shapes.Path{Data=Geometry.Parse(glyphs[n]),StrokeThickness=1.35,
                    StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=19,Height=16,
                    Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,7,0)};
                ((StackPanel)btn.Content).Children.Insert(0,g);
                AutomationProperties.SetName(btn,PortalArt.FireNames[n]+"开场");
                choices.Children.Add(btn);fireButtons[i]=btn;
            }
            foreach(int index in PortalArt.Order){
                int id=index;
                var key=app.Btn("","",()=>Pick(id),"flat");
                key.Padding=new Thickness(0);key.Margin=new Thickness(5);key.Height=102;
                key.Tag=new CornerRadius(13);key.HorizontalContentAlignment=HorizontalAlignment.Stretch;
                key.BorderThickness=new Thickness(1);
                AutomationProperties.SetName(key,PortalArt.Names[id]);
                var layer=new Grid{Height=98};
                var art=new Image{Source=Thumbnail(id),Width=130,Height=70,VerticalAlignment=VerticalAlignment.Top,
                    HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,2,0,0),IsHitTestVisible=false};
                var caption=app.T(PortalArt.Names[id],13,paper,true);
                caption.HorizontalAlignment=HorizontalAlignment.Center;caption.VerticalAlignment=VerticalAlignment.Bottom;
                caption.Margin=new Thickness(0,0,0,8);
                layer.Children.Add(art);layer.Children.Add(caption);
                var mark=new Border{Width=17,Height=17,CornerRadius=new CornerRadius(10),Background=PortalArt.B(PortalArt.Accent[id]),
                    HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,9,9,0)};
                var check=app.Icon("\uE73E","#100E13",10);check.HorizontalAlignment=HorizontalAlignment.Center;mark.Child=check;
                layer.Children.Add(mark);key.Content=layer;buttons[id]=key;checks[id]=mark;
                View.Children.Add(key);
            }
            Refresh();
        }
        internal void Fit(double clientHeight){
            // Short windows scroll. Keep enough room to see the seal and its opening.
            double height=Math.Max(buttons.Length>9?82:60,Math.Min(102,Math.Floor((clientHeight-322)/Math.Ceiling(buttons.Length/3.0))));
            foreach(var button in buttons){
                if(button==null||button.Height==height)continue;
                button.Height=height;
                var layer=(Grid)button.Content;layer.Height=height-4;
                ((Image)layer.Children[0]).Height=height-32;
            }
        }
        static BitmapSource Thumbnail(int id){
            var v=new DrawingVisual();
            using(var d=v.RenderOpen()){
                d.PushTransform(new TranslateTransform(204,111));
                if(id==9){
                    // Light ink keeps the seal legible at icon size on the dark picker.
                    d.PushTransform(new ScaleTransform(10.7,10.7));
                    PortalArt.Mark(d,id,0,0);
                    d.Pop();
                }else if(id>=10){
                    double time=id==11?PortalArt.Contact+.06:.791;
                    var crop=new Rect(-166,-92,332,184);
                    d.PushClip(new RectangleGeometry(crop,23,23));
                    // Portrait props stay recognisable in the compact picker.
                    double zoom=id==11?1.93:1.03;
                    d.PushTransform(new ScaleTransform(zoom,zoom));
                    d.PushTransform(new TranslateTransform(id==11?-32:0,id==11?33:23));
                    PortalArt.DemoFrame(d,crop,id,time);
                    d.Pop();d.Pop();
                    d.Pop();
                }else{
                d.PushTransform(new ScaleTransform(id==1?.66:.81,id==1?.66:.81));
                var r=new Rect(-124,-61,248,122);
                d.DrawRectangle(PortalArt.Grad("101016",PortalArt.Base[id],50),null,r);
                PortalArt.Paint(d,r,id,2.13,true,true);
                d.PushTransform(new ScaleTransform(3.9,3.9));
                PortalArt.Mark(d,id,0,0);
                d.Pop();d.Pop();
                }
                d.Pop();
            }
            var result=new RenderTargetBitmap(408,222,96,96,PixelFormats.Pbgra32);
            result.Render(v);result.Freeze();return result;
        }
        internal void Refresh(){
            DoorKit.Sync();
            var text=PortalHost.ReadStyle();
            PortalArt.FireStyle=PortalHost.ReadFire(text);
            PortalHost.Decode(text,out selected,out motion,out speaker,out controls);
            DrawState();
        }
        void DrawState(){
            bool want=selected==0&&DoorKit.Active==null;
            FireChoices.Visibility=want?Visibility.Visible:Visibility.Collapsed;
            if(!motion)sample.Stop();
            if(want)for(int i=0;i<fireButtons.Length;i++){
                var btn=fireButtons[i];bool on=PortalArt.FireStyle==i;
                var row=(StackPanel)btn.Content;
                btn.Background=on?(Brush)PortalArt.Grad("583017","3A2419",25):Brushes.Transparent;
                ((TextBlock)row.Children[1]).Foreground=PortalArt.B(on?"FFE1B8":"BDB7B2");
                ((System.Windows.Shapes.Path)row.Children[0]).Stroke=PortalArt.B(on?"FFAB49":"A39A93");
                AutomationProperties.SetItemStatus(btn,on?"已选中":"");
            }
            app.titleRow.IsChecked=controls;app.doorMotion.IsChecked=motion;app.doorSound.IsChecked=speaker;
            if(preview!=selected){
                for(int i=0;i<buttons.Length;i++){
                    bool on=i==selected;
                    buttons[i].Background=PortalArt.Grad((on?"49":"20")+PortalArt.Accent[i],"19191E",90);
                    buttons[i].BorderBrush=PortalArt.B(on?PortalArt.Accent[i]:"323136");
                    checks[i].Visibility=on?Visibility.Visible:Visibility.Collapsed;
                }
                preview=selected;
            }
            if(app.sizeView!=null)app.sizeView.InvalidateVisual();
        }
        internal void InvalidateVisual(){DrawState();}
        internal void Pick(int id){
            if(!app.UseBuiltin())return;
            selected=id;
            SaveLook(true);PreviewOpening();
        }
        void PickFire(int index){
            if(selected!=0||DoorKit.Active!=null)return;
            PortalArt.FireStyle=index;
            SaveLook(true);PreviewOpening();
        }
        void PreviewOpening(){
            Sample();
            if(app.AnyCast||!motion||!View.IsVisible||!SystemParameters.ClientAreaAnimation)return;
            sample.Play((Grid)buttons[selected].Content,selected);
        }
        // Replay inside the existing tile only, with no projection and no
        // polling in the background. The original thumbnail returns on stop.
        sealed class DoorSample:FrameworkElement {
            readonly Stopwatch time=new Stopwatch();
            Grid tile;
            int kind;
            readonly Appearance owner;
            bool ending;
            double stamp,bias,lastDraw;
            static readonly Rect box=new Rect(-120,-61,240,122);
            DrawingGroup shell;
            public DoorSample(Appearance appearance){
                owner=appearance;
                IsHitTestVisible=false;ClipToBounds=true;
                Margin=new Thickness(0,1,0,24);
                IsVisibleChanged+=(s,e)=>{
                    if(!IsVisible&&tile!=null)Dispatcher.BeginInvoke(new Action(()=>{if(!IsVisible)Stop();}));
                };
            }
            public void Play(Grid grid,int id){
                Stop();kind=id;tile=grid;ending=false;stamp=bias=0;if(id==11)PortalArt.NextLanding();
                lastDraw=-1;
                shell=new DrawingGroup();
                using(var d=shell.Open())PortalArt.Paint(d,box,id,0,true,false);
                if(shell.CanFreeze)shell.Freeze();
                grid.Children[0].Visibility=Visibility.Hidden;grid.Children.Insert(1,this);
                time.Restart();CompositionTarget.Rendering+=Tick;
            }
            public void Stop(){
                if(tile==null)return;
                time.Stop();CompositionTarget.Rendering-=Tick;shell=null;
                var parent=tile;tile=null;parent.Children.Remove(this);
                parent.Children[0].Visibility=Visibility.Visible;
            }
            void Tick(object sender,EventArgs args){
                if(!IsVisible||owner.app.AnyCast||!owner.motion){owner.clips.Stop();Stop();return;}
                double now=time.Elapsed.TotalSeconds;
                // Follow waveOut until the opening finishes. When the close
                // clip starts its sample counter resets, but the picture must not.
                if(!ending&&owner.clips.Busy)bias=owner.clips.Elapsed-now;
                stamp=Math.Max(stamp,now+bias);
                double exit=stamp-PortalArt.PreviewOut(kind);
                if(exit>=PortalArt.CloseDuration(kind)){Stop();return;}
                if(!ending&&exit>=0){
                    ending=true;
                    owner.clips.Play(kind,owner.speaker,true);
                }
                // After the reveal only the ambient border moves. Leave
                // the entrance and exit at the display's full cadence.
                if(exit<0&&stamp>=PortalArt.OpenEnd(kind)&&stamp-lastDraw<1.0/30)return;
                lastDraw=stamp;
                InvalidateVisual();
            }
            protected override void OnRender(DrawingContext dc){
                if(tile==null||ActualHeight<2||ActualWidth<2)return;
                double k=Math.Min(ActualWidth/350,ActualHeight/210);
                dc.PushTransform(new TranslateTransform(ActualWidth*.5,ActualHeight*.5));
                dc.PushTransform(new ScaleTransform(k,k));
                PortalArt.DemoFrame(dc,box,kind,stamp,shell);
                dc.Pop();dc.Pop();
            }
        }
        internal void Sample(){
            sample.Stop();
            if(app.AnyCast||!speaker)clips.Stop();else clips.Play(selected,true);
        }
        internal void ToggleSound(){speaker=app.doorSound.IsChecked==true;if(!speaker)clips.Stop();SaveLook();}
        internal void ToggleMotion(){motion=app.doorMotion.IsChecked==true;SaveLook();app.SyncBackdrop();}
        internal void SaveLook(bool replay=false){
            try{PortalHost.WriteStyle(selected,motion,speaker,controls,replay);}
            catch(Exception){app.Tell("无法保存投屏外观");}
            DrawState();
        }
    }

    // A real Slider keeps keyboard and UI Automation support. Dragging the
    // scale or the small phone changes only next-launch sizing, never stream quality.
    sealed class ScalePreview:Slider {
        readonly Studio app;
        readonly BitmapSource backdrop;
        readonly Stopwatch time=Stopwatch.StartNew();
        bool active,phoneDrag,changing;
        double downY,initial,shown,last,until;
        public ScalePreview(Studio host,int start){
            app=host;
            Minimum=35;Maximum=100;SmallChange=1;LargeChange=5;TickFrequency=1;IsSnapToTickEnabled=true;
            Height=282;Focusable=true;Cursor=Cursors.SizeWE;
            Template=new ControlTemplate(typeof(Slider)){VisualTree=new FrameworkElementFactory(typeof(Border))};
            AutomationProperties.SetName(this,"初始投屏大小，百分比");
            AutomationProperties.SetHelpText(this,"左右键微调，拖动手机或标尺，下次打开投屏时生效。");
            backdrop=ImageFile(LiveLens.Poster,960);shown=start;Value=start;
            ValueChanged+=(s,e)=>{
                app.openingSize=(int)Math.Round(Value);
                if(!changing)app.SaveWindow();
                Pulse();
            };
            IsVisibleChanged+=(s,e)=>{if(IsVisible){shown=Value;Pulse();}else Stop();};
            Unloaded+=(s,e)=>Stop();
            LostMouseCapture+=(s,e)=>Commit();
            MouseEnter+=(s,e)=>Pulse();
            SizeChanged+=(s,e)=>InvalidateVisual();
        }
        double Now{get{return time.Elapsed.TotalSeconds;}}
        void Pulse(){
            if(!IsVisible||!app.appearance.Animating||!SystemParameters.ClientAreaAnimation){shown=Value;InvalidateVisual();return;}
            until=Now+1.15;
            if(!active){active=true;last=Now;CompositionTarget.Rendering+=Tick;}
        }
        void Tick(object sender,EventArgs e){
            double now=Now;
            if(!IsVisible||now>=until||!app.appearance.Animating){Stop();return;}
            shown+=(Value-shown)*(1-Math.Exp(-23*(now-last)));last=now;InvalidateVisual();
        }
        void Stop(){
            if(active){CompositionTarget.Rendering-=Tick;active=false;}
            shown=Value;InvalidateVisual();
        }
        double StartX{get{return 32;}}
        double EndX{get{return Math.Max(175,ActualWidth*.49);}}
        double PhoneX{get{return ActualWidth*.754;}}
        void Change(Point p){
            double z=phoneDrag?initial+(downY-p.Y)*.56:35+65*(p.X-StartX)/(EndX-StartX);
            Value=Math.Round(Math.Max(35,Math.Min(100,z)));
        }
        void Commit(){
            if(!changing)return;
            changing=false;app.SaveWindow();
        }
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e){
            Focus();var p=e.GetPosition(this);phoneDrag=p.X>EndX+26;
            if(!phoneDrag&&p.Y<ActualHeight-117){if(e.ClickCount==2)Value=defaultSize;e.Handled=true;return;}
            initial=Value;downY=p.Y;changing=CaptureMouse();
            if(changing){Change(p);Pulse();}e.Handled=true;
        }
        protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e){
            if(changing){Change(e.GetPosition(this));Commit();ReleaseMouseCapture();e.Handled=true;}
        }
        protected override void OnMouseMove(MouseEventArgs e){
            var p=e.GetPosition(this);
            if(changing){Change(p);e.Handled=true;return;}
            Cursor=p.X>EndX+26?Cursors.SizeNS:p.Y<ActualHeight-117?Cursors.Arrow:Cursors.SizeWE;
        }
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e){
            if(!IsKeyboardFocusWithin&&!IsMouseOver)return;
            Value=Math.Round(Math.Min(100,Math.Max(35,Value+Math.Sign(e.Delta)*2)));e.Handled=true;
        }
        static void LabelAt(DrawingContext d,string txt,double x,double y,double size,string color,bool strong=false,bool center=false){
            var face=new Typeface(new FontFamily("Segoe UI, Microsoft YaHei UI"),FontStyles.Normal,strong?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
            var ft=new FormattedText(txt,System.Globalization.CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,face,size,PortalArt.B(color),1);
            d.DrawText(ft,new Point(x-(center?ft.Width*.5:0),y-ft.Height*.5));
        }
        static Pen Stroke(string color,double size){return new Pen(PortalArt.B(color),size);}
        static void Light(DrawingContext d,double x,double y,double r,string col){
            d.DrawEllipse(PortalArt.B(col),null,new Point(x,y),r,r);
        }
        protected override void OnRender(DrawingContext d){
            double w=ActualWidth,h=ActualHeight;
            if(w<230||h<140)return;
            var box=new Rect(.5,.5,w-1,h-1);
            d.PushClip(new RectangleGeometry(box,20,20));
            d.DrawRectangle(PortalArt.Grad("15151A","08080C",8),null,box);
            double cx=PhoneX,cy=h*.49,t=Now,k=shown/100;
            double pulse=active?Math.Max(0,Math.Min(1,until-t)):0;
            PortalArt.Glow(d,cx,cy,w*.45,h*.83,"4A8B492D");
            if(backdrop!=null){
                d.PushOpacity(.24);d.DrawImage(backdrop,new Rect(cx-h*1.24,cy-h*.51,h*1.9,h*1.04));d.Pop();
            }
            d.DrawRectangle(PortalArt.Grad("FF17171C","0017171C",0),null,new Rect(0,0,cx,h));
            var rnd=new Random(194);
            for(int i=0;i<134;i++){
                double x=w*(.36+rnd.NextDouble()*.66),y=h*rnd.NextDouble();
                Light(d,x,y,.25+rnd.NextDouble()*.74,i%7==1?"A3FFECD0":"57E5DCF9");
            }
            double radius=Math.Min(w*.197,139)*(.6+.47*k),rot=-16+3*(k-.72);
            d.PushTransform(new RotateTransform(rot,cx,cy));
            for(int i=0;i<4;i++){
                double v=.79+.152*i;
                d.DrawEllipse(null,Stroke(i==2?"BDFFB875":"4BE6B580",i==2?1.15:.82),new Point(cx,cy),radius*v,radius*v*.46);
            }
            for(int j=0;j<3;j++){
                double theta=2.094*j+.2+(k-.5)*3.9;
                double x=cx+radius*1.094*Math.Cos(theta),y=cy+radius*1.094*.46*Math.Sin(theta);
                PortalArt.Glow(d,x,y,10+6*pulse,10+6*pulse,"BBFA8541");Light(d,x,y,j==1?3.5:2.1,"FFF2CE");
            }
            d.Pop();
            double ph=h*.806*k,pw=ph*.474,px=cx-pw/2,py=cy-ph/2,round=pw*.155;
            PortalArt.Glow(d,cx,cy+ph*.50,pw*1.25,19,"83FF8736");
            var phone=new Rect(px,py,pw,ph);
            d.DrawRoundedRectangle(PortalArt.Grad("FFDFBA","67483C",76),Stroke("FFDBB4",.7),phone,round,round);
            phone.Inflate(-2.5,-2.5);
            d.DrawRoundedRectangle(Brushes.Black,null,phone,round-1,round-1);
            phone.Inflate(-2,-2);
            d.PushClip(new RectangleGeometry(phone,round-3,round-3));
            d.DrawRectangle(PortalArt.Grad("0F1427","2A1217",65),null,phone);
            if(backdrop!=null)d.DrawImage(backdrop,new Rect(cx-ph*1.32,cy-ph*.486,ph*1.86,ph));
            Light(d,cx,py+ph*.064,pw*.025,"010103");
            PortalArt.R(d,"E8E7E5",cx-pw*.125,py+ph-9,pw*.25,1.6,.8);
            d.Pop();
            double guide=px+pw+17;
            PortalArt.Line(d,"A6FFBC82",.85,guide,py,guide,py+ph);
            foreach(double yy in new[]{py,py+ph})PortalArt.Line(d,"FFF2D4",1,guide-3,yy,guide+3,yy);
            double left=StartX,x2=EndX,baseY=h-72,offset=Math.Max(0,282-h);
            LabelAt(d,"初始投屏大小",left,37-offset*.20,16,"F1E9E5",true);
            LabelAt(d,((int)Value).ToString(),left-3,92-offset*.34,58,"FFFAF7",true);
            LabelAt(d,"%",left+(Value==100?101:68),104-offset*.34,24,"FFB680",true);
            LabelAt(d,"拖动标尺或手机，下次投屏生效",left,144-offset*.55,w<545?11.5:13,"B7B4B6");
            double end=left+(x2-left)*(Value-35)/65;
            for(int n=35;n<=100;n++){
                double x=left+(x2-left)*(n-35)/65;
                double tall=n%5==0?15:7;
                PortalArt.Line(d,x<=end?"F6AA71":"585860",1,x,baseY-tall,x,baseY-2);
            }
            PortalArt.R(d,"49474B",left,baseY+4,x2-left,3,1.5);
            PortalArt.R(d,"FFAE6E",left,baseY+4,end-left,3,1.5);
            PortalArt.Glow(d,end,baseY+5,17,17,"86FF993F");
            Light(d,end,baseY+5,7.5,"FFF4DA");Light(d,end,baseY+5,3.4,"F88C3D");
            LabelAt(d,"小窗",left,baseY+32,12,"C2BDC0");
            LabelAt(d,"最大",x2-24,baseY+32,12,"C2BDC0");
            d.Pop();
            d.DrawRoundedRectangle(null,Stroke(IsKeyboardFocusWithin?"CBFBA364":"473B37",1),box,20,20);
        }
    }
}
