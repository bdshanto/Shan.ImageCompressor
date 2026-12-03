using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

// The library has a Shan.ImageCompressor.Color namespace, which would hide WPF's Color in here.
using Color = System.Windows.Media.Color;

/// <summary>The result panels examples return: a before/after comparison, a table, a gallery, a message.</summary>
public static class ResultViews
{
    public static FrameworkElement Comparison(CompressionRun run, Window owner, FrameworkElement? extra = null)
    {
        var root = new StackPanel();

        var summary = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        summary.Children.Add(Badge(run.WasCompressed ? "Compressed" : "Returned as-is", run.WasCompressed ? "#2E7D32" : "#6B7280"));
        summary.Children.Add(Badge($"{Fmt.Size(run.Input.Length)} → {Fmt.Size(run.Output.Length)}  ({Fmt.Saved(run.Input.Length, run.Output.Length)})", "#4F6BED"));
        summary.Children.Add(Badge(run.ContentType, "#7C3AED"));
        summary.Children.Add(Badge(Fmt.Time(run.Elapsed), "#B45309"));
        root.Children.Add(summary);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        var before = ImageCard("Original", run.InputName, run.Input);
        var after = ImageCard("Result", run.OutputFileName, run.Output);
        Grid.SetColumn(after, 2);
        grid.Children.Add(before);
        grid.Children.Add(after);
        root.Children.Add(grid);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(ActionButton("Save result…", () => Save(run.Output, run.OutputFileName, owner)));
        buttons.Children.Add(ActionButton("Open in default viewer", () => OpenExternally(run.Output, run.OutputFileName)));
        root.Children.Add(buttons);

        if (extra != null)
        {
            extra.Margin = new Thickness(0, 14, 0, 0);
            root.Children.Add(extra);
        }
        return root;
    }

