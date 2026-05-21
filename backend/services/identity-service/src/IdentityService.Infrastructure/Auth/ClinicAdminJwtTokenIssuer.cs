using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using IdentityService.Application.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ClinicSaaS.Contracts.Identity;

namespace IdentityService.Infrastructure.Auth;

/// <summary>
/// Issuer JWT nội bộ cho Clinic Admin login đã xác thực qua Identity read model.
/// </summary>
public sealed class ClinicAdminJwtTokenIssuer : IClinicAdminTokenIssuer
{
    private const string TokenType = "Bearer";
    private const string ClaimsMode = "jwt-claims";
    private readonly ClinicAdminJwtOptions _options;
    private readonly JwtSecurityTokenHandler _handler = new();

    /// <summary>
    /// Tạo issuer từ options đã bind bởi DI.
    /// </summary>
    /// <param name="options">Options JWT nội bộ của Clinic Admin login.</param>
    public ClinicAdminJwtTokenIssuer(IOptions<ClinicAdminJwtOptions> options)
        : this(options.Value)
    {
    }

    /// <summary>
    /// Tạo issuer từ options cụ thể, dùng cho unit test và DI.
    /// </summary>
    /// <param name="options">Options JWT nội bộ của Clinic Admin login.</param>
    public ClinicAdminJwtTokenIssuer(ClinicAdminJwtOptions options)
    {
        _options = options;
        _options.Validate();
    }

    /// <inheritdoc />
    public Task<ClinicAdminLoginToken?> IssueAsync(
        ClinicAdminLoginResponse login,
        CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return Task.FromResult<ClinicAdminLoginToken?>(null);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var issuedAt = DateTimeOffset.UtcNow;
        var expiresAt = issuedAt.Add(_options.AccessTokenTtl);
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, login.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, login.Email),
            new Claim("tenant_id", login.TenantId.ToString()),
            new Claim(ClaimTypes.Role, login.Role),
            new Claim("role", login.Role)
        };
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return Task.FromResult<ClinicAdminLoginToken?>(new ClinicAdminLoginToken(
            _handler.WriteToken(token),
            TokenType,
            expiresAt,
            ClaimsMode));
    }
}
