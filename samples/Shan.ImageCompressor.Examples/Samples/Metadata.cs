// dotnet run -- metadata photo.jpg
// By default all metadata (EXIF, GPS, XMP) is dropped, and pixels from an embedded Adobe RGB / Display P3 profile are converted
// to sRGB first so colours survive. Needs your own photo: the built-in test picture has no metadata.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Metadata
{
    public static Task Run(SampleInput input)
    {
        if (!input.IsOwnImage)
        {
            Console.WriteLine("  (pass a JPEG with EXIF/ICC to see this: dotnet run -- metadata photo.jpg)");
            return Task.CompletedTask;
        }

        Out.Show("default: metadata dropped", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeBytes = 1 }));
        Out.Show("KeepMetadata (orientation reset)", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeBytes = 1, KeepMetadata = true }));
        Out.Show("KeepMetadata, no sRGB conversion", ImageCompressor.Compress(input.Bytes, new ImageCompressionOptions { TargetSizeBytes = 1, KeepMetadata = true, ConvertToSrgb = false }));
        return Task.CompletedTask;
    }
}
