using System.Security.Cryptography;
using System.Text;
using IdentityService.Application.Auth;
using Microsoft.Extensions.Options;

namespace IdentityService.Infrastructure.Auth;

/// <summary>
/// Service sinh refresh token ngẫu nhiên an toàn và lưu hash SHA-256 vào `identity.refresh_tokens`.
/// </summary>
public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly IRefreshTokenRepository _repository;
    private readonly ClinicAdminJwtOptions _options;

    public RefreshTokenService(
        IRefreshTokenRepository repository,
        IOptions<ClinicAdminJwtOptions> options)
        : this(repository, options.Value)
    {
    }

    public RefreshTokenService(
        IRefreshTokenRepository repository,
        ClinicAdminJwtOptions options)
    {
        _repository = repository;
        _options = options;
    }

    public string GeneratePlaintextToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string ComputeTokenHash(string plaintextToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plaintextToken));
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public DateTimeOffset ComputeExpiresAtUtc(DateTimeOffset issuedAtUtc)
    {
        var ttl = _options.RefreshTokenTtl > TimeSpan.Zero
            ? _options.RefreshTokenTtl
            : TimeSpan.FromDays(14);
        return issuedAtUtc.Add(ttl);
    }

    public async Task<IssuedRefreshToken> IssueAsync(
        Guid tenantId,
        Guid subjectId,
        string subjectType,
        string role,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var plaintextToken = GeneratePlaintextToken();
        var expiresAtUtc = ComputeExpiresAtUtc(now);

        var record = new RefreshTokenRecord(
            Guid.NewGuid(),
            tenantId,
            subjectId,
            subjectType,
            role,
            ComputeTokenHash(plaintextToken),
            expiresAtUtc,
            RevokedAtUtc: null,
            CreatedAtUtc: now);

        await _repository.CreateAsync(record, cancellationToken);
        return new IssuedRefreshToken(plaintextToken, expiresAtUtc);
    }
}
