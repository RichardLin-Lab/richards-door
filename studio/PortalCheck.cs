using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
internal static class PortalCheck {
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr h,string name);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out PortalHost.Box box);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h,int prop);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int code);
    static void Pump(int ms){
        var f=new DispatcherFrame();var t=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
        t.Tick+=(s,e)=>{t.Stop();f.Continue=false;};t.Start();Dispatcher.PushFrame(f);
    }
    static void Verify(bool check,string issue){if(!check)throw new InvalidOperationException(issue);}
    static void VerifyFit(PortalHost p,IntPtr h){
        PortalHost.Box box,bar,rim;int ht;
        Verify(PortalHost.GetArea(h,out box,out ht,p.scale),"window not detected");
        Verify(GetWindowRect(p.BarHandle,out bar),"header not present");
        Verify(GetWindowRect(p.RimHandle,out rim),"decoration not present");
        int pad=(int)Math.Ceiling(PortalArt.Pad*p.scale);
        if(p.showBar){
            ht=(int)Math.Round(31*p.scale);
            Verify(IsWindowVisible(p.BarHandle)&&bar.L==box.L&&bar.B==box.T&&bar.R==box.R&&bar.T==box.T-ht,"optional bar outside client");
        }else Verify(!IsWindowVisible(p.BarHandle),"clean view unexpectedly has a bar");
        Verify(rim.L==box.L-pad&&rim.T==box.T-pad-ht&&rim.R==box.R+pad&&rim.B==box.B+pad,"decoration size");
        int metrics=GetProp(p.RimHandle,"Relay.Grip.v1").ToInt32();
        Verify((metrics&255)==(int)Math.Ceiling(PortalArt.GripWidth(p.theme)*p.scale)&&((metrics>>8)&255)==ht,"input band and header");
        Verify((GetWindowLong(p.RimHandle,-20)&0x08000020)==0x08000020,"decoration hit testing");
        Verify((GetWindowLong(p.BarHandle,-20)&0x08000020)==0x08000000,"header hit testing");
    }
    static void SealCheck(){
        // Measure the ink, not just the layout box. The ends extend past
        // the client, never to the edge of the transparent host.
        foreach(int size in new[]{160,256,510})
        foreach(int orientation in new[]{0,1,2}){
            int w=orientation==1?2*size:size,h=orientation==2?2*size:size;
            int side=w+150,rows=h+150;
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen())
                PortalArt.DrawOpening(dc,new Rect(75,75,w,h),9,1.48,()=>{});
            var bmp=new System.Windows.Media.Imaging.RenderTargetBitmap(side,rows,96,96,PixelFormats.Pbgra32);
            bmp.Render(v);
            byte[] px=new byte[4*side*rows];bmp.CopyPixels(px,4*side,0);
            int left=side,right=0,top=rows,bottom=0,visible=0;
            var reach=new double[8];
            for(int y=0;y<rows;y++)for(int x=0;x<side;x++){
                if(px[4*(side*y+x)+3]==0)continue;
                double dx=x+.5-side*.5,dy=y+.5-rows*.5;
                double angle=(Math.Atan2(dy,dx)*180/Math.PI+365)%360;
                int ray=(int)Math.Round(angle/45)%8;
                reach[ray]=Math.Max(reach[ray],Math.Sqrt(dx*dx+dy*dy));
                left=Math.Min(x,left);right=Math.Max(x,right);
                top=Math.Min(y,top);bottom=Math.Max(y,bottom);visible++;
            }
            for(int i=0;i<8;i++)
                Verify(reach[i]>200*PortalArt.InkScale(size),"short ink ray "+i+" on "+w+"x"+h);
            Verify(left>2&&top>2&&right<side-3&&bottom<rows-3,"seal cropped");
            Verify(Math.Min(right-left,bottom-top)>size+Math.Min(.32*size,76),"seal too small");
            Console.WriteLine("Visible {0:P2} of seal",visible/(double)((bottom-top+1)*(right-left+1)));
            Verify(visible<(right-left+1)*(bottom-top+1)*.3,"opaque backing behind ink");
            if(orientation==1)Verify(right-left>(bottom-top)*1.42,"landscape ink reach");
            if(orientation==2)Verify(bottom-top>(right-left)*1.42,"portrait ink reach");
            Console.WriteLine("seal on {0}x{1}: {2} x {3}",w,h,right-left+1,bottom-top+1);
        }
    }
    static void PreviewCheck(){
        var b=new Rect(80,80,240,122);
        var v=new DrawingVisual();
        var image=new System.Windows.Media.Imaging.RenderTargetBitmap(400,282,96,96,PixelFormats.Pbgra32);
        var px=new int[400*282];
        foreach(int id in PortalArt.Order){
            double end=PortalArt.PreviewOut(id);
            foreach(var t in new[]{PortalArt.Duration(id)*.6,end-.13,end+.195,end+PortalArt.CloseDuration(id)+.01}){
                using(var d=v.RenderOpen())PortalArt.DemoFrame(d,b,id,t);
                image.Clear();image.Render(v);image.CopyPixels(px,1600,0);
                int count=0;
                for(int j=0;j<px.Length;j++)if((uint)px[j]>>24>12)count++;
                Verify(t>end+.7?count==0:count>50,"tile "+id+" at "+t);
            }
        }
        using(var d=v.RenderOpen())PortalArt.DemoFrame(d,b,2,PortalArt.PreviewOut(2)+.70);
        image.Clear();image.Render(v);image.CopyPixels(px,1600,0);
        Verify(px[180*400+200]==0,"zipper fabric below last tooth");
        int previous=Int32.MaxValue;
        foreach(var t in new[]{1.29,1.296,1.33,1.411,PortalArt.PreviewOut(1)+.30,PortalArt.PreviewOut(1)+.47,PortalArt.PreviewOut(1)+.63,PortalArt.PreviewOut(1)+.75}){
            using(var d=v.RenderOpen())PortalArt.DemoFrame(d,b,1,t);
            image.Clear();image.Render(v);image.CopyPixels(px,1600,0);
            if(t<2){
                int rocks=0;
                for(int x=100;x<300;x++)if((uint)px[400*60+x]>>24>192)rocks++;
                Verify(rocks>174,"stonework blink at "+t);
            }else{
                int dense=0;
                for(int y=80;y<202;y++)for(int x=80;x<320;x++)if((uint)px[y*400+x]>>24>215)dense++;
                Verify(dense<previous,"stalled stone exit at "+t);
                previous=dense;
            }
        }
        Verify(previous==0,"residual stone rectangle");
        Console.WriteLine("PASS all tile previews, no blink on final stone and progressive exit");
    }
    static void AudioCheck(){
        // Digital silence, private file slot, no application preferences.
        var root=Path.Combine(Path.GetTempPath(),"YingZhouTest-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        string wav=Path.Combine(root,"静音.wav");
        using(var writer=new BinaryWriter(File.Create(wav))){
            writer.Write(0x46464952);writer.Write(32036);writer.Write(0x45564157);
            writer.Write(0x20746D66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
            writer.Write(16000);writer.Write(32000);writer.Write((short)2);writer.Write((short)16);
            writer.Write(0x61746164);writer.Write(32000);writer.Write(new byte[32000]);
        }
        try{
    
            using(var player=new PortalAudio()){
                Verify(PortalAudio.Tracks.Length==PortalArt.Names.Length,"unmapped theme");
                for(int i=0;i<PortalArt.Names.Length;i++){
                    string clip=player.FileFor(i);
                    Verify(clip!=null&&new FileInfo(clip).Length>20000,"bundled sound "+i);
                    int rate;
                    byte[] cue=player.Cue(i,out rate);
                    Verify(cue!=null&&cue.Length>100&&rate>0,"audio cue "+i);
                    if((i==1&&new FileInfo(clip).Length==1675844)||(i==0&&new FileInfo(clip).Length==960044)||(i==7&&new FileInfo(clip).Length==428588)){
                        long high=0;int peak=0;
                        for(int sample=0;sample+rate/100<=cue.Length/4;sample+=rate/100){
                            long energy=0;
                            for(int j=0;j<rate/100;j++){
                                int a=BitConverter.ToInt16(cue,4*(sample+j)),b=BitConverter.ToInt16(cue,4*(sample+j)+2);
                                energy+=(long)a*a+(long)b*b;
                            }
                            if(energy>high){peak=sample;high=energy;}
                        }
                        Verify(Math.Abs(peak/(double)rate-(i==1?3.48:i==7?.835:1.16))<.026,"accent "+i);
                        if(i==1)Verify(Math.Abs(cue.Length/(rate*4.0)-9.5)<.01,"truncated transit tail");
                        Console.WriteLine("{0} peak {1:0.000} sec",PortalAudio.Tracks[i],peak/(double)rate);
                    }
                    if(i==10){
                        Verify(PortalArt.WarpStep(1.20)==0,"screen visible during eye");
                        Verify(PortalArt.WarpStep(1.51)>0&&PortalArt.WarpStep(PortalArt.Duration(10))==10000,"warp timing");
                        int lastStep=10000;
                        for(int n=0;n<=108;n++){
                            double phase=PortalArt.WarpExitTime(n/120.0);
                            int step=PortalArt.WarpStep(phase);
                            Verify(phase>=PortalArt.WarpStart&&step<=lastStep,"mesh growing during close");
                            lastStep=step;
                        }
                        Verify(lastStep==0,"close incomplete");
                        Verify(rate==48000&&cue.Length>rate*4*3.7,"short eye mix");
                        foreach(double start in new[]{.405,.748,.910,1.363,2.897}){
                            long energy=0;
                            for(int j=(int)(rate*start);j<rate*(start+.07);j++){
                                int a=BitConverter.ToInt16(cue,4*j);energy+=(long)a*a;
                            }
                            Verify(energy>800000000L,"missing eye / call / warp at "+start);
                        }
                    }
                    if(i==11){
                        Verify(rate==48000&&cue.Length==139008*4,"wrong transit clip");
                        Verify(PortalArt.Contact<=.18&&PortalArt.Duration(11)-PortalArt.Contact>=.95,"missing hold");
                        for(int j=0;j<=10;j++)Verify(Math.Abs(PortalArt.DropRemaining(j/60.0)-(1-j*.1))<1e-6,"nonlinear flight");
                        Verify(PortalArt.DropRemaining(.84)==0,"moving during hold");
                        for(int j=rate*4*7/10;j<rate*4*119/100;j++)Verify(cue[j]==0,"premature transit audio");
                        foreach(var start in new[]{PortalArt.Contact,PortalArt.Duration(11)}){
                            long rms=0;
                            for(int q=(int)(rate*start);q<(int)(rate*(start+.045));q++){
                                int a=BitConverter.ToInt16(cue,4*q);rms+=(long)a*a;
                            }
                            Verify(rms>2000000000L,"silence on impact/warp "+start);
                        }
                    }
                    if(PortalArt.IsNewDoor(i)){
                        // Stereo RMS: water swells twice, flanking the latch at 0.54s.
                        var cues=new double[]{0,0,.73,.86,.80,1.04,.74,0,.76};
                        bool localPair=i==4&&Path.GetFileName(clip)=="twin-open.wav";
                        if(localPair)cues[4]=1.30;
                        double maxEnergy=-1,peakTime=0,latch=0,firstShot=0;
                        for(int j=0;j+rate/50<cue.Length/4;j+=rate/50){
                            double sum=0;
                            for(int k=0;k<rate/50;k++){
                                double a=BitConverter.ToInt16(cue,4*(j+k));
                                double b=BitConverter.ToInt16(cue,4*(j+k)+2);
                                sum+=a*a+b*b;
                            }
                            if(j*50==rate*27)latch=sum;
                            if(j>=rate*.10&&j<=rate*.16)firstShot=Math.Max(firstShot,sum);
                            if(sum>maxEnergy){maxEnergy=sum;peakTime=j/(double)rate;}
                        }
                        if(localPair)Verify(rate==48000&&firstShot>maxEnergy*.8,"missing first portal sound");
                        if(i==8)Verify(latch>maxEnergy*.82,"missing sea door latch");
                        Verify(maxEnergy>100000 && Math.Abs(peakTime-cues[i])<=.045,"new sound accent "+i+" actual "+peakTime);
                        Console.WriteLine("{0} peak {1:0.000} sec",PortalAudio.Tracks[i],peakTime);
                    }
                    int tailRate;
                    var close=player.Dismissal(i,out tailRate);
                    if(i==4)Verify(tailRate==44100&&Path.GetFileName(player.FileFor(4,true))=="twin.wav","local sound leaked into dismissal");
                    else Verify(tailRate==rate,"unexpected exit rate "+i);
                    rate=tailRate;
                    Verify(close!=null&&close.Length>rate*1.5,"missing exit sound "+i);
                    double len=close.Length/(rate*4.0);
                    Verify(len+.070<PortalArt.CloseDuration(i)&&PortalArt.CloseDuration(i)<=.9,"exit overrun "+i);
                    Verify(BitConverter.ToInt32(close,0)==0&&BitConverter.ToInt32(close,close.Length-4)==0,"audio edge "+i);
                    long peakEnergy=0;double crest=0;
                    for(int start=0;start+rate/100<=close.Length/4;start+=rate/100){
                        long rms=0;
                        for(int j=0;j<rate/100;j++){
                            int x=BitConverter.ToInt16(close,(j+start)*4);rms+=(long)x*x;
                        }
                        if(rms>peakEnergy){peakEnergy=rms;crest=start/(double)rate;}
                    }
                    Verify(peakEnergy>1000000,"empty exit "+i);
                    if(i==10)Verify(crest>.24&&crest<.36,"off-centre vortex cue");
                    Console.WriteLine("{0} exit accent {1:F3}s, duration {2:F3}s",PortalAudio.Tracks[i],crest,len);
                    player.Play(i,false,true);Verify(!player.Busy,"mute on dismissal");
                    player.Play(i,false);Verify(!player.Busy,"mute");
                    var v=new DrawingVisual();
                    using(var dc=v.RenderOpen()){
                        var b=new Rect(78,78,204,410);
                        Verify(!PortalArt.DrawOpening(dc,b,i,.26,()=>{}),"early completion "+i);
                        double end=PortalArt.Duration(i);
                        Verify(!PortalArt.DrawOpening(dc,b,i,end-.002,()=>{}),"early reveal "+i);
                        Verify(PortalArt.DrawOpening(dc,b,i,end+.002,()=>{}),"late completion "+i);
                    }
                }
                Verify(PortalHost.Picks.Hit(new Point(338,317+PortalHost.Picks.More))==PortalHost.SoundItem,"audio toggle");
                Verify(PortalHost.Picks.Hit(new Point(115,317+PortalHost.Picks.More))==PortalHost.MotionItem,"motion toggle");
                Verify(PortalHost.Picks.Hit(new Point(100,415+PortalHost.Picks.More))==-1,"stale audio target");
            }
            File.Move(wav,Path.Combine(root,"sling.wav"));
            using(var player=new PortalAudio(root)){
                int otherRate;Verify(player.Dismissal(0,out otherRate)==null,"spliced unknown effect");
                player.Play(0,true);Verify(player.Busy,"play");
                double last=0;
                for(int j=0;j<120&&player.Busy;j++){
                    Pump(25);double stamp=player.Elapsed;
                    Verify(stamp>=last,"audio time went backwards");last=stamp;
                }
                Verify(last>.78&&!player.Busy,"end");
                player.Play(0,true);Pump(60);player.Play(0,true);Pump(45);player.Stop();
                Verify(!player.Busy&&player.Elapsed<.23,"quick restart and stop");
            }
        }finally{
            if(File.Exists(wav))File.Delete(wav);
            File.Delete(Path.Combine(root,"sling.wav"));Directory.Delete(root);
        }
        Console.WriteLine("PASS "+PortalArt.Names.Length+" fixed sounds and opening gates, global mute");
    }
    [STAThread] public static int Main(){
        try{
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            AudioCheck();PreviewCheck();
            foreach(int style in new[]{0,1,2}){
                var saved=PortalHost.StyleText(7,true,false,true,false,style);
                Verify(PortalHost.ReadFire(saved)==style,"remembered fire style on other theme");
                Verify(PortalHost.ReadFire(PortalHost.StyleText(0,true,true,false,true,style))==style,"fire replay");
            }
            Verify(PortalHost.ReadFire("0,1,1,1,old")==0&&PortalHost.ReadFire("0,1,1,0,,10")==0,"legacy fire preference");
            foreach(int variant in ReelPack.With(new[]{0,1,2,3,4},9,10,11)){
                int kind=variant>=9?variant:variant<3?0:variant==3?7:1;
                PortalArt.FireStyle=variant<3?variant:0;
                foreach(bool landscape in new[]{false,true}){
                    int pixelWidth=landscape?286:150,pixelHeight=landscape?150:286;
                    var rect=new Rect(4,4,pixelWidth,pixelHeight);double cue=PortalArt.Duration(kind);
                    if(kind>=9){
                        int eyeArea=0;
                        foreach(double sec in new[]{0,.228,.53,.706,.785,.866,PortalArt.CloseDuration(kind)+.025}){
                            var v=new DrawingVisual();
                            using(var dc=v.RenderOpen()){
                                PortalArt.ExitEffect(dc,rect,kind,sec);
                            }
                            var frame=new System.Windows.Media.Imaging.RenderTargetBitmap(pixelWidth+8,pixelHeight+8,96,96,PixelFormats.Pbgra32);
                            frame.Render(v);
                            byte[] px=new byte[4*(pixelWidth+8)*(pixelHeight+8)];
                            frame.CopyPixels(px,4*(pixelWidth+8),0);
                            if(sec==0||sec>=PortalArt.CloseDuration(kind))for(int j=3;j<px.Length;j+=4)Verify(px[j]==0,"residual exit effect "+kind);
                            if(kind==10&&sec>0){
                                int red=0,ink=0;
                                for(int p=0;p<px.Length;p+=4){
                                    if(px[p+2]>110&&px[p+2]>px[p+1]*2&&px[p+3]>175)red++;
                                    if(px[p+3]>96)ink++;
                                }
                                if(sec==.53){eyeArea=ink;Verify(red>110&&ink<px.Length/8,"missing exit iris");}
                                if(sec==.706)Verify(ink>0&&ink<eyeArea*.60,"lid did not close");
                                if(sec==.785)Verify(ink>0&&ink<eyeArea*.19,"missing closed lid");
                                if(sec>=.866)Verify(ink==0,"residual iris");
                                Console.WriteLine("exit {0} {1} red={2} visible={3}",pixelWidth,sec,red,ink);
                            }
                            if(kind==9&&sec==.228)for(int row=5;row<pixelHeight+3;row++)for(int col=5;col<pixelWidth+3;col++)
                                Verify(px[(row*(pixelWidth+8)+col)*4+3]==255,"not concealed on close");
                        }
                    }
                    double finish=PortalArt.CurtainEnd(kind);
                    double[] samples=kind>=9?new[]{0,.14,.26,.581,.67,.893,1.184,1.312,cue-.002,cue,cue+(finish-cue)*.26,cue+(finish-cue)*.68,finish+.02}
                                            :new[]{0,.14,.26,cue-.002,cue,finish+.02};
                    foreach(double t in samples){
                        var v=new DrawingVisual();bool ready;
                        bool drewShell=false;
                        using(var dc=v.RenderOpen())ready=PortalArt.DrawOpening(dc,rect,kind,t,()=>{
                            drewShell=true;
                            if(kind>=9)PortalArt.Paint(dc,rect,kind,t,true,false);
                        });
                        if(kind>=9)Verify(drewShell==(t>cue),"device trim timing "+kind+" at "+t);
                        Verify(ready==(t>=cue),"cue mismatch "+variant+" "+t);
                        var image=new System.Windows.Media.Imaging.RenderTargetBitmap(pixelWidth+8,pixelHeight+8,96,96,PixelFormats.Pbgra32);
                        image.Render(v);
                        if(kind>=9&&t>=finish){
                            var edges=new int[(pixelWidth+8)*(pixelHeight+8)];
                            image.CopyPixels(edges,4*(pixelWidth+8),0);
                            int w=pixelWidth+8,rows=pixelHeight+8;
                            foreach(int p in new[]{w/2+2*w,w/2+(rows-3)*w,w*(rows/2)+2,w*(rows/2)+w-3})
                                Verify((uint)edges[p]>>24>160,"missing phone border "+kind);
                        }
                        byte[] data=new byte[4*(pixelWidth-4)*(pixelHeight-4)];
                        image.CopyPixels(new Int32Rect(6,6,pixelWidth-4,pixelHeight-4),data,4*(pixelWidth-4),0);
                        int empty=0;
                        for(int j=3;j<data.Length;j+=4){
                            if(data[j]==0)empty++;
                            if(kind==1&&t<=cue||t==cue&&kind!=10&&kind!=11)Verify(data[j]==255,"uncovered cue "+variant+" "+t+" pixel "+j);
                            if(t>=finish)Verify(data[j]==0,"blocked after reveal "+variant);
                        }
                        if(kind>=9&&t>cue&&t<finish&&Math.Abs((t-cue)/(finish-cue)-.68)<.01)Verify(empty>0,"reveal did not advance "+kind);
                        if(kind==10&&t==.893){
                            int red=0;
                            for(int p=0;p<data.Length;p+=4)if(data[p+2]>120&&data[p+2]>data[p+1]*2&&data[p+3]>180)red++;
                            Console.WriteLine("iris {0}x{1} red={2} clear={3} pixels={4}",pixelWidth,pixelHeight,red,empty,data.Length/4);
                            Verify(red>125&&empty>data.Length/8,"iris missing or opaque backplate");
                        }
                        if(kind>=9 && t==.26)Verify(data[3]==0&&data[data.Length-1]==0,"backdrop "+kind);
                        if(kind!=1&&t==0)Verify(empty==data.Length/4,"backplate at start "+variant);
                        if(kind<9&&kind!=1&&t==.14)Verify(empty>data.Length/8&&empty<data.Length/4,"missing clean first frame "+variant);
                        if(kind==7&&t<=.26)Verify(data[3]==0&&data[data.Length-1]==0,"green corners");
                    }
                }
            }
            PortalArt.FireStyle=0;
            Console.WriteLine("PASS transparent starts, opaque cue and clear finish in portrait and landscape, three fire presets and preferences");
            int skin;bool motion,speaker,title;
            if(PortalArt.Names.Length==12){
                foreach(int legacy in new[]{11,12,13,14})
                    Verify(PortalHost.Decode(legacy+",1,0,1",out skin,out motion,out speaker,out title)&&skin==11&&motion&&!speaker&&title,"3.9 theme migration");
                SealCheck();
                Verify(PortalAudio.Tracks[11]=="raijin","transit sound mapping");
                double initial=PortalArt.HitX;
                for(int n=0;n<50;n++){
                    PortalArt.NextLanding();
                    Verify(PortalArt.HitX>=.2&&PortalArt.HitX<=.8&&PortalArt.HitY>.24&&PortalArt.HitY<.48,"impact range");
                }
                Verify(PortalArt.HitX!=initial,"fixed impact");
                using(var player=new PortalAudio()){
                    int hz;var tail=player.Dismissal(9,out hz);
                    Verify(hz==48000&&tail.Length==127680,"dismiss audio");
                }
            }
            Verify(PortalHost.Decode("1,1,1",out skin,out motion,out speaker,out title)&&!title&&skin==1,"legacy settings");
            Verify(PortalHost.Decode("0,1,1,1",out skin,out motion,out speaker,out title)&&title,"title setting");
            Environment.SetEnvironmentVariable("YZ_DROP_TAG","fixture:");
            foreach(string mode in ReelPack.With(new[]{"","stone","twin"},"warp","smoke","blink"))
            using(var native=Process.Start(new ProcessStartInfo(Path.GetFullPath(@"core\portal-probe.exe"),mode){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true})){
                for(int tries=0;tries<40&&!native.HasExited&&native.MainWindowHandle==IntPtr.Zero;tries++){Pump(25);native.Refresh();}
                Verify(!native.HasExited,"native startup error "+(native.HasExited?native.ExitCode:0));
                using(var p=new PortalHost(native.MainWindowHandle,true)){
                    if(mode=="stone"){p.Pick(1);p.ShowControls(true);}
                    if(mode=="twin")p.Pick(4);
                    if(mode=="warp")p.Pick(10);
                    if(mode=="smoke")p.Pick(9);
                    if(mode=="blink")p.Pick(11);
                    for(int tries=0;tries<340&&!native.HasExited;tries++)Pump(50);
                    Verify(native.HasExited,"probe timeout");
                    string output=native.StandardOutput.ReadToEnd();Console.WriteLine(output);
                    if(mode=="warp"||mode=="smoke"||mode=="blink"){
                        Verify(native.ExitCode==0&&output.Contains("PASS frameless close"),"native "+mode+" failed "+native.ExitCode);
                        continue;
                    }
                    Verify(output.Split(new[]{"fixture:@pocket"},StringSplitOptions.None).Length==2,"right click on grip only");
                    Verify(native.ExitCode==0&&output.Contains("PASS cached moves 120/120"),"native motion / reveal "+native.ExitCode+" syncs "+p.Moves);
                }
            }
            var fixture=new Window{Title="Offline geometry test",ShowActivated=false,ShowInTaskbar=false,
                Width=288,Height=646,Left=-11000,Top=-11000,WindowStartupLocation=WindowStartupLocation.Manual};
            fixture.Show();Pump(180);
            var h=new WindowInteropHelper(fixture).Handle;
            using(var p=new PortalHost(h,true)){
                Pump(260);VerifyFit(p,h);Verify(!p.Released,"early frame");Pump(1250);Verify(p.Released,"no reveal");p.ShowControls(true);Pump(80);VerifyFit(p,h);p.ShowControls(false);Pump(80);VerifyFit(p,h);
                Verify(GetForegroundWindow()!=p.BarHandle&&GetForegroundWindow()!=p.RimHandle,"focus changed");
                for(int i=0;i<PortalArt.Names.Length;i++){
                    Verify(PortalHost.Picks.Hit(new Point(28+i%3*122,53+i/3*83))==new int[]{1,7,0,2,3,4,5,6,8,9,10,11}[i],"hit target");
                    p.Pick(i);Pump(150);Verify(p.theme==i,"skin change");VerifyFit(p,h);
                }
                // Test a switch during a running mirror. The mock owner accepts replay
                // but never reads a device, so the renderer must gate the client itself.
                Pump(1900);
                foreach(int kind in ReelPack.With(new[]{1,7,0},9,10,11)){
                    Verify(p.Released,"need a live session");p.Pick(kind);
                    Verify(!p.Released,"missing mask "+kind);Pump(350);
                    Verify(!p.Released,"early mask release "+kind);Pump((int)(1000*PortalArt.Duration(kind))+190);
                    Verify(p.Released,"stuck mask "+kind);
                }
                foreach(int side in new[]{1,2,0}){
                    Verify(PortalHost.PairNotice(h,side),"send pair");Pump(80);
                    Verify(PortalArt.PairSide==side,"pair colour");
                }
                foreach(int id in PortalArt.Order){
                    var trail=new PortalArt.Trail();
                    var rect=new Rect(0,0,250,510);
                    trail.Advance(rect,id,0,635);rect.Offset(36,18);trail.Advance(rect,id,.04,635);
                    Verify(trail.Active,"trail on move "+id);
                    using(var dc=new DrawingVisual().RenderOpen())trail.PaintScene(dc);
                    trail.Notify(id,.08,9);trail.Advance(rect,id,.12,635);
                    using(var dc=new DrawingVisual().RenderOpen())trail.PaintScene(dc);
                    trail.Advance(rect,id,3,635);Verify(!trail.Active,"settled "+id);
                    p.Pick(id);
                    int previous=p.Renders;var sw=Stopwatch.StartNew();
                    Pump(Math.Max(1950,(int)(1000*PortalArt.CurtainEnd(id))+100));
                    double rate=(p.Renders-previous)/sw.Elapsed.TotalSeconds;
                    Console.WriteLine("Theme {0}: {1:0.0} OnRender calls/sec",id,rate);
                    Verify(rate>0,"animation not advancing");
                }
                p.Pick(4);Pump(180);Verify(!p.Released,"early replay");
                p.Pick(0);p.Pick(PortalHost.MotionItem);Pump(100);Verify(!p.animate,"reduce motion");
                int frozen=p.Renders;Pump(180);Verify(p.Renders==frozen,"motion still running");
                fixture.Left=-11750;fixture.Top=-10300;fixture.Width=624;fixture.Height=324;Pump(240);VerifyFit(p,h);
                fixture.Width=213;fixture.Height=455;Pump(210);VerifyFit(p,h);
                p.Action(2);Pump(300);
                Verify(!IsWindowVisible(p.BarHandle)&&!IsWindowVisible(p.RimHandle),"minimized");
                ShowWindow(h,4);Pump(300);VerifyFit(p,h);
                p.Action(4);Pump(300);Verify(p.IsDone,"close owner");
            }
            app.Shutdown();
            Console.WriteLine("PASS "+PortalArt.Names.Length+" themes, title/client geometry, click-through, no focus, resize, portrait, landscape, reduced motion, minimize/restore, close");
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
