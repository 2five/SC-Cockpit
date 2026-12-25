using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using SC_Cockpit.Models;
using SC_Cockpit.Services;
using SC_Cockpit.ViewModels;

namespace SC_Cockpit;

public partial class AddWidgetWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly int _col;
    private readonly int _row;
    private readonly WidgetItem? _existingWidget;
    private List<ActionOption> _allActions = new();

    public WidgetItem? CreatedWidget { get; private set; }

    public AddWidgetWindow(MainViewModel vm, int col, int row, WidgetItem? existingWidget = null)
    {
        InitializeComponent();
        _vm = vm;
        _col = col;
        _row = row;
        _existingWidget = existingWidget;

        TypeComboBox.ItemsSource = Enum.GetValues(typeof(WidgetType));

        // Kategorisierte Telemetry-Keys inkl. "(Kein Live-Status)"-Eintrag
        var telemetryItems = new List<TelemetryToggleDefinition>
        {
            new("", "ToggleCat_General", "Toggle_None")
        };
        telemetryItems.AddRange(TelemetryToggleCatalog.All);

        var telemetryView = CollectionViewSource.GetDefaultView(telemetryItems);
        telemetryView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(TelemetryToggleDefinition.Category)));
        TelemetryKeyComboBox.ItemsSource = telemetryView;

        // Kategorisierte Info-Keys für InfoReadout
        var infoItems = TelemetryInfoCatalog.All.ToList();
        var infoView = CollectionViewSource.GetDefaultView(infoItems);
        infoView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(TelemetryInfoDefinition.Category)));
        InfoKeyComboBox.ItemsSource = infoView;

        RefreshActionList();

        if (_existingWidget is not null)
        {
            HeaderTitle.Text = LocalizationService.Current["AddWidget_HeaderEdit"];
            SubmitButton.Content = LocalizationService.Current["AddWidget_BtnSave"];
            Title = LocalizationService.Current["AddWidget_TitleEdit"];
            TypeComboBox.SelectedItem = _existingWidget.Type;
            TitleBox.Text = _existingWidget.Title;
            UpdateSpanOptions(_existingWidget.ColSpan, _existingWidget.RowSpan);
            ColorBox.Text = _existingWidget.AccentColor;
            HoldMsBox.Text = _existingWidget.HoldDurationMs.ToString();

            if (_existingWidget.Type == WidgetType.InfoReadout)
                InfoKeyComboBox.SelectedValue = _existingWidget.TelemetryKey ?? "";
            else
                TelemetryKeyComboBox.SelectedValue = _existingWidget.TelemetryKey ?? "";

            var matching = _allActions.FirstOrDefault(a => a.ActionName == _existingWidget.ActionName);
            if (matching is not null)
                ActionComboBox.SelectedItem = matching;
            else
                ActionComboBox.Text = _existingWidget.ActionName ?? "";
        }
        else
        {
            TypeComboBox.SelectedItem = WidgetType.ActionButton;
            UpdateSpanOptions(1, 1);
            TelemetryKeyComboBox.SelectedValue = "";
            if (infoItems.Count > 0)
                InfoKeyComboBox.SelectedIndex = 0;
        }

        UpdatePanelVisibility();
    }

    private void UpdateSpanOptions(int? preferredColSpan = null, int? preferredRowSpan = null)
    {
        int currentColSpan = preferredColSpan ?? (ColSpanComboBox.SelectedItem is int cs ? cs : 1);
        int currentRowSpan = preferredRowSpan ?? (RowSpanComboBox.SelectedItem is int rs ? rs : 1);

        int maxCols = 4;
        int maxRows = 4;

        if (TypeComboBox.SelectedItem is WidgetType.GroupFrame && _vm.ActiveProfile is { } profile)
        {
            maxCols = Math.Max(1, profile.Columns - _col);
            maxRows = Math.Max(1, profile.Rows - _row);
        }

        ColSpanComboBox.ItemsSource = Enumerable.Range(1, maxCols).ToArray();
        RowSpanComboBox.ItemsSource = Enumerable.Range(1, maxRows).ToArray();

        ColSpanComboBox.SelectedItem = Math.Clamp(currentColSpan, 1, maxCols);
        RowSpanComboBox.SelectedItem = Math.Clamp(currentRowSpan, 1, maxRows);
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void RefreshActionList()
    {
        _allActions = _vm.Actions
            .Select(ActionCatalog.FromProto)
            .OrderBy(a => a.CategoryLabel)
            .ThenBy(a => a.DisplayName)
            .ToList();

        var allLabel = LocalizationService.Current["AddWidget_AllCategories"];
        var categories = new List<string> { allLabel };
        categories.AddRange(_allActions.Select(a => a.CategoryLabel).Distinct());

        CategoryFilterComboBox.ItemsSource = categories;
        CategoryFilterComboBox.SelectedIndex = 0;

        ApplyActionFilter();
    }

    private void ApplyActionFilter()
    {
        var allLabel = LocalizationService.Current["AddWidget_AllCategories"];
        var selectedCategory = CategoryFilterComboBox.SelectedItem as string;
        var filtered = (string.IsNullOrEmpty(selectedCategory) || selectedCategory == allLabel)
            ? _allActions
            : _allActions.Where(a => a.CategoryLabel == selectedCategory).ToList();

        ActionComboBox.ItemsSource = filtered;
    }

    private void CategoryFilter_Changed(object sender, SelectionChangedEventArgs e)
    {
        ApplyActionFilter();
    }

    private void ActionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_existingWidget is null && ActionComboBox.SelectedItem is ActionOption option)
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
                TitleBox.Text = option.DisplayName;
        }
    }

    private void TelemetryKeyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_existingWidget is not null)
            return;

        if (TypeComboBox.SelectedItem is WidgetType.StatusIndicator &&
            TelemetryKeyComboBox.SelectedItem is TelemetryToggleDefinition def &&
            !string.IsNullOrEmpty(def.Key))
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
                TitleBox.Text = def.Label;
        }
    }

    private void InfoKeyComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_existingWidget is not null)
            return;

        if (TypeComboBox.SelectedItem is WidgetType.InfoReadout &&
            InfoKeyComboBox.SelectedItem is TelemetryInfoDefinition def &&
            !string.IsNullOrEmpty(def.Key))
        {
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
                TitleBox.Text = def.Label;
        }
    }

    private async void LoadActions_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.LoadActionsCommand.CanExecute(null))
        {
            await _vm.LoadActionsCommand.ExecuteAsync(null);
            RefreshActionList();
        }
    }

    private void CopyActions_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.CopyActionsToClipboardCommand.CanExecute(null))
        {
            _vm.CopyActionsToClipboardCommand.Execute(null);
        }
    }

    private void TypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSpanOptions();
        UpdatePanelVisibility();
    }

    private void UpdatePanelVisibility()
    {
        if (TypeComboBox.SelectedItem is not WidgetType type)
            return;

        bool isActionType = type is WidgetType.ActionButton
            or WidgetType.ActionToggle
            or WidgetType.HoldConfirmButton;

        ActionPanel.Visibility = isActionType ? Visibility.Visible : Visibility.Collapsed;
        TelemetryPanel.Visibility = type is WidgetType.ActionToggle or WidgetType.StatusIndicator
            ? Visibility.Visible
            : Visibility.Collapsed;
        InfoPanel.Visibility = type == WidgetType.InfoReadout
            ? Visibility.Visible
            : Visibility.Collapsed;
        HoldPanel.Visibility = type == WidgetType.HoldConfirmButton ? Visibility.Visible : Visibility.Collapsed;

        if (_existingWidget is null)
        {
            if (type == WidgetType.HoldConfirmButton)
            {
                ColorBox.Text = "#F85149";
            }
            else if (type == WidgetType.GroupFrame)
            {
                ColorBox.Text = "#30363D";
                if (string.IsNullOrWhiteSpace(TitleBox.Text))
                    TitleBox.Text = LocalizationService.Current["AddWidget_DefaultGroup"];
            }
        }
    }

    private void ColorPreset_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string hex)
        {
            ColorBox.Text = hex;
        }
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        if (TypeComboBox.SelectedItem is not WidgetType type)
            return;

        var title = TitleBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            if (type == WidgetType.StatusIndicator && TelemetryKeyComboBox.SelectedItem is TelemetryToggleDefinition def && !string.IsNullOrEmpty(def.Key))
                title = def.Label;
            else if (type == WidgetType.InfoReadout && InfoKeyComboBox.SelectedItem is TelemetryInfoDefinition idef && !string.IsNullOrEmpty(idef.Key))
                title = idef.Label;
            else
                title = type.ToString();
        }

        var colSpan = ColSpanComboBox.SelectedItem is int cs ? cs : 1;
        var rowSpan = RowSpanComboBox.SelectedItem is int rs ? rs : 1;
        var holdMs = int.TryParse(HoldMsBox.Text, out int ms) ? Math.Clamp(ms, 300, 10000) : 1500;
        var color = string.IsNullOrWhiteSpace(ColorBox.Text) ? "#58A6FF" : ColorBox.Text.Trim();
        var actionName = ActionComboBox.SelectedItem is ActionOption opt
            ? opt.ActionName
            : ActionComboBox.Text?.Trim();

        var telemetryKey = type == WidgetType.InfoReadout
            ? (InfoKeyComboBox.SelectedValue as string ?? "")
            : (TelemetryKeyComboBox.SelectedValue as string ?? "");

        if (type != WidgetType.GroupFrame && _vm.ActiveProfile is { } profile)
        {
            if (_col + colSpan > profile.Columns || _row + rowSpan > profile.Rows)
            {
                MessageBox.Show(
                    LocalizationService.Current["AddWidget_Err_OutOfBounds"],
                    LocalizationService.Current["AddWidget_Err_OutOfBoundsTitle"],
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            bool overlaps = profile.Widgets.Any(w =>
                w != _existingWidget &&
                w.Type != WidgetType.GroupFrame &&
                _col < w.Col + w.ColSpan &&
                _col + colSpan > w.Col &&
                _row < w.Row + w.RowSpan &&
                _row + rowSpan > w.Row);

            if (overlaps)
            {
                MessageBox.Show(
                    LocalizationService.Current["AddWidget_Err_Overlap"],
                    LocalizationService.Current["AddWidget_Err_OverlapTitle"],
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }
        }

        if (_existingWidget is not null)
        {
            _existingWidget.Type = type;
            _existingWidget.Title = title;
            _existingWidget.ActionName = actionName;
            _existingWidget.TelemetryKey = telemetryKey;
            _existingWidget.ColSpan = colSpan;
            _existingWidget.RowSpan = rowSpan;
            _existingWidget.AccentColor = color;
            _existingWidget.HoldDurationMs = holdMs;
            CreatedWidget = _existingWidget;
        }
        else
        {
            CreatedWidget = new WidgetItem
            {
                Type = type,
                Title = title,
                ActionName = actionName,
                TelemetryKey = telemetryKey,
                Col = _col,
                Row = _row,
                ColSpan = colSpan,
                RowSpan = rowSpan,
                AccentColor = color,
                HoldDurationMs = holdMs
            };
        }

        DialogResult = true;
        Close();
    }
}