using System.Net.Mail;
using System.Text.RegularExpressions;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Tenancy;
using TenantService.Application.Operations;

namespace TenantService.Application.SystemSettings;

/// <summary>
/// Handler Application quản lý đọc và cập nhật cấu hình hệ thống phòng khám theo từng tenant.
/// </summary>
public sealed partial class TenantSystemSettingsHandler
{
    /// <summary>
    /// Actor mặc định an toàn khi request không có định danh người dùng cụ thể.
    /// </summary>
    public const string DefaultFallbackActor = "clinic.admin";

    private const int MaxClinicNameLength = 200;
    private const int MaxTaxCodeLength = 50;
    private const int MaxLicenseNumberLength = 100;
    private const int MaxAddressLength = 400;
    private const int MaxHotlineLength = 50;
    private const int MaxEmailLength = 200;
    private const int MaxTrackingIdLength = 64;
    private const int MaxAuditReasonLength = 500;
    private const int MaxItemIdLength = 64;
    private const int MaxItemLabelLength = 160;
    private const int MaxItemNoteLength = 400;

    private readonly ITenantSystemSettingsRepository _repository;
    private readonly IUserContextAccessor _userContextAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khởi tạo handler cấu hình hệ thống phòng khám với clock hệ thống mặc định.
    /// </summary>
    /// <param name="repository">Repository đọc và lưu <c>platform.tenant_system_settings</c>.</param>
    /// <param name="userContextAccessor">Accessor cung cấp actor hiện tại.</param>
    public TenantSystemSettingsHandler(
        ITenantSystemSettingsRepository repository,
        IUserContextAccessor userContextAccessor)
        : this(repository, userContextAccessor, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khởi tạo handler cấu hình hệ thống phòng khám với <see cref="TimeProvider"/> tùy chọn cho unit test.
    /// </summary>
    /// <param name="repository">Repository đọc và lưu <c>platform.tenant_system_settings</c>.</param>
    /// <param name="userContextAccessor">Accessor cung cấp actor hiện tại.</param>
    /// <param name="timeProvider">Clock UTC dùng để gắn dấu thời gian cập nhật và audit log.</param>
    public TenantSystemSettingsHandler(
        ITenantSystemSettingsRepository repository,
        IUserContextAccessor userContextAccessor,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _userContextAccessor = userContextAccessor;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Đọc cấu hình hệ thống phòng khám của tenant (tự hydrate mặc định nếu chưa có dòng settings).
    /// </summary>
    /// <param name="tenantId">Tenant cần đọc cấu hình.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Cấu hình hệ thống của tenant hoặc lỗi validation/not-found.</returns>
    public async Task<Result<TenantSystemSettingsResponse>> GetAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            return Result<TenantSystemSettingsResponse>.Failure(new Error(
                "system_settings.validation",
                "Tenant id must be a non-empty GUID.",
                new Dictionary<string, string[]>
                {
                    ["tenantId"] = ["Tenant id must be a non-empty GUID."]
                }));
        }

        var settings = await _repository.GetAsync(tenantId, cancellationToken);
        return settings is null
            ? Result<TenantSystemSettingsResponse>.Failure(new Error(
                "tenants.not_found",
                $"Tenant '{tenantId}' was not found."))
            : Result<TenantSystemSettingsResponse>.Success(settings);
    }

    /// <summary>
    /// Validate chặt chẽ dữ liệu (chặn secret/token thô), upsert vào PostgreSQL và ghi audit log đã làm sạch.
    /// </summary>
    /// <param name="tenantId">Tenant sở hữu cấu hình.</param>
    /// <param name="request">Payload cấu hình hệ thống từ Clinic Admin.</param>
    /// <param name="headerActor">Giá trị fallback từ header actor nếu context chưa có.</param>
    /// <param name="correlationId">Mã truy vết request nếu có.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Cấu hình đã lưu hoặc lỗi validation/not-found.</returns>
    public async Task<Result<TenantSystemSettingsResponse>> UpdateAsync(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest? request,
        string? headerActor,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var details = ValidateRequest(tenantId, request);
        if (details.Count > 0)
        {
            return Result<TenantSystemSettingsResponse>.Failure(new Error(
                "system_settings.validation",
                "Tenant system settings update request is invalid.",
                details));
        }

        var normalized = NormalizeRequest(request!);
        var actor = ResolveActor(_userContextAccessor.Current, normalized.UpdatedBy, headerActor);
        var updated = await _repository.UpsertAsync(
            tenantId,
            normalized,
            actor,
            string.IsNullOrWhiteSpace(correlationId) ? null : correlationId.Trim(),
            _timeProvider.GetUtcNow(),
            cancellationToken);

        return updated is null
            ? Result<TenantSystemSettingsResponse>.Failure(new Error(
                "tenants.not_found",
                $"Tenant '{tenantId}' was not found."))
            : Result<TenantSystemSettingsResponse>.Success(updated);
    }

