// dotnet run -- fit-box
// MaxWidth / MaxHeight: fit inside a box, keeping the proportions. Never enlarges, and applies even to a file that is already small.
// A picture that already fits comes back untouched.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class FitBox
{
    public static Task Run(SampleInput input)
    {
        Out.Show("fit inside 800 x 800", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { MaxWidth = 800, MaxHeight = 800 }));
        Out.Show("at most 640 wide", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { MaxWidth = 640 }));
        Out.Show("already inside 5000 x 5000: untouched", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { MaxWidth = 5000, MaxHeight = 5000 }));
        return Task.CompletedTask;
    }
}
