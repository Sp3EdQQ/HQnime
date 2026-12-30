using Ostrzej.Native;

namespace Ostrzej.Engine;

public enum ImageKind { Clean, Compressed, Blurry, NoAi }

/// <summary>Piksele zdjęcia w układzie BGRA, 8 bitów na kanał.</summary>
internal sealed record Picture(byte[] Bgra, int W, int H, bool HasAlpha);

/// <summary>
/// Powiększa pojedyncze zdjęcie tą samą siecią co film. Zdjęcie jest dzielone na kafelki z zakładką,
/// dzięki czemu duże pliki mieszczą się w pamięci karty, a w wyniku nie widać łączeń.
/// </summary>
internal static unsafe class ImageUpscaler
{
    /// <summary>Największy wynik w pikselach. Większy zająłby kilka gigabajtów pamięci komputera.</summary>
    public const long MaxPixels = 200_000_000;

    private const int Tile = 512;
    /// <summary>Zakładka kafelków: więcej, niż sięga wzrok wszystkich warstw sieci razem.</summary>
    private const int Margin = 32;

    public static bool Fits(int w, int h, int zoom) => (long)w * h * zoom * zoom <= MaxPixels;

    /// <summary>
    /// Kolejność sieci dobrana pomiarem. Film jest rozmyty, więc tam najpierw działa sieć Restore; wyraźne zdjęcie
    /// wychodzi po niej przerysowane, a sama sieć Upscale daje wynik najbliższy oryginałowi.
    /// </summary>
    private static string[] Networks(ImageKind kind, int zoom) => kind switch
    {
        ImageKind.NoAi => [],
        ImageKind.Compressed => zoom == 2 ? ["Upscale_Denoise_CNN_x2_UL"] : ["Upscale_Denoise_CNN_x2_UL", "Restore_CNN_Soft_UL", "Upscale_CNN_x2_UL"],
        ImageKind.Blurry => zoom == 2 ? ["Restore_CNN_UL", "Upscale_CNN_x2_UL"] : ["Restore_CNN_UL", "Upscale_CNN_x2_UL", "Restore_CNN_UL", "Upscale_CNN_x2_UL"],
        _ => zoom == 2 ? ["Upscale_CNN_x2_UL"] : ["Upscale_CNN_x2_UL", "Upscale_CNN_x2_UL"],
    };

    /// <param name="zoom">2 albo 4.</param>
    public static Picture Run(Picture src, int zoom, ImageKind kind, int sharpen, IProgress<double>? progress = null,
        CancellationToken cancel = default, int tile = Tile)
    {
        if (!Fits(src.W, src.H, zoom)) throw new InvalidOperationException("Wynik byłby za duży.");
        int tw = Math.Min(tile, src.W + 2 * Margin), th = Math.Min(tile, src.H + 2 * Margin);
        using var gpu = new Gpu();
        using var pipe = new Pipeline(gpu, tw, th, zoom, Networks(kind, zoom));
        using var run = new TileRun(gpu, pipe, zoom, sharpen / 100f);

        double part = src.HasAlpha ? 0.5 : 1;
        byte[] color = src.HasAlpha ? BleedColors(src) : src.Bgra;
        var result = new byte[(long)src.W * zoom * src.H * zoom * 4];
        run.Process(color, src.W, src.H, result, p => progress?.Report(p * part), cancel);
        if (src.HasAlpha)
        {
            // Przezroczystość przechodzi przez tę samą sieć jako szary obraz, więc jej krawędź pasuje do krawędzi rysunku.
            var alpha = new byte[result.LongLength];
            run.Process(AlphaAsGray(src), src.W, src.H, alpha, p => progress?.Report(part + p * part), cancel);
            MergeAlpha(src, zoom, alpha, result);
        }
        return new Picture(result, src.W * zoom, src.H * zoom, src.HasAlpha);
    }

    private sealed class TileRun(Gpu gpu, Pipeline pipe, int zoom, float sharpen) : IDisposable
    {
        private readonly int _tw = pipe.Input.W, _th = pipe.Input.H;
        private readonly Tex _target = gpu.CreateTex(pipe.Input.W * zoom, pipe.Input.H * zoom, Fmt.Bgra8, Bind.Rtv | Bind.Srv);
        private readonly Tex _staging = gpu.CreateTex(pipe.Input.W * zoom, pipe.Input.H * zoom, Fmt.Bgra8, Bind.None, staging: true);
        private readonly Buf _constants = gpu.CreateConstants([0, 0, 0, 0]);
        private readonly byte[] _in = new byte[pipe.Input.W * pipe.Input.H * 4];
        private readonly byte[] _out = new byte[pipe.Input.W * zoom * pipe.Input.H * zoom * 4];

