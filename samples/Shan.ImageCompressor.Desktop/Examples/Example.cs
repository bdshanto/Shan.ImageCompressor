using System.Windows;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop.Examples;

/// <summary>What an example gets when it runs.</summary>
public sealed class ExampleContext
{
    public required byte[] Input { get; init; }
    public required string InputName { get; init; }
    public required CancellationToken Token { get; init; }
    public required IProgress<string> Status { get; init; }
    public required IProgress<double> Progress { get; init; }
    public required Window Owner { get; init; }
}

/// <summary>
/// One page of the tour: a description, an options panel, the C# those options produce, and a run that shows the result.
/// </summary>
public abstract class Example
{
    private OptionsForm? _form;

    public abstract string Category { get; }
    public abstract string Title { get; }
    public abstract string Description { get; }

    /// <summary>The built-in picture that shows this feature best; selected on arrival unless the user opened their own file.</summary>
    public virtual InputImage? PreferredSample => null;

    /// <summary>False for examples that bring their own inputs (all formats, errors, batch).</summary>
    public virtual bool UsesInput => true;

    public OptionsForm Form
    {
        get
        {
            if (_form == null)
            {
                _form = new OptionsForm();
                BuildOptions(_form);
            }
            return _form;
        }
    }

    protected abstract void BuildOptions(OptionsForm form);

    /// <summary>The C# that does what this page does with the current options.</summary>
    public abstract string Code(string inputName);

    public abstract Task<FrameworkElement> RunAsync(ExampleContext ctx);

    public override string ToString() => Title;
}

/// <summary>An example that compresses the current input once and shows original and result side by side.</summary>
public abstract class SingleCompressionExample : Example
{
    protected abstract ImageCompressionOptions BuildOptions();

    protected virtual ApiStyle Style => ApiStyle.Bytes;

    public override string Code(string inputName) => CodeGen.Compress(BuildOptions(), inputName, Style);

    public override async Task<FrameworkElement> RunAsync(ExampleContext ctx)
    {
        var options = BuildOptions();
        ctx.Status.Report("Compressing…");
        var run = await Compression.RunAsync(ctx.Input, ctx.InputName, options, ctx.Token, Style);
        return ResultViews.Comparison(run, ctx.Owner, Extra(run));
    }

    /// <summary>Optional extra content under the comparison (metadata tables and so on).</summary>
    protected virtual FrameworkElement? Extra(CompressionRun run) => null;
}
