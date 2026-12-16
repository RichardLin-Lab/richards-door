using System;
using System.IO;
using System.Windows;

internal static class CheckDoors {
    [STAThread]
    static int Main(string[] args) {
        new Application();
        foreach (string filename in args) {
            try {
                var kit = DoorKit.Read(filename);
                Console.WriteLine("{0} / {1} / {2} fps", kit.Name, kit.Skin, kit.Rate);
            } catch (Exception ex) {
                Console.Error.WriteLine("{0} - {1}", Path.GetFileName(filename), ex.Message);
                return 1;
            }
        }
        return args.Length == 0 ? 1 : 0;
    }
}
