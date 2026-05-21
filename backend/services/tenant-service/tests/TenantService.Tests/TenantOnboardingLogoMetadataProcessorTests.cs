using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho processor xử lý operation-intent logo-upload trong Tenant Service.
/// </summary>
public sealed class TenantOnboardingLogoMetadataProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_NoQueuedOperation_ReturnsFalseWithoutCallingWebsiteCms()
    {
        var repository = new RecordingTenantOnboardingOperationRepository();
        var logoClient = new RecordingLogoMetadataClient();
        var processor = new TenantOnboardingLogoMetadataProcessor(repository, logoClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(0, logoClient.CallCount);
    }

    [Fact]
    public async Task ProcessNextAsync_WebsiteCmsAccepted_MarksOperationCompleted()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "logo.png"));
        var logoClient = new RecordingLogoMetadataClient(OnboardingLogoMetadataClientResult.Success());
        var processor = new TenantOnboardingLogoMetadataProcessor(repository, logoClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, logoClient.LastItem!.OperationId);
        Assert.Equal("logo.png", logoClient.LastItem.LogoFileName);
        Assert.Equal(operationId, repository.CompletedOperationId);
        Assert.Null(repository.FailedOperationId);
    }

    [Fact]
    public async Task ProcessNextAsync_WebsiteCmsRejected_MarksOperationFailedWithSafeError()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "logo.png"));
        var logoClient = new RecordingLogoMetadataClient(
            OnboardingLogoMetadataClientResult.Failure(
                "logo.metadata.website_cms.put.http_409",
                "Website CMS logo metadata put returned 409."));
        var processor = new TenantOnboardingLogoMetadataProcessor(repository, logoClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, repository.FailedOperationId);
        Assert.Equal("logo.metadata.website_cms.put.http_409", repository.FailedErrorCode);
        Assert.Equal("Website CMS logo metadata put returned 409.", repository.FailedErrorMessage);
        Assert.Null(repository.CompletedOperationId);
    }

    private static TenantOnboardingLogoMetadataWorkItem CreateWorkItem(Guid operationId, string logoFileName)
    {
        return new TenantOnboardingLogoMetadataWorkItem(
            operationId,
            Guid.NewGuid(),
            logoFileName,
            "owner@clinic.local",
            "Gan logo khi onboarding");
    }

    private sealed class RecordingTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly TenantOnboardingLogoMetadataWorkItem? _workItem;

        public RecordingTenantOnboardingOperationRepository(TenantOnboardingLogoMetadataWorkItem? workItem = null)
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
            throw new NotSupportedException("Logo metadata processor test does not claim template-apply operations.");
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Logo metadata processor test does not claim custom-domain operations.");
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_workItem);
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Logo metadata processor test does not claim admin-invite operations.");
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

    private sealed class RecordingLogoMetadataClient : IOnboardingLogoMetadataClient
    {
        private readonly OnboardingLogoMetadataClientResult _result;

        public RecordingLogoMetadataClient(OnboardingLogoMetadataClientResult? result = null)
        {
            _result = result ?? OnboardingLogoMetadataClientResult.Success();
        }

        public int CallCount { get; private set; }

        public TenantOnboardingLogoMetadataWorkItem? LastItem { get; private set; }

        public Task<OnboardingLogoMetadataClientResult> SyncLogoMetadataAsync(
            TenantOnboardingLogoMetadataWorkItem item,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastItem = item;
            return Task.FromResult(_result);
        }
    }
}
