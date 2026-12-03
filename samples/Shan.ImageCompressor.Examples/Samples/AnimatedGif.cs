// dotnet run -- animated-gif
// An animated GIF stays animated: every frame, its delay and the loop count are kept. The palette steps down from 256 colours
// before pixels are dropped. Uses a small built-in GIF, so a 1-byte target forces the work.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class AnimatedGif
{
    public static Task Run(SampleInput _)
    {
        var gif = Convert.FromBase64String(SampleAssets.AnimatedGif);
        Console.WriteLine($"  input: {Out.Describe(gif)}");

        Out.Show("1-byte target: fewer colours, then smaller", ImageCompressor.Compress(gif, new ImageCompressionOptions { TargetSizeBytes = 1, MinWidth = 20 }));
        Out.Show("keep 256 colours, resize instead", ImageCompressor.Compress(gif, new ImageCompressionOptions { TargetSizeBytes = 1, MinWidth = 20, MinQuality = 90 }));
        Out.Show("ResizeWidthPixels = 80 (every frame)", ImageCompressor.Compress(gif, new ImageCompressionOptions { ResizeWidthPixels = 80 }));
        Out.Show("Output = Png: the first frame only", ImageCompressor.Compress(gif, new ImageCompressionOptions { TargetSizeBytes = 1, Output = OutputFormat.Png }));
        return Task.CompletedTask;
    }
}
