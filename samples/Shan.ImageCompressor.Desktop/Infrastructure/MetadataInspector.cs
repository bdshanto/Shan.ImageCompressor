using System.Text;
using System.Windows.Media.Imaging;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>Reports what metadata a file carries, to show what KeepMetadata and ConvertToSrgb do.</summary>
public static class MetadataInspector
{
    public sealed record Entry(string Name, string Value);

    public static IReadOnlyList<Entry> Describe(byte[] bytes)
    {
        var list = new List<Entry>();
        var format = ImageCompressor.DetectFormat(bytes);
        var (exif, icc) = ScanBlocks(bytes, format);
        list.Add(new("EXIF block", exif ?? "n/a for this format"));
        list.Add(new("ICC colour profile", icc ?? "n/a for this format"));

        BitmapMetadata? md = null;
        try
        {
            var decoder = BitmapDecoder.Create(new MemoryStream(bytes), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            md = decoder.Frames[0].Metadata as BitmapMetadata;
        }
        catch { /* format WPF cannot read */ }

        string root = format == ImageFormat.Jpeg ? "/app1/ifd" : "/ifd";
        list.Add(new("Camera", Safe(() => Join(md?.CameraManufacturer, md?.CameraModel)) ?? "—"));
        list.Add(new("Date taken", Safe(() => md?.GetQuery(root + "/exif/{ushort=36867}")?.ToString()) ?? "—"));
        list.Add(new("Orientation", Safe(() => md?.GetQuery(root + "/{ushort=274}")?.ToString()) ?? "—"));
        list.Add(new("GPS", Safe(() => md?.ContainsQuery(root + "/gps") == true ? Gps(md, root) : null) ?? "—"));
        return list;
    }

    private static string? Gps(BitmapMetadata md, string root)
    {
        string Part(int tag, int refTag)
        {
            var v = md.GetQuery($"{root}/gps/{{ushort={tag}}}") as ulong[];
            var r = md.GetQuery($"{root}/gps/{{ushort={refTag}}}") as string;
            if (v is not { Length: 3 }) return "?";
            static double D(ulong x) => (uint)x / (double)Math.Max(1u, (uint)(x >> 32));
            return $"{D(v[0]):0}°{D(v[1]):0}'{D(v[2]):0}\"{r}";
        }
        return $"present ({Part(2, 1)} {Part(4, 3)})";
    }

    /// <summary>Looks for the EXIF and ICC blocks directly in the file structure (JPEG segments, PNG chunks).</summary>
    private static (string? Exif, string? Icc) ScanBlocks(byte[] b, ImageFormat format)
    {
        bool exif = false, icc = false;
        if (format == ImageFormat.Jpeg)
        {
            int i = 2;
            while (i + 4 <= b.Length && b[i] == 0xFF)
            {
                int marker = b[i + 1];
                if (marker == 0xDA || marker == 0xD9) break;           // start of scan: no more metadata
                int len = b[i + 2] << 8 | b[i + 3];
                if (marker == 0xE1 && StartsWith(b, i + 4, "Exif\0\0")) exif = true;
                if (marker == 0xE2 && StartsWith(b, i + 4, "ICC_PROFILE\0")) icc = true;
                i += 2 + len;
            }
        }
        else if (format == ImageFormat.Png)
        {
            int i = 8;
            while (i + 8 <= b.Length)
            {
                int len = b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
                string type = Encoding.ASCII.GetString(b, i + 4, 4);
                if (type == "eXIf") exif = true;
                if (type == "iCCP") icc = true;
                if (type == "IEND" || len < 0) break;
                i += 12 + len;
            }
        }
        else return (null, null);
        return (exif ? "present" : "none", icc ? "present" : "none");
    }

    private static bool StartsWith(byte[] b, int at, string ascii) =>
        at + ascii.Length <= b.Length && Encoding.ASCII.GetString(b, at, ascii.Length) == ascii;

    private static string? Join(string? a, string? b) =>
        string.IsNullOrWhiteSpace(a) && string.IsNullOrWhiteSpace(b) ? null : $"{a} {b}".Trim();

    private static string? Safe(Func<string?> f)
    {
        try { return f(); } catch { return null; }
    }
}
