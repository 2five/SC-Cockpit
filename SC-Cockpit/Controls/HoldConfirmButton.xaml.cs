using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SC_Cockpit.Controls;

public partial class HoldConfirmButton : UserControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(HoldConfirmButton),
            new PropertyMetadata("EJECT"));

    public static readonly DependencyProperty ActionNameProperty =
        DependencyProperty.Register(nameof(ActionName), typeof(string), typeof(HoldConfirmButton),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty HoldDurationMsProperty =
        DependencyProperty.Register(nameof(HoldDurationMs), typeof(int), typeof(HoldConfirmButton),
            new PropertyMetadata(1500));

    public static readonly DependencyProperty AccentBrushProperty =
        DependencyProperty.Register(nameof(AccentBrush), typeof(Brush), typeof(HoldConfirmButton),
            new PropertyMetadata(new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49))));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(HoldConfirmButton),
            new PropertyMetadata(null));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string ActionName
    {
        get => (string)GetValue(ActionNameProperty);
        set => SetValue(ActionNameProperty, value);
    }

    public int HoldDurationMs
    {
        get => (int)GetValue(HoldDurationMsProperty);
        set => SetValue(HoldDurationMsProperty, value);
    }

    public Brush AccentBrush
    {
        get => (Brush)GetValue(AccentBrushProperty);
        set => SetValue(AccentBrushProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    // Umfang in StrokeThickness-Einheiten: (Durchmesser - Strichstärke) * PI / Strichstärke
    private const double RingDiameter = 77.0;
    private const double RingStroke = 7.0;
    private const double DashCircumference = (RingDiameter - RingStroke) * Math.PI / RingStroke;

    private bool _isHolding;
    private int _holdToken;

    public HoldConfirmButton()
    {
        InitializeComponent();

        ProgressRing.StrokeDashArray = new DoubleCollection { DashCircumference, DashCircumference };
        ProgressRing.StrokeDashOffset = DashCircumference;
    }

    private void OnPointerDown(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        _isHolding = true;
        int currentToken = ++_holdToken;

        ContainerBorder.Background = new SolidColorBrush(Color.FromRgb(0x2D, 0x14, 0x16));

        double durationMs = Math.Max(300, HoldDurationMs);

        var anim = new DoubleAnimation
        {
            From = DashCircumference,
            To = 0,
            Duration = TimeSpan.FromMilliseconds(durationMs),
            FillBehavior = FillBehavior.HoldEnd
        };

        anim.Completed += (_, _) =>
        {
            // Nur auslösen, wenn dieser Druckvorgang noch aktiv ist
            if (!_isHolding || currentToken != _holdToken) return;

            _isHolding = false;

            if (Command?.CanExecute(ActionName) == true)
            {
                Command.Execute(ActionName);
            }

            ContainerBorder.Background = new SolidColorBrush(Color.FromRgb(0x4A, 0x16, 0x18));
        };

        ProgressRing.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, anim);
    }

    private void OnPointerUp(object sender, RoutedEventArgs e)
    {
        CancelHold();
    }

    private void OnPointerLeave(object sender, RoutedEventArgs e)
    {
        if (_isHolding)
            CancelHold();
    }

    private void CancelHold()
    {
        _isHolding = false;
        _holdToken++; // Entwertet den laufenden Completed-Handler sofort
        ProgressRing.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, null);
        ProgressRing.StrokeDashOffset = DashCircumference;
        ContainerBorder.Background = new SolidColorBrush(Color.FromRgb(0x1A, 0x11, 0x12));
    }
}