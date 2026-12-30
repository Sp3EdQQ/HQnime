using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Ostrzej.Engine;

namespace Ostrzej.UI;

/// <summary>Powiększanie pojedynczego zdjęcia: wczytaj, porównaj, zapisz.</summary>
public partial class PhotoWindow : Window
{
    private sealed record KindInfo(ImageKind Kind, string Name, string Description)
    {
        public override string ToString() => Name;
    }

    private static readonly KindInfo[] Kinds =
    [
        new(ImageKind.Clean, "Wyraźne", "Czyste rysunki, zrzuty ekranu i ostre zdjęcia. Wynik najbliższy oryginałowi."),
        new(ImageKind.Compressed, "Z kompresją lub szumem", "Zdjęcia z internetu i komunikatorów. Wygładza ślady kompresji i ziarno."),
        new(ImageKind.Blurry, "Rozmyte", "Najmocniej odtwarza linie. Dobre do kadrów z anime, na prawdziwych zdjęciach może dorysować kontury."),
        new(ImageKind.NoAi, "Bez sieci neuronowej", "Zwykłe powiększanie. Wybierz, gdy liście, włosy lub skóra wyglądają jak namalowane."),
    ];

    private readonly Settings _settings;
    private readonly SemaphoreSlim _oneAtATime = new(1);
    private bool _loading = true;

    private Picture? _source;
    private BitmapSource? _before, _after;
    private ReadOnlyCollection<ColorContext>? _profile;
    private string? _sourcePath, _savedPath;
    private int _resultZoom;
    private CancellationTokenSource? _job;
    private bool _saving, _closeAfterSave;

    internal PhotoWindow(Settings settings)
    {
        _settings = settings;
        InitializeComponent();
        Rodzaj.ItemsSource = Kinds;
        Rodzaj.SelectedItem = Kinds.FirstOrDefault(k => k.Kind == settings.ImageKind) ?? Kinds[0];
        Ostrosc.Value = settings.ImageSharpen;
        foreach (RadioButton r in Razy.Children) { r.IsChecked = (string)r.Tag == (settings.ImageZoom == 4 ? "4" : "2"); r.Checked += (_, _) => Change(); }
        Rodzaj.SelectionChanged += (_, _) => Change();
        Ostrosc.ValueChanged += (_, _) => Change();
        Wybierz.Click += (_, _) => Choose();
        Dopasuj.Click += (_, _) => Widok.Fit();
        Pelny.Click += (_, _) => Widok.ActualSize();
        Zapisz.Click += (_, _) => Save();
        Kopiuj.Click += (_, _) => Copy();
        Pokaz.Click += (_, _) => { if (_savedPath != null) Process.Start("explorer.exe", $"/select,\"{_savedPath}\""); };
        _loading = false;
        Describe();
    }

    private int Zoom => (string)Razy.Children.OfType<RadioButton>().First(r => r.IsChecked == true).Tag == "4" ? 4 : 2;

    // ---------------------------------------------------------------- wczytywanie

    private void Choose()
    {
        var d = new OpenFileDialog { Filter = "Zdjęcia|*.jpg;*.jpeg;*.jfif;*.png;*.webp;*.bmp;*.gif;*.tif;*.tiff|Wszystkie pliki|*.*" };
        if (d.ShowDialog(this) == true) Open(d.FileName);
    }

