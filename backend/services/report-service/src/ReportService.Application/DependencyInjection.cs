using Microsoft.Extensions.DependencyInjection;
using ReportService.Application.Reports;

namespace ReportService.Application;

/// <summary>
/// Đăng ký Application use case của Report Service.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Đăng ký handler export audit cho report tenant-scoped.
    /// </summary>
    /// <param name="services">Service collection của Report Service.</param>
    /// <returns>Service collection sau khi đăng ký Application layer.</returns>
    public static IServiceCollection AddReportServiceApplication(this IServiceCollection services)
    {
        services.AddScoped<ReportExportHandler>();
        services.AddScoped<ClinicDashboardHandler>();
        return services;
    }
}
