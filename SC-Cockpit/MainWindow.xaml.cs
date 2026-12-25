using Sc.Game.Telemetry.V1;
using SC_Cockpit.Controls;
using SC_Cockpit.Models;
using SC_Cockpit.Services;
using SC_Cockpit.ViewModels;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;

namespace SC_Cockpit;

public partial class MainWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WM_MOUSEACTIVATE = 0x0021;
    private const int MA_NOACTIVATE = 3;

    private const byte VK_8 = 0x38;
    private const byte SCAN_8 = 0x09;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

    private MainViewModel? Vm => DataContext as MainViewModel;

    private WidgetItem? _draggedWidget;
    private Border? _dropPreview;

    private bool _isFullscreen;
    private Rect _restoreBounds;

    public MainWindow()
    {
        InitializeComponent();

        var appVersion = typeof(MainWindow).Assembly.GetName().Version;
        AppVersionText.Text = appVersion is null
            ? "SC-Cockpit"
            : $"SC-Cockpit v{appVersion.ToString(3)}";

        BoardGrid.Background = Brushes.Transparent;
        BoardGrid.PreviewTouchUp += (_, _) => SendCycleMouseModeKey();

        Loaded += (_, _) =>
        {
            if (Vm is not null)
            {
                Vm.ProfileChanged += () => Dispatcher.Invoke(RebuildBoard);
            }
            RebuildBoard();
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var helper = new WindowInteropHelper(this);

        int exStyle = GetWindowLong(helper.Handle, GWL_EXSTYLE);
        SetWindowLong(helper.Handle, GWL_EXSTYLE, exStyle | WS_EX_NOACTIVATE);

        var source = HwndSource.FromHwnd(helper.Handle);
        source?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_MOUSEACTIVATE)
        {
            handled = true;
            return new IntPtr(MA_NOACTIVATE);
        }
        return IntPtr.Zero;
    }

    private void SendCycleMouseModeKey()
    {
        if (Vm is null || Vm.IsEditMode)
            return;

        // Nur ausführen, wenn SC-Cockpit lokal auf demselben PC wie Star Citizen läuft
        if (Vm.UseExternalServer && !IsLocalHost(Vm.ServerHost))
            return;

        _ = Task.Run(async () =>
        {
            await Task.Delay(30);
            for (int i = 0; i < 2; i++)
            {
                keybd_event(VK_8, SCAN_8, 0, UIntPtr.Zero);
                await Task.Delay(50);
                keybd_event(VK_8, SCAN_8, KEYEVENTF_KEYUP, UIntPtr.Zero);

                if (i == 0)
                    await Task.Delay(60); // kurze Pause zwischen den beiden Tastendrücken
            }
        });
    }

    private static bool IsLocalHost(string? host)
    {
        if (string.IsNullOrWhiteSpace(host))
            return true;

        var h = host.Trim();
        return h == "127.0.0.1"
            || h == "::1"
            || h.Equals("localhost", StringComparison.OrdinalIgnoreCase);
    }

    private void RebuildBoard()
    {
        BoardGrid.Children.Clear();
        BoardGrid.RowDefinitions.Clear();
        BoardGrid.ColumnDefinitions.Clear();

        if (Vm?.ActiveProfile is not { } profile)
            return;

        EditModeButton.Background = Vm.IsEditMode
            ? new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xEB))
            : new SolidColorBrush(Color.FromRgb(0x21, 0x26, 0x2D));
        EditModeButton.Content = Vm.IsEditMode
            ? LocalizationService.Current["Top_Done"]
            : LocalizationService.Current["Top_Edit"];

        int cols = Math.Max(1, profile.Columns);
        int rows = Math.Max(1, profile.Rows);

        for (int c = 0; c < cols; c++)
            BoardGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        for (int r = 0; r < rows; r++)
            BoardGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        foreach (var w in profile.Widgets.Where(x => x.Type == WidgetType.GroupFrame))
        {
            PlaceWidget(BuildWidgetElement(w), w, profile, isGroupFrame: true);
        }

        if (Vm.IsEditMode)
        {
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    bool isOccupied = profile.Widgets.Any(w =>
                        w.Type != WidgetType.GroupFrame &&
                        c >= w.Col && c < w.Col + w.ColSpan &&
                        r >= w.Row && r < w.Row + w.RowSpan);

                    if (isOccupied)
                        continue;

                    int targetCol = c;
                    int targetRow = r;

                    var addBtn = new Button
                    {
                        Content = "+",
                        FontSize = 22,
                        Foreground = new SolidColorBrush(Color.FromArgb(140, 0x58, 0xA6, 0xFF)),
                        Margin = new Thickness(4),
                        BorderBrush = new SolidColorBrush(Color.FromArgb(80, 0x58, 0xA6, 0xFF)),
                        BorderThickness = new Thickness(1),
                        Background = new SolidColorBrush(Color.FromArgb(20, 0x58, 0xA6, 0xFF)),
                        Cursor = System.Windows.Input.Cursors.Hand,
                        ToolTip = LocalizationService.Current.Format("Widget_AddTooltip", c + 1, r + 1)
                    };

                    addBtn.Click += (_, _) =>
                    {
                        var dialog = new AddWidgetWindow(Vm, targetCol, targetRow)
                        {
                            Owner = this
                        };

                        if (dialog.ShowDialog() == true && dialog.CreatedWidget is not null)
                        {
                            profile.Widgets.Add(dialog.CreatedWidget);
                            LayoutService.Save(Vm.Layout);
                            RebuildBoard();
                        }
                    };

                    Grid.SetColumn(addBtn, c);
                    Grid.SetRow(addBtn, r);
                    Panel.SetZIndex(addBtn, 5);
                    BoardGrid.Children.Add(addBtn);
                }
            }
        }

        foreach (var w in profile.Widgets.Where(x => x.Type != WidgetType.GroupFrame))
        {
            PlaceWidget(BuildWidgetElement(w), w, profile, isGroupFrame: false);
        }
    }

    private void PlaceWidget(FrameworkElement element, WidgetItem item, CockpitProfile profile, bool isGroupFrame)
    {
        int col = Math.Clamp(item.Col, 0, Math.Max(0, profile.Columns - 1));
        int row = Math.Clamp(item.Row, 0, Math.Max(0, profile.Rows - 1));
        int maxColSpan = isGroupFrame ? Math.Max(1, profile.Columns) : 4;
        int maxRowSpan = isGroupFrame ? Math.Max(1, profile.Rows) : 4;
        int colSpan = Math.Clamp(item.ColSpan, 1, maxColSpan);
        int rowSpan = Math.Clamp(item.RowSpan, 1, maxRowSpan);

        if (!isGroupFrame)
        {
            var parentGroup = profile.Widgets.FirstOrDefault(g =>
                g.Type == WidgetType.GroupFrame &&
                col >= g.Col && col < g.Col + g.ColSpan &&
                row >= g.Row && row < g.Row + g.RowSpan);

            if (parentGroup is not null)
            {
                double topMargin = (row == parentGroup.Row) ? 10 : 6;
                element.Margin = new Thickness(6, topMargin, 6, 6);
            }
        }

        if (Vm?.IsEditMode == true)
        {
            element.IsHitTestVisible = false;

            Grid.SetColumn(element, col);
            Grid.SetRow(element, row);
            Grid.SetColumnSpan(element, colSpan);
            Grid.SetRowSpan(element, rowSpan);
            Panel.SetZIndex(element, isGroupFrame ? 0 : 10);
            BoardGrid.Children.Add(element);

            var dragSurface = new Border
            {
                Background = Brushes.Transparent,
                Cursor = System.Windows.Input.Cursors.SizeAll,
                Margin = new Thickness(4)
            };

            dragSurface.MouseLeftButtonDown += (s, e) =>
            {
                _draggedWidget = item;
                dragSurface.CaptureMouse();
                e.Handled = true;
                ShowDropPreview(item, col, row, profile);
            };

            dragSurface.MouseMove += (s, e) =>
            {
                if (_draggedWidget != item || !dragSurface.IsMouseCaptured)
                    return;

                var pos = e.GetPosition(BoardGrid);
                var (targetCol, targetRow) = GetGridCellAt(pos, profile);
                ShowDropPreview(item, targetCol, targetRow, profile);
            };

            dragSurface.MouseLeftButtonUp += (s, e) =>
            {
                if (_draggedWidget != item)
                    return;

                dragSurface.ReleaseMouseCapture();
                e.Handled = true;

                var pos = e.GetPosition(BoardGrid);
                var (targetCol, targetRow) = GetGridCellAt(pos, profile);

                ClearDropPreview();
                _draggedWidget = null;

                if ((targetCol != item.Col || targetRow != item.Row) &&
                    CanPlaceWidget(item, targetCol, targetRow, profile))
                {
                    item.Col = targetCol;
                    item.Row = targetRow;
                    LayoutService.Save(Vm.Layout);
                    RebuildBoard();
                }
            };

            Grid.SetColumn(dragSurface, col);
            Grid.SetRow(dragSurface, row);
            Grid.SetColumnSpan(dragSurface, colSpan);
            Grid.SetRowSpan(dragSurface, rowSpan);
            Panel.SetZIndex(dragSurface, isGroupFrame ? 1 : 15);
            BoardGrid.Children.Add(dragSurface);

            var editOverlay = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 6, 6, 0)
            };

            var editBtn = new Button
            {
                Content = "✎",
                Width = 24,
                Height = 24,
                FontSize = 12,
                Margin = new Thickness(0, 0, 4, 0),
                Background = new SolidColorBrush(Color.FromRgb(0x1F, 0x6F, 0xEB)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = isGroupFrame
                    ? LocalizationService.Current.Format("Widget_EditGroupTooltip", item.Title)
                    : LocalizationService.Current["Widget_EditTooltip"]
            };
            editBtn.Click += (_, _) =>
            {
                var dialog = new AddWidgetWindow(Vm, item.Col, item.Row, item)
                {
                    Owner = this
                };

                if (dialog.ShowDialog() == true)
                {
                    LayoutService.Save(Vm.Layout);
                    RebuildBoard();
                }
            };

            var deleteBtn = new Button
            {
                Content = "✕",
                Width = 24,
                Height = 24,
                FontSize = 11,
                Background = new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = isGroupFrame
                    ? LocalizationService.Current.Format("Widget_DeleteGroupTooltip", item.Title)
                    : LocalizationService.Current["Widget_DeleteTooltip"]
            };
            deleteBtn.Click += (_, _) =>
            {
                profile.Widgets.Remove(item);
                LayoutService.Save(Vm.Layout);
                RebuildBoard();
            };

            editOverlay.Children.Add(editBtn);
            editOverlay.Children.Add(deleteBtn);

            Grid.SetColumn(editOverlay, col);
            Grid.SetRow(editOverlay, row);
            Grid.SetColumnSpan(editOverlay, colSpan);
            Grid.SetRowSpan(editOverlay, rowSpan);
            Panel.SetZIndex(editOverlay, 20);
            BoardGrid.Children.Add(editOverlay);
        }
        else
        {
            Grid.SetColumn(element, col);
            Grid.SetRow(element, row);
            Grid.SetColumnSpan(element, colSpan);
            Grid.SetRowSpan(element, rowSpan);
            Panel.SetZIndex(element, isGroupFrame ? 0 : 10);
            BoardGrid.Children.Add(element);
        }

        if (isGroupFrame && !string.IsNullOrWhiteSpace(item.Title))
        {
            var titleBadge = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(0x0D, 0x11, 0x17)),
                Padding = new Thickness(6, 0, 6, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(14, -5, 0, 0),
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = item.Title.ToUpperInvariant(),
                    Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                    FontSize = 10,
                    FontWeight = FontWeights.Bold
                }
            };

            Grid.SetColumn(titleBadge, col);
            Grid.SetRow(titleBadge, row);
            Grid.SetColumnSpan(titleBadge, colSpan);
            Grid.SetRowSpan(titleBadge, rowSpan);
            Panel.SetZIndex(titleBadge, 12);
            BoardGrid.Children.Add(titleBadge);
        }
    }

    private FrameworkElement BuildWidgetElement(WidgetItem item)
    {
        var accent = ParseBrush(item.AccentColor);

        return item.Type switch
        {
            WidgetType.GroupFrame => new Border
            {
                Margin = new Thickness(2),
                CornerRadius = new CornerRadius(12),
                BorderBrush = accent,
                BorderThickness = new Thickness(1.5),
                Background = new SolidColorBrush(Color.FromArgb(40, 0x16, 0x1B, 0x22)),
                IsHitTestVisible = Vm?.IsEditMode != true
            },

            WidgetType.ActionButton => CreateActionButton(item, accent, isToggle: false),
            WidgetType.ActionToggle => CreateActionButton(item, accent, isToggle: true),
            WidgetType.StatusIndicator => CreateStatusIndicator(item, accent),

            WidgetType.HoldConfirmButton => CreateHoldConfirmButton(item, accent),

            WidgetType.HealthGauge => CreateBoundGauge(nameof(MainViewModel.HealthPercent), nameof(MainViewModel.HealthPercentText), accent, "✚"),
            WidgetType.OxygenGauge => CreateBoundGauge(nameof(MainViewModel.OxygenPercent), nameof(MainViewModel.OxygenPercentText), accent, "O₂"),
            WidgetType.HungerGauge => CreateBoundGauge(nameof(MainViewModel.HungerPercent), nameof(MainViewModel.HungerPercentText), accent, "🍗"),
            WidgetType.ThirstGauge => CreateBoundGauge(nameof(MainViewModel.ThirstPercent), nameof(MainViewModel.ThirstPercentText), accent, "💧"),
            WidgetType.IntoxGauge => CreateBoundGauge(nameof(MainViewModel.IntoxPercent), nameof(MainViewModel.IntoxPercentText), accent, "MED"),
            WidgetType.ShieldsGauge => CreateBoundGauge(nameof(MainViewModel.ShieldPercent), nameof(MainViewModel.ShieldPercentText), accent, "SHD"),
            WidgetType.HullGauge => CreateBoundGauge(nameof(MainViewModel.HullPercent), nameof(MainViewModel.HullPercentText), accent, "HULL"),

            WidgetType.BodyTempTile => CreateSimpleTile("TEMP", nameof(MainViewModel.BodyTempText)),
            WidgetType.HeartRateTile => CreateSimpleTile("PULS", nameof(MainViewModel.HeartRateText)),
            WidgetType.SpeedReadout => CreateSimpleTile(item.Title.ToUpperInvariant(), nameof(MainViewModel.SpeedText), fontSize: 28),
            WidgetType.InfoReadout => CreateInfoReadout(item, accent),

            WidgetType.FuelReadout => CreateFuelReadout(item.Title),
            WidgetType.AnnunciatorPanel => CreateAnnunciatorPanel(),

            _ => CreateSimpleTile(item.Title, nameof(MainViewModel.GameState))
        };
    }

    private HoldConfirmButton CreateHoldConfirmButton(WidgetItem item, Brush accent)
    {
        return new HoldConfirmButton
        {
            Title = item.Title,
            ActionName = item.ActionName ?? string.Empty,
            HoldDurationMs = item.HoldDurationMs,
            AccentBrush = accent,
            Command = Vm?.TriggerActionCommand,
            Margin = new Thickness(6)
        };
    }

    private Border CreateInfoReadout(WidgetItem item, Brush accent)
    {
        var valueBlock = new TextBlock
        {
            Text = "-",
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 26,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        if (!string.IsNullOrEmpty(item.TelemetryKey) &&
            TelemetryInfoCatalog.Find(item.TelemetryKey) is not null &&
            Vm is not null)
        {
            valueBlock.SetBinding(TextBlock.TextProperty, new Binding($"InfoValues[{item.TelemetryKey}]") { Source = Vm });
        }

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x16, 0x1B, 0x22)),
            BorderBrush = accent,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(6),
            Padding = new Thickness(8),
            IsHitTestVisible = false,
            Child = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = item.Title.ToUpperInvariant(),
                            Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                            FontSize = 11,
                            FontWeight = FontWeights.Bold,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, 4)
                        },
                        valueBlock
                    }
                }
            }
        };
    }

    private Border CreateStatusIndicator(WidgetItem item, Brush accent)
    {
        string? bindingPath = !string.IsNullOrEmpty(item.TelemetryKey) &&
                              TelemetryToggleCatalog.Find(item.TelemetryKey) is not null
            ? $"ToggleStates[{item.TelemetryKey}]"
            : null;

        Color accentColor = accent is SolidColorBrush scb
            ? scb.Color
            : Color.FromRgb(0x58, 0xA6, 0xFF);

        var innerGlow = new Border
        {
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(6),
            BorderBrush = new SolidColorBrush(Color.FromArgb(140, accentColor.R, accentColor.G, accentColor.B)),
            Effect = new System.Windows.Media.Effects.BlurEffect { Radius = 14 },
            IsHitTestVisible = false
        };

        var titleBlock = new TextBlock
        {
            Text = item.Title.ToUpperInvariant(),
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            FontWeight = FontWeights.Bold,
            FontSize = 14,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(10)
        };

        var rootGrid = new Grid();
        rootGrid.Children.Add(innerGlow);
        rootGrid.Children.Add(titleBlock);

        var border = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1.5),
            Margin = new Thickness(6),
            Padding = new Thickness(0),
            ClipToBounds = true,
            IsHitTestVisible = false,
            Child = rootGrid
        };

        var borderStyle = new Style(typeof(Border));
        borderStyle.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x16, 0x1B, 0x22))));
        borderStyle.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x26, 0x34, 0x45))));

        var glowStyle = new Style(typeof(Border));
        glowStyle.Setters.Add(new Setter(UIElement.OpacityProperty, 0.0));

        var titleStyle = new Style(typeof(TextBlock));
        titleStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x48, 0x52, 0x5C))));

        if (bindingPath is not null && Vm is not null)
        {
            var b = new Binding(bindingPath) { Source = Vm };

            var borderOn = new DataTrigger { Binding = b, Value = true };
            borderOn.Setters.Add(new Setter(Border.BorderBrushProperty, accent));
            borderOn.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x1A, 0x22, 0x2C))));
            borderStyle.Triggers.Add(borderOn);

            var glowOn = new DataTrigger { Binding = b, Value = true };
            glowOn.Setters.Add(new Setter(UIElement.OpacityProperty, 1.0));
            glowStyle.Triggers.Add(glowOn);

            var titleOn = new DataTrigger { Binding = b, Value = true };
            titleOn.Setters.Add(new Setter(TextBlock.ForegroundProperty, Brushes.White));
            titleStyle.Triggers.Add(titleOn);
        }

        border.Style = borderStyle;
        innerGlow.Style = glowStyle;
        titleBlock.Style = titleStyle;

        return border;
    }

    private Border CreateFuelReadout(string title)
    {
        var hydText = new TextBlock
        {
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        hydText.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainViewModel.HydroFuelText)));

        var hydBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Height = 8,
            Foreground = new SolidColorBrush(Color.FromRgb(0x58, 0xA6, 0xFF)),
            Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
            BorderThickness = new Thickness(0),
            Margin = new Thickness(0, 3, 0, 10)
        };
        hydBar.SetBinding(ProgressBar.ValueProperty, new Binding(nameof(MainViewModel.HydroFuelPercent)));

        var qtText = new TextBlock
        {
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 13,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        qtText.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainViewModel.QuantumFuelText)));

        var qtBar = new ProgressBar
        {
            Minimum = 0,
            Maximum = 100,
            Height = 8,
            Foreground = new SolidColorBrush(Color.FromRgb(0x23, 0x86, 0x36)),
            Background = new SolidColorBrush(Color.FromRgb(0x1C, 0x21, 0x28)),
            BorderThickness = new Thickness(0),
            Margin = new Thickness(0, 3, 0, 0)
        };
        qtBar.SetBinding(ProgressBar.ValueProperty, new Binding(nameof(MainViewModel.QuantumFuelPercent)));

        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = string.IsNullOrWhiteSpace(title) ? "FUEL" : title.ToUpperInvariant(),
            Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 6)
        });

        var hydHeader = new DockPanel();
        hydHeader.Children.Add(new TextBlock { Text = "HYD", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)) });
        DockPanel.SetDock(hydText, Dock.Right);
        hydHeader.Children.Add(hydText);
        stack.Children.Add(hydHeader);
        stack.Children.Add(hydBar);

        var qtHeader = new DockPanel();
        qtHeader.Children.Add(new TextBlock { Text = "QT", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)) });
        DockPanel.SetDock(qtText, Dock.Right);
        qtHeader.Children.Add(qtText);
        stack.Children.Add(qtHeader);
        stack.Children.Add(qtBar);

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x12, 0x17, 0x1D)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x26, 0x34, 0x45)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(6),
            Padding = new Thickness(10, 8, 10, 8),
            Child = stack
        };
    }

    private Border CreateAnnunciatorPanel()
    {
        var grid = new UniformGrid { Columns = 5, Rows = 2 };

        grid.Children.Add(CreateAnnunciatorLamp("PWR", nameof(MainViewModel.AnnPwr)));
        grid.Children.Add(CreateAnnunciatorLamp("WPN", nameof(MainViewModel.AnnWpn)));
        grid.Children.Add(CreateAnnunciatorLamp("THR", nameof(MainViewModel.AnnThr)));
        grid.Children.Add(CreateAnnunciatorLamp("SHLD", nameof(MainViewModel.AnnShld)));
        grid.Children.Add(CreateAnnunciatorLamp("COOL", nameof(MainViewModel.AnnCool)));

        grid.Children.Add(CreateAnnunciatorLamp("QDRV", nameof(MainViewModel.AnnQdrv)));
        grid.Children.Add(CreateAnnunciatorLamp("RADR", nameof(MainViewModel.AnnRadr)));
        grid.Children.Add(CreateAnnunciatorLamp("PROX", nameof(MainViewModel.AnnProx)));
        grid.Children.Add(CreateAnnunciatorLamp("HIT", nameof(MainViewModel.AnnHit)));
        grid.Children.Add(CreateAnnunciatorLamp("MISL", nameof(MainViewModel.AnnMisl)));

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x12, 0x17, 0x1D)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x26, 0x34, 0x45)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(6),
            Padding = new Thickness(6),
            Child = grid
        };
    }

    private Border CreateAnnunciatorLamp(string label, string stateProp)
    {
        var innerGrid = new Grid();
        innerGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.35, GridUnitType.Star) });
        innerGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.30, GridUnitType.Star) });
        innerGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.35, GridUnitType.Star) });

        var labelBox = new Viewbox
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = label,
                FontSize = 20,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        Grid.SetRow(labelBox, 1);
        innerGrid.Children.Add(labelBox);

        var border = new Border
        {
            CornerRadius = new CornerRadius(6),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(3),
            Padding = new Thickness(6, 0, 6, 0),
            Child = innerGrid
        };

        var style = new Style(typeof(Border));
        style.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x18, 0x1E, 0x26))));
        style.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x3D))));
        style.Setters.Add(new Setter(TextElement.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x6E, 0x76, 0x81))));

        void AddTrigger(VehicleAnnunciator.Types.AnnunciatorState state, Color bg, Color borderCol, Color fg)
        {
            var t = new DataTrigger
            {
                Binding = new Binding(stateProp) { Source = Vm },
                Value = state
            };
            t.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(bg)));
            t.Setters.Add(new Setter(Border.BorderBrushProperty, new SolidColorBrush(borderCol)));
            t.Setters.Add(new Setter(TextElement.ForegroundProperty, new SolidColorBrush(fg)));
            style.Triggers.Add(t);
        }

        AddTrigger(VehicleAnnunciator.Types.AnnunciatorState.Nominal,
            Color.FromRgb(0x14, 0x29, 0x1B), Color.FromRgb(0x23, 0x86, 0x36), Color.FromRgb(0x3F, 0xB9, 0x50));
        AddTrigger(VehicleAnnunciator.Types.AnnunciatorState.MinorOn,
            Color.FromRgb(0x38, 0x2A, 0x0E), Color.FromRgb(0xD2, 0x99, 0x22), Color.FromRgb(0xF2, 0xCC, 0x60));
        AddTrigger(VehicleAnnunciator.Types.AnnunciatorState.MinorFlashing,
            Color.FromRgb(0x4D, 0x38, 0x10), Color.FromRgb(0xD2, 0x99, 0x22), Colors.White);
        AddTrigger(VehicleAnnunciator.Types.AnnunciatorState.MajorOn,
            Color.FromRgb(0x3D, 0x16, 0x19), Color.FromRgb(0xF8, 0x51, 0x49), Color.FromRgb(0xFF, 0x7B, 0x72));
        AddTrigger(VehicleAnnunciator.Types.AnnunciatorState.MajorFlashing,
            Color.FromRgb(0x6E, 0x1F, 0x22), Color.FromRgb(0xF8, 0x51, 0x49), Colors.White);

        border.Style = style;
        return border;
    }

    private FrameworkElement CreateActionButton(WidgetItem item, Brush accent, bool isToggle)
    {
        string? bindingPath = isToggle &&
                              !string.IsNullOrEmpty(item.TelemetryKey) &&
                              TelemetryToggleCatalog.Find(item.TelemetryKey) is not null
            ? $"ToggleStates[{item.TelemetryKey}]"
            : null;

        var titleBlock = new TextBlock
        {
            Text = item.Title,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            FontWeight = FontWeights.SemiBold,
            FontSize = 15,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var stack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        stack.Children.Add(titleBlock);

        if (bindingPath is not null && Vm is not null)
        {
            var statusText = new TextBlock
            {
                FontSize = 10,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };

            var ledBar = new Border
            {
                Height = 4,
                Width = 36,
                CornerRadius = new CornerRadius(2),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };

            stack.Children.Add(statusText);
            stack.Children.Add(ledBar);

            var textStyle = new Style(typeof(TextBlock));
            textStyle.Setters.Add(new Setter(TextBlock.TextProperty, LocalizationService.Current["Toggle_Off"]));
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(0x6E, 0x76, 0x81))));

            var textOnTrigger = new DataTrigger
            {
                Binding = new Binding(bindingPath) { Source = Vm },
                Value = true
            };
            textOnTrigger.Setters.Add(new Setter(TextBlock.TextProperty, LocalizationService.Current["Toggle_On"]));
            textOnTrigger.Setters.Add(new Setter(TextBlock.ForegroundProperty, accent));
            textStyle.Triggers.Add(textOnTrigger);
            statusText.Style = textStyle;

            var ledStyle = new Style(typeof(Border));
            ledStyle.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x2A, 0x32, 0x3D))));

            var ledOnTrigger = new DataTrigger
            {
                Binding = new Binding(bindingPath) { Source = Vm },
                Value = true
            };
            ledOnTrigger.Setters.Add(new Setter(Border.BackgroundProperty, accent));
            ledStyle.Triggers.Add(ledOnTrigger);
            ledBar.Style = ledStyle;
        }

        var btn = new Button
        {
            Content = stack,
            Margin = new Thickness(6),
            Foreground = Brushes.White,
            BorderThickness = new Thickness(1.5),
            Command = Vm?.TriggerActionCommand,
            CommandParameter = item.ActionName,
            Cursor = System.Windows.Input.Cursors.Hand
        };

        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.Name = "ButtonBorder";
        borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(12));
        borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));

        var contentFactory = new FrameworkElementFactory(typeof(ContentPresenter));
        contentFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        contentFactory.SetValue(ContentPresenter.MarginProperty, new Thickness(8));
        borderFactory.AppendChild(contentFactory);

        var template = new ControlTemplate(typeof(Button))
        {
            VisualTree = borderFactory
        };

        var pressedTrigger = new Trigger { Property = Button.IsPressedProperty, Value = true };
        pressedTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.75, "ButtonBorder"));
        template.Triggers.Add(pressedTrigger);

        var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(2.2), "ButtonBorder"));
        template.Triggers.Add(hoverTrigger);

        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x16, 0x1B, 0x22))));

        if (bindingPath is not null && Vm is not null)
        {
            style.Setters.Add(new Setter(Control.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D))));

            var onTrigger = new DataTrigger
            {
                Binding = new Binding(bindingPath) { Source = Vm },
                Value = true
            };
            onTrigger.Setters.Add(new Setter(Control.BorderBrushProperty, accent));
            onTrigger.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(0x1E, 0x26, 0x31))));
            style.Triggers.Add(onTrigger);
        }
        else
        {
            style.Setters.Add(new Setter(Control.BorderBrushProperty, accent));
        }

        btn.Style = style;
        return btn;
    }

    private RadialGauge CreateBoundGauge(string valueProp, string textProp, Brush color, string centerText)
    {
        var gauge = new RadialGauge
        {
            MaxValue = 100,
            RingColor = color,
            Margin = new Thickness(2),
            CenterContent = new TextBlock
            {
                Text = centerText,
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = centerText.Length > 2 ? 12 : 18
            }
        };

        gauge.SetBinding(RadialGauge.ValueProperty, new Binding(valueProp));
        gauge.SetBinding(RadialGauge.DisplayTextProperty, new Binding(textProp));
        return gauge;
    }

    private Border CreateSimpleTile(string label, string textProp, double fontSize = 20)
    {
        var valueBlock = new TextBlock
        {
            Foreground = Brushes.White,
            FontFamily = new FontFamily("Consolas"),
            FontSize = fontSize,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        valueBlock.SetBinding(TextBlock.TextProperty, new Binding(textProp));

        return new Border
        {
            Background = new SolidColorBrush(Color.FromRgb(0x12, 0x17, 0x1D)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(0x26, 0x34, 0x45)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(6),
            Padding = new Thickness(8),
            Child = new Viewbox
            {
                Stretch = Stretch.Uniform,
                Child = new StackPanel
                {
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Children =
                    {
                        new TextBlock
                        {
                            Text = label,
                            Foreground = new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
                            FontSize = 11,
                            FontWeight = FontWeights.Bold,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Margin = new Thickness(0, 0, 0, 4)
                        },
                        valueBlock
                    }
                }
            }
        };
    }

    private static Brush ParseBrush(string hex)
    {
        try
        {
            return (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        }
        catch
        {
            return Brushes.DeepSkyBlue;
        }
    }

    private void OpenOptions_Click(object sender, RoutedEventArgs e)
    {
        if (Vm is null) return;

        var options = new OptionsWindow(Vm)
        {
            Owner = this
        };

        if (options.ShowDialog() == true)
        {
            RebuildBoard();
        }
    }

    private (int Col, int Row) GetGridCellAt(Point position, CockpitProfile profile)
    {
        int cols = Math.Max(1, profile.Columns);
        int rows = Math.Max(1, profile.Rows);

        double cellWidth = BoardGrid.ActualWidth / cols;
        double cellHeight = BoardGrid.ActualHeight / rows;

        int col = cellWidth > 0 ? (int)(position.X / cellWidth) : 0;
        int row = cellHeight > 0 ? (int)(position.Y / cellHeight) : 0;

        col = Math.Clamp(col, 0, cols - 1);
        row = Math.Clamp(row, 0, rows - 1);
        return (col, row);
    }

    private bool CanPlaceWidget(WidgetItem item, int targetCol, int targetRow, CockpitProfile profile)
    {
        int maxColSpan = item.Type == WidgetType.GroupFrame ? Math.Max(1, profile.Columns) : 4;
        int maxRowSpan = item.Type == WidgetType.GroupFrame ? Math.Max(1, profile.Rows) : 4;
        int colSpan = Math.Clamp(item.ColSpan, 1, maxColSpan);
        int rowSpan = Math.Clamp(item.RowSpan, 1, maxRowSpan);

        if (targetCol + colSpan > profile.Columns || targetRow + rowSpan > profile.Rows)
            return false;

        if (item.Type == WidgetType.GroupFrame)
            return true;

        return !profile.Widgets.Any(w =>
            w != item &&
            w.Type != WidgetType.GroupFrame &&
            targetCol < w.Col + w.ColSpan &&
            targetCol + colSpan > w.Col &&
            targetRow < w.Row + w.RowSpan &&
            targetRow + rowSpan > w.Row);
    }

    private void ShowDropPreview(WidgetItem item, int targetCol, int targetRow, CockpitProfile profile)
    {
        bool valid = CanPlaceWidget(item, targetCol, targetRow, profile);
        int maxAllowedCols = item.Type == WidgetType.GroupFrame ? Math.Max(1, profile.Columns) : 4;
        int maxAllowedRows = item.Type == WidgetType.GroupFrame ? Math.Max(1, profile.Rows) : 4;
        int colSpan = Math.Clamp(item.ColSpan, 1, maxAllowedCols);
        int rowSpan = Math.Clamp(item.RowSpan, 1, maxAllowedRows);

        int maxColSpan = Math.Max(1, Math.Min(colSpan, profile.Columns - targetCol));
        int maxRowSpan = Math.Max(1, Math.Min(rowSpan, profile.Rows - targetRow));

        if (_dropPreview is null)
        {
            _dropPreview = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(2),
                Margin = new Thickness(4),
                IsHitTestVisible = false
            };
            Panel.SetZIndex(_dropPreview, 18);
            BoardGrid.Children.Add(_dropPreview);
        }

        _dropPreview.Background = valid
            ? new SolidColorBrush(Color.FromArgb(60, 0x58, 0xA6, 0xFF))
            : new SolidColorBrush(Color.FromArgb(70, 0xF8, 0x51, 0x49));
        _dropPreview.BorderBrush = valid
            ? new SolidColorBrush(Color.FromRgb(0x58, 0xA6, 0xFF))
            : new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49));

        Grid.SetColumn(_dropPreview, targetCol);
        Grid.SetRow(_dropPreview, targetRow);
        Grid.SetColumnSpan(_dropPreview, maxColSpan);
        Grid.SetRowSpan(_dropPreview, maxRowSpan);
    }

    private void ClearDropPreview()
    {
        if (_dropPreview is not null)
        {
            BoardGrid.Children.Remove(_dropPreview);
            _dropPreview = null;
        }
    }

    private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && _draggedWidget is null && !_isFullscreen)
        {
            DragMove();
        }
    }

    private void ToggleFullscreen_Click(object sender, RoutedEventArgs e)
    {
        ToggleFullscreen();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.F11)
        {
            ToggleFullscreen();
            e.Handled = true;
        }
    }

    private void ToggleFullscreen()
    {
        if (_isFullscreen)
        {
            _isFullscreen = false;
            Topmost = false;
            ResizeMode = ResizeMode.CanResizeWithGrip;

            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = _restoreBounds.Width;
            Height = _restoreBounds.Height;

            FullscreenButton.Content = "⛶";
            FullscreenButton.ToolTip = LocalizationService.Current["Tip_FullscreenOn"];
        }
        else
        {
            WindowState = WindowState.Normal;
            _restoreBounds = new Rect(Left, Top, Width, Height);

            var helper = new WindowInteropHelper(this);
            var hMonitor = MonitorFromWindow(helper.Handle, MONITOR_DEFAULTTONEAREST);
            var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(hMonitor, ref monitorInfo))
            {
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

                _isFullscreen = true;
                ResizeMode = ResizeMode.NoResize;
                Topmost = true;

                Left = monitorInfo.rcMonitor.Left / dpiX;
                Top = monitorInfo.rcMonitor.Top / dpiY;
                Width = (monitorInfo.rcMonitor.Right - monitorInfo.rcMonitor.Left) / dpiX;
                Height = (monitorInfo.rcMonitor.Bottom - monitorInfo.rcMonitor.Top) / dpiY;

                FullscreenButton.Content = "🗗";
                FullscreenButton.ToolTip = LocalizationService.Current["Tip_FullscreenOff"];
            }
        }
    }

    private const uint MONITOR_DEFAULTTONEAREST = 2;

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    private void Minimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}