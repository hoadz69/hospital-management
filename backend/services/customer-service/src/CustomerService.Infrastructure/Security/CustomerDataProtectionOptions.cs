namespace CustomerService.Infrastructure.Security;

/// <summary>
/// Cấu hình key ring cho ASP.NET Data Protection của Customer Service.
/// </summary>
public sealed class CustomerDataProtectionOptions
{
    /// <summary>
    /// Tên section cấu hình dùng để bind từ appsettings hoặc biến môi trường.
    /// </summary>
    public const string SectionName = "CustomerService:DataProtection";

    /// <summary>
    /// Đường dẫn absolute tới thư mục key ring được mount ngoài repo khi runtime muốn persist key.
    /// </summary>
    public string? KeyRingPath { get; init; }

    /// <summary>
    /// Cho biết runtime đã cấu hình explicit key ring path hay chưa.
    /// </summary>
    public bool HasConfiguredKeyRingPath => KeyRingPath is not null && KeyRingPath.Length > 0;

    /// <summary>
    /// Resolve và validate thư mục key ring trước khi đăng ký Data Protection.
    /// </summary>
    /// <returns>Thông tin thư mục key ring đã resolve absolute path.</returns>
    public DirectoryInfo ResolveKeyRingDirectory()
    {
        if (KeyRingPath is null)
        {
            throw new InvalidOperationException(
                "CustomerService:DataProtection:KeyRingPath is not configured.");
        }

        if (string.IsNullOrWhiteSpace(KeyRingPath)
            || KeyRingPath.Contains('<', StringComparison.Ordinal)
            || KeyRingPath.Contains('>', StringComparison.Ordinal)
            || KeyRingPath.Contains("${", StringComparison.Ordinal)
            || KeyRingPath.Contains('}', StringComparison.Ordinal)
            || !Path.IsPathRooted(KeyRingPath))
        {
            throw new InvalidOperationException(
                "CustomerService:DataProtection:KeyRingPath must be an absolute runtime-mounted directory path.");
        }

        return new DirectoryInfo(Path.GetFullPath(KeyRingPath));
    }
}
