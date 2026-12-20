using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MusicWorker.App.Services;

namespace MusicWorker.App.Views;

/// <summary>
/// Eigene Tastenkürzel festlegen: in das Feld klicken und die gewünschte Kombination drücken.
/// Erlaubt sind Kombinationen mit Strg oder Alt sowie F1–F12 – so bleibt das Tippen in Textfeldern unberührt.
/// </summary>
public sealed class ShortcutEditorWindow : Window
{
    private readonly Dictionary<string, TextBox> _boxes = [];

    public ShortcutEditorWindow(IReadOnlyList<ShortcutEntry> entries)
    {
        Title = "Eigene Tastenkürzel";
        Width = 620;
        Height = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        var grid = new Grid { Margin = new Thickness(0, 0, 8, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(150) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        AddRow(grid, 0, Header("Befehl"), Header("Fest"), Header("Eigenes Kürzel"), new TextBlock());

        for (int i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var box = new TextBox { Text = entry.Custom ?? "", IsReadOnly = true, IsReadOnlyCaretVisible = false, Margin = new Thickness(0, 2, 6, 2), ToolTip = "Hineinklicken und die Tastenkombination drücken" };
            box.PreviewKeyDown += (_, e) => Capture(box, e);
            _boxes[entry.Command] = box;
            var clear = new Button { Content = "Löschen", Padding = new Thickness(6, 0, 6, 0), Margin = new Thickness(0, 2, 0, 2) };
            clear.Click += (_, _) => box.Text = "";
            var builtIn = new TextBlock { Text = entry.BuiltIn, VerticalAlignment = VerticalAlignment.Center };
            builtIn.SetResourceReference(TextBlock.ForegroundProperty, "Theme.ForegroundDim");
            AddRow(grid, i + 1, new TextBlock { Text = entry.Label, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, builtIn, box, clear);
        }

        var hint = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10),
            Text = "In ein Feld klicken und die Kombination drücken (mit Strg oder Alt, oder F1–F12). Ein eigenes Kürzel gilt zusätzlich " +
                   "zum festen und hat Vorrang, falls es dieselbe Kombination benutzt. Entf oder Rücktaste leert das Feld.",
        };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Theme.ForegroundDim");

        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => DialogResult = true;
        var reset = new Button { Content = "Alle löschen", MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        reset.Click += (_, _) => { foreach (var b in _boxes.Values) b.Text = ""; };
        var cancel = new Button { Content = "Abbrechen", IsCancel = true, MinWidth = 80 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        buttons.Children.Add(reset);
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var root = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(hint, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(hint);
        root.Children.Add(buttons);
        root.Children.Add(new ScrollViewer { Content = grid, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = root;
    }

    /// <summary>Befehl → Kürzel (nur belegte Felder).</summary>
    public IReadOnlyDictionary<string, string> Result =>
        _boxes.Where(p => p.Value.Text.Length > 0).ToDictionary(p => p.Key, p => p.Value.Text);

    private static TextBlock Header(string text) => new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) };

    private static void AddRow(Grid grid, int row, UIElement a, UIElement b, UIElement c, UIElement d)
    {
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        UIElement[] cells = [a, b, c, d];
        for (int col = 0; col < cells.Length; col++)
        {
            Grid.SetRow(cells[col], row);
            Grid.SetColumn(cells[col], col);
            grid.Children.Add(cells[col]);
        }
    }

    private void Capture(TextBox box, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab)
        {
            return; // Tab wechselt weiter das Feld
        }

        e.Handled = true;
        if (key is Key.Delete or Key.Back && Keyboard.Modifiers == ModifierKeys.None)
        {
            box.Text = "";
            return;
        }

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin)
        {
            return;
        }

        if (ShortcutText.Format(Keyboard.Modifiers, key) is { } text)
        {
            foreach (var other in _boxes.Values.Where(b => b != box && b.Text == text))
            {
                other.Text = ""; // jede Kombination nur einmal
            }

            box.Text = text;
        }
    }
}

/// <summary>Text ↔ Tastenkombination für eigene Kürzel (Format wie „Ctrl+Shift+M“).</summary>
public static class ShortcutText
{
    public static string? Format(ModifierKeys modifiers, Key key)
    {
        bool function = key is >= Key.F1 and <= Key.F12;
        if (!function && (modifiers & (ModifierKeys.Control | ModifierKeys.Alt)) == 0)
        {
            return null;
        }

        var parts = new List<string>();
        if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl");
        if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt");
        if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift");
        parts.Add(key.ToString());
        return string.Join("+", parts);
    }

    public static bool TryParse(string text, out ModifierKeys modifiers, out Key key)
    {
        modifiers = ModifierKeys.None;
        key = Key.None;
        foreach (string part in text.Split('+', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part)
            {
                case "Ctrl": modifiers |= ModifierKeys.Control; break;
                case "Alt": modifiers |= ModifierKeys.Alt; break;
                case "Shift": modifiers |= ModifierKeys.Shift; break;
                default:
                    if (!Enum.TryParse(part, out key))
                    {
                        return false;
                    }

                    break;
            }
        }

        return key != Key.None;
    }
}
