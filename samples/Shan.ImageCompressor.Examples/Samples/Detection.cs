// dotnet run -- detect
// The format is read from the bytes, never from a client-supplied content type or file name.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class Detection
{
    public static async Task Run(SampleInput input)
    {
        Console.WriteLine($"  DetectFormat(bytes)          -> {ImageCompressor.DetectFormat(input.Bytes)}");

        await using var stream = new MemoryStream(input.Bytes);
        Console.WriteLine($"  DetectFormatAsync(stream)    -> {await ImageCompressor.DetectFormatAsync(stream)}");

        Console.WriteLine($"  DetectFormat(\"hello\"u8)      -> {ImageCompressor.DetectFormat("hello"u8)}");
    }
}
