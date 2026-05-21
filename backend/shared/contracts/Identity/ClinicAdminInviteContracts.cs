namespace ClinicSaaS.Contracts.Identity;

/// <summary>
/// Request Owner Super Admin tạo lời mời Clinic Admin đầu tiên cho tenant.
/// </summary>
/// <param name="Email">Email Clinic Admin cần mời vào tenant.</param>
/// <param name="RequestedBy">Actor Owner Super Admin tạo lời mời, dùng cho audit.</param>
/// <param name="Reason">Lý do nghiệp vụ khi tạo lời mời Clinic Admin.</param>
public sealed record OwnerClinicAdminInviteRequest(
    string Email,
    string RequestedBy,
    string Reason);

/// <summary>
/// Response contract-stub sau khi Identity Service chấp nhận yêu cầu tạo lời mời Clinic Admin.
/// </summary>
/// <param name="InviteId">Định danh lời mời để worker/onboarding audit có thể đối chiếu.</param>
/// <param name="TenantId">Tenant nhận lời mời Clinic Admin.</param>
/// <param name="Email">Email Clinic Admin đã được chuẩn hóa.</param>
/// <param name="Status">Trạng thái xử lý hiện tại, ví dụ accepted-stub khi chưa có provider gửi email.</param>
/// <param name="RequestedBy">Actor Owner Super Admin tạo lời mời.</param>
/// <param name="Reason">Lý do audit đi kèm yêu cầu tạo lời mời.</param>
/// <param name="CreatedAtUtc">Thời điểm Identity Service nhận lời mời theo UTC.</param>
/// <param name="Source">Nguồn dữ liệu contract, hiện là contract-stub cho provider-free flow.</param>
/// <param name="ProvisionedUserId">Định danh user pending đã được provision cho Clinic Admin.</param>
public sealed record OwnerClinicAdminInviteResponse(
    Guid InviteId,
    Guid TenantId,
    string Email,
    string Status,
    string RequestedBy,
    string Reason,
    DateTimeOffset CreatedAtUtc,
    string Source,
    Guid ProvisionedUserId);
