namespace IdentityService.Infrastructure.Auth;

/// <summary>
/// Cấu hình JWT nội bộ phát sau khi Clinic Admin login hợp lệ.
/// </summary>
public sealed record ClinicAdminJwtOptions
{
    private const int MinimumSigningKeyBytes = 32;

    /// <summary>
    /// Tên section cấu hình dùng để bind JWT options của Identity Service.
    /// </summary>
    public const string SectionName = "IdentityService:ClinicAdminJwt";

    /// <summary>
    /// Cho biết Identity Service có phát JWT nội bộ sau login hay không.
    /// </summary>
    public bool Enabled { get; init; }

    /// <summary>
    /// Issuer phải match khi downstream validate token.
    /// </summary>
    public string? Issuer { get; init; }

    /// <summary>
    /// Audience phải match API Gateway/services nhận token.
    /// </summary>
    public string? Audience { get; init; }

    /// <summary>
    /// Symmetric signing key lấy từ secret/env gitignored, không được commit.
    /// </summary>
    public string? SigningKey { get; init; }

    /// <summary>
    /// Thời hạn access token.
    /// </summary>
    public TimeSpan AccessTokenTtl { get; init; } = TimeSpan.FromMinutes(30);

    /// <summary>
    /// Thời hạn refresh token.
    /// </summary>
    public TimeSpan RefreshTokenTtl { get; init; } = TimeSpan.FromDays(14);

    /// <summary>
    /// Kiểm tra config signing có đủ an toàn để phát token hay chưa.
    /// </summary>
    /// <returns>`true` khi issuer đang bật và đủ issuer/audience/signing key/ttl hợp lệ.</returns>
    public bool HasValidSigningConfig()
    {
        return Enabled
            && IsSafeText(Issuer)
            && IsSafeText(Audience)
            && IsSafeSigningKey(SigningKey)
            && AccessTokenTtl > TimeSpan.Zero;
    }

    /// <summary>
    /// Validate fail-fast khi JWT issuer được bật với cấu hình không an toàn.
    /// </summary>
    public void Validate()
    {
        if (!Enabled)
        {
            return;
        }

        var errors = new List<string>();

        if (!IsSafeText(Issuer))
        {
            errors.Add("IdentityService:ClinicAdminJwt:Issuer is required when JWT issuance is enabled.");
        }

        if (!IsSafeText(Audience))
        {
            errors.Add("IdentityService:ClinicAdminJwt:Audience is required when JWT issuance is enabled.");
        }

        if (!IsSafeSigningKey(SigningKey))
        {
            errors.Add("IdentityService:ClinicAdminJwt:SigningKey must be a non-placeholder secret with at least 32 UTF-8 bytes.");
        }

        if (AccessTokenTtl <= TimeSpan.Zero)
        {
            errors.Add("IdentityService:ClinicAdminJwt:AccessTokenTtl must be greater than zero.");
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(string.Join(" ", errors));
        }
    }

    private static bool IsSafeText(string? value)
    {
        return !string.IsNullOrWhiteSpace(value)
            && !value.Contains('<', StringComparison.Ordinal)
            && !value.Contains('>', StringComparison.Ordinal)
            && !value.Contains("${", StringComparison.Ordinal)
            && !value.Contains('}', StringComparison.Ordinal);
    }

    private static bool IsSafeSigningKey(string? value)
    {
        return IsSafeText(value) && System.Text.Encoding.UTF8.GetByteCount(value!) >= MinimumSigningKeyBytes;
    }
}
