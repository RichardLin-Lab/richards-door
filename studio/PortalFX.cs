using System;
using System.Windows;
using System.Windows.Media;

internal static partial class PortalArt {
    // Clockwise rounded rectangle, parameterized by distance including the bends.
    static double Circ(Rect b,double radius){return Perim(b)+2*Pi*radius;}
    static Point Track(Rect b,double length,double radius,out Vector tangent){
        double arc=Pi*.5*radius,full=Circ(b,radius);
        length-=Math.Floor(length/full)*full;
        for(int i=0;i<4;i++){
            double w=i%2==0?b.Width:b.Height;
            double x=i==0||i==3?b.Left:b.Right,y=i<2?b.Top:b.Bottom;
            Vector v=new Vector(i==0?1:i==2?-1:0,i==1?1:i==3?-1:0);
            if(length<w){
                tangent=v;
                return new Point(x+v.X*length+v.Y*radius,y+v.Y*length-v.X*radius);
            }
            length-=w;
            if(length<arc||i==3){
                double a=i*Pi*.5+length/radius;
                tangent=new Vector(Math.Cos(a),Math.Sin(a));
                return new Point(x+v.X*w+tangent.Y*radius,y+v.Y*w-tangent.X*radius);
            }
            length-=arc;
        }
        throw new InvalidOperationException();
    }
    // A single arc-length coordinate carries the moving fire front, streaks,
    // and ejecta from a circular opening into a rounded exterior frame.
    struct OrbitPath {
        public Rect Core;
        public double Radius,Length;
        public OrbitPath(Rect b,double q){
            double grow=Smooth(q/.41),unfold=Smooth((q-.33)/.62);
            double start=2+Math.Min(b.Width,b.Height)*.419*grow;
            double inset=Math.Min(9.5,Math.Min(b.Width,b.Height)*.21);
            double x=(b.Width/2-inset)*unfold,y=(b.Height/2-inset)*unfold;
            Core=new Rect(b.X+b.Width*.5-x,b.Y+b.Height*.5-y,x*2,y*2);
            Radius=start*(1-unfold)+(inset+7)*unfold;
            Length=Circ(Core,Radius);
        }
        public Point At(double f,double shift,out Vector v){
            Point p=Track(Core,Length*f,Radius,out v);
            p.X+=v.Y*shift;p.Y-=v.X*shift;
            return p;
        }
        public Rect Box{get{var area=Core;area.Inflate(Radius,Radius);return area;}}
    }
    static readonly string[] heat={"44C53100","AAEE3F00","F4FF6600","FFFFA322","FFFFD55B","FFFFF4AF","48FF4700"};
    static readonly double[] thickness={.70,.83,.89,1.02,1.13,1.13,3.3};
    static readonly Pen[] sparkPens=new Pen[heat.Length];
    static Pen SparkPen(int i){
        if(sparkPens[i]==null){
            var pen=new Pen(B(heat[i]),thickness[i]){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            pen.Freeze();sparkPens[i]=pen;
        }
        return sparkPens[i];
    }
    static StreamGeometry Strand(OrbitPath path,double start,double length,double bias,double wobble,double t,int seed){
        var trace=new StreamGeometry();
        int steps=Math.Max(10,Math.Min(820,(int)(path.Length*Math.Abs(length)/4)+1));
        using(var ctx=trace.Open()){
            for(int n=0;n<=steps;n++){
                double u=start+length*n/steps,theta=2*Pi*u;
                double shift=bias+wobble*(Math.Sin(13*theta-t*10+seed*1.84)+.55*Math.Sin(29*theta-t*16+seed*4.17)
                    +.24*Math.Cos(59*theta-t*23+seed));
                Vector tangent;Point p=path.At(u,shift,out tangent);
                if(n==0)ctx.BeginFigure(p,false,false);else ctx.LineTo(p,true,false);
            }
        }
        trace.Freeze();return trace;
    }
    // Soft penumbra is pre-baked once per settled size. The hot core is
    // always rendered along the live curve, never stretched across a corner.
    static void Fire(DrawingContext d,Rect b,Random r){
        var path=new OrbitPath(b,1);Rect box=path.Box;
        // A copper underglow bridges the strip to the rectangular glass
        // without leaving a white gap on bright backgrounds.
        Loop(d,b,3.6,5,"CD79300B",8.4);
        Loop(d,b,1.1,2,"FFFFA421",2.25);
        for(int i=0;i<8;i++)d.DrawRoundedRectangle(null,P("0C8C2C02",21+3.5*i),box,path.Radius,path.Radius);
        d.DrawRoundedRectangle(null,P("37B43700",23),box,path.Radius,path.Radius);
        d.DrawRoundedRectangle(null,P("58F94C00",14),box,path.Radius,path.Radius);
        d.DrawRoundedRectangle(null,P("84F76400",7),box,path.Radius,path.Radius);
    }
    // An entrance choice affects only the first 1.7 s. All three paths
    // converge on the same steady shell, grip region and sound cue.
    internal static int FireStyle;
    internal static readonly string[] FireNames={"经典火圈","双火环","火花瀑布"};
    static readonly RadialGradientBrush coal=Coal();
    static RadialGradientBrush Coal(){
        var b=new RadialGradientBrush();
        b.RadiusX=.7;b.RadiusY=.7;
        b.GradientStops.Add(new GradientStop(C("08070A"),0));
        b.GradientStops.Add(new GradientStop(C("160A07"),.46));
        b.GradientStops.Add(new GradientStop(C("451202"),.78));
        b.GradientStops.Add(new GradientStop(C("9D2D00"),1));
        b.Freeze();return b;
    }
    static void HotStroke(DrawingContext d,Geometry line){
        d.DrawGeometry(null,P("23FF4100",25),line);
        d.DrawGeometry(null,P("68F64700",11),line);
        d.DrawGeometry(null,P("FEFF7606",4.8),line);
        d.DrawGeometry(null,P("FFFFCD55",2.75),line);
        d.DrawGeometry(null,P("FFFFFADC",1.13),line);
    }
    // Arc-length birth positions stay fixed after emission. Carried tangential
    // momentum, gravity and different cooling times give each filament a tail.
    static void Filings(DrawingContext d,OrbitPath path,double start,double span,double t,int seed,double intensity){
        if(Math.Abs(span)*path.Length<1||intensity<.001)return;
        int amount=Math.Min(1170,(int)(Math.Abs(span)*path.Length*.78+134));
        var ink=new StreamGeometry[7];var p=new StreamGeometryContext[7];
        for(int j=0;j<7;j++){ink[j]=new StreamGeometry();p[j]=ink[j].Open();}
        double sign=Math.Sign(span);
        for(int j=0;j<amount;j++){
            var e=embers[j+seed];
            double age=Frac(t*e.rate+e.birth),tail=Math.Max(0,age-e.tail*1.26);
            double f=j%4==0?1-e.place*.11:e.place;
            double at=start+span*f-.038*sign*age;
            Vector dir;var a=path.At(at,(e.rate-2.3)*1.4,out dir);
            double push=e.throwOut*(j%5==0?-.83:.79);
            double vx=(sign*dir.X*e.speed+dir.Y*push)*intensity;
            double vy=(sign*dir.Y*e.speed-dir.X*push)*intensity;
            double g=(16+e.weight*1.54)*intensity;
            double u=age*(1.25-.34*age),v=tail*(1.25-.34*tail);
            var tip=new Point(a.X+vx*u,a.Y+vy*u+g*age*age);
            var prev=new Point(a.X+vx*v,a.Y+vy*v+g*tail*tail);
            int k=(int)Math.Max(0,Math.Min(5,5.56-5.73*age));
            if(k>=3&&j%3==0)Segment(p[6],prev,tip);
            Segment(p[k],prev,tip);
        }
        for(int j=6;j>=0;j--){p[j].Close();ink[j].Freeze();d.DrawGeometry(null,SparkPen(j),ink[j]);}
    }
    static void Comet(DrawingContext d,OrbitPath orbit,double at,double span,double t,int seed,double intensity){
        if(Math.Abs(span)<.0001)return;
        HotStroke(d,Strand(orbit,at,span,0,.62,t,seed));
        for(int j=0;j<4;j++){
            var arc=Strand(orbit,at+span*j*.036,span*(1-j*.036),j%2==0?-3:3,1.55,t,seed+j);
            d.DrawGeometry(null,P(j%2==0?"FFFBAE19":"CCFF6804",1.1),arc);
        }
        Vector v;Point c=orbit.At(at+span,0,out v);
        Glow(d,c.X,c.Y,34,34,"E3FF6C00");Glow(d,c.X,c.Y,15,15,"FFFFD04A");
        Dot(d,"FFFFE1",c.X,c.Y,3.2);
        Filings(d,orbit,at,span,t,seed,intensity);
    }
    static void Gemini(DrawingContext d,Rect b,double q,double t){
        double merge=Smooth((q-.19)/.216),grow=Smooth(q/.27);
        double h=Math.Min(b.Width,b.Height),shift=(1-merge)*grow;
        double radius=2+h*grow*(.24+.179*merge);
        double angle=.49+5.1*q;
        for(int j=0;j<2;j++){
            double side=j==0?1:-1;
            double x=MidX(b)+Math.Cos(angle)*side*shift*h*.277,y=MidY(b)+Math.Sin(angle)*side*shift*h*.418;
            var p=new OrbitPath{Core=new Rect(x,y,0,0),Radius=radius,Length=2*Pi*radius};
            Comet(d,p,.84+j*.5+side*t*.83,side*Smooth(q/.25),t,320+j*540,.9);
        }
    }
    static void BurnFront(DrawingContext d,Rect b,double t,double u,bool horizontal,int side){
        double w=horizontal?b.Width:b.Height,advance=horizontal?b.Height+40:b.Width*.5+30;
        double center=horizontal?b.Top-20+advance*u:MidX(b)+side*advance*u;
        var stroke=new StreamGeometry();var sparks=new StreamGeometry();
        using(var g=stroke.Open())using(var p=sparks.Open()){
            for(int i=0;i<=158;i++){
                double v=i/158.0,offset=(3.4*Math.Sin(13*v+9*t)+2*Math.Cos(53*v-t*11)+Math.Sin(139*v+t*19))*Math.Sin(Pi*u);
                double a=(horizontal?b.Left:b.Top)+w*v,z=center+side*offset;
                var pt=horizontal?new Point(a,z):new Point(z,a);
                if(i==0)g.BeginFigure(pt,false,false);else g.LineTo(pt,true,false);
                for(int j=0;j<3;j++){
                    var e=embers[i*3+j];double f=Frac(t*e.rate*1.64+e.birth),r=Math.Max(f-e.tail*1.42,0);
                    double dx=horizontal?e.speed*.29-23:-side*(e.throwOut+6);
                    double dy=horizontal?(-e.throwOut*.9-8):e.speed*.78-15;
                    Segment(p,new Point(pt.X+dx*r,pt.Y+dy*r+r*r*13),new Point(pt.X+dx*f,pt.Y+dy*f+f*f*13));
                }
            }
        }
        d.PushOpacity(Math.Min(1,Math.Min(u*6,(1-u)*7)));
        HotStroke(d,stroke);d.DrawGeometry(null,P("D3FF9B0C",1.18),sparks);d.Pop();
    }
    static void LitInterior(DrawingContext d,Rect b,double t,double q,double u,bool rain){
        if(q<.345&&!rain)return;
        var path=new OrbitPath(b,rain?1:q);
        var box=path.Box;
        double opacity=rain?Smooth(q/.43):Smooth((q-.345)/.62);
        bool split=FireStyle==1&&u>0;
        if(rain||split){
            var clip=new GeometryGroup{FillRule=FillRule.EvenOdd};
            clip.Children.Add(new RectangleGeometry(box));
            if(rain){
                double bottom=b.Bottom+9;
                double y=b.Top-20+(b.Height+40)*u;
                if(q<1)bottom=Math.Min(bottom,b.Top-7+(b.Height+14)*Smooth((q-.12)/.71));
                clip=new GeometryGroup();
                clip.Children.Add(new RectangleGeometry(new Rect(box.Left,y,box.Width,Math.Max(0,bottom-y))));
            }else{
                double half=(b.Width*.5+30)*u;
                clip.Children.Add(new RectangleGeometry(new Rect(MidX(b)-half,box.Top-3,2*half,box.Height+6)));
            }
            d.PushClip(clip);
        }else if(FireStyle==0)opacity*=1-Smooth(u*1.58);
        if(opacity>0){
            d.PushOpacity(opacity);
            d.DrawRoundedRectangle(coal,null,box,path.Radius,path.Radius);
            d.PushClip(new RectangleGeometry(box,path.Radius,path.Radius));
            for(int j=0;j<178;j++){
                var e=embers[j+112];
                double f=Frac(e.birth+t*e.rate*.55);
                double x=box.Left+box.Width*e.place+(f-.52)*12;
                double y=box.Top+f*f*box.Height;
                Line(d,j%4==0?"ADFF8C0A":"69E35A06",.88,x,y,x+.36,y+.8+f*e.tail*(rain?145:42));
            }
            d.Pop();d.Pop();
        }
        if(rain||split)d.Pop();
        if(u>0&&u<1){
            if(rain)BurnFront(d,b,t,u,true,1);
            if(split){BurnFront(d,b,t,u,false,-1);BurnFront(d,b,t,u,false,1);}
        }
    }
    static bool FireEntry(DrawingContext d,Rect b,double t,double u,Action shell){
        if(t<=0)return false;
        double q=Clamp01(t/Duration(0));
        bool rain=FireStyle==2;
        Rect bounds=b;bounds.Inflate(Pad,Pad);
        d.PushClip(new RectangleGeometry(bounds));
        LitInterior(d,b,t,q,u,rain);
        if(rain&&q<1){
            var path=new OrbitPath(b,1);
            double start=path.Core.Width*.5/path.Length,span=.5*Smooth(q/.93);
            // As soon as the two tips reach the shoulders, the hot rail sheds
            // streaks independently. Each spark accelerates downwards.
            if(q>.15){
                var tails=new StreamGeometry();
                using(var pen=tails.Open()){
                    for(int i=0;i<234;i++){
                        var e=embers[i+123];
                        double f=Frac(e.birth+t*e.rate*.74),p=Math.Max(0,f-e.tail);
                        double h=(b.Height*.33+e.speed)*Smooth((q-.15)/.52);
                        double x=b.Left+e.place*b.Width;
                        double drift=e.weight-9.5,y=b.Top-6;
                        Segment(pen,new Point(x+drift*p,y+h*p*p),new Point(x+drift*f,y+h*f*f));
                    }
                }
                d.PushOpacity(Smooth((q-.15)/.15)*(1-Smooth((q-.69)/.28)));
                d.DrawGeometry(null,P("ADFF8F0F",.94),tails);d.Pop();
            }
            for(int j=-1;j<=1;j+=2)Comet(d,path,start,j*span,t,j<0?440:1620,Smooth(q/.091));
        }else if(FireStyle==1&&q<.439){
            double mix=Smooth((q-.382)/.057);
            d.PushOpacity(1-mix);Gemini(d,b,q,t);d.Pop();
            if(mix>0){d.PushOpacity(mix);Ignite(d,b,t,shell);d.Pop();}
        }else{
            Ignite(d,b,t,shell);
            if(q<1&&FireStyle==0){
                var path=new OrbitPath(b,q);
                double span=Smooth(q/.418),tip=.61+.84*Smooth(q/.456)+t*.31;
                double power=Smooth(q/.11)*(1-Smooth((q-.55)/.45));
                Filings(d,path,tip-span,span,t,980,power);
            }
        }
        d.Pop();
        return q>=1;
    }
    internal static bool Ignite(DrawingContext d,Rect b,double t,Action shell){
        double q=Clamp01(t/Duration(0));
        if(q==0)return false;
        if(q>=1){
            shell();Clip(d,b);FireFlow(d,b,t,1);d.Pop();return true;
        }
        var path=new OrbitPath(b,q);
        if(q>.89){d.PushOpacity(Smooth((q-.89)/.11));shell();d.Pop();}
        FireFlow(d,b,t,q);
        return false;
    }
    static void Sparks(DrawingContext d,Rect b,double t){FireFlow(d,b,t,1);}
    static void FireFlow(DrawingContext d,Rect b,double t,double q){
        var path=new OrbitPath(b,q);
        double opening=Smooth(q/.418),tip=.61+.84*Smooth(q/.456)+t*.31,lead=tip-opening;
        double swell=Math.Exp(-Math.Pow((t-Duration(0))/.107,2));
        double speed=t*.339,spread=Smooth(q/.28);
        var line=Strand(path,lead,opening,0,.89,t,1);
        if(q<1){
            d.PushOpacity(1-Smooth((q-.89)/.11));
            d.DrawGeometry(null,P("0CFF3500",46),line);
            d.DrawGeometry(null,P("12FA5300",33),line);
            d.DrawGeometry(null,P("28FF5800",23),line);
            d.DrawGeometry(null,P("65F14800",14),line);d.Pop();
        }
        d.DrawGeometry(null,P("C4FA5604",8.0),line);
        d.DrawGeometry(null,P("FFFF9C08",4.2),line);
        d.DrawGeometry(null,P("FFFFDC76",2.35),line);
        d.DrawGeometry(null,P("FFFFFADE",1.16),line);
        for(int j=0;j<4;j++){
            var vein=Strand(path,lead,opening,j%2==0?3:-3,1.9+.36*j,t,j+2);
            d.DrawGeometry(null,P(j>1?"B4FF6808":"F9FFD548",j>1?.70:1.12),vein);
        }
        // Short, separately advected arcs make the direction of rotation
        // legible even against a white desktop.
        Vector tan;
        int groups=Math.Min(28,Math.Max(5,(int)(path.Length/102)));
        for(int j=0;j<groups;j++){
            var e=embers[j+400];
            double travel=Frac(e.place+speed*(.61+.16*e.rate));
            double u=lead+travel*opening;
            double arc=Math.Min(.144,((26+e.speed*.74)/path.Length))*opening;
            double offset=(j%3==0?-1:1)*(2+.09*e.throwOut);
            Point a=path.At(u,offset,out tan);
            var streak=Strand(path,u-Math.Min(travel*opening,arc),Math.Min(travel*opening,arc),offset,.95,t,j);
            d.DrawGeometry(null,P("CBFF5800",2.4),streak);
            d.DrawGeometry(null,P(j%2==0?"FFED74":"FFB020",1.08),streak);
            Glow(d,a.X,a.Y,12,12,"DEFF7100");
            Dot(d,"FFE99B",a.X,a.Y,1.28);
        }
        if(swell>.004){
            d.PushOpacity(swell);
            d.DrawGeometry(null,P("72FF7700",30),line);
            d.DrawGeometry(null,P("FFFFF2A2",5.4),line);d.Pop();
        }
        var trails=new StreamGeometry[heat.Length];var paths=new StreamGeometryContext[heat.Length];
        for(int i=0;i<paths.Length;i++){trails[i]=new StreamGeometry();paths[i]=trails[i].Open();}
        int count=Math.Min(embers.Length,Math.Max(120,(int)(path.Length*1.29)));
        double visible=Math.Min(1,q/.061);
        for(int j=0;j<count;j++){
            Ember e=embers[j];
            double age=Frac(e.birth+t*e.rate),life=age/e.rate;
            double born=t-life;
            bool shower=j%4==0;
            double u=shower?(born*.32+(j%13)/13.0+e.place*.038):e.place+born*.052;
            double along=Frac(u-lead);
            if(along>opening)continue;
            double baseShift=1.35*Math.Sin(13*2*Pi*u-t*10)+e.weight*.35-3.2;
            Point p=path.At(u,baseShift,out tan);
            // Initial momentum follows the tangent. Drag slows each fragment
            // independently while gravity always acts in screen coordinates.
            double push=shower?1.11:.88;
            double rad=e.throwOut*(j%9==0?-.22:push)+2;
            double tangential=e.speed*(shower?.97:.63);
            if(j%23==0)tangential*=-.48;
            double x=(tan.X*tangential+tan.Y*rad)*visible,y=(tan.Y*tangential-tan.X*rad)*visible;
            double a=age*(1.42-.42*age),z=Math.Max(0,age-e.tail*(shower?1.74:1.0)*(1-.35*age));
            double prev=z*(1.42-.42*z),gravity=e.weight*(shower?1.36:.9);
            Point end=new Point(p.X+x*a,p.Y+y*a+gravity*age*age);
            double outer=Math.Max(Math.Max(end.X-b.Right,b.Left-end.X),Math.Max(end.Y-b.Bottom,b.Top-end.Y));
            if(outer>Pad-4||q>=1&&outer<0)continue;
            Point tail=new Point(p.X+x*prev,p.Y+y*prev+gravity*z*z);
            int k=(int)Math.Min(5,Math.Max(0,5.14-age*4.92+(j%7)*.135-Math.Max(0,outer-45)*.157));
            if(k>=3&&shower)Segment(paths[6],tail,end);
            Segment(paths[k],tail,end);
            if(k>=2&&j%3==0)Segment(paths[Math.Min(5,k+1)],end,new Point(end.X-x*.018,end.Y-y*.018));
        }
        // The head throws a fan of sparks on its first lap. Small secondary
        // fans keep running round the frame after the screen has been revealed.
        for(int j=0;j<4;j++){
            double tipPower=j==0?1-Smooth((q-.33)/.27):1;
            if(tipPower<=0||j>0&&spread<.03)continue;
            double u=j==0?tip:lead+opening*Frac(.301*t+j*.331);
            Point p=path.At(u,0,out tan);
            double k=j==0?tipPower:(.60+.3*swell)*spread;
            Glow(d,p.X,p.Y,30*k,30*k,"FFFF8C0A");Glow(d,p.X,p.Y,16*k,16*k,"FFFFD43F");
            Dot(d,"FFFCD7",p.X,p.Y,3.3*k);
            int amount=j==0?185:46;
            for(int m=0;m<amount;m++){
                Ember e=embers[m+j*196];double a=Frac(t*3.4+e.birth);
                double theta=(e.place-.40)*(j==0?5.9:2.8);
                double size=(e.throwOut+14)*k;
                double dx=(tan.X*Math.Cos(theta)+tan.Y*Math.Sin(theta))*size;
                double dy=(tan.Y*Math.Cos(theta)-tan.X*Math.Sin(theta))*size;
                double s=Math.Max(0,a-e.tail*1.6);
                Point from=new Point(p.X+dx*s,p.Y+dy*s+8*s*s);
                Point to=new Point(p.X+dx*a,p.Y+dy*a+8*a*a);
                if(Math.Max(Math.Max(to.X-b.Right,b.Left-to.X),Math.Max(to.Y-b.Bottom,b.Top-to.Y))<Pad-3)
                    Segment(paths[a>.77?1:a>.4?3:5],from,to);
            }
        }
        for(int k=6;k>=0;k--){
            paths[k].Close();trails[k].Freeze();
            d.DrawGeometry(null,SparkPen(k),trails[k]);
        }

    }
    struct Ember{
        public double birth,rate,place,throwOut,speed,weight,tail;
    }
    static Ember[] MakeEmbers(){
        var particles=new Ember[4100];var random=new Random(7713);
        for(int i=0;i<particles.Length;i++){
            double q=random.NextDouble(),p=random.NextDouble();
            particles[i]=new Ember{birth=random.NextDouble(),rate=1.45+p*2.45,place=random.NextDouble(),
                throwOut=4+q*q*58,speed=24+random.NextDouble()*100,weight=4+13*random.NextDouble(),
                tail=.022+.122*Math.Pow(random.NextDouble(),2)};
        }
        return particles;
    }
    static readonly Ember[] embers=MakeEmbers();
    static void Segment(StreamGeometryContext g,Point from,Point end){
        g.BeginFigure(from,false,false);g.LineTo(end,true,false);
    }
    // Coarse, cracked volcanic glass. Keep the corner blocks the same size.
    const int Rock=38,Veil=7;
    static readonly string[] stone={"080612","100C20","1E193A","302951","443D70","625990","796DB0"};
    static void Block(DrawingContext d,double x,double y,double width,Random r){
        R(d,"070613",x,y,width+.4,Rock+.4);
        double u=(width-3)/9,v=(Rock-3)/9;
        int[,] field=new int[9,9];
        for(int k=0;k<12;k++){
            int col=r.Next(8),row=r.Next(8),len=r.Next(2,6),tone=r.Next(1,5);
            for(int j=0;j<len&&col+j<9;j++){
                int a=Math.Max(0,row-j/2);field[col+j,a]=tone;
                if(a<8)field[col+j,a+1]=tone-1;
            }
        }
        for(int a=0;a<9;a++)for(int z=0;z<9;z++){
            int tone=field[a,z]+r.Next(2);
            if((a==0||z==0)&&tone<5)tone++;
            if(a==8||z==8)tone/=2;
            R(d,stone[tone],x+1+a*u,y+1+z*v,u+.35,v+.35);
        }
        R(d,"665689",x+1,y+1,width-3,1.6);
        R(d,"423764",x+1,y+2,1.4,Rock-5);
        R(d,"0B0913",x+1,y+Rock-2,width-1,2);
        R(d,"79689D",x+2+r.Next(4)*u,y+1,2*u,1.5);
    }
    static void Purple(DrawingContext d,Rect b,double t){
        for(int i=0;i<4;i++){
            double w=Side(d,b,i);
            for(double x=0;x<w;x+=4){
                double u=x*.09-t*2+i*7;
                double q=Math.Sin(u+2*Math.Cos(t+x*.03))+.4*Math.Sin(2.1*u+t);
                double y=2*Math.Round(1.4+q);
                R(d,q>.5?"BCFC90FF":"B37302D1",x,-7,4.2,Math.Max(2,y));
                if(q<-.6)R(d,"B5DE5BFF",x,-11,4,4);
            }
            for(int j=0;j<4;j++){
                double a=Frac(j*.25+t*.09+i*.61)*w;
                Glow(d,a,-6,40,17,"8EAB13FE");
            }
            EndSide(d);
        }
        double len=Circ(b,6);Vector dir;
        for(int i=0;i<Math.Min(500,len*.093);i++){
            Ember e=embers[i];double u=Frac(t*e.rate*.22+e.birth);
            Point p=Track(b,len*e.place+u*(e.speed-76)*.6,6,out dir);
            double y=(8+e.throwOut*1.16)*u;
            p.X+=dir.Y*y;p.Y-=dir.X*y+u*14;
            double a=Math.Ceiling(Math.Sin(u*Pi)*(1+e.tail*40));
            if(i%4==0)Glow(d,p.X,p.Y,2*a,2*a,"8DB029FF");
            R(d,u>.84?"A9762BD7":i%3==0?"F2ABFF":"C64AFF",p.X-a*.5,p.Y-a*.5,a,a);
        }
    }
    static void ExtraMark(DrawingContext d,int id){
        if(id==7){
            Dot(d,"91ED16",0,0,8);
            d.DrawGeometry(null,P("255A15",1.5),Geometry.Parse("M -6,2 C -9,-6 3,-10 5,-3 C 9,6 -4,9 -4,1 C -4,-4 3,-4 1,0"));
            Dot(d,"F8FFB0",1,0,1.4);
        }
    }
}
