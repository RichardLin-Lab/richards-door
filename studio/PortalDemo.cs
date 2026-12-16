using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;

// Fixture art only: an imaginary mountain lake, no device capture.
internal static class PortalDemo {
    static void Save(BitmapSource b,string path){
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var f=File.Create(path))enc.Save(f);
    }
    public static RenderTargetBitmap Bitmap(int w,int h,double scale,Action<DrawingContext> draw){
        DrawingVisual v=new DrawingVisual();using(var d=v.RenderOpen())draw(d);
        var b=new RenderTargetBitmap((int)Math.Ceiling(w*scale),(int)Math.Ceiling(h*scale),96*scale,96*scale,PixelFormats.Pbgra32);b.Render(v);b.Freeze();return b;
    }
    internal static void Cover(DrawingContext d,double width,double height){
        double k=width/252;
        d.PushClip(new RectangleGeometry(new Rect(0,0,width,height)));
        d.PushTransform(new ScaleTransform(k,height/498));
        var bg=PortalArt.Grad("080E22","615280",90).Clone();
        bg.GradientStops.Add(new GradientStop(PortalArt.C("243D66"),.34));
        bg.GradientStops.Add(new GradientStop(PortalArt.C("9E83A6"),.56));
        bg.GradientStops.Add(new GradientStop(PortalArt.C("FFCEAA"),.658));
        bg.GradientStops.Add(new GradientStop(PortalArt.C("333554"),.86));
        bg.GradientStops.Add(new GradientStop(PortalArt.C("081124"),1));
        d.DrawRectangle(bg,null,new Rect(0,0,252,498));
        Random r=new Random(80);
        for(int i=0;i<440;i++)d.DrawEllipse(PortalArt.B(i%4==0?"CCFFFFFF":"73DBEFFF"),null,new Point(r.NextDouble()*252,r.NextDouble()*258),.1+r.NextDouble()*.54,.48);
        PortalArt.Glow(d,170,245,90,90,"6FFFC699");
        d.DrawEllipse(PortalArt.B("FFF0CA"),null,new Point(170,245),20,20);
        for(int i=0;i<14;i++){
            var x=r.NextDouble()*252;var y=220+r.NextDouble()*72;
            PortalArt.Glow(d,x,y,90,2+r.NextDouble()*4,"2CFFE8C8");
        }
        string[] mountains={"9F86A0","776D92","50557E","30385D","142545"};
        for(int i=0;i<5;i++){
            var g=new StreamGeometry();
            using(var c=g.Open()){
                c.BeginFigure(new Point(0,385),true,true);
                for(int x=0;x<=252;x++){
                    double y=283+18*i+(x-126)*.23*(i%2==0?1:-1)+Math.Sin(x*.045+i*8)*15+Math.Sin(x*.15+i)*4+r.NextDouble()*2;
                    if(i>1)y-=r.NextDouble()*(i-1)*2;
                    c.LineTo(new Point(x,y),true,false);
                }
                c.LineTo(new Point(252,385),true,false);
            }
            d.DrawGeometry(PortalArt.Grad(mountains[i],i>2?"2D3D65":"FFC0A1",90),null,g);
        }
        d.DrawRectangle(PortalArt.Grad("526C91","0D162C",90),null,new Rect(0,377,252,124));
        PortalArt.Glow(d,160,382,55,80,"4DF7AB97");
        for(int i=0;i<350;i++){
            double x=r.NextDouble()*260,y=378+r.NextDouble()*100;
            PortalArt.Line(d,Math.Abs(x-156)<15?"6EF8BDAD":"30C1D4FE",.6,x,y,x+r.NextDouble()*15,y);
        }
        for(int i=0;i<190;i++){
            double x=r.NextDouble()*252;
            double y=491-Math.Abs(x-145)*.45;
            double h=(r.NextDouble()*.63+.39)*(x<80?128-x:25);
            PortalArt.Poly(d,"0C1425",null,0,x-7,506,x-4,y,x+2,y-h*.36,x+7,y,x+8,506);
            PortalArt.Line(d,"0C1425",1.1,x,y,x,y-h);
            for(int j=0;j<20;j++){
                double a=y-h+h*j*.048,span=h*(.012+.006*j)*(.4+r.NextDouble());
                PortalArt.Poly(d,"0C1425",null,0,x-1,a-4,x-span,a+span*.54,x,a+span*.26,x+span,a+span*.54,x+.7,a-4);
            }
        }
        var time=new FormattedText("13:05",CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Light"),54,PortalArt.B("F5F6FF"),1.0);
        d.DrawText(time,new Point(126-time.Width/2,53));
        PortalArt.Text(d,"12 月 15 日   星期二",126,131,11.3,"EEF3FF",false,true);
        PortalArt.R(d,"DFFFFFFF",87,486,78,3.5,2);
        d.Pop();d.Pop();
    }

    static BitmapSource cover;
    static BitmapSource[] skin=new BitmapSource[PortalArt.Names.Length];
    // Render the clean vertical clips from the original drawing commands.
    // Feed BGRA directly to ffmpeg so there are no temporary videos or screenshots.
    static void ExportVertical(int index,int id,int frames,string directory,string ffmpeg){
        string name=(index-2).ToString("D2")+" "+PortalArt.Names[id];
        string file=Path.GetFullPath(Path.Combine(directory,name+".mp4"));
        string wave=Path.GetFullPath("richard/portals/a"+index+".wav");
        var info=new System.Diagnostics.ProcessStartInfo(ffmpeg,
          "-hide_banner -v error -y -f rawvideo -pix_fmt bgra -s 1080x1920 -framerate 60 -i pipe:0 -i \""+wave+
          "\" -af aresample=48000,apad -t "+(frames/60.0).ToString(CultureInfo.InvariantCulture)+
          " -c:v libx264 -crf 15 -preset veryfast -threads 4 -pix_fmt yuv420p -c:a aac -b:a 256k -movflags +faststart \""+file+"\""){
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true
        };
        byte[] pixels=new byte[1080*1920*4];
        string accent=PortalArt.Accent[id];
        var bg=Bitmap(432,768,2.5,d=>{
            d.DrawRectangle(PortalArt.Grad("07080D","13141C",70),null,new Rect(0,0,432,768));
            PortalArt.Glow(d,228,356,411,463,"26"+accent);
            PortalArt.Glow(d,216,653,233,58,"10"+accent);
        });
        using(var process=System.Diagnostics.Process.Start(info)){
            using(var pipe=process.StandardInput.BaseStream){
                for(int j=0;j<frames;j++){
                    double stamp=j/60.0;
                    if(stamp>2.79)stamp=PortalArt.ShowTime*Math.Max(0,(3.55-stamp)/PortalArt.FoldTime);
                    var frame=Bitmap(432,768,2.5,d=>{
                        d.DrawImage(bg,new Rect(0,0,432,768));
                        Draw(d,id,82,106,stamp);
                    });
                    frame.CopyPixels(pixels,1080*4,0);
                    pipe.Write(pixels,0,pixels.Length);
                }
            }
            process.WaitForExit();
            if(process.ExitCode!=0)throw new IOException("Cannot encode "+name);
        }
        File.Copy(wave,Path.Combine(directory,name+".wav"),true);
        Console.WriteLine(name+" ready");
    }
    static double artworkScale=1;
    internal static void Draw(DrawingContext d,int id,double x,double y,double t){
        if(cover==null)cover=Bitmap(268,556,Math.Max(1.5,artworkScale),c=>Cover(c,268,556));
        if(skin[id]==null)skin[id]=Bitmap(424,712,artworkScale,c=>PortalArt.Paint(c,new Rect(78,78,268,556),id,0,true,false));
        Rect b=new Rect(x,y,268,556);
        if(id==4){
            d.PushClip(new RectangleGeometry(new Rect(x,y,b.Width,b.Height*PortalArt.Slide(t))));
            d.DrawImage(cover,b);d.Pop();
        }else if(t>=PortalArt.Duration(id)+.03)d.DrawImage(cover,b);
        PortalArt.DrawOpening(d,b,id,t,()=>d.DrawImage(skin[id],new Rect(x-78,y-78,424,712)));
    }
    [STAThread]public static void Main(string[] args){
        int[] ids=new int[]{1,7,0,2,3,4,5,6,8}; // fixed nine-door promo layout
        int[] frames={582,111,240,213,213,213,213,213,213};
        string[] intro={"逐块搭建 · 03 穿越声","绿液旋开 · 中心穿越","旋转开门 · 流火环绕","拉开星空 · 金属拉链","穿过回廊 · 纸门滑开","方块穿越 · 双门回应","眼睛睁开 · 黑影撑开","镜面裂开 · 碎片翻转","潮水起落 · 木门推开"};
        Directory.CreateDirectory("richard");
        Save(Bitmap(1260,2232,1,d=>{
            d.DrawRectangle(PortalArt.B("0C0D14"),null,new Rect(0,0,1260,2232));
            for(int i=0;i<ids.Length;i++){
                int id=ids[i];
                double x=76+(i%3)*420,y=78+(i/3)*744;
                PortalArt.Glow(d,x+134,y+275,240,440,"1E"+PortalArt.Accent[id]);
                Draw(d,id,x,y,2.15);
                PortalArt.Text(d,PortalArt.Names[id],x+134,y+633,22,PortalArt.Accent[id],true,true);
            }
        }),"richard/portals.png");
        Save(Bitmap(1272,1424,1,d=>{
            double[] stamps={.19,.405,.705,.94,1.16,2.08};
            for(int i=0;i<stamps.Length;i++){
                double x=i%3*424,y=(i/3)*712;
                PortalArt.R(d,i==5?"FCFAF8":"0B0B11",x,y,424,712);
                Draw(d,0,x+78,y+78,stamps[i]);
            }
        }),"richard/sling-check.png");
        Save(Bitmap(1696,4272,.72,d=>{
            PortalArt.R(d,"111420",0,0,1696,4272);
            double[] keys={.83,.66,.705,.59,.986,.984};
            for(int j=0;j<6;j++)for(int k=0;k<4;k++){
                double t=k==0?.33:k==1?keys[j]:k==2?1.072:1.41;
                Draw(d,ids[j+3],k*424+78,j*712+78,t);
            }
        }),"richard/door-steps.png");
        if(args.Length==0||args[0]=="clean")return;
        Directory.CreateDirectory("richard/portals");
        using(var audio=new PortalAudio()){
            for(int i=0;i<ids.Length;i++){
                int rate;var data=audio.Cue(ids[i],out rate);
                using(var w=new BinaryWriter(File.Create("richard/portals/a"+i+".wav"))){
                    w.Write(0x46464952);w.Write(data.Length+36);w.Write(0x45564157);
                    w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)2);
                    w.Write(rate);w.Write(rate*4);w.Write((short)4);w.Write((short)16);
                    w.Write(0x61746164);w.Write(data.Length);w.Write(data);
                }
            }
        }
        if(args[0]=="cues")return;
        if(args[0]=="vertical"){
            Directory.CreateDirectory(args[1]);
            artworkScale=2.5;cover=null;Array.Clear(skin,0,skin.Length);
            for(int i=3;i<ids.Length;i++)ExportVertical(i,ids[i],frames[i],args[1],args[2]);
            return;
        }
        int frame=0;
        for(int i=0;i<ids.Length;i++){
            int id=ids[i];
            string accent=PortalArt.Accent[id];
            var bg=Bitmap(996,720,1,d=>{
                d.DrawRectangle(PortalArt.Grad("090A10","12141E",64),null,new Rect(0,0,996,720));
                PortalArt.Glow(d,770,339,543,536,"23"+accent);
                PortalArt.Text(d,"Richard的门",68,76,26,"F4F4FA",true);
                for(int k=0;k<9;k++)PortalArt.R(d,k==i?accent:"414358",70+k*34,248,27,3,1);
                var title=new FormattedText(PortalArt.Names[id],CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
                    new Typeface(DoorType.Headline,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),58,PortalArt.B("FFFAEE"),1);
                d.DrawText(title,new Point(66,279));
                PortalArt.Text(d,intro[i],70,392,25,accent,true);
                PortalArt.Text(d,"投屏门框     /     0"+(i+1),69,650,15,"9B9EB6");
            });
            for(int j=0;j<frames[i];j++){
                Save(Bitmap(996,720,1,d=>{
                    d.DrawImage(bg,new Rect(0,0,996,720));
                    double stamp=j/60.0;
                    if(PortalArt.IsNewDoor(id)&&stamp>2.79)
                        stamp=PortalArt.ShowTime*Math.Max(0,(3.55-stamp)/PortalArt.FoldTime);
                    Draw(d,id,626,82,stamp);
                }),"richard/portals/v33-"+(frame++).ToString("D4")+".png");
            }
        }
    }
}
