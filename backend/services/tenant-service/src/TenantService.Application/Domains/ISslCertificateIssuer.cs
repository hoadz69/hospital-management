using ClinicSaaS.Contracts.Domains;

namespace TenantService.Application.Domains;

/// <summary>
/// Port Application cho thao tac cap SSL, tach khoi HTTP handler va provider/ACME cu the.
/// </summary>
public interface ISslCertificateIssuer
{
    /// <summary>
    /// Cap SSL cho domain da duoc DNS verified; implementation provider phai tu xu ly secret/certificate trong boundary an toan.
    /// </summary>
    /// <param name="request">Ngu canh tenant/domain can cap SSL.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O neu provider co goi mang.</param>
    /// <returns>Metadata SSL an toan de persist, khong chua certificate hay private key.</returns>
    Task<SslCertificateIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Request issuance da duoc Tenant Service validate tenant/domain/DNS state.
/// </summary>
/// <param name="TenantId">Tenant so huu domain can cap SSL.</param>
/// <param name="DomainId">Domain can cap SSL.</param>
/// <param name="DomainName">Ten domain hien thi da luu trong registry.</param>
/// <param name="DnsRecords">Snapshot DNS records da verified de provider co ngu canh kiem tra.</param>
public sealed record SslCertificateIssuanceRequest(
    Guid TenantId,
    Guid DomainId,
    string DomainName,
    IReadOnlyList<DomainDnsRecordResponse> DnsRecords);

/// <summary>
/// Ket qua cap SSL da duoc chuan hoa thanh metadata an toan cho repository.
/// </summary>
/// <param name="SslStatus">Trang thai SSL can persist: `issued` hoac `failed`.</param>
/// <param name="SslIssuer">Issuer an toan de hien thi neu cap thanh cong.</param>
/// <param name="ExpiresAt">Thoi diem het han certificate neu cap thanh cong.</param>
/// <param name="StatusMessage">Thong diep an toan cho FE/audit, khong chua secret.</param>
/// <param name="CertificateReference">Opaque reference toi certificate trong store ben ngoai PostgreSQL; khong phai PEM/body.</param>
/// <param name="FingerprintSha256">Fingerprint SHA-256 an toan de audit/edge verify neu provider tra ve.</param>
/// <param name="NotBefore">Thoi diem certificate bat dau hop le neu cap thanh cong.</param>
/// <param name="RenewalDueAt">Thoi diem worker co the len lich renew truoc khi het han.</param>
public sealed record SslCertificateIssuanceResult(
    string SslStatus,
    string? SslIssuer,
    DateTimeOffset? ExpiresAt,
    string StatusMessage,
    string? CertificateReference = null,
    string? FingerprintSha256 = null,
    DateTimeOffset? NotBefore = null,
    DateTimeOffset? RenewalDueAt = null);

/// <summary>
/// Issuer mac dinh khi chua cau hinh ACME/provider that; worker goi vao se persist failed an toan.
/// </summary>
public sealed class DisabledSslCertificateIssuer : ISslCertificateIssuer
{
    /// <summary>
    /// Instance stateless dung cho constructor mac dinh cua handler.
    /// </summary>
    public static readonly DisabledSslCertificateIssuer Instance = new();

    private DisabledSslCertificateIssuer()
    {
    }

    /// <inheritdoc />
    public Task<SslCertificateIssuanceResult> IssueAsync(
        SslCertificateIssuanceRequest request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(new SslCertificateIssuanceResult(
            "failed",
            null,
            null,
            "SSL issuer provider is not configured."));
    }
}
