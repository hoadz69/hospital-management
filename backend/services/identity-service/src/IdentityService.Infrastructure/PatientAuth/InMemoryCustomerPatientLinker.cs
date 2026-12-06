using System.Collections.Concurrent;
using IdentityService.Application.PatientAuth;

namespace IdentityService.Infrastructure.PatientAuth;

/// <summary>
/// Fallback in-memory linker dùng cho unit test khi chưa cấu hình `CUSTOMER_SERVICE_URL`.
/// </summary>
public sealed class InMemoryCustomerPatientLinker : ICustomerPatientLinker
{
    private readonly ConcurrentDictionary<string, Guid> _linkedPatients = new(StringComparer.Ordinal);

    public Task<Guid?> ResolvePatientIdAsync(
        Guid tenantId,
        string fullName,
        string email,
        string? phone,
        CancellationToken cancellationToken)
    {
        var key = $"{tenantId:D}:{email.Trim().ToLowerInvariant()}";
        var patientId = _linkedPatients.GetOrAdd(key, _ => Guid.NewGuid());
        return Task.FromResult<Guid?>(patientId);
    }
}