    /// <summary>
    /// Xác định định danh actor theo thứ tự ưu tiên <c>Email &gt; UserId &gt; request.UpdatedBy &gt; headerActor &gt; clinic.admin</c>.
    /// </summary>
    public static string ResolveActor(
        ClinicSaaS.Contracts.Security.UserContext? userContext,
        string? requestActor,
        string? headerActor)
    {
        if (!string.IsNullOrWhiteSpace(userContext?.Email))
        {
            return userContext.Email.Trim();
        }

        if (!string.IsNullOrWhiteSpace(userContext?.UserId))
        {
            return userContext.UserId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(requestActor))
        {
            return requestActor.Trim();
        }

        if (!string.IsNullOrWhiteSpace(headerActor))
        {
            return headerActor.Trim();
        }

        return DefaultFallbackActor;
    }

    private static Dictionary<string, string[]> ValidateRequest(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest? request)
    {
        var details = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (tenantId == Guid.Empty)
        {
            details["tenantId"] = ["Tenant id must be a non-empty GUID."];
        }

        if (request is null)
        {
            details["request"] = ["System settings update payload is required."];
            return details;
        }

        ValidateClinicInfo(request.ClinicInfo, details);
        ValidateWorkingHours(request.WorkingHours, details);
        ValidateHolidayCalendar(request.HolidayCalendar, details);
        ValidateIntegrations(request.Integrations, details);
        ValidatePaymentProviders(request.PaymentProviders, details);
        ValidateAnalyticsTracker(request.AnalyticsTracker, details);
        ValidateSecurityPolicies(request.SecurityPolicies, details);

        if (string.IsNullOrWhiteSpace(request.AuditReason)
            || request.AuditReason.Trim().Length > MaxAuditReasonLength)
        {
            details["auditReason"] = [
                $"AuditReason is required and must be at most {MaxAuditReasonLength} characters."
            ];
        }
        else if (ContainsSecretOrCredential(request.AuditReason))
        {
            details["auditReason"] = ["AuditReason must not contain secrets, tokens, or credentials."];
        }

        if (!string.IsNullOrWhiteSpace(request.UpdatedBy) && ContainsSecretOrCredential(request.UpdatedBy))
        {
            details["updatedBy"] = ["UpdatedBy must not contain secrets, tokens, or credentials."];
        }

        return details;
    }

    private static void ValidateClinicInfo(
        ClinicInfoSettingsDto? clinicInfo,
        IDictionary<string, string[]> details)
    {
        if (clinicInfo is null)
        {
            details["clinicInfo"] = ["Clinic info settings are required."];
            return;
        }

        ValidateRequiredText(clinicInfo.ClinicName, "clinicInfo.clinicName", MaxClinicNameLength, details);
        ValidateOptionalText(clinicInfo.TaxCode, "clinicInfo.taxCode", MaxTaxCodeLength, details);
        ValidateOptionalText(clinicInfo.LicenseNumber, "clinicInfo.licenseNumber", MaxLicenseNumberLength, details);
        ValidateRequiredText(clinicInfo.Address, "clinicInfo.address", MaxAddressLength, details);
        ValidateOptionalText(clinicInfo.Hotline, "clinicInfo.hotline", MaxHotlineLength, details);
        ValidateOptionalText(clinicInfo.ContactEmail, "clinicInfo.contactEmail", MaxEmailLength, details);

        if (!string.IsNullOrWhiteSpace(clinicInfo.ContactEmail)
            && !details.ContainsKey("clinicInfo.contactEmail")
            && !IsValidEmail(clinicInfo.ContactEmail.Trim()))
        {
            details["clinicInfo.contactEmail"] = ["ContactEmail must be a valid email address."];
        }
    }

