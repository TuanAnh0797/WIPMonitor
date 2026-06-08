using System;
using System.Linq;
using System.Windows;
using WIPMonitor.Interface.language;

namespace WIPMonitor.Service;

/// <summary>
/// Đổi ngôn ngữ runtime bằng cách thay ResourceDictionary StringResources.{lang}.xaml
/// trong Application.Resources.MergedDictionaries. XAML dùng DynamicResource sẽ tự cập nhật.
/// </summary>
public class LocalizationService : ILocalizationService
{
    public string CurrentLanguage { get; private set; } = "vi";
    public event Action<string>? OnLanguageChanged;

    public LocalizationService()
    {
        ChangeLanguage(CurrentLanguage);
    }

    public string GetString(string key)
    {
        var res = Application.Current?.TryFindResource(key);
        return res?.ToString() ?? $"[{key}]";
    }

    public void ChangeLanguage(string lang)
    {
        CurrentLanguage = lang;
        var uri = new Uri($"Resources/Language/StringResources.{lang}.xaml", UriKind.Relative);
        var dicts = Application.Current.Resources.MergedDictionaries;

        var old = dicts.FirstOrDefault(d => d.Source != null &&
            d.Source.OriginalString.Contains("StringResources."));
        var newDict = new ResourceDictionary { Source = uri };

        if (old != null)
        {
            int i = dicts.IndexOf(old);
            dicts[i] = newDict;
        }
        else
        {
            dicts.Add(newDict);
        }

        OnLanguageChanged?.Invoke(lang);
    }
}
