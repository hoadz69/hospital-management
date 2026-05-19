using ClinicSaaS.BuildingBlocks.Results;

namespace DomainService.Application.Domains;

/// <summary>
/// Các lỗi contract ổn định để API layer map sang ProblemDetails rõ ràng.
/// </summary>
public static class DomainContractErrors
{
    /// <summary>
    /// Lỗi tenant context không khớp tenant trên route.
    /// </summary>
    public static Error TenantMismatch { get; } = new(
        "domains.tenant_mismatch",
        "Tenant context does not match the tenant route parameter.");

    /// <summary>
    /// Lỗi domain không tồn tại trong stub.
    /// </summary>
    public static Error NotFound { get; } = new(
        "domains.not_found",
        "Domain was not found.");

    /// <summary>
    /// Lá»—i domain/tenant ton tai nhung khong du dieu kien public.
    /// </summary>
    /// <param name="message">Thong diep an toan de tra ve caller.</param>
    /// <returns>Loi forbidden de API layer map sang 403.</returns>
    public static Error Forbidden(string message) => new(
        "domains.forbidden",
        message);

    /// <summary>
    /// Loi khi Tenant Service resolver khong san sang hoac tra payload khong doc duoc.
    /// </summary>
    public static Error UpstreamUnavailable { get; } = new(
        "domains.upstream_unavailable",
        "Tenant domain resolver is unavailable.");

    /// <summary>
    /// Tạo lỗi validation theo field.
    /// </summary>
    /// <param name="field">Field request bị lỗi.</param>
    /// <param name="message">Thông điệp lỗi an toàn.</param>
    /// <returns>Lỗi validation chứa field tương ứng.</returns>
    public static Error Validation(string field, string message) => new(
        "domains.validation",
        message,
        new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>
    /// Tạo lỗi conflict theo field.
    /// </summary>
    /// <param name="field">Field request bị conflict.</param>
    /// <param name="message">Thông điệp lỗi an toàn.</param>
    /// <returns>Lỗi conflict chứa field tương ứng.</returns>
    public static Error Conflict(string field, string message) => new(
        "domains.conflict",
        message,
        new Dictionary<string, string[]> { [field] = [message] });
}
