using ClinicSaaS.BuildingBlocks.Results;

namespace TenantService.Application.Domains;

/// <summary>
/// Factory loi nghiep vu cho Domain DNS/SSL API trong Tenant Service.
/// </summary>
public static class TenantDomainOperationErrors
{
    /// <summary>
    /// Tao loi validation cho tenant/domain id khong hop le.
    /// </summary>
    /// <param name="details">Danh sach loi theo field request.</param>
    /// <returns>Error de API layer map sang 400.</returns>
    public static Error Validation(IReadOnlyDictionary<string, string[]> details)
        => new("domains.validation", "Domain DNS/SSL request is invalid.", details);

    /// <summary>
    /// Tao loi khong tim thay tenant.
    /// </summary>
    /// <param name="tenantId">Tenant id caller dang truy van.</param>
    /// <returns>Error de API layer map sang 404.</returns>
    public static Error TenantNotFound(Guid tenantId)
        => new("domains.not_found", $"Tenant '{tenantId}' was not found.");

    /// <summary>
    /// Tao loi domain/tenant ton tai nhung khong du dieu kien public website.
    /// </summary>
    /// <returns>Error de API layer map sang 403.</returns>
    public static Error PublicDomainForbidden()
        => new("domains.forbidden", "Domain is not available for public website resolution.");

    /// <summary>
    /// Tao loi domain public khong tim thay trong registry.
    /// </summary>
    /// <returns>Error de API layer map sang 404.</returns>
    public static Error PublicDomainNotFound()
        => new("domains.not_found", "Domain was not found.");

    /// <summary>
    /// Tao loi domain da duoc dang ky trong registry.
    /// </summary>
    /// <param name="field">Field request gay conflict.</param>
    /// <param name="message">Thong diep an toan cho client.</param>
    /// <returns>Error de API layer map sang 409.</returns>
    public static Error Conflict(string field, string message)
        => new("domains.conflict", message, new Dictionary<string, string[]>
        {
            [field] = [message]
        });

    /// <summary>
    /// Tao loi khong tim thay domain trong tenant.
    /// </summary>
    /// <param name="domainId">Domain id caller dang truy van.</param>
    /// <returns>Error de API layer map sang 404.</returns>
    public static Error DomainNotFound(Guid domainId)
        => new("domains.not_found", $"Domain '{domainId}' was not found for this tenant.");
}
