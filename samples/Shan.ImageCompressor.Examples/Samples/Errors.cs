// dotnet run -- errors
// Whatever the bytes, you get a result or one of two exceptions (both derive from ImageCompressionException), each carrying the
// detected format. A bad option throws ArgumentOutOfRangeException before any work starts.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Errors
{
    public static Task Run(SampleInput input)
    {
        Out.Try("not an image", () => ImageCompressor.Compress("this is not a picture"u8.ToArray()));
        Out.Try("truncated image", () => ImageCompressor.Compress(input.Bytes[..(input.Bytes.Length / 3)], new ImageCompressionOptions { TargetSizeBytes = 1 }));
        Out.Try("too many pixels", () => ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeBytes = 1, MaxPixels = 10_000 }));
        Out.Try("animated WebP (detected, not supported)", () => ImageCompressor.Compress(Out.AnimatedWebP(), new ImageCompressionOptions { TargetSizeBytes = 1 }));
        Out.Try("bad option (ShrinkFactor = 1.5)", () => ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ShrinkFactor = 1.5 }));
        Out.Try("percentage and pixels together", () => ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ResizeWidthPercent = 50, ResizeWidthPixels = 100 }));
        return Task.CompletedTask;
    }
}
