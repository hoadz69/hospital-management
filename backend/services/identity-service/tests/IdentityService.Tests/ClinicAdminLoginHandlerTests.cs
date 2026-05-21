using ClinicSaaS.Contracts.Identity;
using IdentityService.Application.Auth;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit test cho use case Clinic Admin đăng nhập bằng email và mật khẩu đã setup.
/// </summary>
public sealed class ClinicAdminLoginHandlerTests
{
    [Fact]
    public async Task LoginAsync_ActiveClinicAdminWithMatchingPassword_ReturnsPlaceholderRbacResponse()
    {
        var repository = new RecordingClinicAdminLoginRepository();
        var handler = new ClinicAdminLoginHandler(repository);
        var tenantId = Guid.NewGuid();

        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(tenantId, " Admin@Clinic.Local ", "StrongPassword!2026"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(repository.Response!.TenantId, result.Value.TenantId);
        Assert.Equal(repository.Response.UserId, result.Value.UserId);
        Assert.Equal("admin@clinic.local", result.Value.Email);
        Assert.Equal("clinic.admin", result.Value.Role);
        Assert.Equal("active", result.Value.Status);
        Assert.Equal("read-model", result.Value.Source);
        Assert.Equal("placeholder-rbac", result.Value.AuthMode);
        Assert.Null(result.Value.AccessToken);
        Assert.Null(result.Value.TokenType);
        Assert.Null(result.Value.ExpiresAtUtc);
        Assert.Equal("none", result.Value.ClaimsMode);
        Assert.NotNull(repository.LastModel);
        Assert.Equal(tenantId, repository.LastModel!.TenantId);
        Assert.Equal("admin@clinic.local", repository.LastModel.Email);
        Assert.Equal("StrongPassword!2026", repository.LastModel.Password);
    }

    [Fact]
    public async Task LoginAsync_TokenIssuerEnabled_ReturnsJwtInternalResponse()
    {
        var repository = new RecordingClinicAdminLoginRepository();
        var tokenIssuer = new RecordingClinicAdminTokenIssuer
        {
            Response = new ClinicAdminLoginToken(
                "signed.jwt.token",
                "Bearer",
                new DateTimeOffset(2026, 5, 22, 10, 30, 0, TimeSpan.Zero),
                "jwt-claims")
        };
        var handler = new ClinicAdminLoginHandler(repository, tokenIssuer);

        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(Guid.NewGuid(), "admin@clinic.local", "StrongPassword!2026"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("jwt-internal", result.Value.AuthMode);
        Assert.Equal("signed.jwt.token", result.Value.AccessToken);
        Assert.Equal("Bearer", result.Value.TokenType);
        Assert.Equal(tokenIssuer.Response.ExpiresAtUtc, result.Value.ExpiresAtUtc);
        Assert.Equal("jwt-claims", result.Value.ClaimsMode);
        Assert.NotNull(tokenIssuer.LastLogin);
        Assert.Equal(result.Value.UserId, tokenIssuer.LastLogin!.UserId);
        Assert.Equal(result.Value.TenantId, tokenIssuer.LastLogin.TenantId);
        Assert.Equal("clinic.admin", tokenIssuer.LastLogin.Role);
    }

    [Theory]
    [InlineData("", "StrongPassword!2026", "email")]
    [InlineData("admin@clinic.local", "", "password")]
    public async Task LoginAsync_InvalidRequest_ReturnsValidation(
        string email,
        string password,
        string expectedField)
    {
        var repository = new RecordingClinicAdminLoginRepository();
        var handler = new ClinicAdminLoginHandler(repository);

        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(Guid.NewGuid(), email, password),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.clinic_admin_login.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains(expectedField, result.Error.Details.Keys);
        Assert.Null(repository.LastModel);
    }

    [Fact]
    public async Task LoginAsync_EmptyTenantId_ReturnsValidation()
    {
        var repository = new RecordingClinicAdminLoginRepository();
        var handler = new ClinicAdminLoginHandler(repository);

        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(Guid.Empty, "admin@clinic.local", "StrongPassword!2026"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.clinic_admin_login.validation", result.Error.Code);
        Assert.NotNull(result.Error.Details);
        Assert.Contains("tenantId", result.Error.Details.Keys);
        Assert.Null(repository.LastModel);
    }

    [Fact]
    public async Task LoginAsync_RepositoryMiss_ReturnsGenericInvalidCredentials()
    {
        var repository = new RecordingClinicAdminLoginRepository { Response = null };
        var handler = new ClinicAdminLoginHandler(repository);

        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(Guid.NewGuid(), "admin@clinic.local", "WrongPassword!2026"),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.clinic_admin_login.invalid_credentials", result.Error.Code);
        Assert.DoesNotContain("password", result.Error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("role", result.Error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("status", result.Error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class RecordingClinicAdminLoginRepository : IClinicAdminLoginRepository
    {
        public ClinicAdminLoginModel? LastModel { get; private set; }

        public ClinicAdminLoginResponse? Response { get; init; } = new(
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

        public Task<ClinicAdminLoginResponse?> LoginAsync(
            ClinicAdminLoginModel model,
            CancellationToken cancellationToken)
        {
            LastModel = model;
            return Task.FromResult(Response);
        }
    }

    private sealed class RecordingClinicAdminTokenIssuer : IClinicAdminTokenIssuer
    {
        public ClinicAdminLoginResponse? LastLogin { get; private set; }

        public ClinicAdminLoginToken Response { get; init; } = new(
            "signed.jwt.token",
            "Bearer",
            DateTimeOffset.UtcNow.AddMinutes(30),
            "jwt-claims");

        public Task<ClinicAdminLoginToken?> IssueAsync(
            ClinicAdminLoginResponse login,
            CancellationToken cancellationToken)
        {
            LastLogin = login;
            return Task.FromResult<ClinicAdminLoginToken?>(Response);
        }
    }
}
