using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

// Effect positions are desktop DIPs. The owner moves underneath the oldest particles.
internal static partial class PortalArt {
    internal sealed class Trail:FrameworkElement {
        sealed class Particle {
            public int kind; public double x,y,dx,dy,life,born,w,floor,seed;
        }
        readonly List<Particle> points=new List<Particle>(140);
        readonly Random rng=new Random(419);
        Rect previous,screen;
        double last=-1,now,emission=-2,flash=-5,dx,dy,stop=-5;
        int type,signal;
        internal double left,top;
        internal bool Active {get{return points.Count>0||now-flash<.83||now-emission<.61||now-stop<.75;}}
        internal void Clear(){points.Clear();last=-1;emission=flash=stop=-5;signal=0;InvalidateVisual();}
        internal void Notify(int id,double t,int value){
            type=id;
            if(value==9)stop=t;else {flash=t;signal=value;}
        }
        void Spawn(Rect b,int id,double t,double speed,double floor,bool burst){
            double side=rng.Next(2)*2-1.0,v=rng.NextDouble(),u=rng.NextDouble();
            double x=b.Left+u*b.Width,y=b.Bottom+GripWidth(id)*.7;
            if(id!=8&&(id==2||id==5||id==6||burst||rng.Next(3)==0)){
                x=side<0?b.Left-GripWidth(id)*.66:b.Right+GripWidth(id)*.66;
                y=b.Top+b.Height*v;
            }
            if(id==4)y=v<.5?b.Top-8:b.Bottom+8;
            double vx=side*(45+rng.NextDouble()*148)-dx*.65,vy=-36-rng.NextDouble()*125-dy*.22;
            if(id==0){vx*=1.4;vy=56+v*95;}
            if(id==8){vx=side*(100+u*177)-dx*.45;vy=-63+v*98;}
            if(id==7)vy=-71-v*138;
            if(id==5){vx=side*(88+122*v);vy=-115+u*220;}
            if(id==2)vx*=.66;
            double size=id==1?5+v*(burst?15:9):id==6?5+u*12:id==2?4+u*3:id==7?3+v*8:id==5?4+u*7:1+v*1.8;
            if(points.Count>=112)points.RemoveAt(0);
            points.Add(new Particle{x=x,y=y,dx=vx,dy=vy,kind=id,life=burst?.74:id==8?1.29:id==0?2.03:.89,
                floor=Math.Max(y+6,Math.Min(floor,b.Bottom+(id==0?460:112+v*78))),born=t,w=size,seed=u*6.28});
        }
        internal void Advance(Rect b,int id,double t,double floor){
            if(last<0||type!=id){previous=b;last=t;type=id;points.Clear();}
            now=t;double dt=Math.Max(.005,t-last);
            double mx=b.X-previous.X,my=b.Y-previous.Y;
            double dist=Math.Sqrt(mx*mx+my*my);
            if(dist>0.4&&dist<500){
                dx=Math.Max(-410,Math.Min(410,.63*dx+.37*mx/dt));
                dy=Math.Max(-410,Math.Min(410,.63*dy+.37*my/dt));
                emission=t;
                if(id!=3)for(int i=0;i<Math.Min(7,Math.Ceiling(dist/(id==0?4:9)));i++)Spawn(b,id,t,dist,floor,false);
            }else if(t-emission>.61)dx=dy=0;
            if(t-stop>=0&&last<=stop&&t-stop<.3){
                if(id!=3)for(int i=0;i<(id==1?62:34);i++)Spawn(b,id,t,0,floor,true);
                emission=t;
            }
            for(int i=points.Count-1;i>=0;i--)if(t-points[i].born>points[i].life)points.RemoveAt(i);
            previous=screen=b;last=t;
        }
        protected override void OnRender(DrawingContext d){
            d.PushTransform(new TranslateTransform(-left,-top));PaintScene(d);d.Pop();
        }
        internal void PaintScene(DrawingContext d){
            Rect b=screen;
            if(b.Width<1)return;
            var outside=new GeometryGroup{FillRule=FillRule.EvenOdd};
            outside.Children.Add(new RectangleGeometry(new Rect(b.X-1800,b.Y-1500,b.Width+3600,b.Height+3000)));
            outside.Children.Add(new RectangleGeometry(b));
            d.PushClip(outside);
            double fade=Math.Max(0,1-(now-emission)/.61);
            if(type==3&&fade>0)Castle(d,b,fade);
            if(type==8&&fade>0){
                d.PushOpacity(fade*.7);
                for(int i=0;i<4;i++){
                    double w=b.Width*(.46+i*.078)+Math.Sin(now*6+i)*9;
                    d.DrawEllipse(null,new Pen(B("90A1ECEA"),1.1),new Point(b.X+b.Width*.5-i*dx*.05,b.Bottom+14+i*7),w,9+i*4);
                }d.Pop();
            }
            if(type==4&&fade>0){
                d.PushOpacity(fade);
                for(int j=0;j<3;j++){
                    double x=b.X+b.Width*.5-dx*.09*j,y=(j%2==0?b.Top-14:b.Bottom+14)-dy*.08*j;
                    d.DrawEllipse(null,new Pen(B(PairSide==2||(PairSide==0&&j%2==0)?"B6FFA350":"B683EBFF"),1.8),new Point(x,y),b.Width*(.55-j*.04),10+j*5);
                }d.Pop();
            }
            foreach(var p in points)DrawPoint(d,p,now-p.born);
            d.Pop();
            if(now-flash>=0&&now-flash<.82)Parcel(d,b,type,now-flash,signal);
        }
        void Castle(DrawingContext d,Rect b,double alpha){
            double cx=b.Left+b.Width*.5,cy=b.Top+b.Height*.5;
            // Straight rails converge at a moving vanishing point; nearer frames move faster.
            double fx=cx+dx*.34,fy=cy+dy*.44;
            d.PushOpacity(alpha);
            Point[] old=null;
            for(int i=0;i<=6;i++){
                double depth=1/(1-.078*i);
                var pts=new Point[4];
                for(int j=0;j<4;j++){
                    double x=(j==0||j==3?b.Left-12:b.Right+12),y=j<2?b.Top-12:b.Bottom+12;
                    pts[j]=new Point(fx+(x-fx)*depth,fy+(y-fy)*depth);
                }
                d.PushOpacity(.78-i*.113);
                for(int j=0;j<4;j++){
                    var a=pts[j];var c=pts[(j+1)%4];
                    Line(d,"9E412112",4,a.X,a.Y,c.X,c.Y);Line(d,"FFB56C",1,a.X,a.Y,c.X,c.Y);
                    if(old!=null){
                        int n=j%2==0?5:10;
                        for(int l=0;l<n;l++){
                            var p=a+(c-a)*((double)l/n);
                            var q=old[j]+(old[(j+1)%4]-old[j])*((double)l/n);
                            Line(d,l==0?"FFE3AA":"ACD67538",l==0?1.5:.7,p.X,p.Y,q.X,q.Y);
                            if(j%2==1&&l%5==2&&i%2==1){
                                Glow(d,p.X,p.Y,18,26,"8AFF6F12");
                                R(d,"FFC079",p.X-2.5,p.Y-6,5,12,2);
                            }
                        }
                    }
                }d.Pop();old=pts;
            }
            d.Pop();
        }
        void DrawPoint(DrawingContext d,Particle p,double t){
            double u=t/p.life,s=p.w,x=p.x+p.dx*t,y=p.y+p.dy*t+585*t*t;
            int k=p.kind;
            d.PushOpacity(Math.Max(0,Math.Min(1,(1-u)*2.35)));
            if(k==7||k==5||k==4)y=p.y+p.dy*t+Math.Sin(t*9+p.seed)*11;
            if(k==7){
                x+=12*Math.Sin(8*t+p.seed);Glow(d,x,y,s*1.85,s*1.85,"73A3F326");
                d.DrawEllipse(B("AA619E1E"),new Pen(B("E1E6FF62"),1.2),new Point(x,y),s*.81,s);
                d.DrawEllipse(B("FCFFB8"),null,new Point(x-s*.25,y-s*.4),s*.19,s*.22);
            }else if(k==8&&y>=p.floor){
                double hit=(-p.dy+Math.Sqrt(p.dy*p.dy+2340*(p.floor-p.y)))/1170;
                double a=t-hit,r=Math.Min(86,121*a);x=p.x+hit*p.dx;y=p.floor;
                if(r>0){
                    Glow(d,x,y,r+1,r*.22+1,"4124C5E9");
                    d.DrawEllipse(null,new Pen(B("C598EBFF"),1.1),new Point(x,y),r,.22*r);
                    d.DrawEllipse(null,new Pen(B("8181CAF7"),.8),new Point(x,y),r*.68,.14*r);
                    if(a<.19)for(int l=-2;l<=2;l++){
                        double sy=y-(82+23*Math.Abs(l))*a+760*a*a;
                        if(sy<y)d.DrawEllipse(B("CDFDFF"),null,new Point(x+64*l*a,sy),1.3,1.3);
                    }
                }
            }else if(k==0||k==8||k==4||k==5){
                string c=k==0?"FFAB32":k==4?(PairSide==2||(PairSide==0&&p.seed<3)?"FF8B24":"4BBFFF"):k==5?"EF4436":"92EAFF";
                double vy=p.dy+1170*t;
                if(k==0&&y>p.floor){
                    double hit=(-p.dy+Math.Sqrt(p.dy*p.dy+2340*(p.floor-p.y)))/1170;
                    double a=t-hit,v=(p.dy+1170*hit)*.42;
                    for(int bounce=0;bounce<2&&a>v/585;bounce++){a-=v/585;v*=.45;}
                    y=p.floor-Math.Max(0,a*v-585*a*a);vy=1170*a-v;x=p.x+p.dx*(hit+.52*(t-hit));
                }
                if(k==5||k==4)vy=p.dy;
                if(k==5){
                    Poly(d,"A50D0812",null,0,p.x,p.y,x-s,y-s*.6,x+s,y+s,x,y+s*1.6);
                    d.DrawEllipse(B("D32519"),null,new Point(x,y),s*.65,s*.28);
                    d.DrawEllipse(B("10030D"),null,new Point(x,y),s*.11,s*.25);
                }else{
                    Glow(d,x,y,6*s,6*s,"65"+c);
                    Line(d,c,k==8?1.7:1.2,x,y,x-.027*p.dx,y-.027*vy);
                    d.DrawEllipse(B("FFFBEC"),null,new Point(x,y),k==8?s:1.2,k==8?s:1.2);
                }
            }else{
                d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform((p.seed+5*t)*57));
                if(k==1){
                    R(d,"25153E",-s*.5,-s*.5,s,s,0);
                    R(d,"0E0923",-s*.38,-s*.42,s*.68,s*.74);
                    R(d,"8552CF",-s*.46,-s*.46,s*.72,s*.14);
                    R(d,"543688",s*.18,-s*.27,s*.25,s*.58);
                    R(d,"AC76FF",-s*.32,s*.16,s*.23,s*.19);
                }else if(k==2){
                    R(d,"CC7E33",-s,-s*.4,s*2,s*.8,1);
                    R(d,"FFF3BA",-s,-s*.4,s*1.6,s*.25);
                    R(d,"FEDC78",s*.45,-s*.7,s*.5,s*1.4);
                }else{
                    Poly(d,"ADA9B4FF",null,0,-s,0,s*.62,-s*.76,s*.13,s);
                    Poly(d,"D8ECFEFF",null,0,-s,0,s*.62,-s*.76,0,0);
                    Line(d,"D5C9E9FF",1,0,0,s*.13,s);
                }
                d.Pop();d.Pop();
            }
            d.Pop();
        }
    }
    // Transfer is a departure or an arrival. A successful write has its own small halo.
    internal static void Parcel(DrawingContext d,Rect b,int id,double age,int signal,ImageSource picture=null){
        double t=Math.Max(0,Math.Min(1,age/.8)),cx=b.X+b.Width*.5,cy=b.Y+b.Height*.53;
        string accent=Accent[id];
        if(signal==3){
            d.PushOpacity(1-t);
            var rect=b;rect.Inflate(7+16*t,7+16*t);d.DrawRoundedRectangle(null,new Pen(B(accent),2),rect,9,9);d.Pop();return;
        }
        double u=signal==2?1-t:t,k=u*u*(3-2*u),scale=1-k;
        double x=cx-(.59*b.Width+54)*scale,y=cy+67*scale-51*Math.Sin(k*3.14);
        d.PushOpacity(Math.Min(1,Math.Min(1-t,t)*8));
        for(int i=0;i<4;i++){
            double r=(i+1)*8+19*(1-k);
            d.DrawEllipse(null,new Pen(B("AC"+accent),1.45),new Point(cx,cy),r*.44,r);
        }
        Glow(d,cx,cy,48,83,"6B"+accent);
        if(scale>.02){
            d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new RotateTransform(-9+k*32));d.PushTransform(new ScaleTransform(scale*scale,scale));
            R(d,"FFF9EE",-38,-32,76,64,6);
            if(picture!=null)d.DrawImage(picture,new Rect(-34,-28,68,52));
            else{
                R(d,Base[id],-34,-28,68,52,3);
                d.DrawEllipse(B(accent),null,new Point(12,-12),6,6);
                Poly(d,accent,null,0,-34,20,-12,-7,0,8,11,0,34,21,34,23,-34,23);
            }
            d.Pop();d.Pop();d.Pop();
        }
        d.Pop();
    }
}
