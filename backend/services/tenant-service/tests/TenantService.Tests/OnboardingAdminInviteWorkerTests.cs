using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TenantService.Application.Onboarding;
using TenantService.Infrastructure.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho hosted worker xử lý admin-invite qua scoped processor.
/// </summary>
public sealed class OnboardingAdminInviteWorkerTests
{
    [Fact]
    public async Task ProcessOneAsync_UsesScopedProcessorWithConfiguredLease()
    {
        var processor = new RecordingProcessor();
        var services = new ServiceCollection();
        services.AddSingleton<TenantOnboardingAdminInviteProcessor>(processor);
        await using var provider = services.BuildServiceProvider();
        var options = new OnboardingAdminInviteWorkerOptions
        {
            ProcessingLease = TimeSpan.FromMinutes(11)
        };
        var worker = new OnboardingAdminInviteWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<OnboardingAdminInviteWorker>.Instance);

        var processed = await worker.ProcessOneAsync(CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(TimeSpan.FromMinutes(11), processor.LastProcessingLease);
    }

    private sealed class RecordingProcessor : TenantOnboardingAdminInviteProcessor
    {
        public RecordingProcessor()
            : base(new NoopRepository(), new NoopInviteClient())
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

    private sealed class NoopInviteClient : IOnboardingAdminInviteClient
    {
        public Task<OnboardingAdminInviteClientResult> CreateInviteAsync(
            TenantOnboardingAdminInviteWorkItem item,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
