// dotnet run -- filters
// How pixels are blended when resizing. Box (default) is fast and exact, and keeps hard pixel edges when enlarging;
// Triangle (bilinear), CatmullRom (bicubic) and Lanczos3 are smoother/sharper. Each result is saved so you can compare them.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Filters
{
    public static Task Run(SampleInput input)
    {
        foreach (var filter in Enum.GetValues<ResizeFilter>())
        {
            var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { ResizeWidthPixels = 400, Filter = filter });
            Out.Show($"400 px wide with {filter}", result);
            Out.Save(result, $"filter-{filter}");
        }
        return Task.CompletedTask;
    }
}
