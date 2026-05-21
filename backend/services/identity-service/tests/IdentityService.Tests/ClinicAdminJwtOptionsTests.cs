using IdentityService.Infrastructure.Auth;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho cấu hình JWT nội bộ của Clinic Admin login.
/// </summary>
public sealed class ClinicAdminJwtOptionsTests
{
    [Fact]
    public void Defaults_KeepJwtIssuanceDisabled()
    {
        var options = new ClinicAdminJwtOptions();

        Assert.Equal("IdentityService:ClinicAdminJwt", ClinicAdminJwtOptions.SectionName);
        Assert.False(options.Enabled);
        Assert.Equal(TimeSpan.FromMinutes(30), options.AccessTokenTtl);
        Assert.False(options.HasValidSigningConfig());
    }

    [Theory]
    [InlineData("")]
    [InlineData("<SET_JWT_SIGNING_KEY>")]
    [InlineData("${JWT_SIGNING_KEY}")]
    [InlineData("short-key")]
    public void Validate_EnabledRejectsUnsafeSigningKey(string signingKey)
    {
        var options = CreateValidOptions() with { SigningKey = signingKey };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Contains("IdentityService:ClinicAdminJwt:SigningKey", error.Message);
    }

    [Fact]
    public void Validate_EnabledRequiresIssuerAndAudience()
    {
        var options = CreateValidOptions() with { Issuer = "", Audience = "" };

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Contains("IdentityService:ClinicAdminJwt:Issuer", error.Message);
        Assert.Contains("IdentityService:ClinicAdminJwt:Audience", error.Message);
    }

    [Fact]
    public void Validate_EnabledAcceptsSafeConfig()
    {
        var options = CreateValidOptions();

        options.Validate();

        Assert.True(options.HasValidSigningConfig());
    }

    private static ClinicAdminJwtOptions CreateValidOptions()
    {
        return new ClinicAdminJwtOptions
        {
            Enabled = true,
            Issuer = "clinic-saas-identity",
            Audience = "clinic-saas-api",
            SigningKey = "clinic-saas-test-signing-key-32-bytes-minimum",
            AccessTokenTtl = TimeSpan.FromMinutes(45)
        };
    }
}
