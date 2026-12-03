// Shan.ImageCompressor examples: one sample per feature, each in its own file under Samples/.
//
//   dotnet run --project samples/Shan.ImageCompressor.Examples                    # run every sample
//   dotnet run --project samples/Shan.ImageCompressor.Examples -- resize          # run one sample by name
//   dotnet run --project samples/Shan.ImageCompressor.Examples -- resize photo.jpg  # ... on your own image
//   dotnet run --project samples/Shan.ImageCompressor.Examples -- list            # show the sample names
//
// With no image given, a 1600x1200 test picture is built in memory, so nothing needs to be on disk.

using Shan.ImageCompressor.Examples;
using Shan.ImageCompressor.Examples.Samples;

(string Name, string Title, Func<SampleInput, Task> Run)[] samples =
[
    ("basic",          "Basic compression",                       BasicCompression.Run),
    ("target-size",    "Target size in kilobytes",                TargetSize.Run),
    ("auto-shrink",    "How the library shrinks to fit a size",   AutoShrink.Run),
    ("output-format",  "Choosing the output format",              OutputFormatChoice.Run),
    ("resize",         "Resize by pixels (like Paint)",           PixelResize.Run),
    ("resize-percent", "Resize by percentage (like Paint)",       PercentageResize.Run),
    ("fit-box",        "Fit inside a box (MaxWidth/MaxHeight)",   FitBox.Run),
    ("crop",           "Crop",                                    Crop.Run),
    ("rotate-flip",    "Rotate and mirror",                       RotateFlip.Run),
    ("filters",        "Resize filters",                          Filters.Run),
    ("animated-gif",   "Animated GIF",                            AnimatedGif.Run),
    ("webp",           "WebP input",                              WebP.Run),
    ("metadata",       "Metadata and colour",                     Metadata.Run),
    ("detect",         "Format detection",                        Detection.Run),
    ("async",          "Streams, cancellation, parallelism",      AsyncStreams.Run),
    ("errors",         "Handling errors",                         Errors.Run),
    ("fallback",       "Compress, or keep the original",          Fallback.Run),
];

var name = args.Length > 0 && !File.Exists(args[0]) ? args[0].ToLowerInvariant() : null;
var path = args.FirstOrDefault(File.Exists);

if (name == "list")
{
    Console.WriteLine("Samples (dotnet run -- <name> [image]):");
    foreach (var s in samples) Console.WriteLine($"  {s.Name,-16} {s.Title}");
    return 0;
}

var selected = name is null ? samples : samples.Where(s => s.Name == name).ToArray();
if (selected.Length == 0)
{
    Console.Error.WriteLine($"No sample called '{name}'. Run with 'list' to see the names.");
    return 1;
}

var input = new SampleInput(path is null ? SamplePicture.Bmp(1600, 1200) : File.ReadAllBytes(path), IsOwnImage: path is not null);
Console.WriteLine($"Input: {Out.Describe(input.Bytes)}   (output goes to {Out.Directory})");

foreach (var sample in selected)
{
    Out.Section($"{sample.Title}   [{sample.Name}]");
    await sample.Run(input);
}

Console.WriteLine($"\nWrote the output files to {Out.Directory}");
return 0;
