// dotnet run -- crop
// Keep one rectangle of the upright image (after EXIF orientation). A crop reaching past the edge is clipped;
// one that starts outside the image throws ArgumentOutOfRangeException.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Crop
{
    public static Task Run(SampleInput input)
    {
        var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { Crop = new CropRegion(X: 0, Y: 0, Width: 800, Height: 600) });
        Out.Show("top-left 800 x 600", result);

        Out.Show("reaches past the edge: clipped", ImageCompressor.Compress(input.Bytes,
            new ImageCompressionOptions { Crop = new CropRegion(X: 200, Y: 200, Width: 100_000, Height: 100_000) }));

        Out.Try("crop starting outside the image", () =>
            ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { Crop = new CropRegion(100_000, 0, 10, 10) }));
        return Task.CompletedTask;
    }
}
