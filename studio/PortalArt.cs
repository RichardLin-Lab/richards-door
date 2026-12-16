using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// All artwork is generated locally. Coordinates are DIPs relative to the
// outside of the title and video. Nothing is painted into the video surface.
internal static partial class PortalArt {
    internal const double Pad=78;
    // Solid trim plus a few DIPs for dragging narrow themes. Don't capture
    // the whole 78-DIP particle field or the phone content.
    static readonly int[] trim={16,Rock+Veil+3,24,25,18,19,24,24,17,18,16,16};
    internal static int GripWidth(int id){return trim[id];}
    internal static readonly string[] Names=ReelPack.With(new string[]{"奇异博士传送门","下界传送门","拉链门","无限城门","蓝橙双门","瞳孔门","碎镜门","Rick的传送门","海上门"},"通灵术","神威","飞雷神");
    internal static readonly int[] Order=ReelPack.With(new int[]{1,7,0,2,3,4,5,6,8},9,10,11);
    internal static readonly string[] Accent={"FFBF62","D7A0FF","FFCE79","FF9A61","77D4FF","FF887D","C0ADFF","BCFF56","87DFD5","F8EACE","FF806D","FFE67E"};
    internal static readonly string[] Base={"24140E","1A0F28","211933","33140D","0A1D37","290C12","221942","113025","0B282F","362929","24141C","3F260A"};
    static readonly string[] Hot={"FF660A","9A32FF","D99137","F47621","168DF2","F0371F","A471FF","9EE600","65C3D5","BD6143","CF332A","FFB226"};
    const double Pi=Math.PI;
    static Dictionary<string,SolidColorBrush> colors=new Dictionary<string,SolidColorBrush>();
    static Dictionary<string,RadialGradientBrush> glows=new Dictionary<string,RadialGradientBrush>();
    static Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
    public static Color C(string s){return (Color)ColorConverter.ConvertFromString("#"+s);}
    public static SolidColorBrush B(string c){
        SolidColorBrush b;
        if(!colors.TryGetValue(c,out b)){b=new SolidColorBrush(C(c));b.Freeze();colors[c]=b;}
        return b;
    }
    static Pen P(string c,double width){
        string key=c+"."+width.ToString(CultureInfo.InvariantCulture);
        Pen pen;
        if(!pens.TryGetValue(key,out pen)){
            pen=new Pen(B(c),width){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            pen.Freeze();pens[key]=pen;
        }
        return pen;
    }
    public static LinearGradientBrush Grad(string a,string b,double angle){
        var g=new LinearGradientBrush(C(a),C(b),angle);g.Freeze();return g;
    }
    public static void Glow(DrawingContext dc,double x,double y,double w,double h,string c){
        RadialGradientBrush g;
        if(!glows.TryGetValue(c,out g)){
            g=new RadialGradientBrush(B(c).Color,B("00"+c.Substring(c.Length-6)).Color);
            g.GradientStops.Add(new GradientStop(B("58"+c.Substring(c.Length-6)).Color,0.43));
            g.Freeze();glows[c]=g;
        }
        dc.DrawEllipse(g,null,new Point(x,y),w,h);
    }
    public static void Line(DrawingContext d,string c,double sw,double x,double y,double x2,double y2){
        d.DrawLine(P(c,sw),new Point(x,y),new Point(x2,y2));
    }
    public static void R(DrawingContext d,string c,double x,double y,double w,double h,double radius=0){
        if(w>0&&h>0)d.DrawRoundedRectangle(B(c),null,new Rect(x,y,w,h),radius,radius);
    }
    static void Dot(DrawingContext d,string c,double x,double y,double r){
        d.DrawEllipse(B(c),null,new Point(x,y),r,r);
    }
    static void Loop(DrawingContext d,Rect box,double z,double radius,string color,double width){
        var b=box;b.Inflate(z,z);d.DrawRoundedRectangle(null,P(color,width),b,radius,radius);
    }
    public static void Poly(DrawingContext d,string fill,string outline,double width,params double[] xy){
        var g=new StreamGeometry();
        using(var s=g.Open()){
            s.BeginFigure(new Point(xy[0],xy[1]),fill!=null,fill!=null);
            for(int i=2;i<xy.Length;i+=2)s.LineTo(new Point(xy[i],xy[i+1]),true,false);
        }
        g.Freeze();
        d.DrawGeometry(fill==null?null:B(fill),outline==null?null:P(outline,width),g);
    }
    static void Diamond(DrawingContext d,double x,double y,double r,string fill,string border){
        Poly(d,fill,border,0.9,x-r,y,x,y-r,x+r,y,x,y+r);
    }
    static void Flare(DrawingContext d,double x,double y,double size,string c){
        Glow(d,x,y,size*2.2,size*2.2,"70"+c);
        Poly(d,c,null,0,x-size,y,x-size*.14,y-size*.12,x,y-size*1.4,x+size*.14,y-size*.12,x+size,y,x+size*.14,y+size*.12,x,y+size*1.4,x-size*.14,y+size*.12);
        Dot(d,"FFFFFF",x,y,size*.135);
    }
    public static void Text(DrawingContext d,string s,double x,double center,double size,string c,bool bold=false,bool centered=false){
        var ft=new FormattedText(s,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
            new Typeface(DoorType.Body,FontStyles.Normal,bold&&DoorType.Key!="smiley"?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal),size,B(c),1.0);
        d.DrawText(ft,new Point(x-(centered?ft.Width/2:0),center-ft.Height*.5));
    }
    // Local positive x follows the edge clockwise. Negative y points outward.
    static double Side(DrawingContext d,Rect b,int i){
        d.PushTransform(new TranslateTransform(i==0||i==3?b.Left:b.Right,i<2?b.Top:b.Bottom));
        d.PushTransform(new RotateTransform(i*90));
        return (i&1)==0?b.Width:b.Height;
    }
    static void EndSide(DrawingContext d){d.Pop();d.Pop();}
    static double Frac(double val){return val-Math.Floor(val);}
    static double Mix(double a,double b,double t){return a+(b-a)*t;}
    static double Perim(Rect b){return 2*(b.Width+b.Height);}
    static void Orbit(DrawingContext d,Rect b,double dist,double offset){
        dist=Frac(dist/Perim(b))*Perim(b);
        for(int i=0;i<4;i++){
            double n=(i%2==0)?b.Width:b.Height;
            if(dist<n||i==3){
                Side(d,b,i);
                d.PushTransform(new TranslateTransform(dist,-offset));
                return;
            }
            dist-=n;
        }
    }
    static void EndOrbit(DrawingContext d){d.Pop();EndSide(d);}
    static void Ring(DrawingContext d,double x,double y,double radius,string color,double sw){
        d.DrawEllipse(null,P(color,sw),new Point(x,y),radius,radius);
    }
    static void PaintShell(DrawingContext d,Rect b,int id){
        if(id>=9){ReelBorder(d,b,id);return;}
        if(IsNewDoor(id)){GameShell(d,b,id);return;}
        var r=new Random(1481+id);
        for(int j=0;j<7;j++)Loop(d,b,7,9,"13020511",8+4*j);
        if(id==0)Fire(d,b,r);
        else if(id==1)Obsidian(d,b,r);
        else ExtraShell(d,b,id,r);
    }
    static void Motion(DrawingContext d,Rect b,int id,double t){
        if(id>=9)return;
        if(id==0)Sparks(d,b,t);
        else if(id==1)Purple(d,b,t);
        else if(id==7)ExtraMotion(d,b,id,t);
        else GameMotion(d,b,id,t);
    }
    static void Clip(DrawingContext d,Rect b){
        Rect outer=b;outer.Inflate(Pad,Pad);
        d.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(outer),new RectangleGeometry(b)));
    }
    public static void Paint(DrawingContext d,Rect b,int id,double t,bool shell,bool particles){
        Clip(d,b);
        if(shell)PaintShell(d,b,id);
        if(particles)Motion(d,b,id,t);
        d.Pop();
    }
    internal static void Mark(DrawingContext d,int id,double x,double y){
        d.PushTransform(new TranslateTransform(x,y));
        if(id>=9)ReelBadge(d,id);
        if(id==0){Ring(d,0,0,6,"FF8119",2.4);Ring(d,0,0,6.2,"FFF4AA",1);for(int j=0;j<9;j++){d.PushTransform(new RotateTransform(j*40));Line(d,"FFB33E",1,0,-6,5,-8);d.Pop();}}
        if(id==7)ExtraMark(d,id);
        if(IsNewDoor(id))GameMark(d,id);
        if(id==1){
            R(d,"B87DFF",-8,-8,16,16);R(d,"350A67",-6,-6,12,12);
            R(d,"C76BFF",-4,-4,5,5);R(d,"FECEFF",1,1,4,4);
        }
        d.Pop();
    }
    public static double ControlWidth(double w){return Math.Min(35,Math.Max(21,w*.115));}
    public static double MenuWidth(double w){return Math.Min(132,w-ControlWidth(w)*3-3);}
    public static void Header(DrawingContext d,double w,double h,int id,int hover){
        if(w<2||h<2)return;
        var c=Accent[id];double mid=h/2,btn=ControlWidth(w);
        d.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
        d.DrawRectangle(Grad(Base[id],"0F101A",12),null,new Rect(0,0,w,h));
        Glow(d,26,0,w*.6,h*1.3,"28"+Hot[id]);
        Line(d,"54"+c,0.85,0,h-.55,w,h-.55);
        if(hover==1)R(d,"20FFFFFF",4,3,MenuWidth(w)-6,h-6,6);
        if(MenuWidth(w)>=114)Text(d,Names[id],10,mid,12,c,true);
        double cx=MenuWidth(w)>=114?20+(id==7?77:Names[id].Length*12):18;
        Poly(d,null,c,1.3,cx-3,mid-1,cx,mid+2,cx+3,mid-1);
        for(int i=0;i<3;i++){
            double xx=w-btn*(2.5-i);
            if(hover==i+2)R(d,i==2?"DBCA3849":"20FFFFFF",xx-btn/2,0,btn,h);
            if(i==0)Line(d,"EBE9FA",1.1,xx-4,mid,xx+4,mid);
            if(i==1)d.DrawRoundedRectangle(null,P("EBE9FA",1.05),new Rect(xx-4,mid-4,8,8),1,1);
            if(i==2){Line(d,"EBE9FA",1.2,xx-4,mid-4,xx+4,mid+4);Line(d,"EBE9FA",1.2,xx+4,mid-4,xx-4,mid+4);}
        }
        d.Pop();
    }
    public static void Tile(DrawingContext d,Rect cell,int id,bool selected,bool hover){
        d.PushClip(new RectangleGeometry(cell,9,9));
        d.DrawRectangle(Grad(Base[id],"0E101B",75),null,cell);
        double w=cell.Width, x=cell.X+w/2, y=cell.Y+28;
        Glow(d,x,y,58,44,"4C"+Hot[id]);
        d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(id==1?.264:.386,id==1?.264:.386));
        Rect sample=new Rect(-66,-34,132,68);
        d.DrawRectangle(Grad("171933",Base[id],90),null,sample);
        Paint(d,sample,id,1.7,true,true);
        d.PushTransform(new ScaleTransform(id==1?3.0:2.4,id==1?3.0:2.4));Mark(d,id,0,0);d.Pop();
        d.Pop();d.Pop();
        Text(d,Names[id],x,cell.Bottom-13,11.8,selected?Accent[id]:"F2F0FA",true,true);
        if(hover)d.DrawRectangle(B("10FFFFFF"),null,cell);
        d.Pop();
        d.DrawRoundedRectangle(null,P(selected?Accent[id]:hover?"8D8D9D":"434353",selected?1.65:1),cell,9,9);
        if(selected){double a=cell.Right-12,b=cell.Top+12;Dot(d,Accent[id],a,b,7);Poly(d,null,"171820",1.45,a-3,b,a-1,b+2,a+3,b-2);}
    }
}
