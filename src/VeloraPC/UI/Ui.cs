using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using VeloraPC.Core;

namespace VeloraPC.UI;

public enum ToastKind { Info, Success, Warning, Error }

public interface IShell
{
    void Navigate(string key);
    void StartBoost();
    void Toast(string message, ToastKind kind = ToastKind.Info);
    Task<bool> Confirm(string title, string message, string yes = "Continue", string no = "Cancel");
    /// <summary>Shows a dialog with several buttons (last one is the primary action). Returns the clicked index.</summary>
    Task<int> Choose(string title, string message, string[] options);
    Task Info(string title, string message, string ok = "OK");
    Task<bool> EnsureAdminAsync(string reason);
    void RefreshTheme();
}

public static class ThemeService
{
    public static bool IsDark { get; private set; } = true;

    static bool SystemPrefersDark()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return !(k?.GetValue("AppsUseLightTheme") is int v && v == 1);
        }
        catch { return true; }
    }

    public static void Apply(string mode)
    {
        bool dark = mode == "Dark" || (mode != "Light" && SystemPrefersDark());
        IsDark = dark;
        var dict = new ResourceDictionary
        {
            Source = new Uri($"/VeloraPC;component/Themes/{(dark ? "Dark" : "Light")}.xaml", UriKind.Relative)
        };
        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count > 0) merged[0] = dict; else merged.Insert(0, dict);
    }
}

/// <summary>Small design-system toolkit: every screen is built from these so the app stays consistent.</summary>
public static class Ui
{
    public static readonly FontFamily BodyFont = new("Segoe UI Variable Text, Segoe UI");
    public static readonly FontFamily Display = new("Segoe UI Variable Display, Segoe UI");

    public static Brush Res(string key) => (Brush)Application.Current.FindResource(key);

    public static TextBlock Text(string text, double size = 14, bool bold = false,
        string brush = "TextBrush", FontFamily? font = null)
    {
        var t = new TextBlock
        {
            Text = text, FontSize = size, FontFamily = font ?? BodyFont,
            TextWrapping = TextWrapping.Wrap,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
        };
        if (size < 16) t.LineHeight = Math.Round(size * 1.45);   // comfortable wrapping for body text
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        return t;
    }

    public static void Fg(TextBlock t, string brush) => t.SetResourceReference(TextBlock.ForegroundProperty, brush);

    public static Glyph Icon(string name, double size, string brush = "MutedBrush") => new(name, size, brush);

    /// <summary>False when the user turned animations off in Windows (Settings > Accessibility > Visual effects).</summary>
    public static bool Motion => SystemParameters.ClientAreaAnimation;

    static readonly Geometry MarkShape = Freeze("M 4.5 8 L 10.5 19 L 19.5 4");
    static Geometry Freeze(string d) { var g = Geometry.Parse(d); g.Freeze(); return g; }

