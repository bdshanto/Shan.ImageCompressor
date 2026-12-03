using System.Windows;
using System.Windows.Threading;

namespace Shan.ImageCompressor.Desktop;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;

        var window = new MainWindow();
        MainWindow = window;

        // --selftest <folder>: run every example off-screen, save screenshots and a report, exit 0/1.
        int at = Array.IndexOf(e.Args, "--selftest");
        if (at >= 0)
        {
            string folder = at + 1 < e.Args.Length ? e.Args[at + 1] : Path.Combine(Path.GetTempPath(), "Shan.ImageCompressor.Desktop.SelfTest");
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = -20000;
            window.ShowActivated = false;
            window.Show();
            int code;
            try { code = await SelfTest.RunAsync(window, folder); }
            catch (Exception ex)
            {
                await File.WriteAllTextAsync(Path.Combine(folder, "crash.txt"), ex.ToString());
                code = 2;
            }
            Shutdown(code);
            return;
        }

        window.Show();
    }

    // Examples catch what the library throws; this is the net for bugs in the app itself, so it never just vanishes.
    private static void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.ToString(), "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
