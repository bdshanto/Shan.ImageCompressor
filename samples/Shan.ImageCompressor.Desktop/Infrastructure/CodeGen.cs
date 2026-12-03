using System.Globalization;
using System.Text;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

public enum ApiStyle
{
    /// <summary>ImageCompressor.Compress(byte[], options)</summary>
    Bytes,
    /// <summary>ImageCompressor.Compress(Stream, options)</summary>
    Stream,
    /// <summary>await ImageCompressor.CompressAsync(Stream, options, ct)</summary>
    Async,
}

/// <summary>Writes the C# that reproduces what an example just did, from its live options.</summary>
public static class CodeGen
{
    private static readonly ImageCompressionOptions Defaults = new();

    /// <summary>The object initializer listing only the options that differ from the defaults.</summary>
    public static string Options(ImageCompressionOptions o, string indent = "")
    {
        var lines = new List<string>();
        void Add<T>(string name, T value, T def, Func<T, string>? format = null)
        {
            if (!EqualityComparer<T>.Default.Equals(value, def)) lines.Add($"{name} = {(format ?? Literal)(value)},");
        }

        Add("TargetSizeKilobytes", o.TargetSizeKilobytes, Defaults.TargetSizeKilobytes);
        Add("InitialQuality", o.InitialQuality, Defaults.InitialQuality);
        Add("MinQuality", o.MinQuality, Defaults.MinQuality);
        Add("MinWidth", o.MinWidth, Defaults.MinWidth);
        Add("ShrinkFactor", o.ShrinkFactor, Defaults.ShrinkFactor);
        Add("MaxPasses", o.MaxPasses, Defaults.MaxPasses);
        Add("MaxPixels", o.MaxPixels, Defaults.MaxPixels, v => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '_'));
        Add("Output", o.Output, Defaults.Output);
        Add("Crop", o.Crop, Defaults.Crop, c => c is { } r ? $"new CropRegion(X: {r.X}, Y: {r.Y}, Width: {r.Width}, Height: {r.Height})" : "null");
        Add("Rotate", o.Rotate, Defaults.Rotate);
        Add("FlipHorizontal", o.FlipHorizontal, Defaults.FlipHorizontal);
        Add("FlipVertical", o.FlipVertical, Defaults.FlipVertical);
        Add("ResizeWidthPixels", o.ResizeWidthPixels, Defaults.ResizeWidthPixels);
        Add("ResizeHeightPixels", o.ResizeHeightPixels, Defaults.ResizeHeightPixels);
        Add("ResizeWidthPercent", o.ResizeWidthPercent, Defaults.ResizeWidthPercent);
        Add("ResizeHeightPercent", o.ResizeHeightPercent, Defaults.ResizeHeightPercent);
        Add("MaintainAspectRatio", o.MaintainAspectRatio, Defaults.MaintainAspectRatio);
        Add("MaxWidth", o.MaxWidth, Defaults.MaxWidth);
        Add("MaxHeight", o.MaxHeight, Defaults.MaxHeight);
        Add("Filter", o.Filter, Defaults.Filter);
        Add("KeepMetadata", o.KeepMetadata, Defaults.KeepMetadata);
        Add("ConvertToSrgb", o.ConvertToSrgb, Defaults.ConvertToSrgb);
        Add("MaxDegreeOfParallelism", o.MaxDegreeOfParallelism, Defaults.MaxDegreeOfParallelism);

        if (lines.Count == 0) return "new ImageCompressionOptions()";
        var sb = new StringBuilder("new ImageCompressionOptions\n").Append(indent).Append("{\n");
        foreach (var l in lines) sb.Append(indent).Append("    ").Append(l).Append('\n');
        return sb.Append(indent).Append('}').ToString();
    }

    /// <summary>A complete, runnable snippet: read a file, compress it, write the result.</summary>
    public static string Compress(ImageCompressionOptions o, string inputFile, ApiStyle style = ApiStyle.Bytes)
    {
        string stem = Path.GetFileNameWithoutExtension(inputFile);
        var sb = new StringBuilder("using Shan.ImageCompressor;\n\n");
        sb.Append("var options = ").Append(Options(o)).Append(";\n\n");
        switch (style)
        {
            case ApiStyle.Bytes:
                sb.Append($"byte[] bytes = File.ReadAllBytes(\"{inputFile}\");\n");
                sb.Append("CompressedImage result = ImageCompressor.Compress(bytes, options);\n\n");
                sb.Append("using Stream content = result.Content;          // the caller owns this stream\n");
                sb.Append($"using var output = File.Create(\"{stem}-small\" + result.Extension);\n");
                sb.Append("content.CopyTo(output);\n");
                break;
            case ApiStyle.Stream:
                sb.Append($"using var input = File.OpenRead(\"{inputFile}\");\n");
                sb.Append("CompressedImage result = ImageCompressor.Compress(input, options);\n\n");
                sb.Append("using Stream content = result.Content;\n");
                sb.Append($"using var output = File.Create(\"{stem}-small\" + result.Extension);\n");
                sb.Append("content.CopyTo(output);\n");
                break;
            case ApiStyle.Async:
                sb.Append($"await using var input = File.OpenRead(\"{inputFile}\");\n");
                sb.Append("CompressedImage result = await ImageCompressor.CompressAsync(input, options, cancellationToken);\n\n");
                sb.Append("await using Stream content = result.Content;\n");
                sb.Append($"await using var output = File.Create(\"{stem}-small\" + result.Extension);\n");
                sb.Append("await content.CopyToAsync(output, cancellationToken);\n");
                break;
        }
        sb.Append("\nConsole.WriteLine($\"{result.ContentType}, compressed: {result.WasCompressed}\");\n");
        return sb.ToString();
    }

    private static string Literal<T>(T value) => value switch
    {
        bool b => b ? "true" : "false",
        double d => d.ToString("0.###", CultureInfo.InvariantCulture),
        Enum e => $"{e.GetType().Name}.{e}",
        null => "null",
        _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null",
    };
}
