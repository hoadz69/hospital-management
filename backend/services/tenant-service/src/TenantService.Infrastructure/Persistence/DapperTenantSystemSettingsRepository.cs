using System.Data;
using System.Text.Json;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Tenancy;
using Dapper;
using TenantService.Application.Operations;
using TenantService.Application.SystemSettings;

namespace TenantService.Infrastructure.Persistence;

/// <summary>
/// Repository Dapper/Npgsql đọc và cập nhật cấu hình hệ thống phòng khám trong bảng <c>platform.tenant_system_settings</c>.
/// </summary>
public sealed class DapperTenantSystemSettingsRepository : ITenantSystemSettingsRepository
{
    private const string LiveSourceTag = "postgresql-live";
    private const string DefaultHydratedSourceTag = "default-hydrated";
    private const string SettingsUpdatedAction = "tenant.system_settings_updated";
    private const string SettingsUpdatedLabel = "Cập nhật cài đặt phòng khám";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    /// <summary>
    /// Khởi tạo repository cấu hình hệ thống phòng khám với PostgreSQL connection factory.
    /// </summary>
    /// <param name="connectionFactory">Factory tạo kết nối PostgreSQL đã mở.</param>
    public DapperTenantSystemSettingsRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
        DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    /// <inheritdoc />
    public async Task<TenantSystemSettingsResponse?> GetAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var row = await connection.QuerySingleOrDefaultAsync<TenantSystemSettingsLookupRow>(new CommandDefinition(
            """
            SELECT
                t.id AS tenant_id,
                t.slug AS tenant_slug,
                t.display_name AS tenant_display_name,
                t.created_at_utc AS tenant_created_at_utc,
                t.updated_at_utc AS tenant_updated_at_utc,
                p.clinic_name AS profile_clinic_name,
                p.contact_email AS profile_contact_email,
                p.phone_number AS profile_phone_number,
                p.address_line AS profile_address_line,
                (s.tenant_id IS NOT NULL) AS has_persisted_row,
                s.clinic_info_json::text AS clinic_info_json,
                s.working_hours_json::text AS working_hours_json,
                s.holiday_calendar_json::text AS holiday_calendar_json,
                s.integrations_json::text AS integrations_json,
                s.payment_providers_json::text AS payment_providers_json,
                s.analytics_tracker_json::text AS analytics_tracker_json,
                s.security_policies_json::text AS security_policies_json,
                s.updated_by AS updated_by,
                s.last_audit_reason AS last_audit_reason,
                s.updated_at_utc AS settings_updated_at_utc
            FROM platform.tenants t
            LEFT JOIN platform.tenant_profiles p ON p.tenant_id = t.id
            LEFT JOIN platform.tenant_system_settings s ON s.tenant_id = t.id
            WHERE t.id = @TenantId
            LIMIT 1;
            """,
            new { TenantId = tenantId },
            cancellationToken: cancellationToken));

        if (row is null)
        {
            return null;
        }

        if (!row.HasPersistedRow)
        {
            var defaultClinicInfo = TenantSystemSettingsDefaults.CreateClinicInfo(
                clinicName: string.IsNullOrWhiteSpace(row.ProfileClinicName) ? row.TenantDisplayName : row.ProfileClinicName,
                contactEmail: row.ProfileContactEmail,
                phoneNumber: row.ProfilePhoneNumber,
                addressLine: row.ProfileAddressLine);

            return new TenantSystemSettingsResponse(
                row.TenantId,
                defaultClinicInfo,
                TenantSystemSettingsDefaults.CreateWorkingHours(),
                TenantSystemSettingsDefaults.CreateHolidayCalendar(),
                TenantSystemSettingsDefaults.CreateIntegrations(),
                TenantSystemSettingsDefaults.CreatePaymentProviders(),
                TenantSystemSettingsDefaults.CreateAnalyticsTracker(),
                TenantSystemSettingsDefaults.CreateSecurityPolicies(),
                AuditReason: null,
                UpdatedBy: null,
                UpdatedAtUtc: row.TenantUpdatedAtUtc ?? row.TenantCreatedAtUtc,
                Source: DefaultHydratedSourceTag);
        }

        var fallbackClinicInfo = TenantSystemSettingsDefaults.CreateClinicInfo(
            clinicName: string.IsNullOrWhiteSpace(row.ProfileClinicName) ? row.TenantDisplayName : row.ProfileClinicName,
            contactEmail: row.ProfileContactEmail,
            phoneNumber: row.ProfilePhoneNumber,
            addressLine: row.ProfileAddressLine);

