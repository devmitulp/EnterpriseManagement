using System.Globalization;
using EnterpriseManagement.Application.Localization.Interfaces;
using Microsoft.Extensions.Localization;

namespace EnterpriseManagement.Application.Localization;

/// <summary>
/// Custom <see cref="IStringLocalizer"/> backed by <see cref="IXmlResourceLoader"/>
/// with parent-culture and English (<c>en</c>) fallback resolution.
/// </summary>
public sealed class XmlResourceStringLocalizer : IStringLocalizer
{
    private const string DefaultFallbackCulture = "en";

    private readonly IXmlResourceLoader _resourceLoader;

    public XmlResourceStringLocalizer(IXmlResourceLoader resourceLoader)
    {
        ArgumentNullException.ThrowIfNull(resourceLoader);
        _resourceLoader = resourceLoader;
    }

    public LocalizedString this[string name]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(name);

            string? value = ResolveString(name, CultureInfo.CurrentUICulture);
            return value is not null
                ? new LocalizedString(name, value, resourceNotFound: false)
                : new LocalizedString(name, name, resourceNotFound: true);
        }
    }

    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(arguments);

            LocalizedString raw = this[name];
            if (raw.ResourceNotFound)
            {
                return raw;
            }

            string formatted = string.Format(CultureInfo.CurrentUICulture, raw.Value, arguments);
            return new LocalizedString(name, formatted, resourceNotFound: false);
        }
    }

    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
    {
        CultureInfo currentCulture = CultureInfo.CurrentUICulture;
        IReadOnlyList<string> cultures = includeParentCultures
            ? GetCultureFallbackChain(currentCulture)
            : string.IsNullOrWhiteSpace(currentCulture.Name)
                ? [DefaultFallbackCulture]
                : [currentCulture.Name];

        Dictionary<string, string> collected = new(StringComparer.Ordinal);

        foreach (string cultureName in cultures)
        {
            IReadOnlyDictionary<string, string>? resources = TryLoadResources(cultureName);
            if (resources is null)
            {
                continue;
            }

            foreach ((string key, string value) in resources)
            {
                collected.TryAdd(key, value);
            }
        }

        return collected
            .Select(entry => new LocalizedString(entry.Key, entry.Value, resourceNotFound: false))
            .ToArray();
    }

    private string? ResolveString(string name, CultureInfo uiCulture)
    {
        foreach (string cultureName in GetCultureFallbackChain(uiCulture))
        {
            try
            {
                string? value = _resourceLoader.GetString(cultureName, name);
                if (value is not null)
                {
                    return value;
                }
            }
            catch (FileNotFoundException)
            {
                // Specific culture resource file does not exist; continue fallback chain.
            }
        }

        return null;
    }

    private IReadOnlyDictionary<string, string>? TryLoadResources(string cultureName)
    {
        try
        {
            return _resourceLoader.LoadResources(cultureName);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static IReadOnlyList<string> GetCultureFallbackChain(CultureInfo uiCulture)
    {
        List<string> chain = [];
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);

        CultureInfo current = uiCulture;
        while (!string.IsNullOrEmpty(current.Name))
        {
            if (seen.Add(current.Name))
            {
                chain.Add(current.Name);
            }

            if (ReferenceEquals(current, current.Parent) || string.IsNullOrEmpty(current.Parent.Name))
            {
                break;
            }

            current = current.Parent;
        }

        if (seen.Add(DefaultFallbackCulture))
        {
            chain.Add(DefaultFallbackCulture);
        }

        return chain;
    }
}
