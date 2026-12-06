using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using MusicWorker.App.ViewModels;
using MusicWorker.Core.Dsp;

namespace MusicWorker.App.Views;

/// <summary>
/// Eigenes Fenster mit dem 15-Band-Equalizer (z. B. für eine Gruppe im Mischpult). Nicht modal: Während es
/// offen ist, lässt sich weiter abspielen, und jede Reglerbewegung ist sofort zu hören.
/// </summary>
public sealed class EqualizerWindow : Window
{
    private const double SliderHeight = 170;

    public EqualizerWindow(EqualizerViewModel equalizer, string hint)
    {
        ArgumentNullException.ThrowIfNull(equalizer);
        DataContext = equalizer;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var root = new StackPanel { Margin = new Thickness(16) };
        root.Children.Add(new TextBlock
        {
            Text = hint,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 620,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 12),
        });

        // Voreinstellung und Zurücksetzen
        var top = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        top.Children.Add(new TextBlock { Text = "Voreinstellung", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
        var presets = new ComboBox { Width = 160, DisplayMemberPath = nameof(EqualizerPreset.Name), ItemsSource = equalizer.Presets };
        presets.SetBinding(Selector.SelectedItemProperty, new Binding(nameof(EqualizerViewModel.SelectedPreset)) { Mode = BindingMode.TwoWay });
        top.Children.Add(presets);
        top.Children.Add(new Button
        {
            Content = "Alles auf 0 dB",
            Padding = new Thickness(10, 2, 10, 2),
            Margin = new Thickness(10, 0, 0, 0),
            Command = equalizer.ResetCommand,
            ToolTip = "Alle Regler und den Pegel auf 0 dB setzen (Equalizer aus)",
        });
        root.Children.Add(top);

        // Regler: Pegel, Trennlinie, 15 Bänder
        var bands = new StackPanel { Orientation = Orientation.Horizontal };
        bands.Children.Add(Column(equalizer, nameof(EqualizerViewModel.PreampDb), "Pegel", "Vorverstärkung vor den Bändern – senken, wenn es durch starke Anhebungen zu laut wird. Doppelklick setzt auf 0 dB"));
        bands.Children.Add(new Border
        {
            Width = 1,
            Margin = new Thickness(6, 18, 6, 18),
            Background = FindResourceOrNull("Theme.PanelBorder") as System.Windows.Media.Brush ?? System.Windows.Media.Brushes.Gray,
        });
        foreach (var band in equalizer.Bands)
        {
            bands.Children.Add(Column(band, nameof(EqualizerBandViewModel.GainDb), band.Label, band.ToolTip));
        }

        var scale = new Grid { Height = SliderHeight, Margin = new Thickness(6, 18, 0, 0), VerticalAlignment = VerticalAlignment.Top };
        scale.Children.Add(new TextBlock { Text = "+12", FontSize = 10, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Top });
        scale.Children.Add(new TextBlock { Text = "0 dB", FontSize = 10, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center });
        scale.Children.Add(new TextBlock { Text = "-12", FontSize = 10, Opacity = 0.7, VerticalAlignment = VerticalAlignment.Bottom });
        bands.Children.Add(scale);
        root.Children.Add(bands);

        var close = new Button { Content = "Schließen", Padding = new Thickness(16, 3, 16, 3), Margin = new Thickness(0, 14, 0, 0), HorizontalAlignment = HorizontalAlignment.Right, IsCancel = true };
        close.Click += (_, _) => Close();
        root.Children.Add(close);
        Content = root;
    }

    private static object? FindResourceOrNull(string key) => Application.Current?.TryFindResource(key);

    /// <summary>Eine Spalte: Wert oben, senkrechter Regler (-12 … +12 dB), Beschriftung unten.</summary>
    private static StackPanel Column(object source, string property, string label, string toolTip)
    {
        var column = new StackPanel { Width = 36, ToolTip = toolTip };
        var value = new TextBlock { FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 2) };
        value.SetBinding(TextBlock.TextProperty, new Binding(property) { Source = source, StringFormat = "{0:+0.0;-0.0;0.0}" });
        column.Children.Add(value);

        var slider = new Slider
        {
            Orientation = Orientation.Vertical,
            Minimum = -EqualizerSettings.MaxGainDb,
            Maximum = EqualizerSettings.MaxGainDb,
            Height = SliderHeight,
            SmallChange = 0.5,
            LargeChange = 3,
            HorizontalAlignment = HorizontalAlignment.Center,
            Focusable = false,
        };
        slider.SetBinding(RangeBase.ValueProperty, new Binding(property) { Source = source, Mode = BindingMode.TwoWay });
        slider.MouseDoubleClick += (_, e) =>
        {
            slider.Value = 0;
            e.Handled = true;
        };
        column.Children.Add(slider);
        column.Children.Add(new TextBlock { Text = label, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 2, 0, 0) });
        return column;
    }
}