        return new TenantSystemSettingsResponse(
            row.TenantId,
            DeserializeObject(row.ClinicInfoJson, () => fallbackClinicInfo),
            DeserializeList(row.WorkingHoursJson, TenantSystemSettingsDefaults.CreateWorkingHours),
            DeserializeList(row.HolidayCalendarJson, TenantSystemSettingsDefaults.CreateHolidayCalendar),
            DeserializeList(row.IntegrationsJson, TenantSystemSettingsDefaults.CreateIntegrations),
            DeserializeList(row.PaymentProvidersJson, TenantSystemSettingsDefaults.CreatePaymentProviders),
            DeserializeObject(row.AnalyticsTrackerJson, TenantSystemSettingsDefaults.CreateAnalyticsTracker),
            DeserializeList(row.SecurityPoliciesJson, TenantSystemSettingsDefaults.CreateSecurityPolicies),
            row.LastAuditReason,
            row.UpdatedBy,
            row.SettingsUpdatedAtUtc ?? row.TenantUpdatedAtUtc ?? row.TenantCreatedAtUtc,
            LiveSourceTag);
    }

    /// <inheritdoc />
    public async Task<TenantSystemSettingsResponse?> UpsertAsync(
        Guid tenantId,
        UpsertTenantSystemSettingsRequest request,
        string actor,
        string? correlationId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var clinicInfoJson = JsonSerializer.Serialize(request.ClinicInfo, JsonOptions);
        var workingHoursJson = JsonSerializer.Serialize(request.WorkingHours, JsonOptions);
        var holidayCalendarJson = JsonSerializer.Serialize(request.HolidayCalendar, JsonOptions);
        var integrationsJson = JsonSerializer.Serialize(request.Integrations, JsonOptions);
        var paymentProvidersJson = JsonSerializer.Serialize(request.PaymentProviders, JsonOptions);
        var analyticsTrackerJson = JsonSerializer.Serialize(request.AnalyticsTracker, JsonOptions);
        var securityPoliciesJson = JsonSerializer.Serialize(request.SecurityPolicies, JsonOptions);

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var tenantInfo = await connection.QuerySingleOrDefaultAsync<TenantIdentityRow>(new CommandDefinition(
                """
                SELECT id, slug, display_name
                FROM platform.tenants
                WHERE id = @TenantId
                LIMIT 1;
                """,
                new { TenantId = tenantId },
                transaction,
                cancellationToken: cancellationToken));

            if (tenantInfo is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            var parameters = new DynamicParameters();
            parameters.Add("TenantId", tenantId, DbType.Guid);
            parameters.Add("ClinicInfoJson", clinicInfoJson, DbType.String);
            parameters.Add("WorkingHoursJson", workingHoursJson, DbType.String);
            parameters.Add("HolidayCalendarJson", holidayCalendarJson, DbType.String);
            parameters.Add("IntegrationsJson", integrationsJson, DbType.String);
            parameters.Add("PaymentProvidersJson", paymentProvidersJson, DbType.String);
            parameters.Add("AnalyticsTrackerJson", analyticsTrackerJson, DbType.String);
            parameters.Add("SecurityPoliciesJson", securityPoliciesJson, DbType.String);
            parameters.Add("UpdatedBy", actor, DbType.String);
            parameters.Add("LastAuditReason", request.AuditReason, DbType.String);
            parameters.Add("Now", now.ToUniversalTime(), DbType.DateTimeOffset);

            var savedRow = await connection.QuerySingleAsync<PersistedSystemSettingsRow>(new CommandDefinition(
                """
                INSERT INTO platform.tenant_system_settings (
                    tenant_id,
                    clinic_info_json,
                    working_hours_json,
                    holiday_calendar_json,
                    integrations_json,
                    payment_providers_json,
                    analytics_tracker_json,
                    security_policies_json,
                    updated_by,
                    last_audit_reason,
                    created_at_utc,
                    updated_at_utc)
                VALUES (
                    @TenantId,
                    @ClinicInfoJson::jsonb,
                    @WorkingHoursJson::jsonb,
                    @HolidayCalendarJson::jsonb,
                    @IntegrationsJson::jsonb,
                    @PaymentProvidersJson::jsonb,
                    @AnalyticsTrackerJson::jsonb,
                    @SecurityPoliciesJson::jsonb,
                    @UpdatedBy,
                    @LastAuditReason,
                    @Now,
                    @Now)
                ON CONFLICT (tenant_id) DO UPDATE
                SET
                    clinic_info_json = EXCLUDED.clinic_info_json,
                    working_hours_json = EXCLUDED.working_hours_json,
                    holiday_calendar_json = EXCLUDED.holiday_calendar_json,
                    integrations_json = EXCLUDED.integrations_json,
                    payment_providers_json = EXCLUDED.payment_providers_json,
                    analytics_tracker_json = EXCLUDED.analytics_tracker_json,
                    security_policies_json = EXCLUDED.security_policies_json,
                    updated_by = EXCLUDED.updated_by,
                    last_audit_reason = EXCLUDED.last_audit_reason,
                    updated_at_utc = EXCLUDED.updated_at_utc
                RETURNING
                    tenant_id,
                    clinic_info_json::text AS clinic_info_json,
                    working_hours_json::text AS working_hours_json,
                    holiday_calendar_json::text AS holiday_calendar_json,
                    integrations_json::text AS integrations_json,
                    payment_providers_json::text AS payment_providers_json,
                    analytics_tracker_json::text AS analytics_tracker_json,
                    security_policies_json::text AS security_policies_json,
                    updated_by,
                    last_audit_reason,
                    updated_at_utc;
                """,
                parameters,
                transaction,
                cancellationToken: cancellationToken));

            var snapshot = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["clinicName"] = request.ClinicInfo.ClinicName,
                ["enabledWorkingDays"] = request.WorkingHours.Where(item => item.Enabled).Select(item => item.Id).ToArray(),
                ["enabledHolidays"] = request.HolidayCalendar.Where(item => item.Enabled).Select(item => item.Id).ToArray(),
                ["enabledIntegrations"] = request.Integrations.Where(item => item.Enabled).Select(item => item.Id).ToArray(),
                ["enabledPaymentProviders"] = request.PaymentProviders.Where(item => item.Enabled).Select(item => item.Id).ToArray(),
                ["gaMeasurementId"] = request.AnalyticsTracker.GaMeasurementId,
                ["consentBannerEnabled"] = request.AnalyticsTracker.ConsentBannerEnabled,
                ["enabledSecurityPolicies"] = request.SecurityPolicies.Where(item => item.Enabled).Select(item => item.Id).ToArray(),
                ["auditReason"] = request.AuditReason
            };

            var maskPii = await DapperOwnerAuditLogRepository.ReadMaskPiiSettingAsync(connection, transaction, cancellationToken);
            var auditEntry = new OwnerAuditLogWriteModel(
                SettingsUpdatedAction,
                SettingsUpdatedLabel,
                "info",
                TenantId: tenantId,
                TenantSlug: tenantInfo.Slug,
                TenantName: tenantInfo.DisplayName,
                Actor: actor,
                ActorRole: RoleNames.ClinicAdmin,
                CorrelationId: correlationId,
                RetentionPolicy: "90d-linear",
                Summary: $"Cập nhật cài đặt phòng khám {tenantInfo.DisplayName}: {request.AuditReason}",
                Payload: snapshot);

            await DapperOwnerAuditLogRepository.InsertAuditLogAsync(
                connection,
                transaction,
                auditEntry,
                now,
                maskPii,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new TenantSystemSettingsResponse(
                savedRow.TenantId,
                DeserializeObject(savedRow.ClinicInfoJson, () => request.ClinicInfo),
                DeserializeList(savedRow.WorkingHoursJson, () => request.WorkingHours),
                DeserializeList(savedRow.HolidayCalendarJson, () => request.HolidayCalendar),
                DeserializeList(savedRow.IntegrationsJson, () => request.Integrations),
                DeserializeList(savedRow.PaymentProvidersJson, () => request.PaymentProviders),
                DeserializeObject(savedRow.AnalyticsTrackerJson, () => request.AnalyticsTracker),
                DeserializeList(savedRow.SecurityPoliciesJson, () => request.SecurityPolicies),
                savedRow.LastAuditReason,
                savedRow.UpdatedBy,
                savedRow.UpdatedAtUtc,
                LiveSourceTag);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static T DeserializeObject<T>(string? rawJson, Func<T> fallback)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallback();
        }

        try
        {
            var value = JsonSerializer.Deserialize<T>(rawJson, JsonOptions);
            return value ?? fallback();
        }
        catch (JsonException)
        {
            return fallback();
        }
    }

    private static IReadOnlyList<T> DeserializeList<T>(string? rawJson, Func<IReadOnlyList<T>> fallback)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return fallback();
        }

        try
        {
            var items = JsonSerializer.Deserialize<T[]>(rawJson, JsonOptions);
            return items is { Length: > 0 } ? items : fallback();
        }
        catch (JsonException)
        {
            return fallback();
        }
    }

    private sealed record TenantIdentityRow(
        Guid Id,
        string Slug,
        string DisplayName);

    private sealed record TenantSystemSettingsLookupRow(
        Guid TenantId,
        string TenantSlug,
        string TenantDisplayName,
        DateTimeOffset TenantCreatedAtUtc,
        DateTimeOffset? TenantUpdatedAtUtc,
        string? ProfileClinicName,
        string? ProfileContactEmail,
        string? ProfilePhoneNumber,
        string? ProfileAddressLine,
        bool HasPersistedRow,
        string? ClinicInfoJson,
        string? WorkingHoursJson,
        string? HolidayCalendarJson,
        string? IntegrationsJson,
        string? PaymentProvidersJson,
        string? AnalyticsTrackerJson,
        string? SecurityPoliciesJson,
        string? UpdatedBy,
        string? LastAuditReason,
        DateTimeOffset? SettingsUpdatedAtUtc);

    private sealed record PersistedSystemSettingsRow(
        Guid TenantId,
        string? ClinicInfoJson,
        string? WorkingHoursJson,
        string? HolidayCalendarJson,
        string? IntegrationsJson,
        string? PaymentProvidersJson,
        string? AnalyticsTrackerJson,
        string? SecurityPoliciesJson,
        string? UpdatedBy,
        string? LastAuditReason,
        DateTimeOffset UpdatedAtUtc);
}
