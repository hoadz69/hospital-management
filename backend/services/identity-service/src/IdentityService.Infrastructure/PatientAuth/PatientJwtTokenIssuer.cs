using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClinicSaaS.Contracts.Authorization;
using IdentityService.Application.PatientAuth;
using IdentityService.Infrastructure.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace IdentityService.Infrastructure.PatientAuth;

/// <summary>
/// Phát JWT access token HMAC-SHA256 cho bệnh nhân chứa `sub`, `patient_id`, `tenant_id`, `email` và `role = "patient"`.
/// </summary>
public sealed class PatientJwtTokenIssuer : IPatientTokenIssuer
{
    private const string TokenType = "Bearer";
    private const string ClaimsMode = "jwt-claims";

    // Khóa tạm sinh ngẫu nhiên trong bộ nhớ chỉ dùng khi chạy dev-sandbox/test chưa bật ClinicAdminJwtOptions.
    private static readonly Lazy<byte[]> EphemeralDevKeyBytes = new(() => RandomNumberGenerator.GetBytes(32));

    private readonly ClinicAdminJwtOptions _options;
    private readonly JwtSecurityTokenHandler _handler = new();

    public PatientJwtTokenIssuer(IOptions<ClinicAdminJwtOptions> options)
        : this(options.Value)
    {
    }

    public PatientJwtTokenIssuer(ClinicAdminJwtOptions options)
    {
        _options = options;
        _options.Validate();
    }

    public Task<PatientIssuedToken> IssueAsync(
        PatientAccountRecord account,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (account.PatientId is null || account.PatientId == Guid.Empty)
        {
            throw new InvalidOperationException("PatientId must be resolved before issuing a patient JWT.");
        }

        var issuedAt = DateTimeOffset.UtcNow;
        var ttl = _options.AccessTokenTtl > TimeSpan.Zero ? _options.AccessTokenTtl : TimeSpan.FromMinutes(30);
        var expiresAt = issuedAt.Add(ttl);

        byte[] keyBytes;
        string issuer;
        string audience;
        string authMode;

        if (_options.Enabled && _options.HasValidSigningConfig())
        {
            keyBytes = Encoding.UTF8.GetBytes(_options.SigningKey!);
            issuer = _options.Issuer!;
            audience = _options.Audience!;
            authMode = "jwt-internal";
        }
        else
        {
            keyBytes = EphemeralDevKeyBytes.Value;
            issuer = string.IsNullOrWhiteSpace(_options.Issuer) ? "clinic-saas-identity-dev" : _options.Issuer!;
            audience = string.IsNullOrWhiteSpace(_options.Audience) ? "clinic-saas-api" : _options.Audience!;
            authMode = "dev-sandbox-jwt";
        }

        var key = new SymmetricSecurityKey(keyBytes);
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, account.Id.ToString("D")),
            new Claim(JwtRegisteredClaimNames.Email, account.Email),
            new Claim("tenant_id", account.TenantId.ToString("D")),
            new Claim("patient_id", account.PatientId.Value.ToString("D")),
            new Claim(ClaimTypes.Role, RoleNames.Patient),
            new Claim("role", RoleNames.Patient)
        };

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return Task.FromResult(new PatientIssuedToken(
            _handler.WriteToken(token),
            TokenType,
            expiresAt,
            authMode,
            ClaimsMode));
    }
}
