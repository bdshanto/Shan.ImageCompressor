using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Shan.ImageCompressor.Desktop.Infrastructure;

/// <summary>A live value from one control on an example's options panel.</summary>
public sealed class Field<T>
{
    private readonly Func<T> _get;
    private readonly Action<T> _set;

    internal Field(FrameworkElement row, Func<T> get, Action<T> set) { Row = row; _get = get; _set = set; }

    public FrameworkElement Row { get; }
    public T Value { get => _get(); set => _set(value); }
    public bool IsEnabled { get => Row.IsEnabled; set => Row.IsEnabled = value; }
}

/// <summary>Builds an example's options panel in code: one call per control, each returning a live field.</summary>
public sealed class OptionsForm
{
    public StackPanel Panel { get; } = new();

    /// <summary>Raised whenever any value changes, so the host can refresh the generated code.</summary>
    public event Action? Changed;

    public void Header(string text) =>
        Panel.Children.Add(new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("FormHeader") });

    public void Note(string text) =>
        Panel.Children.Add(new TextBlock { Text = text, Style = (Style)Application.Current.FindResource("FormNote") });

    public Field<double> Slider(string label, double min, double max, double value, double step = 1, string format = "0", string? hint = null)
    {
        var slider = new Slider
        {
            Minimum = min, Maximum = max, Value = value, TickFrequency = step, IsSnapToTickEnabled = true,
            SmallChange = step, LargeChange = step * 10, VerticalAlignment = VerticalAlignment.Center,
        };
        var box = new TextBox { Width = 72, Text = value.ToString(format, CultureInfo.CurrentCulture), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        slider.ValueChanged += (_, _) => { box.Text = slider.Value.ToString(format, CultureInfo.CurrentCulture); Changed?.Invoke(); };
        void Commit()
        {
            if (double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var v))
                slider.Value = Math.Clamp(v, min, max);
            box.Text = slider.Value.ToString(format, CultureInfo.CurrentCulture);
        }
        box.LostFocus += (_, _) => Commit();
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Commit(); };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(box, 1);
        grid.Children.Add(slider);
        grid.Children.Add(box);
        var row = Row(label, grid, hint);
        return new Field<double>(row, () => slider.Value, v => slider.Value = v);
    }

    public Field<bool> Check(string label, bool value, string? hint = null)
    {
        var box = new CheckBox { Content = label, IsChecked = value, Margin = new Thickness(0, 6, 0, 2) };
        box.Checked += (_, _) => Changed?.Invoke();
        box.Unchecked += (_, _) => Changed?.Invoke();
        var panel = new StackPanel();
        panel.Children.Add(box);
        if (hint != null) panel.Children.Add(HintText(hint));
        Panel.Children.Add(panel);
        return new Field<bool>(panel, () => box.IsChecked == true, v => box.IsChecked = v);
    }

    public Field<T> Choice<T>(string label, T value, string? hint = null) where T : struct, Enum =>
        Choice(label, Enum.GetValues<T>().Select(v => (v.ToString(), v)), value, hint);

    public Field<T> Choice<T>(string label, IEnumerable<(string Text, T Value)> items, T value, string? hint = null)
    {
        var list = items.ToList();
        var combo = new ComboBox { ItemsSource = list.Select(i => i.Text).ToList() };
        combo.SelectedIndex = Math.Max(0, list.FindIndex(i => EqualityComparer<T>.Default.Equals(i.Value, value)));
        combo.SelectionChanged += (_, _) => Changed?.Invoke();
        var row = Row(label, combo, hint);
        return new Field<T>(row, () => list[Math.Max(0, combo.SelectedIndex)].Value,
            v => combo.SelectedIndex = list.FindIndex(i => EqualityComparer<T>.Default.Equals(i.Value, v)));
    }

    public Button Button(string text, Action onClick)
    {
        var button = new Button { Content = text, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 0), Padding = new Thickness(12, 4, 12, 4) };
        button.Click += (_, _) => onClick();
        Panel.Children.Add(button);
        return button;
    }

    public void Add(UIElement element) => Panel.Children.Add(element);

    /// <summary>Tells the host the options changed outside a control (e.g. a list of picked files).</summary>
    public void RaiseChanged() => Changed?.Invoke();

    private FrameworkElement Row(string label, FrameworkElement control, string? hint)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
        panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
        panel.Children.Add(control);
        if (hint != null) panel.Children.Add(HintText(hint));
        Panel.Children.Add(panel);
        return panel;
    }

    private static TextBlock HintText(string hint) => new()
    {
        Text = hint, TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, FontSize = 11.5, Margin = new Thickness(0, 2, 0, 0),
    };
}