    /// <summary>The Velora mark: a V that is also a gauge needle and a tick.</summary>
    public static Border Mark(double size)
    {
        var b = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * 0.26) };
        b.SetResourceReference(Border.BackgroundProperty, "PrimaryBrush");
        b.Child = new Glyph(MarkShape, size * 0.62, "OnPrimaryBrush", 3.4) { HorizontalAlignment = HorizontalAlignment.Center };
        return b;
    }

    public static Border Card(UIElement child, double pad = 20, double radius = 14,
        string bg = "CardBrush", string border = "BorderBrush")
    {
        var b = new Border
        {
            Child = child, Padding = new Thickness(pad), CornerRadius = new CornerRadius(radius),
            BorderThickness = new Thickness(1)
        };
        b.SetResourceReference(Border.BackgroundProperty, bg);
        b.SetResourceReference(Border.BorderBrushProperty, border);
        return b;
    }

    public static Button Btn(string text, Action onClick, string style = "PrimaryButton", double width = double.NaN)
    {
        var b = new Button { Content = text, Width = width };
        b.SetResourceReference(FrameworkElement.StyleProperty, style);
        b.Click += (_, _) => onClick();
        return b;
    }

    public static Border Pill(string text, string brushKey)
    {
        var t = Text(text, 11, true, brushKey);
        t.TextWrapping = TextWrapping.NoWrap;
        var b = new Border
        {
            Child = t, Padding = new Thickness(10, 3, 10, 3),
            CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Center
        };
        b.SetResourceReference(Border.BorderBrushProperty, brushKey);
        return b;
    }

    public static ProgressBar Bar(double max = 100)
    {
        var p = new ProgressBar { Minimum = 0, Maximum = max, Height = 6 };
        p.SetResourceReference(FrameworkElement.StyleProperty, "FlatProgress");
        return p;
    }

    public static void SmoothTo(ProgressBar p, double value, double ms = 350)
    {
        p.BeginAnimation(ProgressBar.ValueProperty, new DoubleAnimation(value, TimeSpan.FromMilliseconds(ms))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        });
    }

    public static FrameworkElement Gap(double h) => new Border { Height = h };

    public static TextBox LogBox(string text)
    {
        var tb = new TextBox
        {
            Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0),
            Background = Brushes.Transparent, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 12,
            MaxHeight = 260, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        tb.SetResourceReference(Control.ForegroundProperty, "MutedBrush");
        return tb;
    }

    /// <summary>Smooth deceleration used across the app (feels like macOS / iOS motion).</summary>
    public static readonly IEasingFunction Ease = new ExponentialEase { Exponent = 5, EasingMode = EasingMode.EaseOut };

    static TranslateTransform TranslateOf(UIElement e)
    {
        if (e.RenderTransform is TranslateTransform t && !t.IsFrozen) return t;
        var n = new TranslateTransform();
        e.RenderTransform = n;
        return n;
    }

    public static void FadeIn(UIElement e, double ms = 260, double dy = 8, double delayMs = 0)
    {
        if (!Motion) { e.Opacity = 1; return; }
        e.Opacity = 0;
        var tt = TranslateOf(e);
        var begin = TimeSpan.FromMilliseconds(delayMs);
        e.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms)) { BeginTime = begin, EasingFunction = Ease });
        tt.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(dy, 0, TimeSpan.FromMilliseconds(ms + 160)) { BeginTime = begin, EasingFunction = Ease });
    }

    /// <summary>Honest indeterminate indicator for work whose length is unknown (never shows a fake percentage).</summary>
    public static FrameworkElement Spinner(double size = 28)
    {
        var c = new CircularProgress
        {
            Width = size, Height = size, Thickness = Math.Max(2.5, size / 9), Value = 0.28,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };
        var rt = new RotateTransform();
        c.RenderTransform = rt;
        rt.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = RepeatBehavior.Forever });
        return c;
    }

    public static Border ErrorPanel(string message, Action retry)
    {
        var sp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
        var icon = Icon("warn", 34, "WarnBrush"); icon.HorizontalAlignment = HorizontalAlignment.Center;
        sp.Children.Add(icon);
        var h = Text("We couldn't complete this operation.", 18, true, "TextBrush", Display);
        h.TextAlignment = TextAlignment.Center; h.Margin = new Thickness(0, 12, 0, 6);
        sp.Children.Add(h);
        var m = Text(message, 14, false, "MutedBrush"); m.TextAlignment = TextAlignment.Center; m.MaxWidth = 420;
        sp.Children.Add(m);
        var b = Btn("Try again", retry, "PrimaryButton", 150);
        b.Margin = new Thickness(0, 18, 0, 0);
        sp.Children.Add(b);
        return Card(sp, 32);
    }

    public static Grid Row(UIElement left, UIElement right)
    {
        var g = new Grid();
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(right, 1);
        g.Children.Add(left); g.Children.Add(right);
        return g;
    }
}

/// <summary>Circular progress ring (determinate) — also used rotating as a spinner.</summary>
public sealed class CircularProgress : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(CircularProgress),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get; set; } = 12;

    protected override void OnRender(DrawingContext dc)
    {
        double size = Math.Min(ActualWidth, ActualHeight);
        if (size <= Thickness) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        double r = size / 2 - Thickness / 2;

        var track = TryFindResource("TrackBrush") as Brush ?? Brushes.Gray;
        var accent = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        dc.DrawEllipse(null, new Pen(track, Thickness), c, r, r);

        double v = Math.Clamp(Value, 0, 1);
        if (v <= 0.001) return;
        var pen = new Pen(accent, Thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (v >= 0.999) { dc.DrawEllipse(null, pen, c, r, r); return; }

        double ang = v * 2 * Math.PI;
        var start = new Point(c.X, c.Y - r);
        var end = new Point(c.X + r * Math.Sin(ang), c.Y - r * Math.Cos(ang));
        var fig = new PathFigure { StartPoint = start, IsClosed = false };
        fig.Segments.Add(new ArcSegment(end, new Size(r, r), 0, ang > Math.PI, SweepDirection.Clockwise, true));
        var geo = new PathGeometry();
        geo.Figures.Add(fig);
        dc.DrawGeometry(null, pen, geo);
    }
}

/// <summary>
/// Velora's signature: a speedometer made of ticks. The lit part is always a real, measured value.
/// </summary>
public sealed class Dial : FrameworkElement
{
    const int Ticks = 61;
    const double Sweep = 270;

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(Dial),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

    public void To(double value, double ms = 600)
    {
        value = Math.Clamp(value, 0, 1);
        if (!Ui.Motion) { BeginAnimation(ValueProperty, null); Value = value; return; }
        BeginAnimation(ValueProperty, new DoubleAnimation(value, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ui.Ease });
    }

