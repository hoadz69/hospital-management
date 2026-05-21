using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho processor xử lý operation-intent admin-invite trong Tenant Service.
/// </summary>
public sealed class TenantOnboardingAdminInviteProcessorTests
{
    [Fact]
    public async Task ProcessNextAsync_NoQueuedOperation_ReturnsFalseWithoutCallingIdentity()
    {
        var repository = new RecordingTenantOnboardingOperationRepository();
        var inviteClient = new RecordingAdminInviteClient();
        var processor = new TenantOnboardingAdminInviteProcessor(repository, inviteClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.False(processed);
        Assert.Equal(0, inviteClient.CallCount);
    }

    [Fact]
    public async Task ProcessNextAsync_IdentityAccepted_MarksOperationCompleted()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "admin@clinic.local"));
        var inviteClient = new RecordingAdminInviteClient(OnboardingAdminInviteClientResult.Success());
        var processor = new TenantOnboardingAdminInviteProcessor(repository, inviteClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, inviteClient.LastItem!.OperationId);
        Assert.Equal("admin@clinic.local", inviteClient.LastItem.InviteEmail);
        Assert.Equal(operationId, repository.CompletedOperationId);
        Assert.Null(repository.FailedOperationId);
    }

    [Fact]
    public async Task ProcessNextAsync_IdentityRejected_MarksOperationFailedWithSafeError()
    {
        var operationId = Guid.NewGuid();
        var repository = new RecordingTenantOnboardingOperationRepository(
            CreateWorkItem(operationId, "admin@clinic.local"));
        var inviteClient = new RecordingAdminInviteClient(
            OnboardingAdminInviteClientResult.Failure(
                "admin_invite.identity.http_409",
                "Identity clinic admin invite returned 409."));
        var processor = new TenantOnboardingAdminInviteProcessor(repository, inviteClient);

        var processed = await processor.ProcessNextAsync(TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.True(processed);
        Assert.Equal(operationId, repository.FailedOperationId);
        Assert.Equal("admin_invite.identity.http_409", repository.FailedErrorCode);
        Assert.Equal("Identity clinic admin invite returned 409.", repository.FailedErrorMessage);
        Assert.Null(repository.CompletedOperationId);
    }

    private static TenantOnboardingAdminInviteWorkItem CreateWorkItem(Guid operationId, string inviteEmail)
    {
        return new TenantOnboardingAdminInviteWorkItem(
            operationId,
            Guid.NewGuid(),
            inviteEmail,
            "owner@clinic.local",
            "Moi Clinic Admin dau tien");
    }

    private sealed class RecordingTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly TenantOnboardingAdminInviteWorkItem? _workItem;

        public RecordingTenantOnboardingOperationRepository(TenantOnboardingAdminInviteWorkItem? workItem = null)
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
            throw new NotSupportedException("Admin invite processor test does not claim template-apply operations.");
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Admin invite processor test does not claim custom-domain operations.");
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Admin invite processor test does not claim logo-upload operations.");
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(_workItem);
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

    private sealed class RecordingAdminInviteClient : IOnboardingAdminInviteClient
    {
        private readonly OnboardingAdminInviteClientResult _result;

        public RecordingAdminInviteClient(OnboardingAdminInviteClientResult? result = null)
        {
            _result = result ?? OnboardingAdminInviteClientResult.Success();
        }

        public int CallCount { get; private set; }

        public TenantOnboardingAdminInviteWorkItem? LastItem { get; private set; }

        public Task<OnboardingAdminInviteClientResult> CreateInviteAsync(
            TenantOnboardingAdminInviteWorkItem item,
            CancellationToken cancellationToken)
        {
            CallCount++;
            LastItem = item;
            return Task.FromResult(_result);
        }
    }
}
