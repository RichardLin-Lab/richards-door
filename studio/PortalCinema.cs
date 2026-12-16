using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static partial class PortalArt {
    // All times are relative to waveOut. The spoken cue sits between the
    // first metallic click and the onset of the spatial effect.
    internal const double WarpStart=1.235,KamuiCue=2.952;
    internal static int WarpStep(double t){
        return (int)Math.Round(10000*Clamp01((t-WarpStart)/(KamuiCue-WarpStart)));
    }
    internal static double WarpExitTime(double t){
        // The mesh already eases its radius. Drive it directly so the first
        // part of the close responds immediately, even on low refresh displays.
        double progress=Clamp01(t/.49);
        return WarpStart+(KamuiCue-WarpStart)*(1-progress);
    }
    // Closed, upper and lower lid curves share the two corners. Keep the
    // iris circular and let the lids uncover it with independent velocities.
    static StreamGeometry Aperture(double open,double lower,bool upperInk){
        var g=new StreamGeometry();
        using(var p=g.Open()){
            var inner=new Point(-173,48);
            var outer=new Point(174,-44);
            var a=new Point(-80-61*open,45-179*open);
            var b=new Point(93-45*open,47-181*open);
            p.BeginFigure(inner,true,true);
            p.BezierTo(a,b,outer,true,false);
            if(upperInk){
                p.QuadraticBezierTo(new Point(176,-29),new Point(166,-6+22*open),true,false);
                p.QuadraticBezierTo(new Point(173,-26),new Point(165,-38),true,false);
                p.BezierTo(new Point(b.X,b.Y+17),new Point(a.X+2,a.Y+12),inner,true,false);
            }else{
                p.BezierTo(new Point(93+68*lower,47+61*lower),new Point(-80+47*lower,45+60*lower),inner,true,false);
            }
        }
        g.Freeze();return g;
    }
    static void EyeShot(DrawingContext d,double x,double y,double span,double t,double exit=-1){
        if(t>=1.415||t<=.015)return;
        double open=Ease(.154,.469,t),lower=Ease(.199,.520,t);
        double focus=Ease(.45,.735,t);
        double snap=Math.Exp(-Math.Pow((t-.949)/.057,2));
        double scale=span*(.803+.151*Ease(.01,.48,t)+.104*focus+.087*snap)/384;
        double vanish=Ease(1.045,1.343,t);
        double turn=-82+94*Ease(.245,.706,t)+153*Ease(1.07,1.389,t);
        double dilation=(.435+.087*focus+.051*snap+.21*Ease(.99,1.169,t))*(1-.953*Ease(1.176,1.398,t));
        bool closing=exit>=0;
        double wipe=0,alpha=Ease(.02,.107,t)*(1-vanish);
        if(closing){
            if(exit<=.263||exit>=.855)return;
            double focusIn=Ease(.263,.486,exit);
            open=1-Ease(.555,.776,exit);
            lower=1-Ease(.605,.776,exit);
            wipe=Ease(.752,.855,exit);
            scale=span/384*(.18+.86*focusIn-.052*Ease(.58,.80,exit));
            turn=12-174*(1-focusIn);
            dilation=.545+.18*(1-focusIn)-.087*(1-open);
            alpha=Ease(.263,.402,exit)*(1-wipe);
        }
        var lid=Aperture(open,lower,false);
        At(d,x,y,scale,0);
        d.PushOpacity(alpha);
        if(wipe>0)RectClip(d,-198*(1-wipe),-152,396*(1-wipe),304);
        if(t<.149)RectClip(d,-211,-156,424*Ease(.015,.149,t)+.01,312);
        // Only a tapered ink contour and a faint reflected edge outside
        // the aperture. The desktop shows through everywhere else.
        At(d,0,0,1-.64*vanish,22*vanish);
        d.DrawGeometry(null,P("84FCEBCA",6.5),lid);
        d.DrawGeometry(Grad("BEBABE","FBF5E7",87),P("21181D",2.5),lid);
        if(open>.001){
            d.PushClip(lid);
            Cel(d,"EEEDE2",null,0,"M-181 68 C-130 -102 35 -110 177 -22 L169 111 -158 118Z");
            Cel(d,"658C8184",null,0,"M-184 46 Q-166 29 -144 19 L-159 42 Q-127 57 -79 58 L-141 66Z M182 -45 Q173 -41 158 -40 L163 -25 145 39 173 17Z");
            Cel(d,null,"81825D5D",1.05,"M-161 32 L-132 19 -123 22 -107 17 M-133 20 L-126 10 M149 -34 L135 -20 125 -21 M148 31 L131 30 119 23 M132 30 L127 34 M-87 64 L-78 52 -68 49");
            At(d,0,0,dilation,0);Iris(d,turn);d.Pop();
            Cel(d,"37160F1D",null,0,"M-181 62 C-113 -81 48 -97 187 -14 L185 -141 -181 -141Z");
            d.Pop();
        }
        d.DrawGeometry(null,P("1A1016",2),lid);
        d.DrawGeometry(B("0B080F"),null,Aperture(open,lower,true));
        if(open>.72){
            d.PushOpacity(Ease(.72,1,open));
            Cel(d,"130E17",null,0,"M165 -47 Q177 -39 171 -25 Q166 20 125 49 Q158 17 165 -47Z");
            Cel(d,"A9221822",null,0,"M-180 57 Q-155 -73 -20 -104 Q-145 -71 -180 57Z M-121 75 Q-48 99 47 86 Q-47 105 -121 75Z M-176 41 L-186 59 -171 46Z");
            Cel(d,"C8F3D8BA",null,0,"M-188 47 Q-155 -69 -63 -94 Q-151 -65 -188 47Z M-80 87 Q-36 96 37 89 Q-35 101 -80 87Z");
            d.Pop();
        }
        d.Pop();
        if(t<.149||wipe>0)d.Pop();
        d.Pop();
        // A very short focal burst at the stressed syllable. Its centre
        // remains aligned with the native texture as the image turns in.
        if(snap>.012){
            for(int j=1;j<=3;j++){
                At(d,0,0,1+j*.048*snap,0);
                d.PushOpacity(snap*(.2-.046*j));
                d.DrawGeometry(null,P("170F1B",3+j*2),lid);
                Ring(d,0,0,dilation*99,"200D17",2.1);
                d.Pop();d.Pop();
            }
            d.PushOpacity(.65*snap);
            for(int i=0;i<34;i++){
                double a=i*137.5;
                At(d,0,0,1,a);
                double from=64+37*Rand(i+17),to=151+44*Rand(i+8);
                Poly(d,i%4==0?"62FFE5C3":"51FFFCF0",null,0,from,0,to-37,-1.15,to,0,to-33,1.15);d.Pop();
            }
            d.Pop();
        }
        if(t>1.053){
            d.PushOpacity(Ease(1.055,1.186,t)*(1-Ease(1.317,1.415,t)));
            At(d,0,0,dilation,0);Iris(d,turn);d.Pop();
            for(int j=0;j<3;j++){
                At(d,0,0,dilation,j*120+turn);
                Cel(d,"C0110610",null,0,"M42 -35 Q158 -34 179 54 Q155 -15 65 -26Z");
                d.Pop();
            }
            d.Pop();
        }
        d.Pop();
    }
    // Let the pupil take over from the native mesh while the last twists
    // are still visible. The lids close once, independently of the mesh.
    static void DismissWarp(DrawingContext d,Rect b,double elapsed){
        double t=WarpExitTime(elapsed);
        Kamui(d,b,t,true);
        if(elapsed<.167||elapsed>=.865)return;
        double k=WarpStep(t)*.0001;
        double x=MidX(b),y=MidY(b)-b.Height*.125*(1-Smooth(k));
        double span=EyeSpan(b),pull=Ease(.175,.531,elapsed);
        if(pull<1){
            At(d,x,y,span/384,0);
            d.PushOpacity(Math.Sin(Pi*pull));
            // Short curved streaks plunge into the centre rather than forming a ring.
            for(int i=0;i<13;i++){
                double seed=Rand(i+161),u=(.38+.62*seed)*(1-.76*pull);
                At(d,0,0,u,i*137.51+pull*155+seed*30);
                Cel(d,i%3==0?"B2220E15":"A301030A",null,0,"M32 2 Q116 -89 181 -13 Q108 -76 32 2Z");
                if(i%3==0)Cel(d,"DAFF704F",null,0,"M52 -18 Q98 -60 137 -41 Q97 -56 52 -18Z");
                d.Pop();
            }
            d.Pop();d.Pop();
        }
        EyeShot(d,x,y,span,.8,elapsed);
        if(elapsed>.69){
            double end=Ease(.69,.865,elapsed);
            double flare=Math.Sin(Pi*end);
            At(d,x,y,span/384,0);
            d.PushOpacity(flare);
            Glow(d,0,33,53,10,"CDFF3417");
            double w=33*flare;
            Poly(d,"FFF0B2",null,0,-w,33+w*.16,0,31,w,33-w*.16,0,35);
            d.Pop();d.Pop();
        }
    }
    static double EyeSpan(Rect b){
        return Math.Min(Math.Min(b.Width,(b.Width+132)*.774),b.Height*1.24);
    }
    // Open space from a single point. Only the wisps are painted here.
    // The native mirror itself is the material being pulled out of the point.
    static void Kamui(DrawingContext d,Rect b,double t,bool closing=false){
        double k=WarpStep(t)*.0001;
        double x=MidX(b),y=MidY(b)-b.Height*.125*(1-Smooth(k)),r=Math.Min(b.Width,b.Height);
        if(!closing&&t<1.415){
            EyeShot(d,x,y,EyeSpan(b),t);
        }
        double fade=Ease(closing?WarpStart:1.195,1.414,t)*(1-Ease(.70,1,k));
        if(fade<.001)return;
        double span=r*(.12+.60*Ease(.0,.65,k)+.08*Math.Sin(k*Pi));
        At(d,x,y,span/128,0);
        d.PushOpacity(fade);
        Glow(d,0,0,73,72,"CD020411");
        for(int j=0;j<26;j++){
            double seed=Rand(j+24),baseAngle=2.4*j+4.3*t;
            double inner=1+seed*23,outer=46+Rand(j+44)*81;
            double weight=(j%4==0?6.4:j%2==0?2.1:1.05)*(.71+seed);
            var g=new StreamGeometry();
            using(var s=g.Open()){
                for(int i=0;i<=84;i++){
                    double q=(i<=42?i:84-i)/42.0;
                    double rad=inner+q*outer;
                    double a=baseAngle+(1-k*.62)*8/(1+.0012*rad*rad);
                    double width=(i<42?1:-1)*weight*Math.Sin(Pi*q)*(1-q*.6);
                    double rx=rad+width;
                    var pt=new Point(rx*Math.Cos(a),rx*Math.Sin(a)*1.056);
                    if(i==0)s.BeginFigure(pt,true,true);else s.LineTo(pt,true,false);
                }
            }
            g.Freeze();
            d.DrawGeometry(B(j%4==0?"8E090F1D":j%4==1?"ACE9F6FF":j%4==2?"877A91A4":"BA111826"),null,g);
        }
        Glow(d,0,0,23,23,"F5030008");
        Dot(d,"080A11",0,0,7*(1-k));d.Pop();d.Pop();
    }

    // Preview only. Simulate screen content using a clock and a folded
    // ribbon wallpaper. No camera, mirror, or desktop access from settings.
    [DllImport("Richard.Lens.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int rd_preview(int w,int h,float progress,[In] int[] source,[Out] int[] pixels);
    internal static BitmapSource SampleScreen(int w,int h){
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen()){
            double z=Math.Max(w/300.0,h/570.0);
            d.DrawRectangle(Grad("050B21","123357",72),null,new Rect(0,0,w,h));
            At(d,w*.5,h*.5,z,0);
            Glow(d,-63,20,234,260,"B82B89B4");
            for(int i=0;i<6;i++){
                At(d,0,i*63-136,1.38,32-i*13);
                var path=Ink("M-465 20 C-262 -217 -131 236 88 -10 Q266 -186 426 -20 L475 433 -444 470Z");
                var g=Grad(i%3==0?"87FFF3":i%3==1?"579AF8":"80CFFF","0C1148",81).Clone();
                g.GradientStops.Add(new GradientStop(C(i%3==0?"29BBB5":i%3==1?"4579D6":"4965D7"),.226));
                g.GradientStops.Add(new GradientStop(C(i%2==0?"103366":"202C7C"),.31));
                d.DrawGeometry(g,P("998EEFFF",1.16),path);d.Pop();
            }
            d.Pop();
            double r=Math.Min(w,h);
            Text(d,"09:41",w*.5,h*(w<h?.195:.379),r*.219,"F7FBFF",false,true);
            Text(d,"12 月 16 日   星期三",w*.5,h*(w<h?.30:.583),r*.044,"EBFAFF",false,true);
            R(d,"F6FBFF",w*.5-r*.173,h-r*.036,r*.346,r*.012,r*.006);
        }
        var source=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);source.Render(visual);source.Freeze();return source;
    }
    internal sealed class SwirlPreview {
        readonly int width,height;
        readonly BitmapSource source;
        readonly int[] pixels,original;
        readonly WriteableBitmap target;
        internal SwirlPreview(int w,int h){
            width=w;height=h;source=SampleScreen(w,h);
            target=new WriteableBitmap(w,h,96,96,PixelFormats.Pbgra32,null);
            original=new int[w*h];pixels=new int[w*h];source.CopyPixels(original,w*4,0);
        }
        internal void Show(DrawingContext d,Rect b,int step){
            if(step<=0)return;
            if(step>=10000){d.DrawImage(source,b);return;}
            if(rd_preview(width,height,step*.0001f,original,pixels)==0)return;
            target.WritePixels(new Int32Rect(0,0,width,height),pixels,width*4,0);
            d.DrawImage(target,b);
        }
    }
    static SwirlPreview sample;
    internal static double HideAt(int id){return id==9?.222:.148;}
    internal static double PreviewOut(int id){
        // Keep the selected nine-and-a-half second transit recording intact.
        return id==1?9.50:id==9?4.2:id==10?4.16:id==11?2.54:OpenEnd(id)+.78;
    }
    static BitmapSource standIn,portrait;
    internal static void DemoFrame(DrawingContext d,Rect b,int id,double t,Drawing shell=null){
        double closing=t-PreviewOut(id);
        if(closing>=CloseDuration(id))return;
        Action drawShell=delegate{
            if(shell!=null)d.DrawDrawing(shell);
            else Paint(d,b,id,0,true,false);
        };
        if(id==10){
            if(sample==null)sample=new SwirlPreview(342,190);
            sample.Show(d,b,WarpStep(closing<0?t:WarpExitTime(closing)));
        }else{
            double phase=closing<0?t:FoldPhase(id,closing);
            double portion=id==4?Slide(phase):id>=9?(t>=Duration(id)&&closing<HideAt(id)?1:0):phase>=Duration(id)?1:0;
            if(portion>0){
                bool wide=b.Width>=b.Height;
                if(wide&&standIn==null)standIn=SampleScreen(342,190);
                if(!wide&&portrait==null)portrait=SampleScreen(384,790);
                if(portion<1)RectClip(d,b.X,b.Y,b.Width,b.Height*portion);
                d.DrawImage(wide?standIn:portrait,b);
                if(portion<1)d.Pop();
            }
            if(id<9){
                DrawOpening(d,b,id,phase,drawShell,closing);
                return;
            }
        }
        if(closing>=0)ExitEffect(d,b,id,closing);
        else DrawOpening(d,b,id,t,drawShell);
    }
}
