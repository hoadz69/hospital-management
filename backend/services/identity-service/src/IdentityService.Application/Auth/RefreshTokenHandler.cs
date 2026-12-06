using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.PatientAuth;

namespace IdentityService.Application.Auth;

/// <summary>
/// Use case xác thực và xoay vòng refresh token (`POST /api/identity/token/refresh`).
/// </summary>
public sealed class RefreshTokenHandler
{
    private readonly IRefreshTokenRepository _repository;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IClinicAdminTokenIssuer _clinicAdminTokenIssuer;
    private readonly IPatientTokenIssuer _patientTokenIssuer;

    public RefreshTokenHandler(
        IRefreshTokenRepository repository,
        IRefreshTokenService refreshTokenService,
        IClinicAdminTokenIssuer clinicAdminTokenIssuer,
        IPatientTokenIssuer patientTokenIssuer)
    {
        _repository = repository;
        _refreshTokenService = refreshTokenService;
        _clinicAdminTokenIssuer = clinicAdminTokenIssuer;
        _patientTokenIssuer = patientTokenIssuer;
    }

    /// <summary>
    /// Kiểm tra refresh token hiện tại, thu hồi bản ghi cũ và phát cặp access token + refresh token mới.
    /// </summary>
    public async Task<Result<RefreshTokenResponse>> RefreshAsync(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.validation",
                "Refresh token is required.",
                new Dictionary<string, string[]> { ["refreshToken"] = ["Refresh token is required."] }));
        }

        var tokenHash = _refreshTokenService.ComputeTokenHash(request.RefreshToken.Trim());
        var existing = await _repository.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.invalid",
                "Refresh token is invalid."));
        }

        if (existing.RevokedAtUtc is not null)
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.revoked",
                "Refresh token has already been revoked."));
        }

        var now = DateTimeOffset.UtcNow;
        if (existing.ExpiresAtUtc <= now)
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.expired",
                "Refresh token has expired."));
        }

        string accessToken;
        string tokenType;
        DateTimeOffset accessExpiresAt;
        var resolvedEmail = string.IsNullOrWhiteSpace(existing.Email)
            ? $"{existing.SubjectId:D}@clinic.local"
            : existing.Email.Trim();

        if (string.Equals(existing.SubjectType, RefreshTokenSubjectTypes.Patient, StringComparison.Ordinal))
        {
            if (string.Equals(existing.SubjectStatus, "locked", StringComparison.OrdinalIgnoreCase))
            {
                return Result<RefreshTokenResponse>.Failure(new Error(
                    "identity.refresh_token.subject_inactive",
                    "Patient account is locked."));
            }

            if (existing.PatientId is null || existing.PatientId == Guid.Empty)
            {
                return Result<RefreshTokenResponse>.Failure(new Error(
                    "identity.refresh_token.patient_unlinked",
                    "Patient profile linkage is missing for this account."));
            }

            var patientToken = await _patientTokenIssuer.IssueAsync(
                new PatientAccountRecord(
                    existing.SubjectId,
                    existing.TenantId,
                    existing.PatientId,
                    string.Empty,
                    resolvedEmail,
                    string.Empty,
                    string.Empty,
                    IsVerified: true,
                    Status: "active",
                    LastLoginAtUtc: now,
                    CreatedAtUtc: existing.CreatedAtUtc,
                    UpdatedAtUtc: now),
                cancellationToken);

            accessToken = patientToken.AccessToken;
            tokenType = patientToken.TokenType;
            accessExpiresAt = patientToken.ExpiresAtUtc;
        }
        else if (string.Equals(existing.SubjectType, RefreshTokenSubjectTypes.ClinicAdmin, StringComparison.Ordinal)
            || string.Equals(existing.SubjectType, RefreshTokenSubjectTypes.OwnerAdmin, StringComparison.Ordinal))
        {
            if (!string.IsNullOrWhiteSpace(existing.SubjectStatus)
                && !string.Equals(existing.SubjectStatus, "active", StringComparison.OrdinalIgnoreCase))
            {
                return Result<RefreshTokenResponse>.Failure(new Error(
                    "identity.refresh_token.subject_inactive",
                    "Admin user account is not active."));
            }

            var role = string.IsNullOrWhiteSpace(existing.Role)
                ? (existing.SubjectType == RefreshTokenSubjectTypes.OwnerAdmin ? RoleNames.OwnerSuperAdmin : RoleNames.ClinicAdmin)
                : existing.Role.Trim();

            var adminToken = await _clinicAdminTokenIssuer.IssueAsync(
                new ClinicAdminLoginResponse(
                    existing.TenantId,
                    existing.SubjectId,
                    resolvedEmail,
                    role,
                    "active",
                    "refresh-token",
                    "jwt-internal",
                    AccessToken: null,
                    TokenType: null,
                    ExpiresAtUtc: null,
                    ClaimsMode: "jwt-claims"),
                cancellationToken);

            if (adminToken is null)
            {
                return Result<RefreshTokenResponse>.Failure(new Error(
                    "identity.refresh_token.issuer_disabled",
                    "JWT issuance is not enabled for administrative accounts."));
            }

            accessToken = adminToken.AccessToken;
            tokenType = adminToken.TokenType;
            accessExpiresAt = adminToken.ExpiresAtUtc;
        }
        else
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.invalid",
                "Refresh token subject type is unsupported."));
        }

        var nextPlaintextRefreshToken = _refreshTokenService.GeneratePlaintextToken();
        var nextRefreshExpiresAt = _refreshTokenService.ComputeExpiresAtUtc(now);
        var replacement = new RefreshTokenRecord(
            Guid.NewGuid(),
            existing.TenantId,
            existing.SubjectId,
            existing.SubjectType,
            existing.Role,
            _refreshTokenService.ComputeTokenHash(nextPlaintextRefreshToken),
            nextRefreshExpiresAt,
            RevokedAtUtc: null,
            CreatedAtUtc: now,
            Email: resolvedEmail,
            PatientId: existing.PatientId);

        var rotated = await _repository.RotateAsync(existing.Id, replacement, now, cancellationToken);
        if (!rotated)
        {
            return Result<RefreshTokenResponse>.Failure(new Error(
                "identity.refresh_token.revoked",
                "Refresh token has already been rotated or revoked."));
        }

        return Result<RefreshTokenResponse>.Success(new RefreshTokenResponse(
            accessToken,
            nextPlaintextRefreshToken,
            tokenType,
            accessExpiresAt,
            nextRefreshExpiresAt,
            existing.TenantId,
            existing.SubjectId,
            existing.SubjectType,
            existing.Role,
            resolvedEmail,
            existing.PatientId));
    }
}
