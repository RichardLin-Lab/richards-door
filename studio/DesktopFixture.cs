using System;
using System.IO;
internal sealed partial class Studio {
    [STAThread] public static void OfflineMain(){
        var path=AppDomain.CurrentDomain.BaseDirectory;
        Bridge.Bin=Path.Combine(path,"fixture");
        Bridge.Config=Path.Combine(path,"test.config");
        File.WriteAllText(Path.Combine(Bridge.Bin,"state"),"desktop");
        var s=new Studio();
        s.Run(new string[0]);
    }
}
internal class FixtureEntry {
    [STAThread] public static void Main(){Studio.OfflineMain();}
}
