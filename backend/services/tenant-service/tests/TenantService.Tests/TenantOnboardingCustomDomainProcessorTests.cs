using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho processor xử lý operation-intent custom-domain trong Tenant Service.
/// </summary>
public sealed class TenantOnboardingCustomDomainProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_NoQueuedOperation_ReturnsFalseWithoutRegisteringDomain()
    {
        var repository = new RecordingTenantOnboardingOperationRepository();
        var customDomainClient = new RecordingCustomDomainClient();
        var processor = new TenantOnboardingCustomDomainProcessor(repository, customDomainClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(0, customDomainClient.CallCount);
    }

    [Fact]
    public async Task ProcessNextAsync_CustomDomainAccepted_MarksOperationCompleted()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "portal.example.local"));
        var customDomainClient = new RecordingCustomDomainClient(
            OnboardingCustomDomainClientResult.Success());
        var processor = new TenantOnboardingCustomDomainProcessor(repository, customDomainClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, customDomainClient.LastItem!.OperationId);
        Assert.Equal("portal.example.local", customDomainClient.LastItem.CustomDomainName);
        Assert.Equal(operationId, repository.CompletedOperationId);
        Assert.Null(repository.FailedOperationId);
    }

    [Fact]
    public async Task ProcessNextAsync_CustomDomainRejected_MarksOperationFailedWithSafeError()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "taken.example.local"));
        var customDomainClient = new RecordingCustomDomainClient(
            OnboardingCustomDomainClientResult.Failure(
                "custom_domain.register.domains.conflict",
                "Domain name is already registered."));
        var processor = new TenantOnboardingCustomDomainProcessor(repository, customDomainClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, repository.FailedOperationId);
        Assert.Equal("custom_domain.register.domains.conflict", repository.FailedErrorCode);
        Assert.Equal("Domain name is already registered.", repository.FailedErrorMessage);
        Assert.Null(repository.CompletedOperationId);
    }

    private static TenantOnboardingCustomDomainWorkItem CreateWorkItem(Guid operationId, string domainName)
    {
        return new TenantOnboardingCustomDomainWorkItem(
            operationId,
            Guid.NewGuid(),
            domainName,
            "owner@clinic.local",
            "Gan custom domain khi onboarding");
    }

    private sealed class RecordingTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly TenantOnboardingCustomDomainWorkItem? _workItem;

        public RecordingTenantOnboardingOperationRepository(TenantOnboardingCustomDomainWorkItem? workItem = null)
        {
            _workItem = workItem;
        }

        public Guid? CompletedOperationId { get; private set; }

        public Guid? FailedOperationId { get; private set; }

        public string? FailedErrorCode { get; private set; }

        public string? FailedErrorMessage { get; private set; }

        public Task<TenantOnboardingOperationResponse> CreateAsync(
            TenantOnboardingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Processor test does not create onboarding operations.");
        }

        public Task<IReadOnlyCollection<TenantOnboardingOperationResponse>> ListAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Processor test does not list onboarding operations.");
        }

        public Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Custom domain processor test does not claim template-apply operations.");
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_workItem);
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Custom domain processor test does not claim logo-upload operations.");
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Custom domain processor test does not claim admin-invite operations.");
        }

        public Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken)
        {
            CompletedOperationId = operationId;
            return Task.CompletedTask;
        }

        public Task MarkFailedAsync(
            Guid operationId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            FailedOperationId = operationId;
            FailedErrorCode = errorCode;
            FailedErrorMessage = errorMessage;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingCustomDomainClient : IOnboardingCustomDomainClient
    {
        private readonly OnboardingCustomDomainClientResult _result;

        public RecordingCustomDomainClient(OnboardingCustomDomainClientResult? result = null)
        {
            _result = result ?? OnboardingCustomDomainClientResult.Success();
        }

        public int CallCount { get; private set; }

        public TenantOnboardingCustomDomainWorkItem? LastItem { get; private set; }

        public Task<OnboardingCustomDomainClientResult> RegisterCustomDomainAsync(
            TenantOnboardingCustomDomainWorkItem item,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastItem = item;
            return Task.FromResult(_result);
        }
    }
}
