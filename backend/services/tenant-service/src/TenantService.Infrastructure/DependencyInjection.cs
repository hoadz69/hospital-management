using ClinicSaaS.BuildingBlocks.Options;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TenantService.Application.Domains;
using TenantService.Application.Onboarding;
using TenantService.Application.Operations;
using TenantService.Application.Plans;
using TenantService.Application.SystemSettings;
using TenantService.Application.Tenants;
using TenantService.Infrastructure.Dns;
using TenantService.Infrastructure.Onboarding;
using TenantService.Infrastructure.Persistence;
using TenantService.Infrastructure.Ssl;

namespace TenantService.Infrastructure;

/// <summary>
/// Đăng ký dependency tầng Infrastructure của Tenant Service.
/// </summary>
public static class DependencyInjection
{
    private static int _dapperTypeHandlersRegistered;

    /// <summary>
    /// Đăng ký PostgreSQL connection factory và Dapper repository cho tenant persistence.
    /// </summary>
    /// <param name="services">Service collection của Tenant Service.</param>
    /// <param name="configuration">Configuration dùng để bind PostgreSQL options.</param>
    /// <returns>Service collection đã đăng ký Infrastructure services.</returns>
    public static IServiceCollection AddTenantServiceInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<PostgreSqlOptions>(configuration.GetSection(PostgreSqlOptions.SectionName));
        services.AddOptions<SslIssuanceQueueOptions>()
            .Bind(configuration.GetSection(SslIssuanceQueueOptions.SectionName))
            .Validate(options => options.MaxAttempts >= 1, "SslIssuanceQueue MaxAttempts phai lon hon hoac bang 1.")
            .Validate(options => options.PollDelay > TimeSpan.Zero, "SslIssuanceQueue PollDelay phai lon hon 0.")
            .Validate(options => options.RetryDelay > TimeSpan.Zero, "SslIssuanceQueue RetryDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "SslIssuanceQueue ProcessingLease phai lon hon 0.")
            .ValidateOnStart();
        services.AddOptions<SslCertificateStoreOptions>()
            .Bind(configuration.GetSection(SslCertificateStoreOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Provider), "SslCertificateStore Provider phai duoc cau hinh ro rang.")
            .Validate(options => options.IsSupportedProvider, "SslCertificateStore Provider hien chi ho tro Disabled hoac FileSystem.")
            .Validate(options => !options.IsFileSystemProvider || options.HasValidFileSystemRoot, "SslCertificateStore RootPath phai la absolute path khi Provider=FileSystem.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.ReferencePrefix), "SslCertificateStore ReferencePrefix phai duoc cau hinh ro rang.")
            .ValidateOnStart();
        services.AddOptions<SslCertificateIssuerOptions>()
            .Bind(configuration.GetSection(SslCertificateIssuerOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.Provider), "SslCertificateIssuer Provider phai duoc cau hinh ro rang.")
            .Validate(options => options.IsSupportedProvider, "SslCertificateIssuer Provider hien chi ho tro Disabled, FileSystemPem hoac AcmeHttp01.")
            .Validate(options => !options.IsFileSystemPemProvider || options.HasValidFileSystemPemTemplates, "SslCertificateIssuer certificate/key templates phai la absolute path khi Provider=FileSystemPem.")
            .Validate(options => !options.IsAcmeHttp01Provider || options.HasValidAcmeHttp01Config, "SslCertificateIssuer ACME HTTP-01 config phai co directory URL, account email, account key path va challenge root absolute.")
            .Validate(options => options.RenewalLeadTime > TimeSpan.Zero, "SslCertificateIssuer RenewalLeadTime phai lon hon 0.")
            .ValidateOnStart();
        services.AddOptions<SslRenewalSchedulerOptions>()
            .Bind(configuration.GetSection(SslRenewalSchedulerOptions.SectionName))
            .Validate(options => options.BatchSize >= 1, "SslRenewalScheduler BatchSize phai lon hon hoac bang 1.")
            .Validate(options => options.PollDelay > TimeSpan.Zero, "SslRenewalScheduler PollDelay phai lon hon 0.")
            .ValidateOnStart();
        services.AddOptions<OnboardingTemplateApplyWorkerOptions>()
            .Bind(configuration.GetSection(OnboardingTemplateApplyWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "OnboardingTemplateApplyWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "OnboardingTemplateApplyWorker ProcessingLease phai lon hon 0.")
            .ValidateOnStart();
        services.AddOptions<OnboardingCustomDomainWorkerOptions>()
            .Bind(configuration.GetSection(OnboardingCustomDomainWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "OnboardingCustomDomainWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "OnboardingCustomDomainWorker ProcessingLease phai lon hon 0.")
            .ValidateOnStart();
        services.AddOptions<OnboardingLogoMetadataWorkerOptions>()
            .Bind(configuration.GetSection(OnboardingLogoMetadataWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "OnboardingLogoMetadataWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "OnboardingLogoMetadataWorker ProcessingLease phai lon hon 0.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.LogoUrlPrefix), "OnboardingLogoMetadataWorker LogoUrlPrefix phai duoc cau hinh ro rang.")
            .ValidateOnStart();
        services.AddOptions<OnboardingAdminInviteWorkerOptions>()
            .Bind(configuration.GetSection(OnboardingAdminInviteWorkerOptions.SectionName))
            .Validate(options => options.PollDelay > TimeSpan.Zero, "OnboardingAdminInviteWorker PollDelay phai lon hon 0.")
            .Validate(options => options.ProcessingLease > TimeSpan.Zero, "OnboardingAdminInviteWorker ProcessingLease phai lon hon 0.")
            .ValidateOnStart();
        services.AddSingleton<IPostgreSqlConnectionFactory, NpgsqlConnectionFactory>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IDnsLookupClient, SystemDnsLookupClient>();
        services.AddSingleton<IAcmeHttp01Client, CertesAcmeHttp01Client>();
        services.AddSingleton<ISslIssuanceQueue, DapperSslIssuanceQueue>();
        services.AddSingleton<ISslRenewalRepository, DapperTenantDomainOperationsRepository>();
        services.AddSingleton<ISslCertificateStore>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<SslCertificateStoreOptions>>().Value;
            return options.IsFileSystemProvider
                ? new FileSystemSslCertificateStore(options)
                : DisabledSslCertificateStore.Instance;
        });
        services.AddSingleton<ISslCertificateMaterialIssuer>(provider =>
        {
            var options = provider.GetRequiredService<IOptions<SslCertificateIssuerOptions>>().Value;
            if (options.IsFileSystemPemProvider)
            {
                return new FileSystemPemSslCertificateMaterialIssuer(options);
            }

            if (options.IsAcmeHttp01Provider)
            {
                return new AcmeHttp01SslCertificateMaterialIssuer(
                    options,
                    provider.GetRequiredService<IAcmeHttp01Client>());
            }

            return DisabledSslCertificateMaterialIssuer.Instance;
        });
        services.AddScoped<IDnsVerificationProvider, SystemDnsVerificationProvider>();
        services.AddScoped<ISslCertificateIssuer, StoredSslCertificateIssuer>();
        services.AddScoped<ITenantRepository, DapperTenantRepository>();
        services.AddScoped<ITenantDomainOperationsRepository, DapperTenantDomainOperationsRepository>();
        services.AddScoped<IOwnerPlanCatalogRepository, DapperOwnerPlanCatalogRepository>();
        services.AddScoped<IOwnerAuditLogRepository, DapperOwnerAuditLogRepository>();
        services.AddScoped<IOwnerPlatformSettingsRepository, DapperOwnerPlatformSettingsRepository>();
        services.AddScoped<ITenantSystemSettingsRepository, DapperTenantSystemSettingsRepository>();
        services.AddScoped<ITenantOnboardingOperationRepository, DapperTenantOnboardingOperationRepository>();
        services.AddHttpClient<IOnboardingTemplateApplyClient, TemplateServiceOnboardingTemplateApplyClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<OnboardingTemplateApplyWorkerOptions>>().Value;
            httpClient.BaseAddress = new Uri(options.ResolveTemplateServiceBaseUrl(), UriKind.Absolute);
        });
        services.AddHttpClient<IOnboardingLogoMetadataClient, WebsiteCmsOnboardingLogoMetadataClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<OnboardingLogoMetadataWorkerOptions>>().Value;
            httpClient.BaseAddress = new Uri(options.ResolveWebsiteCmsBaseUrl(), UriKind.Absolute);
        });
        services.AddHttpClient<IOnboardingAdminInviteClient, IdentityServiceOnboardingAdminInviteClient>((serviceProvider, httpClient) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<OnboardingAdminInviteWorkerOptions>>().Value;
            httpClient.BaseAddress = new Uri(options.ResolveIdentityServiceBaseUrl(), UriKind.Absolute);
        });
        services.AddHostedService<SslIssuanceBackgroundWorker>();
        services.AddHostedService<SslRenewalScheduler>();
        services.AddHostedService<OnboardingCustomDomainWorker>();
        services.AddHostedService<OnboardingTemplateApplyWorker>();
        services.AddHostedService<OnboardingLogoMetadataWorker>();
        services.AddHostedService<OnboardingAdminInviteWorker>();

        RegisterDapperTypeHandlersOnce();

        return services;
    }

    /// <summary>
    /// Đăng ký các Dapper type handler dùng chung cho Tenant Service đúng một lần per process.
    /// </summary>
    /// <remarks>
    /// Npgsql 6+ trả `timestamptz` về `DateTime` (Kind=Utc) thay vì `DateTimeOffset`, gây
    /// `InvalidCastException` khi Dapper map vào row record dùng `DateTimeOffset`. Handler bridge
    /// được đăng ký ở tầng tĩnh của Dapper nên cần guard để tránh đăng ký trùng khi DI chạy lại
    /// trong test host hoặc reload configuration.
    /// </remarks>
    private static void RegisterDapperTypeHandlersOnce()
    {
        if (Interlocked.Exchange(ref _dapperTypeHandlersRegistered, 1) == 1)
        {
            return;
        }

        SqlMapper.AddTypeHandler(new DateTimeOffsetTypeHandler());
    }
}
