using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static partial class PortalArt {
    static double Clamp01(double t){return Math.Max(0,Math.Min(1,t));}
    static double Smooth(double t){t=Clamp01(t);return t*t*(3-2*t);}
    // A short atlas avoids rebuilding 81 facets per moving tile per refresh.
    static readonly BitmapSource[] stones=new BitmapSource[12];
    static BitmapSource Stone(int id){
        id=(id*7+3)%stones.Length;
        if(stones[id]!=null)return stones[id];
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen())Block(dc,0,0,Rock,new Random(965+id*337));
        var bmp=new RenderTargetBitmap(2*Rock,2*Rock,192,192,PixelFormats.Pbgra32);
        bmp.Render(v);bmp.Freeze();return stones[id]=bmp;
    }
    internal static int Courses(double n){return Math.Max(1,(int)Math.Round((n+2*Veil)/Rock));}
    internal static int Blocks(Rect b){return 4+2*Courses(b.Width)+2*Courses(b.Height);}
    const double Flight=.165,LastBlock=1.295;
    internal static double Launch(int j,int count){return (LastBlock-Flight)*j/(count-1);}
    static void PlaceBlock(DrawingContext d,Rect r,int side,int i,double age){
        if(age<0)return;
        double q=Clamp01(age/Flight),a=1-q,dx=side==1?1:side==3?-1:0;
        if(q<1){
            double cx=r.X+r.Width*.5,cy=r.Y+r.Height*.5;
            double k=.12+.88*(1-a*a)+.10*Math.Sin(q*Pi)*q;
            double rise=side==0?-27:side==2?27:-38;
            double offset=dx*23*a*a;
            d.PushTransform(new TranslateTransform(offset,rise*a*a-4*Math.Sin(q*Pi)));
            d.PushTransform(new ScaleTransform(k,k,cx,cy));
            d.PushTransform(new RotateTransform((i%2==0?9:-9)*a,cx,cy));
            d.DrawImage(Stone(i),r);
            d.Pop();d.Pop();d.Pop();
        }else d.DrawImage(Stone(i),r);
        if(age<Flight||age>=Flight+.123)return;
        double v=(age-Flight)/.123;
        R(d,"BAAE91EA",r.Left+1,r.Top+1,r.Width-2,2*(1-v));
        for(int n=0;n<5;n++){
            double x=r.X+r.Width*(.12+n*.19)+(n-2)*6*v;
            double y=r.Y+2-(13+(i+n)%4*3)*Math.Sin(v*Pi*.84);
            double size=(1-v)*(2+(i+n)%3);
            R(d,n%2==0?"B386F2":"624282",x,y,size,size);
        }
    }
    // Every tile has its own position and launch time. Start with the complete
    // foundation, alternate the two uprights, then cap them from left to right.
    static void Stonework(DrawingContext d,Rect b,double t){
        int cols=Courses(b.Width),rows=Courses(b.Height),count=Blocks(b);
        double x=b.Left-Veil,y=b.Top-Veil,w=b.Width+2*Veil,h=b.Height+2*Veil;
        double sx=w/cols,sy=h/rows;
        int n=0;
        for(int i=-1;i<=cols;i++){
            double left=i<0?x-Rock:x+i*sx;
            double wide=i<0||i==cols?Rock:sx;
            PlaceBlock(d,new Rect(left,y+h,wide+.28,Rock+.28),2,n,t-Launch(n,count));n++;
        }
        for(int i=0;i<rows;i++)for(int j=0;j<2;j++){
            PlaceBlock(d,new Rect(j==0?x-Rock:x+w,y+h-(i+1)*sy,Rock+.28,sy+.28),j==0?3:1,n,t-Launch(n,count));n++;
        }
        for(int i=-1;i<=cols;i++){
            double left=i<0?x-Rock:x+i*sx;
            double wide=i<0||i==cols?Rock:sx;
            PlaceBlock(d,new Rect(left,y-Rock,wide+.28,Rock+.28),0,n,t-Launch(n,count));n++;
        }
    }
    static void Obsidian(DrawingContext d,Rect b,Random r){
        for(int i=0;i<7;i++)Loop(d,b,37,0,"0E9B3AFD",19+4*i);
        Stonework(d,b,2);
        Loop(d,b,4,0,"7722C1",9);
        for(int s=0;s<4;s++){
            double w=Side(d,b,s);
            d.DrawRectangle(Grad("009441FF","AD7B12EF",90),null,new Rect(-7,-23,w+14,17));
            R(d,"51117E",-7,-7,w+14,7);
            for(int j=0;j<w+14;j+=3){
                R(d,r.Next(2)==0?"AD34EB":"9721E6",j-7,-6,3.3,6);
                R(d,"DB6DFF",j-7,-3,3.3,3);
            }
            R(d,"F5C8FF",-1,-1,w+2,1.25);EndSide(d);
        }
    }
    // The green opening expands from a liquid, rotating disk, then the
    // curved membrane stretches around the rectangular screen.
    static void ExtraShell(DrawingContext d,Rect b,int id,Random unused){
        for(int i=0;i<5;i++)Loop(d,b,11,12,"1026EF50",22+6*i);
        Loop(d,b,5,6,"428814",11);
    }
    static StreamGeometry Membrane(Rect b,double width,double amp,double t,double phase){
        var g=new StreamGeometry();
        int n=Math.Min(720,Math.Max(110,(int)(Perim(b)/4)));
        double len=Circ(b,width);
        using(var ctx=g.Open()){
            for(int j=0;j<n;j++){
                double f=(double)j/n,a=f*2*Pi;
                Vector tangent;
                Point p=Track(b,f*len,width,out tangent);
                double s=Math.Sin(17*a-t*3+phase+.9*Math.Sin(8*a+t*4));
                double dist=amp*(.45*s+.19*Math.Sin(39*a-5*t+phase)+.19*Math.Cos(7*a+t*3)+.11*Math.Sin(81*a+t*4)+.75*Math.Pow(Math.Max(0,s),6));
                p.X+=dist*tangent.Y;p.Y-=dist*tangent.X;
                if(j==0)ctx.BeginFigure(p,true,true);else ctx.LineTo(p,true,false);
            }
        }
        g.Freeze();return g;
    }
    static void ExtraMotion(DrawingContext d,Rect b,int id,double t){
        // Overlapping pools, scalloped edges and arcing flecks, no rails or corner caps.
        d.DrawGeometry(B("82D72A"),P("25581E",1.5),Membrane(b,20,7,t,0));
        d.DrawGeometry(B("D2FB20"),null,Membrane(b,16.5,5,t,1.3));
        d.DrawGeometry(B("5CB722"),null,Membrane(b,10,4.4,t,2.9));
        d.DrawGeometry(B("9AE735"),null,Membrane(b,3,2.35,t,4));
        double len=Circ(b,12);
        for(int i=0;i<Math.Min(420,len/10);i++){
            var e=embers[i];double f=Frac(t*.32*e.rate+e.birth),v=Math.Sin(Pi*f);
            Vector tangent;
            Point p=Track(b,e.place*len+t*(33+e.rate*10),12,out tangent);
            double away=8*Math.Sin(f*2*Pi+e.place*29);
            bool flying=i%5==0;
            if(flying)away=8+v*v*(10+e.throwOut*.54);
            p.X+=tangent.Y*away;p.Y-=tangent.X*away;
            double r=(1+e.tail*34)*v;
            if(flying){
                Dot(d,"3D8F22",p.X,p.Y,r*1.5+.35);Dot(d,"BBF541",p.X,p.Y,r*1.38);
                Dot(d,"FCFFD2",p.X-r*.35,p.Y-r*.46,r*.55);
            }else{
                double w=r*(i%7==0?3.3:1.35),h=r*.8;
                d.DrawEllipse(B(i%4==0?"58AB27":i%3==0?"FEFFD6":"D8FF65"),null,p,
                    Math.Abs(tangent.X)*w+Math.Abs(tangent.Y)*h,Math.Abs(tangent.Y)*w+Math.Abs(tangent.X)*h);
            }
        }
    }
    static Point Eddy(double a,double r,double t){
        double z=r*(1+.026*Math.Sin(7*a+4*t)+.014*Math.Sin(13*a+t*6)+.012*Math.Sin(21*a-7*t));
        return new Point(Math.Cos(a)*z,Math.Sin(a)*z);
    }
    static void Swirl(DrawingContext d,double t,double rx,double ry){
        d.PushTransform(new ScaleTransform(rx,ry));
        var g=new StreamGeometry();
        using(var ctx=g.Open()){
            for(int j=0;j<192;j++){
                Point p=Eddy(j*Pi/96,1,t);
                if(j==0)ctx.BeginFigure(p,true,true);else ctx.LineTo(p,true,false);
            }
        }
        g.Freeze();
        d.DrawGeometry(B("95DC26"),P("38881C",.015),g);
        d.PushClip(g);
        // Tapered, uneven bands spiral inward at different speeds.
        string[] inks={"54B125","78C91D","C6F647","F1FF88","359429","D7F971"};
        for(int j=0;j<22;j++){
            var band=new StreamGeometry();
            double start=j*2.399-t*(j%3==0?3.61:3.39),s=.055+.84*Frac(j*.347),
                   span=1.23+3.6*Frac(j*.3+.16),thick=.045+.102*Frac(j*.768);
            using(var ctx=band.Open()){
                for(int k=0;k<=84;k++){
                    double u=k<=42?k/42.0:(84-k)/42.0;
                    double a=start+u*span,rad=s+.23*u+.025*Math.Sin(5*a+2*t+j)+(k<=42?1:-1)*thick*Math.Sin(Pi*u)*.62;
                    var p=Eddy(a,rad,t);
                    if(k==0)ctx.BeginFigure(p,true,true);else ctx.LineTo(p,true,false);
                }
            }
            band.Freeze();d.DrawGeometry(B(inks[j%inks.Length]),null,band);
        }
        for(int j=0;j<185;j++){
            var e=embers[j];double z=Frac(e.place+.22*t),a=e.birth*2*Pi-t*3.1-3*z;
            var c=Eddy(a,Math.Sqrt(z),t);double r=(.003+e.tail*.4)*Math.Sin(Pi*z);
            d.DrawEllipse(B(j%4==0?"5FB825":j%3==0?"DFFF64":"FEFFCB"),null,c,r,r*rx/ry);
        }
        d.Pop();
        // The two contour strokes trace the very same moving surface.
        d.PushTransform(new ScaleTransform(.968,.968));
        d.DrawGeometry(null,P("DDFC27",.046),g);d.Pop();
        d.PushTransform(new ScaleTransform(.923,.923));
        d.DrawGeometry(null,P("B8F128",.026),g);d.Pop();d.Pop();
    }
    // The native client stays hidden while the rim grows over the desktop.
    // At the reveal beat the rim covers it until the host confirms readiness.
    internal static bool HasCurtain(int skin){return skin==0||skin==1||skin==7||skin>=9;}
    internal static double CurtainEnd(int skin){return Duration(skin)+(skin==9?.795:skin==10?.26:skin==11?.239:skin==0?.535:skin==7?.47:.415);}
    static StreamGeometry Cutout(Rect b,int id,double time,double open){
        var g=new StreamGeometry();
        double cx=b.X+b.Width*.5,cy=b.Y+b.Height*.5;
        using(var pen=g.Open()){
            if(id==1){
                int count=Math.Max(18,Math.Min(64,(int)(b.Height/12)));
                double pitch=b.Height/count;
                for(int side=0;side<2;side++){
                    for(int i=0;i<count;i++){
                        int row=side==0?i:count-1-i;
                        double v=(row+.5)/count-.5,delay=.62*Math.Abs(v)+.135*Rand(row*19+side);
                        double k=Clamp01((open-delay*.71)/.67);
                        double w=(.5*b.Width+5)*k;
                        double x=cx+(side==0?1:-1)*Math.Floor(w/4)*4;
                        double a=b.Y+pitch*(row+side),z=b.Y+pitch*(row+1-side);
                        if(i==0&&side==0)pen.BeginFigure(new Point(x,a),true,true);
                        else pen.LineTo(new Point(x,a),true,false);
                        pen.LineTo(new Point(x,z),true,false);
                    }
                }
            }else{
                for(int i=0;i<216;i++){
                    double a=i*Pi/108,c=Math.Cos(a),s=Math.Sin(a);
                    double wave=.073*Math.Sin(a*7+time*11)+.039*Math.Cos(a*13-time*9)+.023*Math.Sin(a*26+time*17);
                    double r=open*(1.54+wave*1.6+.61*Smooth((open-.72)/.28));
                    Point p=new Point(cx+c*r*b.Width*.5,cy+s*r*b.Height*.5);
                    if(i==0)pen.BeginFigure(p,true,true);else pen.LineTo(p,true,false);
                }
            }
        }
        g.Freeze();return g;
    }
    static void StoneDepth(DrawingContext d,Rect b,double t,double progress){
        double cx=MidX(b),cy=MidY(b),unit=Math.Max(4,Math.Min(b.Width,b.Height)/42);
        double boost=Smooth((t-LastBlock+.13)/.34);
        d.DrawRectangle(Grad("0C061C","200B39",78),null,b);
        Glow(d,cx,cy,b.Width*.78,b.Height*.67,"AC6028BC");
        var geom=new StreamGeometry[6];var path=new StreamGeometryContext[6];
        for(int i=0;i<6;i++){geom[i]=new StreamGeometry{FillRule=FillRule.Nonzero};path[i]=geom[i].Open();}
        for(double y=b.Top;y<b.Bottom;y+=unit)for(double x=b.Left;x<b.Right;x+=unit){
            double u=(x-cx)/b.Width*2,v=(y-cy)/b.Height*2;
            double r=Math.Sqrt(u*u+v*v);
            double a=Math.Atan2(v,u);
            double field=Math.Sin(19*r-8*t+2*a+2*Math.Sin(a*3+2*t))+Math.Cos(13*v+9*u+3*t)*.66
                        +.4*Math.Sin(21*u-12*v+5*t)+.35*Math.Cos(7*x+13*y);
            int colour=Math.Min(5,Math.Max(0,(int)(1.8+field*1.19+boost*1.5-r*.8)));
            var row=path[colour];row.BeginFigure(new Point(x,y),true,true);
            row.LineTo(new Point(x+unit+.32,y),false,false);row.LineTo(new Point(x+unit+.32,y+unit+.32),false,false);
            row.LineTo(new Point(x,y+unit+.32),false,false);
        }
        string[] tint={"0E071F","1C0939","351365","5620A2","8B31D3","D36AFF"};
        for(int j=0;j<6;j++){path[j].Close();geom[j].Freeze();d.DrawGeometry(B(tint[j]),null,geom[j]);}
        for(int j=0;j<190;j++){
            double f=Frac(1.6*Rand(j+142)+.39*t+progress*.25),a=j*2.399+.55*t;
            double r=.069+.69*f*f,x=cx+b.Width*r*Math.Sin(a),y=cy+b.Height*r*Math.Cos(a);
            double size=unit*(.17+f*f*(.6+Rand(j)));
            R(d,j%6==0?"E6FFF8FF":j%3==1?"BAE38CFF":"79510193",x,y,size,size);
        }
        double beam=(.16+boost*.84)*(1-progress);
        Glow(d,cx,cy,b.Width*.07*beam+1,b.Height*.68,"D5E879FF");
        if(boost>0){
            d.PushOpacity(boost);
            for(int i=-1;i<=1;i++){
                double x=cx+i*3;
                R(d,i==0?"FFF7FF":"D39DFF",x-1,cy-.52*b.Height*boost,2,b.Height*1.04*boost);
            }
            d.Pop();
        }
    }
    // The native client has an empty region until the cue. Leave the real
    // desktop visible around the growing fluid, including between its drops.
    static void LiquidEntry(DrawingContext d,Rect b,double t,double open){
        if(t<=0)return;
        double cx=MidX(b),cy=MidY(b),grow=Smooth(t/.465),stretch=Smooth((t-.32)/.45);
        double rx=(.5*b.Width+5)*(.021+.979*grow),ry=(.5*b.Height+5)*(.017+.983*grow);
        double k=Smooth(t/.13);
        // Inflate the same rippling silhouette from an oval to a soft rectangle.
        // Keep its corners outside the client by the audio cue, even in landscape.
        var edge=new StreamGeometry();
        double bend=Math.Min(12,Math.Min(rx,ry)*.27);
        var core=new Rect(cx-rx+bend,cy-ry+bend,2*(rx-bend),2*(ry-bend));
        double length=Circ(core,bend);
        using(var pen=edge.Open()){
            for(int j=0;j<320;j++){
                double f=j/320.0,a=2*Pi*f;
                Vector dir;
                var p=Track(core,f*length,bend,out dir);
                double x=p.X-cx,y=p.Y-cy;
                double theta=Math.Atan2(y/ry,x/rx);
                double pulse=k*(1-stretch)*(.027*Math.Sin(9*theta-8*t)+.015*Math.Cos(15*theta+11*t));
                double wave=stretch*(6.4+1.61*Math.Sin(15*a-9*t)+1.2*Math.Cos(31*a+8*t));
                p.X=cx+Math.Cos(theta)*rx*(1-stretch+pulse)+stretch*x+dir.Y*wave;
                p.Y=cy+Math.Sin(theta)*ry*(1-stretch+pulse)+stretch*y-dir.X*wave;
                if(j==0)pen.BeginFigure(p,true,true);else pen.LineTo(p,true,false);
            }
        }
        edge.Freeze();
        if(stretch<1){
            d.PushOpacity(k*(1-stretch));
            d.DrawGeometry(null,P("172FBA19",26),edge);
            d.DrawGeometry(null,P("36A2FF17",13),edge);
            d.Pop();
        }
        d.DrawGeometry(B("79CE22"),null,edge);
        d.PushClip(edge);
        d.PushTransform(new TranslateTransform(cx,cy));
        double zoom=1+.59*stretch;
        Swirl(d,t,rx*zoom,ry*zoom);
        for(int layer=0;layer<3;layer++){
            double r=(.21+.25*layer)*grow,spin=-4.2*t+2.58*layer;
            for(int i=0;i<21;i++){
                double a=spin+i*.047,q=r-i*.005;
                double s=(1-i/22.0)*Math.Max(.5,Math.Min(rx,ry)*.024);
                d.DrawEllipse(B(i%4==0?"FFFFF8":"D3F4FFA4"),null,
                    new Point(Math.Cos(a)*rx*q,Math.Sin(a)*ry*q),s,s*.68);
            }
        }
        if(open<=0)Glow(d,0,0,rx*.29,ry*.23,"C6FCFFAD");
        d.Pop();d.Pop();
        if(stretch<1){
            d.PushOpacity(k*(1-stretch));
            d.DrawGeometry(null,P("54AC15",7),edge);
            d.DrawGeometry(null,P("CFFF28",4),edge);
            d.DrawGeometry(null,P("ECFF98",1.35),edge);
            for(int j=0;j<56;j++){
                var e=embers[j];
                double f=Frac(e.birth+t*(.82+.38*e.rate)),a=e.place*Pi*2-t*1.54-f;
                double off=f*(15+e.throwOut*.74),s=(.85+e.tail*22)*Math.Sin(f*Pi);
                double x=cx+Math.Cos(a)*(rx+off),y=cy+Math.Sin(a)*(ry+off)+5*f*f;
                Dot(d,"35841D",x,y,s+.58);Dot(d,j%3==0?"F7FFAD":"A4F523",x,y,s);
            }
            d.Pop();
        }
    }
    // The phone is already concealed when these rows start to collapse.
    // Pull the purple surface in one block row at a time, then pinch the
    // thin spine down to a point. The stones themselves have their own clock.
    static void FoldStone(DrawingContext d,Rect b,double t,double exit){
        if(exit>=.733)return;
        int rows=Math.Max(12,Math.Min(92,(int)Math.Round(b.Height/8)));
        double unit=b.Height/rows,cx=MidX(b);
        var body=new StreamGeometry{FillRule=FillRule.Nonzero};
        var glints=new StreamGeometry{FillRule=FillRule.Nonzero};
        using(var shape=body.Open())using(var edge=glints.Open()){
            for(int j=0;j<rows;j++){
                double seed=Rand(j+205),v=Math.Abs((j+.5)*2/rows-1);
                double squeeze=Ease(.276,.558,exit+.031*v-.041*seed);
                double end=Ease(.548,.70,exit+.099*v-.031*seed);
                if(end>=1)continue;
                double half=(3+(b.Width*.5-3)*(1-squeeze))*(1-end);
                double y=b.Top+j*unit;
                double x=cx-half,x2=cx+half,h=unit+.4;
                shape.BeginFigure(new Point(x,y),true,true);
                shape.LineTo(new Point(x2,y),false,false);
                shape.LineTo(new Point(x2,y+h),false,false);
                shape.LineTo(new Point(x,y+h),false,false);
                if(squeeze<=0)continue;
                for(int k=-1;k<=1;k+=2){
                    double a=cx+k*half,l=a-k*Math.Min(half,(1.5+3*seed)*squeeze);
                    edge.BeginFigure(new Point(l,y),true,true);
                    edge.LineTo(new Point(a,y),false,false);
                    edge.LineTo(new Point(a,y+h),false,false);
                    edge.LineTo(new Point(l,y+h),false,false);
                }
            }
        }
        body.Freeze();glints.Freeze();
        d.PushClip(body);StoneDepth(d,b,t,0);d.Pop();
        d.DrawGeometry(B("EFDE95FF"),null,glints);
        double spark=Ease(.282,.48,exit)*(1-Ease(.57,.718,exit));
        Glow(d,cx,MidY(b),Math.Min(b.Width*.38,64)*spark+1,b.Height*.55*spark+1,"ACE891FF");
    }
    static bool LegacyEntry(DrawingContext d,Rect b,int id,double t,Action shell,double exit){
        double when=Duration(id),u=Smooth((t-when)/(CurtainEnd(id)-when));
        if(u>=1){shell();Paint(d,b,id,t,false,true);return true;}
        if(id==0)return FireEntry(d,b,t,u,shell);
        Rect bounds=b;
        if(id==7)bounds.Inflate(Pad,Pad);
        d.PushClip(new RectangleGeometry(bounds));
        StreamGeometry cut=null;
        if(u>.0001){
            cut=Cutout(b,id,t,u);
            var clip=new GeometryGroup{FillRule=FillRule.EvenOdd};
            clip.Children.Add(new RectangleGeometry(bounds));clip.Children.Add(cut);d.PushClip(clip);
        }
        if(id==1&&exit>.245)FoldStone(d,b,t,exit);
        else if(id==1)StoneDepth(d,b,t,u);
        else LiquidEntry(d,b,t,u);
        if(cut!=null){
            d.Pop();
            if(id==7)d.PushOpacity(1-Smooth((u-.72)/.26));
            string edge=id==1?"C56AFF":"BCFF3F";
            d.DrawGeometry(null,P("63"+edge,21),cut);d.DrawGeometry(null,P(edge,7),cut);
            d.DrawGeometry(null,P("FFFDE6",2),cut);
            if(id==7){
                double cx=MidX(b),cy=MidY(b);
                for(int i=0;i<100;i++){
                    double a=2*Pi*i/100+t*2,r=u*(1.54+.033*Math.Cos(22*a-t*13)+.61*Smooth((u-.72)/.28));
                    double x=cx+Math.Cos(a)*r*b.Width*.5,y=cy+Math.Sin(a)*r*b.Height*.5;
                    double k=Rand(i+208);
                    d.DrawEllipse(B(i%3==0?"EFFFB6":"C0ED4C"),null,new Point(x,y),k*5+.5,k*5+.5);
                }
                d.Pop();
            }
        }
        d.Pop();
        if(id==1&&t<LastBlock){if(t>0)Stonework(d,b,t);}
        else if(id==7&&t<.68){
            // The membrane is still inside the outer edge.
        }else{
            double strength=Smooth((t-(id==7?.68:LastBlock))/.15);
            // Keep the assembled blocks in place under the lighting crossfade.
            if(id==1&&strength<1)Stonework(d,b,t);
            d.PushOpacity(strength);shell();Paint(d,b,id,t,false,true);d.Pop();
        }
        return t>=when;
    }
}
