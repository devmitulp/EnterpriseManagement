using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using EnterpriseManagement.Application.Localization.Interfaces;

namespace EnterpriseManagement.Application.Localization;

/// <summary>
/// Thread-safe, cached loader for embedded XML localization resources in the Application assembly.
/// </summary>
public sealed class XmlResourceLoader : IXmlResourceLoader
{
    private const string ResourceNamespacePrefix = "EnterpriseManagement.Application.Localization.Resources.";

    private readonly Assembly _resourceAssembly;
    private readonly ConcurrentDictionary<string, Lazy<IReadOnlyDictionary<string, string>>> _cache =
        new(StringComparer.OrdinalIgnoreCase);

    public XmlResourceLoader()
        : this(typeof(XmlResourceLoader).Assembly)
    {
    }

    internal XmlResourceLoader(Assembly resourceAssembly)
    {
        ArgumentNullException.ThrowIfNull(resourceAssembly);
        _resourceAssembly = resourceAssembly;
    }

    public IReadOnlyDictionary<string, string> LoadResources(string culture)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(culture);

        CultureInfo validatedCulture = CultureInfo.GetCultureInfo(culture.Trim());
        string normalizedCulture = validatedCulture.Name.ToLowerInvariant();

        Lazy<IReadOnlyDictionary<string, string>> lazyEntry = _cache.GetOrAdd(
            normalizedCulture,
            key => new Lazy<IReadOnlyDictionary<string, string>>(
                () => ParseEmbeddedResource(key),
                LazyThreadSafetyMode.ExecutionAndPublication));

        try
        {
            return lazyEntry.Value;
        }
        catch
        {
            _cache.TryRemove(
                new KeyValuePair<string, Lazy<IReadOnlyDictionary<string, string>>>(
                    normalizedCulture,
                    lazyEntry));
            throw;
        }
    }

    public string? GetString(string culture, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        IReadOnlyDictionary<string, string> resources = LoadResources(culture);
        return resources.TryGetValue(name, out string? value) ? value : null;
    }

    private IReadOnlyDictionary<string, string> ParseEmbeddedResource(string normalizedCulture)
    {
        string manifestName = $"{ResourceNamespacePrefix}{normalizedCulture}.xml";
        using Stream? stream = _resourceAssembly.GetManifestResourceStream(manifestName);
        if (stream is null)
        {
            throw new FileNotFoundException(
                $"Embedded localization resource '{manifestName}' was not found in assembly '{_resourceAssembly.GetName().Name}'.",
                manifestName);
        }

        XmlReaderSettings readerSettings = new()
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            IgnoreComments = true,
            IgnoreWhitespace = true,
        };

        XDocument document;
        try
        {
            using XmlReader reader = XmlReader.Create(stream, readerSettings);
            document = XDocument.Load(reader);
        }
        catch (XmlException ex)
        {
            throw new InvalidDataException(
                $"Embedded localization resource '{manifestName}' contains malformed XML.",
                ex);
        }

        XElement? root = document.Root;
        if (root is null || root.Name != XName.Get("texts"))
        {
            throw new InvalidDataException(
                $"Embedded localization resource '{manifestName}' must have a <texts> root element without an XML namespace.");
        }

        string? xmlCulture = root.Attribute("culture")?.Value;
        if (string.IsNullOrWhiteSpace(xmlCulture) ||
            !string.Equals(xmlCulture.Trim(), normalizedCulture, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                $"Embedded localization resource '{manifestName}' has missing or mismatched culture attribute '{xmlCulture ?? "<missing>"}' (expected '{normalizedCulture}').");
        }

        Dictionary<string, string> entries = new(StringComparer.Ordinal);
        XName expectedChildName = XName.Get("text");

        foreach (XElement element in root.Elements())
        {
            if (element.Name != expectedChildName)
            {
                throw new InvalidDataException(
                    $"Embedded localization resource '{manifestName}' contains unexpected element '<{element.Name}>'.");
            }

            string? key = element.Attribute("name")?.Value;
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidDataException(
                    $"Embedded localization resource '{manifestName}' contains a <text> element without a valid 'name' attribute.");
            }

            if (!entries.TryAdd(key, element.Value))
            {
                throw new InvalidDataException(
                    $"Embedded localization resource '{manifestName}' contains a duplicate resource key '{key}'.");
            }
        }

        return new ReadOnlyDictionary<string, string>(entries);
    }
}
