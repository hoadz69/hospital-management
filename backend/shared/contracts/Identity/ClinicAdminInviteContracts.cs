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

/// <summary>
/// Request Clinic Admin dùng token từ email invite để đặt mật khẩu lần đầu.
/// </summary>
/// <param name="TokenId">Định danh token đặt mật khẩu được nhúng trong link invite.</param>
/// <param name="Token">Raw token chỉ xuất hiện trong link/email và không được lưu plaintext trong database.</param>
/// <param name="NewPassword">Mật khẩu mới mà Clinic Admin muốn thiết lập.</param>
public sealed record CompletePasswordSetupRequest(
    Guid TokenId,
    string Token,
    string NewPassword);

/// <summary>
/// Response sau khi Identity Service hoàn tất đặt mật khẩu và kích hoạt user pending.
/// </summary>
/// <param name="TenantId">Tenant mà user Clinic Admin thuộc về.</param>
/// <param name="UserId">Định danh user Identity đã được kích hoạt.</param>
/// <param name="Status">Trạng thái user sau khi hoàn tất, kỳ vọng là active.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model từ PostgreSQL Identity.</param>
public sealed record CompletePasswordSetupResponse(
    Guid TenantId,
    Guid UserId,
    string Status,
    string Source);