    /// <summary>A card with a preview and the facts about one image.</summary>
    public static FrameworkElement ImageCard(string heading, string fileName, byte[] bytes, double maxHeight = 380)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = heading, FontSize = 15, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = fileName, Foreground = Brushes.DimGray, Margin = new Thickness(0, 0, 0, 6), TextTrimming = TextTrimming.CharacterEllipsis });

        var image = new Image { Stretch = Stretch.Uniform, MaxHeight = maxHeight, StretchDirection = StretchDirection.DownOnly };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        var frame = new Border { Background = Checkerboard, MinHeight = 120, Child = image, CornerRadius = new CornerRadius(4) };
        if (!ImagePreview.Show(image, bytes))
            frame.Child = new TextBlock
            {
                Text = $"No preview: Windows has no codec for {ImageCompressor.DetectFormat(bytes)}.\nThe library reads it fine.",
                TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12),
                Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap,
            };
        panel.Children.Add(frame);

        panel.Children.Add(Facts(
            ("Format", ImageCompressor.DetectFormat(bytes).ToString()),
            ("Size", $"{Fmt.Size(bytes.Length)}  ({bytes.Length:N0} bytes)"),
            ("Pixels", Fmt.Dimensions(ImagePreview.TryGetSize(bytes)))));
        return Card(panel);
    }

    public static FrameworkElement Facts(params (string Name, string Value)[] rows)
    {
        var grid = new Grid { Margin = new Thickness(0, 8, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        for (int i = 0; i < rows.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition());
            var name = new TextBlock { Text = rows[i].Name, Foreground = Brushes.DimGray, Margin = new Thickness(0, 1, 12, 1) };
            var value = new TextBlock { Text = rows[i].Value, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 1) };
            Grid.SetRow(name, i); Grid.SetRow(value, i); Grid.SetColumn(value, 1);
            grid.Children.Add(name); grid.Children.Add(value);
        }
        return grid;
    }

    /// <summary>A read-only table of records; their public properties become the columns.</summary>
    public static FrameworkElement Table<T>(IEnumerable<T> rows, string? caption = null)
    {
        var panel = new StackPanel();
        if (caption != null) panel.Children.Add(new TextBlock { Text = caption, FontSize = 15, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
        panel.Children.Add(new DataGrid
        {
            ItemsSource = rows.ToList(), IsReadOnly = true, AutoGenerateColumns = true, CanUserAddRows = false,
            HeadersVisibility = DataGridHeadersVisibility.Column, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
            HorizontalGridLinesBrush = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB)), Background = Brushes.White,
            RowHeaderWidth = 0, BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE6, 0xEE)),
        });
        return panel;
    }

    /// <summary>Several results side by side (filters, percentages, ...), each with a caption.</summary>
    public static FrameworkElement Gallery(IEnumerable<(string Caption, string Detail, byte[] Bytes)> items, double tileWidth = 300, double zoom = 1)
    {
        var wrap = new WrapPanel();
        foreach (var (caption, detail, bytes) in items)
        {
            var panel = new StackPanel { Width = tileWidth };
            panel.Children.Add(new TextBlock { Text = caption, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(new TextBlock { Text = detail, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) });
            var image = new Image { Stretch = Stretch.Uniform, MaxHeight = tileWidth * 0.9, StretchDirection = StretchDirection.DownOnly };
            ImagePreview.Show(image, bytes);
            panel.Children.Add(new Border { Background = Checkerboard, Child = image });
            var card = Card(panel);
            card.Margin = new Thickness(0, 0, 12, 12);
            wrap.Children.Add(card);
        }
        return wrap;
    }

    public static FrameworkElement Message(string text, bool error = false) => new Border
    {
        Background = new SolidColorBrush(error ? Color.FromRgb(0xFD, 0xEC, 0xEC) : Color.FromRgb(0xEE, 0xF2, 0xFF)),
        BorderBrush = new SolidColorBrush(error ? Color.FromRgb(0xF5, 0xB5, 0xB5) : Color.FromRgb(0xC7, 0xD2, 0xFE)),
        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12),
        Child = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontFamily = error ? new FontFamily("Consolas") : SystemFonts.MessageFontFamily },
    };

    public static Border Card(UIElement child) => new()
    {
        Background = Brushes.White, BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE6, 0xEE)), BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(8), Padding = new Thickness(12), Child = child,
    };

    public static Button ActionButton(string text, Action onClick)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 0, 8, 0), Padding = new Thickness(12, 5, 12, 5) };
        b.Click += (_, _) => onClick();
        return b;
    }

    private static Border Badge(string text, string color) => new()
    {
        Background = (Brush)new BrushConverter().ConvertFromString(color)!, CornerRadius = new CornerRadius(10),
        Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 6, 4),
        Child = new TextBlock { Text = text, Foreground = Brushes.White, FontWeight = FontWeights.SemiBold },
    };

    private static void Save(byte[] bytes, string fileName, Window owner)
    {
        var dialog = new SaveFileDialog { FileName = fileName, Filter = $"{Path.GetExtension(fileName)} file|*{Path.GetExtension(fileName)}|All files|*.*" };
        if (dialog.ShowDialog(owner) == true) File.WriteAllBytes(dialog.FileName, bytes);
    }

    private static void OpenExternally(byte[] bytes, string fileName)
    {
        var dir = Path.Combine(Path.GetTempPath(), "Shan.ImageCompressor.Desktop");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, fileName);
        File.WriteAllBytes(path, bytes);
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }

    /// <summary>A light checkerboard, so transparent pixels are visible.</summary>
    public static Brush Checkerboard { get; } = CreateCheckerboard();

    private static Brush CreateCheckerboard()
    {
        var group = new DrawingGroup();
        group.Children.Add(new GeometryDrawing(Brushes.White, null, new RectangleGeometry(new Rect(0, 0, 16, 16))));
        var gray = new SolidColorBrush(Color.FromRgb(0xEC, 0xEC, 0xEC));
        group.Children.Add(new GeometryDrawing(gray, null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
        group.Children.Add(new GeometryDrawing(gray, null, new RectangleGeometry(new Rect(8, 8, 8, 8))));
        var brush = new DrawingBrush(group) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 16, 16), ViewportUnits = BrushMappingMode.Absolute };
        brush.Freeze();
        return brush;
    }
}
