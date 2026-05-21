using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Infrastructure.Auth;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho issuer JWT nội bộ dùng sau Clinic Admin login hợp lệ.
/// </summary>
public sealed class ClinicAdminJwtTokenIssuerTests
{
    [Fact]
    public async Task IssueAsync_Disabled_ReturnsNull()
    {
        var issuer = new ClinicAdminJwtTokenIssuer(new ClinicAdminJwtOptions());

        var token = await issuer.IssueAsync(CreateLogin(), CancellationToken.None);

        Assert.Null(token);
    }

    [Fact]
    public async Task IssueAsync_Enabled_ReturnsSignedTokenWithTenantAndRoleClaims()
    {
        var options = CreateValidOptions();
        var issuer = new ClinicAdminJwtTokenIssuer(options);

        var token = await issuer.IssueAsync(CreateLogin(), CancellationToken.None);

        Assert.NotNull(token);
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal("jwt-claims", token.ClaimsMode);
        Assert.True(token.ExpiresAtUtc > DateTimeOffset.UtcNow);

        var principal = ValidateToken(token.AccessToken, options);
        Assert.Equal("22222222-2222-4222-8222-222222222222", principal.FindFirstValue(JwtRegisteredClaimNames.Sub));
        Assert.Equal("admin@clinic.local", principal.FindFirstValue(JwtRegisteredClaimNames.Email));
        Assert.Equal("11111111-1111-4111-8111-111111111111", principal.FindFirstValue("tenant_id"));
        Assert.Contains(principal.FindAll(ClaimTypes.Role), claim => claim.Value == "clinic.admin");
    }

    private static ClinicAdminLoginResponse CreateLogin()
    {
        return new ClinicAdminLoginResponse(
            Guid.Parse("11111111-1111-4111-8111-111111111111"),
            Guid.Parse("22222222-2222-4222-8222-222222222222"),
            "admin@clinic.local",
            "clinic.admin",
            "active",
            "read-model",
            "placeholder-rbac",
            AccessToken: null,
            TokenType: null,
            ExpiresAtUtc: null,
            ClaimsMode: "none");
    }

    private static ClinicAdminJwtOptions CreateValidOptions()
    {
        return new ClinicAdminJwtOptions
        {
            Enabled = true,
            Issuer = "clinic-saas-identity",
            Audience = "clinic-saas-api",
            SigningKey = "clinic-saas-test-signing-key-32-bytes-minimum",
            AccessTokenTtl = TimeSpan.FromMinutes(30)
        };
    }

    private static ClaimsPrincipal ValidateToken(string accessToken, ClinicAdminJwtOptions options)
    {
        var handler = new JwtSecurityTokenHandler
        {
            MapInboundClaims = false
        };

        return handler.ValidateToken(
            accessToken,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Issuer,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey!)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromSeconds(5)
            },
            out _);
    }
}
