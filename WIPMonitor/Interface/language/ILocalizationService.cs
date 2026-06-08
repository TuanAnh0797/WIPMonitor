using System;

namespace WIPMonitor.Interface.language;

public interface ILocalizationService
{
    string GetString(string key);
    void ChangeLanguage(string lang);
    string CurrentLanguage { get; }
    event Action<string>? OnLanguageChanged;
}
