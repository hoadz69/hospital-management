using System.Data;
using System.Text.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using Dapper;
using TenantService.Application.Operations;

namespace TenantService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql đọc và cập nhật cấu hình nền tảng trong bảng <c>platform.platform_settings</c>.
/// </summary>
public sealed class DapperOwnerPlatformSettingsRepository : IOwnerPlatformSettingsRepository
{
    private const string DefaultSettingsKey = "default";
    private const string SourceTag = "tenant-service-db";
    private const string SettingsUpdatedAction = "platform.settings_updated";
    private const string SettingsUpdatedLabel = "Cập nhật cài đặt nền tảng";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Khởi tạo repository cấu hình nền tảng với PostgreSQL connection factory.
    /// </summary>
    /// <param name="connectionFactory">Factory tạo kết nối PostgreSQL đã mở.</param>
    public DapperOwnerPlatformSettingsRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async Task<OwnerPlatformSettingsResponse> GetAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<PlatformSettingsRow>(new CommandDefinition(
            """
            select
                default_subdomain_suffix,
                cname_target,
                txt_verify_prefix,
                auto_ssl_enabled,
                linear_audit_days,
                hipaa_archive_years,
                mask_pii_payload,
                require_audit_reason,
                payment_providers_json::text as payment_providers_json,
                notification_workers_json::text as notification_workers_json,
                updated_at_utc,
                updated_by,
                last_audit_reason
            from platform.platform_settings
            where settings_key = @SettingsKey;
            """,
            new { SettingsKey = DefaultSettingsKey },
            cancellationToken: cancellationToken));

