using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Ostrzej.Engine;

namespace Ostrzej;

/// <summary>Zdjęcie z pliku: piksele, profil kolorów i liczba klatek (animacje mają ich więcej).</summary>
internal sealed record LoadedImage(Picture Picture, ReadOnlyCollection<ColorContext>? Profile, int Frames);

/// <summary>Wczytywanie i zapisywanie zdjęć kodekami Windowsa.</summary>
internal static class ImageFile
{
    public static LoadedImage Load(string path)
    {
        using FileStream s = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(s, BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
        BitmapFrame frame = decoder.Frames[0];
        // Profil szary albo CMYK nie pasuje do wyniku, który zawsze jest w RGB.
        bool rgb = frame.Format.Masks.Count >= 3 && frame.Format != PixelFormats.Cmyk32;
        return new LoadedImage(FromBitmap(Upright(frame, Orientation(frame))), rgb ? frame.ColorContexts : null, decoder.Frames.Count);
    }

    public static Picture FromBitmap(BitmapSource source)
    {
        var f = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int w = f.PixelWidth, h = f.PixelHeight;
        if ((long)w * h > ImageUpscaler.MaxPixels) throw new InvalidOperationException("To zdjęcie jest za duże.");
        var px = new byte[w * h * 4];
        f.CopyPixels(px, w * 4, 0);
        bool alpha = false, visible = false;
        for (int i = 3; i < px.Length; i += 4) { alpha |= px[i] < 255; visible |= px[i] > 0; }
        // Obrazy ze schowka miewają przezroczystość wyzerowaną w całości. To znaczy „nie podano”, a nie „niewidoczne”.
        if (!visible) { alpha = false; for (int i = 3; i < px.Length; i += 4) px[i] = 255; }
        return new Picture(px, w, h, alpha);
    }

    public static BitmapSource ToBitmap(Picture p)
    {
        var b = BitmapSource.Create(p.W, p.H, 96, 96, p.HasAlpha ? PixelFormats.Bgra32 : PixelFormats.Bgr32, null, p.Bgra, p.W * 4);
        b.Freeze();
        return b;
    }

    /// <summary>Zapisuje PNG albo, gdy nazwa kończy się na .jpg lub .jpeg, JPEG w wysokiej jakości.</summary>
    public static void Save(string path, BitmapSource image, ReadOnlyCollection<ColorContext>? profile)
    {
        bool jpeg = Path.GetExtension(path).ToLowerInvariant() is ".jpg" or ".jpeg";
        BitmapEncoder encoder = jpeg ? new JpegBitmapEncoder { QualityLevel = 96 } : new PngBitmapEncoder();
        if (jpeg && image.Format == PixelFormats.Bgra32) image = OnWhite(image);
        else if (image.Format == PixelFormats.Bgr32) image = new FormatConvertedBitmap(image, PixelFormats.Bgr24, null, 0);
        encoder.Frames.Add(BitmapFrame.Create(image, null, null, profile));

        // Najpierw plik tymczasowy: przerwany zapis nie zniszczy istniejącego zdjęcia.
        string tmp = path + ".tmp";
        try
        {
            using (FileStream s = File.Create(tmp)) encoder.Save(s);
            File.Move(tmp, path, true);
        }
        catch { File.Delete(tmp); throw; }
    }

    /// <summary>JPEG nie zna przezroczystości, więc obraz trafia na białe tło.</summary>
    private static BitmapSource OnWhite(BitmapSource image)
    {
        int w = image.PixelWidth, h = image.PixelHeight;
        var px = new byte[w * h * 4];
        image.CopyPixels(px, w * 4, 0);
        for (int i = 0; i < px.Length; i += 4)
            for (int c = 0, a = px[i + 3]; c < 3; c++) px[i + c] = (byte)((px[i + c] * a + 255 * (255 - a) + 127) / 255);
        return new FormatConvertedBitmap(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, px, w * 4), PixelFormats.Bgr24, null, 0);
    }

    // ---------------------------------------------------------------- obrót z aparatu

    private static int Orientation(BitmapFrame frame)
    {
        try { return (frame.Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") is ushort v ? v : 1; }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException or IOException) { return 1; }
    }

    /// <summary>Telefony zapisują zdjęcie bokiem i dopisują, jak je obrócić. Tu obracamy naprawdę.</summary>
    private static BitmapSource Upright(BitmapSource image, int orientation)
    {
        (double angle, bool flip) = orientation switch
        {
            2 => (0, true), 3 => (180, false), 4 => (180, true), 5 => (270, true), 6 => (90, false), 7 => (90, true), 8 => (270, false), _ => (0.0, false),
        };
        if (angle == 0 && !flip) return image;
        var t = new TransformGroup();
        if (flip) t.Children.Add(new ScaleTransform(-1, 1));
        t.Children.Add(new RotateTransform(angle));
        return new TransformedBitmap(image, t);
    }
}
