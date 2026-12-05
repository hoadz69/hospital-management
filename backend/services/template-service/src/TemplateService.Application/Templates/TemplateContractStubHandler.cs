using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Templates;

namespace TemplateService.Application.Templates;

/// <summary>
/// Handler Application cho registry template in-memory và trạng thái active template đã persist.
/// </summary>
/// <param name="tenantContextAccessor">Accessor cung cấp tenant context của request hiện tại.</param>
/// <param name="templateStateRepository">Repository lưu và đọc trạng thái active template theo tenant.</param>
public sealed class TemplateContractStubHandler(
    ITenantContextAccessor tenantContextAccessor,
    ITenantTemplateStateRepository templateStateRepository)
{
    private static readonly string[] SupportedModes = ["full", "style-only", "content-only"];
    private static readonly TemplateDetailResponse[] Templates =
    [
        new(
            "dental",
            "Dental Care",
            "Dental",
            "Template nha khoa với hero slider, dịch vụ nổi bật và booking CTA.",
            "/assets/templates/dental-preview.webp",
            SupportedModes,
            ["heroSlider", "services", "doctors", "pricing", "testimonials"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0E7C86",
                ["secondary"] = "#2563EB",
                ["radius"] = "8px"
            }),
        new(
            "general",
            "General Clinic",
            "General",
            "Template phòng khám tổng quát cho public website MVP.",
            "/assets/templates/general-preview.webp",
            SupportedModes,
            ["heroSlider", "services", "doctors", "contact"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0F766E",
                ["secondary"] = "#334155",
                ["radius"] = "8px"
            })
    ];

    private static readonly TemplateDetailResponse[] V3Templates =
    [
        new(
            "dental-smile-v3",
            "Nha khoa",
            "Răng Hàm Mặt & Thẩm mỹ",
            "Tối ưu cho bảng giá bọc sứ, niềng răng, thư viện trước-sau và đặt lịch nha sĩ nhanh.",
            "/assets/templates/dental-smile-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "payments", "notifications"],
            new Dictionary<string, string>
            {
                ["primary"] = "#1E5BD6",
                ["secondary"] = "#14B8A6",
                ["surfaceTint"] = "#EFF6FF"
            }),
        new(
            "optic-care-v3",
            "Nhãn khoa",
            "Khám mắt & Phẫu thuật khúc xạ",
            "Bố cục tương phản cao dễ đọc, nhấn mạnh quy trình đo khúc xạ, Lasik và lịch tái khám.",
            "/assets/templates/optic-care-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "reports", "notifications"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0284C7",
                ["secondary"] = "#0EA5E9",
                ["surfaceTint"] = "#F0F9FF"
            }),
        new(
            "happy-kids-v3",
            "Nhi khoa",
            "Chăm sóc trẻ em & Tiêm chủng",
            "Tông màu thân thiện gia đình, nổi bật lịch tiêm vắc-xin, khám hô hấp và khung giờ bác sĩ nhi.",
            "/assets/templates/happy-kids-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "notifications"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0D9488",
                ["secondary"] = "#F59E0B",
                ["surfaceTint"] = "#F0FDFA"
            }),
        new(
            "medicore-general-v3",
            "Đa khoa",
            "Phòng khám Đa khoa tiêu chuẩn",
            "Cấu trúc đa chuyên khoa linh hoạt, hỗ trợ tìm bác sĩ theo khoa, gói khám sức khỏe doanh nghiệp.",
            "/assets/templates/medicore-general-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "payments", "reports", "notifications"],
            new Dictionary<string, string>
            {
                ["primary"] = "#1D4ED8",
                ["secondary"] = "#10B981",
                ["surfaceTint"] = "#F8FAFC"
            }),
        new(
            "derma-glow-v3",
            "Da liễu",
            "Da liễu điều trị & Thẩm mỹ nội khoa",
            "Thiết kế tinh giản hiện đại cho liệu trình trị mụn, laser, chăm sóc da chuẩn y khoa.",
            "/assets/templates/derma-glow-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "payments"],
            new Dictionary<string, string>
            {
                ["primary"] = "#7C3AED",
                ["secondary"] = "#EC4899",
                ["surfaceTint"] = "#F5F3FF"
            }),
        new(
            "custom-canvas-v3",
            "Tùy chỉnh",
            "Khung trắng mở rộng cho chuỗi phòng khám",
            "Cho phép đội ngũ thiết kế hoặc tenant Enterprise tự lắp ghép section theo token V3 riêng.",
            "/assets/templates/custom-canvas-v3-preview.webp",
            SupportedModes,
            ["website", "booking", "catalog", "payments", "reports", "notifications"],
            new Dictionary<string, string>
            {
                ["primary"] = "#0F172A",
                ["secondary"] = "#1E5BD6",
                ["surfaceTint"] = "#F1F5F9"
            })
    ];

    /// <summary>
    /// Trả template registry dummy toàn platform để giữ tương thích ngược cho endpoint `/api/templates`.
    /// </summary>
    /// <returns>Danh sách template summary cho Owner/Clinic Admin.</returns>
    public TemplateListResponse ListTemplates()
    {
        return new TemplateListResponse(Templates.Select(ToSummary).ToArray());
    }

    /// <summary>
    /// Trả chi tiết template theo key (hỗ trợ cả legacy key và V3 template key).
    /// </summary>
    /// <param name="templateKey">Khóa template cần lấy.</param>
    /// <returns>Kết quả chứa template detail hoặc lỗi not found.</returns>
    public Result<TemplateDetailResponse> GetTemplate(string templateKey)
    {
        var template = FindTemplateByKey(templateKey);

        return template is null
            ? Result<TemplateDetailResponse>.Failure(TemplateContractErrors.NotFound(templateKey))
            : Result<TemplateDetailResponse>.Success(template);
    }

    /// <summary>
    /// Persist active template sau khi validate tenant và mode.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="request">Payload apply template.</param>
    /// <param name="cancellationToken">Token hủy thao tác từ request hiện tại.</param>
    /// <returns>Kết quả apply đã persist hoặc lỗi validation/not found.</returns>
    public async Task<Result<TemplateApplyResponse>> ApplyTemplateAsync(
        Guid tenantId,
        ApplyTemplateRequest request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateTenantAndRequest(tenantId, request.TemplateKey, request.Mode);
        if (validation is not null)
        {
            return Result<TemplateApplyResponse>.Failure(validation);
        }

        var response = await templateStateRepository.UpsertActiveTemplateAsync(
            tenantId,
            request.TemplateKey,
            request.Mode,
            request.RequestedBy,
            reason: null,
            cancellationToken);

        return Result<TemplateApplyResponse>.Success(response);
    }

    /// <summary>
    /// Trả response apply template cho Owner Super Admin mà không yêu cầu tenant context Clinic Admin.
    /// </summary>
    /// <param name="tenantId">Tenant được Owner chọn để áp template.</param>
    /// <param name="request">Payload Owner apply template đã có lý do audit.</param>
    /// <param name="cancellationToken">Token hủy thao tác từ request hiện tại.</param>
    /// <returns>Kết quả apply đã persist hoặc lỗi validation/not found.</returns>
    public async Task<Result<TemplateApplyResponse>> ApplyTemplateAsOwnerAsync(
        Guid tenantId,
        OwnerApplyTemplateRequest request,
        CancellationToken cancellationToken)
    {
        var validation = ValidateOwnerRequest(request);
        if (validation is not null)
        {
            return Result<TemplateApplyResponse>.Failure(validation);
        }

        if (!SupportedModes.Contains(request.Mode, StringComparer.OrdinalIgnoreCase))
        {
            return Result<TemplateApplyResponse>.Failure(TemplateContractErrors.Validation(
                "mode",
                "Apply mode must be full, style-only, or content-only."));
        }

        if (FindTemplateByKey(request.TemplateKey) is null)
        {
            return Result<TemplateApplyResponse>.Failure(TemplateContractErrors.NotFound(request.TemplateKey));
        }

        var response = await templateStateRepository.UpsertActiveTemplateAsync(
            tenantId,
            request.TemplateKey,
            request.Mode,
            request.RequestedBy,
            request.Reason,
            cancellationToken);

        return Result<TemplateApplyResponse>.Success(response);
    }

    /// <summary>
    /// Đọc template active đã persist của tenant.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="cancellationToken">Token hủy thao tác từ request hiện tại.</param>
    /// <returns>Kết quả chứa active template đã persist hoặc lỗi not found.</returns>
    public async Task<Result<ActiveTemplateResponse>> GetActiveTemplateAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return Result<ActiveTemplateResponse>.Failure(scopeError);
        }

        var activeTemplate = await templateStateRepository.GetActiveTemplateAsync(tenantId, cancellationToken);
        return activeTemplate is null
            ? Result<ActiveTemplateResponse>.Failure(TemplateContractErrors.ActiveTemplateNotFound(tenantId))
            : Result<ActiveTemplateResponse>.Success(activeTemplate);
    }

    /// <summary>
    /// Trả diff preview dummy trước khi apply template.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="request">Payload apply template dùng để preview.</param>
    /// <returns>Kết quả chứa vùng thay đổi dự kiến.</returns>
    public Result<TemplateDiffResponse> PreviewDiff(Guid tenantId, ApplyTemplateRequest request)
    {
        var validation = ValidateTenantAndRequest(tenantId, request.TemplateKey, request.Mode);
        if (validation is not null)
        {
            return Result<TemplateDiffResponse>.Failure(validation);
        }

        string[] changedAreas = request.Mode switch
        {
            "style-only" => ["brandColors", "themeTokens"],
            "content-only" => ["homepageSections", "sampleCopy"],
            _ => ["brandColors", "themeTokens", "homepageSections", "sampleCopy", "sliders"]
        };

        return Result<TemplateDiffResponse>.Success(new TemplateDiffResponse(
            tenantId,
            request.TemplateKey,
            request.Mode,
            changedAreas));
    }

    private Error? ValidateTenantAndRequest(Guid tenantId, string templateKey, string mode)
    {
        var scopeError = ValidateTenantScope(tenantId);
        if (scopeError is not null)
        {
            return scopeError;
        }

        if (!SupportedModes.Contains(mode, StringComparer.OrdinalIgnoreCase))
        {
            return TemplateContractErrors.Validation("mode", "Apply mode must be full, style-only, or content-only.");
        }

        return FindTemplateByKey(templateKey) is not null
            ? null
            : TemplateContractErrors.NotFound(templateKey);
    }

    private static Error? ValidateOwnerRequest(OwnerApplyTemplateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.TemplateKey))
        {
            return TemplateContractErrors.Validation("templateKey", "Template key is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Mode))
        {
            return TemplateContractErrors.Validation("mode", "Apply mode is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return TemplateContractErrors.Validation("reason", "Reason is required.");
        }

        return string.IsNullOrWhiteSpace(request.RequestedBy)
            ? TemplateContractErrors.Validation("requestedBy", "Requested by is required.")
            : null;
    }

    private Error? ValidateTenantScope(Guid tenantId)
    {
        return string.Equals(
            tenantContextAccessor.Current.TenantId,
            tenantId.ToString(),
            StringComparison.OrdinalIgnoreCase)
            ? null
            : TemplateContractErrors.TenantMismatch;
    }

    private static TemplateDetailResponse? FindTemplateByKey(string templateKey)
    {
        if (string.IsNullOrWhiteSpace(templateKey))
        {
            return null;
        }

        return Templates.FirstOrDefault(item =>
                string.Equals(item.TemplateKey, templateKey, StringComparison.OrdinalIgnoreCase))
            ?? V3Templates.FirstOrDefault(item =>
                string.Equals(item.TemplateKey, templateKey, StringComparison.OrdinalIgnoreCase));
    }

    private static TemplateSummaryResponse ToSummary(TemplateDetailResponse template)
    {
        return new TemplateSummaryResponse(
            template.TemplateKey,
            template.Name,
            template.Specialty,
            template.PreviewImageUrl,
            template.SupportedModes);
    }
}
