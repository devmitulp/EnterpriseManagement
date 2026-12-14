namespace EnterpriseManagement.Application.Localization.Interfaces;

/// <summary>
/// Loads and caches raw localization key/value dictionaries from embedded XML resources.
/// </summary>
public interface IXmlResourceLoader
{
    /// <summary>
    /// Loads (or returns from cache) all unformatted localization entries for the specified culture.
    /// </summary>
    IReadOnlyDictionary<string, string> LoadResources(string culture);

    /// <summary>
    /// Returns the raw unformatted resource string for the specified culture and key,
    /// or <see langword="null"/> when the key does not exist in that culture's resource.
    /// </summary>
    string? GetString(string culture, string name);
}
