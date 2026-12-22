using System.Windows;
using System.Windows.Media;

namespace VeloraPC.UI;

/// <summary>Line icons (24x24 grid) from Lucide, https://lucide.dev (ISC License, see THIRD-PARTY.txt).</summary>
public static class Icons
{
    static readonly Dictionary<string, string> Data = new()
    {
        ["home"] = "M 12 14 l 4 -4 M 3.34 19 a 10 10 0 1 1 17.32 0",
        ["ram"] = "M 6 19 v -3 M 10 19 v -3 M 14 19 v -3 M 18 19 v -3 M 8 11 V 9 M 16 11 V 9 M 12 11 V 9 M 2 15 h 20 M 2 7 a 2 2 0 0 1 2 -2 h 16 a 2 2 0 0 1 2 2 v 1.1 a 2 2 0 0 0 0 3.837 V 17 a 2 2 0 0 1 -2 2 H 4 a 2 2 0 0 1 -2 -2 v -5.1 a 2 2 0 0 0 0 -3.837 Z",
        ["clean"] = "M 22 12 L 2 12 M 5.45 5.11 2 12 v 6 a 2 2 0 0 0 2 2 h 16 a 2 2 0 0 0 2 -2 v -6 l -3.45 -6.89 A 2 2 0 0 0 16.76 4 H 7.24 a 2 2 0 0 0 -1.79 1.11 z M 6 16 L 6.01 16 M 10 16 L 10.01 16",
        ["game"] = "M 6 11 L 10 11 M 8 9 L 8 13 M 15 12 L 15.01 12 M 18 10 L 18.01 10 M 17.32 5 H 6.68 a 4 4 0 0 0 -3.978 3.59 c -.006 .052 -.01 .101 -.017 .152 C 2.604 9.416 2 14.456 2 16 a 3 3 0 0 0 3 3 c 1 0 1.5 -.5 2 -1 l 1.414 -1.414 A 2 2 0 0 1 9.828 16 h 4.344 a 2 2 0 0 1 1.414 .586 L 17 18 c .5 .5 1 1 2 1 a 3 3 0 0 0 3 -3 c 0 -1.545 -.604 -6.584 -.685 -7.258 -.007 -.05 -.011 -.1 -.017 -.151 A 4 4 0 0 0 17.32 5 z",
        ["health"] = "M 22 12 h -2.48 a 2 2 0 0 0 -1.93 1.46 l -2.35 8.36 a .25 .25 0 0 1 -.48 0 L 9.24 2.18 a .25 .25 0 0 0 -.48 0 l -2.35 8.36 A 2 2 0 0 1 4.49 12 H 2",
        ["repair"] = "M 14.7 6.3 a 1 1 0 0 0 0 1.4 l 1.6 1.6 a 1 1 0 0 0 1.4 0 l 3.77 -3.77 a 6 6 0 0 1 -7.94 7.94 l -6.91 6.91 a 2.12 2.12 0 0 1 -3 -3 l 6.91 -6.91 a 6 6 0 0 1 7.94 -7.94 l -3.76 3.76 z",
        ["history"] = "M 3 12 a 9 9 0 1 0 9 -9 9.75 9.75 0 0 0 -6.74 2.74 L 3 8 M 3 3 v 5 h 5 M 12 7 v 5 l 4 2",
        ["settings"] = "M 12.22 2 h -.44 a 2 2 0 0 0 -2 2 v .18 a 2 2 0 0 1 -1 1.73 l -.43 .25 a 2 2 0 0 1 -2 0 l -.15 -.08 a 2 2 0 0 0 -2.73 .73 l -.22 .38 a 2 2 0 0 0 .73 2.73 l .15 .1 a 2 2 0 0 1 1 1.72 v .51 a 2 2 0 0 1 -1 1.74 l -.15 .09 a 2 2 0 0 0 -.73 2.73 l .22 .38 a 2 2 0 0 0 2.73 .73 l .15 -.08 a 2 2 0 0 1 2 0 l .43 .25 a 2 2 0 0 1 1 1.73 V 20 a 2 2 0 0 0 2 2 h .44 a 2 2 0 0 0 2 -2 v -.18 a 2 2 0 0 1 1 -1.73 l .43 -.25 a 2 2 0 0 1 2 0 l .15 .08 a 2 2 0 0 0 2.73 -.73 l .22 -.39 a 2 2 0 0 0 -.73 -2.73 l -.15 -.08 a 2 2 0 0 1 -1 -1.74 v -.5 a 2 2 0 0 1 1 -1.74 l .15 -.09 a 2 2 0 0 0 .73 -2.73 l -.22 -.38 a 2 2 0 0 0 -2.73 -.73 l -.15 .08 a 2 2 0 0 1 -2 0 l -.43 -.25 a 2 2 0 0 1 -1 -1.73 V 4 a 2 2 0 0 0 -2 -2 z M 9 12 A 3 3 0 1 0 15 12 A 3 3 0 1 0 9 12 Z",
        ["cpu"] = "M 6 4 H 18 A 2 2 0 0 1 20 6 V 18 A 2 2 0 0 1 18 20 H 6 A 2 2 0 0 1 4 18 V 6 A 2 2 0 0 1 6 4 Z M 10 9 H 14 A 1 1 0 0 1 15 10 V 14 A 1 1 0 0 1 14 15 H 10 A 1 1 0 0 1 9 14 V 10 A 1 1 0 0 1 10 9 Z M 15 2 v 2 M 15 20 v 2 M 2 15 h 2 M 2 9 h 2 M 20 15 h 2 M 20 9 h 2 M 9 2 v 2 M 9 20 v 2",
        ["clock"] = "M 2 12 A 10 10 0 1 0 22 12 A 10 10 0 1 0 2 12 Z M 12 6 L 12 12 L 16 14",
        ["update"] = "M 3 12 a 9 9 0 0 1 9 -9 9.75 9.75 0 0 1 6.74 2.74 L 21 8 M 21 3 v 5 h -5 M 21 12 a 9 9 0 0 1 -9 9 9.75 9.75 0 0 1 -6.74 -2.74 L 3 16 M 8 16 H 3 v 5",
        ["startup"] = "M 12 2 v 10 M 18.4 6.6 a 9 9 0 1 1 -12.77 .04",
        ["network"] = "M 12 20 h .01 M 2 8.82 a 15 15 0 0 1 20 0 M 5 12.859 a 10 10 0 0 1 14 0 M 8.5 16.429 a 5 5 0 0 1 7 0",
        ["shield"] = "M 20 13 c 0 5 -3.5 7.5 -7.66 8.95 a 1 1 0 0 1 -.67 -.01 C 7.5 20.5 4 18 4 13 V 6 a 1 1 0 0 1 1 -1 c 2 0 4.5 -1.2 6.24 -2.72 a 1.17 1.17 0 0 1 1.52 0 C 14.51 3.81 17 5 19 5 a 1 1 0 0 1 1 1 z M 9 12 l 2 2 4 -4",
        ["boost"] = "M 4 14 a 1 1 0 0 1 -.78 -1.63 l 9.9 -10.2 a .5 .5 0 0 1 .86 .46 l -1.92 6.02 A 1 1 0 0 0 13 10 h 7 a 1 1 0 0 1 .78 1.63 l -9.9 10.2 a .5 .5 0 0 1 -.86 -.46 l 1.92 -6.02 A 1 1 0 0 0 11 14 z",
        ["check"] = "M 20 6 9 17 l -5 -5",
        ["minus"] = "M 5 12 h 14",
        ["warn"] = "M 21.73 18 l -8 -14 a 2 2 0 0 0 -3.48 0 l -8 14 A 2 2 0 0 0 4 21 h 16 a 2 2 0 0 0 1.73 -3 M 12 9 v 4 M 12 17 h .01",
        ["download"] = "M 21 15 v 4 a 2 2 0 0 1 -2 2 H 5 a 2 2 0 0 1 -2 -2 v -4 M 7 10 L 12 15 L 17 10 M 12 15 L 12 3",
        ["next"] = "M 9 18 l 6 -6 -6 -6",
        ["stop"] = "M 5 3 H 19 A 2 2 0 0 1 21 5 V 19 A 2 2 0 0 1 19 21 H 5 A 2 2 0 0 1 3 19 V 5 A 2 2 0 0 1 5 3 Z",
        ["trash"] = "M 3 6 h 18 M 19 6 v 14 c 0 1 -1 2 -2 2 H 7 c -1 0 -2 -1 -2 -2 V 6 M 8 6 V 4 c 0 -1 1 -2 2 -2 h 4 c 1 0 2 1 2 2 v 2 M 10 11 L 10 17 M 14 11 L 14 17",
        ["lock"] = "M 5 11 H 19 A 2 2 0 0 1 21 13 V 20 A 2 2 0 0 1 19 22 H 5 A 2 2 0 0 1 3 20 V 13 A 2 2 0 0 1 5 11 Z M 7 11 V 7 a 5 5 0 0 1 10 0 v 4",
    };
    static readonly Dictionary<string, Geometry> Cache = new();

