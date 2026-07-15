using System.Globalization;
using System.Windows;

namespace HermesAnywhere.Services;

public static class LocalizationService
{
    private const string Marker = "Resources/Strings.";

    public static string Normalize(string? language) => language switch
    {
        "zh-CN" => "zh-CN",
        "en-US" => "en-US",
        _ => CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? "zh-CN" : "en-US"
    };

    public static void Apply(string? language)
    {
        var normalized = Normalize(language);
        var dictionaries = Application.Current.Resources.MergedDictionaries;
        var existing = dictionaries.FirstOrDefault(dictionary => dictionary.Source?.OriginalString.Contains(Marker, StringComparison.OrdinalIgnoreCase) == true);
        if (existing is not null) dictionaries.Remove(existing);
        dictionaries.Add(new ResourceDictionary { Source = new Uri($"Resources/Strings.{normalized}.xaml", UriKind.Relative) });
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(normalized);
    }

    public static string Text(string key) => Application.Current.TryFindResource(key) as string ?? key;
}
