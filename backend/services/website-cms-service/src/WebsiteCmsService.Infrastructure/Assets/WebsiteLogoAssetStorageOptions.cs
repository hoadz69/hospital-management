namespace WebsiteCmsService.Infrastructure.Assets;

/// <summary>
/// Cấu hình filesystem storage cho logo Website CMS theo tenant.
/// </summary>
public sealed class WebsiteLogoAssetStorageOptions
{
    /// <summary>
    /// Tên section cấu hình asset storage.
    /// </summary>
    public const string SectionName = "WebsiteCms:Assets";

    /// <summary>
    /// Đường dẫn absolute tới thư mục asset root được mount ngoài repo.
    /// </summary>
    public string? AssetRootPath { get; init; }

    /// <summary>
    /// Prefix public URL dùng để render asset tenant trên public website.
    /// </summary>
    public string PublicBasePath { get; init; } = "/assets/tenants";

    /// <summary>
    /// Kích thước tối đa cho một file logo.
    /// </summary>
    public long MaxLogoBytes { get; init; } = 1_048_576;

    /// <summary>
    /// Resolve và validate asset root path trước khi đọc/ghi file.
    /// </summary>
    /// <returns>DirectoryInfo của thư mục asset root absolute.</returns>
    public DirectoryInfo ResolveAssetRootDirectory()
    {
        if (string.IsNullOrWhiteSpace(AssetRootPath)
            || AssetRootPath.Contains('<', StringComparison.Ordinal)
            || AssetRootPath.Contains('>', StringComparison.Ordinal)
            || AssetRootPath.Contains("${", StringComparison.Ordinal)
            || AssetRootPath.Contains('}', StringComparison.Ordinal)
            || !Path.IsPathRooted(AssetRootPath))
        {
            throw new InvalidOperationException(
                "WebsiteCms:Assets:AssetRootPath must be an absolute runtime-mounted directory path.");
        }

        return new DirectoryInfo(Path.GetFullPath(AssetRootPath));
    }
}
