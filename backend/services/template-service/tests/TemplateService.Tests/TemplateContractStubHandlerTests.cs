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
        var handler = new TemplateContractStubHandler(new TenantContextAccessor());

        var result = handler.ListTemplates();

        Assert.NotEmpty(result.Items);
    }

    /// <summary>
    /// Xác nhận mode apply không hợp lệ trả lỗi validation rõ.
    /// </summary>
    [Fact]
    public void ApplyTemplate_InvalidMode_ReturnsValidation()
    {
        var tenantId = Guid.NewGuid();
        var accessor = new TenantContextAccessor();
        accessor.SetCurrent(new TenantContext(tenantId.ToString(), "test"));
        var handler = new TemplateContractStubHandler(accessor);

        var result = handler.ApplyTemplate(tenantId, new ApplyTemplateRequest("dental", "bad-mode", "tester"));

        Assert.False(result.IsSuccess);
        Assert.Equal("templates.validation", result.Error.Code);
    }

    /// <summary>
    /// Xác nhận Owner Super Admin có contract riêng để apply template cho tenant mà không cần giả lập Clinic Admin.
    /// </summary>
    [Fact]
    public void ApplyTemplateAsOwner_ValidRequest_ReturnsOwnerAcceptedStatus()
    {
        var tenantId = Guid.NewGuid();
        var handler = new TemplateContractStubHandler(new TenantContextAccessor());

        var result = handler.ApplyTemplateAsOwner(
            tenantId,
            new OwnerApplyTemplateRequest("dental", "full", "Khoi tao onboarding", "owner@clinic.local"));

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.Equal("dental", result.Value.TemplateKey);
        Assert.Equal("accepted-owner-stub", result.Value.Status);
        Assert.Equal("owner@clinic.local", result.Value.AppliedBy);
    }

    /// <summary>
    /// Xác nhận Owner apply vẫn bắt buộc lý do audit trước khi worker onboarding gọi contract này.
    /// </summary>
    [Fact]
    public void ApplyTemplateAsOwner_MissingReason_ReturnsValidation()
    {
        var tenantId = Guid.NewGuid();
        var handler = new TemplateContractStubHandler(new TenantContextAccessor());

        var result = handler.ApplyTemplateAsOwner(
            tenantId,
            new OwnerApplyTemplateRequest("dental", "full", " ", "owner@clinic.local"));

        Assert.False(result.IsSuccess);
        Assert.Equal("templates.validation", result.Error.Code);
        Assert.Contains("reason", result.Error.Details!.Keys);
    }
}
