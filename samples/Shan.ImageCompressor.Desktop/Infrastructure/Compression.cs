using System.Diagnostics;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>One compression call and everything the UI shows about it.</summary>
public sealed record CompressionRun(
    byte[] Input, string InputName, byte[] Output, string ContentType, string Extension, bool WasCompressed, TimeSpan Elapsed)
{
    public string OutputFileName => Path.GetFileNameWithoutExtension(InputName) + "-small" + Extension;
}

/// <summary>Calls the library off the UI thread (compression is CPU-bound) through the API style an example shows.</summary>
public static class Compression
{
    public static async Task<CompressionRun> RunAsync(
        byte[] input, string inputName, ImageCompressionOptions options, CancellationToken ct, ApiStyle style = ApiStyle.Bytes)
    {
        var sw = Stopwatch.StartNew();
        CompressedImage result = style switch
        {
            ApiStyle.Bytes => await Task.Run(() => ImageCompressor.Compress(input, options), ct),
            ApiStyle.Stream => await Task.Run(() => ImageCompressor.Compress(new MemoryStream(input, writable: false), options), ct),
            _ => await Task.Run(() => ImageCompressor.CompressAsync(new MemoryStream(input, writable: false), options, ct), ct),
        };
        sw.Stop();
        return new CompressionRun(input, inputName, ReadAll(result), result.ContentType, result.Extension, result.WasCompressed, sw.Elapsed);
    }

    /// <summary>Copies the result out and disposes the stream, which the caller owns.</summary>
    public static byte[] ReadAll(CompressedImage result)
    {
        using var content = result.Content;
        if (content is MemoryStream ms) return ms.ToArray();
        using var copy = new MemoryStream();
        content.CopyTo(copy);
        return copy.ToArray();
    }
}
