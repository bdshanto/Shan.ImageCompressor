// dotnet run -- async
// Compress from a stream, with a cancellation token. MaxDegreeOfParallelism: 0 (default) uses every core;
// 1 keeps one call on one core, for busy servers. The output is identical either way.
namespace Shan.ImageCompressor.Examples.Samples;

internal static class AsyncStreams
{
    public static async Task Run(SampleInput input)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var stream = new MemoryStream(input.Bytes);

        var result = await ImageCompressor.CompressAsync(stream,
            new ImageCompressionOptions { TargetSizeKilobytes = 100, MaxDegreeOfParallelism = 1 }, cts.Token);

        Out.Show("async, one core, cancellable", result);
        Out.Save(result, "async");
    }
}