    public static Geometry Get(string name)
    {
        if (Cache.TryGetValue(name, out var g)) return g;
        g = Data.TryGetValue(name, out var d) ? Geometry.Parse(d) : Geometry.Empty;
        g.Freeze();
        return Cache[name] = g;
    }
}

/// <summary>Draws one icon as crisp strokes. Colour follows the theme through a resource key.</summary>
public sealed class Glyph : FrameworkElement
{
    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(Glyph),
        new FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender));

    public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    readonly Geometry shape;
    readonly double size, weight;

    public Glyph(string name, double size, string brush = "TextBrush", double weight = 1.75)
        : this(Icons.Get(name), size, brush, weight) { }

    public Glyph(Geometry shape, double size, string brush, double weight)
    {
        this.shape = shape; this.size = size; this.weight = weight;
        VerticalAlignment = VerticalAlignment.Center;
        IsHitTestVisible = false;
        SetResourceReference(StrokeProperty, brush);
    }

    public void SetBrush(string key) => SetResourceReference(StrokeProperty, key);

    protected override Size MeasureOverride(Size available) => new(size, size);

    protected override void OnRender(DrawingContext dc)
    {
        double k = size / 24;
        dc.PushTransform(new TranslateTransform(0, Math.Max(0, (ActualHeight - size) / 2)));
        dc.PushTransform(new ScaleTransform(k, k));
        dc.DrawGeometry(null, new Pen(Stroke, weight)
        { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, shape);
        dc.Pop();
        dc.Pop();
    }
}
