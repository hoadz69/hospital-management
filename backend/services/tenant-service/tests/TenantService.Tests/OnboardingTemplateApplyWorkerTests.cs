using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TenantService.Application.Onboarding;
using TenantService.Infrastructure.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho hosted worker xử lý template-apply qua scoped processor.
/// </summary>
public sealed class OnboardingTemplateApplyWorkerTests
{
    [Fact]
    public async Task ProcessOneAsync_UsesScopedProcessorWithConfiguredLease()
    {
        var processor = new RecordingProcessor();
        var services = new ServiceCollection();
        services.AddSingleton<TenantOnboardingTemplateApplyProcessor>(processor);
        await using var provider = services.BuildServiceProvider();
        var options = new OnboardingTemplateApplyWorkerOptions
        {
            ProcessingLease = TimeSpan.FromMinutes(7)
        };
        var worker = new OnboardingTemplateApplyWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<OnboardingTemplateApplyWorker>.Instance);

        var processed = await worker.ProcessOneAsync(CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(TimeSpan.FromMinutes(7), processor.LastProcessingLease);
    }

    private sealed class RecordingProcessor : TenantOnboardingTemplateApplyProcessor
    {
        public RecordingProcessor()
            : base(new NoopRepository(), new NoopTemplateClient())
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

    private sealed class NoopTemplateClient : IOnboardingTemplateApplyClient
    {
        public Task<OnboardingTemplateApplyClientResult> ApplyTemplateAsync(
            TenantOnboardingTemplateApplyWorkItem item,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
