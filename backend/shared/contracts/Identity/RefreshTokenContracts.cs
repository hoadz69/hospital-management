namespace ClinicSaaS.Contracts.Identity;

/// <summary>
/// Request xoay vòng refresh token để nhận cặp access token + refresh token mới.
/// </summary>
/// <param name="RefreshToken">Refresh token plaintext do lần đăng nhập hoặc refresh trước đó cấp.</param>
public sealed record RefreshTokenRequest(string RefreshToken);

/// <summary>
/// Response trả về cặp access token và refresh token mới sau khi xoay vòng hợp lệ.
/// </summary>
/// <param name="AccessToken">JWT access token mới được ký HMAC-SHA256.</param>
/// <param name="RefreshToken">Refresh token mới sau khi token cũ đã bị thu hồi.</param>
/// <param name="TokenType">Loại token (`Bearer`).</param>
/// <param name="ExpiresAtUtc">Thời điểm hết hạn của access token mới theo UTC.</param>
/// <param name="RefreshTokenExpiresAtUtc">Thời điểm hết hạn của refresh token mới theo UTC.</param>
/// <param name="TenantId">Tenant sở hữu phiên đăng nhập.</param>
/// <param name="SubjectId">Định danh tài khoản hoặc user sở hữu token.</param>
/// <param name="SubjectType">Loại chủ thể (`clinic_admin`, `owner_admin`, `patient`).</param>
/// <param name="Role">Role RBAC của chủ thể.</param>
/// <param name="Email">Email gắn với chủ thể (nếu có).</param>
/// <param name="PatientId">ID hồ sơ bệnh nhân nếu `SubjectType == "patient"`.</param>
public sealed record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    Guid TenantId,
    Guid SubjectId,
    string SubjectType,
    string Role,
    string? Email = null,
    Guid? PatientId = null);
