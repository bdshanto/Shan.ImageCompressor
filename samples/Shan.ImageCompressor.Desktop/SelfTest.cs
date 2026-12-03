using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Shan.ImageCompressor.Desktop.Examples;

namespace Shan.ImageCompressor.Desktop;

/// <summary>
/// Smoke test: <c>Shan.ImageCompressor.Desktop.exe --selftest &lt;folder&gt;</c> runs every example with its default options,
/// writes a screenshot of each page and result plus report.txt to the folder, and exits with 1 if any example failed.
/// Useful after changing the library: one command exercises every feature the app shows.
/// </summary>
internal static class SelfTest
{
    public static async Task<int> RunAsync(MainWindow window, string folder)
    {
        Directory.CreateDirectory(folder);
        var report = new StringBuilder();
        int failures = 0;
        foreach (var example in ExampleCatalog.All)
        {
            var name = new string(example.Title.Where(char.IsLetterOrDigit).ToArray());
            var (status, failed) = await window.RunForTestAsync(example);
            if (failed) failures++;
            report.AppendLine($"== {example.Category} / {example.Title}: {(failed ? "FAILED" : "ok")} — {status}");
            report.AppendLine(window.CurrentCode);
            report.AppendLine();
            window.UpdateLayout();
            await Task.Delay(300);   // let animated previews and layout settle
            Save(window.Content as FrameworkElement, Path.Combine(folder, $"{name}-page.png"));
            Save(window.CurrentResult, Path.Combine(folder, $"{name}-result.png"));
        }
        report.Insert(0, $"{ExampleCatalog.All.Count} examples, {failures} failed{Environment.NewLine}{Environment.NewLine}");
        await File.WriteAllTextAsync(Path.Combine(folder, "report.txt"), report.ToString());
        return failures == 0 ? 0 : 1;
    }

    private static void Save(FrameworkElement? element, string path)
    {
        if (element is not { ActualWidth: > 0, ActualHeight: > 0 }) return;
        var rtb = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, element.ActualWidth, element.ActualHeight));
            dc.DrawRectangle(new VisualBrush(element), null, new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        }
        rtb.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(rtb));
        using var file = File.Create(path);
        encoder.Save(file);
    }
}