    protected override void OnRender(DrawingContext dc)
    {
        double r = Math.Min(ActualWidth, ActualHeight) / 2 - 2;
        if (r <= 10) return;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        var off = TryFindResource("TrackBrush") as Brush ?? Brushes.Gray;
        var on = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var tip = TryFindResource("TextBrush") as Brush ?? Brushes.White;
        double w = Math.Max(2, r / 42);
        double pos = Math.Clamp(Value, 0, 1) * (Ticks - 1);
        int head = (int)Math.Round(pos);

        for (int i = 0; i < Ticks; i++)
        {
            double a = (-Sweep / 2 + Sweep * i / (Ticks - 1)) * Math.PI / 180;
            bool major = i % 10 == 0, isHead = i == head;
            double inner = r * (isHead ? 0.80 : major ? 0.85 : 0.89);
            var dir = new Vector(Math.Sin(a), -Math.Cos(a));
            var pen = new Pen(isHead ? tip : i < head ? on : off, isHead ? w * 1.5 : w)
            { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawLine(pen, c + dir * inner, c + dir * r);
        }
    }
}

/// <summary>Live line of the last minute of readings (0-100). Draws only values that were really measured.</summary>
public sealed class Sparkline : FrameworkElement
{
    const int Max = 60;
    static readonly List<double> Empty = new();
    readonly List<double> data;

    public Sparkline(List<double>? shared = null) { data = shared ?? new List<double>(Empty); }

    public void Push(double v)
    {
        data.Add(Math.Clamp(v, 0, 100));
        if (data.Count > Max) data.RemoveAt(0);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        var line = TryFindResource("AccentBrush") as Brush ?? Brushes.DodgerBlue;
        var soft = TryFindResource("AccentSoftBrush") as Brush ?? Brushes.Transparent;
        var grid = TryFindResource("TrackBrush") as Brush ?? Brushes.Gray;
        dc.DrawLine(new Pen(grid, 1), new Point(0, h - 0.5), new Point(w, h - 0.5));
        if (data.Count < 2) return;

        Point At(int i) => new(w - (data.Count - 1 - i) * w / (Max - 1), h - 2 - data[i] / 100 * (h - 6));
        var g = new StreamGeometry();
        using (var s = g.Open())
        {
            s.BeginFigure(At(0), false, false);
            for (int i = 1; i < data.Count; i++) s.LineTo(At(i), true, true);
        }
        var area = new StreamGeometry();
        using (var s = area.Open())
        {
            s.BeginFigure(new Point(At(0).X, h), true, true);
            for (int i = 0; i < data.Count; i++) s.LineTo(At(i), false, false);
            s.LineTo(new Point(w, h), false, false);
        }
        dc.DrawGeometry(soft, null, area);
        dc.DrawGeometry(null, new Pen(line, 1.75) { LineJoin = PenLineJoin.Round, EndLineCap = PenLineCap.Round }, g);
    }
}

/// <summary>Base for every screen: consistent header, scrolling, spacing and lifecycle hooks.</summary>
public abstract class PageView : UserControl
{
    protected readonly StackPanel Body = new();

    protected PageView(string? title, string? subtitle)
    {
        var root = new StackPanel { Margin = new Thickness(40, 34, 40, 40), MaxWidth = 960 };
        if (!string.IsNullOrEmpty(title))
        {
            root.Children.Add(Ui.Text(title, 28, true, "TextBrush", Ui.Display));
            if (!string.IsNullOrEmpty(subtitle))
            {
                var s = Ui.Text(subtitle, 14.5, false, "MutedBrush");
                s.Margin = new Thickness(0, 4, 0, 0);
                root.Children.Add(s);
            }
            Body.Margin = new Thickness(0, 24, 0, 0);
        }
        root.Children.Add(Body);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Content = root
        };
    }

    public virtual void OnShown() { }
    public virtual void OnHidden() { }
}


/// <summary>Progress bar with the current task on the left and a live 0-100% readout on the right.</summary>
public sealed class ProgressRow : StackPanel
{
    readonly TextBlock task = Ui.Text("", 13, false, "MutedBrush");
    readonly TextBlock pct = Ui.Text("0%", 13, true, "TextBrush");
    public ProgressBar Bar { get; } = Ui.Bar();

    public ProgressRow(double barHeight = 8)
    {
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        task.TextTrimming = TextTrimming.CharacterEllipsis;
        task.TextWrapping = TextWrapping.NoWrap;
        pct.TextWrapping = TextWrapping.NoWrap;
        pct.Margin = new Thickness(16, 0, 0, 0);
        Grid.SetColumn(pct, 1);
        top.Children.Add(task);
        top.Children.Add(pct);
        Children.Add(top);
        Bar.Height = barHeight;
        Bar.Margin = new Thickness(0, 8, 0, 0);
        Children.Add(Bar);
    }

    public void SetPercent(double percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        pct.Text = $"{percent:0}%";
        Ui.SmoothTo(Bar, percent, 220);
    }

    public void SetTask(string text) => task.Text = text;

    public void Set(double percent, string? taskText = null)
    {
        SetPercent(percent);
        if (taskText != null) SetTask(taskText);
    }

    public void Reset(string taskText = "")
    {
        Bar.BeginAnimation(ProgressBar.ValueProperty, null);
        Bar.Value = 0;
        pct.Text = "0%";
        task.Text = taskText;
    }
}
