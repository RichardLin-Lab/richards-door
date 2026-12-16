using System;
using System.IO;
// Offline test fixture only. Never included in the desktop application.
internal static class Fixture {
    public static int Main(string[] args) {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        if(args.Length>2&&args[0]=="-s"&&args[1]=="fixture001"&&Array.IndexOf(args,"--no-power-on")>=0){
            File.AppendAllText("calls.txt","cast,");return 0;
        }
        if(args[0]=="pair" && args.Length==2 && args[1]=="192.168.1.5:44444" && Console.ReadLine()=="123456"){
            File.WriteAllText("state","paired");Console.WriteLine("Successfully paired to "+args[1]);return 0;}
        if(args[0]=="connect" && File.ReadAllText("state")=="paired" && args[1]=="192.168.1.5:40000"){
            File.WriteAllText("state","wifi");Console.WriteLine("connected to "+args[1]);return 0;}
        if(args.Length>=4&&args[0]=="-s"&&File.ReadAllText("state")=="dual"){
            if(args[2]=="pull"&&args[1]=="fixture001"){
                File.WriteAllText(args[4],"fixture-payload-612");
                return 0;
            }
            if(args[2]=="push"){
                if(args[1]!="fixture002"||!args[4].StartsWith("/sdcard/Pictures/.yingzhou-"))return 1;
                File.WriteAllText("delivered",args[1]+":"+File.ReadAllText(args[3]));return 0;
            }
            if(args[2]=="shell"){
                string cmd=args[3];
                if(cmd.StartsWith("find ")){
                    if(cmd.Contains("-type f"))Console.Write("/sdcard/Download/合照 2.png\0/sdcard/Download/../skip\0/sdcard/Download/.hidden\0");
                    else Console.Write("/sdcard/Download/Travel\0");
                    return 0;
                }
                if(cmd.StartsWith("mkdir ")){Console.WriteLine(File.Exists("delivered")?"exists":"new");return 0;}
                if(cmd.StartsWith("mv -n ")){Console.WriteLine("done");return 0;}
                if(cmd.StartsWith("am broadcast"))return 0;
            }
        }
        if(args[0]=="devices"){
            Console.WriteLine("List of devices attached");
            switch(File.ReadAllText("state")){
                case "dual":Console.WriteLine("fixture001 device model:First");Console.WriteLine("fixture002 device model:Second");break;
                case "desktop": Console.WriteLine("fixture001 device model:OfflineTest");break;
                case "usb": Console.WriteLine("fixture001 device model:Fixture");break;
                case "noauth": Console.WriteLine("fixture001 unauthorized");break;
                case "wifi": Console.WriteLine("192.168.1.5:40000 device model:Fixture");break;
            }
            return 0;
        }
        if(args[0]=="-s" && args[2]=="shell"){
            var state=File.ReadAllText("state");
            if(state=="desktop"&&args[3].Contains("SystemUIService")){
                Console.WriteLine("mKeyguardOccluded=false\nisPrimaryBouncerShowingOrWillBeShowing=true\nisAlternateBouncerShowing=false\nmBouncerVisible=true\nshadeFocused=true");
                return 0;
            }
            if(args.Length>3&&args[3]=="input"){
                if(args.Length!=6||args[4]!="keyevent"||args[5]!="KEYCODE_WAKEUP")throw new Exception("unexpected interaction");
                File.AppendAllText("calls.txt","wake,");File.WriteAllText("state","locked");return 0;
            }
            if(args.Length>3&&args[3]=="wm"){
                if(args.Length!=5||args[4]!="dismiss-keyguard")throw new Exception("unexpected wm");
                File.AppendAllText("calls.txt","system,");if(state=="trusted")File.WriteAllText("state","usb");return 0;
            }
            if(args.Length>3&&args[3].Contains("dumpsys power")){
                if(state=="sleep"||state=="locked"||state=="trusted"||state=="desktop"){
                    Console.WriteLine("mWakefulness="+(state=="sleep"?"Dozing":"Awake")+"\nshowing=true");return 0;
                }
                Console.WriteLine("  mWakefulness=Awake\n      showing=false\n      secure=true");return 0;}
            Console.WriteLine("ro.product.marketname="+(state=="wifi"?"Pixel Tablet":"Pixel 9 Pro")+"\nro.product.model=Fixture\nro.build.version.release=16\nlevel: 65\n/dev/fuse 400000000 350000000 50000000 87% /storage\nPhysical size: 1264x2780");return 0;}
        return 1;
    }
}
