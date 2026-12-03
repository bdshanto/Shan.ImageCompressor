// dotnet run -- webp
// Lossy and lossless WebP stills are read (with transparency, ICC profile and EXIF) and written as JPEG, or PNG when transparent.
// Uses a small built-in WebP.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class WebP
{
    public static Task Run(SampleInput _)
    {
        var webp = Convert.FromBase64String(SampleAssets.WebP);
        Console.WriteLine($"  input: {Out.Describe(webp)}, {webp.Length} bytes");

        Out.Show("WebP -> JPEG", ImageCompressor.Compress(webp, new ImageCompressionOptions { TargetSizeBytes = 1, MinWidth = 16 }));
        Out.Show("WebP -> PNG", ImageCompressor.Compress(webp, new ImageCompressionOptions { TargetSizeBytes = 1, MinWidth = 16, Output = OutputFormat.Png }));
        return Task.CompletedTask;
    }
}
