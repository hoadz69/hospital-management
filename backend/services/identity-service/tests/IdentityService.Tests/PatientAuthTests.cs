using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using IdentityService.Api.Endpoints;
using IdentityService.Application.PatientAuth;
using IdentityService.Infrastructure.Auth;
using IdentityService.Infrastructure.PatientAuth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Unit và HTTP boundary tests cho Patient Auth, OTP expiry/attempts, patient_id linkage và SQL parity.
/// </summary>
public sealed class PatientAuthTests
{
    [Fact]
    public async Task Register_ProviderFreeDevSandbox_ResolvesPatientIdAndReturnsDevSandboxOtp()
    {
        var repo = new InMemoryPatientAuthRepository();
        var linker = new InMemoryCustomerPatientLinker();
        var handler = CreateHandler(repo, linker, externalProviderEnabled: false);
        var tenantId = Guid.NewGuid();

        var result = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Nguyen Van An", "An.Patient@Clinic.vn", "0901234567", "SecretPass!2026"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(tenantId, result.Value!.TenantId);
        Assert.NotNull(result.Value.PatientId);
        Assert.NotEqual(Guid.Empty, result.Value.PatientId);
        Assert.Equal("an.patient@clinic.vn", result.Value.Email);
        Assert.True(result.Value.VerificationRequired);
        Assert.Equal("dev-sandbox", result.Value.DeliveryMode);
        Assert.NotNull(result.Value.DevSandboxOtp);
        Assert.Equal(6, result.Value.DevSandboxOtp!.Length);
        Assert.True(result.Value.DevSandboxOtp.All(char.IsDigit));
    }

    [Fact]
    public async Task Register_ExternalProviderEnabled_OmitsDevSandboxOtp()
    {
        var repo = new InMemoryPatientAuthRepository();
        var handler = CreateHandler(repo, new InMemoryCustomerPatientLinker(), externalProviderEnabled: true);

        var result = await handler.RegisterAsync(
            Guid.NewGuid(),
            new PatientRegisterRequest("Tran Binh", "binh@clinic.vn", null, "SecretPass!2026"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("external-provider", result.Value!.DeliveryMode);
        Assert.Null(result.Value.DevSandboxOtp);
    }

    [Fact]
    public async Task Register_DuplicateEmailInSameTenant_ReturnsConflict()
    {
        var repo = new InMemoryPatientAuthRepository();
        var handler = CreateHandler(repo, new InMemoryCustomerPatientLinker());
        var tenantId = Guid.NewGuid();

        var first = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Patient One", "dup@clinic.vn", null, "SecretPass!2026"),
            CancellationToken.None);
        var second = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Patient Two", "DUP@clinic.vn", null, "SecretPass!2026"),
            CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.False(second.IsSuccess);
        Assert.Equal("identity.patient_auth.email_exists", second.Error.Code);
    }

    [Fact]
    public async Task VerifyOtp_RegisterVerify_MarksVerifiedAndIssuesPatientJwt()
    {
        var repo = new InMemoryPatientAuthRepository();
        var linker = new InMemoryCustomerPatientLinker();
        var handler = CreateHandler(repo, linker);
        var tenantId = Guid.NewGuid();

        var reg = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Le Minh", "le.minh@clinic.vn", "0909998887", "SecretPass!2026"),
            CancellationToken.None);

        var verify = await handler.VerifyOtpAsync(
            tenantId,
            new PatientVerifyOtpRequest("le.minh@clinic.vn", "register_verify", reg.Value!.DevSandboxOtp!),
            CancellationToken.None);

        Assert.True(verify.IsSuccess);
        Assert.True(verify.Value!.Verified);
        Assert.Equal(reg.Value.PatientId, verify.Value.PatientId);
        Assert.Equal(RoleNames.Patient, verify.Value.Role);
        Assert.False(string.IsNullOrWhiteSpace(verify.Value.AccessToken));

        var jwt = new JwtSecurityTokenHandler { MapInboundClaims = false }.ReadJwtToken(verify.Value.AccessToken);
        Assert.Equal(RoleNames.Patient, jwt.Claims.First(c => c.Type == "role").Value);
        Assert.Equal(tenantId.ToString("D"), jwt.Claims.First(c => c.Type == "tenant_id").Value);
        Assert.Equal(reg.Value.PatientId!.Value.ToString("D"), jwt.Claims.First(c => c.Type == "patient_id").Value);
        Assert.Equal("le.minh@clinic.vn", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal(reg.Value.AccountId.ToString("D"), jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
    }

    [Fact]
    public async Task VerifyOtp_WrongCodeFiveTimes_EnforcesMaxAttempts()
    {
        var repo = new InMemoryPatientAuthRepository();
        var handler = CreateHandler(repo, new InMemoryCustomerPatientLinker());
        var tenantId = Guid.NewGuid();

        var reg = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Pham Hoa", "hoa@clinic.vn", null, "SecretPass!2026"),
            CancellationToken.None);

        var wrongCode = reg.Value!.DevSandboxOtp == "000000" ? "111111" : "000000";
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var fail = await handler.VerifyOtpAsync(
                tenantId,
                new PatientVerifyOtpRequest("hoa@clinic.vn", "register_verify", wrongCode),
                CancellationToken.None);
            Assert.False(fail.IsSuccess);
            Assert.Equal("identity.patient_otp.invalid_code", fail.Error.Code);
        }

        // Lần thứ 6 dù nhập đúng OTP vẫn bị chặn vì đã đạt tối đa 5 lần thử.
        var lockedOut = await handler.VerifyOtpAsync(
            tenantId,
            new PatientVerifyOtpRequest("hoa@clinic.vn", "register_verify", reg.Value.DevSandboxOtp!),
            CancellationToken.None);

        Assert.False(lockedOut.IsSuccess);
        Assert.Equal("identity.patient_otp.max_attempts_exceeded", lockedOut.Error.Code);
    }

