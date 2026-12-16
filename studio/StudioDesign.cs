using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Reflection;

internal sealed partial class Studio {
    const int BlackHole=10,DesignCount=11;
    int styleId=BlackHole,markId=BlackHole,transitionId=BlackHole;
    string designPath;
    readonly string[] looks={"天空之城","红叶神社","极速机甲","像素古堡","星图之门","夏日列车","水晶白","落日街机","漫画剑客","猫咪小屋","黑洞"};
    readonly string[] moves={"星门扩散","水墨铺开","疾速切片","像素拼图","星盘旋开","云层散开","光圈折射","霓虹扫描","漫画斜切","气泡弹出","引力透镜"};
    readonly string[] tones={"77F7FC","FF503A","FFF020","70FFEE","FBD692","105DBB","5652DB","FF71CA","6532CD","8A461C","FFCC93"};
    readonly string[] tones2={"9CB7FF","FFA668","FFBA17","FC9AFF","F7B459","2649B1","9035EA","86F8FF","422382","AB5421","FA9356"};
    readonly string[] texts={"F2FBFF","FFF6DF","FCFCEF","FFF7FF","FFF2CE","123357","171331","FCF3FF","140E1D","492710","FFF8F1"};
    readonly string[] detail={"C6DBF3","DDC8B0","DADAD9","DFCFF7","DBCBAC","335D7D","635F7F","E6D5FF","554662","82492B","C4B8B0"};
    readonly string[] backgrounds={"061738","130906","0B0D0E","210E37","051A17","C3E6F5","FAFAFF","120832","F1EDE4","FFE5A9","030303"};
    readonly int[] rx={26,3,1,1,4,16,32,5,2,28,14};
    readonly Border[] choices=new Border[DesignCount],icons=new Border[DesignCount];
    ComboBox moveChoice;
    bool choosing;
    bool Bright{get{return styleId==5||styleId==6||styleId==8||styleId==9;}}
    bool RightPanel{get{return styleId==1||styleId==3||styleId==5||styleId==8;}}
    bool WideShelf{get{return styleId==2||styleId==4||styleId==6;}}
    bool Framed{get{return styleId==3||styleId==5||styleId==4||styleId==8;}}
    static string Asset(string name){return Path.Combine(DoorType.Assets,name);}
    static BitmapImage ImageFile(string name,int size=0){
        try{
            var source=new BitmapImage();
            source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;
            if(size>0)source.DecodePixelWidth=size;
            source.UriSource=new Uri(Asset(name),UriKind.Absolute);source.EndInit();source.Freeze();
            return source;
        }catch(Exception){return null;}
    }
    void LoadDesign(){
        designPath=Path.Combine(Path.GetDirectoryName(DoorType.Preference),"richard-design-v31.txt");
        try{
            var fields=File.ReadAllText(designPath).Split(',');
            int a,b,c;
            if(fields.Length==3&&int.TryParse(fields[0],out a)&&int.TryParse(fields[1],out b)&&int.TryParse(fields[2],out c)
                    &&a>=0&&a<DesignCount&&b>=0&&b<DesignCount&&c>=0&&c<DesignCount){
                styleId=a;markId=b;transitionId=c;
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    void SetBrand(){
        var mark=ImageFile("mark"+markId+".png");
        if(mark!=null){Get<Image>("Mark").Source=mark;w.Icon=mark;}
    }
    void UpdateLink(){
        // Change only the desktop shortcut targeting this exact application.
        string exe=Assembly.GetExecutingAssembly().Location;
        if(!String.Equals(Path.GetFileName(exe),"Richard的门.exe",StringComparison.OrdinalIgnoreCase))return;
        string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Richard的门.lnk");
        string ico=Asset("mark"+markId+".ico");
        if(!File.Exists(link)||!File.Exists(ico))return;
        try{
            var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            var shortcut=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{link});
            Type t=shortcut.GetType();
            string target=(string)t.InvokeMember("TargetPath",BindingFlags.GetProperty,null,shortcut,null);
            if(!String.Equals(target,exe,StringComparison.OrdinalIgnoreCase))return;
            t.InvokeMember("IconLocation",BindingFlags.SetProperty,null,shortcut,new object[]{ico+",0"});
            t.InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);
        }catch(Exception){Tell("图标已在应用内更换，桌面快捷方式未更新");}
    }
    void Remember(){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(designPath));
            File.WriteAllText(designPath,styleId+","+markId+","+transitionId);
        }catch(Exception){Tell("外观已切换，无法保存到本机");}
    }
    void Showcase(){
        choosing=true;
        for(int i=0;i<DesignCount;i++){
            choices[i].BorderBrush=i==styleId?PortalArt.B("FFBA83"):PortalArt.B("262629");
            icons[i].Background=i==markId?PortalArt.B("453127"):Brushes.Transparent;
            icons[i].BorderBrush=i==markId?PortalArt.B("FFBA83"):Brushes.Transparent;
        }
        moveChoice.SelectedIndex=transitionId;choosing=false;
    }
    void ChangeDesign(int id){
        styleId=markId=transitionId=id;
        ApplyStyle();Showcase();Remember();UpdateLink();
    }
    void Catalogue(){
        var card=panes[3];
        var list=new Grid{Margin=new Thickness(-4,4,-4,12)};
        for(int i=0;i<6;i++)list.ColumnDefinitions.Add(new ColumnDefinition());
        for(int i=0;i<2;i++)list.RowDefinitions.Add(new RowDefinition());
        var marks=new UniformGrid{Columns=DesignCount,Rows=1,Margin=new Thickness(0,7,0,14)};
        for(int index=0;index<DesignCount;index++){
            int i=index==0?BlackHole:index-1;
            int id=i;
            string file=i==BlackHole?LiveLens.Poster:"scene"+i+".png";
            var tile=new Grid{ClipToBounds=true};
            var img=new Image{Source=ImageFile(file,320),Stretch=Stretch.UniformToFill};
            if(i==BlackHole){
                // Centre the subject in the tall featured tile, independent of its aspect ratio.
                tile.Background=new ImageBrush(img.Source){Stretch=Stretch.UniformToFill,AlignmentX=AlignmentX.Right};
            }else tile.Children.Add(img);
            var tag=T(looks[i],12,"#FFFFFF",true);tag.TextWrapping=TextWrapping.NoWrap;tag.TextTrimming=TextTrimming.CharacterEllipsis;
            tag.Margin=new Thickness(8,0,0,6);tag.VerticalAlignment=VerticalAlignment.Bottom;
            tile.Children.Add(new Border{Background=PortalArt.Grad("00000819","EB07081B",90),Height=42,VerticalAlignment=VerticalAlignment.Bottom});
            tile.Children.Add(tag);
            tile.SizeChanged+=(s,e)=>tile.Clip=new RectangleGeometry(new Rect(0,0,tile.ActualWidth,tile.ActualHeight),8,8);
            var b=new Border{Height=74,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(2),Margin=new Thickness(4),Child=tile,Cursor=Cursors.Hand};
            b.MouseLeftButtonUp+=(s,e)=>ChangeDesign(id);
            Grid.SetRow(b,index==0?0:(index-1)/5);
            Grid.SetColumn(b,index==0?0:1+(index-1)%5);
            if(index==0){Grid.SetRowSpan(b,2);b.Height=Double.NaN;}
            choices[i]=b;list.Children.Add(b);
            var icon=new Image{Source=ImageFile("mark"+id+".png",90),Width=34,Height=34};
            var mark=new Border{Height=48,MaxWidth=48,CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1.5),Child=icon,Cursor=Cursors.Hand,ToolTip=i==BlackHole?looks[i]:(i+1).ToString("00")+"  "+looks[i]};
            mark.MouseLeftButtonUp+=(s,e)=>{markId=id;SetBrand();Showcase();Remember();UpdateLink();};
            icons[i]=mark;marks.Children.Add(mark);
        }
        card.Children.Add(list);card.Children.Add(T("应用图标",14,ink,true));card.Children.Add(marks);
        var row=Row();row.Children.Add(T("入场动画",14,ink,true));
        moveChoice=new ComboBox{ItemsSource=moves,Width=146,Margin=new Thickness(18,0,12,0)};
        row.Children.Add(moveChoice);
        moveChoice.SelectionChanged+=(s,e)=>{if(!choosing&&moveChoice.SelectedIndex>=0){transitionId=moveChoice.SelectedIndex;Remember();}};
        var preview=Btn("预览主页","\uE768",()=>{Page(0);if(!appearance.Animating)Tell("开启动态特效后可查看入场动画");},"flat");
        preview.Padding=new Thickness(8,6,8,6);row.Children.Add(preview);
        card.Children.Add(row);FontSettings(card);Showcase();
    }
    void StyleToolbar(bool home){
        bool light=home&&Bright;
        string fg=light?texts[styleId]:"F9FAFF";
        Get<Grid>("Dashboard").Background=PortalArt.B(home?backgrounds[styleId]:"0D0E12");
        var brand=Get<StackPanel>("Identity");
        bool plaque=home&&(styleId==1||styleId==8);
        brand.Background=plaque?PortalArt.B(styleId==1?"FA190D09":"FB1B1428"):Brushes.Transparent;
        Get<TextBlock>("Wordmark").Margin=new Thickness(10,0,plaque?12:0,1);
        Get<TextBlock>("Wordmark").Foreground=PortalArt.B(plaque?"FFFFFF":fg);
        foreach(var key in P("WindowKeys").Children.OfType<Button>().Concat(new[]{wifi,preferences})){
            foreach(var t in ((StackPanel)key.Content).Children.OfType<TextBlock>())t.Foreground=PortalArt.B(fg);
        }
    }
    double PanelWidth(double width){
        if(styleId==7)return Math.Min(620,width*.79);
        double[] portion={.397,.350,.390,.364,.354,.35,.449,.7,.339,.374,.372};
        return Math.Max(223,Math.Min(620,width*portion[styleId]));
    }
    void ColorBadge(bool ready){
        string c=ready?tones[styleId]:detail[styleId];
        Get<TextBlock>("Badge").Foreground=PortalArt.B(c);
        Get<System.Windows.Shapes.Ellipse>("Signal").Fill=PortalArt.B(c);
        Get<System.Windows.Shapes.Ellipse>("Halo").Fill=PortalArt.B("38"+c);
    }
    Border shelf,sendKey;
    TextBlock transferTitle,transferDetail,sendText,sendIcon;
    StackPanel shelfLabels;
    void BuildShelf(){
        var body=new Grid{Background=Brushes.Transparent};
        shelf=new Border{Child=body,BorderThickness=new Thickness(1),Cursor=Cursors.Hand,ToolTip="拖入图片、视频或 APK，也可点击选择文件"};
        sendIcon=Icon("\uE898",accent,21);sendIcon.HorizontalAlignment=HorizontalAlignment.Left;
        sendIcon.Margin=new Thickness(16,0,0,0);body.Children.Add(sendIcon);
        shelfLabels=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        transferTitle=T("发送文件",15,ink,true);transferDetail=T("图片、视频、APK 和其他文件",12,muted);
        transferDetail.Margin=new Thickness(0,4,0,0);
        shelfLabels.Children.Add(transferTitle);shelfLabels.Children.Add(transferDetail);body.Children.Add(shelfLabels);
        sendText=T("选择文件  ↗",13,ink,true);
        sendKey=new Border{Child=sendText,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center};
        body.Children.Add(sendKey);
        P("HomeDrop").Children.Add(shelf);
        body.MouseLeftButtonUp+=(s,e)=>{e.Handled=true;Choose();};
        Action<bool> hot=active=>{shelf.BorderBrush=PortalArt.B((active?"FF":"66")+tones[styleId]);shelf.Opacity=active?.86:1;};
        body.MouseEnter+=(s,e)=>hot(true);body.MouseLeave+=(s,e)=>hot(false);
        body.DragEnter+=(s,e)=>hot(true);body.DragLeave+=(s,e)=>hot(false);w.PreviewDrop+=(s,e)=>hot(false);
    }
    void FitHome(double width,double height){
        if(width<2||height<2||shelf==null)return;
        bool compact=width<785||height<553;
        int i=styleId;
        double inset=Math.Min(108,Math.Max(26,width*(i==3||i==5||i==8?.044:.062)));
        var hero=Get<Border>("Hero");
        double baseH=height-76-(WideShelf?(compact?102:126):0);
        hero.Height=Math.Max(316,baseH);hero.Padding=new Thickness(inset,0,inset,0);
        var panel=Get<Border>("DevicePanel");
        panel.HorizontalAlignment=i==7?HorizontalAlignment.Center:RightPanel?HorizontalAlignment.Right:HorizontalAlignment.Left;
        panel.VerticalAlignment=i==7?VerticalAlignment.Bottom:VerticalAlignment.Center;
        panel.Margin=i==7?new Thickness(0,0,0,compact?25:height*.075):new Thickness(0,0,0,WideShelf?0:compact?28:52);
        panel.Padding=Framed?new Thickness(compact?16:26):i==1?new Thickness(18,0,0,0):new Thickness(0);
        P("DeviceStack").Width=PanelWidth(width);
        Get<TextBlock>("Phone").Margin=new Thickness(-1,compact?7:12,0,0);
        Get<TextBlock>("Info").Margin=new Thickness(0,compact?6:10,0,0);
        var buttons=P("HeroButtons");
        buttons.Margin=new Thickness(0,compact?18:26,0,0);
        if(i==2||i==3||i==8)cast.Padding=new Thickness(compact?18:24,13,compact?18:24,13);
        else cast.Padding=new Thickness(23,compact?12:15,23,compact?12:15);
        FitActions(width);
        if(appearance!=null)appearance.Fit(height);
        if(sizeView!=null)sizeView.Height=Math.Max(240,Math.Min(302,height-270));
        P("HomeDrop").Margin=WideShelf?new Thickness(inset,0,inset,0):new Thickness(0,compact?16:24,0,0);
        P("HomeDrop").Width=i==7?Math.Min(350,width*.60):double.NaN;
        shelf.Height=WideShelf?(compact?79:91):i==7?48:compact?57:68;
        bool minimal=!WideShelf&&(PanelWidth(width)<328||i==7);
        transferDetail.Visibility=minimal?Visibility.Collapsed:Visibility.Visible;
        transferTitle.Text=WideShelf?"拖入文件，发送到设备":minimal?"发送文件":"拖入文件";
        transferDetail.Text=WideShelf?"支持图片、视频、APK 安装包和其他文件":"图片、视频、APK";
        shelfLabels.Margin=new Thickness(WideShelf?69:47,0,WideShelf?146:87,0);
        sendText.Text=WideShelf?"选择文件   ↗":"选择  ↗";
        sendKey.Padding=WideShelf?new Thickness(16,9,16,9):new Thickness(5);
        sendKey.Margin=new Thickness(0,0,WideShelf?22:10,0);
        sendIcon.Margin=new Thickness(WideShelf?27:14,0,0,0);
        FitModel(width,compact);
        selector.MaxWidth=width<765?126:182;
    }
    void ApplyStyle(){
        int i=styleId;
        var art=Get<Image>("Horizon");art.Source=ImageFile(i==BlackHole?LiveLens.Poster:"scene"+i+".png");
        art.HorizontalAlignment=i==BlackHole?HorizontalAlignment.Center:HorizontalAlignment.Stretch;
        SetBrand();StyleToolbar(P("Home").Visibility==Visibility.Visible);
        if(embers!=null){embers.Theme=i;embers.InvalidateVisual();}
        SyncBackdrop();
        string fg=texts[i],tone=tones[i],soft=detail[i];
        var shade=Get<System.Windows.Shapes.Rectangle>("Shade");
        shade.Fill=Bright?(Brush)Brushes.Transparent:PortalArt.Grad(i==1?"15000000":"20040813","00000810",90);
        var shield=Get<System.Windows.Shapes.Rectangle>("Shield");
        shield.Fill=i==7?PortalArt.Grad("000D0722","B300031A",90):Bright?(Brush)Brushes.Transparent:
            PortalArt.Grad((i==2?"D2":i==4?"61":"48")+backgrounds[i],"00000000",RightPanel?180:0);
        if(i==1){
            shade.Fill=Brushes.Transparent;
            shield.Fill=PortalArt.Grad("69000000","00000000",180);
        }
        if(i==5)shade.Fill=PortalArt.Grad("72D1EFFF","00000000",90);
        if(i==BlackHole){
            shade.Fill=Brushes.Transparent;
            shield.Fill=PortalArt.Grad("A9000000","00000000",0);
        }
        var top=Get<System.Windows.Shapes.Rectangle>("TopShade");
        top.Fill=i==BlackHole?(Brush)Brushes.Transparent:PortalArt.Grad(Bright?"BCFFFFFF":i==1?"12000000":"C4050811","00090911",90);
        Get<TextBlock>("Phone").Foreground=PortalArt.B(fg);Get<TextBlock>("Info").Foreground=PortalArt.B(soft);
        ColorBadge(Ready());
        var panel=Get<Border>("DevicePanel");
        panel.Background=i==8?PortalArt.B("FDFCF4E6"):i==3?PortalArt.B("EB210C37"):i==5?PortalArt.B("EFFFFFFF"):i==4?PortalArt.B("AC031A19"):Brushes.Transparent;
        panel.BorderThickness=i==8?new Thickness(3,3,8,8):i==1?new Thickness(3,0,0,0):new Thickness(i==3?3:Framed?1:0);
        panel.BorderBrush=i==8?PortalArt.B("170C25"):PortalArt.B((i==5?"FF":i==4?"99":"FF")+(i==5?"FFFFFF":tone));
        panel.CornerRadius=new CornerRadius(i==5?25:i==3?3:1);
        Get<Border>("Chip").HorizontalAlignment=P("HeroButtons").HorizontalAlignment=i==7?HorizontalAlignment.Center:HorizontalAlignment.Left;
        Get<Border>("Chip").CornerRadius=new CornerRadius(rx[i]);
        bool tag=i==0||i==2||i==6||i==9;
        Get<Border>("Chip").Background=tag?PortalArt.B("16"+tone):Brushes.Transparent;
        Get<Border>("Chip").Padding=tag?new Thickness(12,6,13,6):new Thickness(0);
        Get<TextBlock>("Phone").TextAlignment=Get<TextBlock>("Info").TextAlignment=i==7?TextAlignment.Center:TextAlignment.Left;
        cast.Background=PortalArt.Grad(tone,tones2[i],i==2?0:26);
        cast.Tag=new CornerRadius(rx[i]);
        endCast.Tag=new CornerRadius(rx[i]);
        endCast.BorderBrush=PortalArt.B("55"+fg);
        endCast.Background=PortalArt.B(Bright?"1F0A162C":"8A201E23");
        foreach(var z in ((StackPanel)endCast.Content).Children.OfType<TextBlock>())z.Foreground=PortalArt.B(fg);
        cast.BorderThickness=new Thickness(i==3||i==8?2:0);cast.BorderBrush=PortalArt.B(fg);
        cast.RenderTransform=i==2||i==8?new SkewTransform(-10,0):Transform.Identity;
        var inner=(StackPanel)cast.Content;inner.RenderTransform=i==2||i==8?new SkewTransform(10,0):Transform.Identity;
        foreach(var z in inner.Children.OfType<TextBlock>())z.Foreground=PortalArt.B(Bright?"FFFFFF":"101322");
        foreach(var z in inner.Children.OfType<System.Windows.Shapes.Path>())z.Stroke=PortalArt.B(Bright?"FFFFFF":"101322");
        var drop=P("HomeDrop");var dest=P(WideShelf?"HomeTray":"DockSlot");
        if(drop.Parent!=dest){((Panel)drop.Parent).Children.Remove(drop);dest.Children.Add(drop);}
        shelf.CornerRadius=new CornerRadius(i==0?15:rx[i]);shelf.BorderBrush=PortalArt.B("66"+tone);
        shelf.Background=Bright?PortalArt.B(i==9?"ACFFF9DD":"BFF9FAFF"):PortalArt.B("AD"+backgrounds[i]);
        if(i==BlackHole){shelf.Background=PortalArt.B("BD181514");shelf.BorderBrush=PortalArt.B("44CBA07C");}
        sendKey.Background=WideShelf?PortalArt.B("20"+tone):Brushes.Transparent;
        sendKey.CornerRadius=new CornerRadius(rx[i]);
        transferTitle.Foreground=PortalArt.B(fg);transferDetail.Foreground=PortalArt.B(soft);sendIcon.Foreground=sendText.Foreground=PortalArt.B(tone);
        queueInfo.Foreground=PortalArt.B(fg);progress.Foreground=PortalArt.B(tone);
        FitHome(w.ActualWidth>0?w.ActualWidth:w.Width,w.ActualHeight>0?w.ActualHeight:w.Height);
    }
    static double Unit(double x){return Math.Min(1,Math.Max(0,x));}
    Brush RevealBrush(int id,double t){
        if(t>=.995)return Brushes.White;
        double f=1-Math.Pow(1-t,2.1);
        if(id==BlackHole){
            // The first light follows the inclined disk, then expands through both lensed arcs.
            var c=new Point(RightPanel?.26:.704,.555);
            double k=Ease(Unit(t*1.16));
            var g=new RadialGradientBrush{Center=c,GradientOrigin=c,RadiusX=.018+1.36*k,RadiusY=.009+1.1*f*f,
                RelativeTransform=new RotateTransform(-8,c.X,c.Y)};
            g.GradientStops.Add(new GradientStop(Colors.White,0));
            g.GradientStops.Add(new GradientStop(Colors.White,.56));
            g.GradientStops.Add(new GradientStop(Colors.Transparent,1));
            return g;
        }
        if(id==0||id==6){
            var origin=new Point(RightPanel?.24:.71,.42);
            if(styleId==7)origin=new Point(.5,.32);
            double radius=.01+1.42*f;
            var g=new RadialGradientBrush{Center=origin,GradientOrigin=origin,RadiusX=radius,RadiusY=radius*1.46};
            g.GradientStops.Add(new GradientStop(Colors.White,0));
            g.GradientStops.Add(new GradientStop(Colors.White,id==6?.55:.72));
            if(id==6){
                g.GradientStops.Add(new GradientStop(Color.FromArgb(34,255,255,255),.68));
                g.GradientStops.Add(new GradientStop(Colors.White,.76));
                g.GradientStops.Add(new GradientStop(Color.FromArgb(32,255,255,255),.85));
                g.GradientStops.Add(new GradientStop(Colors.White,.90));
            }
            g.GradientStops.Add(new GradientStop(Colors.Transparent,1));
            return g;
        }
        var group=new GeometryGroup{FillRule=FillRule.Nonzero};
        Action<double,double,double,double> rect=(x,y,wid,h)=>group.Children.Add(new RectangleGeometry(new Rect(x,y,wid,h)));
        Action<double,double,double,double> ellipse=(x,y,rx,ry)=>group.Children.Add(new EllipseGeometry(new Point(x,y),rx,ry));
        if(id==1){
            for(int n=0;n<110;n++){
                double k=f*1.23-(Math.Sin(n*.26)+1)*.045-.12*(n%7)/7;
                rect(-.01,n/110.0,Math.Max(0,k),.011);
                if(k>0)ellipse(k,n/110.0,.02,.016);
            }
        }else if(id==2){
            for(int n=0;n<12;n++){
                var shape=new RectangleGeometry(new Rect(1.48-1.96*Ease(Unit(t*1.48-(n%4)*.13)),n/12.0,2,1.0/12+.002));
                shape.Transform=new SkewTransform(-24,0);group.Children.Add(shape);
            }
        }else if(id==3){
            for(int y=0;y<11;y++)for(int x=0;x<18;x++){
                var a=Unit(f*1.8-.66*(17-x)/17-.8*((x*73+y*29)%47)/47);
                if(a>0)rect((x+.5-.5*a)/18,(y+.5-.5*a)/11,a/18+.002,a/11+.002);
            }
        }else if(id==4){
            for(int n=0;n<12;n++){
                double a=n*Math.PI/6+f*.9,b=a+.55*f;
                var part=new StreamGeometry();
                using(var line=part.Open()){
                    line.BeginFigure(new Point(.5,.5),true,true);
                    line.LineTo(new Point(.5+Math.Cos(a)*f,.5+Math.Sin(a)*f),true,false);
                    line.LineTo(new Point(.5+Math.Cos(b)*f,.5+Math.Sin(b)*f),true,false);
                }
                group.Children.Add(part);
            }
        }else if(id==5){
            for(int j=0;j<9;j++){
                double a=Unit(1.25*f-(j%4)*.08);
                ellipse(j/8.0,.48+.025*Math.Sin(j*23),.22*a,.65*a);
            }
        }else if(id==7){
            for(int j=0;j<28;j++){
                double a=Unit(2*f-Math.Abs(j-13.5)/14);
                rect(.5-a*.5,j/28.0,a,1.0/28+.002);
            }
        }else if(id==8){
            for(int n=-2;n<=6;n++){
                double a=Unit(1.52*f-((n+2)%4)*.16);
                var shape=new RectangleGeometry(new Rect(n/4.0,.5-a/2,.252,a));
                shape.Transform=new SkewTransform(-34,0);
                group.Children.Add(shape);
            }
        }else{
            for(int j=0;j<12;j++){
                double a=Unit(1.8*t-.16*(j%5));
                double rad=(1-Math.Pow(1-a,3)+.15*Math.Sin(a*Math.PI*3)*(1-a))*.37;
                ellipse(.1+(j%4)*.27,.12+(j/4)*.36,rad,rad*1.52);
            }
        }
        group.Freeze();
        var brush=new DrawingBrush(new GeometryDrawing(Brushes.White,null,group)){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1,1),Stretch=Stretch.Fill};
        brush.Freeze();return brush;
    }
    void HomeStep(double t){
        int id=transitionId;
        double hero=Ease((t-(id==BlackHole?.165:.075))/.83),dock=Ease((t-(id==BlackHole?.29:.21))/(id==BlackHole?.70:.77));
        var art=Get<Grid>("Scenery");
        art.OpacityMask=curtain=RevealBrush(id,t);art.Opacity=Ease(t/.63);
        Get<DockPanel>("Toolbar").Opacity=.18+.82*Ease(t/.61);
        Get<Border>("DevicePanel").Opacity=Ease(t/.54);
        P("HeroContent").Opacity=hero;P("HomeDrop").Opacity=dock;
        heroLift.X=(id==1||id==8?-90:id==2?105:id==3?25:0)*(1-hero);
        heroLift.Y=(id==7?-28:id==9?58:19)*(1-hero);
        dockLift.Y=(id==9?54:28)*(1-dock);dockLift.X=(id==2?-110:id==8?70:0)*(1-dock);
        if(id==9){heroLift.Y+=12*Math.Sin(t*5*Math.PI)*(1-t);dockLift.Y+=14*Math.Cos(t*5*Math.PI)*(1-t);}
    }
}
