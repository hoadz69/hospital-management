using System.Net;
using ClinicSaaS.Contracts.Domains;
using TenantService.Application.Domains;

namespace TenantService.Infrastructure.Dns;

/// <summary>
/// Adapter DNS verification dung resolver he thong, khong can secret hay provider token.
/// </summary>
public sealed class SystemDnsVerificationProvider : IDnsVerificationProvider
{
    private const string VerifiedStatus = "verified";
    private const string PropagatingStatus = "propagating";
    private const string FailedStatus = "failed";

    private readonly IDnsLookupClient _lookupClient;

    /// <summary>
    /// Khoi tao DNS verification adapter voi lookup client co the thay the trong test.
    /// </summary>
    /// <param name="lookupClient">Client doc DNS record tu he thong hoac fake trong test.</param>
    public SystemDnsVerificationProvider(IDnsLookupClient lookupClient)
    {
        _lookupClient = lookupClient;
    }

    /// <inheritdoc />
    public async Task<DnsVerificationResult> VerifyAsync(
        DnsVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var records = new List<DomainDnsRecordResponse>(request.ExpectedRecords.Count);
        var hasFailure = false;

        foreach (var record in request.ExpectedRecords)
        {
            try
            {
                var lookup = await _lookupClient.LookupAsync(record.Host, cancellationToken);
                records.Add(ToVerifiedOrPropagatingRecord(record, lookup));
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                hasFailure = true;
                records.Add(record with
                {
                    ActualValue = null,
                    Status = FailedStatus,
                    Message = "DNS provider lookup failed safely."
                });
            }
        }

        if (records.Count == 0)
        {
            records.Add(new DomainDnsRecordResponse(
                "CNAME",
                request.DomainName,
                "cname.clinicos.local",
                null,
                PropagatingStatus,
                "CNAME should point to the Clinic SaaS gateway."));
        }

        if (hasFailure)
        {
            return new DnsVerificationResult(
                FailedStatus,
                records,
                "DNS provider lookup failed safely.");
        }

        var dnsStatus = records.All(record => string.Equals(record.Status, VerifiedStatus, StringComparison.Ordinal))
            ? VerifiedStatus
            : PropagatingStatus;
        var statusMessage = string.Equals(dnsStatus, VerifiedStatus, StringComparison.Ordinal)
            ? "DNS verified by provider lookup."
            : "DNS records are still propagating.";

        return new DnsVerificationResult(dnsStatus, records, statusMessage);
    }

    private static DomainDnsRecordResponse ToVerifiedOrPropagatingRecord(
        DomainDnsRecordResponse record,
        DnsLookupResult lookup)
    {
        var actualValue = lookup.CanonicalName ?? lookup.Aliases.FirstOrDefault();
        var expected = Normalize(record.ExpectedValue);
        var isVerified = string.Equals(record.RecordType, "CNAME", StringComparison.OrdinalIgnoreCase)
            && lookup.AllNames.Any(name => string.Equals(Normalize(name), expected, StringComparison.Ordinal));

        return record with
        {
            ActualValue = actualValue,
            Status = isVerified ? VerifiedStatus : PropagatingStatus,
            Message = isVerified
                ? "CNAME matched provider lookup."
                : "DNS record has not propagated to expected value."
        };
    }

    private static string Normalize(string value)
        => value.Trim().TrimEnd('.').ToLowerInvariant();
}

/// <summary>
/// Client doc DNS tu he thong, tach rieng de unit test provider khong phu thuoc network.
/// </summary>
public interface IDnsLookupClient
{
    /// <summary>
    /// Resolve host ve canonical name va alias neu resolver he thong tra ve.
    /// </summary>
    /// <param name="host">Host DNS can lookup.</param>
    /// <param name="cancellationToken">Token huy thao tac lookup.</param>
    /// <returns>Ket qua lookup da chuan hoa toi thieu cho verification.</returns>
    Task<DnsLookupResult> LookupAsync(string host, CancellationToken cancellationToken);
}

/// <summary>
/// Ket qua lookup DNS toi thieu de so khop CNAME target.
/// </summary>
/// <param name="CanonicalName">Canonical host name resolver tra ve neu co.</param>
/// <param name="Aliases">Danh sach alias resolver tra ve neu co.</param>
public sealed record DnsLookupResult(string? CanonicalName, IReadOnlyList<string> Aliases)
{
    /// <summary>
    /// Tat ca ten DNS co the dung de so khop expected value.
    /// </summary>
    public IEnumerable<string> AllNames
        => string.IsNullOrWhiteSpace(CanonicalName)
            ? Aliases
            : Aliases.Prepend(CanonicalName);
}

/// <summary>
/// DNS lookup client dung `System.Net.Dns`; khong doc secret hay config provider.
/// </summary>
public sealed class SystemDnsLookupClient : IDnsLookupClient
{
    /// <inheritdoc />
    public async Task<DnsLookupResult> LookupAsync(string host, CancellationToken cancellationToken)
    {
        var entry = await System.Net.Dns.GetHostEntryAsync(host, cancellationToken);
        return new DnsLookupResult(entry.HostName, entry.Aliases);
    }
}
