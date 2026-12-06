namespace IdentityService.Application.Auth;

/// <summary>
/// Các loại chủ thể hợp lệ được cấp và xoay vòng refresh token trong `identity.refresh_tokens`.
/// </summary>
public static class RefreshTokenSubjectTypes
{
    public const string ClinicAdmin = "clinic_admin";
    public const string OwnerAdmin = "owner_admin";
    public const string Patient = "patient";
}

/// <summary>
/// Bản ghi refresh token lưu trong DB (chỉ lưu SHA-256 hash, không lưu plaintext) kèm metadata chủ thể đã join.
/// </summary>
public sealed record RefreshTokenRecord(
    Guid Id,
    Guid TenantId,
    Guid SubjectId,
    string SubjectType,
    string Role,
    string TokenHash,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    DateTimeOffset CreatedAtUtc,
    string? Email = null,
    Guid? PatientId = null,
    string? SubjectStatus = null);

/// <summary>
/// Refresh token plaintext vừa phát hành cho client kèm thời điểm hết hạn.
/// </summary>
public sealed record IssuedRefreshToken(
    string RefreshToken,
    DateTimeOffset ExpiresAtUtc);

/// <summary>
/// Repository persistence và rotation nguyên tử cho bảng `identity.refresh_tokens`.
/// </summary>
public interface IRefreshTokenRepository
{
    Task CreateAsync(RefreshTokenRecord record, CancellationToken cancellationToken);

    Task<RefreshTokenRecord?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task<bool> RotateAsync(
        Guid oldTokenId,
        RefreshTokenRecord replacement,
        DateTimeOffset revokedAtUtc,
        CancellationToken cancellationToken);
}

/// <summary>
/// Service sinh, băm và phát hành refresh token an toàn cho các luồng đăng nhập.
/// </summary>
public interface IRefreshTokenService
{
    string GeneratePlaintextToken();

    string ComputeTokenHash(string plaintextToken);

    DateTimeOffset ComputeExpiresAtUtc(DateTimeOffset issuedAtUtc);

    Task<IssuedRefreshToken> IssueAsync(
        Guid tenantId,
        Guid subjectId,
        string subjectType,
        string role,
        CancellationToken cancellationToken);
}
