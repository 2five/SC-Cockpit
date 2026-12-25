using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SC_Cockpit.Controls;

public partial class RadialGauge : UserControl
{
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(0.0, OnValueChanged));

    private static readonly DependencyProperty AnimatedValueProperty =
        DependencyProperty.Register(nameof(AnimatedValue), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(0.0, OnVisualChanged));

    public static readonly DependencyProperty MaxValueProperty =
        DependencyProperty.Register(nameof(MaxValue), typeof(double), typeof(RadialGauge),
            new PropertyMetadata(100.0, OnVisualChanged));

    public static readonly DependencyProperty RingColorProperty =
        DependencyProperty.Register(nameof(RingColor), typeof(Brush), typeof(RadialGauge),
            new PropertyMetadata(Brushes.DeepSkyBlue));

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(RadialGauge),
            new PropertyMetadata("0%"));

    public static readonly DependencyProperty CenterContentProperty =
        DependencyProperty.Register(nameof(CenterContent), typeof(object), typeof(RadialGauge),
            new PropertyMetadata(null));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private double AnimatedValue
    {
        get => (double)GetValue(AnimatedValueProperty);
        set => SetValue(AnimatedValueProperty, value);
    }

    public double MaxValue
    {
        get => (double)GetValue(MaxValueProperty);
        set => SetValue(MaxValueProperty, value);
    }

    public Brush RingColor
    {
        get => (Brush)GetValue(RingColorProperty);
        set => SetValue(RingColorProperty, value);
    }

    public string DisplayText
    {
        get => (string)GetValue(DisplayTextProperty);
        set => SetValue(DisplayTextProperty, value);
    }

    public object? CenterContent
    {
        get => GetValue(CenterContentProperty);
        set => SetValue(CenterContentProperty, value);
    }

    public RadialGauge()
    {
        InitializeComponent();
        Loaded += (_, _) =>
        {
            BeginAnimation(AnimatedValueProperty, null);
            AnimatedValue = Value;
            Redraw();
        };
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gauge = (RadialGauge)d;
        double target = (double)e.NewValue;

        if (!gauge.IsLoaded)
        {
            gauge.BeginAnimation(AnimatedValueProperty, null);
            gauge.AnimatedValue = target;
            return;
        }

        var animation = new DoubleAnimation
        {
            To = target,
            Duration = TimeSpan.FromMilliseconds(250),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        gauge.BeginAnimation(AnimatedValueProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((RadialGauge)d).Redraw();
    }

    private void Redraw()
    {
        const double center = 43;
        const double radius = 36;
        const double startAngle = 135;   // Unten links
        const double maxSweep = 270;     // Bis unten rechts (wie im In-Game-HUD)

        TrackPath.Data = CreateArc(center, center, radius, startAngle, maxSweep);

        double ratio = MaxValue > 0 ? Math.Clamp(AnimatedValue / MaxValue, 0, 1) : 0;
        double sweep = ratio * maxSweep;

        ValuePath.Data = sweep > 0.5
            ? CreateArc(center, center, radius, startAngle, sweep)
            : Geometry.Empty;
    }

    private static Geometry CreateArc(double cx, double cy, double r, double startDeg, double sweepDeg)
    {
        double startRad = startDeg * Math.PI / 180.0;
        double endRad = (startDeg + sweepDeg) * Math.PI / 180.0;

        Point start = new(cx + r * Math.Cos(startRad), cy + r * Math.Sin(startRad));
        Point end = new(cx + r * Math.Cos(endRad), cy + r * Math.Sin(endRad));

        var segment = new ArcSegment
        {
            Point = end,
            Size = new Size(r, r),
            IsLargeArc = sweepDeg > 180,
            SweepDirection = SweepDirection.Clockwise
        };

        var figure = new PathFigure { StartPoint = start, IsClosed = false };
        figure.Segments.Add(segment);

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}