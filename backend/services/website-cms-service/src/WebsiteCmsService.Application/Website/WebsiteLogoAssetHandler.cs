using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.WebsiteCms;

namespace WebsiteCmsService.Application.Website;

/// <summary>
/// Handler Application kiểm tra tenant scope trước khi lưu logo public của Website CMS.
/// </summary>
public sealed class WebsiteLogoAssetHandler(
    ITenantContextAccessor tenantContextAccessor,
    IWebsiteLogoAssetStorage storage)
{
    /// <summary>
    /// Lưu logo public cho tenant sau khi xác nhận tenant route khớp security context.
    /// </summary>
    /// <param name="tenantId">Tenant trên route upload.</param>
    /// <param name="upload">Payload logo từ API endpoint.</param>
    /// <param name="cancellationToken">Token hủy thao tác lưu file.</param>
    /// <returns>Result chứa metadata logo đã lưu hoặc lỗi validation/tenant mismatch.</returns>
    public async Task<Result<WebsiteLogoAssetResponse>> UploadLogoAsync(
        Guid tenantId,
        WebsiteLogoAssetUpload? upload,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<WebsiteLogoAssetResponse>.Failure(scopeError);
        }

        if (upload is null)
        {
            return Result<WebsiteLogoAssetResponse>.Failure(
                WebsiteCmsContractErrors.Validation("file", "Logo file is required."));
        }

        try
        {
            var response = await storage.StoreLogoAsync(upload, cancellationToken);
            return Result<WebsiteLogoAssetResponse>.Success(response);
        }
        catch (InvalidOperationException ex)
        {
            return Result<WebsiteLogoAssetResponse>.Failure(
                WebsiteCmsContractErrors.Validation("file", ex.Message));
        }
    }

    private Error? ValidateTenantScope(Guid tenantId)
    {
        return string.Equals(
            tenantContextAccessor.Current.TenantId,
            tenantId.ToString(),
            StringComparison.OrdinalIgnoreCase)
            ? null
            : WebsiteCmsContractErrors.TenantMismatch;
    }
}
