using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static partial class PortalArt {
    // Time at which the compositor can release the client behind each mask.
    // The moving parts keep going past this point. There is no captured video.
    static readonly double[] durations={1.16,1.56,1.411,.875,1.572,1.354,.69,.865,.486,2.038,KamuiCue,BlinkCue};
    internal static double Duration(int id){return durations[id];}
    internal static bool IsNewDoor(int id){return id>=2 && id!=7 && id<9;}
    internal const double ShowTime=1.65, FoldTime=.76;
    // WM_CLOSE grants up to 900 ms. The mesh, lids and sound must finish
    // within the very same budget as the picker and offline renders.
    internal static double CloseDuration(int id){return id==10?.89:FoldTime;}
    internal static double OpenEnd(int id){return HasCurtain(id)?CurtainEnd(id):ShowTime;}
    internal static double FoldPhase(int id,double elapsed){
        return OpenEnd(id)*Clamp01(1-elapsed/CloseDuration(id));
    }
    internal static double Slide(double t){return Ease(.62,.951,t/ShowTime);}
    static double Ease(double a,double b,double x){return Smooth((x-a)/(b-a));}
    static double Rand(int i){return Frac(Math.Sin(27.373*i+43.43)*23883.432);}
    static double MidX(Rect b){return b.X+b.Width/2;}
    static double MidY(Rect b){return b.Y+b.Height/2;}
    static readonly Dictionary<string,BitmapSource> parts=new Dictionary<string,BitmapSource>();
    static BitmapSource Part(string name){
        if(parts.Count==0){
            using(var f=typeof(PortalArt).Assembly.GetManifestResourceStream("doors.bin"))
            using(var r=new BinaryReader(f)){
                while(f.Position<f.Length){
                    string key=r.ReadString();
                    using(var stream=new MemoryStream(r.ReadBytes(r.ReadInt32()))){
                        var img=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                        img.Freeze();parts.Add(key,img);
                    }
                }
            }
        }
        return parts[name];
    }
    static void Sprite(DrawingContext d,string key,double x,double y,double w,double h){
        if(w>0&&h>0)d.DrawImage(Part(key),new Rect(x,y,w,h));
    }
    static void RectClip(DrawingContext d,double x,double y,double w,double h){
        d.PushClip(new RectangleGeometry(new Rect(x,y,Math.Max(0,w),Math.Max(0,h))));
    }
    static void Move(DrawingContext d,double x,double y){d.PushTransform(new TranslateTransform(x,y));}
    static void Turn(DrawingContext d,double angle){d.PushTransform(new RotateTransform(angle));}
    static void Scale(DrawingContext d,double x,double y){d.PushTransform(new ScaleTransform(x,y));}
    static void Radius(DrawingContext d,Rect b,int side){
        Move(d,side==1||side==2?b.Right:b.Left,side>1?b.Bottom:b.Top);
        Scale(d,side==0||side==3?-1:1,side>1?1:-1);
    }
    static void GameMark(DrawingContext d,int id){
        if(id==2)Sprite(d,"grip",-7,-11,14,23);
        if(id==3)Sprite(d,"lamp",-12,-14,24,34);
        if(id==4)Sprite(d,"blue",-10,-10,20,20);
        if(id==5){Sprite(d,"eye",-14,-7,28,14);d.DrawEllipse(B("110812"),null,new Point(),1.2,4.4);}
        if(id==6){Turn(d,24);Sprite(d,"crystal",-6,-11,12,23);d.Pop();}
        if(id==8){Turn(d,29);Sprite(d,"key",-4,-11,8,24);d.Pop();}
    }
    static void GameShell(DrawingContext d,Rect b,int id){
        double x=b.X,y=b.Y,w=b.Width,h=b.Height,cx=MidX(b);
        for(int i=0;i<3;i++)Loop(d,b,6,5,"12"+Hot[id],11+6*i);
        if(id==2){ZipBody(d,b,1,0);return;}
        if(id==3){
            Loop(d,b,8,1,"351319",16);Loop(d,b,2,1,"FFD079",2);
            for(int side=0;side<4;side++){
                double n=Side(d,b,side);
                R(d,"8C231A",-14,-17,n+28,14);
                R(d,"46111A",-14,-14,n+28,10);
                int m=Math.Max(1,(int)(n/14));
                for(int j=0;j<m;j++){
                    double u=j*n/m;
                    R(d,"FFC257",u+1,-13,n/m-2,8);
                    R(d,"CA6419",u+1,-9,n/m-2,1.5);
                }
                Line(d,"D67830",1,-15,-17,n+15,-17);
                if(side%2==0){
                    Poly(d,"341017","EF9132",1,-38,-28,0,-23,n,-23,n+38,-28,n+19,-17,-19,-17);
                    Line(d,"FFBB68",1,-24,-21,n+24,-21);
                }
                EndSide(d);
            }
            Diamond(d,cx,y-13,13,"FFBF67","6E2416");Diamond(d,cx,y-13,8,"46121D","FFB248");
            Diamond(d,cx,y-13,4,"FFD269",null);
        }else if(id==4){
            for(int i=0;i<4;i++){
                double n=Side(d,b,i);
                R(d,"102336",0,-7,n,7);
                d.DrawRectangle(PairSide!=0?B(PairSide==1?"28CEFF":"FF9C1A") as Brush:i%2==1?Grad(i==1?"FFA126":"33DFFF",i==1?"33DFFF":"FFA126",0):B(i==0?"FF9C1A":"28CEFF") as Brush,null,new Rect(0,-2,n,2));
                for(int j=12;j<n;j+=20)R(d,"688497",j,-5,7,1);
                EndSide(d);
                Radius(d,b,i);
                Poly(d,"A2B4CE","EAF8FF",1,-29,1,0,1,0,-38,12,-26,12,0,0,10,-22,10);
                R(d,"1B2C40",3,-27,5,20);R(d,PairSide==1||(PairSide==0&&i>1)?"16D0FF":"FFAA31",4,-24,3,12);
                d.Pop();d.Pop();
            }
        }else if(id==5){
            Loop(d,b,5,2,"18060F",11);Loop(d,b,1,1,"FFB35B",1);Loop(d,b,10,2,"D64132",1.3);
            for(int i=0;i<4;i++){
                double n=Side(d,b,i);
                for(int j=21;j<n-12;j+=51){
                    Poly(d,"540E15","F15939",1,j-12,-4,j,-15,j+20,-5,j,-1);
                    Diamond(d,j,-7,4,"FFC16C",null);
                }
                EndSide(d);
                Radius(d,b,i);
                Poly(d,"17070D","F76D4C",1.3,-26,6,24,23,9,-21,2,-5);
                Poly(d,null,"FFB959",1,-13,4,16,16,7,-9);
                d.Pop();d.Pop();
            }
        }else if(id==6){
            Loop(d,b,3,1,"5643C9",6);Loop(d,b,1,1,"B0FAFF",2);
            Loop(d,b,5,1,"E6B3FF",1);
            for(int j=0;j<4;j++){
                Radius(d,b,j);
                for(int k=0;k<2;k++){
                    double n=k==0?w:h;
                    if(k==1)d.PushTransform(new MatrixTransform(0,1,1,0,0,0));
                    for(int i=0;i<4&&i*29<n/2;i++){
                        Move(d,-i*29,8);
                        Turn(d,64+Rand(i*3+j+13*k)*51);
                        double size=.7+.5*Rand(4*i+j);
                        Sprite(d,"crystal",-15*size,-34*size,30*size,68*size);
                        d.Pop();d.Pop();
                    }
                    if(k==1)d.Pop();
                }
                d.Pop();d.Pop();
            }
        }else if(id==8){
            Loop(d,b,6,1,"7C9FA1",12);Loop(d,b,2,1,"FFE2A2",3);Loop(d,b,9,1,"F9F2D0",3);
            for(int i=0;i<4;i++){
                Radius(d,b,i);
                Poly(d,"9E6533","FFDB92",1,-17,4,2,4,3,-16,11,-4,11,12,0,12);
                Dot(d,"FFECBC",6,7,2.8);d.Pop();d.Pop();
            }
            R(d,"FFDE9E",x-17,y-17,w+34,6);
            R(d,"FFFBDD",x-16,y-16,w+32,1.5);
            for(int k=0;k<3;k++)R(d,"94673E",x-10,y+h*(k+.5)/3-10,7,20,1.5);
        }
    }
    static void GameMotion(DrawingContext d,Rect b,int id,double t){
        double cx=MidX(b);
        if(id==2){
            Slider(d,b.Right-22,b.Bottom+11,24+5*Math.Sin(5*t));
            Flare(d,b.Left-8,MidY(b)+.4*b.Height*Math.Sin(2*t),6,"FFF1BE");
            Flare(d,b.Right+8,MidY(b)-.39*b.Height*Math.Sin(2*t),5,"FFF1BE");
            return;
        }
        if(id==3){
            for(int k=-1;k<=1;k+=2){
                Move(d,cx+k*(b.Width/2+31),b.Top+2);Turn(d,5*Math.Sin(4*t+k));
                Sprite(d,"lamp",-23,-13,46,66);d.Pop();d.Pop();
            }
        }
        if(id==4){Rings(d,b,t,1);return;}
        if(id==5){
            Move(d,cx,b.Top-11);
            Poly(d,"150813","FF8566",1.3,-50,3,0,-21,50,3,23,10,-23,10);
            Scale(d,1-.16*Math.Cos(3*t),1-.94*Math.Exp(-Math.Pow((Frac((t-2.83)/5.9+.5)-.5)*85,2)));
            Sprite(d,"eye",-33,-18,66,33);d.DrawEllipse(B("111016"),null,new Point(0,-2),2,10);d.Pop();d.Pop();
        }
        if(id==6){
            for(int j=0;j<4;j++){
                Radius(d,b,j);
                Flare(d,6,-11,9+5*Math.Cos(4*t+j),"FBFCFF");
                for(int k=0;k<7;k++){
                    double a=Rand(12*j+k),v=t*1.8+7*a;
                    Move(d,13+a*37+5*Math.Sin(v),27-a*116+12*Math.Cos(v));
                    Turn(d,v*47);Sprite(d,"crystal",-3,-8,6,16);d.Pop();d.Pop();
                }
                d.Pop();d.Pop();
            }
        }
        if(id==8){
            TidePool(d,b,t,1);
            Move(d,b.Right+9,b.Top-7);Turn(d,-16+9*Math.Sin(t*4));
            Sprite(d,"key",-11,-2,22,74);d.Pop();d.Pop();
            Glow(d,cx+21,b.Top-14,90,25,"72FFAF52");Flare(d,cx+19,b.Top-16,9+3*Math.Sin(4*t),"FFEFC4");
        }
        for(int j=0;j<33;j++){
            double u=Frac(Rand(j)+t*(.09+.115*Rand(j+1))),r=Rand(j+20),x=(j%2==0?b.Left:b.Right)+(j%2==0?-1:1)*(14+r*36+9*Math.Sin(7*u+j));
            double y=b.Y-49+(id==8?u:1-u)*(b.Height+98);
            d.PushOpacity(Math.Sin(Pi*u));
            if(id==8){
                Move(d,x,y);Turn(d,u*545+71*j);
                d.DrawEllipse(B(j%2==0?"FFBAAE":"FFE193"),null,new Point(),2+3*r,.8+r);
                d.Pop();d.Pop();
            }else if(j%7==0)Flare(d,x,y,4,Accent[id]);
            else Dot(d,j%3==0?Accent[id]:Hot[id],x,y,.5+1.25*r);
            d.Pop();
        }
    }
    static void Slider(DrawingContext d,double x,double y,double angle){
        Move(d,x,y);Turn(d,angle);
        Sprite(d,"grip",-19,-19,38,62);Flare(d,5,-9,7,"FFF3BC");
        d.Pop();d.Pop();
    }
    static void ZipBody(DrawingContext d,Rect b,double q,double t){
        double w=b.Width/2+11,h=b.Height+22,walk=1.37*Ease(.10,.95,q),cx=MidX(b),reach=Ease(0,.21,q);
        double y=b.Top-11;
        Func<double,double> gap=v=>4+(w-4)*Ease(0,.37,walk-v);
        if(q<1){
            var path=new StreamGeometry();
            using(var g=path.Open()){
                g.BeginFigure(new Point(cx-gap(0),y),true,true);
                for(int j=0;j<=72;j++)g.LineTo(new Point(cx-gap(j/72.0),y+h*j/72.0),true,false);
                for(int j=72;j>=0;j--)g.LineTo(new Point(cx+gap(j/72.0),y+h*j/72.0),true,false);
            }
            path.Freeze();
            // The fabric ends at the last pair of teeth, even while the
            // track itself is growing or being drawn back up.
            RectClip(d,cx-w,y,w*2,h*reach);
            d.PushClip(path);d.PushOpacity(1-Ease(.885,.999,q));
            Sprite(d,"stars",cx-w,y,w*2,h);Glow(d,cx,y+walk*h-123,w*1.5,36,"90E089FD");
            d.Pop();d.Pop();d.Pop();
        }
        int rows=Math.Max(2,(int)Math.Ceiling(h/8));
        for(int s=-1;s<=1;s+=2){
            var track=new StreamGeometry();
            using(var g=track.Open()){
                g.BeginFigure(new Point(cx+s*gap(0),y),false,false);
                for(int j=1;j<=rows;j++){
                    double u=reach*j/rows;
                    g.LineTo(new Point(cx+s*gap(u),y+h*u),true,false);
                }
            }
            track.Freeze();
            d.DrawGeometry(null,P("100B23",25),track);d.DrawGeometry(null,P("4B3974",19),track);
            d.DrawGeometry(null,P("E7B959",5),track);
            double run=0;
            for(int j=0;j<rows;j++){
                double v=reach*j/rows,dx=s*(gap(v+reach/rows)-gap(v)),dy=h*reach/rows,n=Math.Sqrt(dx*dx+dy*dy);
                while(run<n){
                    Move(d,cx+s*gap(v)+dx*run/n,y+h*v+dy*run/n);Turn(d,-Math.Atan2(dx,dy)*180/Pi);
                    Scale(d,-s,1);Sprite(d,"zip",-3,s<0?-4:-.4,13,7.7);
                    d.Pop();d.Pop();d.Pop();run+=8.2;
                }
                run-=n;
            }
        }
        for(int j=0;j<2;j++){
            double a=gap(j),v=j==0?b.Top-22:b.Bottom+2;
            if(a<8)continue;
            R(d,"251937",cx-a-4,v,a*2+8,20,3);
            for(double x=cx-a+6;x<cx+a-5;x+=12)Diamond(d,x,v+10,5,"8667B4","F3C877");
            Line(d,"E8AF54",1.4,cx-a,v+1,cx+a,v+1);
            Line(d,"FFED9A",1.2,cx-a,v+19,cx+a,v+19);
        }
        if(q<1){
            double slide=Ease(1,1.37,walk),x=cx+slide*(w-33),v=y+h*Math.Min(walk,reach);
            for(int i=0;i<22;i++){
                double a=Frac(i*.618+t*3.8);
                Dot(d,i%2==0?"FFE785":"FFF8DA",x+(i%2==0?1:-1)*a*Rand(i)*47,v-(26+Rand(2*i)*51)*a,(1-a)*1.5);
            }
            Slider(d,x,v,Mix(-12+23*Math.Sin(walk*13),24,slide)+4*Math.Sin(t*5));
        }
    }
    static void CastleEntry(DrawingContext d,Rect b,double q,double t){
        double space=1-Math.Pow(1-Ease(.005,.345,q),3),w=b.Width,h=b.Height;
        double cx=MidX(b),cy=MidY(b);
        RectClip(d,cx-w*.5*space,cy-h*.5*space,w*space,h*space);
        if(q<.584){
            R(d,"240916",b.X,b.Y,w,h);
            double travel=Ease(.02,.685,q)*3.6;
            for(int j=11;j>=0;j--){
                double u=j-travel;if(u< -1.5)continue;
                double k=Math.Pow(.648,u)*Math.Max(w/225,h/460);
                Move(d,cx-Math.Min(27,w*.1)*Math.Cos(u+t),cy-.06*h);
                Turn(d,-25+12*Ease(.04,.53,q)+8*Math.Sin(u*1.42));Scale(d,k,k);
                Sprite(d,"gallery",-220,-282,440,564);
                d.Pop();d.Pop();d.Pop();
            }
        }
        double gap=w*.5*(1-Ease(.315,.506,q)+Ease(.603,.928,q));
        if(gap<w*.5){
            Sprite(d,"panel",cx-w*.5-gap-.45,b.Y,w*.5+1,h);
            Move(d,cx+gap,0);Scale(d,-1,1);Sprite(d,"panel",-w*.5-.45,b.Y,w*.5+1,h);d.Pop();d.Pop();
        }
        d.Pop();
    }
    // One renderer process per mirror. A lone device keeps both colours.
    internal static int PairSide;
    static void Rings(DrawingContext d,Rect b,double t,double q){
        double k=Ease(0,.207,q),settle=Ease(.86,1,q),w=b.Width/2+15,cx=MidX(b);
        for(int s=-1;s<=1;s+=2){
            double y=s<0?b.Top-11:b.Bottom+11,h=33-17*settle;
            bool orange=PairSide==2||(PairSide==0&&s<0);
            string col=orange?"FF8A1D":"14B9FF",pale=orange?"FFE9AB":"ABEFFF";
            Move(d,cx,y);Scale(d,k,k);
            Glow(d,0,0,w+48,h+33,"65"+col);
            var center=new Point(0,0);
            d.DrawEllipse(B("ED031526"),P("66"+col,14),center,w,h);
            d.DrawEllipse(null,P(col,5),center,w,h);d.DrawEllipse(null,P("FBFBFF",1.8),center,w,h);
            for(int j=0;j<6;j++)d.DrawEllipse(null,P("77"+col,.75),center,w*(.76+.036*j),h*(.48+.075*j));
            for(int j=0;j<63;j++){
                double a=s*t*(1.65+Rand(j+100))+j*2.4,z=Frac(.9*t+Rand(j)),sn=Math.Sin(a),cs=Math.Cos(a);
                double x=(w+11*z)*cs,y1=h*sn+(j%2==1?1:-1)*z*z*23;
                Line(d,j%4==0?pale:col,j%3==0?1.35:.74,x,y1,x-sn*9,y1+cs*2);
            }
            d.Pop();d.Pop();
        }
    }
    static void TwinEntry(DrawingContext d,Rect b,double q,double t,Action shell){
        double h=b.Height,w=b.Width,cx=MidX(b),f=Ease(.62,.951,q);
        if(f>0){
            RectClip(d,b.Left-21,b.Top-18,w+42,h+36);
            Move(d,0,(f-1)*(h+16));shell();d.Pop();d.Pop();
            RectClip(d,b.X,b.Y,w,h);
            if(f<1){
                double line=b.Y+f*h;
                Glow(d,cx,line,w,.085*h,"D380E9FF");
                Line(d,"AAFAFF",2,b.X,line,b.Right,line);
            }
            d.Pop();
        }
        Rings(d,b,t,q);
        if(q>.119&&q<.712){
            RectClip(d,b.X,b.Top-10,w,h+20);
            double z=Clamp01((q-.118)/.539),size=Math.Min(114,Math.Min(w*.49,h*.49))*Ease(.12,.244,q)*(1-Ease(.605,.71,q));
            for(int j=0;j<2;j++){
                double y=b.Top-10+(2.07*z*z-j)*(h+20);
                if(y>b.Bottom+112||y<b.Top-112)continue;
                Move(d,cx,y);
                bool ice=PairSide==1||(PairSide==0&&y>MidY(b));
                string col=ice?"49C8FF":"FFA63A";
                Glow(d,0,0,size,size,"9A"+col);
                for(int i=-3;i<=3;i++)Line(d,"62"+col,1.4,i*size*.084,0,i*size*.084,-size*(.5+Rand(i)));
                Turn(d,z*166-20);Sprite(d,ice?"blue":"orange",-size/2,-size/2,size,size);
                d.Pop();d.Pop();
            }
            d.Pop();
        }
    }
    static void EyeEntry(DrawingContext d,Rect b,double q,double t){
        double cx=MidX(b),cy=MidY(b),open=Ease(.11,.292,q),apart=Ease(.358,.862,q);
        double k=Math.Min(b.Width+110,b.Height+105)/350*Ease(.005,.22,q);
        Move(d,cx,cy);
        d.PushOpacity(1-Ease(.5,.84,q));
        Turn(d,t*17);Sprite(d,"dial",-226*k,-226*k,452*k,452*k);d.Pop();
        Sprite(d,"eye",-145*k,-72*k*open,290*k,144*k*open);d.Pop();
        double w=Mix(10*k,b.Width/2+5,apart),h=Mix(44*k*open,b.Height/2+4,apart);
        double r=Math.Max(1,Math.Min(w,h)*(1-apart));
        d.PushOpacity(1-Ease(.851,.955,q));
        d.DrawRoundedRectangle(B("0C0710"),P("FF4B27",2),new Rect(-w,-h,2*w,2*h),r,r);
        d.Pop();
        if(apart>0&&apart<1){
            d.PushOpacity(Ease(0,.32,apart)*(1-Ease(.78,1,apart)));
            for(int s=-1;s<=1;s+=2)for(int j=-2;j<=2;j++){
                double v=1-.16*Math.Abs(j);
                Move(d,s*w,j*h*.355+6*Math.Sin(5*t+s+j));Scale(d,s*v,Math.Min(1,h/135));Turn(d,-8*j+6*Math.Cos(5*t+j+s));
                Poly(d,"08060F","D83D2B",1.5,116,5,52,-23,25,-26,-12,-19,-29,2,-25,14,-2,-4,38,0,75,16);
                d.Pop();d.Pop();d.Pop();
            }
            d.Pop();
        }
        d.Pop();
    }
    static void BreakGlass(DrawingContext d,Rect b,double q,double t){
        var pane=b;pane.Inflate(8,8);
        var c=new Point(MidX(b)+.09*b.Width,MidY(b)-.13*b.Height);
        var ring=new List<Point>();var inner=new List<Point>();
        int n=0;
        for(int k=0;k<4;k++){
            int count=(k%2==0)?5:8;
            for(int j=0;j<count;j++){
                double u=(j+(j==0?0:.58*Rand(j+k*70)))/count;
                Point v=new Point(k==0?pane.Left+u*pane.Width:k==1?pane.Right:k==2?pane.Right-u*pane.Width:pane.Left,
                    k==0?pane.Top:k==1?pane.Top+u*pane.Height:k==2?pane.Bottom:pane.Bottom-u*pane.Height);
                ring.Add(v);inner.Add(c+(v-c)*(.19+.51*Rand(4+j*6+k)));n++;
            }
        }
        double k0=Ease(0,.193,q),crack=Ease(.12,.436,q);
        d.PushTransform(new ScaleTransform(k0,k0,MidX(b),MidY(b)));
        if(q<.361)d.DrawImage(Part("mirror"),pane);
        for(int i=0;i<n;i++){
            int j=(i+1)%n;
            Chip(d,pane,c,c,inner[i],inner[j],3*i,q);
            Chip(d,pane,c,inner[i],inner[j],ring[i],3*i+1,q);
            Chip(d,pane,c,ring[i],inner[j],ring[j],3*i+2,q);
        }
        double flash=Math.Sin(Pi*crack);
        if(flash>.01){Glow(d,c.X,c.Y,170*flash,170*flash,"BFC2B7FF");Flare(d,c.X,c.Y,37*flash,"FFFEFF");}
        d.Pop();
    }
    static readonly string[] chipColors={"F5C2FF","8AB8FF","56E8FA","D391FF","FFFFFF"};
    static void Chip(DrawingContext d,Rect pane,Point hit,Point a,Point b,Point c,int i,double q){
        double r=Rand(i+82),depart=Ease(.36+.19*r,.79+.19*r,q);
        if(depart>=1)return;
        Point p=new Point((a.X+b.X+c.X)/3,(a.Y+b.Y+c.Y)/3);
        Vector v=p-hit;
        if(v.Length>0)v.Normalize();
        double angle=depart*(Rand(i+96)-.5)*225,k=1-.7*depart;
        string color=chipColors[i%5];
        d.PushOpacity(1-Ease(.47,1,depart));
        Move(d,v.X*depart*(80+164*r),v.Y*depart*(122+163*r));
        d.PushTransform(new RotateTransform(angle,p.X,p.Y));
        d.PushTransform(new ScaleTransform(k*Math.Cos(depart*(1+Rand(i+9)*7)),k,p.X,p.Y));
        var tri=new StreamGeometry();
        using(var ctx=tri.Open()){
            ctx.BeginFigure(a,true,true);ctx.LineTo(b,true,false);ctx.LineTo(c,true,false);
        }
        tri.Freeze();
        double fracture=Ease(.105+.16*r+i%3*.055,.31+.08*r+i%3*.037,q);
        if(q>=.361){
            d.PushClip(tri);
            d.DrawImage(Part("mirror"),pane);d.Pop();
        }
        if(fracture>0){
            d.PushOpacity(fracture);
            d.DrawGeometry(B((r>.65?"8D":"27")+color),P(color,1.25),tri);
            Line(d,"99FFFFFF",.75,a.X,a.Y,b.X,b.Y);d.Pop();
        }
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
    static void TidePool(DrawingContext d,Rect b,double t,double k){
        if(k<=0)return;
        double w=b.Width/2+13;
        Move(d,MidX(b),b.Bottom+13);Scale(d,k,k);
        Glow(d,0,0,w+58,47,"AA428BC5");
        d.DrawEllipse(Grad("114898BD","8A7AD6DF",50),null,new Point(),w+39,17);
        Glow(d,0,0,w*.66,23,"B5FFE5BC");
        for(int j=0;j<79;j++){
            double r=Rand(j*3+112),x=(Rand(j+7)-.5)*(w+33)*1.86*(1-r*.58)+Math.Sin(t*2.1+r*17)*9,y=r*r*46+Math.Sin(t*3+j)*2;
            Line(d,Math.Abs(x)<36?"CFFFC891":j%2==0?"8BE4F7FB":"9984A7BA",.6+.51*(j%3),x,y,x+4+Rand(j+12)*23,y);
        }
        for(int i=0;i<4;i++){
            double f=Frac(t*.55+i*.25);
            d.PushOpacity(Math.Sin(Pi*f));
            d.DrawEllipse(null,P(i==1?"FBE2BC":"B4DCEA",1.2),new Point(),w-14+f*71,7+34*f);d.Pop();
        }
        d.Pop();d.Pop();
    }
    static readonly BitmapSource[] slats=new BitmapSource[72];
    static void SeaEntry(DrawingContext d,Rect b,double q,double t){
        double rise=1-Math.Pow(1-Ease(.04,.297,q),3),swing=Ease(.318,.923,q);
        double y=b.Bottom-rise*b.Height,w=b.Width*Math.Cos(swing*Pi/2),z=Math.Sin(swing*Pi/2);
        double x=b.Left,span=w/(1+z);
        if(q<.32){
            TidePool(d,b,t,Ease(0,.28,q)*(1-Ease(.19,.312,q)));
            R(d,"FFE1AA",x-10,y-4,b.Width+20,6);
        }
        RectClip(d,x,y,b.Width,b.Bottom-y);
        if(z<=.001)d.DrawImage(Part("wood"),b);
        else if(swing<1){
            // A perspective projection of a rigid hinged door. Each crop
            // shares the same frozen image. No screen pixels are sampled.
            for(int i=0;i<slats.Length;i++){
                if(slats[i]==null){
                    slats[i]=new CroppedBitmap(Part("wood"),new Int32Rect(i*6,0,6,888));slats[i].Freeze();
                }
                double u=i/(double)slats.Length,v=(i+1)/(double)slats.Length;
                double x1=w*u/(1+z*u),x2=w*v/(1+z*v),h=b.Height/(1+z*u*.39);
                d.DrawImage(slats[i],new Rect(x+x1,MidY(b)-h/2,x2-x1+.75,h));
            }
            double hh=b.Height/(1+z*.39);
            R(d,"F1CE99",x+span-2*z,MidY(b)-hh/2,4*z,hh);
            double flare=Math.Sin(Pi*swing);
            Glow(d,x+span,MidY(b),130*flare,b.Height*.61,"A9FFF7B8");
            Glow(d,x+span,MidY(b),21*flare,b.Height*.45,"A8FFFCEC");
        }
        if(swing<.96){
            Move(d,x+w*.866/(1+z*.866),MidY(b)+4);Turn(d,12*Math.Sin(3.5*t)-22*Math.Sin(Pi*swing));
            Line(d,"CB3824",2,0,0,1,30);Diamond(d,0,30,6,"BA3517","FFE698");
            for(int j=-3;j<=3;j++)Line(d,j%2==0?"FF8846":"DC3A27",1.6,0,35,j*1.28+4*Math.Sin(t*3),57+3*Math.Cos(j));
            d.Pop();d.Pop();
        }
        d.Pop();
    }
    internal static bool DrawOpening(DrawingContext d,Rect b,int id,double t,Action shell,double exit=-1){
        t=Math.Max(0,t);
        if(id>=9)return ReelOpening(d,b,id,t,shell);
        if(HasCurtain(id))return LegacyEntry(d,b,id,t,shell,exit);
        if(t>=ShowTime){shell();Paint(d,b,id,t,false,true);return true;}
        double q=Clamp01(t/ShowTime);
        if(q<=0)return false;
        RectClip(d,b.X-Pad,b.Y-Pad,b.Width+2*Pad,b.Height+2*Pad);
        d.PushOpacity(Ease(0,.082,q));
        if(id==2)ZipBody(d,b,q,t);
        else if(id==4)TwinEntry(d,b,q,t,shell);
        else{
            if(id==3)CastleEntry(d,b,q,t);
            if(id==5)EyeEntry(d,b,q,t);
            if(id==6)BreakGlass(d,b,q,t);
            if(id==8)SeaEntry(d,b,q,t);
            double opacity=id==3?Ease(.15,.45,q):id==5?Ease(.65,.91,q):id==6?Ease(.51,.85,q):Ease(.195,.315,q);
            if(opacity>0){
                d.PushOpacity(opacity);shell();Paint(d,b,id,t,false,true);d.Pop();
            }
        }
        d.Pop();d.Pop();
        return t>=Duration(id);
    }
}
