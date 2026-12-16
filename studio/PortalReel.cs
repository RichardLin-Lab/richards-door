using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// The viewer and the main application live one level apart. Only advertise
// these rows if the local, non-distributed soundtrack is present in full.
internal static class ReelPack {
    static readonly bool ready=Check();
    static bool Check(){
        string dir=AppDomain.CurrentDomain.BaseDirectory;
        if(Directory.Exists(Path.Combine(dir,"core","sounds")))dir=Path.Combine(dir,"core");
        foreach(string id in new[]{"summon","kamui","raijin"}){
            string file=Path.Combine(dir,"sounds",id+".wav");
            if(!File.Exists(file))return false;
        }
        return true;
    }
    internal static T[] With<T>(T[] core,params T[] entries){
        if(!ready)return core;
        int n=core.Length;Array.Resize(ref core,n+entries.Length);
        entries.CopyTo(core,n);return core;
    }
}

internal static partial class PortalArt {
    // Only immutable vector paths are cached. No desktop or device capture.
    static readonly Dictionary<string, Geometry> pencil=new Dictionary<string,Geometry>();
    static Geometry Ink(string path){
        Geometry g;
        if(!pencil.TryGetValue(path,out g)){
            g=Geometry.Parse(path);g.Freeze();pencil.Add(path,g);
        }
        return g;
    }
    static void Cel(DrawingContext d,string fill,string outline,double width,string path){
        d.DrawGeometry(fill==null?null:B(fill),outline==null?null:P(outline,width),Ink(path));
    }
    static void At(DrawingContext d,double x,double y,double scale,double degrees){
        var m=Matrix.Identity;m.Scale(scale,scale);m.Rotate(degrees);m.Translate(x,y);d.PushTransform(new MatrixTransform(m));
    }
    static void FlashLines(DrawingContext d,double x,double y,double radius,double intensity,string color,int seed){
        if(intensity<.003)return;
        var r=new Random(seed);
        d.PushOpacity(Clamp01(intensity));
        var g=new StreamGeometry();
        using(var p=g.Open()){
            for(int i=0;i<81;i++){
                double a=i*2.4+.1*r.NextDouble(),dx=Math.Cos(a),dy=Math.Sin(a);
                double far=radius*(.47+r.NextDouble()*.55),near=far*(.2+r.NextDouble()*.7),w=r.NextDouble()*3.2;
                p.BeginFigure(new Point(x+near*dx,y+near*dy),true,true);
                p.LineTo(new Point(x+far*dx+w*dy,y+far*dy-w*dx),false,false);
                p.LineTo(new Point(x+far*dx-w*dy,y+far*dy+w*dx),false,false);
            }
        }
        g.Freeze();d.DrawGeometry(B(color),null,g);d.Pop();
    }
    static void ReelBadge(DrawingContext d,int id){
        if(id==9){At(d,0,0,.045,0);Stamp(d,1,"FAE5BD",220,220);d.Pop();}
        if(id==10){At(d,0,0,.089,0);Iris(d,0);d.Pop();}
        if(id==11){At(d,7,6,.067,39);Kunai(d,1);d.Pop();}
    }
    // This trim lives outside the phone. It is also used by the native drag atlas.
    static StreamGeometry InkLine(double len,int seed){
        var rng=new Random(91+seed);var g=new StreamGeometry{FillRule=FillRule.Nonzero};
        using(var p=g.Open()){
            for(double x=0;x<len-2;){
                double h=3+rng.NextDouble()*6,s=rng.Next(2)==0?1:-1;
                double n=Math.Min(len-x,4+5*rng.NextDouble());
                p.BeginFigure(new Point(x-1,0),true,true);
                p.QuadraticBezierTo(new Point(x+n*.3,-3),new Point(x+n+1,-.35),true,false);
                p.LineTo(new Point(x+n*.52,1.6),true,false);
                p.LineTo(new Point(x-.25,1.25),true,false);
                for(int j=0;j<2;j++){
                    double a=x+n*(j==0?.22:.68),y=h*s*(j==0?1:-.66);
                    p.BeginFigure(new Point(a-1.3,0),true,true);
                    p.QuadraticBezierTo(new Point(a-3,y*.95),new Point(a+2,y),true,false);
                    p.LineTo(new Point(a+4,y*.65),true,false);
                    p.LineTo(new Point(a+1,y*.8),true,false);
                    p.LineTo(new Point(a+.92,0),true,false);
                }
                if(rng.Next(4)==0){
                    p.BeginFigure(new Point(x,5),true,true);p.LineTo(new Point(x+n+1,7),true,false);p.LineTo(new Point(x+n,4),true,false);
                }
                x+=n;
            }
        }
        g.Freeze();return g;
    }
    static void ReelBorder(DrawingContext d,Rect b,int id){
        double width=GripWidth(id)-2;
        Loop(d,b,width/2,5,"C40A0B10",width+2);Loop(d,b,1,2,Hot[id],3);Loop(d,b,.66,1,Accent[id],1.1);
        for(int side=0;side<4;side++){
            double len=side%2==0?b.Width:b.Height;
            At(d,side==0||side==3?b.Left:b.Right,side<2?b.Top:b.Bottom,1,side*90);
            if(id==9){
                R(d,"D8BC90",-2,-12,len+4,9);
                At(d,4,-7.2,.5,0);d.DrawGeometry(B("291F1B"),null,InkLine(len*2-14,99+side));d.Pop();
                R(d,"8C251D",-13,-13,14,14,2);
                Cel(d,null,"FFF0CF",1,"M-10 -10 H-3 V-2 H-10Z M-8 -10 V-6 H-5 M-10 -4 H-5");
            }
            if(id==10){
                R(d,"210F1B",0,-12,len,9);
                for(double x=0;x<len-9;x+=16)Poly(d,"762032",null,0,x,-4,x+7,-11,x+14,-11,x+7,-4);
                At(d,-7,-7,.09,side*27);Iris(d,0);d.Pop();
            }
            if(id==11){
                R(d,"674121",0,-11,len,7);R(d,"FFE593",0,-9,len,2);
                // Keep the gold rail continuous around the four resize handles.
                Cel(d,"674121","FCCD66",1,"M0 -11 H-8 L-11 -8 V0 H-4 V-4 H0Z");
                Diamond(d,-7.5,-7.5,4.2,"432205","FFF0A6");
                Dot(d,"FFE78B",-7.5,-7.5,1.2);
                R(d,"FFDB83",len*.5-30,-13,59,12,1.6);At(d,len*.5,-7,.33,0);Rune(d,1);d.Pop();
                if((side==0||side==2)&&len>=136){
                    double room=len*.5-38;
                    At(d,Math.Min(70,room),-7,Math.Min(.128,room/300),0);Kunai(d,1);d.Pop();
                }
            }
            d.Pop();
        }
    }
    static bool ReelOpening(DrawingContext d,Rect b,int id,double t,Action shell){
        double cue=Duration(id),end=CurtainEnd(id);
        if(t>=end){shell();return true;}
        if(t<=0||b.Width<=0||b.Height<=0)return false;
        double u=Ease(cue,end,t);
        // While the client is held at cue, only the spell is visible. The
        // device frame follows the reveal, and stays until dismissal.
        if(t>cue){
            d.PushOpacity(Ease(cue,Math.Min(end,cue+.14),t));
            shell();d.Pop();
        }
        RectClip(d,b.Left-75,b.Top-75,b.Width+150,b.Height+150);
        if(id==9)Summoning(d,b,t,u);
        if(id==10)Kamui(d,b,t);
        if(id==11)BlinkSeal(d,b,t,u);
        d.Pop();return t>=cue;
    }
    internal static void ExitEffect(DrawingContext d,Rect b,int id,double elapsed){
        if(elapsed>=CloseDuration(id))return;
        RectClip(d,b.Left-75,b.Top-75,b.Width+150,b.Height+150);
        if(id==9)Smoke(d,b,Ease(.008,.205,elapsed),Ease(.255,.744,elapsed));
        if(id==10)DismissWarp(d,b,elapsed);
        if(id==11)BlinkLight(d,b,Ease(.025,.148,elapsed),Ease(.169,.46,elapsed));
        d.Pop();
    }
}
