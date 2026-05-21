using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Onboarding;
using Xunit;

namespace TenantService.Tests;

/// <summary>
/// Unit test cho handler ghi operation-intent onboarding cua Owner Admin.
/// </summary>
public sealed class TenantOnboardingOperationHandlerTests
{
    [Fact]
    public async Task RequestTemplateApplyAsync_ValidRequest_PersistsQueuedOperation()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var repository = new RecordingTenantOnboardingOperationRepository();
        var handler = new TenantOnboardingOperationHandler(repository);
        var request = new TenantOnboardingOperationRequest(
            "modern-clinic",
            null,
            null,
            null,
            "Ap dung template sau khi tenant duoc tao",
            "owner@clinic.local");

        var result = await handler.RequestTemplateApplyAsync(tenantId, request, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value!.OperationId);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("template-apply", result.Value.OperationType);
        Assert.Equal("queued", result.Value.Status);
        Assert.Equal("modern-clinic", repository.LastOperation!.TemplateId);
    }

    [Fact]
    public async Task RequestCustomDomainAsync_MissingDomain_ReturnsValidation()
    {
        var handler = new TenantOnboardingOperationHandler(new RecordingTenantOnboardingOperationRepository());
        var request = new TenantOnboardingOperationRequest(
            null,
            null,
            "",
            null,
            "Dang ky domain rieng",
            "owner@clinic.local");

        var result = await handler.RequestCustomDomainAsync(Guid.NewGuid(), request, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("onboarding.validation", result.Error.Code);
        Assert.Contains("customDomainName", result.Error.Details!.Keys);
    }

    [Fact]
    public async Task ListOperationRequestsAsync_ValidTenant_ReturnsOnlyRepositoryRows()
    {
        var tenantId = Guid.Parse("11111111-2222-4333-8444-555555555555");
        var operation = CreateOperation(tenantId, "admin-invite");
        var handler = new TenantOnboardingOperationHandler(
            new RecordingTenantOnboardingOperationRepository(operation));

        var result = await handler.ListOperationRequestsAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value!.Items);
        Assert.Equal(operation.OperationId, item.OperationId);
        Assert.Equal(tenantId, item.TenantId);
        Assert.Equal("admin-invite", item.OperationType);
    }

    private sealed class RecordingTenantOnboardingOperationRepository : ITenantOnboardingOperationRepository
    {
        private readonly TenantOnboardingOperationResponse? _existingOperation;

        public RecordingTenantOnboardingOperationRepository(TenantOnboardingOperationResponse? existingOperation = null)
        {
            _existingOperation = existingOperation;
        }

        public TenantOnboardingOperationCreateModel? LastOperation { get; private set; }

        public Task<TenantOnboardingOperationResponse> CreateAsync(
            TenantOnboardingOperationCreateModel operation,
            CancellationToken cancellationToken)
        {
            LastOperation = operation;
            return Task.FromResult(new TenantOnboardingOperationResponse(
                Guid.NewGuid(),
                operation.TenantId,
                operation.OperationType,
                "queued",
                operation.TemplateId,
                operation.LogoFileName,
                operation.CustomDomainName,
                operation.InviteEmail,
                operation.RequestedBy,
                operation.Reason,
                new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero)));
        }

        public Task<IReadOnlyCollection<TenantOnboardingOperationResponse>> ListAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            IReadOnlyCollection<TenantOnboardingOperationResponse> items =
                _existingOperation?.TenantId == tenantId
                    ? [_existingOperation]
                    : [];
            return Task.FromResult(items);
        }

        public Task<TenantOnboardingTemplateApplyWorkItem?> ClaimNextTemplateApplyAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not process template apply worker items.");
        }

        public Task<TenantOnboardingCustomDomainWorkItem?> ClaimNextCustomDomainAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not process custom-domain worker items.");
        }

        public Task<TenantOnboardingLogoMetadataWorkItem?> ClaimNextLogoUploadAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not process logo-upload worker items.");
        }

        public Task<TenantOnboardingAdminInviteWorkItem?> ClaimNextAdminInviteAsync(
            TimeSpan processingLease,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not process admin-invite worker items.");
        }

        public Task MarkCompletedAsync(Guid operationId, CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not complete worker items.");
        }

        public Task MarkFailedAsync(
            Guid operationId,
            string errorCode,
            string errorMessage,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException("Operation handler tests do not fail worker items.");
        }
    }

    private static TenantOnboardingOperationResponse CreateOperation(Guid tenantId, string operationType)
    {
        return new TenantOnboardingOperationResponse(
            Guid.Parse("dddddddd-1111-4222-8333-eeeeeeeeeeee"),
            tenantId,
            operationType,
            "queued",
            null,
            null,
            null,
            "admin@clinic.local",
            "owner@clinic.local",
            "Moi Clinic Admin",
            new DateTimeOffset(2026, 5, 21, 10, 0, 0, TimeSpan.Zero));
    }
}
