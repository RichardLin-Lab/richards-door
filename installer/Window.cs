using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using Forms = System.Windows.Forms;

internal static class SetupUI
{
    internal static void Run()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        app.Run(CreateWindow());
    }

    static Stream Resource(string name)
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream == null) throw new InvalidDataException("安装程序缺少资源 " + name);
        return stream;
    }

    static BitmapImage Picture(string name)
    {
        var image = new BitmapImage();
        using (var stream = Resource(name))
        {
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
        }
        image.Freeze();
        return image;
    }

    internal static Window CreateWindow()
    {
        Window window;
        using (var stream = Resource("Setup.xaml"))
            window = (Window)XamlReader.Load(stream);

        var fit = (Viewbox)window.FindName("Fit");
        var work = SystemParameters.WorkArea;
        fit.MaxWidth = Math.Max(1, work.Width - 24);
        fit.MaxHeight = Math.Max(1, work.Height - 24);

        var scene = (Border)window.FindName("Scene");
        scene.Background = new ImageBrush(Picture("hero.png")) { Stretch = Stretch.UniformToFill };
        RenderOptions.SetBitmapScalingMode(scene, BitmapScalingMode.HighQuality);
        window.Icon = ((Image)window.FindName("Mark")).Source = Picture("mark.png");
        ((TextBlock)window.FindName("Build")).Text = "v" + InstallEngine.Version + "   /   Windows x64";
        ((TextBlock)window.FindName("Capacity")).Text = String.Format("所需空间约 {0:0.0} MB", InstallEngine.InstalledBytes / 1048576d);

        var options = (StackPanel)window.FindName("Options");
        var location = (TextBox)window.FindName("Location");
        var desktop = (CheckBox)window.FindName("Desktop");
        var status = (StackPanel)window.FindName("Status");
        var stage = (TextBlock)window.FindName("Stage");
        var percent = (TextBlock)window.FindName("Percent");
        var detail = (TextBlock)window.FindName("Detail");
        var progress = (ProgressBar)window.FindName("Progress");
        var close = (Button)window.FindName("Exit");
        var cancel = (Button)window.FindName("Cancel");
        var primary = (Button)window.FindName("Primary");
        var label = (TextBlock)window.FindName("ActionLabel");
        var arrow = (FrameworkElement)window.FindName("Arrow");
        var browse = (Button)window.FindName("Browse");
        var credits = (Button)window.FindName("Credits");
        var hint = (TextBlock)window.FindName("PathHint");

        bool busy = false, installed = false;
        location.Text = InstallEngine.DefaultPath;
        location.CaretIndex = location.Text.Length;
        location.ToolTip = location.Text;
        location.TextChanged += (s, e) => {
            location.ToolTip = location.Text;
            hint.Visibility = Visibility.Collapsed;
        };
        window.Loaded += (s, e) => {
            if (!SystemParameters.ClientAreaAnimation || SystemParameters.HighContrast) return;
            var entrance = new DoubleAnimation(.16, 1, TimeSpan.FromMilliseconds(460))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };
            scene.BeginAnimation(UIElement.OpacityProperty, entrance);
        };
        ((Grid)window.FindName("Banner")).MouseLeftButtonDown += (s, e) => {
            if (!close.IsMouseOver && e.LeftButton == MouseButtonState.Pressed) window.DragMove();
        };
        window.Closing += (s, e) => e.Cancel = busy;
        window.PreviewKeyDown += (s, e) => {
            if (e.Key == Key.Escape && !busy) { e.Handled = true; window.Close(); }
        };
        close.Click += (s, e) => window.Close();
        cancel.Click += (s, e) => window.Close();
        credits.Click += (s, e) => {
            try { InstallEngine.ShowCredits(); }
            catch (Exception ex) { Notify(window, "无法打开音效出处", ex); }
        };
        browse.Click += (s, e) => {
            try
            {
                using (var dialog = new Forms.FolderBrowserDialog())
                {
                    dialog.Description = "选择安装位置，程序会自动放入「Richard的门」文件夹。";
                    string seed = location.Text.Trim().Trim('"');
                    if (IsAppFolder(seed)) seed = Path.GetDirectoryName(seed.TrimEnd('\\', '/'));
                    if (IsLocalPath(seed) && Directory.Exists(seed)) dialog.SelectedPath = seed;
                    if (dialog.ShowDialog(new Owner(window)) != Forms.DialogResult.OK) return;
                    string dir = dialog.SelectedPath;
                    location.Text = IsAppFolder(dir) ? dir : Path.Combine(dir, "Richard的门");
                    location.CaretIndex = location.Text.Length;
                    location.ScrollToEnd();
                }
            }
            catch (Exception ex) { Notify(window, "无法选择文件夹，请直接输入安装路径", ex); }
        };

        Action<int> update = value => {
            value = Math.Max(0, Math.Min(100, value));
            progress.Value = value;
            percent.Text = value + "%";
        };
        primary.Click += (s, e) => {
            if (busy) return;
            if (installed)
            {
                try
                {
                    string target = Path.Combine(location.Text, "Richard的门.exe");
                    Process.Start(new ProcessStartInfo(target) { WorkingDirectory = location.Text, UseShellExecute = false });
                    window.Close();
                }
                catch (Exception ex) { Notify(window, "安装已完成，但未能启动程序", ex); }
                return;
            }

            string path = location.Text.Trim().Trim('"');
            bool shortcut = desktop.IsChecked == true;
            string problem = CheckLocation(path);
            if (problem != null)
            {
                hint.Text = problem;
                hint.Visibility = Visibility.Visible;
                location.Focus();
                return;
            }
            location.Text = path;
            options.Visibility = Visibility.Collapsed;
            status.Visibility = Visibility.Visible;
            busy = true;
            close.IsEnabled = primary.IsEnabled = credits.IsEnabled = false;
            cancel.Visibility = arrow.Visibility = Visibility.Collapsed;
            label.Text = "安装中";
            stage.Text = "正在安装 Richard的门";
            detail.Text = path;
            detail.ToolTip = path;
            update(0);

            Action<string, Exception> finish = (note, error) => {
                busy = false;
                close.IsEnabled = primary.IsEnabled = credits.IsEnabled = true;
                cancel.Visibility = arrow.Visibility = Visibility.Visible;
                if (error != null)
                {
                    options.Visibility = Visibility.Visible;
                    status.Visibility = Visibility.Collapsed;
                    label.Text = "重试安装";
                    Notify(window, "未能完成安装", error);
                    location.Focus();
                    return;
                }

                installed = true;
                update(100);
                stage.Text = "安装完成";
                detail.Text = String.IsNullOrWhiteSpace(note)
                    ? "第一次连接时，请在安卓设备上开启 USB 调试，并授权你信任的电脑。" : note;
                detail.ToolTip = detail.Text;
                label.Text = "打开 Richard的门";
                cancel.Content = "完成";
                // A key held during installation must not launch the app automatically.
                primary.IsDefault = false;
                cancel.Focus();
            };
            var worker = new Thread(() => {
                try
                {
                    string note = InstallEngine.Install(path, shortcut, value => window.Dispatcher.BeginInvoke(update, value));
                    window.Dispatcher.BeginInvoke(finish, note, null);
                }
                catch (Exception ex) { window.Dispatcher.BeginInvoke(finish, null, ex); }
            });
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
        };
        return window;
    }

    static bool IsAppFolder(string path)
    {
        return String.Equals(Path.GetFileName(path.TrimEnd('\\', '/')), "Richard的门", StringComparison.OrdinalIgnoreCase);
    }

    static bool IsLocalPath(string path)
    {
        return path != null && path.Length > 2 && Char.IsLetter(path[0]) && path[1] == ':' &&
               (path[2] == '\\' || path[2] == '/');
    }

    static string CheckLocation(string path)
    {
        if (!IsLocalPath(path)) return "请选择安装文件夹，或输入包含盘符的完整路径。";
        try
        {
            string full = Path.GetFullPath(path);
            if (Path.GetPathRoot(full) == full) return "请在磁盘下选择一个单独的文件夹。";
            if (File.Exists(full)) return "此处已存在同名文件，请选择其他安装位置。";
            if (Directory.Exists(full))
            {
                foreach (var entry in Directory.EnumerateFileSystemEntries(full))
                    return "这个文件夹已有内容，请选择空文件夹或新建文件夹。";
            }
            return null;
        }
        catch (Exception) { return "无法访问这个位置，请检查路径或选择其他文件夹。"; }
    }

    static void Notify(Window window, string title, Exception error)
    {
        MessageBox.Show(window, error.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    sealed class Owner : Forms.IWin32Window
    {
        public IntPtr Handle { get; private set; }
        public Owner(Window window) { Handle = new WindowInteropHelper(window).Handle; }
    }
}
