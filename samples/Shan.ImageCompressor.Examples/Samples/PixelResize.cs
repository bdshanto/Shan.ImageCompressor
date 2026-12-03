// dotnet run -- resize
// Resize to a width and/or height in pixels, like the Resize dialog in Windows Paint.
//   ResizeWidth / ResizeHeight - the new size in pixels (give one or both)
//   MaintainAspectRatio        - Paint's checkbox (default true): one side given, the other follows; both given, fit inside them
// Unlike MaxWidth/MaxHeight this can enlarge. The size you ask for is kept: to meet the target file size only JPEG quality is lowered.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class PixelResize
{
    public static Task Run(SampleInput input)
    {
        foreach (var (label, options) in new (string, ImageCompressionOptions)[]
        {
            ("800 px wide, height follows", new() { ResizeWidth = 800 }),
            ("300 px tall, width follows", new() { ResizeHeight = 300 }),
            ("fit inside 500 x 500", new() { ResizeWidth = 500, ResizeHeight = 500 }),
            ("exactly 500 x 500, stretched", new() { ResizeWidth = 500, ResizeHeight = 500, MaintainAspectRatio = false }),
            ("2400 px wide (enlarge)", new() { ResizeWidth = 2400 }),
            ("800 px wide and at most 100 KB", new() { ResizeWidth = 800, TargetSizeKilobytes = 100 }),
        })
        {
            Out.Show(label, ImageCompressor.Compress(input.Bytes, options));
        }

        // A typical use: an exact 1024 x 768 copy for a web page.
        var result = ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions
        {
            ResizeWidth = 1024,
            ResizeHeight = 768,
            MaintainAspectRatio = false,
        });
        Out.Save(result, "resized-1024x768");
        result.Content.Dispose(); // the caller owns the returned stream
        return Task.CompletedTask;
    }
}
