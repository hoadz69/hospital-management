using CustomerService.Application.Patients;
using Microsoft.AspNetCore.DataProtection;

namespace CustomerService.Infrastructure.Security;

/// <summary>
/// Mã hóa field PII bệnh nhân bằng ASP.NET Core Data Protection trước khi ghi database.
/// </summary>
public sealed class DataProtectionPatientFieldProtector : IPatientFieldProtector
{
    private const string ProtectedPrefix = "enc:v1:";
    private readonly IDataProtector _protector;

    /// <summary>
    /// Tạo protector theo purpose riêng cho Customer Service patient PII.
    /// </summary>
    /// <param name="provider">Provider Data Protection đã được cấu hình trong DI.</param>
    public DataProtectionPatientFieldProtector(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("ClinicSaaS.CustomerService.PatientFields.v1");
    }

    /// <inheritdoc />
    public string Protect(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        if (value.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
            return value;

        return ProtectedPrefix + _protector.Protect(value);
    }

    /// <inheritdoc />
    public string Unprotect(string value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;
        if (!value.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
            return value;

        return _protector.Unprotect(value[ProtectedPrefix.Length..]);
    }
}
