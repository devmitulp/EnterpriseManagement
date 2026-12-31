using EnterpriseManagement.Application.Common.Interfaces;
using EnterpriseManagement.Application.Common.Interfaces.Auth;
using EnterpriseManagement.Persistence.Context;
using EnterpriseManagement.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EnterpriseManagement.Persistence;

/// <summary>
/// Registers Persistence-layer services, SQL Server <see cref="ApplicationDbContext"/>,
/// generic repositories, and Unit of Work.
/// </summary>
public static class DependencyInjection
{
    private const string DefaultConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddPersistenceServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString(DefaultConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Connection string 'ConnectionStrings:{DefaultConnectionStringName}' is missing or empty. " +
                $"Configure it in appsettings, user secrets, or the 'ConnectionStrings__{DefaultConnectionStringName}' environment variable.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                connectionString,
                sqlOptions =>
                    sqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.GetName().Name)));

        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IAuthSessionStore, AuthSessionStore>();

        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(
                name: "database",
                tags: ["ready"]);

        return services;
    }
}
