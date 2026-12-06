namespace ClinicSaaS.Contracts.Identity;

/// <summary>
/// Request đăng ký tài khoản bệnh nhân trên public website theo tenant.
/// </summary>
/// <param name="FullName">Họ tên đầy đủ của bệnh nhân.</param>
/// <param name="Email">Email đăng nhập của bệnh nhân (duy nhất trong tenant).</param>
/// <param name="Phone">Số điện thoại liên hệ của bệnh nhân (tùy chọn).</param>
/// <param name="Password">Mật khẩu plaintext cần hash trước khi lưu.</param>
public sealed record PatientRegisterRequest(
    string FullName,
    string Email,
    string? Phone,
    string Password);

/// <summary>
/// Response sau khi đăng ký tài khoản bệnh nhân và tạo OTP xác thực.
/// </summary>
/// <param name="AccountId">Định danh tài khoản bệnh nhân trong Identity Service.</param>
/// <param name="PatientId">Định danh hồ sơ bệnh nhân đã liên kết trong Customer Service (nếu có).</param>
/// <param name="TenantId">Tenant sở hữu tài khoản.</param>
/// <param name="FullName">Họ tên hiển thị của bệnh nhân.</param>
/// <param name="Email">Email đã chuẩn hóa lowercase.</param>
/// <param name="Status">Trạng thái tài khoản (`pending_verification`, `active`, `locked`).</param>
/// <param name="VerificationRequired">Cho biết cần xác thực OTP để kích hoạt tài khoản.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn mã OTP theo UTC.</param>
/// <param name="DevSandboxOtp">Mã OTP chỉ trả về khi provider SMS/SMTP bên ngoài đang tắt (dev-sandbox).</param>
/// <param name="DeliveryMode">Chế độ gửi OTP (`dev-sandbox` hoặc `external-provider`).</param>
public sealed record PatientRegisterResponse(
    Guid AccountId,
    Guid? PatientId,
    Guid TenantId,
    string FullName,
    string Email,
    string Status,
    bool VerificationRequired,
    DateTimeOffset ExpiresAtUtc,
    string? DevSandboxOtp,
    string DeliveryMode);

/// <summary>
/// Request đăng nhập tài khoản bệnh nhân theo tenant.
/// </summary>
/// <param name="Email">Email bệnh nhân đã đăng ký trong tenant.</param>
/// <param name="Password">Mật khẩu plaintext để kiểm tra hash PBKDF2-SHA256.</param>
public sealed record PatientLoginRequest(
    string Email,
    string Password);

/// <summary>
/// Response sau khi bệnh nhân đăng nhập thành công và được cấp JWT có claim `patient_id`.
/// </summary>
/// <param name="AccessToken">JWT access token chứa `sub`, `patient_id`, `tenant_id`, `email`, `role = "patient"`.</param>
/// <param name="TokenType">Loại token trả cho client (`Bearer`).</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn token theo UTC.</param>
/// <param name="TenantId">Tenant sở hữu tài khoản.</param>
/// <param name="AccountId">Định danh tài khoản bệnh nhân trong Identity Service.</param>
/// <param name="PatientId">Định danh hồ sơ bệnh nhân trong Customer Service.</param>
/// <param name="FullName">Họ tên hiển thị của bệnh nhân.</param>
/// <param name="Email">Email đã chuẩn hóa lowercase.</param>
/// <param name="Role">Role chuẩn (`patient`).</param>
/// <param name="AuthMode">Chế độ cấp JWT (`jwt-internal` hoặc `dev-sandbox-jwt`).</param>
/// <param name="ClaimsMode">Cách đóng gói claim (`jwt-claims`).</param>
/// <param name="RefreshToken">Refresh token cấp kèm để xoay vòng access token.</param>
public sealed record PatientLoginResponse(
    string? AccessToken,
    string? TokenType,
    DateTimeOffset? ExpiresAtUtc,
    Guid TenantId,
    Guid AccountId,
    Guid PatientId,
    string FullName,
    string Email,
    string Role,
    string AuthMode,
    string ClaimsMode,
    string? RefreshToken = null);

/// <summary>
/// Request quên mật khẩu bệnh nhân; luôn phản hồi anti-enumeration an toàn.
/// </summary>
/// <param name="Email">Email bệnh nhân cần khôi phục mật khẩu.</param>
public sealed record PatientForgotPasswordRequest(string Email);

