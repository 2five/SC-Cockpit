using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SC_Cockpit.Models;
using SC_Cockpit.Services;
using SC_Cockpit.ViewModels;

namespace SC_Cockpit;

public partial class OptionsWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly AppSettings _settings;
    private bool _isUpdatingUi;

    public OptionsWindow(MainViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        _settings = AppSettings.Load();

        TriggerComboBox.ItemsSource = Enum.GetValues(typeof(ProfileTrigger));
        PassphraseBox.Password = _settings.GetPassphrase();
        AutoSwitchBox.IsChecked = _vm.AutoSwitchEnabled;

        // Verbindungs-Modus & Sprachen dynamisch laden
        _isUpdatingUi = true;
        ExternalModeToggle.IsChecked = _settings.UseExternalServer;
        ServerHostBox.Text = _settings.ServerHost;
        ServerPortBox.Text = _settings.ServerPort.ToString();
        ExternalServerPanel.Visibility = _settings.UseExternalServer ? Visibility.Visible : Visibility.Collapsed;

        LanguageComboBox.ItemsSource = LocalizationService.Current.GetAvailableLanguages();
        LanguageComboBox.SelectedValue = _vm.CurrentLanguage;
        _isUpdatingUi = false;

        ProfilesListBox.ItemsSource = _vm.Profiles;
        ProfilesListBox.SelectedItem = _vm.ActiveProfile ?? (_vm.Profiles.Count > 0 ? _vm.Profiles[0] : null);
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

    private void ExternalModeToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isUpdatingUi)
            return;

        ExternalServerPanel.Visibility = ExternalModeToggle.IsChecked == true
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingUi)
            return;

        if (LanguageComboBox.SelectedValue is string langCode && langCode != _vm.CurrentLanguage)
        {
            _vm.SetLanguage(langCode);
        }
    }

    private void ProfilesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ProfilesListBox.SelectedItem is not CockpitProfile profile)
        {
            ProfileDetailsPanel.IsEnabled = false;
            return;
        }

        _isUpdatingUi = true;
        ProfileDetailsPanel.IsEnabled = true;
        ProfileNameBox.Text = profile.Name;
        TriggerComboBox.SelectedItem = profile.Trigger;
        ColumnsBox.Text = profile.Columns.ToString();
        RowsBox.Text = profile.Rows.ToString();
        _isUpdatingUi = false;
    }

    private void ProfileDetail_Changed(object sender, RoutedEventArgs e)
    {
        if (_isUpdatingUi || ProfilesListBox.SelectedItem is not CockpitProfile profile)
            return;

        profile.Name = string.IsNullOrWhiteSpace(ProfileNameBox.Text) ? "Profil" : ProfileNameBox.Text.Trim();

        if (TriggerComboBox.SelectedItem is ProfileTrigger trigger)
            profile.Trigger = trigger;

        if (int.TryParse(ColumnsBox.Text, out int cols))
            profile.Columns = Math.Clamp(cols, 1, 12);

        if (int.TryParse(RowsBox.Text, out int rows))
            profile.Rows = Math.Clamp(rows, 1, 10);

        ProfilesListBox.Items.Refresh();
    }

    private void AddProfile_Click(object sender, RoutedEventArgs e)
    {
        var newProfile = new CockpitProfile
        {
            Name = $"New Profile {_vm.Profiles.Count + 1}",
            Trigger = ProfileTrigger.Manual,
            Columns = 6,
            Rows = 4
        };

        _vm.Profiles.Add(newProfile);
        _vm.Layout.Profiles.Add(newProfile);
        ProfilesListBox.SelectedItem = newProfile;
    }

    private void DeleteProfile_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.Profiles.Count <= 1)
        {
            MessageBox.Show(
                LocalizationService.Current["Options_Msg_MinOneProfile"],
                LocalizationService.Current["Options_Msg_Notice"],
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (ProfilesListBox.SelectedItem is not CockpitProfile profile)
            return;

        if (MessageBox.Show(
                LocalizationService.Current.Format("Options_Msg_DeleteConfirm", profile.Name),
                LocalizationService.Current["Options_Msg_DeleteTitle"],
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        _vm.Profiles.Remove(profile);
        _vm.Layout.Profiles.Remove(profile);

        if (_vm.ActiveProfile == profile)
            _vm.ActiveProfile = _vm.Profiles[0];

        ProfilesListBox.SelectedItem = _vm.ActiveProfile;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var newPass = PassphraseBox.Password.Trim();
        bool useExternal = ExternalModeToggle.IsChecked == true;
        string host = ServerHostBox.Text.Trim();
        int port = int.TryParse(ServerPortBox.Text, out int p) ? Math.Clamp(p, 1, 65535) : 2942;

        bool connectionChanged =
            newPass != _settings.GetPassphrase() ||
            useExternal != _settings.UseExternalServer ||
            host != _settings.ServerHost ||
            port != _settings.ServerPort;

        if (connectionChanged)
        {
            _vm.UpdateConnectionSettings(useExternal, host, port, newPass);
        }

        _vm.AutoSwitchEnabled = AutoSwitchBox.IsChecked == true;
        LayoutService.Save(_vm.Layout);

        DialogResult = true;
        Close();
    }

    private void LoadDefaultLayout_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            this,
            LocalizationService.Current["Options_LoadDefault_Confirm"],
            LocalizationService.Current["Options_LoadDefault_Title"],
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
            return;

        _vm.ResetLayoutToDefault();
        DialogResult = true;
        Close();
    }
}