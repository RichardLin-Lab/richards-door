using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Net;

internal sealed class Device {
    public string Id, State, Name, Info, ListedModel;
    public bool? Sleeping, Locked;
    public string ScreenHint {
        get {
            if(Sleeping==true)return "已休眠";
            if(Locked==true)return "已锁屏";
            if(Locked==false && Sleeping==false)return "已解锁";
            return "";
        }
    }
    public bool Wireless { get { return Id.Contains(":") || Id.Contains("_adb-tls-connect"); } }
    public string Mode {get {return Wireless ? "无线" : "USB";}}
    public bool Ready {get{return State=="device";}}
    public override string ToString(){return Mode+"   "+Id+"   "+(Ready ? "已连接" : State=="unauthorized"?"待授权":"离线");}
}

internal static class Bridge {
    internal static string Bin=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"core");
    internal static string Config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"YingZhou","prefs.txt");
    public static string Q(string value){return "\""+value+"\"";}
    public static string SelectDevice(string id){
        if(!Regex.IsMatch(id,@"^[a-zA-Z0-9_.:\-\[\]%]+$"))throw new IOException("设备标识不受支持");
        return "-s "+Q(id)+" ";
    }
    static string ShellQuote(string s){return "'"+s.Replace("'","'\\''")+"'";}
    public static ProcessStartInfo StartInfo(string name,string args){
        return new ProcessStartInfo(Path.Combine(Bin,name),args){UseShellExecute=false,WorkingDirectory=Bin,
            CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
    }
    public static string Run(string args,int timeout=9000,string input=null){
        var psi=StartInfo("adb.exe",args);
        psi.RedirectStandardInput=input!=null;
        using(var p=Process.Start(psi)){
            var err=p.StandardError.ReadToEndAsync();
            if(input!=null){p.StandardInput.Write(input+"\n");p.StandardInput.Close();}
            var output=p.StandardOutput.ReadToEndAsync();
            if(!p.WaitForExit(timeout)){try{p.Kill();}catch{}throw new IOException("连接超时，请检查设备和网络");}
            string result=output.Result.Trim();
            var error=err.Result.Trim();
            if(p.ExitCode!=0 || Regex.IsMatch(result,@"(?im)^(failed|cannot|error:|failure|unable to)")){
                var reason=error+" "+result;
                if(reason.Contains("unauthorized"))throw new IOException("请在手机上允许 USB 调试");
                if(reason.Contains("INSTALL_FAILED"))throw new IOException("安装未完成，请检查版本、签名和手机确认提示");
                if(args.StartsWith("pair "))throw new IOException("配对失败，请重新获取配对端口与六位配对码");
                if(args.StartsWith("connect "))throw new IOException("连接失败，请核对连接端口，确认网络允许设备互访");
                throw new IOException("操作失败，请检查设备连接、存储空间和手机权限");
            }
            return result;
        }
    }
    public static List<Device> Find(){
        var list=new List<Device>();
        foreach(string line in Run("devices -l").Split('\n')){
            var m=Regex.Match(line,@"^(\S+)\s+(device|unauthorized|offline)\b");
            if(!m.Success)continue;
            var device=new Device{Id=m.Groups[1].Value,State=m.Groups[2].Value};
            if(device.Ready){
                var model=Regex.Match(line,@"(?:^|\s)model:(\S+)");
                if(model.Success)device.Name=device.ListedModel=CleanModel(model.Groups[1].Value.Replace('_',' '));
            }
            list.Add(device);
        }
        return list;
    }
    internal static void ParseScreen(Device d,string status){
        var power=Regex.Match(status,@"(?m)^\s*mWakefulness=(Awake|Asleep|Dozing|Dreaming)\b");
        var keyguard=Regex.Matches(status,@"(?m)^\s*(?:showing|mIsShowing)=(true|false)\b");
        d.Sleeping=power.Success?(bool?)(power.Groups[1].Value!="Awake"):null;
        d.Locked=keyguard.Count>0?(bool?)keyguard.Cast<Match>().Any(m=>m.Groups[1].Value=="true"):null;
    }
    public static void Screen(Device d){
        const string query="dumpsys power | grep 'mWakefulness='; dumpsys window policy | grep -E '^[[:space:]]*(showing|mIsShowing)='; true";
        ParseScreen(d,Run(SelectDevice(d.Id)+"shell "+Q(query),5000));
    }
    // Diagnostics only. Only boolean UI state leaves the device. A missing or
    // ambiguous field must never be treated as a visible system prompt.
    internal static bool PromptReported(string report){
        var flags=report.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
            .Select(x=>x.Trim()).Where(x=>x.Length!=0).ToArray();
        string[] expected={"mKeyguardOccluded=false","isPrimaryBouncerShowingOrWillBeShowing=true",
            "isAlternateBouncerShowing=false","mBouncerVisible=true","shadeFocused=true"};
        return flags.Length==expected.Length&&expected.All(x=>flags.Contains(x));
    }
    internal static bool SystemPromptVisible(string id){
        const string query=@"dumpsys activity service com.android.systemui/.SystemUIService KeyguardUpdateMonitor LightBarControllerImpl | grep -E '^[[:space:]]*(mKeyguardOccluded|isPrimaryBouncerShowingOrWillBeShowing|isAlternateBouncerShowing|mBouncerVisible)=(true|false)[[:space:]]*$'; dumpsys window displays | grep -E 'mCurrentFocus=Window\{[^}]* NotificationShade\}' >/dev/null && echo shadeFocused=true || echo shadeFocused=false";
        return PromptReported(Run(SelectDevice(id)+"shell "+Q(query),2200));
    }
    // Only run on an explicit open, never on a USB reconnect or device poll.
    public static Device PrepareDisplay(string id){
        var d=new Device{Id=id,State="device"};
        string shell=SelectDevice(id)+"shell ";
        Screen(d);
        if(d.Sleeping!=false){
            Run(shell+"input keyevent KEYCODE_WAKEUP",4000);
            for(int i=0;i<5&&d.Sleeping!=false;i++){
                System.Threading.Thread.Sleep(125);
                Screen(d);
            }
        }
        if(d.Sleeping==false&&d.Locked==true){
            // Ask Android to present its own authentication UI. A password
            // or biometric challenge stays in the system's control.
            try{Run(shell+"wm dismiss-keyguard",3500);}catch(IOException){}
            Screen(d);
        }
        return d;
    }
    static string CleanModel(string raw){
        if(String.IsNullOrWhiteSpace(raw))return null;
        string value=Regex.Replace(raw,@"[\p{C}\s]+"," ").Trim();
        if(value.Length>120||Regex.IsMatch(value,@"^(null|unknown|undefined|n/a|unspecified|\?+)$",RegexOptions.IgnoreCase))return null;
        return Regex.Replace(value,@"(?<=[\u4e00-\u9fff])(?=[A-Za-z])"," ");
    }
    // Use product properties, not the owner's editable Bluetooth/device nickname.
    static readonly string[] MarketKeys={"ro.product.marketname","ro.vendor.oplus.market.name",
        "ro.oppo.market.name","ro.oplus.market.name","ro.config.marketing_name","ro.product.vendor.marketname",
        "ro.product.odm.marketname","ro.vendor.oplus.market.enname"};
    internal static void ParseDetails(Device d,string report){
        var props=new Dictionary<string,string>();
        foreach(string row in report.Split('\n')){
            int at=row.IndexOf('=');
            if(at<=0)continue;
            var text=CleanModel(row.Substring(at+1));
            if(text!=null)props[row.Substring(0,at).Trim()]=text;
        }
        string name=null;
        foreach(var key in MarketKeys)if(props.TryGetValue(key,out name))break;
        if(name==null){
            if(!props.TryGetValue("ro.product.model",out name))name=d.ListedModel;
            string brand;
            if(name!=null&&props.TryGetValue("ro.product.brand",out brand)&&
                    Regex.IsMatch(name,@"^[A-Za-z]{1,6}[-_]?[0-9][A-Za-z0-9\-_/]*$")&&
                    !name.StartsWith(brand,StringComparison.OrdinalIgnoreCase))name=brand+" "+name;
        }
        d.Name=name??d.Name;
        var parts=new List<string>();
        string version;
        if(props.TryGetValue("ro.build.version.release",out version))parts.Add("Android "+version);
        var battery=Regex.Match(report,@"(?m)^\s*level:\s*(\d{1,3})\s*$");
        if(battery.Success&&Int32.Parse(battery.Groups[1].Value)<=100)parts.Add("电量 "+battery.Groups[1].Value+"%");
        d.Info=String.Join("   ·   ",parts);
    }
    public static void Update(Device d){
        string keys=String.Join(" ",MarketKeys)+" ro.product.model ro.product.brand ro.build.version.release";
        string cmd="for key in "+keys+"; do printf '%s=' $key; getprop $key; echo; done; dumpsys battery | grep -m 1 'level:'; true";
        ParseDetails(d,Run(SelectDevice(d.Id)+"shell "+Q(cmd)));
    }
    public static string Address(string addr){
        var parts=addr.Trim().Replace('：',':').Split(':');
        IPAddress ip;int port;
        if(parts.Length!=2 || !Regex.IsMatch(parts[0],@"^\d{1,3}(\.\d{1,3}){3}$") || !IPAddress.TryParse(parts[0],out ip) ||
            !Int32.TryParse(parts[1],out port) || port<1 || port>65535)
            throw new IOException("请输入手机上显示的 IPv4 地址和端口，如 192.168.1.8:37123");
        return ip.ToString()+":"+port;
    }
    public static string Destination(string file){
        if(Path.GetExtension(file).Equals(".apk",StringComparison.OrdinalIgnoreCase))return "安装应用";
        switch(PhoneDrop.Folder(file)){case "Pictures": return "图片";case "Movies":return "视频";default:return "下载";}
    }
    // Follows scrcpy app/src/file_pusher.c. Use a separate staging file so a failed transfer never replaces user data.
    public static string Send(string id,string path){
        var sel=SelectDevice(id);
        if(!File.Exists(path))throw new IOException("仅支持本地文件，文件夹请先压缩");
        path=Path.GetFullPath(path);
        if(Destination(path)=="安装应用"){
            var result=Run(sel+"install -r "+Q(path),600000);
            if(!result.Contains("Success"))throw new IOException("安装未完成，请查看手机提示");
            return "已安装";
        }
        var dir="/sdcard/"+PhoneDrop.Folder(path)+"/";
        var target=dir+Path.GetFileName(path);
        var temp=dir+".yingzhou-"+Guid.NewGuid().ToString("N")+".part";
        string quote=ShellQuote(target);
        var state=Run(sel+"shell "+Q("mkdir -p "+dir+" && if test -e "+quote+"; then echo exists; else echo new; fi"));
        if(state!="new")throw new IOException("同名文件已存在，已跳过");
        try{
            Run(sel+"push "+Q(path)+" "+Q(temp),3600000);
            var check=Run(sel+"shell "+Q("mv -n "+temp+" "+quote+" && if test -e "+temp+"; then echo exists; else echo done; fi"));
            if(check!="done")throw new IOException("同名文件已存在，已跳过");
        }catch{try{Run(sel+"shell rm -f "+temp);}catch{}throw;}
        if(dir!="/sdcard/Download/"){
            try{Run(sel+"shell "+Q("am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d 'file://"+Uri.EscapeDataString(target).Replace("%2F","/")+"'"));}catch{}
        }
        return "已存入"+Destination(path);
    }
}
