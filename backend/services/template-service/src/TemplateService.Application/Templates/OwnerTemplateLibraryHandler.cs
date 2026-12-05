using ClinicSaaS.Contracts.Templates;

namespace TemplateService.Application.Templates;

/// <summary>
/// Handler Application cung cấp Global Template Library chuẩn V3 kèm thống kê số tenant đang sử dụng cho Owner Admin.
/// </summary>
/// <param name="templateStateRepository">Repository đọc trạng thái template active của các tenant.</param>
public sealed class OwnerTemplateLibraryHandler(ITenantTemplateStateRepository templateStateRepository)
{
    private const string LibrarySource = "template-service-db";
    private static readonly string[] SupportedModes = ["full", "style-only", "content-only"];

    private static readonly OwnerTemplateDefinition[] Catalog =
    [
        new(
            TemplateKey: "dental-smile-v3",
            Name: "Nha khoa",
            Specialty: "Răng Hàm Mặt & Thẩm mỹ",
            Tagline: "Tối ưu cho bảng giá bọc sứ, niềng răng, thư viện trước-sau và đặt lịch nha sĩ nhanh.",
            PrimaryColor: "#1E5BD6",
            AccentColor: "#14B8A6",
            SurfaceTint: "#EFF6FF",
            DefaultModules: ["website", "booking", "catalog", "payments", "notifications"],
            Version: "V3.2",
            Featured: true,
            Sections: ["Hero đặt lịch nhanh", "Bảng giá dịch vụ nha khoa", "Đội ngũ bác sĩ", "Thư viện ca lâm sàng"],
            PreviewImageUrl: "/assets/templates/dental-smile-v3-preview.webp"),
        new(
            TemplateKey: "optic-care-v3",
            Name: "Nhãn khoa",
            Specialty: "Khám mắt & Phẫu thuật khúc xạ",
            Tagline: "Bố cục tương phản cao dễ đọc, nhấn mạnh quy trình đo khúc xạ, Lasik và lịch tái khám.",
            PrimaryColor: "#0284C7",
            AccentColor: "#0EA5E9",
            SurfaceTint: "#F0F9FF",
            DefaultModules: ["website", "booking", "catalog", "reports", "notifications"],
            Version: "V3.2",
            Featured: false,
            Sections: ["Hero tầm soát thị lực", "Gói khám khúc xạ", "Thiết bị chẩn đoán", "Hỏi đáp phẫu thuật"],
            PreviewImageUrl: "/assets/templates/optic-care-v3-preview.webp"),
        new(
            TemplateKey: "happy-kids-v3",
            Name: "Nhi khoa",
            Specialty: "Chăm sóc trẻ em & Tiêm chủng",
            Tagline: "Tông màu thân thiện gia đình, nổi bật lịch tiêm vắc-xin, khám hô hấp và khung giờ bác sĩ nhi.",
            PrimaryColor: "#0D9488",
            AccentColor: "#F59E0B",
            SurfaceTint: "#F0FDFA",
            DefaultModules: ["website", "booking", "catalog", "notifications"],
            Version: "V3.1",
            Featured: true,
            Sections: ["Hero lịch tiêm chủng", "Gói khám định kỳ bé", "Bác sĩ nhi tận tâm", "Cẩm nang phụ huynh"],
            PreviewImageUrl: "/assets/templates/happy-kids-v3-preview.webp"),
        new(
            TemplateKey: "medicore-general-v3",
            Name: "Đa khoa",
            Specialty: "Phòng khám Đa khoa tiêu chuẩn",
            Tagline: "Cấu trúc đa chuyên khoa linh hoạt, hỗ trợ tìm bác sĩ theo khoa, gói khám sức khỏe doanh nghiệp.",
            PrimaryColor: "#1D4ED8",
            AccentColor: "#10B981",
            SurfaceTint: "#F8FAFC",
            DefaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
            Version: "V3.2",
            Featured: true,
            Sections: ["Hero tìm chuyên khoa", "Danh mục 8 chuyên khoa", "Gói khám tổng quát", "Hướng dẫn bảo hiểm"],
            PreviewImageUrl: "/assets/templates/medicore-general-v3-preview.webp"),
        new(
            TemplateKey: "derma-glow-v3",
            Name: "Da liễu",
            Specialty: "Da liễu điều trị & Thẩm mỹ nội khoa",
            Tagline: "Thiết kế tinh giản hiện đại cho liệu trình trị mụn, laser, chăm sóc da chuẩn y khoa.",
            PrimaryColor: "#7C3AED",
            AccentColor: "#EC4899",
            SurfaceTint: "#F5F3FF",
            DefaultModules: ["website", "booking", "catalog", "payments"],
            Version: "V3.1",
            Featured: false,
            Sections: ["Hero phác đồ da liễu", "Liệu trình chuyên sâu", "Công nghệ Laser", "Đánh giá khách hàng"],
            PreviewImageUrl: "/assets/templates/derma-glow-v3-preview.webp"),
        new(
            TemplateKey: "custom-canvas-v3",
            Name: "Tùy chỉnh",
            Specialty: "Khung trắng mở rộng cho chuỗi phòng khám",
            Tagline: "Cho phép đội ngũ thiết kế hoặc tenant Enterprise tự lắp ghép section theo token V3 riêng.",
            PrimaryColor: "#0F172A",
            AccentColor: "#1E5BD6",
            SurfaceTint: "#F1F5F9",
            DefaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
            Version: "V3.2",
            Featured: false,
            Sections: ["Canvas kéo-thả tự do", "Token thương hiệu riêng", "Header/Footer tùy biến", "CMS đa trang"],
            PreviewImageUrl: "/assets/templates/custom-canvas-v3-preview.webp")
    ];

