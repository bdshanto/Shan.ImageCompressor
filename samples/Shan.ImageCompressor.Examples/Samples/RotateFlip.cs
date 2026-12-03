// dotnet run -- rotate-flip
// Rotate clockwise (after any crop), then mirror.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class RotateFlip
{
    public static Task Run(SampleInput input)
    {
        Out.Show("rotate 90 degrees clockwise", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { Rotate = Rotation.Rotate90 }));
        Out.Show("rotate 180 degrees", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { Rotate = Rotation.Rotate180 }));
        Out.Show("mirror left to right", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { FlipHorizontal = true }));
        Out.Show("mirror top to bottom", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { FlipVertical = true }));
        return Task.CompletedTask;
    }
}
