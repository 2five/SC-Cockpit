using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SC_Cockpit.Services;

public class AppSettings
{
    public string? EncryptedPassphrase { get; set; }
    public string Language { get; set; } = GetDefaultSystemLanguage();

    // Local Only vs. External
    public bool UseExternalServer { get; set; } = false;
    public string ServerHost { get; set; } = "127.0.0.1";
    public int ServerPort { get; set; } = 2942;

    public string GetServerAddress()
    {
        if (!UseExternalServer)
            return "http://127.0.0.1:2942";

        var host = string.IsNullOrWhiteSpace(ServerHost) ? "127.0.0.1" : ServerHost.Trim();
        var port = ServerPort is > 0 and <= 65535 ? ServerPort : 2942;
        return $"http://{host}:{port}";
    }

    private static string GetDefaultSystemLanguage()
    {
        return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("de", StringComparison.OrdinalIgnoreCase)
            ? "de"
            : "en";
    }

    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SC-Cockpit",
        "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch { /* Fallback auf leere Settings */ }

        return new AppSettings();
    }

    public void Save()
    {
        var dir = Path.GetDirectoryName(SettingsPath)!;
        Directory.CreateDirectory(dir);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsPath, json);
    }

    public void SetPassphrase(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
        {
            EncryptedPassphrase = null;
            return;
        }

        var bytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        EncryptedPassphrase = Convert.ToBase64String(protectedBytes);
    }

    public string GetPassphrase()
    {
        if (string.IsNullOrEmpty(EncryptedPassphrase))
            return string.Empty;

        try
        {
            var protectedBytes = Convert.FromBase64String(EncryptedPassphrase);
            var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return string.Empty;
        }
    }
}