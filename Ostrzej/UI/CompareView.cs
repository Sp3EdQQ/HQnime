using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ostrzej.UI;

/// <summary>Podgląd zdjęcia z przesuwaną linią: po lewej oryginał, po prawej wynik. Kółko przybliża, przeciąganie przesuwa.</summary>
public sealed class CompareView : FrameworkElement
{
    private static readonly Brush Accent = Frozen(new SolidColorBrush(Color.FromRgb(255, 196, 87)));
    private static readonly Brush LabelBack = Frozen(new SolidColorBrush(Color.FromArgb(190, 20, 20, 26)));
    private static readonly Brush Checker = MakeChecker();
    private static readonly Typeface LabelFont = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);

    private BitmapSource? _before, _after;
    private double _zoom = 1;          // ile jednostek ekranu przypada na piksel wyniku
    private Vector _offset;            // środek widoku względem środka zdjęcia, w jednostkach ekranu
    private double _split = 0.5;
    private bool _fit = true, _dragSplit;
    private Point _last;
    private Size _image;               // rozmiar wyniku w pikselach

    public CompareView()
    {
        Focusable = true;
        ClipToBounds = true;
        SizeChanged += (_, _) => Refresh();
    }

    /// <param name="keepView">Zachowaj przybliżenie: to samo zdjęcie po zmianie ustawień.</param>
    public void Show(BitmapSource? before, BitmapSource? after, Size image, bool keepView)
    {
        if (keepView && _image.Width > 0 && image != _image && !_fit) _zoom *= _image.Width / image.Width;
        (_before, _after, _image) = (before, after, image);
        if (!keepView) { _fit = true; _split = 0.5; }
        Refresh();
    }

    public void Fit() { _fit = true; Refresh(); }

    /// <summary>Jeden piksel wyniku na jeden piksel monitora.</summary>
    public void ActualSize() => ZoomTo(Pixel, new Point(ActualWidth / 2, ActualHeight / 2));

    private double Pixel => 1 / VisualTreeHelper.GetDpi(this).DpiScaleX;
    private double FitZoom => _image.Width == 0 ? 1 : Math.Min(Pixel, Math.Min(ActualWidth / _image.Width, ActualHeight / _image.Height));

    private Rect ImageRect => new(
        ActualWidth / 2 - _offset.X - _image.Width * _zoom / 2, ActualHeight / 2 - _offset.Y - _image.Height * _zoom / 2,
        _image.Width * _zoom, _image.Height * _zoom);

    private void ZoomTo(double zoom, Point at)
    {
        if (_image.Width == 0) return;
        zoom = Math.Clamp(zoom, FitZoom, 8 * Pixel);
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        Vector fromCenter = at - center;
        _offset = (_offset + fromCenter) * (zoom / _zoom) - fromCenter;
        _zoom = zoom;
        _fit = zoom <= FitZoom * 1.0001;
        Refresh();
    }

    private void Refresh()
    {
        if (_fit) { _zoom = FitZoom; _offset = default; }
        double mx = Math.Max(0, (_image.Width * _zoom - ActualWidth) / 2), my = Math.Max(0, (_image.Height * _zoom - ActualHeight) / 2);
        _offset = new Vector(Math.Clamp(_offset.X, -mx, mx), Math.Clamp(_offset.Y, -my, my));
        // Przy pomniejszeniu dokładny filtr, przy powiększeniu zwykłe rozciąganie, takie jak w przeglądarce zdjęć.
        RenderOptions.SetBitmapScalingMode(this, _zoom < Pixel * 0.99 ? BitmapScalingMode.HighQuality : BitmapScalingMode.Linear);
        InvalidateVisual();
    }

    private double SplitX
    {
        get
        {
            Rect r = Rect.Intersect(ImageRect, new Rect(0, 0, ActualWidth, ActualHeight));
            return r.IsEmpty ? 0 : r.Left + r.Width * _split;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        var view = new Rect(0, 0, ActualWidth, ActualHeight);
        dc.DrawRectangle(Brushes.Transparent, null, view);
        if (_before == null) return;
        Rect r = ImageRect;
        if (_before.Format == PixelFormats.Bgra32) dc.DrawRectangle(Checker, null, Rect.Intersect(r, view));
        if (_after == null) { dc.DrawImage(_before, r); return; }

        double x = SplitX;
        dc.PushClip(new RectangleGeometry(new Rect(0, 0, x, ActualHeight)));
        dc.DrawImage(_before, r);
        dc.Pop();
        dc.PushClip(new RectangleGeometry(new Rect(x, 0, Math.Max(0, ActualWidth - x), ActualHeight)));
        dc.DrawImage(_after, r);
        dc.Pop();

        Rect shown = Rect.Intersect(r, view);
        dc.DrawRectangle(Accent, null, new Rect(x - 1, shown.Top, 2, shown.Height));
        var knob = new Point(x, shown.Top + shown.Height / 2);
        dc.DrawEllipse(Accent, null, knob, 14, 14);
        var arrow = new Pen(LabelBack, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        foreach (int s in new[] { -1, 1 })
        {
            dc.DrawLine(arrow, knob + new Vector(s * 4, -4), knob + new Vector(s * 8, 0));
            dc.DrawLine(arrow, knob + new Vector(s * 8, 0), knob + new Vector(s * 4, 4));
        }
        Label(dc, "Oryginał", x - 12, shown.Top + 12, shown.Left, rightAligned: true);
        Label(dc, "Wynik", x + 12, shown.Top + 12, shown.Right, rightAligned: false);
    }

    private void Label(DrawingContext dc, string text, double x, double y, double limit, bool rightAligned)
    {
        var t = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, LabelFont, 13, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        double w = t.Width + 16, left = rightAligned ? x - w : x;
        if (rightAligned ? left < limit : left + w > limit) return; // za mało miejsca po tej stronie linii
        dc.DrawRoundedRectangle(LabelBack, null, new Rect(left, y, w, t.Height + 8), 4, 4);
        dc.DrawText(t, new Point(left + 8, y + 4));
    }

    // ---------------------------------------------------------------- mysz i klawiatura

    protected override void OnMouseWheel(MouseWheelEventArgs e) { ZoomTo(_zoom * Math.Pow(1.25, e.Delta / 120.0), e.GetPosition(this)); e.Handled = true; }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (_before == null) return;
        Focus();
        _last = e.GetPosition(this);
        if (e.ClickCount == 2) { if (_fit) ZoomTo(Pixel, _last); else Fit(); return; }
        _dragSplit = _after != null && Math.Abs(_last.X - SplitX) < 16;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        Point p = e.GetPosition(this);
        if (!IsMouseCaptured)
        {
            Cursor = _after != null && Math.Abs(p.X - SplitX) < 16 ? Cursors.SizeWE : _fit ? null : Cursors.SizeAll;
            return;
        }
        if (_dragSplit) MoveSplit(p.X - _last.X);
        else { _offset -= p - _last; Refresh(); }
        _last = p;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) => ReleaseMouseCapture();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2);
        switch (e.Key)
        {
            case Key.Left: MoveSplit(-ActualWidth / 40); break;
            case Key.Right: MoveSplit(ActualWidth / 40); break;
            case Key.Add or Key.OemPlus: ZoomTo(_zoom * 1.25, center); break;
            case Key.Subtract or Key.OemMinus: ZoomTo(_zoom / 1.25, center); break;
            case Key.D0 or Key.NumPad0: Fit(); break;
            case Key.D1 or Key.NumPad1: ActualSize(); break;
            default: return;
        }
        e.Handled = true;
    }

    private void MoveSplit(double dx)
    {
        Rect r = Rect.Intersect(ImageRect, new Rect(0, 0, ActualWidth, ActualHeight));
        if (r.IsEmpty || r.Width == 0) return;
        _split = Math.Clamp(_split + dx / r.Width, 0, 1);
        InvalidateVisual();
    }

    private static Brush Frozen(Brush b) { b.Freeze(); return b; }

    private static Brush MakeChecker()
    {
        var g = new DrawingGroup();
        g.Children.Add(new GeometryDrawing(Frozen(new SolidColorBrush(Color.FromRgb(214, 214, 218))), null, new RectangleGeometry(new Rect(0, 0, 16, 16))));
        var dark = new GeometryGroup { Children = { new RectangleGeometry(new Rect(0, 0, 8, 8)), new RectangleGeometry(new Rect(8, 8, 8, 8)) } };
        g.Children.Add(new GeometryDrawing(Frozen(new SolidColorBrush(Color.FromRgb(180, 180, 186))), null, dark));
        return Frozen(new DrawingBrush(g) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 16, 16), ViewportUnits = BrushMappingMode.Absolute });
    }
}
