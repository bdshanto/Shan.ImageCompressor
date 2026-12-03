// dotnet run -- target-size
// The target file size, in kilobytes (1 KB = 1024 bytes). Decimals are fine. TargetSizeBytes is the same setting in bytes.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class TargetSize
{
    public static Task Run(SampleInput input)
    {
        Out.Show("TargetSizeKilobytes = 300", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeKilobytes = 300 }));
        Out.Show("TargetSizeKilobytes = 50", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeKilobytes = 50 }));
        Out.Show("TargetSizeKilobytes = 12.5 (decimals)", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeKilobytes = 12.5 }));
        Out.Show("TargetSizeBytes = 20000 (same, in bytes)", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeBytes = 20_000 }));
        Out.Show("already small enough: returned as-is", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeKilobytes = 100_000 }));
        return Task.CompletedTask;
    }
}
