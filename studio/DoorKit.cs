using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// A .door is data only: a manifest, a horizontal PNG film strip and optional PCM audio.
// Never extract archive names to disk, load scripts, follow links, or accept XAML.
internal sealed class DoorKit {
    internal static string Folder=Path.Combine(Path.GetDirectoryName(PortalHost.Prefs),"doors");
    internal static DoorKit Active;
    internal string Name,Key;
    internal int Skin,Rate;
    BitmapSource[] images;
    internal byte[] Sound;
    static string Selector {get{return Path.Combine(Folder,"active.txt");}}
    public override string ToString(){return Name;}
    static int Number(Dictionary<string,string> map,string k,int min,int max){
        int n;
        if(map.ContainsKey(k)&&int.TryParse(map[k],out n)&&n>=min&&n<=max)return n;
        throw new InvalidDataException("参数无效 "+k);
    }
    static int Big(byte[] f,int p){return f[p]<<24|f[p+1]<<16|f[p+2]<<8|f[p+3];}
    static byte[] Part(ZipArchiveEntry e,int cap){
        if(e==null||e.Length<=0||e.Length>cap)throw new InvalidDataException("文件缺失或过大");
        using(var s=e.Open()){
            byte[] data=new byte[(int)e.Length];int at=0,n;
            while(at<data.Length&&(n=s.Read(data,at,data.Length-at))>0)at+=n;
            if(at!=data.Length||s.ReadByte()!=-1)throw new InvalidDataException("压缩包长度异常");
            return data;
        }
    }
    internal static DoorKit Load(byte[] bytes,bool metadata=false){
        using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
            var names=new HashSet<string>();
            foreach(var e in zip.Entries){
                if((e.FullName!="door.ini"&&e.FullName!="frame.png"&&e.FullName!="open.wav")||!names.Add(e.FullName))
                    throw new InvalidDataException("主题包只能包含 door.ini、frame.png 和可选的 open.wav");
            }
            var meta=Encoding.UTF8.GetString(Part(zip.GetEntry("door.ini"),2048)).TrimStart('\ufeff');
            var map=new Dictionary<string,string>();
            foreach(string raw in meta.Split('\n')){
                string line=raw.Trim();
                if(line.Length==0)continue;
                int sep=line.IndexOf('=');
                if(sep<1)throw new InvalidDataException("主题信息格式错误");
                map.Add(line.Substring(0,sep).Trim(),line.Substring(sep+1).Trim());
            }
            var kit=new DoorKit();
            if(!map.TryGetValue("name",out kit.Name)||!Regex.IsMatch(kit.Name,@"^[\p{L}\p{N} _·-]{1,24}$"))
                throw new InvalidDataException("请使用 1 至 24 字的主题名");
            kit.Skin=Number(map,"base",0,8);
            int frames=Number(map,"frames",1,32);
            kit.Rate=Number(map,"fps",1,60);
            if(metadata)return kit;
            var png=Part(zip.GetEntry("frame.png"),8*1024*1024);
            if(png.Length<33||Big(png,0)!=unchecked((int)0x89504E47)||Big(png,4)!=0x0D0A1A0A||Big(png,12)!=0x49484452)throw new InvalidDataException("需要 PNG 图片");
            int w=Big(png,16),h=Big(png,20);
            if(w<frames*32||w>16384||h<32||h>4096||w%frames!=0||w*(long)h>8500000)throw new InvalidDataException("请检查帧数和图片尺寸");
            var image=new PngBitmapDecoder(new MemoryStream(png),BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad).Frames[0];
            image.Freeze();kit.images=new BitmapSource[frames];
            for(int i=0;i<frames;i++){
                var crop=new CroppedBitmap(image,new Int32Rect(i*w/frames,0,w/frames,h));crop.Freeze();kit.images[i]=crop;
            }
            if(names.Contains("open.wav")){
                var wave=Part(zip.GetEntry("open.wav"),2400000);
                if(wave.Length<48||BitConverter.ToInt32(wave,0)!=0x46464952||BitConverter.ToInt32(wave,8)!=0x45564157||
                   BitConverter.ToInt32(wave,12)!=0x20746D66||BitConverter.ToInt32(wave,16)!=16||BitConverter.ToInt16(wave,20)!=1||
                   BitConverter.ToInt16(wave,22)!=2||BitConverter.ToInt32(wave,24)!=44100||BitConverter.ToInt16(wave,34)!=16||
                   BitConverter.ToInt32(wave,36)!=0x61746164||BitConverter.ToInt32(wave,40)!=wave.Length-44||wave.Length%4!=0)
                    throw new InvalidDataException("需要标准 44 字节头、44.1 kHz 双声道 16 位 PCM WAV");
                kit.Sound=wave;
            }
            return kit;
        }
    }
    internal static DoorKit Read(string file,bool metadata=false){
        using(var s=File.OpenRead(file)){
            if(s.Length>12582912||s.Length<24)throw new InvalidDataException("主题包大小限制为 12 MB");
            var bytes=new BinaryReader(s).ReadBytes((int)s.Length);
            var k=Load(bytes,metadata);k.Key=Path.GetFileNameWithoutExtension(file);return k;
        }
    }
    internal static DoorKit Import(string file){
        if(new FileInfo(file).Length>12582912)throw new InvalidDataException("主题包过大");
        byte[] data=File.ReadAllBytes(file);var k=Load(data);
        using(var hash=System.Security.Cryptography.SHA256.Create())
            k.Key=BitConverter.ToString(hash.ComputeHash(data)).Replace("-","");
        Directory.CreateDirectory(Folder);
        string path=Path.Combine(Folder,k.Key+".door");
        if(!File.Exists(path))File.WriteAllBytes(path,data);
        return k;
    }
    internal static void Select(DoorKit kit){
        if(kit==null&&Active==null&&!File.Exists(Selector))return;
        Directory.CreateDirectory(Folder);
        var temp=Selector+"."+Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,kit==null?"":kit.Key);
        if(File.Exists(Selector))File.Replace(temp,Selector,null);else File.Move(temp,Selector);
        Active=kit;
    }
    internal static void Sync(){
        try{
            string key=File.Exists(Selector)?File.ReadAllText(Selector).Trim():"";
            if(Active!=null&&Active.Key==key)return;
            Active=Regex.IsMatch(key,"^[A-F0-9]{64}$")?Read(Path.Combine(Folder,key+".door")):null;
        }catch{Active=null;}
    }
    internal void Draw(DrawingContext d,Rect b,double stamp){
        var outer=b;outer.Inflate(40,40);
        var clip=new GeometryGroup{FillRule=FillRule.EvenOdd};
        clip.Children.Add(new RectangleGeometry(outer));clip.Children.Add(new RectangleGeometry(b));
        d.PushClip(clip);
        d.DrawImage(images[(int)(Math.Max(0,stamp)*Rate%images.Length)],outer);
        d.Pop();
    }
}
