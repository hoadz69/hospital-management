using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Templates;
using TemplateService.Application.Templates;
using Xunit;

namespace TemplateService.Tests;

/// <summary>
/// Unit test nhỏ cho contract/stub handler của Template Service.
/// </summary>
public sealed class TemplateContractStubHandlerTests
{
    /// <summary>
    /// Xác nhận registry dummy có ít nhất một template để FE Wave A ghép card.
    /// </summary>
    [Fact]
    public void ListTemplates_ReturnsRegistryItems()
    {
        var handler = new TemplateContractStubHandler(new TenantContextAccessor(), new FakeTenantTemplateStateRepository());

        var result = handler.ListTemplates();

        Assert.NotEmpty(result.Items);
        Assert.Equal("dental", result.Items[0].TemplateKey);
    }

    /// <summary>
    /// Xác nhận GetTemplate và ApplyTemplateAsOwner chấp nhận cả V3 template key ngoài legacy key.
    /// </summary>
    [Fact]
    public async Task V3TemplateKeys_AreSupportedByGetAndApply()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantTemplateStateRepository();
        var handler = new TemplateContractStubHandler(new TenantContextAccessor(), repository);

        var detailResult = handler.GetTemplate("dental-smile-v3");
        Assert.True(detailResult.IsSuccess);
        Assert.Equal("dental-smile-v3", detailResult.Value!.TemplateKey);

        var applyResult = await handler.ApplyTemplateAsOwnerAsync(
            tenantId,
            new OwnerApplyTemplateRequest("happy-kids-v3", "style-only", "Khoi tao V3", "owner@clinic.local"),
            CancellationToken.None);

        Assert.True(applyResult.IsSuccess);
        Assert.Equal("happy-kids-v3", applyResult.Value!.TemplateKey);
        Assert.Equal("happy-kids-v3", repository.LastUpsert!.TemplateKey);
    }

    /// <summary>
    /// Xác nhận mode apply không hợp lệ trả lỗi validation rõ.
    /// </summary>
    [Fact]
    public async Task ApplyTemplate_InvalidMode_ReturnsValidation()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var handler = new TemplateContractStubHandler(accessor, new FakeTenantTemplateStateRepository());

        var result = await handler.ApplyTemplateAsync(
            tenantId,
            new ApplyTemplateRequest("dental", "bad-mode", "tester"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("templates.validation", result.Error.Code);
    }

    /// <summary>
    /// Xác nhận Owner Super Admin có contract riêng để apply template cho tenant mà không cần giả lập Clinic Admin.
    /// </summary>
    [Fact]
    public async Task ApplyTemplateAsOwner_ValidRequest_PersistsActiveTemplateAndReturnsAppliedStatus()
    {
        var tenantId = Guid.NewGuid();
        var repository = new FakeTenantTemplateStateRepository();
        var handler = new TemplateContractStubHandler(new TenantContextAccessor(), repository);

        var result = await handler.ApplyTemplateAsOwnerAsync(
            tenantId,
            new OwnerApplyTemplateRequest("dental", "full", "Khoi tao onboarding", "owner@clinic.local"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("dental", result.Value.TemplateKey);
        Assert.Equal("applied", result.Value.Status);
        Assert.Equal("owner@clinic.local", result.Value.AppliedBy);
        Assert.Equal(tenantId, repository.LastUpsert!.TenantId);
        Assert.Equal("Khoi tao onboarding", repository.LastUpsert.Reason);
    }

    /// <summary>
    /// Xác nhận Owner apply vẫn bắt buộc lý do audit trước khi worker onboarding gọi contract này.
    /// </summary>
    [Fact]
    public async Task ApplyTemplateAsOwner_MissingReason_ReturnsValidation()
    {
        var tenantId = Guid.NewGuid();
        var handler = new TemplateContractStubHandler(new TenantContextAccessor(), new FakeTenantTemplateStateRepository());

        var result = await handler.ApplyTemplateAsOwnerAsync(
            tenantId,
            new OwnerApplyTemplateRequest("dental", "full", " ", "owner@clinic.local"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("templates.validation", result.Error.Code);
        Assert.Contains("reason", result.Error.Details!.Keys);
    }

    /// <summary>
    /// Xác nhận GET active template đọc trạng thái đã persist thay vì trả dummy hardcoded.
    /// </summary>
    [Fact]
    public async Task GetActiveTemplate_PersistedRow_ReturnsRepositoryState()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var appliedAt = DateTimeOffset.UtcNow.AddMinutes(-10);
        var repository = new FakeTenantTemplateStateRepository
        {
            ActiveTemplate = new ActiveTemplateResponse(tenantId, "general", "content-only", appliedAt)
        };
        var handler = new TemplateContractStubHandler(accessor, repository);

        var result = await handler.GetActiveTemplateAsync(tenantId, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("general", result.Value!.TemplateKey);
        Assert.Equal("content-only", result.Value.Mode);
        Assert.Equal(appliedAt, result.Value.AppliedAtUtc);
    }

    /// <summary>
    /// Xác nhận tenant chưa có active template không bị che bởi dữ liệu dummy.
    /// </summary>
    [Fact]
    public async Task GetActiveTemplate_MissingRow_ReturnsNotFound()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var handler = new TemplateContractStubHandler(accessor, new FakeTenantTemplateStateRepository());

        var result = await handler.GetActiveTemplateAsync(tenantId, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("templates.not_found", result.Error.Code);
    }

    private sealed class FakeTenantTemplateStateRepository : ITenantTemplateStateRepository
    {
        public ActiveTemplateResponse? ActiveTemplate { get; init; }

        public TemplateApplyUpsert? LastUpsert { get; private set; }

        public Task<TemplateApplyResponse> UpsertActiveTemplateAsync(
            Guid tenantId,
            string templateKey,
            string mode,
            string? appliedBy,
            string? reason,
            CancellationToken cancellationToken)
        {
            LastUpsert = new TemplateApplyUpsert(tenantId, templateKey, mode, appliedBy, reason);
            return Task.FromResult(new TemplateApplyResponse(
                tenantId,
                templateKey,
                mode,
                DateTimeOffset.UtcNow,
                appliedBy,
                "applied"));
        }

        public Task<ActiveTemplateResponse?> GetActiveTemplateAsync(
            Guid tenantId,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(ActiveTemplate?.TenantId == tenantId ? ActiveTemplate : null);
        }

        public Task<IReadOnlyDictionary<string, int>> GetActiveTemplateCountsByKeyAsync(
            CancellationToken cancellationToken)
        {
            return Task.FromResult<IReadOnlyDictionary<string, int>>(
                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase));
        }
    }

    private sealed record TemplateApplyUpsert(
        Guid TenantId,
        string TemplateKey,
        string Mode,
        string? AppliedBy,
        string? Reason);
}
