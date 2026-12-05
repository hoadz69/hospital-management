using System.Text.RegularExpressions;
using ClinicSaaS.BuildingBlocks.Results;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.Contracts.Tenancy;

namespace TenantService.Application.Operations;

/// <summary>
/// Handler Application quản lý đọc và cập nhật cấu hình vận hành nền tảng cho Owner Super Admin.
/// </summary>
public sealed partial class OwnerPlatformSettingsHandler
{
    /// <summary>
    /// Actor mặc định an toàn khi request không có thông tin định danh người dùng cụ thể.
    /// </summary>
    public const string DefaultFallbackActor = "owner.super_admin";

    private const int MaxSubdomainSuffixLength = 120;
    private const int MaxCnameTargetLength = 253;
    private const int MinLinearAuditDays = 30;
    private const int MaxLinearAuditDays = 365;
    private const int MinHipaaArchiveYears = 6;
    private const int MaxHipaaArchiveYears = 10;
    private const int MaxAuditReasonLength = 500;
    private const int MaxToggleIdLength = 64;
    private const int MaxToggleNameLength = 120;
    private const int MaxToggleChannelLength = 120;
    private const int MaxToggleModeNoteLength = 300;

    private readonly IOwnerPlatformSettingsRepository _repository;
    private readonly IUserContextAccessor _userContextAccessor;
    private readonly TimeProvider _timeProvider;

    /// <summary>
    /// Khởi tạo handler cấu hình nền tảng với clock hệ thống mặc định.
    /// </summary>
    /// <param name="repository">Repository Dapper/Npgsql đọc và ghi <c>platform.platform_settings</c>.</param>
    /// <param name="userContextAccessor">Accessor cung cấp actor hiện tại từ claims/context.</param>
    public OwnerPlatformSettingsHandler(
        IOwnerPlatformSettingsRepository repository,
        IUserContextAccessor userContextAccessor)
        : this(repository, userContextAccessor, TimeProvider.System)
    {
    }

    /// <summary>
    /// Khởi tạo handler cấu hình nền tảng với <see cref="TimeProvider"/> có thể kiểm soát trong unit test.
    /// </summary>
    /// <param name="repository">Repository Dapper/Npgsql đọc và ghi <c>platform.platform_settings</c>.</param>
    /// <param name="userContextAccessor">Accessor cung cấp actor hiện tại từ claims/context.</param>
    /// <param name="timeProvider">Clock UTC dùng để gắn dấu thời gian cập nhật và audit log.</param>
    public OwnerPlatformSettingsHandler(
        IOwnerPlatformSettingsRepository repository,
        IUserContextAccessor userContextAccessor,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _userContextAccessor = userContextAccessor;
        _timeProvider = timeProvider;
    }

    /// <summary>
    /// Đọc cấu hình vận hành nền tảng hiện tại.
    /// </summary>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả chứa <see cref="OwnerPlatformSettingsResponse"/> hiện hành.</returns>
    public async Task<Result<OwnerPlatformSettingsResponse>> GetAsync(CancellationToken cancellationToken)
    {
        var settings = await _repository.GetAsync(cancellationToken);
        return Result<OwnerPlatformSettingsResponse>.Success(settings);
    }

    /// <summary>
    /// Validate chặt chẽ cấu hình vận hành nền tảng và lưu thay đổi kèm audit trail trong transaction.
    /// </summary>
    /// <param name="request">Payload cấu hình mới từ Owner Super Admin.</param>
    /// <param name="headerActor">Giá trị fallback từ header <c>X-Owner-Actor</c> nếu context chưa có email/user id.</param>
    /// <param name="cancellationToken">Token hủy thao tác I/O.</param>
    /// <returns>Kết quả chứa cấu hình đã lưu hoặc lỗi validation <c>platform_settings.validation</c>.</returns>
    public async Task<Result<OwnerPlatformSettingsResponse>> UpdateAsync(
        UpdateOwnerPlatformSettingsRequest? request,
        string? headerActor,
        CancellationToken cancellationToken)
    {
        var details = ValidateRequest(request);
        if (details.Count > 0)
        {
            return Result<OwnerPlatformSettingsResponse>.Failure(
                new Error("platform_settings.validation", "Platform settings update request is invalid.", details));
        }

        var normalized = NormalizeRequest(request!);
        var actor = ResolveActor(_userContextAccessor.Current, headerActor);
        var updated = await _repository.UpdateAsync(
            normalized,
            actor,
            _timeProvider.GetUtcNow(),
            cancellationToken);

        return Result<OwnerPlatformSettingsResponse>.Success(updated);
    }

