using EnterpriseManagement.Application.Localization.Interfaces;
using Microsoft.Extensions.Localization;

namespace EnterpriseManagement.Application.Localization;

/// <summary>
/// Creates <see cref="XmlResourceStringLocalizer"/> instances backed by the centralized
/// <see cref="IXmlResourceLoader"/>.
/// </summary>
public sealed class XmlResourceStringLocalizerFactory : IStringLocalizerFactory
{
    private readonly IXmlResourceLoader _resourceLoader;

    public XmlResourceStringLocalizerFactory(IXmlResourceLoader resourceLoader)
    {
        ArgumentNullException.ThrowIfNull(resourceLoader);
        _resourceLoader = resourceLoader;
    }

    public IStringLocalizer Create(Type resourceSource)
    {
        ArgumentNullException.ThrowIfNull(resourceSource);
        return new XmlResourceStringLocalizer(_resourceLoader);
    }

    public IStringLocalizer Create(string baseName, string location)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseName);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        return new XmlResourceStringLocalizer(_resourceLoader);
    }
}
