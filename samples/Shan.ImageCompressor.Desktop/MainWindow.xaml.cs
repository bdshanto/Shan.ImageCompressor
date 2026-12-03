using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;
using Shan.ImageCompressor.Desktop.Examples;
using Shan.ImageCompressor.Desktop.Infrastructure;

namespace Shan.ImageCompressor.Desktop;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<InputImage> _inputs = new(SampleImages.All);
    private readonly Dictionary<Example, FrameworkElement> _lastResults = [];
    private readonly HashSet<Example> _wired = [];
    private CancellationTokenSource? _running;
    private string? _lastError;

    public MainWindow()
    {
        InitializeComponent();

        var version = typeof(ImageCompressor).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        VersionText.Text = $"Library {version?.Split('+')[0] ?? "?"} · Desktop samples";

        InputCombo.ItemsSource = _inputs;
        InputCombo.SelectedItem = SampleImages.Photo;

        var view = (ListCollectionView)CollectionViewSource.GetDefaultView(ExampleCatalog.All);
        view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(Example.Category)));
        ExampleList.ItemsSource = view;
        ExampleList.SelectedIndex = 0;
    }

    private Example? Current => ExampleList.SelectedItem as Example;
    private InputImage? CurrentInput => InputCombo.SelectedItem as InputImage;

    // ---- Navigation -------------------------------------------------------------------------------------------

    private void OnExampleChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Current is not { } example) return;
        ExampleTitle.Text = example.Title;
        ExampleDescription.Text = example.Description;
        OptionsHost.Content = example.Form.Panel;
        if (_wired.Add(example)) example.Form.Changed += RefreshCode;

        // Switch to the sample that shows this feature best, unless the user is working with their own file.
        if (example.PreferredSample is { } preferred && CurrentInput?.IsBuiltIn != false && CurrentInput != preferred)
            InputCombo.SelectedItem = preferred;

        InputCombo.IsEnabled = example.UsesInput;
        InputInfo.Opacity = example.UsesInput ? 1 : 0.5;
        ResultHost.Content = _lastResults.GetValueOrDefault(example)
            ?? ResultViews.Message("Press Run (F5) to try it. Change the options and the code updates as you go.");
        StatusText.Text = "";
        RefreshCode();
    }

    private void RefreshCode()
    {
        if (Current is not { } example) return;
        try { CodeBox.Text = example.Code(CurrentInput?.FileName ?? "photo.jpg"); }
        catch (ArgumentException e) { CodeBox.Text = "// These options are not valid yet:\n// " + e.Message; }
    }

    // ---- Input ------------------------------------------------------------------------------------------------

    private async void OnInputChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshCode();
        if (CurrentInput is not { } input) return;
        InputInfo.Text = "Loading…";
        try
        {
            var bytes = await input.GetBytesAsync();
            if (CurrentInput != input) return;   // the selection moved on meanwhile
            InputInfo.Text = $"{ImageCompressor.DetectFormat(bytes)} · {Fmt.Size(bytes.Length)} · {Fmt.Dimensions(ImagePreview.TryGetSize(bytes))} — {input.Description}";
        }
        catch (Exception ex)
        {
            InputInfo.Text = "Could not build this sample: " + ex.Message;
        }
    }

    private void OnOpenFile(object sender, RoutedEventArgs e) => OpenFile();

    private void OnOpenCommand(object sender, ExecutedRoutedEventArgs e) => OpenFile();

    private void OpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open an image",
            Filter = "Images|*.jpg;*.jpeg;*.jfif;*.png;*.gif;*.bmp;*.tif;*.tiff;*.tga;*.pnm;*.pbm;*.pgm;*.ppm;*.qoi;*.webp|All files|*.*",
        };
        if (dialog.ShowDialog(this) == true) AddInput(dialog.FileName);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files) AddInput(files[0]);
    }

    private void AddInput(string path)
    {
        try
        {
            var input = InputImage.FromFile(path);
            _inputs.Insert(0, input);
            InputCombo.SelectedItem = input;
        }
        catch (IOException ex)
        {
            MessageBox.Show(this, ex.Message, "Could not open the file", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ---- Running ----------------------------------------------------------------------------------------------

    private void OnRun(object sender, RoutedEventArgs e)
    {
        if (_running != null) _running.Cancel();
        else _ = RunAsync();
    }

    private void OnRunCommand(object sender, ExecutedRoutedEventArgs e)
    {
        if (_running == null) _ = RunAsync();
    }

    private void OnCancelCommand(object sender, ExecutedRoutedEventArgs e) => _running?.Cancel();

    private async Task RunAsync()
    {
        if (Current is not { } example || CurrentInput is not { } input) return;

        using var cts = new CancellationTokenSource();
        _running = cts;
        RunButton.Content = "Cancel  (Esc)";
        Progress.Value = 0;
        Progress.Visibility = Visibility.Visible;
        Progress.IsIndeterminate = true;
        StatusText.Text = "Preparing input…";
        var status = new Progress<string>(s => StatusText.Text = s);
        var progress = new Progress<double>(p => { Progress.IsIndeterminate = false; Progress.Value = p; });
        try
        {
            var bytes = await input.GetBytesAsync();
            var ctx = new ExampleContext
            {
                Input = bytes, InputName = input.FileName, Token = cts.Token, Status = status, Progress = progress, Owner = this,
            };
            var view = await example.RunAsync(ctx);
            _lastResults[example] = view;
            if (Current == example) ResultHost.Content = view;
            StatusText.Text = "Done.";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Cancelled.";
        }
        catch (ImageCompressionException ex)
        {
            ShowError(example, $"{ex.GetType().Name} (detected format: {ex.Format})\n{ex.Message}");
        }
        catch (ArgumentException ex)
        {
            ShowError(example, $"{ex.GetType().Name}: the options are not valid.\n{ex.Message}");
        }
        finally
        {
            _running = null;
            RunButton.Content = "Run  (F5)";
            Progress.Visibility = Visibility.Collapsed;
        }
    }

    private void ShowError(Example example, string text)
    {
        _lastError = text;
        var view = ResultViews.Message(text, error: true);
        _lastResults[example] = view;
        if (Current == example) ResultHost.Content = view;
        StatusText.Text = "Failed — see below.";
    }

    private void OnCopyCode(object sender, RoutedEventArgs e) => Clipboard.SetText(CodeBox.Text);

    // ---- For SelfTest -----------------------------------------------------------------------------------------

    internal string CurrentCode => CodeBox.Text;

    internal FrameworkElement? CurrentResult => ResultHost.Content as FrameworkElement;

    internal async Task<(string Status, bool Failed)> RunForTestAsync(Example example)
    {
        ExampleList.SelectedItem = example;
        _lastError = null;
        await RunAsync();
        bool failed = StatusText.Text != "Done.";
        return (failed ? $"{StatusText.Text} {_lastError}" : StatusText.Text, failed);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _running?.Cancel();
        base.OnClosing(e);
    }
}
