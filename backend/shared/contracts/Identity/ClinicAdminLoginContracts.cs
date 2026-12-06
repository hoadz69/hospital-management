namespace ClinicSaaS.Contracts.Identity;

/// <summary>
/// Request Clinic Admin đăng nhập bằng user đã kích hoạt sau invite/password setup.
/// </summary>
/// <param name="TenantId">Tenant mà Clinic Admin muốn đăng nhập.</param>
/// <param name="Email">Email Clinic Admin dùng để đối chiếu trong tenant.</param>
/// <param name="Password">Mật khẩu plaintext chỉ dùng trong request để kiểm tra hash, không được lưu.</param>
public sealed record ClinicAdminLoginRequest(
    Guid TenantId,
    string Email,
    string Password);

/// <summary>
/// Response provider-free sau khi Clinic Admin đăng nhập hợp lệ qua read model Identity.
/// </summary>
/// <param name="TenantId">Tenant mà Clinic Admin thuộc về.</param>
/// <param name="UserId">Định danh user Identity đã xác thực.</param>
/// <param name="Email">Email đã chuẩn hóa của user Identity.</param>
/// <param name="Role">Role tenant-scoped đã được xác nhận, hiện là clinic.admin.</param>
/// <param name="Status">Trạng thái user, kỳ vọng là active.</param>
/// <param name="Source">Nguồn dữ liệu trả về, hiện là read-model từ PostgreSQL Identity.</param>
/// <param name="AuthMode">Chế độ auth; `placeholder-rbac` là chưa phát JWT, `jwt-internal` là JWT nội bộ đã bật.</param>
/// <param name="AccessToken">JWT access token nếu cấu hình issuer nội bộ được bật; null khi vẫn ở placeholder mode.</param>
/// <param name="TokenType">Loại token trả cho client, hiện là Bearer khi có access token.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn access token theo UTC nếu có token.</param>
/// <param name="ClaimsMode">Cách claim được đóng gói trong response, dùng để client/QA nhận biết trạng thái auth.</param>
/// <param name="RefreshToken">Refresh token cấp kèm khi `jwt-internal` bật; null ở placeholder mode.</param>
public sealed record ClinicAdminLoginResponse(
    Guid TenantId,
    Guid UserId,
    string Email,
    string Role,
    string Status,
    string Source,
    string AuthMode,
    string? AccessToken,
    string? TokenType,
    DateTimeOffset? ExpiresAtUtc,
    string ClaimsMode,
    string? RefreshToken = null);
