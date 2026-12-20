using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

[assembly: AssemblyTitle("Richard的门 · 安装程序")]
[assembly: AssemblyProduct("Richard的门")]
[assembly: AssemblyCompany("RichardLin-Lab")]
[assembly: AssemblyVersion(BuildInfo.Release + ".0")]
[assembly: AssemblyFileVersion(BuildInfo.Release + ".1")]
[assembly: AssemblyInformationalVersion(BuildInfo.Release)]
internal static class InstallEngine
{
    internal const string Version = BuildInfo.Release;
    internal const long InstalledBytes = BuildInfo.Size;
    internal static string DefaultPath {
        get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Richard的门");}
    }
    [DllImport("msi.dll", CharSet=CharSet.Unicode)]
    private static extern int MsiQueryProductState(string product);

    static Stream Resource(string name) {
        var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if(stream==null)throw new InvalidDataException("安装包不完整，请重新下载。");
        return stream;
    }
    static string Text(string name) {
        using(var r=new StreamReader(Resource(name),Encoding.UTF8,true))return r.ReadToEnd();
    }
    static string Digest(Stream s) {
        using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");
    }
    static string[] Manifest() {
        return Text("manifest.txt").Split(new char[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
    }
    internal static void ShowCredits() {
        var area=new TextBox {
            Text=Text("credits.txt"), IsReadOnly=true, TextWrapping=TextWrapping.Wrap,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            Foreground=Brushes.WhiteSmoke, Background=new SolidColorBrush(Color.FromRgb(24,23,26)),
            BorderThickness=new Thickness(0), Padding=new Thickness(22,18,22,18),
            FontFamily=new FontFamily("Microsoft YaHei UI"),FontSize=14
        };
        new Window {
            Owner=Application.Current.MainWindow, Title="音效出处与致谢  ·  Richard的门",
            WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=Math.Min(660,SystemParameters.WorkArea.Width-30),Height=Math.Min(550,SystemParameters.WorkArea.Height-40),
            Content=area,ShowInTaskbar=false
        }.ShowDialog();
    }
    static string Validate(string target) {
        if(String.IsNullOrWhiteSpace(target) || target.Length<4 || target[1]!=':' || (target[2]!='\\' && target[2]!='/')
            || !Char.IsLetter(target[0]) || target.IndexOf('"')>=0 || target.IndexOf(':',2)>=0)
            throw new IOException("请选择本机磁盘上的安装文件夹。");
        string path=Path.GetFullPath(target).TrimEnd('\\','/');
        if(path.Length<4||path.Length>180)throw new IOException("请选用较短的独立文件夹路径。");
        foreach(var segment in path.Substring(3).Split('\\'))
            if(segment.EndsWith(".")||segment.EndsWith(" ")||segment.Length==0)throw new IOException("请检查文件夹名称。");
        if(File.Exists(path))throw new IOException("已存在同名文件，请更换安装位置。");
        for(var p=new DirectoryInfo(path);p!=null;p=p.Parent)
            if(p.Exists && (p.Attributes & FileAttributes.ReparsePoint)!=0)
                throw new IOException("请选择普通文件夹，避免安装到链接指向的位置。");
        if(Directory.Exists(path))
            foreach(var f in Directory.EnumerateFileSystemEntries(path))
                throw new IOException("安装位置已有文件。请选择空文件夹。");
        var drive=new DriveInfo(Path.GetPathRoot(path));
        if(!drive.IsReady || drive.DriveType==DriveType.Network || drive.AvailableFreeSpace<InstalledBytes+5*1024*1024)
            throw new IOException("请检查本地磁盘是否可用，并预留足够空间。");
        return path;
    }
    static string Explain(int code) {
        switch(code) {
            case 1618: return "Windows 正在安装其他软件，请稍后重试。";
            case 1638: return "已有安装记录，请先从 Windows 设置中卸载 Richard的门。";
            case 1603: return "Windows 未能写入所选目录。请关闭正在运行的程序，选择当前用户可写的文件夹。";
            case 1625: return "此电脑的管理策略限制了安装，请联系管理员。";
            case 1633: return "此安装包适用于 Windows x64。";
            default: return "安装未完成，请检查磁盘空间和文件夹权限。";
        }
    }
    static string RunInstall(string path,bool desktop,Action<int> progress) {
        if(MsiQueryProductState(BuildInfo.Product)==5)throw new IOException(Explain(1638));
        string link=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"Richard的门.lnk");
        bool collision=desktop && File.Exists(link);
        string[] files=Manifest();
        string temp=Path.Combine(Path.GetTempPath(),"RichardsDoor-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        string msi=Path.Combine(temp,"RichardsDoor.msi");
        int code=0;
        try {
            using(var source=Resource("app.msi"))
            using(var output=new FileStream(msi,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                byte[] buffer=new byte[512*1024];
                int count,last=-1;
                while((count=source.Read(buffer,0,buffer.Length))!=0){
                    output.Write(buffer,0,count);
                    int p=(int)(source.Position*20/source.Length);
                    if(p!=last){last=p;progress(p);}
                }
            }
            using(var locked=File.Open(msi,FileMode.Open,FileAccess.Read,FileShare.Read)){
                if(Digest(locked)!=BuildInfo.Hash)throw new InvalidDataException("安装包校验失败，请重新下载。");
                progress(24);
                string args="/i \""+msi+"\" /qn /norestart ALLUSERS=2 MSIINSTALLPERUSER=1 APPDIR=\""+path+"\" DESKTOPLINK="+(desktop&&!collision?"1":"0");
                var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),args){
                    UseShellExecute=false, CreateNoWindow=true, WorkingDirectory=temp
                };
                using(var p=Process.Start(start)){
                    int last=24;
                    while(!p.WaitForExit(160)){
                        int installed=0;
                        foreach(string file in files)if(File.Exists(Path.Combine(path,file.Substring(66))))installed++;
                        int amount=24+installed*62/files.Length;
                        if(amount>last){progress(amount);last=amount;}
                    }
                    code=p.ExitCode;
                }
            }
        } finally {
            try {File.Delete(msi);Directory.Delete(temp,false);} catch(IOException){} catch(UnauthorizedAccessException){}
        }
        if(code!=0 && code!=3010)throw new IOException(Explain(code)+"  ("+code+")");
        progress(87);
        for(int i=0;i<files.Length;i++){
            string rel=files[i].Substring(66);
            using(var s=File.OpenRead(Path.Combine(path,rel)))
                if(Digest(s)!=files[i].Substring(0,64))throw new InvalidDataException("文件校验失败，请从 Windows 设置中卸载后重新安装。\n"+rel);
            if(i%6==0)progress(87+(i+1)*12/files.Length);
        }
        progress(100);
        if(code==3010)return "请重启 Windows 后再使用。";
        if(collision)return "已保留桌面的同名快捷方式。新程序位于 "+path;
        return desktop ? "" : "已安装到 "+path;
    }
    internal static string Install(string path,bool desktop,Action<int> progress) {
        using(var mutex=new Mutex(false,@"Local\RichardLinLab.RichardsDoor.Install")) {
            try {if(!mutex.WaitOne(0))throw new IOException("已有安装程序在运行。");}
            catch(AbandonedMutexException){}
            try {return RunInstall(Validate(path),desktop,progress);}
            finally {mutex.ReleaseMutex();}
        }
    }
    [STAThread] static int Main(string[] args) {
        if(args.Length==1 && args[0]=="--verify-package"){
            using(var s=Resource("app.msi"))return Digest(s)==BuildInfo.Hash && Manifest().Length==79 ? 0 : 1;
        }
        try {SetupUI.Run(); return 0;}
        catch(Exception e){MessageBox.Show(e.Message,"Richard的门 · 安装",MessageBoxButton.OK,MessageBoxImage.Error);return 1;}
    }
}

