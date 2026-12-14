namespace EnterpriseManagement.Application.Common.Interfaces.Localization;

/// <summary>
/// Abstraction for resolving localized strings by key with optional format arguments.
/// </summary>
public interface ILocalizationService
{
    /// <summary>
    /// Resolves a localized string for the specified resource key and formats it with optional arguments.
    /// </summary>
    string L(string name, params object?[] args);
}
