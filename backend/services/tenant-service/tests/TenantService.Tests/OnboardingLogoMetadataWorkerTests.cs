using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TenantService.Application;
using TenantService.Application.Onboarding;
using TenantService.Infrastructure.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho hosted worker xử lý logo-upload metadata qua scoped processor.
/// </summary>
public sealed class OnboardingLogoMetadataWorkerTests
{
    [Fact]
    public async Task ProcessOneAsync_UsesScopedProcessorWithConfiguredLease()
    {
        var processor = new RecordingProcessor();
        var services = new ServiceCollection();
        services.AddSingleton<TenantOnboardingLogoMetadataProcessor>(processor);
        await using var provider = services.BuildServiceProvider();
        var options = new OnboardingLogoMetadataWorkerOptions
        {
            ProcessingLease = TimeSpan.FromMinutes(9)
        };
        var worker = new OnboardingLogoMetadataWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<OnboardingLogoMetadataWorker>.Instance);

        var processed = await worker.ProcessOneAsync(CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(TimeSpan.FromMinutes(9), processor.LastProcessingLease);
    }

    [Fact]
    public void AddTenantServiceApplication_RegistersLogoMetadataProcessor()
    {
        var services = new ServiceCollection();
        services.AddTenantServiceApplication();
        services.AddSingleton<ITenantOnboardingOperationRepository, NoopRepository>();
        services.AddSingleton<IOnboardingLogoMetadataClient, NoopLogoClient>();
        using var provider = services.BuildServiceProvider();

        var processor = provider.GetRequiredService<TenantOnboardingLogoMetadataProcessor>();

        Assert.NotNull(processor);
    }

    [Fact]
    public void BuildLogoUrl_UsesSafeTenantScopedPath()
    {
        var tenantId = Guid.Parse("aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb");
        var options = new OnboardingLogoMetadataWorkerOptions
        {
            LogoUrlPrefix = "/assets/tenants"
        };

        var url = options.BuildLogoUrl(tenantId, "logo file.png");

        Assert.Equal("/assets/tenants/aaaaaaaa-1111-4222-8333-bbbbbbbbbbbb/logos/logo%20file.png", url);
    }

    [Theory]
    [InlineData("../logo.png")]
    [InlineData("<logo>.png")]
    [InlineData("${LOGO_FILE}")]
    public void BuildLogoUrl_RejectsUnsafeFileName(string logoFileName)
    {
        var options = new OnboardingLogoMetadataWorkerOptions();

        var error = Assert.Throws<InvalidOperationException>(
            () => options.BuildLogoUrl(Guid.NewGuid(), logoFileName));

        Assert.Contains("Logo file name", error.Message, StringComparison.Ordinal);
    }

    private sealed class RecordingProcessor : TenantOnboardingLogoMetadataProcessor
    {
        public RecordingProcessor()
            : base(new NoopRepository(), new NoopLogoClient())
        {
        }

        public TimeSpan? LastProcessingLease { get; private set; }

        public override Task<bool> ProcessNextAsync(TimeSpan processingLease, CancellationToken cancellationToken)
        {
            LastProcessingLease = processingLease;
            return Task.FromResult(true);
        }
    }

    private sealed class NoopRepository : ITenantOnboardingOperationRepository
    {
        public Task<ClinicSaaS.Contracts.Tenancy.TenantOnboardingOperationResponse> CreateAsync(
            TenantOnboardingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<IReadOnlyCollection<ClinicSaaS.Contracts.Tenancy.TenantOnboardingOperationResponse>> ListAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task MarkFailedAsync(
            Guid operationId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class NoopLogoClient : IOnboardingLogoMetadataClient
    {
        public Task<OnboardingLogoMetadataClientResult> SyncLogoMetadataAsync(
            TenantOnboardingLogoMetadataWorkItem item,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
