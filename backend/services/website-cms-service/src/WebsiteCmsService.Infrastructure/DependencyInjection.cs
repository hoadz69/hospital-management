using ClinicSaaS.BuildingBlocks.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using WebsiteCmsService.Application.Website;
using WebsiteCmsService.Infrastructure.Assets;
using WebsiteCmsService.Infrastructure.Persistence;

namespace WebsiteCmsService.Infrastructure;

/// <summary>
/// Dang ky dependency tang Infrastructure cua Website CMS Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Dang ky MongoDB repository cho Website CMS persistence.
    /// </summary>
    /// <param name="services">Service collection cua Website CMS Service.</param>
    /// <param name="configuration">Configuration dung de bind MongoDB options.</param>
    /// <returns>Service collection da dang ky Infrastructure services.</returns>
    public static IServiceCollection AddWebsiteCmsServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MongoDbOptions>(configuration.GetSection(MongoDbOptions.SectionName));
        services.Configure<WebsiteLogoAssetStorageOptions>(
            configuration.GetSection(WebsiteLogoAssetStorageOptions.SectionName));
        services.AddSingleton<IMongoDatabase>(serviceProvider =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<MongoDbOptions>>().Value;
            var client = new MongoClient(ResolveConnectionString(options));
            return client.GetDatabase(ResolveDatabaseName(options));
        });
        services.AddScoped<IWebsiteCmsRepository, MongoWebsiteCmsRepository>();
        services.AddScoped<IWebsiteLogoAssetStorage, FileSystemWebsiteLogoAssetStorage>();

        return services;
    }

    private static string ResolveConnectionString(MongoDbOptions options)
    {
        var fromEnvironment = string.IsNullOrWhiteSpace(options.ConnectionStringEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(options.ConnectionStringEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromEnvironment)
            ? options.ConnectionString
            : fromEnvironment;

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"MongoDB connection string is missing. Set '{options.ConnectionStringEnvironmentVariable}' or MongoDb:ConnectionString.");
        }

        return connectionString;
    }

    private static string ResolveDatabaseName(MongoDbOptions options)
    {
        var fromEnvironment = string.IsNullOrWhiteSpace(options.DatabaseNameEnvironmentVariable)
            ? null
            : Environment.GetEnvironmentVariable(options.DatabaseNameEnvironmentVariable);
        var databaseName = string.IsNullOrWhiteSpace(fromEnvironment)
            ? options.DatabaseName
            : fromEnvironment;

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException(
                $"MongoDB database name is missing. Set '{options.DatabaseNameEnvironmentVariable}' or MongoDb:DatabaseName.");
        }

        return databaseName;
    }
}
