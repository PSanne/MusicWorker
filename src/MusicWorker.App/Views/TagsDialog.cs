using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using MusicWorker.Core.Audio;

namespace MusicWorker.App.Views;

/// <summary>Titelinformationen (Tags) bearbeiten: Titel, Interpret, Album, Jahr, Genre, Titelnummer, Kommentar und Cover.</summary>
public sealed class TagsDialog : Window
{
    private readonly TextBox _title = Box();
    private readonly TextBox _artist = Box();
    private readonly TextBox _album = Box();
    private readonly TextBox _year = Box();
    private readonly TextBox _genre = Box();
    private readonly TextBox _track = Box();
    private readonly TextBox _comment = Box();
    private readonly Image _coverImage = new() { Width = 120, Height = 120, Stretch = System.Windows.Media.Stretch.Uniform };
    private readonly TextBlock _coverText = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), MaxWidth = 140 };
    private byte[]? _cover;

    public TagsDialog(AudioTags current, string note)
    {
        Title = "Titelinformationen (Tags)";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        _title.Text = current.Title;
        _artist.Text = current.Artist;
        _album.Text = current.Album;
        _year.Text = current.Year;
        _genre.Text = current.Genre;
        _track.Text = current.Track;
        _comment.Text = current.Comment;
        _cover = current.Cover;

        var fields = new Grid { Margin = new Thickness(0, 0, 14, 0) };
        fields.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        fields.ColumnDefinitions.Add(new ColumnDefinition());
        (string, TextBox)[] rows =
        [
            ("Titel", _title), ("Interpret", _artist), ("Album", _album), ("Jahr", _year),
            ("Genre", _genre), ("Titelnummer", _track), ("Kommentar", _comment),
        ];
        for (int i = 0; i < rows.Length; i++)
        {
            fields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var label = new TextBlock { Text = rows[i].Item1 + ":", VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 6) };
            Grid.SetRow(label, i);
            Grid.SetRow(rows[i].Item2, i);
            Grid.SetColumn(rows[i].Item2, 1);
            fields.Children.Add(label);
            fields.Children.Add(rows[i].Item2);
        }

        var choose = new Button { Content = "Cover wählen …", Margin = new Thickness(0, 8, 0, 4), Padding = new Thickness(6, 2, 6, 2) };
        choose.Click += (_, _) => ChooseCover();
        var remove = new Button { Content = "Cover entfernen", Padding = new Thickness(6, 2, 6, 2) };
        remove.Click += (_, _) =>
        {
            _cover = null;
            ShowCover();
        };
        var coverPanel = new StackPanel { Width = 140 };
        coverPanel.Children.Add(new Border { BorderThickness = new Thickness(1), Child = _coverImage, Width = 122, Height = 122, HorizontalAlignment = HorizontalAlignment.Left });
        coverPanel.Children.Add(_coverText);
        coverPanel.Children.Add(choose);
        coverPanel.Children.Add(remove);
        ((Border)coverPanel.Children[0]).SetResourceReference(Border.BorderBrushProperty, "Theme.ControlBorder");

        var top = new DockPanel();
        DockPanel.SetDock(coverPanel, Dock.Right);
        top.Children.Add(coverPanel);
        top.Children.Add(fields);

        var ok = new Button { Content = "OK", IsDefault = true, MinWidth = 80, Margin = new Thickness(0, 0, 8, 0) };
        ok.Click += (_, _) => DialogResult = true;
        var cancel = new Button { Content = "Abbrechen", IsCancel = true, MinWidth = 80 };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        var hint = new TextBlock { Text = note, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 10) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "Theme.ForegroundDim");

        var panel = new StackPanel { Margin = new Thickness(14) };
        panel.Children.Add(hint);
        panel.Children.Add(top);
        panel.Children.Add(buttons);
        Content = panel;
        ShowCover();
        Loaded += (_, _) => _title.Focus();
    }

    public AudioTags Result => new()
    {
        Title = _title.Text.Trim(), Artist = _artist.Text.Trim(), Album = _album.Text.Trim(), Year = _year.Text.Trim(),
        Genre = _genre.Text.Trim(), Track = _track.Text.Trim(), Comment = _comment.Text.Trim(), Cover = _cover,
    };

    private static TextBox Box() => new() { Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(3) };

    private void ChooseCover()
    {
        var dialog = new OpenFileDialog { Title = "Coverbild wählen", Filter = "Bilder (JPEG, PNG)|*.jpg;*.jpeg;*.png" };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var bytes = File.ReadAllBytes(dialog.FileName);
        if (bytes.Length > 8 * 1024 * 1024)
        {
            MessageBox.Show(this, "Das Bild ist größer als 8 MB. Bitte ein kleineres Bild wählen (500 – 1500 Pixel reichen).", Title);
            return;
        }

        _cover = bytes;
        ShowCover();
    }

    private void ShowCover()
    {
        if (_cover is null)
        {
            _coverImage.Source = null;
            _coverText.Text = "Kein Cover";
            return;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(_cover);
            image.EndInit();
            image.Freeze();
            _coverImage.Source = image;
            _coverText.Text = $"{image.PixelWidth} × {image.PixelHeight} Pixel, {_cover.Length / 1024} KB";
        }
        catch (Exception ex) when (ex is NotSupportedException or IOException or InvalidOperationException)
        {
            _coverImage.Source = null;
            _coverText.Text = "Bild kann nicht angezeigt werden";
        }
    }
}
