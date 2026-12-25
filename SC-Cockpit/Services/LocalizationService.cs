using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SC_Cockpit.Services;

public record LanguageOption(string Code, string DisplayName);

public class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Current { get; } = new();

    private Dictionary<string, string> _strings = new();
    private Dictionary<string, string> _fallback = new();

    public string CurrentLanguage { get; private set; } = "en";

    public event PropertyChangedEventHandler? PropertyChanged;

    private static string LangFolder => Path.Combine(AppContext.BaseDirectory, "lang");

    private LocalizationService()
    {
        _fallback = LoadFile("en");
        SetLanguage("en");
    }

    /// <summary>
    /// Findet automatisch alle *.json-Sprachdateien im lang-Ordner.
    /// </summary>
    public IReadOnlyList<LanguageOption> GetAvailableLanguages()
    {
        var result = new List<LanguageOption>();

        if (!Directory.Exists(LangFolder))
            return result;

        foreach (var file in Directory.GetFiles(LangFolder, "*.json").OrderBy(f => f))
        {
            var code = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(code))
                continue;

            var dict = LoadFile(code);
            string displayName = GetLanguageDisplayName(code, dict);
            result.Add(new LanguageOption(code, displayName));
        }

        return result
            .OrderBy(l => l.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private static string GetLanguageDisplayName(string code, Dictionary<string, string> dict)
    {
        // 1. Optionaler Key direkt in der JSON-Datei: "_LanguageName": "Français"
        if (dict.TryGetValue("_LanguageName", out var customName) && !string.IsNullOrWhiteSpace(customName))
            return customName;

        // 2. Automatisch über .NET CultureInfo (z. B. "de" -> "Deutsch", "fr" -> "Français")
        try
        {
            var culture = CultureInfo.GetCultureInfo(code);
            if (!string.IsNullOrWhiteSpace(culture.NativeName) && culture.NativeName != code)
            {
                return char.ToUpper(culture.NativeName[0], culture) + culture.NativeName[1..];
            }
        }
        catch
        {
            // Ignorieren, falls es ein Fantasy-/Community-Code wie "pirate" oder "starcitizen" ist
        }

        // 3. Fallback: Dateiname in Großbuchstaben
        return code.ToUpperInvariant();
    }

    public string this[string key]
    {
        get
        {
            if (_strings.TryGetValue(key, out var val))
                return val;
            if (_fallback.TryGetValue(key, out var fb))
                return fb;
            return key;
        }
    }

    public string Format(string key, params object[] args)
        => string.Format(this[key], args);

    public void SetLanguage(string langCode)
    {
        if (string.IsNullOrWhiteSpace(langCode))
            langCode = "en";

        CurrentLanguage = langCode.ToLowerInvariant();
        _strings = LoadFile(CurrentLanguage);

        // Informiert alle WPF-Bindings (Indexer "Item[]"), dass sich alle Texte aktualisiert haben
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
    }

    private static Dictionary<string, string> LoadFile(string langCode)
    {
        try
        {
            var path = Path.Combine(LangFolder, $"{langCode}.json");
            if (!File.Exists(path))
                return new Dictionary<string, string>();

            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }
}