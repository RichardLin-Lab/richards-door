using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static partial class PortalArt {
    // Calligraphy painted on the marker.
    static void Rune(DrawingContext d,double glow){
        Cel(d,"141019","0B0B0E",1,"M-75 -12 L-52 -16 -54 -4 -59 0 -63 -6 -59 -4 -58 -12 -65 -11 Q-65 -1 -76 0 L-69 -10 -73 -9 Z M-75 12 L-70 3 -71 14Z M-67 0 Q-68 13 -60 13 L-55 9 Q-64 10 -63 3Z M-62 0 L-56 2 -56 6 Z M-53 0 L-47 8 -52 6Z M-44 -11 L-20 -16 -21 -12Z M-42 -8 L-39 -6 -39 -3 -44 -5Z M-34 -8 L-31 -5 -33 -2 -36 -6Z M-26 -8 L-22 -8 -28 -3Z M-45 2 L-43 -3 -16 -6 -18 0 -21 -2 -40 0 -44 6 Z M-36 1 L-27 4 -24 1 -23 5 -32 6 -34 4 -41 9 Z M-37 8 L-22 6 -29 11 -17 14 -23 16 -33 12 -47 16 -38 10 -31 9Z M-8 -13 L0 -9 0 -6 -7 -8Z M-11 -2 Q-1 -1 9 -6 L12 -3 -1 7 -5 6 3 0 -9 2 Z M-14 15 Q-12 2 -3 6 Q6 12 19 10 L13 15 Q4 15 -6 9 Z M23 -3 L34 -16 44 -8 41 -5 35 -12 29 -4 39 -7 40 -4 24 0 Z M24 2 L43 -2 43 6 25 9Z M29 10 L33 11 24 16Z M38 8 L44 13 37 12Z M48 -9 L52 -11 51 5 49 7Z M57 -15 L61 -16 60 13 55 16 50 10 56 11Z");
        if(glow>.01){
            d.PushOpacity(glow);Line(d,"FFDE8C",1.1,-76,18,66,16);d.Pop();
        }
    }
    static void Kunai(DrawingContext d,double light){
        // Original cel illustration. Registration point stays glued to the fracture.
        Cel(d,"3C4050","07080E",3,"M0 0 L-69 -14 Q-67 -32 -42 -58 Q-88 -47 -100 -15 L-111 -11 -111 11 -100 15 Q-88 47 -42 58 Q-67 32 -69 14 Z");
        Cel(d,"9097A3",null,0,"M-2 0 L-91 0 -100 -14 Q-88 -42 -47 -55 Q-68 -35 -70 -13Z");
        Cel(d,"E6EFF6",null,0,"M-1 0 L-72 -10 Q-75 -32 -44 -56 Q-68 -31 -68 -14Z M-100 14 Q-87 48 -43 58 Q-87 40 -100 14Z");
        Cel(d,"161824",null,0,"M-97 -9 L-71 -1 -4 0 -71 10 -62 28 -89 18Z M-89 -6 L-79 -28 -59 -44 -70 -10Z");
        Line(d,"BFC6D4",1,-86,-5,-13,0);
        Ring(d,-256,0,20,"080911",13);Ring(d,-256,0,20,"434450",8);Ring(d,-256,0,23,"91979E",1.2);
        R(d,"10121A",-239,-11,142,22,6);
        for(int i=0;i<2;i++)for(int q=0;q<4;q++){
            double x=-238+i*126+q*4;R(d,"626573",x,-12,2.6,24,1);R(d,"B5B7C0",x,-11,2.6,5);
        }
        R(d,"15121A",-225,-19,116,38,6);R(d,"B48758",-222,-17,110,34,5);
        R(d,"E8C58D",-222,-16,110,26,5);R(d,"FFF3CE",-220,-15,106,3,1);
        At(d,-162,0,.706,0);Rune(d,light);d.Pop();
        if(light>.01){
            d.PushOpacity(light);
            Cel(d,null,"FFF6BD",2.3,"M-225 -15 L-111 -15 M-99 -15 Q-89 -45 -42 -58 Q-68 -30 -69 -14 L0 0 -69 14 M-220 16 L-112 16");
            Glow(d,-66,-12,43,9,"DEF8FFFF");Glow(d,-45,-55,20,16,"E5FFF8DC");d.Pop();
        }
    }
    // The tip is the pivot through hit-stop. Only the painted surface shakes.
    // 48 kHz soundtrack: metal pass, whip, impact and warp.
    internal const double Contact=10.0/60, BlinkCue=1.218;
    internal static double DropRemaining(double time){return 1-Clamp01(time/Contact);}
    static void Impact(DrawingContext d,double age,double r){
        double crack=1-Math.Exp(-age*66),shock=1-Math.Exp(-age*24);
        var rand=new Random(917);
        double after=1-Ease(.052,.265,age);
        d.PushOpacity(.32+.68*after);
        Glow(d,0,0,r*.97,r*.97,"A8FF8F05");
        At(d,0,0,r/150,0);
        for(int k=0;k<15;k++){
            double length=crack*rand.Next(92,305);
            At(d,0,0,1,24*k+rand.Next(-9,10));
            double x=0,y=0;
            for(int j=1;j<=6;j++){
                double dx=j*length/6,dy=rand.Next(-12,13)*crack;
                Poly(d,"30150D",null,0,x,y-6.0/j,dx,dy,x,y+1.5/j);
                Line(d,j<4?"FFF3AD":"DEFCB62C",j<3?1.6:.77,x,y,dx,dy);
                if(j==2||j==4){
                    int sign=rand.Next(2)*2-1;
                    Poly(d,"F9E3A0",null,0,dx-2,dy,dx+14,dy+sign*18,dx+34,dy+sign*23,dx+14,dy+sign*16,dx,dy);
                }
                x=dx;y=dy;
            }
            d.Pop();
        }
        if(after>0){
            d.PushOpacity(after);
            for(int j=0;j<52;j++){
                double a=j*2.4,dist=shock*rand.Next(38,194);
                double size=rand.Next(4,19)*(1-shock*.66);
                At(d,dist*Math.Cos(a),dist*Math.Sin(a)+age*age*330,size*.15,a*57.3+age*260);
                Poly(d,j%4==1?"FFF7BC":"284159","160D19",.69,-5,-2,1,-4,9,1,-2,3);
                Poly(d,j%3==2?"FFFFFF":"F7A938",null,0,-5,-2,1,-4,9,1,1,-2);d.Pop();
            }
            d.PushOpacity(1-shock);
            Ring(d,0,0,shock*134,"FFF6C2",7);Ring(d,0,0,shock*146,"FFBB30",1.6);d.Pop();
            FlashLines(d,0,0,260,.42*crack,"FFE57C",82);
            d.Pop();
        }
        Glow(d,0,0,83,83,"FFFFAD0A");Flare(d,0,0,30,"FFFFCE");
        d.Pop();
        d.Pop();
    }
    // One throw per opening. Hold the normalised target through resizes
    // and through the short pause while the native surface becomes ready.
    static readonly Random toss=new Random(Guid.NewGuid().GetHashCode());
    internal static double HitX=.663,HitY=.413;
    internal static void NextLanding(){
        HitX=.20+.60*toss.NextDouble();
        HitY=.25+.22*toss.NextDouble();
    }
    static void BlinkSeal(DrawingContext d,Rect b,double t,double u){
        double w=b.Width,h=b.Height,r=Math.Min(w,h),px=b.Left+HitX*w,py=b.Top+HitY*h;
        double age=Math.Max(0,t-Contact);
        double lean=HitX>.5?1:-1,angle=90-lean*29;
        double size=Math.Min(r*.73,Math.Min(h*.50,(h*HitY+60)/.92))/282;
        if(t<BlinkCue){
            // Linear from the first sample, irrespective of frame rate.
            double fall=DropRemaining(t)*(h*HitY+46);
            double cx=px-fall*.5543*lean,cy=py-fall;
            double kick=Math.Exp(-age*34)*Math.Sin(age*126);
            double flash=Ease(BlinkCue-.084,BlinkCue,t);
            d.PushOpacity(1-Ease(BlinkCue-.034,BlinkCue,t));
            if(t<Contact){
                At(d,cx,cy,size,angle);
                Glow(d,-124,0,208,43,"70FFA826");
                Cel(d,"ACFFFCC0",null,0,"M-7 0 L-377 -6 -243 1 -523 10Z M-55 -55 L-317 -50 -71 -50 Z M-55 55 L-394 54 -85 49Z");
                Cel(d,null,"EFFFC94A",1.5,"M-184 31 L-425 34 M-157 -33 L-547 -37");d.Pop();
            }else{
                At(d,px,py,1,0);Impact(d,age,r*.245);d.Pop();
            }
            // Translation only in flight. The very short elastic deflection
            // on contact pivots around the embedded point, not the centre.
            At(d,cx,cy,size,angle-lean*4.7*kick);
            if(age>0){RectClip(d,-305,-86,305,172);d.PushTransform(new TranslateTransform(16,0));}
            Kunai(d,Math.Max(flash,1-.72*Ease(.025,.205,age)));
            if(age>0){d.Pop();d.Pop();}
            d.Pop();
            if(age>0){
                double glint=Math.Max(1-Ease(.04,.22,age),flash);
                Glow(d,px,py,r*(.06+.25*glint),2,"FFFFDA75");
            }
            d.Pop();
        }
        BlinkLight(d,b,Ease(BlinkCue-.06,BlinkCue,t),u);
    }
    static void BlinkLight(DrawingContext d,Rect b,double rise,double leave){
        if(rise<.001||leave>=1)return;
        double x=b.Left+b.Width*HitX,y=b.Top+b.Height*HitY,r=Math.Min(b.Width,b.Height);
        double f=rise*(1-leave);
        d.PushOpacity(f);
        Glow(d,x,y,r*(.4+rise*.54),r*.55,"CEFF9F0B");
        Glow(d,x,y,r*.37,r*.37,"FFFFD057");
        Glow(d,x,y,r*.8,4.5,"FFFFFFDA");
        Glow(d,x,y,4,r*1.04,"FFFFE589");
        Flare(d,x,y,r*.189,"FFFFF1");
        for(int j=0;j<23;j++){
            double a=j*137.5,k=Rand(j+3);
            At(d,x,y,r*.005,a);
            double head=14+k*55+92*leave;
            Poly(d,j%3==0?"FFF2B3":"FFBC29",null,0,head,0,head+51*k,-1.18,head+110*k,0);
            d.Pop();
        }
        d.Pop();
    }
    // Small, irregular ink ligatures. Local X is the writing direction.
    // Keep the drawing continuous as it turns around the circular inscription.
    static readonly string[] ligatures={
        "M-1 0 Q2 -1 4 -6 L6 -3 4 1 Q9 -5 11 -1 L7 5 8 1 1 4Z M8 3 L13 -2 12 1Z",
        "M-1 1 Q6 -8 8 -4 Q11 -1 5 2 Q9 3 13 -1 Q9 7 3 4 L2 1 Q8 -2 5 -3Z M6 0 Q3 -2 1 1Z",
        "M-1 1 L4 -4 4 -1 1 1 6 -1 8 -6 10 -5 7 2 13 -1 8 5 5 4 5 1 0 3Z M4 3 L2 7 1 5Z",
        "M-1 0 L3 -3 4 1 8 -5 Q6 3 13 -1 L8 4 5 2 4 6Z M-1 -3 L3 -7 3 -5Z",
        "M-1 1 Q2 -5 6 -4 Q9 -2 5 1 Q4 4 13 -1 Q11 3 5 5 Q-1 4 4 -2Z M8 -6 L12 -5 9 -3Z",
        "M-1 -1 L3 -2 6 3 9 -6 11 -4 Q9 0 13 1 L8 2 5 6 1 1Z M2 -5 L6 -3 6 0Z",
        "M-1 0 Q1 -2 6 -3 L4 2 Q7 -2 13 0 L6 2 3 6 1 4 2 0Z M5 -4 L9 -7 12 -5Z",
        "M-1 0 L7 -5 6 -2 2 1 11 -2 9 1 13 0 Q9 4 3 5 L6 1 0 3Z",
        "M-1 -1 C4 -1 9 -7 10 -3 Q11 0 7 2 L13 0 7 5 4 2 8 -2 3 1Z M2 2 L4 7 1 4Z",
        "M-1 1 L4 -4 5 0 9 -2 8 -6 12 -4 10 -1 13 1 7 2 5 6 2 5 3 1Z",
        "M-1 1 Q0 -1 4 -1 L2 -5 Q8 -4 6 1 Q8 -2 13 0 Q7 1 6 6 L3 4 3 1Z M10 2 L13 6 9 5Z",
        "M-1 0 L3 -3 7 2 9 -4 10 0 13 -1 10 3 8 2 6 6 2 0Z M5 -4 L8 -7 7 -2Z",
        "M-1 0 Q2 0 3 -4 C6 -11 11 -6 8 -1 Q7 2 13 0 Q7 6 5 2 Q4 1 6 -3 C4 -2 3 5 -1 0Z",
        "M-1 0 C4 -10 11 -5 7 0 Q4 4 13 -1 Q11 5 6 5 Q1 4 4 -2Z M0 2 L3 6 1 7Z",
        "M-1 -1 C4 1 2 -7 7 -6 Q10 -6 8 -2 Q5 -4 5 0 Q8 -2 13 0 Q9 0 6 4 Q3 7 2 1Z",
        "M-1 0 Q4 -2 3 -5 C9 -2 1 6 8 2 Q7 -3 10 -4 Q8 -1 13 0 Q10 1 9 4 C4 9 1 4 2 0Z",
        "M-1 1 Q2 -1 1 -3 C-1 -7 6 -6 6 -2 C6 2 9 -2 8 -5 Q12 -4 10 0 L13 0 Q5 7 4 1 Q3 -5 -1 1Z",
        "M-1 -1 Q4 3 4 -3 Q5 -6 8 -5 Q6 1 13 -1 C9 3 8 3 6 1 Q1 8 -1 -1Z M7 3 L9 7 6 6Z",
        "M-1 0 C1 -1 7 -7 9 -4 Q10 -2 6 1 Q11 -1 13 0 Q10 1 8 4 L6 3 Q1 5 4 0 Q9 -4 -1 0Z",
        "M-1 0 Q1 -2 4 1 C2 -6 8 -8 9 -3 Q8 -4 6 -3 Q5 1 8 0 Q14 -3 12 2 C8 -1 8 6 4 4 Q3 1 -1 0Z"
    };
    static readonly double[] inkLengths={209,231,257,282,314,352,397};
    static Geometry[] SealInk(){
        // One compact badge, one ring and seven lengths of handwriting.
        // All live rays run at least a second full radius beyond the ring.
        var ink=new Geometry[16+8*inkLengths.Length];
        var glyphs=Array.ConvertAll(ligatures,ReelPath);
        var rng=new Random(167);
        for(int i=0;i<ink.Length;i++){
            bool around=i>=8&&i<16;
            var group=new GeometryGroup{FillRule=FillRule.Nonzero};
            double end=around?100*Pi/4:(i<8?145:inkLengths[i/8-2])-rng.Next(6);
            double s=around?0:6;
            int last=-1;
            while(s<end-.8){
                double advance=around?7.6+rng.NextDouble()*6:8.4+rng.NextDouble()*8;
                if(end-s<advance+5)advance=end-s;
                int index;
                do{index=rng.Next(10)<4?rng.Next(12):rng.Next(12,ligatures.Length);}while(index==last);
                last=index;
                var glyph=glyphs[index].Clone();
                double a=around?(s+advance*.5)/100:0;
                double x=around?100*Math.Cos(a):s+advance*.5;
                double y=around?100*Math.Sin(a):1.2*Math.Sin(s*.102+i)+2.05*Math.Sin(s*.044+i)*Ease(104,177,s);
                double weight=(.72+.39*rng.NextDouble())*(around?1:s<40?1.24:s>119?1.08-.56*Ease(end-56,end,s):1);
                var m=Matrix.Identity;
                m.Translate(-6,0);
                m.Scale(advance/12.4,weight*(rng.Next(2)==0?-1:1));
                m.Rotate((around?a*180/Pi+90:0)+rng.Next(-10,11));
                m.Translate(x,y);
                glyph.Transform=new MatrixTransform(m);
                group.Children.Add(glyph);
                s+=advance;
            }
            group.Freeze();ink[i]=group;
        }
        return ink;
    }
    static readonly Geometry[] inkPaths=SealInk();
    // Available room measured along a ray in the local coordinate system.
    // The final 10 units cover pen width, nib, and a safe transparent gutter.
    internal static int InkReach(int i,double w,double h){
        if(w<=0||h<=0)return 0; // menu badge
        double a=(-5+45*i)*Pi/180;
        double room=Math.Min(w/Math.Abs(Math.Cos(a)),h/Math.Abs(Math.Sin(a)));
        for(int j=inkLengths.Length-1;j>0;j--)
            if(room>=inkLengths[j]+10)return j+1;
        return 1;
    }
    static void Stamp(DrawingContext d,double q,string color,double w=0,double h=0){
        var brush=B(color);
        // A fine rim only under the ink keeps it visible on dark desktops.
        Pen key=color=="0D0C11"?P("BAFFF2DC",1.46):P(color,1.55);
        for(int pass=0;pass<2;pass++){
            Pen outline=pass==0?key:null;
            for(int i=0;i<8;i++){
                At(d,0,0,1,-5+45*i);
                int extra=InkReach(i,w,h),index=extra==0?i:i+8*(1+extra);
                double finish=.684+.021*(i%3)+.038*extra;
                // Start all eight strokes together. Beyond the ring they finish
                // at different distances while the circular script closes.
                double end=extra==0?156:inkLengths[extra-1]+8;
                double v=q-.009*(i%4);
                double length=v<=.37?106*Ease(.0,.53,v)/Ease(.0,.53,.37):
                    106+(end-106)*(1-Math.Pow(1-Clamp01((v-.37)/(finish-.37-.009*(i%4))),1.44));
                if(length>0){
                    if(q<finish)RectClip(d,0,-16,length,32);
                    d.DrawGeometry(brush,outline,inkPaths[index]);
                    if(q<finish)d.Pop();
                }
                double sweep=Ease(.355+.012*(i%4),.723+.024*(i%4),q);
                if(sweep>0){
                    if(sweep<1)RectClip(d,54,-7,65,91*sweep);
                    d.DrawGeometry(brush,outline,inkPaths[i+8]);
                    if(sweep<1)d.Pop();
                }
                d.Pop();
            }
            At(d,0,0,Math.Max(.001,Ease(0,.155,q)),0);
            d.DrawGeometry(brush,outline,Ink("M-15 -2 Q-9 -13 2 -9 L3 -11 Q17 -6 10 0 Q17 5 10 9 L4 7 Q-4 13 -11 9 L-9 4 -16 6 -10 1Z M-6 0 Q-3 -8 4 -4 Q9 0 3 5 Q6 -2 0 -2 L1 3Z"));
            d.Pop();
        }
    }
    static readonly Geometry cloudShape=ReelPath("M -53 0 C-60 -16 -51 -28 -37 -29 C-33 -46 -12 -49 -2 -42 C12 -56 36 -45 36 -31 C59 -31 64 -4 53 5 C57 21 39 33 26 30 C17 46 -2 46 -13 39 C-22 49 -48 36 -44 21 C-58 20 -65 6 -53 0Z");
    static readonly Geometry cloudCap=ReelPath("M-53 0 C-59 -13 -51 -28 -37 -29 C-34 -45 -12 -49 -2 -42 C12 -56 36 -45 36 -31 C54 -32 60 -16 56 -3 Q49 -14 38 -10 C40 0 33 10 19 9 Q29 12 32 7 C28 22 7 25 0 17 C-7 34 -36 31 -36 15 Q-38 21 -36 24 C-52 22 -60 5 -53 0Z");
    static readonly Geometry cloudDetail=ReelPath("M -38 -13 Q -39 -28 -21 -29 Q -33 -27 -38 -13 M-11 -33 Q4 -45 13 -33 Q3 -40 -11 -33 M 6 -5 Q25 -14 31 0 Q23 -11 6 -5");
    static Geometry ReelPath(string text){var path=Geometry.Parse(text);path.Freeze();return path;}
    static void Puff(DrawingContext d,double x,double y,double size,double angle){
        if(size<.5)return;
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(angle));
        d.PushTransform(new ScaleTransform(size/46,size/46));
        d.DrawGeometry(B("B1A8AB"),null,cloudShape);
        d.DrawGeometry(B("FFFDF5"),null,cloudCap);
        d.DrawGeometry(B("DCD5D0"),null,cloudDetail);
        d.Pop();d.Pop();d.Pop();
    }
    // Envelope of overlapping tufts. Unlike an elliptical cut, the front
    // follows the travelling edge of each patch of smoke.
    static StreamGeometry CloudFront(double x,double y,double rx,double ry,double phase){
        var g=new StreamGeometry();
        using(var s=g.Open()){
            for(int j=0;j<140;j++){
                double a=j*(Pi/70),f=1+.068*Math.Sin(7*a+phase)+.074*Math.Cos(12*a-phase)+.041*Math.Cos(17*a+phase);
                Point p=new Point(x+rx*f*Math.Cos(a),y+ry*f*Math.Sin(a));
                if(j==0)s.BeginFigure(p,true,true);else s.LineTo(p,true,false);
            }
        }
        g.Freeze();return g;
    }
    // Let the ends run into the transparent margin without clipping them.
    internal static double InkScale(double side){return Math.Min(1.42*side,side+133)/432;}
    static void Summoning(DrawingContext d,Rect b,double t,double u){
        double side=Math.Min(b.Width,b.Height),x=MidX(b),y=MidY(b);
        double ink=Clamp01((t-.035)/1.17),burst=Ease(1.815,2.009,t);
        if(t<2.008&&ink>0){
            double size=InkScale(side);
            At(d,x,y,size,0);
            d.PushOpacity(1-Ease(1.895,2.007,t));
            Stamp(d,ink,"0D0C11",(b.Width*.5+71)/size,(b.Height*.5+71)/size);
            d.Pop();d.Pop();
        }
        if(burst>0)Smoke(d,b,burst,u);
    }
    static void Smoke(DrawingContext d,Rect b,double rise,double leave){
        if(rise<=0||leave>=1)return;
        double x=MidX(b),y=MidY(b),w=b.Width,h=b.Height,r=Math.Min(w,h);
        double swell=rise*rise*(1-.62*Ease(.03,.43,leave));
        // The body of the cloud extends beyond all four corners at handoff.
        // Its outer edge is made of overlapping moving puffs, never a pane.
        if(leave<.50){
            var g=new StreamGeometry{FillRule=FillRule.EvenOdd};
            using(var path=g.Open()){
                for(int j=0;j<128;j++){
                    double a=2*Pi*j/128,c=Math.Cos(a),s=Math.Sin(a);
                    double bulge=Math.Min(22,r*.07)*(1+.35*Math.Sin(13*a+rise*2)+.31*Math.Cos(17*a));
                    double round=Ease(.52,.991,rise)*(1-Ease(.03,.31,leave));
                    double f=swell/(1-round+round*Math.Max(Math.Abs(c),Math.Abs(s)));
                    Point pt=new Point(x+c*(w*.5+bulge)*f,y+s*(h*.5+bulge)*f);
                    if(j==0)path.BeginFigure(pt,true,true);else path.LineTo(pt,true,false);
                }
            }
            g.Freeze();
            d.PushClip(g);
            var cloud=new GeometryGroup{FillRule=FillRule.EvenOdd};
            cloud.Children.Add(g);
            if(leave>0)cloud.Children.Add(CloudFront(x,y,w*1.13*Ease(.035,.49,leave),h*1.13*Ease(.035,.49,leave),leave*2));
            d.DrawGeometry(B("E2E0E1"),null,cloud);d.Pop();
        }
        // Unequal delays and wind keep the exit from tracing the window.
        // Extra billows cover the four extremities only during the handoff.
        for(int j=0;j<24;j++){
            double v=Rand(j*56+18),rr=Rand(301+j);
            double k=Ease(0,.23+.58*rr,leave),f=Ease(.12,.83+.16*v,rise);
            if(k>=1||f<=0)continue;
            double sign=j%2==0?1:-1,side=j%4<2?1:-1;
            double px=sign*(.49-.30*Rand(17+j))*w,py=side*(.50-.17*Rand(34+j))*h;
            if(j<4){px=sign*w*.466;py=side*h*.479;}
            double sz=Math.Min(r*(.144+.128*v),70)*f*(1-k);
            double xx=px*f+(.5-rr)*k*r*.71,yy=py*f-(v+.42)*r*.35*k;
            double mx=w*.5+70-1.4*sz,my=h*.5+70-1.4*sz;
            if(Math.Abs(xx)>mx+29||Math.Abs(yy)>my+29)continue;
            Puff(d,x+Math.Min(mx,Math.Max(-mx,xx)),y+Math.Min(my,Math.Max(-my,yy)),sz,v*180+34*k);
        }
        var rand=new Random(72);
        for(int i=0;i<47;i++){
            double a=2.4*i,depth=rand.NextDouble(),v=rand.NextDouble();
            double p=Ease(.005,.76+.24*v,rise),k=Ease(v*.054,.625+.375*depth,leave);
            double dist=(.038+.51*depth)*p*(1-k)+k*(.44+.22*v);
            double xx=x+Math.Cos(a+.31*k)*dist*w,yy=y+Math.Sin(a+.31*k)*dist*h-.075*h*k;
            double size=Math.Min(112,r*(.156+v*.183))*p*(1-k);
            double mx=w*.5+69,my=h*.5+69;
            xx=x+Math.Max(-mx+size*1.35,Math.Min(mx-size*1.35,xx-x));
            yy=y+Math.Max(-my+size*1.35,Math.Min(my-size*1.35,yy-y));
            Puff(d,xx,yy,size,rand.Next(-60,60)+49*k+17*p);
        }
    }
    static void Iris(DrawingContext d,double angle){
        // Cel shading: thin dark limbus, a muted field of crimson and
        // three separated curved strokes with clear negative space.
        Dot(d,"100C13",0,0,100);
        d.DrawEllipse(Grad("792632","DE3D36",93),null,new Point(),91,91);
        Cel(d,"65F56A51",null,0,"M-79 34 Q-38 98 45 64 Q-27 121 -79 34Z");
        for(int i=0;i<3;i++){
            At(d,0,0,1,angle+120*i);
            Cel(d,"0E0910",null,0,"M-3 -12 Q49 -33 97 0 Q51 66 -9 58 Q31 52 51 16 Q23 22 -2 9Z");
            d.Pop();
        }
        Dot(d,"110A12",0,0,17);
        Dot(d,"C84542",0,0,11.8);
        Cel(d,"37FFF4D5",null,0,"M-61 -53 Q-44 -78 -13 -78 Q-44 -72 -61 -53Z");
    }
}
