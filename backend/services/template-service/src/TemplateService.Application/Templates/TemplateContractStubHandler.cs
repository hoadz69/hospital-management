using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Templates;

namespace TemplateService.Application.Templates;

/// <summary>
/// Handler Application cho registry template in-memory và trạng thái active template đã persist.
/// </summary>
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

    /// <summary>
    /// Trả template registry dummy toàn platform.
    /// </summary>
    /// <returns>Danh sách template summary cho Owner/Clinic Admin.</returns>
    public TemplateListResponse ListTemplates()
    {
        return new TemplateListResponse(Templates.Select(ToSummary).ToArray());
    }

    /// <summary>
    /// Trả chi tiết template dummy theo key.
    /// </summary>
    /// <param name="templateKey">Khóa template cần lấy.</param>
    /// <returns>Kết quả chứa template detail hoặc lỗi not found.</returns>
    public Result<TemplateDetailResponse> GetTemplate(string templateKey)
    {
        var template = Templates.FirstOrDefault(item =>
            string.Equals(item.TemplateKey, templateKey, StringComparison.OrdinalIgnoreCase));

        return template is null
            ? Result<TemplateDetailResponse>.Failure(TemplateContractErrors.NotFound(templateKey))
            : Result<TemplateDetailResponse>.Success(template);
    }

    /// <summary>
    /// Persist active template sau khi validate tenant và mode.
    /// </summary>
    /// <param name="tenantId">Tenant trên route cần khớp với context.</param>
    /// <param name="request">Payload apply template.</param>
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

        if (!Templates.Any(item => string.Equals(item.TemplateKey, request.TemplateKey, StringComparison.OrdinalIgnoreCase)))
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

        return Templates.Any(item => string.Equals(item.TemplateKey, templateKey, StringComparison.OrdinalIgnoreCase))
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
