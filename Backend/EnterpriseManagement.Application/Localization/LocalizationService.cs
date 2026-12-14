using EnterpriseManagement.Application.Common.Interfaces.Localization;
using Microsoft.Extensions.Localization;

namespace EnterpriseManagement.Application.Localization;

/// <summary>
/// Default <see cref="ILocalizationService"/> implementation backed by
/// <see cref="IStringLocalizerFactory"/> and the centralized XML localization resources.
/// </summary>
public sealed class LocalizationService : ILocalizationService
{
    private readonly IStringLocalizer _localizer;

    public LocalizationService(IStringLocalizerFactory localizerFactory)
    {
        ArgumentNullException.ThrowIfNull(localizerFactory);
        _localizer = localizerFactory.Create(typeof(LocalizationService));
    }

    public string L(string name, params object?[] args)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (args is null || args.Length == 0)
        {
            return _localizer[name].Value;
        }

        object[] nonNullArgs = Array.ConvertAll(args, static arg => arg ?? string.Empty);
        return _localizer[name, nonNullArgs].Value;
    }
}