    [Fact]
    public async Task VerifyOtp_ExpiredChallenge_ReturnsExpiredError()
    {
        var repo = new InMemoryPatientAuthRepository();
        var handler = CreateHandler(repo, new InMemoryCustomerPatientLinker());
        var tenantId = Guid.NewGuid();

        var reg = await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Nguyen Expiry", "expiry@clinic.vn", null, "SecretPass!2026"),
            CancellationToken.None);

        repo.ForceExpireLatestChallenge(tenantId, "expiry@clinic.vn", "register_verify");

        var verify = await handler.VerifyOtpAsync(
            tenantId,
            new PatientVerifyOtpRequest("expiry@clinic.vn", "register_verify", reg.Value!.DevSandboxOtp!),
            CancellationToken.None);

        Assert.False(verify.IsSuccess);
        Assert.Equal("identity.patient_otp.expired", verify.Error.Code);
    }

    [Fact]
    public async Task ForgotPassword_AndVerifyOtpReset_AntiEnumerationAndPasswordUpdate()
    {
        var repo = new InMemoryPatientAuthRepository();
        var handler = CreateHandler(repo, new InMemoryCustomerPatientLinker());
        var tenantId = Guid.NewGuid();

        var unknown = await handler.ForgotPasswordAsync(
            tenantId,
            new PatientForgotPasswordRequest("unknown@clinic.vn"),
            CancellationToken.None);
        Assert.True(unknown.IsSuccess);
        Assert.True(unknown.Value!.Accepted);
        Assert.Null(unknown.Value.DevSandboxOtp);

        await handler.RegisterAsync(
            tenantId,
            new PatientRegisterRequest("Vo Nam", "nam@clinic.vn", null, "OldPassword!2026"),
            CancellationToken.None);

        var forgot = await handler.ForgotPasswordAsync(
            tenantId,
            new PatientForgotPasswordRequest("nam@clinic.vn"),
            CancellationToken.None);
        Assert.True(forgot.IsSuccess);
        Assert.True(forgot.Value!.Accepted);
        Assert.NotNull(forgot.Value.DevSandboxOtp);

        var reset = await handler.VerifyOtpAsync(
            tenantId,
            new PatientVerifyOtpRequest("nam@clinic.vn", "password_reset", forgot.Value.DevSandboxOtp!, "NewPassword!2026"),
            CancellationToken.None);
        Assert.True(reset.IsSuccess);
        Assert.True(reset.Value!.Verified);
        Assert.True(reset.Value.PasswordUpdated);

        var oldLogin = await handler.LoginAsync(
            tenantId,
            new PatientLoginRequest("nam@clinic.vn", "OldPassword!2026"),
            CancellationToken.None);
        Assert.False(oldLogin.IsSuccess);

        var newLogin = await handler.LoginAsync(
            tenantId,
            new PatientLoginRequest("nam@clinic.vn", "NewPassword!2026"),
            CancellationToken.None);
        Assert.True(newLogin.IsSuccess);
        Assert.Equal(RoleNames.Patient, newLogin.Value!.Role);
        Assert.False(string.IsNullOrWhiteSpace(newLogin.Value.AccessToken));
    }

    [Fact]
    public async Task Login_AccountWithNullPatientId_LazilyLinksCustomerPatientId()
    {
        var repo = new InMemoryPatientAuthRepository();
        var linker = new InMemoryCustomerPatientLinker();
        var handler = CreateHandler(repo, linker);
        var tenantId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var hasher = new PatientPasswordHasher();
        var now = DateTimeOffset.UtcNow;

        repo.SeedAccount(new PatientAccountRecord(
            accountId,
            tenantId,
            PatientId: null,
            "Lazy Link",
            "lazy@clinic.vn",
            "0912345678",
            hasher.HashPassword("SecretPass!2026"),
            IsVerified: true,
            Status: "active",
            LastLoginAtUtc: null,
            CreatedAtUtc: now,
            UpdatedAtUtc: now));

        var login = await handler.LoginAsync(
            tenantId,
            new PatientLoginRequest("lazy@clinic.vn", "SecretPass!2026"),
            CancellationToken.None);

        Assert.True(login.IsSuccess);
        Assert.NotEqual(Guid.Empty, login.Value!.PatientId);
        var saved = await repo.GetAccountByEmailAsync(tenantId, "lazy@clinic.vn", CancellationToken.None);
        Assert.Equal(login.Value.PatientId, saved!.PatientId);
    }

    [Fact]
    public async Task PatientAuthEndpoints_HttpFlow_WorksWithoutAuthAndIssuesJwt()
    {
        var repo = new InMemoryPatientAuthRepository();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddSingleton<IPatientAuthRepository>(repo);
        builder.Services.AddSingleton<ICustomerPatientLinker, InMemoryCustomerPatientLinker>();
        builder.Services.AddSingleton<IPatientPasswordHasher, PatientPasswordHasher>();
        builder.Services.AddSingleton<IPatientOtpDeliveryPolicy>(new PatientOtpDeliveryOptions());
        builder.Services.AddSingleton<IPatientTokenIssuer>(new PatientJwtTokenIssuer(new ClinicAdminJwtOptions
        {
            Enabled = true,
            Issuer = "clinic-saas-identity",
            Audience = "clinic-saas-api",
            SigningKey = "clinic-saas-test-signing-key-32-bytes-minimum"
        }));
        builder.Services.AddScoped<PatientAuthHandler>();

        var app = builder.Build();
        app.UseRouting();
        app.MapPatientAuthEndpoints();
        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();
            var tenantId = Guid.NewGuid();

            using var regRes = await client.PostAsJsonAsync(
                $"/api/public/tenants/{tenantId}/auth/register",
                new PatientRegisterRequest("Bui Lan", "lan@clinic.vn", "0988777666", "SecretPass!2026"));
            Assert.Equal(HttpStatusCode.OK, regRes.StatusCode);
            var regBody = await regRes.Content.ReadFromJsonAsync<PatientRegisterResponse>();
            Assert.NotNull(regBody?.DevSandboxOtp);

            using var verifyRes = await client.PostAsJsonAsync(
                $"/api/public/tenants/{tenantId}/auth/verify-otp",
                new PatientVerifyOtpRequest("lan@clinic.vn", "register_verify", regBody!.DevSandboxOtp!));
            Assert.Equal(HttpStatusCode.OK, verifyRes.StatusCode);
            var verifyBody = await verifyRes.Content.ReadFromJsonAsync<PatientVerifyOtpResponse>();
            Assert.True(verifyBody?.Verified);
            Assert.False(string.IsNullOrWhiteSpace(verifyBody?.AccessToken));

            using var loginRes = await client.PostAsJsonAsync(
                $"/api/public/tenants/{tenantId}/auth/login",
                new PatientLoginRequest("lan@clinic.vn", "SecretPass!2026"));
            Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
            var loginBody = await loginRes.Content.ReadFromJsonAsync<PatientLoginResponse>();
            Assert.Equal(RoleNames.Patient, loginBody?.Role);
            Assert.Equal(regBody.PatientId, loginBody?.PatientId);
        }
        finally
        {
            await app.DisposeAsync();
        }
    }

    [Fact]
    public void Migration0002_MatchesInitSqlParity()
    {
        var repoRoot = ResolveRepoRoot();
        var migrationPath = Path.Combine(
            repoRoot,
            "backend", "services", "identity-service", "src",
            "IdentityService.Infrastructure", "Migrations",
            "0002_create_patient_accounts_and_otp.sql");
        var initSqlPath = Path.Combine(repoRoot, "infrastructure", "postgres", "init.sql");

        var migrationSql = File.ReadAllText(migrationPath);
        var initSql = File.ReadAllText(initSqlPath);

        Assert.Contains("identity.patient_accounts", migrationSql, StringComparison.Ordinal);
        Assert.Contains("identity.patient_otp_challenges", migrationSql, StringComparison.Ordinal);
        Assert.Contains("idx_patient_accounts_tenant_email", migrationSql, StringComparison.Ordinal);
        Assert.Contains("idx_patient_otp_challenges_lookup", migrationSql, StringComparison.Ordinal);
        Assert.Contains("identity.patient_accounts", initSql, StringComparison.Ordinal);
        Assert.Contains("identity.patient_otp_challenges", initSql, StringComparison.Ordinal);
    }

    private static string ResolveRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "infrastructure", "postgres", "init.sql")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private static PatientAuthHandler CreateHandler(
        InMemoryPatientAuthRepository repo,
        ICustomerPatientLinker linker,
        bool externalProviderEnabled = false)
    {
        return new PatientAuthHandler(
            repo,
            linker,
            new PatientJwtTokenIssuer(new ClinicAdminJwtOptions
            {
                Enabled = true,
                Issuer = "clinic-saas-identity",
                Audience = "clinic-saas-api",
                SigningKey = "clinic-saas-test-signing-key-32-bytes-minimum"
            }),
            new PatientPasswordHasher(),
            new PatientOtpDeliveryOptions { ExternalProviderEnabled = externalProviderEnabled });
    }

    private sealed class InMemoryPatientAuthRepository : IPatientAuthRepository
    {
        private readonly List<PatientAccountRecord> _accounts = [];
        private readonly List<PatientOtpChallengeRecord> _challenges = [];

        public void SeedAccount(PatientAccountRecord account) => _accounts.Add(account);

        public void ForceExpireLatestChallenge(Guid tenantId, string email, string purpose)
        {
            var idx = _challenges.FindLastIndex(c =>
                c.TenantId == tenantId
                && string.Equals(c.Recipient, email, StringComparison.OrdinalIgnoreCase)
                && c.Purpose == purpose);
            if (idx >= 0)
            {
                _challenges[idx] = _challenges[idx] with { ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(-5) };
            }
        }

        public Task<PatientAccountRecord?> GetAccountByEmailAsync(Guid tenantId, string normalizedEmail, CancellationToken cancellationToken)
        {
            var account = _accounts.FirstOrDefault(a =>
                a.TenantId == tenantId && string.Equals(a.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(account);
        }

        public Task<PatientAccountRecord?> GetAccountByIdAsync(Guid tenantId, Guid accountId, CancellationToken cancellationToken)
        {
            var account = _accounts.FirstOrDefault(a =>
                a.TenantId == tenantId && a.Id == accountId);
            return Task.FromResult(account);
        }

        public Task<bool> CreateAccountWithOtpAsync(PatientAccountRecord account, PatientOtpChallengeRecord challenge, CancellationToken cancellationToken)
        {
            if (_accounts.Any(a => a.TenantId == account.TenantId && string.Equals(a.Email, account.Email, StringComparison.OrdinalIgnoreCase)))
            {
                return Task.FromResult(false);
            }

            _accounts.Add(account);
            _challenges.Add(challenge);
            return Task.FromResult(true);
        }

        public Task UpdatePatientIdAsync(Guid tenantId, Guid accountId, Guid patientId, CancellationToken cancellationToken)
        {
            var idx = _accounts.FindIndex(a => a.TenantId == tenantId && a.Id == accountId);
            if (idx >= 0)
            {
                _accounts[idx] = _accounts[idx] with { PatientId = patientId, UpdatedAtUtc = DateTimeOffset.UtcNow };
            }
            return Task.CompletedTask;
        }

        public Task UpdateLastLoginAsync(Guid tenantId, Guid accountId, DateTimeOffset lastLoginAtUtc, CancellationToken cancellationToken)
        {
            var idx = _accounts.FindIndex(a => a.TenantId == tenantId && a.Id == accountId);
            if (idx >= 0)
            {
                _accounts[idx] = _accounts[idx] with { LastLoginAtUtc = lastLoginAtUtc, UpdatedAtUtc = lastLoginAtUtc };
            }
            return Task.CompletedTask;
        }

        public Task CreateOtpChallengeAsync(PatientOtpChallengeRecord challenge, CancellationToken cancellationToken)
        {
            _challenges.Add(challenge);
            return Task.CompletedTask;
        }

        public Task<PatientOtpChallengeRecord?> GetLatestActiveOtpChallengeAsync(Guid tenantId, string recipient, string purpose, CancellationToken cancellationToken)
        {
            var challenge = _challenges
                .Where(c => c.TenantId == tenantId
                    && string.Equals(c.Recipient, recipient, StringComparison.OrdinalIgnoreCase)
                    && c.Purpose == purpose
                    && c.ConsumedAtUtc is null)
                .OrderByDescending(c => c.CreatedAtUtc)
                .FirstOrDefault();
            return Task.FromResult(challenge);
        }

        public Task IncrementOtpAttemptAsync(Guid tenantId, Guid challengeId, CancellationToken cancellationToken)
        {
            var idx = _challenges.FindIndex(c => c.TenantId == tenantId && c.Id == challengeId);
            if (idx >= 0)
            {
                _challenges[idx] = _challenges[idx] with { AttemptCount = _challenges[idx].AttemptCount + 1 };
            }
            return Task.CompletedTask;
        }

        public Task CompleteOtpVerificationAsync(
            Guid tenantId,
            Guid challengeId,
            Guid? accountId,
            string purpose,
            string? newPasswordHash,
            Guid? resolvedPatientId,
            DateTimeOffset consumedAtUtc,
            CancellationToken cancellationToken)
        {
            var cIdx = _challenges.FindIndex(c => c.TenantId == tenantId && c.Id == challengeId);
            if (cIdx >= 0)
            {
                _challenges[cIdx] = _challenges[cIdx] with { ConsumedAtUtc = consumedAtUtc };
            }

            if (accountId is not null)
            {
                var aIdx = _accounts.FindIndex(a => a.TenantId == tenantId && a.Id == accountId.Value);
                if (aIdx >= 0)
                {
                    var acc = _accounts[aIdx];
                    _accounts[aIdx] = acc with
                    {
                        IsVerified = purpose == "register_verify" || newPasswordHash is not null ? true : acc.IsVerified,
                        Status = purpose == "register_verify" || newPasswordHash is not null ? "active" : acc.Status,
                        PasswordHash = newPasswordHash ?? acc.PasswordHash,
                        PatientId = acc.PatientId ?? resolvedPatientId,
                        UpdatedAtUtc = consumedAtUtc
                    };
                }
            }

            return Task.CompletedTask;
        }
    }
}
