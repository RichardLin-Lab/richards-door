using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed class LiveLens {
    const int Width=1440,Height=900;
    internal const string Poster="event-horizon.png";
    const DllImportSearchPath Search=DllImportSearchPath.AssemblyDirectory|DllImportSearchPath.System32;
    [DefaultDllImportSearchPaths(Search)]
    [DllImport("Richard.Lens.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr lens_create();
    [DefaultDllImportSearchPaths(Search)]
    [DllImport("Richard.Lens.dll",CallingConvention=CallingConvention.Cdecl)] static extern void lens_free(IntPtr lens);
    [DefaultDllImportSearchPaths(Search)]
    [DllImport("Richard.Lens.dll",CallingConvention=CallingConvention.Cdecl)] static extern void lens_render(IntPtr lens,double sec,[Out] int[] pixels,int count);
    readonly Window owner;
    readonly Image image;
    readonly Stopwatch time=new Stopwatch();
    WriteableBitmap bitmap;
    int[] pixels;
    IntPtr lens;
    bool requested,running,busy,closed,failed;
    double next;
    internal int Presented{get;private set;}
    internal LiveLens(Window window,Image backdrop){
        owner=window;image=backdrop;
        owner.IsVisibleChanged+=(s,e)=>Sync();
        owner.StateChanged+=(s,e)=>Sync();
        owner.Closed+=(s,e)=>{closed=true;Sync();};
    }
    internal void Enable(bool value){requested=value;Sync();}
    void Sync(){
        bool active=requested&&owner.IsVisible&&owner.WindowState!=WindowState.Minimized&&!failed&&!closed;
        if(active!=running){
            running=active;
            if(running){
                time.Start();next=0;
                CompositionTarget.Rendering+=Tick;
            }else{
                time.Stop();CompositionTarget.Rendering-=Tick;
            }
        }
        if((closed||failed)&&!busy&&lens!=IntPtr.Zero){lens_free(lens);lens=IntPtr.Zero;}
    }
    void Compute(double seconds){
        if(lens==IntPtr.Zero){
            lens=lens_create();
            if(lens==IntPtr.Zero)throw new InvalidOperationException("黑洞渲染资源不足");
            pixels=new int[Width*Height];
        }
        lens_render(lens,seconds,pixels,pixels.Length);
    }
    void Present(){
        if(bitmap==null)bitmap=new WriteableBitmap(Width,Height,96,96,PixelFormats.Bgra32,null);
        if(!bitmap.TryLock(new Duration(TimeSpan.Zero)))return;
        try{
            if(bitmap.BackBufferStride!=Width*4)throw new InvalidOperationException("unexpected bitmap stride");
            Marshal.Copy(pixels,0,bitmap.BackBuffer,pixels.Length);
            bitmap.AddDirtyRect(new Int32Rect(0,0,Width,Height));
        }finally{bitmap.Unlock();}
        if(image.Source!=bitmap)image.Source=bitmap;
        Presented++;
    }
    // Exactly one frame may be in flight. Use elapsed time after a missed
    // refresh instead of queuing a backlog of CPU and UI work.
    async void Tick(object sender,EventArgs args){
        if(busy||!running)return;
        double sec=time.Elapsed.TotalSeconds;
        if(sec+.001<next)return;
        double dt=1.0/(owner.IsActive?60:20);
        next=next<sec-dt?sec+dt:next+dt;
        busy=true;
        try{
            await Task.Run(()=>Compute(sec));
            if(running)Present();
        }catch(Exception ex){
            failed=true;
            Trace.WriteLine(ex);
        }finally{busy=false;Sync();}
    }
#if LENS_FIXTURE
    internal void Sample(double t){
        if(busy||running)throw new InvalidOperationException("preview racing a live frame");
        Compute(t);Present();
    }
#endif
}
