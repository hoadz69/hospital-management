using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ReportService.Application.Reports;
using ReportService.Infrastructure.Persistence;

namespace ReportService.Infrastructure;

/// <summary>
/// Đăng ký Infrastructure persistence của Report Service.
/// </summary>
public static class DependencyInjection
{
    private const string ReportDbConnectionStringName = "ReportDb";
    private const string ReportDbEnvironmentVariable = "CLINICSAAS_REPORT_POSTGRESQL";

    /// <summary>
    /// Đăng ký repository report và validate cấu hình PostgreSQL bắt buộc.
    /// </summary>
    /// <param name="services">Service collection của Report Service.</param>
    /// <param name="configuration">Cấu hình runtime dùng để lấy connection string ReportDb.</param>
    /// <returns>Service collection sau khi đăng ký Infrastructure layer.</returns>
    public static IServiceCollection AddReportServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = ResolveReportDbConnectionString(configuration);
        services.AddScoped<IReportExportRepository>(
            _ => new DapperReportExportRepository(connectionString));
        services.AddScoped<IClinicDashboardRepository>(
            _ => new DapperClinicDashboardRepository(connectionString));
        return services;
    }

    private static string ResolveReportDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(ReportDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(ReportDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Report PostgreSQL connection string is missing. Set ConnectionStrings:{ReportDbConnectionStringName} or {ReportDbEnvironmentVariable}.");
        }

        return connectionString;
    }
}
