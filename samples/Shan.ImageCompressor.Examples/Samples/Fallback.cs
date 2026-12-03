// dotnet run -- fallback
// A common pattern: compress when possible, keep the original bytes when the format is not supported.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Fallback
{
    public static Task Run(SampleInput _)
    {
        var upload = Out.AnimatedWebP(); // stands in for a file a user uploaded
        byte[] stored;
        try
        {
            var result = ImageCompressor.Compress(upload, new ImageCompressionOptions { TargetSizeBytes = 1 });
            stored = ((MemoryStream)result.Content).ToArray();
        }
        catch (UnsupportedImageException e)
        {
            stored = upload;
            Console.WriteLine($"  kept the original ({stored.Length} bytes) because {e.Format} cannot be compressed here");
        }
        return Task.CompletedTask;
    }
}
