using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseManagement.Application;

/// <summary>
/// Registers Application-layer services and FluentValidation validators.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), includeInternalTypes: true);
        return services;
    }
}