    /// <summary>
    /// Xác định định danh actor theo thứ tự ưu tiên <c>Email &gt; UserId &gt; X-Owner-Actor &gt; owner.super_admin</c>.
    /// </summary>
    /// <param name="userContext">User context hiện tại của request.</param>
    /// <param name="headerActor">Header <c>X-Owner-Actor</c> nếu có.</param>
    /// <returns>Chuỗi actor không rỗng để ghi vào DB (<c>NOT NULL</c>).</returns>
    public static string ResolveActor(
        ClinicSaaS.Contracts.Security.UserContext? userContext,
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

        if (!string.IsNullOrWhiteSpace(headerActor))
        {
            return headerActor.Trim();
        }

        return DefaultFallbackActor;
    }

    private static Dictionary<string, string[]> ValidateRequest(UpdateOwnerPlatformSettingsRequest? request)
    {
        var details = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (request is null)
        {
            details["request"] = ["Platform settings update payload is required."];
            return details;
        }

        var normalizedSuffix = request.DefaultSubdomainSuffix?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedSuffix)
            || normalizedSuffix.Length > MaxSubdomainSuffixLength
            || normalizedSuffix.Contains("://", StringComparison.Ordinal)
            || normalizedSuffix.Contains('/', StringComparison.Ordinal)
            || !HostnameRegex().IsMatch(normalizedSuffix))
        {
            details["defaultSubdomainSuffix"] = [
                $"DefaultSubdomainSuffix must be a valid domain suffix without scheme/slash and at most {MaxSubdomainSuffixLength} characters."
            ];
        }

        var normalizedCname = request.CnameTarget?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedCname)
            || normalizedCname.Length > MaxCnameTargetLength
            || !HostnameRegex().IsMatch(normalizedCname))
        {
            details["cnameTarget"] = [
                $"CnameTarget must be a valid hostname of at most {MaxCnameTargetLength} characters."
            ];
        }

        var normalizedTxtPrefix = request.TxtVerifyPrefix?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedTxtPrefix)
            || !TxtPrefixRegex().IsMatch(normalizedTxtPrefix))
        {
            details["txtVerifyPrefix"] = [
                "TxtVerifyPrefix must match DNS label rules (1-63 lowercase letters, digits, '_' or '-', starting with alphanumeric or '_')."
            ];
        }

        if (request.LinearAuditDays < MinLinearAuditDays || request.LinearAuditDays > MaxLinearAuditDays)
        {
            details["linearAuditDays"] = [
                $"LinearAuditDays must be between {MinLinearAuditDays} and {MaxLinearAuditDays}."
            ];
        }

        if (request.HipaaArchiveYears < MinHipaaArchiveYears || request.HipaaArchiveYears > MaxHipaaArchiveYears)
        {
            details["hipaaArchiveYears"] = [
                $"HipaaArchiveYears must be between {MinHipaaArchiveYears} and {MaxHipaaArchiveYears}."
            ];
        }

        if (string.IsNullOrWhiteSpace(request.AuditReason)
            || request.AuditReason.Trim().Length > MaxAuditReasonLength)
        {
            details["auditReason"] = [
                $"AuditReason is required and must be at most {MaxAuditReasonLength} characters."
            ];
        }

        ValidateToggleCollection(request.PaymentProviders, "paymentProviders", details);
        ValidateToggleCollection(request.NotificationWorkers, "notificationWorkers", details);

        return details;
    }

    private static void ValidateToggleCollection(
        IReadOnlyList<PlatformToggleIntegrationDto>? items,
        string fieldName,
        IDictionary<string, string[]> details)
    {
        if (items is null)
        {
            details[fieldName] = [$"{fieldName} collection is required."];
            return;
        }

        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item is null)
            {
                details[$"{fieldName}[{index}]"] = ["Integration toggle item cannot be null."];
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Id) || item.Id.Trim().Length > MaxToggleIdLength)
            {
                details[$"{fieldName}[{index}].id"] = [$"Id is required and must be at most {MaxToggleIdLength} characters."];
            }
            else if (AuditPayloadSanitizer.ContainsCredentialMarker(item.Id))
            {
                details[$"{fieldName}[{index}].id"] = ["Id must not contain credential or secret markers."];
            }

            if (string.IsNullOrWhiteSpace(item.Name) || item.Name.Trim().Length > MaxToggleNameLength)
            {
                details[$"{fieldName}[{index}].name"] = [$"Name is required and must be at most {MaxToggleNameLength} characters."];
            }
            else if (AuditPayloadSanitizer.ContainsCredentialMarker(item.Name))
            {
                details[$"{fieldName}[{index}].name"] = ["Name must not contain credential or secret markers."];
            }

            if (string.IsNullOrWhiteSpace(item.Channel) || item.Channel.Trim().Length > MaxToggleChannelLength)
            {
                details[$"{fieldName}[{index}].channel"] = [$"Channel is required and must be at most {MaxToggleChannelLength} characters."];
            }
            else if (AuditPayloadSanitizer.ContainsCredentialMarker(item.Channel))
            {
                details[$"{fieldName}[{index}].channel"] = ["Channel must not contain credential or secret markers."];
            }

            if (item.ModeNote is null || item.ModeNote.Trim().Length > MaxToggleModeNoteLength)
            {
                details[$"{fieldName}[{index}].modeNote"] = [$"ModeNote must be non-null and at most {MaxToggleModeNoteLength} characters."];
            }
            else if (AuditPayloadSanitizer.ContainsCredentialMarker(item.ModeNote))
            {
                details[$"{fieldName}[{index}].modeNote"] = ["ModeNote must not contain raw secrets, tokens, or credentials."];
            }
        }
    }

    private static UpdateOwnerPlatformSettingsRequest NormalizeRequest(UpdateOwnerPlatformSettingsRequest request)
    {
        return new UpdateOwnerPlatformSettingsRequest(
            request.DefaultSubdomainSuffix.Trim().ToLowerInvariant(),
            request.CnameTarget.Trim().ToLowerInvariant(),
            request.TxtVerifyPrefix.Trim().ToLowerInvariant(),
            request.AutoSslEnabled,
            request.LinearAuditDays,
            request.HipaaArchiveYears,
            request.MaskPiiPayload,
            request.RequireAuditReason,
            request.PaymentProviders.Select(NormalizeToggle).ToArray(),
            request.NotificationWorkers.Select(NormalizeToggle).ToArray(),
            request.AuditReason.Trim());
    }

    private static PlatformToggleIntegrationDto NormalizeToggle(PlatformToggleIntegrationDto item)
    {
        return new PlatformToggleIntegrationDto(
            item.Id.Trim(),
            item.Name.Trim(),
            item.Channel.Trim(),
            item.Enabled,
            item.ModeNote.Trim());
    }

    [GeneratedRegex(@"^[a-z0-9]([a-z0-9-]*[a-z0-9])?(\.[a-z0-9]([a-z0-9-]*[a-z0-9])?)+$", RegexOptions.CultureInvariant)]
    private static partial Regex HostnameRegex();

    [GeneratedRegex(@"^[a-z0-9_][a-z0-9_-]{0,62}$", RegexOptions.CultureInvariant)]
    private static partial Regex TxtPrefixRegex();
}
