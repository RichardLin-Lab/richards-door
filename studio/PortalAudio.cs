using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

// One PCM buffer per opening. The visual clock follows the rendered samples,
// then continues on a monotonic timer once the short sound is finished.
internal sealed class PortalAudio : IDisposable {
    internal static readonly string[] Tracks=ReelPack.With(new string[]{"sling","nether","zipper","castle","twin","iris","shards","rick","sea"},"summon","kamui","raijin");
    static readonly double[] Gain={.29,.40,.55,.44,.32,.28,.25,.35,.38,.54,.48,.56};
    readonly string library;
    [StructLayout(LayoutKind.Sequential,Pack=2)]
    struct Format {public ushort type,channels;public uint rate,bytes;public ushort align,bits,extra;}
    [StructLayout(LayoutKind.Sequential)]
    struct Header {public IntPtr data;public uint length,recorded;public IntPtr user;public uint flags,loops;public IntPtr next,reserved;}
    [StructLayout(LayoutKind.Sequential)]
    struct Position {public uint type,value,pad;}
    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr handle,uint device,ref Format format,IntPtr cb,IntPtr state,int flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h,IntPtr hdr,int n);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h,IntPtr hdr,int n);
    [DllImport("winmm.dll")] static extern int waveOutGetPosition(IntPtr h,ref Position pos,int n);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h,IntPtr hdr,int n);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);
    static readonly int headerSize=Marshal.SizeOf(typeof(Header));
    IntPtr output,header,data;
    bool prepared;
    int rate;
    double offset,last,reported,length;
    readonly Stopwatch wall=new Stopwatch();
    readonly DispatcherTimer sweep=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(60)};
    internal bool Busy{get{return output!=IntPtr.Zero;}}
    public PortalAudio(string source=null){
        library=source??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"sounds");
        sweep.Tick+=(s,e)=>{
            if(!Busy)return;
            var hd=(Header)Marshal.PtrToStructure(header,typeof(Header));
            if((hd.flags&1)!=0||wall.Elapsed.TotalSeconds>length+.65)Stop();
        };
    }
    public string FileFor(int id,bool closing=false){
        if(id<0||id>=Tracks.Length)return null;
        // Only the opening is overridden in the local set. Dismissal still
        // reads the same sample range of the original 44.1 kHz recording.
        if(id==4&&!closing){
            string opening=Path.Combine(library,"twin-open.wav");
            if(File.Exists(opening))return opening;
        }
        string path=Path.Combine(library,Tracks[id]+".wav");
        return File.Exists(path)?path:null;
    }
    // Source positions, in seconds, for the built-in recordings only.
    // Check sample counts and rates before using any cut: other builds may
    // provide shorter replacements. Never splice an imported sound.
    struct Tail {
        public readonly int Rate,Frames;
        public readonly double Begin,Span,Level,Fade;
        public Tail(int hz,int frames,double begin,double span,double level,double fade){
            Rate=hz;Frames=frames;Begin=begin;Span=span;Level=level;Fade=fade;
        }
    }
    static readonly Tail[] tails={
        new Tail(48000,240000,2.624,.655,.78,.130), // sparks curling away
        new Tail(44100,418950,7.362,.658,.82,.168), // transit decay
        new Tail(44100, 75173, .294,.664,.83,.104), // zipper travel
        new Tail(44100,113337,1.199,.660,.92,.110), // far wooden stop
        new Tail(44100,115268,1.216,.662,.82,.132), // upper portal
        new Tail(44100,100229, .736,.660,.61,.125), // pupil contracts
        new Tail(44100, 88590, .952,.662,.95,.127), // small glass fragments
        new Tail(48000,107136,1.318,.667,.82,.110), // second, liquid snap
        new Tail(44100,143325,1.044,.663,.71,.110), // sea pulls back
        new Tail(48000,182736,1.823,.665,1.0,.093), // smoke, after the call
        new Tail(48000,184320,2.610,.803,.75,.087), // vortex, no speech
        new Tail(48000,139008,1.326,.638,.63,.148)  // flash, no impact
    };
    // The redistributable set has shorter clips. Only the sample counts
    // differ for the six effects with matching sync points.
    static readonly int[] publicFrames={19864,70957,69585,86216,84521,100229,88590,19212,99225};
    internal byte[] Cue(int id,out int hz){return ReadCue(id,false,out hz);}
    internal byte[] Dismissal(int id,out int hz){return ReadCue(id,true,out hz);}
    byte[] ReadCue(int id,bool closing,out int hz){
        hz=0;
        string path=FileFor(id,closing);if(path==null)return null;
        var kit=DoorKit.Active;bool custom=kit!=null&&kit.Skin==id&&kit.Sound!=null;
        if(closing&&(custom||id>=tails.Length))return null;
        byte[] f=custom?kit.Sound:File.ReadAllBytes(path);
        if(f.Length<44||BitConverter.ToInt32(f,0)!=0x46464952||BitConverter.ToInt32(f,8)!=0x45564157)return null;
        int p=12,channels=0,len=0;
        for(;p+8<=f.Length;){
            int tag=BitConverter.ToInt32(f,p);len=BitConverter.ToInt32(f,p+4);p+=8;
            if(len<0||len>f.Length-p)return null;
            if(tag==0x20746D66){
                if(len<16||BitConverter.ToUInt16(f,p)!=1||BitConverter.ToInt16(f,p+14)!=16)return null;
                hz=BitConverter.ToInt32(f,p+4);channels=BitConverter.ToInt16(f,p+2);
            }
            if(tag==0x61746164)break;
            p+=len+(len&1);len=0;
        }
        if(hz<8000||hz>192000||channels<1||channels>2||len==0)return null;
        int frames=len/(channels*2);
        double seconds=(double)frames/hz,skip=0,delay=0,span=seconds;
        double volume=Gain[id],fadeIn=.002,fadeOut=.036;
        if(closing){
            var cut=tails[id];
            if(hz!=cut.Rate||frames!=cut.Frames){
                if(id>=publicFrames.Length||hz!=44100||frames!=publicFrames[id])return null;
                if(id==0||id==7)cut=new Tail(hz,frames,0,seconds,.72,.064);
                if(id==1)cut=new Tail(hz,frames,.481,.665,.83,.13);
            }
            skip=cut.Begin;span=cut.Span;volume*=cut.Level;
            fadeIn=id==9?.009:.024;fadeOut=cut.Fade;
        }else{
            // Nether plays the whole selected transit sound, including the tail.
            // Its first crest at 1.56s opens the screen independently of playback length.
            if(!custom&&id==7&&seconds>2.1){skip=.155;span=1.15;}    // peak 0.99 -> 0.835
            if(!custom&&id==0&&seconds>4.8){skip=.46;span=1.85;}     // peak 1.62 -> 1.16
            // The six new CC0 mixes already contain their frame-aligned lead-ins.
            if(!custom&&id==7&&seconds<.6)delay=.3;
            if(!custom&&id==0&&seconds<.6)delay=.4;
            if(skip>0)fadeIn=.024;
            fadeOut=id==7?.13:id==0?.22:.036;
        }
        int first=(int)(hz*skip),count=Math.Min(frames-first,(int)Math.Round(span*hz)),lead=(int)Math.Round(delay*hz);
        var pcm=new byte[(count+lead)*4];
        fadeIn*=hz;fadeOut*=hz;
        for(int j=0;j<count;j++){
            double level=volume*Math.Min(1,Math.Min(j/fadeIn,(count-j-1)/fadeOut));
            for(int c=0;c<2;c++){
                int i=p+((first+j)*channels+c%channels)*2;
                short sample=(short)((short)(f[i]|(f[i+1]<<8))*level);
                int o=(lead+j)*4+2*c;
                pcm[o]=(byte)sample;pcm[o+1]=(byte)(sample>>8);
            }
        }
        // Retain the recorded attack, splice into the rushing sound and
        // move the impact forward. The transit and its tail stay in place.
        if(!closing&&id==11&&!custom&&hz==48000&&frames==139008){
            int advance=(int)Math.Round(hz*(.547-PortalArt.Contact));
            int start=hz*4/100,join=hz*11/100,end=hz*105/100;
            for(int j=start;j<join;j++){
                double weight=(j-start)/(double)(join-start);
                for(int ch=0;ch<4;ch+=2){
                    int dst=4*j+ch;
                    short a=BitConverter.ToInt16(pcm,dst),b=BitConverter.ToInt16(pcm,dst+4*advance);
                    short v=(short)(a+(b-a)*weight);
                    pcm[dst]=(byte)v;pcm[dst+1]=(byte)(v>>8);
                }
            }
            Buffer.BlockCopy(pcm,4*(join+advance),pcm,4*join,4*(end-advance-join));
            Array.Clear(pcm,4*(end-advance),4*advance);
        }
        return pcm;
    }
    public void Play(int id,bool enabled,bool closing=false){
        Stop();offset=last=reported=0;wall.Restart();
        if(!enabled)return;
        try{
            var pcm=ReadCue(id,closing,out rate);if(pcm==null||pcm.Length<4)return;
            var fmt=new Format{type=1,channels=2,rate=(uint)rate,bytes=(uint)(4*rate),align=4,bits=16};
            IntPtr device;
            if(waveOutOpen(out device,uint.MaxValue,ref fmt,IntPtr.Zero,IntPtr.Zero,0)!=0)return;
            output=device;data=Marshal.AllocHGlobal(pcm.Length);
            Marshal.Copy(pcm,0,data,pcm.Length);header=Marshal.AllocHGlobal(headerSize);
            Marshal.StructureToPtr(new Header{data=data,length=(uint)pcm.Length},header,false);
            prepared=waveOutPrepareHeader(output,header,headerSize)==0;
            length=pcm.Length/(4.0*rate);
            wall.Restart();
            if(!prepared||waveOutWrite(output,header,headerSize)!=0){Stop();return;}
            sweep.Start();
        }catch(Exception){Stop();}
    }
    internal double Elapsed{
        get{
            double now=wall.Elapsed.TotalSeconds;
            if(Busy){
                var pos=new Position{type=2};
                if(waveOutGetPosition(output,ref pos,12)==0){
                    double measured=pos.type==2?pos.value/(double)rate:pos.type==4?pos.value/(4.0*rate):pos.type==1?pos.value*.001:now;
                    if(measured==0&&now<.19){offset=now;return last;}
                    if(measured>reported&&measured<=now+.08&&now-measured<.30){
                        double drift=now-offset-measured;
                        offset+=reported==0?drift:Math.Max(-.002,Math.Min(.002,drift*.2));
                        reported=measured;
                    }
                }
            }
            last=Math.Max(last,now-offset);return last;
        }
    }
    public void Stop(){
        sweep.Stop();
        if(Busy){
            waveOutReset(output);
            if(prepared)waveOutUnprepareHeader(output,header,headerSize);
            waveOutClose(output);output=IntPtr.Zero;
        }
        prepared=false;
        if(header!=IntPtr.Zero){Marshal.FreeHGlobal(header);header=IntPtr.Zero;}
        if(data!=IntPtr.Zero){Marshal.FreeHGlobal(data);data=IntPtr.Zero;}
    }
    public void Dispose(){Stop();}
}