    /// <summary>
    /// Lấy danh sách Global Template Library V3 kèm bộ lọc tìm kiếm, chuyên khoa và thống kê số tenant đang kích hoạt.
    /// </summary>
    /// <param name="search">Từ khóa tìm kiếm không phân biệt hoa thường theo mã, tên, chuyên khoa hoặc tagline.</param>
    /// <param name="specialty">Tên chuyên khoa cần lọc chính xác; bỏ qua khi null, rỗng hoặc bằng <c>all</c>.</param>
    /// <param name="cancellationToken">Token hủy thao tác từ request hiện tại.</param>
    /// <returns>Danh sách template đáp ứng bộ lọc cùng tổng số template và tổng tenant đang sử dụng trên platform.</returns>
    public async Task<OwnerTemplateListResponse> ListTemplatesAsync(
        string? search,
        string? specialty,
        CancellationToken cancellationToken)
    {
        var rawCounts = await templateStateRepository.GetActiveTemplateCountsByKeyAsync(cancellationToken);
        var normalizedCounts = NormalizeCounts(rawCounts);

        var allItems = Catalog
            .Select(definition => new OwnerTemplateLibraryItemResponse(
                TemplateKey: definition.TemplateKey,
                Name: definition.Name,
                Specialty: definition.Specialty,
                Tagline: definition.Tagline,
                PrimaryColor: definition.PrimaryColor,
                AccentColor: definition.AccentColor,
                SurfaceTint: definition.SurfaceTint,
                DefaultModules: definition.DefaultModules,
                ActiveTenantCount: normalizedCounts.GetValueOrDefault(definition.TemplateKey, 0),
                Version: definition.Version,
                Featured: definition.Featured,
                SupportedModes: SupportedModes,
                Sections: definition.Sections,
                PreviewImageUrl: definition.PreviewImageUrl))
            .ToArray();

        IEnumerable<OwnerTemplateLibraryItemResponse> filtered = allItems;

        var trimmedSpecialty = specialty?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedSpecialty)
            && !string.Equals(trimmedSpecialty, "all", StringComparison.OrdinalIgnoreCase))
        {
            filtered = filtered.Where(item =>
                string.Equals(item.Specialty, trimmedSpecialty, StringComparison.OrdinalIgnoreCase));
        }

        var trimmedSearch = search?.Trim();
        if (!string.IsNullOrWhiteSpace(trimmedSearch))
        {
            filtered = filtered.Where(item =>
                item.TemplateKey.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || item.Specialty.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                || item.Tagline.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase));
        }

        var items = filtered.ToArray();
        var totalActiveTenants = allItems.Sum(item => item.ActiveTenantCount);

        return new OwnerTemplateListResponse(
            Items: items,
            TotalTemplates: allItems.Length,
            TotalActiveTenants: totalActiveTenants,
            Source: LibrarySource);
    }

    private static Dictionary<string, int> NormalizeCounts(IReadOnlyDictionary<string, int> rawCounts)
    {
        var normalized = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in rawCounts)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value <= 0)
            {
                continue;
            }

            var canonicalKey = NormalizeTemplateKey(pair.Key);
            normalized[canonicalKey] = normalized.TryGetValue(canonicalKey, out var current)
                ? current + pair.Value
                : pair.Value;
        }

        return normalized;
    }

    private static string NormalizeTemplateKey(string templateKey)
    {
        var trimmed = templateKey.Trim();
        if (string.Equals(trimmed, "dental", StringComparison.OrdinalIgnoreCase))
        {
            return "dental-smile-v3";
        }

        if (string.Equals(trimmed, "general", StringComparison.OrdinalIgnoreCase))
        {
            return "medicore-general-v3";
        }

        return trimmed.ToLowerInvariant();
    }

    private sealed record OwnerTemplateDefinition(
        string TemplateKey,
        string Name,
        string Specialty,
        string Tagline,
        string PrimaryColor,
        string AccentColor,
        string SurfaceTint,
        IReadOnlyList<string> DefaultModules,
        string Version,
        bool Featured,
        IReadOnlyList<string> Sections,
        string PreviewImageUrl);
}
