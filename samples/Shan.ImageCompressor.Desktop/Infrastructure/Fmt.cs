using System.Globalization;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>Display formatting for sizes, times and savings.</summary>
public static class Fmt
{
    public static string Size(long bytes) => bytes switch
    {
        >= 1024 * 1024 => (bytes / 1048576.0).ToString("0.00", CultureInfo.CurrentCulture) + " MB",
        >= 1024 => (bytes / 1024.0).ToString("0.0", CultureInfo.CurrentCulture) + " KB",
        _ => bytes + " B",
    };

    public static string Time(TimeSpan t) => t.TotalSeconds >= 1 ? $"{t.TotalSeconds:0.00} s" : $"{t.TotalMilliseconds:0} ms";

    public static string Saved(long before, long after) =>
        before == 0 ? "—" : $"{(after <= before ? "−" : "+")}{Math.Abs(1 - (double)after / before) * 100:0.0} %";

    public static string Dimensions((int Width, int Height)? size) => size is { } s ? $"{s.Width} × {s.Height}" : "—";
}
