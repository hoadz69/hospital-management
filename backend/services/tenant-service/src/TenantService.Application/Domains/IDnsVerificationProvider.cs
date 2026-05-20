using ClinicSaaS.Contracts.Domains;

namespace TenantService.Application.Domains;

/// <summary>
/// Port application de kiem tra DNS domain ma khong de request handler phu thuoc provider ben ngoai.
/// </summary>
public interface IDnsVerificationProvider
{
    /// <summary>
    /// Kiem tra DNS record cua domain theo nguon provider duoc cau hinh.
    /// </summary>
    /// <param name="request">Ngu canh domain va DNS records hien tai can verify.</param>
    /// <param name="cancellationToken">Token huy thao tac I/O neu provider co goi mang.</param>
    /// <returns>Ket qua DNS da duoc chuan hoa de repository persist.</returns>
    Task<DnsVerificationResult> VerifyAsync(
        DnsVerificationRequest request,
        CancellationToken cancellationToken);
}

/// <summary>
/// Request DNS verification da duoc Tenant Service validate tenant/domain scope.
/// </summary>
/// <param name="TenantId">Tenant so huu domain can verify.</param>
/// <param name="DomainId">Domain can verify DNS.</param>
/// <param name="DomainName">Ten domain hien thi da luu trong registry.</param>
/// <param name="CurrentDnsStatus">Trang thai DNS persisted truoc lan verify nay.</param>
/// <param name="ExpectedRecords">DNS records hien tai FE dang hien thi cho owner.</param>
public sealed record DnsVerificationRequest(
    Guid TenantId,
    Guid DomainId,
    string DomainName,
    string CurrentDnsStatus,
    IReadOnlyList<DomainDnsRecordResponse> ExpectedRecords);

/// <summary>
/// Ket qua provider tra ve sau khi verify DNS domain.
/// </summary>
/// <param name="DnsStatus">Trang thai DNS tong hop can persist.</param>
/// <param name="DnsRecords">Snapshot DNS records can persist kem status/actual value moi.</param>
/// <param name="StatusMessage">Thong diep an toan cho FE va audit noi bo.</param>
public sealed record DnsVerificationResult(
    string DnsStatus,
    IReadOnlyList<DomainDnsRecordResponse> DnsRecords,
    string StatusMessage);

/// <summary>
/// Provider mac dinh cho giai doan chua ket noi DNS provider that; chi chuan hoa state retry noi bo.
/// </summary>
public sealed class PendingDnsVerificationProvider : IDnsVerificationProvider
{
    /// <summary>
    /// Instance stateless dung cho constructor mac dinh cua handler.
    /// </summary>
    public static readonly PendingDnsVerificationProvider Instance = new();

    private PendingDnsVerificationProvider()
    {
    }

    /// <inheritdoc />
    public Task<DnsVerificationResult> VerifyAsync(
        DnsVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var dnsStatus = string.Equals(request.CurrentDnsStatus, "verified", StringComparison.OrdinalIgnoreCase)
            ? "verified"
            : "propagating";
        var message = string.Equals(dnsStatus, "verified", StringComparison.Ordinal)
            ? "DNS already verified. Retry timestamp updated."
            : "DNS retry accepted. Next automated check scheduled.";
        var records = request.ExpectedRecords.Count > 0
            ? request.ExpectedRecords.Select(record => record with
            {
                Status = dnsStatus,
                Message = record.Message ?? "CNAME should point to the Clinic SaaS gateway."
            }).ToArray()
            : [new DomainDnsRecordResponse(
                "CNAME",
                request.DomainName,
                "cname.clinicos.local",
                null,
                dnsStatus,
                "CNAME should point to the Clinic SaaS gateway.")];

        return Task.FromResult(new DnsVerificationResult(dnsStatus, records, message));
    }
}