        public void Process(byte[] src, int w, int h, byte[] dst, Action<double> progress, CancellationToken cancel)
        {
            int stepX = _tw - 2 * Margin, stepY = _th - 2 * Margin, done = 0;
            int total = ((w + stepX - 1) / stepX) * ((h + stepY - 1) / stepY);
            var values = new float[4];
            for (int y0 = 0; y0 < h; y0 += stepY)
                for (int x0 = 0; x0 < w; x0 += stepX)
                {
                    cancel.ThrowIfCancellationRequested();
                    Cut(src, w, h, x0 - Margin, y0 - Margin);
                    using (Tex input = gpu.CreateTex(_tw, _th, Fmt.Bgra8, Bind.Srv, pixels: _in, pitch: _tw * 4))
                        gpu.CopyRegion(pipe.Input, 0, 0, input.Ptr, 0, 0, _tw, _th);
                    pipe.Run();
                    Overlay.Compose(gpu, pipe.Result, pipe.Input, _target, _constants, values, sharpen, Overlay.StillImage);
                    gpu.CopyRegion(_staging, 0, 0, _target.Ptr, 0, 0, _target.W, _target.H);
                    gpu.Read(_staging, wait: true, _out);

                    int cw = Math.Min(stepX, w - x0) * zoom * 4, ch = Math.Min(stepY, h - y0) * zoom;
                    for (int y = 0; y < ch; y++)
                        _out.AsSpan(((y + Margin * zoom) * _target.W + Margin * zoom) * 4, cw)
                            .CopyTo(new Span<byte>(dst, checked((int)((((long)y0 * zoom + y) * w + x0) * zoom * 4)), cw));
                    progress((double)++done / total);
                }
        }

        /// <summary>Wycina kafelek. Poza zdjęciem powtarza skrajne piksele.</summary>
        private void Cut(byte[] src, int w, int h, int left, int top)
        {
            fixed (byte* s = src, d = _in)
                for (int y = 0; y < _th; y++)
                {
                    uint* from = (uint*)s + (long)Math.Clamp(top + y, 0, h - 1) * w, to = (uint*)d + (long)y * _tw;
                    for (int x = 0; x < _tw; x++) to[x] = from[Math.Clamp(left + x, 0, w - 1)];
                }
        }

        public void Dispose() { _constants.Dispose(); _staging.Dispose(); _target.Dispose(); }
    }

    // ---------------------------------------------------------------- przezroczystość

    /// <summary>
    /// Przezroczyste piksele mają zwykle przypadkowy kolor (często czarny), który sieć wciągnęłaby w krawędź.
    /// Dlatego kolor rysunku rozlewa się na kilka pikseli na zewnątrz.
    /// </summary>
    private static byte[] BleedColors(Picture p)
    {
        int w = p.W, h = p.H;
        byte[] cur = (byte[])p.Bgra.Clone();
        var known = new bool[w * h];
        for (int i = 0; i < known.Length; i++) known[i] = cur[i * 4 + 3] > 0;
        for (int pass = 0; pass < 12; pass++)
        {
            byte[] next = (byte[])cur.Clone();
            bool[] nextKnown = (bool[])known.Clone();
            Parallel.For(0, h, y =>
            {
                for (int x = 0; x < w; x++)
                {
                    if (known[y * w + x]) continue;
                    int b = 0, g = 0, r = 0, n = 0;
                    for (int yy = Math.Max(0, y - 1); yy <= Math.Min(h - 1, y + 1); yy++)
                        for (int xx = Math.Max(0, x - 1); xx <= Math.Min(w - 1, x + 1); xx++)
                        {
                            int q = yy * w + xx;
                            if (!known[q]) continue;
                            b += cur[q * 4]; g += cur[q * 4 + 1]; r += cur[q * 4 + 2]; n++;
                        }
                    if (n == 0) continue;
                    int o = (y * w + x) * 4;
                    next[o] = (byte)(b / n); next[o + 1] = (byte)(g / n); next[o + 2] = (byte)(r / n);
                    nextKnown[y * w + x] = true;
                }
            });
            cur = next; known = nextKnown;
        }
        return cur;
    }

    private static byte[] AlphaAsGray(Picture p)
    {
        var o = new byte[p.Bgra.Length];
        for (int i = 0; i < o.Length; i += 4) { o[i] = o[i + 1] = o[i + 2] = p.Bgra[i + 3]; o[i + 3] = 255; }
        return o;
    }

    /// <summary>Wpisuje powiększoną przezroczystość, ale nie wychodzi poza zakres z okolicy w oryginale: pełne zostaje pełne, puste puste.</summary>
    private static void MergeAlpha(Picture src, int zoom, byte[] alpha, byte[] result)
    {
        int w = src.W, h = src.H;
        Parallel.For(0, h, sy =>
        {
            for (int sx = 0; sx < w; sx++)
            {
                byte lo = 255, hi = 0;
                for (int yy = Math.Max(0, sy - 1); yy <= Math.Min(h - 1, sy + 1); yy++)
                    for (int xx = Math.Max(0, sx - 1); xx <= Math.Min(w - 1, sx + 1); xx++)
                    {
                        byte a = src.Bgra[(yy * w + xx) * 4 + 3];
                        lo = Math.Min(lo, a); hi = Math.Max(hi, a);
                    }
                for (int y = sy * zoom; y < (sy + 1) * zoom; y++)
                    for (int x = sx * zoom; x < (sx + 1) * zoom; x++)
                    {
                        long o = ((long)y * w * zoom + x) * 4;
                        result[o + 3] = Math.Clamp(alpha[o + 1], lo, hi);
                    }
            }
        });
    }
}