        return row is null ? CreateDefaultResponse() : ToResponse(row);
    }

    /// <inheritdoc />
    public async Task<OwnerPlatformSettingsResponse> UpdateAsync(
        UpdateOwnerPlatformSettingsRequest request,
        string actor,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var paymentProvidersJson = JsonSerializer.Serialize(request.PaymentProviders, JsonOptions);
        var notificationWorkersJson = JsonSerializer.Serialize(request.NotificationWorkers, JsonOptions);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("SettingsKey", DefaultSettingsKey, DbType.String);
            parameters.Add("DefaultSubdomainSuffix", request.DefaultSubdomainSuffix, DbType.String);
            parameters.Add("CnameTarget", request.CnameTarget, DbType.String);
            parameters.Add("TxtVerifyPrefix", request.TxtVerifyPrefix, DbType.String);
            parameters.Add("AutoSslEnabled", request.AutoSslEnabled, DbType.Boolean);
            parameters.Add("LinearAuditDays", request.LinearAuditDays, DbType.Int32);
            parameters.Add("HipaaArchiveYears", request.HipaaArchiveYears, DbType.Int32);
            parameters.Add("MaskPiiPayload", request.MaskPiiPayload, DbType.Boolean);
            parameters.Add("RequireAuditReason", request.RequireAuditReason, DbType.Boolean);
            parameters.Add("PaymentProvidersJson", paymentProvidersJson, DbType.String);
            parameters.Add("NotificationWorkersJson", notificationWorkersJson, DbType.String);
            parameters.Add("UpdatedBy", actor, DbType.String);
            parameters.Add("LastAuditReason", request.AuditReason, DbType.String);
            parameters.Add("Now", now.ToUniversalTime(), DbType.DateTimeOffset);

            var updatedRow = await connection.QuerySingleAsync<PlatformSettingsRow>(new CommandDefinition(
                """
                insert into platform.platform_settings (
                    settings_key,
                    default_subdomain_suffix,
                    cname_target,
                    txt_verify_prefix,
                    auto_ssl_enabled,
                    linear_audit_days,
                    hipaa_archive_years,
                    mask_pii_payload,
                    require_audit_reason,
                    payment_providers_json,
                    notification_workers_json,
                    updated_by,
                    last_audit_reason,
                    created_at_utc,
                    updated_at_utc)
                values (
                    @SettingsKey,
                    @DefaultSubdomainSuffix,
                    @CnameTarget,
                    @TxtVerifyPrefix,
                    @AutoSslEnabled,
                    @LinearAuditDays,
                    @HipaaArchiveYears,
                    @MaskPiiPayload,
                    @RequireAuditReason,
                    @PaymentProvidersJson::jsonb,
                    @NotificationWorkersJson::jsonb,
                    @UpdatedBy,
                    @LastAuditReason,
                    @Now,
                    @Now)
                on conflict (settings_key) do update
                set
                    default_subdomain_suffix = excluded.default_subdomain_suffix,
                    cname_target = excluded.cname_target,
                    txt_verify_prefix = excluded.txt_verify_prefix,
                    auto_ssl_enabled = excluded.auto_ssl_enabled,
                    linear_audit_days = excluded.linear_audit_days,
                    hipaa_archive_years = excluded.hipaa_archive_years,
                    mask_pii_payload = excluded.mask_pii_payload,
                    require_audit_reason = excluded.require_audit_reason,
                    payment_providers_json = excluded.payment_providers_json,
                    notification_workers_json = excluded.notification_workers_json,
                    updated_by = excluded.updated_by,
                    last_audit_reason = excluded.last_audit_reason,
                    updated_at_utc = excluded.updated_at_utc
                returning
                    default_subdomain_suffix,
                    cname_target,
                    txt_verify_prefix,
                    auto_ssl_enabled,
                    linear_audit_days,
                    hipaa_archive_years,
                    mask_pii_payload,
                    require_audit_reason,
                    payment_providers_json::text as payment_providers_json,
                    notification_workers_json::text as notification_workers_json,
                    updated_at_utc,
                    updated_by,
                    last_audit_reason;
                """,
                parameters,
                transaction,
                cancellationToken: cancellationToken));

            var snapshot = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["defaultSubdomainSuffix"] = request.DefaultSubdomainSuffix,
                ["cnameTarget"] = request.CnameTarget,
                ["txtVerifyPrefix"] = request.TxtVerifyPrefix,
                ["autoSslEnabled"] = request.AutoSslEnabled,
                ["linearAuditDays"] = request.LinearAuditDays,
                ["hipaaArchiveYears"] = request.HipaaArchiveYears,
                ["maskPiiPayload"] = request.MaskPiiPayload,
                ["requireAuditReason"] = request.RequireAuditReason,
                ["enabledPaymentProviders"] = request.PaymentProviders
                    .Where(item => item.Enabled)
                    .Select(item => item.Id)
                    .ToArray(),
                ["enabledNotificationWorkers"] = request.NotificationWorkers
                    .Where(item => item.Enabled)
                    .Select(item => item.Id)
                    .ToArray(),
                ["auditReason"] = request.AuditReason
            };

            var auditEntry = new OwnerAuditLogWriteModel(
                SettingsUpdatedAction,
                SettingsUpdatedLabel,
                "warning",
                TenantId: null,
                TenantSlug: "platform",
                TenantName: "Platform",
                Actor: actor,
                ActorRole: RoleNames.OwnerSuperAdmin,
                CorrelationId: null,
                RetentionPolicy: "90d-linear",
                Summary: $"Cập nhật cài đặt nền tảng: {request.AuditReason}",
                Payload: snapshot);

            await DapperOwnerAuditLogRepository.InsertAuditLogAsync(
                connection,
                transaction,
                auditEntry,
                now,
                request.MaskPiiPayload,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return ToResponse(updatedRow);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    internal static OwnerPlatformSettingsResponse CreateDefaultResponse()
    {
        return new OwnerPlatformSettingsResponse(
            "clinicos.vn",
            "edge.clinicos.vn",
            "_clinicos",
            AutoSslEnabled: true,
            LinearAuditDays: 90,
            HipaaArchiveYears: 6,
            MaskPiiPayload: true,
            RequireAuditReason: true,
            PaymentProviders: DefaultPaymentProviders(),
            NotificationWorkers: DefaultNotificationWorkers(),
            UpdatedAtUtc: DateTimeOffset.UtcNow,
            UpdatedBy: "system.bootstrap",
            LastAuditReason: "Cấu hình mặc định nền tảng (provider-free, không secret).",
            Source: SourceTag);
    }

    private static OwnerPlatformSettingsResponse ToResponse(PlatformSettingsRow row)
    {
        return new OwnerPlatformSettingsResponse(
            row.DefaultSubdomainSuffix,
            row.CnameTarget,
            row.TxtVerifyPrefix,
            row.AutoSslEnabled,
            row.LinearAuditDays,
            row.HipaaArchiveYears,
            row.MaskPiiPayload,
            row.RequireAuditReason,
            DeserializeToggles(row.PaymentProvidersJson, DefaultPaymentProviders),
            DeserializeToggles(row.NotificationWorkersJson, DefaultNotificationWorkers),
            row.UpdatedAtUtc,
            row.UpdatedBy,
            row.LastAuditReason,
            SourceTag);
    }

    private static IReadOnlyList<PlatformToggleIntegrationDto> DeserializeToggles(
        string? rawJson,
        Func<IReadOnlyList<PlatformToggleIntegrationDto>> fallback)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallback();
        }

        try
        {
            var items = JsonSerializer.Deserialize<PlatformToggleIntegrationDto[]>(rawJson, JsonOptions);
            return items ?? fallback();
        }
        catch (JsonException)
        {
            return fallback();
        }
    }

    private static IReadOnlyList<PlatformToggleIntegrationDto> DefaultPaymentProviders() =>
    [
        new("pay-vnpay", "VNPay", "QR / Bank", false, "Chưa bật trên nền tảng (provider-free)"),
        new("pay-momo", "MoMo", "E-Wallet", false, "Chưa bật trên nền tảng (provider-free)"),
        new("pay-vietqr", "VietQR", "QR / Bank", true, "Chế độ chuyển khoản tĩnh chuẩn VietQR"),
        new("pay-stripe", "Stripe", "Card / International", false, "Chưa bật trên nền tảng (provider-free)")
    ];

    private static IReadOnlyList<PlatformToggleIntegrationDto> DefaultNotificationWorkers() =>
    [
        new("notif-email", "Email SMTP", "Email", true, "Worker nội bộ sẵn sàng nhận hàng đợi"),
        new("notif-sms", "SMS Gateway", "SMS", false, "Chưa kích hoạt cổng SMS ngoài"),
        new("notif-zns", "Zalo ZNS", "ZNS", false, "Chưa kích hoạt OA template ZNS"),
        new("notif-realtime", "SignalR Realtime", "Realtime", true, "Đẩy sự kiện tức thời qua Realtime Gateway")
    ];

    private sealed record PlatformSettingsRow(
        string DefaultSubdomainSuffix,
        string CnameTarget,
        string TxtVerifyPrefix,
        bool AutoSslEnabled,
        int LinearAuditDays,
        int HipaaArchiveYears,
        bool MaskPiiPayload,
        bool RequireAuditReason,
        string? PaymentProvidersJson,
        string? NotificationWorkersJson,
        DateTimeOffset UpdatedAtUtc,
        string? UpdatedBy,
        string? LastAuditReason);
}
