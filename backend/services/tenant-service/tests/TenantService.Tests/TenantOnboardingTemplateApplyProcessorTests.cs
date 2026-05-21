using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho processor xử lý operation-intent template-apply trong Tenant Service.
/// </summary>
public sealed class TenantOnboardingTemplateApplyProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_NoQueuedOperation_ReturnsFalseWithoutCallingTemplateService()
    {
        var repository = new RecordingTenantOnboardingOperationRepository();
        var templateClient = new RecordingTemplateApplyClient();
        var processor = new TenantOnboardingTemplateApplyProcessor(repository, templateClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(0, templateClient.CallCount);
    }

    [Fact]
    public async Task ProcessNextAsync_TemplateServiceAccepted_MarksOperationCompleted()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, templateId: "dental"));
        var templateClient = new RecordingTemplateApplyClient(
            OnboardingTemplateApplyClientResult.Success());
        var processor = new TenantOnboardingTemplateApplyProcessor(repository, templateClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, templateClient.LastItem!.OperationId);
        Assert.Equal("dental", templateClient.LastItem.TemplateId);
        Assert.Equal(operationId, repository.CompletedOperationId);
        Assert.Null(repository.FailedOperationId);
    }

    [Fact]
    public async Task ProcessNextAsync_TemplateServiceRejected_MarksOperationFailedWithSafeError()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, templateId: "unknown-template"));
        var templateClient = new RecordingTemplateApplyClient(
            OnboardingTemplateApplyClientResult.Failure(
                "template.apply.http_404",
                "Template Service owner apply returned 404."));
        var processor = new TenantOnboardingTemplateApplyProcessor(repository, templateClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, repository.FailedOperationId);
        Assert.Equal("template.apply.http_404", repository.FailedErrorCode);
        Assert.Equal("Template Service owner apply returned 404.", repository.FailedErrorMessage);
        Assert.Null(repository.CompletedOperationId);
    }

    private static TenantOnboardingTemplateApplyWorkItem CreateWorkItem(Guid operationId, string templateId)
    {
        return new TenantOnboardingTemplateApplyWorkItem(
            operationId,
            Guid.NewGuid(),
            templateId,
            "owner@clinic.local",
            "Khoi tao onboarding");
    }

    private sealed class RecordingTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly TenantOnboardingTemplateApplyWorkItem? _workItem;

        public RecordingTenantOnboardingOperationRepository(TenantOnboardingTemplateApplyWorkItem? workItem = null)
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
            return Task.FromResult(_workItem);
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Template apply processor test does not claim custom-domain operations.");
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Template apply processor test does not claim logo-upload operations.");
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Template apply processor test does not claim admin-invite operations.");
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

    private sealed class RecordingTemplateApplyClient : IOnboardingTemplateApplyClient
    {
        private readonly OnboardingTemplateApplyClientResult _result;

        public RecordingTemplateApplyClient(OnboardingTemplateApplyClientResult? result = null)
        {
            _result = result ?? OnboardingTemplateApplyClientResult.Success();
        }

        public int CallCount { get; private set; }

        public TenantOnboardingTemplateApplyWorkItem? LastItem { get; private set; }

        public Task<OnboardingTemplateApplyClientResult> ApplyTemplateAsync(
            TenantOnboardingTemplateApplyWorkItem item,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastItem = item;
            return Task.FromResult(_result);
        }
    }
}
