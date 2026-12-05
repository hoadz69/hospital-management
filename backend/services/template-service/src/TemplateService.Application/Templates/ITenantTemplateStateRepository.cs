using ClinicSaaS.Contracts.Templates;

namespace TemplateService.Application.Templates;

/// <summary>
/// Port lưu và đọc trạng thái template active do Template Service sở hữu.
/// </summary>
public interface ITenantTemplateStateRepository
{
    /// <summary>
    /// Upsert template active cho tenant sau khi apply hợp lệ.
    /// </summary>
    /// <param name="tenantId">Tenant nhận template active.</param>
    /// <param name="templateKey">Khóa template đã apply.</param>
    /// <param name="mode">Mode apply: full, style-only hoặc content-only.</param>
    /// <param name="appliedBy">Actor thực hiện apply nếu có.</param>
    /// <param name="reason">Lý do audit khi Owner apply; có thể null với Clinic Admin tenant-scoped.</param>
    /// <param name="cancellationToken">Token hủy thao tác từ request hiện tại.</param>
    /// <returns>Response apply đã persist để trả cho API caller.</returns>
    Task<TemplateApplyResponse> UpsertActiveTemplateAsync(
        Guid tenantId,
        string templateKey,
        string mode,
        string? appliedBy,
        string? reason,
        CancellationToken cancellationToken);

    /// <summary>
    /// Đọc template active hiện tại của một tenant.
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc trạng thái template active.</param>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Template active nếu tenant đã từng apply; null nếu chưa có trạng thái.</returns>
    Task<ActiveTemplateResponse?> GetActiveTemplateAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>
    /// Đếm số lượng tenant đang áp dụng từng khóa template trên toàn hệ thống.
    /// </summary>
    /// <param name="cancellationToken">Token hủy truy vấn từ request hiện tại.</param>
    /// <returns>Từ điển ánh xạ khóa template sang số lượng tenant đang áp dụng.</returns>
    Task<IReadOnlyDictionary<string, int>> GetActiveTemplateCountsByKeyAsync(CancellationToken cancellationToken);
}
