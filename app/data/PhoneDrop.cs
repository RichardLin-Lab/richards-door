using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Text.RegularExpressions;

internal static class PhoneDrop {
    static readonly string Tools = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        @"Programs\scrcpy-win64-v5.1");

    public static string Folder(string path) {
        switch (Path.GetExtension(path).ToLowerInvariant()) {
            case ".jpg": case ".jpeg": case ".png": case ".gif": case ".webp":
            case ".heic": case ".heif": case ".avif": case ".bmp": case ".dng":
                return "Pictures";
            case ".mp4": case ".mov": case ".webm": case ".mkv": case ".m4v":
            case ".avi": case ".3gp": case ".ts": case ".flv":
                return "Movies";
            default: return "Download";
        }
    }
    static string Adb(string args) {
        var psi = new ProcessStartInfo(Path.Combine(Tools, "adb.exe"), args) {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8
        };
        using (var p = Process.Start(psi)) {
            var output = p.StandardOutput.ReadToEndAsync();
            var error = p.StandardError.ReadToEndAsync();
            p.WaitForExit();
            if (p.ExitCode != 0)
                throw new IOException((error.Result + " " + output.Result).Trim());
            return output.Result.Trim();
        }
    }
    public static string Device() {
        string serial = Adb("-d get-serialno");
        if (!Regex.IsMatch(serial, @"^[a-zA-Z0-9._-]+$") || serial == "unknown")
            throw new IOException("请连接一台已授权 USB 调试的安卓设备。");
        return serial;
    }
    public static string Send(string serial, string path) {
        if (!File.Exists(path)) throw new IOException("请拖入文件，暂不接收文件夹。");
        path = Path.GetFullPath(path);
        string dir = Folder(path);
        string target = "/sdcard/" + dir + "/" + Path.GetFileName(path);
        string quoted = "'" + target.Replace("'", "'\\''") + "'";
        string prefix = "-s " + serial + " ";
        string state = Adb(prefix + "shell \"test -d /sdcard/" + dir +
            " || exit 1; if test -e " + quoted + "; then echo exists; else echo new; fi\"");
        if (state != "new") throw new IOException("目标已存在或无法检查，已跳过。");
        Adb(prefix + "push \"" + path + "\" \"" + target + "\"");
        if (dir != "Download") {
            try {
                Adb(prefix + "shell \"am broadcast -a android.intent.action.MEDIA_SCANNER_SCAN_FILE -d " +
                    "'file://" + Uri.EscapeDataString(target).Replace("%2F","/") + "'\"");
            } catch (IOException) { return target + "（请稍后刷新相册）"; }
        }
        return target;
    }
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        try {
            string serial = Device();
            if (args.Length == 0) {
                Process.Start(new ProcessStartInfo(Path.Combine(Tools,"scrcpy.exe"),
                    "-s " + serial + " --no-audio --window-height=700 --max-size=1600 --pause-on-exit=if-error") {
                    UseShellExecute = false, WorkingDirectory = Tools
                });
                return;
            }
            int count = 0;
            var report = new StringBuilder();
            foreach (string file in args) {
                string line;
                try { line = Send(serial, file); count++; }
                catch (Exception ex) { line = Path.GetFileName(file) + "  " + ex.Message; }
                if (report.Length < 600) report.AppendLine(line);
            }
            MessageBox.Show("已传输 " + count + " / " + args.Length + " 个文件\n\n" + report +
                (report.Length >= 600 ? "\n仅显示部分记录。" : ""), "手机投送");
        } catch (Exception ex) {
            MessageBox.Show("请检查 USB 连接和调试授权。\n" + ex.Message, "手机投送");
        }
    }
}