    private static void ValidateWorkingHours(
        IReadOnlyList<WorkingHoursDayDto>? rows,
        IDictionary<string, string[]> details)
    {
        if (rows is null)
        {
            details["workingHours"] = ["Working hours collection is required."];
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null)
            {
                details[$"workingHours[{i}]"] = ["Working hours item cannot be null."];
                continue;
            }

            ValidateRequiredText(row.Id, $"workingHours[{i}].id", MaxItemIdLength, details);
            ValidateRequiredText(row.Label, $"workingHours[{i}].label", MaxItemLabelLength, details);
            ValidateRequiredText(row.Hours, $"workingHours[{i}].hours", MaxItemLabelLength, details);
        }
    }

    private static void ValidateHolidayCalendar(
        IReadOnlyList<HolidayCalendarEntryDto>? rows,
        IDictionary<string, string[]> details)
    {
        if (rows is null)
        {
            details["holidayCalendar"] = ["Holiday calendar collection is required."];
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null)
            {
                details[$"holidayCalendar[{i}]"] = ["Holiday calendar item cannot be null."];
                continue;
            }

            ValidateRequiredText(row.Id, $"holidayCalendar[{i}].id", MaxItemIdLength, details);
            ValidateRequiredText(row.Label, $"holidayCalendar[{i}].label", MaxItemLabelLength, details);
            ValidateRequiredText(row.DateRange, $"holidayCalendar[{i}].dateRange", MaxItemLabelLength, details);
            ValidateOptionalText(row.Staffing, $"holidayCalendar[{i}].staffing", MaxItemNoteLength, details);
        }
    }

    private static void ValidateIntegrations(
        IReadOnlyList<IntegrationToggleDto>? rows,
        IDictionary<string, string[]> details)
    {
        if (rows is null)
        {
            details["integrations"] = ["Integrations collection is required."];
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null)
            {
                details[$"integrations[{i}]"] = ["Integration item cannot be null."];
                continue;
            }

            ValidateRequiredText(row.Id, $"integrations[{i}].id", MaxItemIdLength, details);
            ValidateRequiredText(row.Label, $"integrations[{i}].label", MaxItemLabelLength, details);
            ValidateRequiredText(row.Channel, $"integrations[{i}].channel", MaxItemIdLength, details);
            ValidateOptionalText(row.Helper, $"integrations[{i}].helper", MaxItemNoteLength, details);
        }
    }

    private static void ValidatePaymentProviders(
        IReadOnlyList<PaymentProviderToggleDto>? rows,
        IDictionary<string, string[]> details)
    {
        if (rows is null)
        {
            details["paymentProviders"] = ["Payment providers collection is required."];
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null)
            {
                details[$"paymentProviders[{i}]"] = ["Payment provider item cannot be null."];
                continue;
            }

            ValidateRequiredText(row.Id, $"paymentProviders[{i}].id", MaxItemIdLength, details);
            ValidateRequiredText(row.Label, $"paymentProviders[{i}].label", MaxItemLabelLength, details);
            ValidateRequiredText(row.Provider, $"paymentProviders[{i}].provider", MaxItemIdLength, details);
            ValidateOptionalText(row.Helper, $"paymentProviders[{i}].helper", MaxItemNoteLength, details);
        }
    }

    private static void ValidateAnalyticsTracker(
        AnalyticsTrackerSettingsDto? tracker,
        IDictionary<string, string[]> details)
    {
        if (tracker is null)
        {
            details["analyticsTracker"] = ["Analytics tracker settings are required."];
            return;
        }

        ValidateOptionalText(tracker.GaMeasurementId, "analyticsTracker.gaMeasurementId", MaxTrackingIdLength, details);
        ValidateOptionalText(tracker.FbPixelId, "analyticsTracker.fbPixelId", MaxTrackingIdLength, details);

        if (!string.IsNullOrWhiteSpace(tracker.GaMeasurementId)
            && !details.ContainsKey("analyticsTracker.gaMeasurementId")
            && (tracker.GaMeasurementId.Contains('<', StringComparison.Ordinal)
                || tracker.GaMeasurementId.Contains('>', StringComparison.Ordinal)))
        {
            details["analyticsTracker.gaMeasurementId"] = ["GaMeasurementId must not contain HTML or script tags."];
        }

        if (!string.IsNullOrWhiteSpace(tracker.FbPixelId)
            && !details.ContainsKey("analyticsTracker.fbPixelId")
            && (tracker.FbPixelId.Contains('<', StringComparison.Ordinal)
                || tracker.FbPixelId.Contains('>', StringComparison.Ordinal)))
        {
            details["analyticsTracker.fbPixelId"] = ["FbPixelId must not contain HTML or script tags."];
        }
    }

    private static void ValidateSecurityPolicies(
        IReadOnlyList<SecurityPolicyToggleDto>? rows,
        IDictionary<string, string[]> details)
    {
        if (rows is null)
        {
            details["securityPolicies"] = ["Security policies collection is required."];
            return;
        }

        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (row is null)
            {
                details[$"securityPolicies[{i}]"] = ["Security policy item cannot be null."];
                continue;
            }

            ValidateRequiredText(row.Id, $"securityPolicies[{i}].id", MaxItemIdLength, details);
            ValidateRequiredText(row.Label, $"securityPolicies[{i}].label", MaxItemLabelLength, details);
            ValidateOptionalText(row.Description, $"securityPolicies[{i}].description", MaxItemNoteLength, details);
        }
    }

    private static void ValidateRequiredText(
        string? value,
        string fieldName,
        int maxLength,
        IDictionary<string, string[]> details)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > maxLength)
        {
            details[fieldName] = [$"{fieldName} is required and must be at most {maxLength} characters."];
            return;
        }

        if (ContainsSecretOrCredential(value))
        {
            details[fieldName] = [$"{fieldName} must not contain raw secrets, tokens, or credentials."];
        }
    }

    private static void ValidateOptionalText(
        string? value,
        string fieldName,
        int maxLength,
        IDictionary<string, string[]> details)
    {
        if (value is null)
        {
            details[fieldName] = [$"{fieldName} must be non-null (use empty string when omitted)."];
            return;
        }

        if (value.Trim().Length > maxLength)
        {
            details[fieldName] = [$"{fieldName} must be at most {maxLength} characters."];
            return;
        }

        if (ContainsSecretOrCredential(value))
        {
            details[fieldName] = [$"{fieldName} must not contain raw secrets, tokens, or credentials."];
        }
    }

    /// <summary>
    /// Kiểm tra chuỗi có chứa secret, token, API key hoặc credential nhạy cảm không được phép lưu trong settings.
    /// </summary>
    public static bool ContainsSecretOrCredential(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return AuditPayloadSanitizer.ContainsCredentialMarker(value)
            || CommonSecretTokenPattern().IsMatch(value)
            || SecretKeyAssignmentPattern().IsMatch(value);
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var address = new MailAddress(email);
            return string.Equals(address.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static UpsertTenantSystemSettingsRequest NormalizeRequest(UpsertTenantSystemSettingsRequest request)
    {
        return new UpsertTenantSystemSettingsRequest(
            new ClinicInfoSettingsDto(
                request.ClinicInfo.ClinicName.Trim(),
                request.ClinicInfo.TaxCode.Trim(),
                request.ClinicInfo.LicenseNumber.Trim(),
                request.ClinicInfo.Address.Trim(),
                request.ClinicInfo.Hotline.Trim(),
                request.ClinicInfo.ContactEmail.Trim()),
            request.WorkingHours
                .Select(item => new WorkingHoursDayDto(item.Id.Trim(), item.Label.Trim(), item.Hours.Trim(), item.Enabled))
                .ToArray(),
            request.HolidayCalendar
                .Select(item => new HolidayCalendarEntryDto(item.Id.Trim(), item.Label.Trim(), item.DateRange.Trim(), item.Staffing.Trim(), item.Enabled))
                .ToArray(),
            request.Integrations
                .Select(item => new IntegrationToggleDto(item.Id.Trim(), item.Label.Trim(), item.Channel.Trim(), item.Helper.Trim(), item.Enabled))
                .ToArray(),
            request.PaymentProviders
                .Select(item => new PaymentProviderToggleDto(item.Id.Trim(), item.Label.Trim(), item.Provider.Trim(), item.Helper.Trim(), item.Enabled))
                .ToArray(),
            new AnalyticsTrackerSettingsDto(
                request.AnalyticsTracker.GaMeasurementId.Trim(),
                request.AnalyticsTracker.FbPixelId.Trim(),
                request.AnalyticsTracker.ConsentBannerEnabled,
                request.AnalyticsTracker.AnonymizeIp,
                request.AnalyticsTracker.PublishValidationRequired),
            request.SecurityPolicies
                .Select(item => new SecurityPolicyToggleDto(item.Id.Trim(), item.Label.Trim(), item.Description.Trim(), item.Enabled))
                .ToArray(),
            request.AuditReason.Trim(),
            string.IsNullOrWhiteSpace(request.UpdatedBy) ? null : request.UpdatedBy.Trim());
    }

    [GeneratedRegex(@"\b(?:ghp_[A-Za-z0-9]{20,}|xox[baprs]-[A-Za-z0-9-]+|AIza[0-9A-Za-z_-]{20,}|AKIA[0-9A-Z]{16}|eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+)\b", RegexOptions.CultureInvariant)]
    private static partial Regex CommonSecretTokenPattern();

    [GeneratedRegex(@"\b(?:api_?key|webhook_?secret|client_?secret|private_?key|signing_?key|access_?token)\s*[:=]\s*\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex SecretKeyAssignmentPattern();
}
