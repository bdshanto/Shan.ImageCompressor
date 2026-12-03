// dotnet run -- auto-shrink
// Without an explicit size, the library shrinks by itself until the file fits. You steer how:
//   InitialQuality / MinQuality - JPEG quality steps down by 10 from the first to the second before any pixels are dropped
//   ShrinkFactor                - then both dimensions are multiplied by this each pass (0.8 = 20 % smaller per pass)
//   MinWidth                    - the width never goes below this
//   MaxPasses                   - hard stop on the number of attempts
namespace Shan.ImageCompressor.Examples.Samples;

internal static class AutoShrink
{
    public static Task Run(SampleInput input)
    {
        foreach (var (label, options) in new (string, ImageCompressionOptions)[]
        {
            ("40 KB, default steps", new() { TargetSizeKilobytes = 40 }),
            ("40 KB, gentle shrink (0.95)", new() { TargetSizeKilobytes = 40, ShrinkFactor = 0.95 }),
            ("40 KB, never below 1000 px wide", new() { TargetSizeKilobytes = 40, MinWidth = 1000 }),
            ("40 KB, keep quality 90, shrink pixels", new() { TargetSizeKilobytes = 40, InitialQuality = 90, MinQuality = 90 }),
            ("5 KB, but only 3 passes", new() { TargetSizeKilobytes = 5, MaxPasses = 3 }),
        })
        {
            Out.Show(label, ImageCompressor.Compress(input.Bytes, options));
        }
        return Task.CompletedTask;
    }
}
