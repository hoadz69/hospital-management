using ClinicSaaS.BuildingBlocks.Options;
using IdentityService.Application.Auth;
using IdentityService.Infrastructure.Auth;
using IdentityService.Application.Invites;
using IdentityService.Application.PasswordSetup;
using IdentityService.Application.PatientAuth;
using IdentityService.Infrastructure.Invites;
using IdentityService.Infrastructure.PatientAuth;
using IdentityService.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace IdentityService.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của Identity Service.
/// </summary>
public static class DependencyInjection
{
    private const string IdentityDbConnectionStringName = "IdentityDb";
    private const string IdentityDbEnvironmentVariable = "CLINICSAAS_IDENTITY_POSTGRESQL";

    /// <summary>
    /// Đăng ký PostgreSQL placeholder options cho Identity Service.
    /// </summary>
    /// <param name="services">Service collection của Identity Service.</param>
    /// <param name="configuration">Configuration dùng để bind PostgreSQL options.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddIdentityServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PostgreSqlOptions>(configuration.GetSection(PostgreSqlOptions.SectionName));
        var connectionString = ResolveIdentityDbConnectionString(configuration);
        services.AddScoped<IClinicAdminInviteRepository>(
            _ => new DapperClinicAdminInviteRepository(connectionString));
        services.AddScoped<IClinicAdminInviteDeliveryRepository>(
            _ => new DapperClinicAdminInviteDeliveryRepository(connectionString));
        services.AddScoped<IPasswordSetupRepository>(
            _ => new DapperPasswordSetupRepository(connectionString));
        services.AddScoped<IClinicAdminLoginRepository>(
            _ => new DapperClinicAdminLoginRepository(connectionString));
        services.AddScoped<IPatientAuthRepository>(
            _ => new DapperPatientAuthRepository(connectionString));
        services.AddScoped<IRefreshTokenRepository>(
            _ => new DapperRefreshTokenRepository(connectionString));
        services.AddOptions<ClinicAdminJwtOptions>()
            .Bind(configuration.GetSection(ClinicAdminJwtOptions.SectionName))
            .Validate(options =>
            {
                options.Validate();
                return true;
            }, "IdentityService ClinicAdminJwt config phai hop le khi JWT issuer duoc bat.")
            .ValidateOnStart();
        services.AddOptions<PatientOtpDeliveryOptions>()
            .Bind(configuration.GetSection(PatientOtpDeliveryOptions.SectionName));
        services.AddSingleton<IPatientOtpDeliveryPolicy>(
            sp => sp.GetRequiredService<IOptions<PatientOtpDeliveryOptions>>().Value);
        services.AddScoped<IPatientPasswordHasher, PatientPasswordHasher>();
        services.AddScoped<IPatientTokenIssuer, PatientJwtTokenIssuer>();
        services.AddScoped<IClinicAdminTokenIssuer, ClinicAdminJwtTokenIssuer>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IPasswordSetupLinkBuilder, PasswordSetupLinkBuilder>();
        services.AddScoped<IClinicAdminInviteEmailSender, SmtpClinicAdminInviteEmailSender>();

        var customerServiceUrl = Environment.GetEnvironmentVariable("CUSTOMER_SERVICE_URL");
        if (string.IsNullOrWhiteSpace(customerServiceUrl))
        {
            customerServiceUrl = configuration["Services:CustomerService:BaseUrl"];
        }

        if (!string.IsNullOrWhiteSpace(customerServiceUrl)
            && Uri.TryCreate(customerServiceUrl.Trim(), UriKind.Absolute, out var customerServiceUri))
        {
            services.AddHttpClient<ICustomerPatientLinker, HttpCustomerPatientLinker>(client =>
            {
                client.BaseAddress = customerServiceUri;
                client.Timeout = TimeSpan.FromSeconds(5);
            });
        }
        else
        {
            services.AddSingleton<ICustomerPatientLinker, InMemoryCustomerPatientLinker>();
        }

        services.AddOptions<InviteEmailDeliveryWorkerOptions>()
            .Bind(configuration.GetSection(InviteEmailDeliveryWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "InviteEmailDeliveryWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "InviteEmailDeliveryWorker ProcessingLease phai lon hon 0.")
            .Validate(options => options.PasswordSetupTokenTtl > TimeSpan.Zero, "InviteEmailDeliveryWorker PasswordSetupTokenTtl phai lon hon 0.")
            .Validate(options => options.HasValidPasswordSetupBaseUrl(), "InviteEmailDeliveryWorker PasswordSetupBaseUrl phai la absolute http/https URL khi worker duoc bat.")
            .Validate(options => options.HasValidSmtpConfiguration(), "InviteEmailDeliveryWorker SMTP config phai hop le khi worker duoc bat.");
        services.AddHostedService<InviteEmailDeliveryWorker>();

        return services;
    }

    private static string ResolveIdentityDbConnectionString(IConfiguration configuration)
    {
        var fromConfiguration = configuration.GetConnectionString(IdentityDbConnectionStringName);
        var fromEnvironment = Environment.GetEnvironmentVariable(IdentityDbEnvironmentVariable);
        var connectionString = string.IsNullOrWhiteSpace(fromConfiguration) ? fromEnvironment : fromConfiguration;

        if (string.IsNullOrWhiteSpace(connectionString)
            || connectionString.Contains('<', StringComparison.Ordinal)
            || connectionString.Contains('>', StringComparison.Ordinal)
            || connectionString.Contains("${", StringComparison.Ordinal)
            || connectionString.Contains('}', StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Identity PostgreSQL connection string is missing. Set ConnectionStrings:{IdentityDbConnectionStringName} or {IdentityDbEnvironmentVariable}.");
        }

        return connectionString;
    }
}
