namespace Shan.ImageCompressor.Examples;

/// <summary>The image every sample works on: the built-in test picture, or a file passed on the command line.</summary>
internal sealed record SampleInput(byte[] Bytes, bool IsOwnImage);

/// <summary>Printing and saving helpers shared by the samples, so each sample file shows only the library calls.</summary>
internal static class Out
{
    public static string Directory { get; } = CreateDirectory();

    private static string CreateDirectory()
    {
        var dir = Path.Combine(Path.GetTempPath(), "Shan.ImageCompressor.Examples");
        System.IO.Directory.CreateDirectory(dir);
        return dir;
    }

    public static void Section(string title) => Console.WriteLine($"\n{title}\n{new string('-', title.Length)}");

    /// <summary>One line: the label, the output size, its format and dimensions.</summary>
    public static void Show(string label, CompressedImage result)
    {
        var bytes = ((MemoryStream)result.Content).ToArray();
        Console.WriteLine($"  {label,-44} -> {Size(bytes.Length),8}  {Describe(bytes),-24} {(result.WasCompressed ? "" : "(returned as-is)")}");
    }

    /// <summary>Writes the result to the output folder as <paramref name="name"/> plus the right extension.</summary>
    public static void Save(CompressedImage result, string name)
    {
        var path = Path.Combine(Directory, name + result.Extension);
        File.WriteAllBytes(path, ((MemoryStream)result.Content).ToArray());
        Console.WriteLine($"  saved {path}");
    }

    /// <summary>Runs <paramref name="action"/> and prints whether it worked or which exception it threw.</summary>
    public static void Try(string label, Func<CompressedImage> action)
    {
        try { action(); Console.WriteLine($"  {label,-40} -> ok"); }
        catch (InvalidImageException e) { Console.WriteLine($"  {label,-40} -> InvalidImageException (format {e.Format}): {e.Message}"); }
        catch (UnsupportedImageException e) { Console.WriteLine($"  {label,-40} -> UnsupportedImageException (format {e.Format}): {e.Message}"); }
        catch (ArgumentOutOfRangeException e) { Console.WriteLine($"  {label,-40} -> ArgumentOutOfRangeException ({e.ParamName})"); }
    }

    public static string Size(int bytes) => bytes < 10 * 1024 ? $"{bytes} B" : $"{bytes / 1024} KB";

    /// <summary>"FORMAT WxH" read straight from the headers, so the samples can show how the dimensions changed.</summary>
    public static string Describe(byte[] data)
    {
        var format = ImageCompressor.DetectFormat(data);
        var (w, h) = format switch
        {
            ImageFormat.Png when data.Length > 24 => (ReadInt(data, 16, bigEndian: true), ReadInt(data, 20, bigEndian: true)),
            ImageFormat.Bmp when data.Length > 26 => (ReadInt(data, 18, bigEndian: false), Math.Abs(ReadInt(data, 22, bigEndian: false))),
            ImageFormat.Jpeg => JpegSize(data),
            ImageFormat.Gif => (data[6] | data[7] << 8, data[8] | data[9] << 8),
            ImageFormat.WebP when data.Length > 30 && data[12] == (byte)'V' && data[15] == (byte)' ' => ((data[26] | data[27] << 8) & 0x3FFF, (data[28] | data[29] << 8) & 0x3FFF),
            _ => (0, 0)
        };
        var frames = format == ImageFormat.Gif ? $", {GifFrames(data)} frame(s)" : "";
        return w > 0 ? $"{format} {w}x{h}{frames}" : format.ToString();
    }

    /// <summary>An animated WebP header with no frames in it: recognised, but not something the library can decode.</summary>
    public static byte[] AnimatedWebP()
    {
        var bytes = new byte[100];
        "RIFF"u8.CopyTo(bytes);
        "WEBPVP8X"u8.CopyTo(bytes.AsSpan(8));
        bytes[4] = 92; bytes[16] = 10; bytes[20] = 0x02;
        return bytes;
    }

    // Counts the image descriptors of a GIF by walking its blocks.
    private static int GifFrames(byte[] d)
    {
        var pos = 13;
        if ((d[10] & 0x80) != 0) pos += 3 * (1 << ((d[10] & 7) + 1));
        var frames = 0;
        while (pos < d.Length && d[pos] != 0x3B)
        {
            var block = d[pos++];
            if (block == 0x21) pos++; // extension label
            else if (block == 0x2C)
            {
                frames++;
                var flags = d[pos + 8];
                pos += 9;
                if ((flags & 0x80) != 0) pos += 3 * (1 << ((flags & 7) + 1));
                pos++; // LZW minimum code size
            }
            else break;
            while (pos < d.Length && d[pos] != 0) pos += d[pos] + 1; // sub-blocks
            pos++;
        }
        return frames;
    }

    private static int ReadInt(byte[] d, int at, bool bigEndian) => bigEndian
        ? d[at] << 24 | d[at + 1] << 16 | d[at + 2] << 8 | d[at + 3]
        : d[at] | d[at + 1] << 8 | d[at + 2] << 16 | d[at + 3] << 24;

    private static (int, int) JpegSize(byte[] d)
    {
        for (var i = 2; i + 9 < d.Length;)
        {
            if (d[i] != 0xFF) { i++; continue; }
            var marker = d[i + 1];
            if (marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC)) return (d[i + 7] << 8 | d[i + 8], d[i + 5] << 8 | d[i + 6]);
            i += 2 + (d[i + 2] << 8 | d[i + 3]);
        }
        return (0, 0);
    }
}