    internal async void Open(string path)
    {
        try
        {
            LoadedImage img = await Task.Run(() => ImageFile.Load(path));
            Use(img.Picture, img.Profile, path);
            if (img.Frames > 1) Say("Ten plik ma kilka klatek. Powiększam pierwszą.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say("Nie mogę otworzyć tego pliku. " + e.Message); }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or COMException or ArgumentException)
        {
            Say($"Windows nie potrafi odczytać pliku {Path.GetFileName(path)}. Spróbuj z plikiem JPG lub PNG.");
        }
        catch (Exception e) { Fail(e); }
    }

    private void Paste()
    {
        try
        {
            if (Clipboard.ContainsFileDropList()) { Open(Clipboard.GetFileDropList()[0]!); return; }
            if (Clipboard.GetImage() is { } image) Use(ImageFile.FromBitmap(image), null, null);
            else Say("W schowku nie ma obrazu.");
        }
        catch (Exception e) { Fail(e); }
    }

    private void Use(Picture picture, ReadOnlyCollection<ColorContext>? profile, string? path)
    {
        (_source, _profile, _sourcePath, _after) = (picture, profile, path, null);
        _before = ImageFile.ToBitmap(picture);
        Pusto.Visibility = Visibility.Collapsed;
        Podglad.Visibility = Visibility.Visible;
        Title = path == null ? "Ostrzej: zdjęcia" : $"{Path.GetFileName(path)} – Ostrzej";
        if (Zoom == 4 && !ImageUpscaler.Fits(picture.W, picture.H, 4))
        {
            _loading = true; // to wymusza rozmiar zdjęcia, więc nie zapisujemy tego jako wyboru użytkownika
            ((RadioButton)Razy.Children[0]).IsChecked = true;
            _loading = false;
        }
        Widok.Show(_before, null, new Size(picture.W * Zoom, picture.H * Zoom), keepView: false);
        Describe();
        Upscale(wait: 0, keepView: false);
    }

    // ---------------------------------------------------------------- powiększanie

    private void Change()
    {
        if (_loading) return;
        _settings.ImageKind = ((KindInfo)Rodzaj.SelectedItem).Kind;
        _settings.ImageZoom = Zoom;
        _settings.ImageSharpen = (int)Ostrosc.Value;
        _settings.Save();
        Describe();
        if (_source != null) Upscale(wait: 250, keepView: true);
    }

    private void Describe()
    {
        RodzajOpis.Text = ((KindInfo)Rodzaj.SelectedItem).Description;
        OstroscTekst.Text = (int)Ostrosc.Value + "%";
        if (_source is not { } s) { Rozmiar.Text = "Szerokość i wysokość rosną tyle razy."; return; }
        bool four = ImageUpscaler.Fits(s.W, s.H, 4);
        ((RadioButton)Razy.Children[1]).IsEnabled = four;
        Rozmiar.Text = $"{s.W}×{s.H} → {s.W * Zoom}×{s.H * Zoom}" + (four ? "" : "\nWynik 4× byłby za duży dla tego zdjęcia.");
    }

    private async void Upscale(int wait, bool keepView)
    {
        _job?.Cancel();
        var job = _job = new CancellationTokenSource();
        (Picture source, int zoom, int sharpen, ImageKind kind) = (_source!, Zoom, (int)Ostrosc.Value, ((KindInfo)Rodzaj.SelectedItem).Kind);
        Pokaz.Visibility = Visibility.Collapsed;
        Zapisz.IsEnabled = Kopiuj.IsEnabled = false;
        if (!ImageUpscaler.Fits(source.W, source.H, zoom))
        {
            Postep.Visibility = Visibility.Hidden;
            Say("To zdjęcie jest już tak duże, że po powiększeniu nie zmieściłoby się w pamięci.");
            return;
        }
        Say("Powiększam…");
        Postep.Value = 0;
        Postep.Visibility = Visibility.Visible;
        var progress = new Progress<double>(p => { if (job == _job) Postep.Value = p; });
        try
        {
            await Task.Delay(wait, job.Token);
            await _oneAtATime.WaitAsync(job.Token);
            var clock = Stopwatch.StartNew();
            BitmapSource result;
            try { result = await Task.Run(() => ImageFile.ToBitmap(ImageUpscaler.Run(source, zoom, kind, sharpen, progress, job.Token)), job.Token); }
            finally { _oneAtATime.Release(); }
            if (job != _job) return;
            _after = result;
            _resultZoom = zoom;
            Widok.Show(_before, _after, new Size(result.PixelWidth, result.PixelHeight), keepView);
            Zapisz.IsEnabled = Kopiuj.IsEnabled = !_saving;
            Postep.Visibility = Visibility.Hidden;
            Say($"Gotowe w {clock.Elapsed.TotalSeconds:0.0} s.");
        }
        catch (OperationCanceledException) { }
        catch (Exception e) { if (job == _job) { Postep.Visibility = Visibility.Hidden; Fail(e); } }
    }

    // ---------------------------------------------------------------- zapis

    private async void Save()
    {
        if (_after is not { } image) return;
        var d = new SaveFileDialog
        {
            Filter = "PNG, bez utraty jakości|*.png|JPEG, mniejszy plik|*.jpg",
            FileName = $"{(_sourcePath == null ? "zdjęcie" : Path.GetFileNameWithoutExtension(_sourcePath))} {_resultZoom}x.png",
            DefaultExt = ".png",
            InitialDirectory = _sourcePath == null ? "" : Path.GetDirectoryName(Path.GetFullPath(_sourcePath)),
        };
        if (d.ShowDialog(this) != true) return;
        _saving = true;
        Zapisz.IsEnabled = false;
        Say("Zapisuję…");
        try
        {
            ReadOnlyCollection<ColorContext>? profile = _profile;
            await Task.Run(() => ImageFile.Save(d.FileName, image, profile));
            _savedPath = d.FileName;
            Pokaz.Visibility = Visibility.Visible;
            Say("Zapisano: " + Path.GetFileName(d.FileName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Say("Nie udało się zapisać. " + e.Message); _closeAfterSave = false; }
        catch (Exception e) { Fail(e); _closeAfterSave = false; }
        _saving = false;
        Zapisz.IsEnabled = Kopiuj.IsEnabled = _after != null && Postep.Visibility != Visibility.Visible;
        if (_closeAfterSave) Close();
    }

    private void Copy()
    {
        try { Clipboard.SetImage(_after!); Say("Skopiowano do schowka."); }
        catch (Exception e) { Fail(e); }
    }

    private void Say(string text) => Stan.Text = text;

    private void Fail(Exception e)
    {
        Log.Write("Zdjęcie: " + e);
        Say(e is OutOfMemoryException ? "Zabrakło pamięci. Spróbuj z mniejszym powiększeniem." : "Coś poszło nie tak: " + e.Message);
    }

    // ---------------------------------------------------------------- okno

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        bool ctrl = Keyboard.Modifiers == ModifierKeys.Control;
        if (ctrl && e.Key == Key.V) Paste();
        else if (ctrl && e.Key == Key.O) Choose();
        else if (ctrl && e.Key == Key.S && Zapisz.IsEnabled) Save();
        else if (ctrl && e.Key == Key.C && Kopiuj.IsEnabled) Copy();
        else { base.OnPreviewKeyDown(e); return; }
        e.Handled = true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        bool ok = e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = ok ? DragDropEffects.Copy : DragDropEffects.None;
        if (ok) Ramka.SetResourceReference(BorderBrushProperty, "AccentFillColorDefaultBrush");
        e.Handled = true;
    }

    protected override void OnDragLeave(DragEventArgs e) => Ramka.SetResourceReference(BorderBrushProperty, "CardStrokeColorDefaultBrush");

    protected override void OnDrop(DragEventArgs e)
    {
        OnDragLeave(e);
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files) Open(files[0]);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // Zamknięcie w trakcie zapisu zostawiłoby niepełny plik, więc okno znika dopiero po nim.
        if (_saving) { e.Cancel = true; _closeAfterSave = true; return; }
        _job?.Cancel();
        base.OnClosing(e);
    }
}
