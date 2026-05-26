using System.Reflection;

namespace ReportService.Domain;

/// <summary>
/// Marker assembly cho Domain layer của Report Service.
/// </summary>
public static class AssemblyReference
{
    /// <summary>
    /// Assembly hiện tại, dùng khi cần scan type theo boundary domain.
    /// </summary>
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