/// <summary>
/// Response yêu cầu quên mật khẩu bệnh nhân.
/// </summary>
/// <param name="TenantId">Tenant nhận yêu cầu.</param>
/// <param name="Email">Email đã chuẩn hóa.</param>
/// <param name="Accepted">Luôn true để tránh lộ thông tin tài khoản tồn tại.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn OTP nếu thử thách được tạo.</param>
/// <param name="DevSandboxOtp">Mã OTP chỉ trả về ở chế độ provider-free dev-sandbox khi tài khoản tồn tại.</param>
/// <param name="DeliveryMode">Chế độ gửi OTP (`dev-sandbox` hoặc `external-provider`).</param>
/// <param name="Message">Thông báo trung tính cho người dùng.</param>
public sealed record PatientForgotPasswordResponse(
    Guid TenantId,
    string Email,
    bool Accepted,
    DateTimeOffset? ExpiresAtUtc,
    string? DevSandboxOtp,
    string DeliveryMode,
    string Message);

/// <summary>
/// Request xác thực mã OTP 6 chữ số cho đăng ký hoặc đặt lại mật khẩu.
/// </summary>
/// <param name="Email">Email của tài khoản bệnh nhân.</param>
/// <param name="Purpose">Mục đích OTP (`register_verify`, `password_reset`, `login_otp`).</param>
/// <param name="OtpCode">Mã OTP gồm 6 chữ số.</param>
/// <param name="NewPassword">Mật khẩu mới khi `purpose == "password_reset"` (tùy chọn).</param>
public sealed record PatientVerifyOtpRequest(
    string Email,
    string Purpose,
    string OtpCode,
    string? NewPassword = null);

/// <summary>
/// Response sau khi xác thực OTP thành công.
/// </summary>
/// <param name="TenantId">Tenant sở hữu tài khoản.</param>
/// <param name="AccountId">Định danh tài khoản bệnh nhân.</param>
/// <param name="PatientId">Định danh hồ sơ bệnh nhân đã liên kết.</param>
/// <param name="Email">Email đã chuẩn hóa.</param>
/// <param name="Purpose">Mục đích OTP đã xác thực.</param>
/// <param name="Verified">Cho biết OTP đã hợp lệ và được đánh dấu đã dùng.</param>
/// <param name="PasswordUpdated">Cho biết mật khẩu đã được cập nhật hay chưa.</param>
/// <param name="AccessToken">JWT patient phát ra ngay khi `register_verify` hoặc `login_otp` thành công.</param>
/// <param name="TokenType">Loại token (`Bearer`) nếu có access token.</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn token nếu có access token.</param>
/// <param name="FullName">Họ tên hiển thị của bệnh nhân.</param>
/// <param name="Role">Role chuẩn (`patient`) nếu phát token.</param>
/// <param name="AuthMode">Chế độ phát token.</param>
/// <param name="ClaimsMode">Cách đóng gói claim.</param>
public sealed record PatientVerifyOtpResponse(
    Guid TenantId,
    Guid? AccountId,
    Guid? PatientId,
    string Email,
    string Purpose,
    bool Verified,
    bool PasswordUpdated,
    string? AccessToken,
    string? TokenType,
    DateTimeOffset? ExpiresAtUtc,
    string? FullName,
    string? Role,
    string AuthMode,
    string ClaimsMode);

/// <summary>
/// Request nội bộ từ Identity Service sang Customer Service để tìm hoặc tạo hồ sơ bệnh nhân gắn với tài khoản.
/// </summary>
/// <param name="FullName">Họ tên đầy đủ của bệnh nhân.</param>
/// <param name="Email">Email bệnh nhân dùng để tra cứu hoặc tạo mới.</param>
/// <param name="Phone">Số điện thoại liên hệ nếu có.</param>
public sealed record ResolvePatientForAccountRequest(
    string FullName,
    string Email,
    string? Phone);

/// <summary>
/// Response trả về `patientId` đã liên kết trong `customer.patients`.
/// </summary>
/// <param name="TenantId">Tenant sở hữu hồ sơ bệnh nhân.</param>
/// <param name="PatientId">ID bản ghi `customer.patients`.</param>
/// <param name="Created">`true` nếu vừa tạo hồ sơ mới, `false` nếu khớp hồ sơ sẵn có.</param>
public sealed record ResolvePatientForAccountResponse(
    Guid TenantId,
    Guid PatientId,
    bool Created);
