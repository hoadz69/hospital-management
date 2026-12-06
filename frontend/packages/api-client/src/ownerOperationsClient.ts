import type {
  OwnerAuditLogEntry,
  OwnerAuditLogListResponse,
  OwnerAuditLogQuery,
  OwnerAuditRetentionPolicy,
  OwnerAuditSeverity,
  OwnerInfraHealthStatus,
  OwnerInfrastructureNodeHealth,
  OwnerMicroserviceHealth,
  OwnerMonitoringHealthQuery,
  OwnerMonitoringHealthResponse,
  OwnerPlatformSettings,
  OwnerServiceGroup,
  OwnerServiceHealthStatus,
  OwnerTemplateLibraryItem,
  OwnerTemplateListResponse,
  PlatformToggleIntegration,
  TenantModuleCode,
  UpdateOwnerPlatformSettingsRequest
} from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createOwnerHttpClient } from "./owner";

export type OwnerTemplatesQuery = {
  search?: string;
  specialty?: string;
};

export type OwnerOperationsClientOptions = {
  baseUrl: string;
  ownerRole: string;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

export type OwnerOperationsClient = {
  listTemplates(query?: OwnerTemplatesQuery): Promise<OwnerTemplateListResponse>;
  listAuditLogs(query?: OwnerAuditLogQuery): Promise<OwnerAuditLogListResponse>;
  getMonitoringHealth(query?: OwnerMonitoringHealthQuery): Promise<OwnerMonitoringHealthResponse>;
  getPlatformSettings(): Promise<OwnerPlatformSettings>;
  updatePlatformSettings(payload: UpdateOwnerPlatformSettingsRequest): Promise<OwnerPlatformSettings>;
};

const VALID_MODULE_CODES = new Set<TenantModuleCode>([
  "website",
  "booking",
  "catalog",
  "payments",
  "reports",
  "notifications"
]);

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function toString(value: unknown, fallback: string): string {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toNullableString(value: unknown): string | null {
  return typeof value === "string" && value.trim() !== "" ? value : null;
}

function toNumber(value: unknown, fallback = 0): number {
  if (typeof value === "number" && Number.isFinite(value)) {
    return value;
  }

  if (typeof value === "string" && value.trim() !== "") {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }

  return fallback;
}

function toBoolean(value: unknown, fallback = false): boolean {
  return typeof value === "boolean" ? value : fallback;
}

function toStringArray(value: unknown): string[] {
  if (!Array.isArray(value)) {
    return [];
  }

  return value.filter((item): item is string => typeof item === "string" && item.trim() !== "");
}

function toModuleCodes(value: unknown): TenantModuleCode[] {
  return toStringArray(value)
    .map((code) => code.trim().toLowerCase())
    .filter((code): code is TenantModuleCode => VALID_MODULE_CODES.has(code as TenantModuleCode));
}

function toIsoString(value: unknown, fallback = ""): string {
  if (typeof value !== "string" || value.trim() === "") {
    return fallback;
  }

  const parsed = new Date(value);
  return Number.isNaN(parsed.getTime()) ? value : parsed.toISOString();
}

function toAuditSeverity(value: unknown): OwnerAuditSeverity {
  const normalized = typeof value === "string" ? value.trim().toLowerCase() : "";
  if (normalized === "critical" || normalized === "warning" || normalized === "info") {
    return normalized;
  }

  return "info";
}

function toRetentionPolicy(value: unknown): OwnerAuditRetentionPolicy {
  return value === "6y-hipaa" ? "6y-hipaa" : "90d-linear";
}

function toServiceGroup(value: unknown): OwnerServiceGroup {
  const normalized = typeof value === "string" ? value.trim().toLowerCase() : "";
  if (
    normalized === "gateway" ||
    normalized === "core" ||
    normalized === "clinical" ||
    normalized === "commerce"
  ) {
    return normalized;
  }

  return "core";
}

function toServiceHealthStatus(value: unknown): OwnerServiceHealthStatus {
  const normalized = typeof value === "string" ? value.trim().toLowerCase() : "";
  if (normalized === "healthy" || normalized === "degraded" || normalized === "offline") {
    return normalized;
  }

  return "offline";
}

function toInfraHealthStatus(value: unknown): OwnerInfraHealthStatus {
  const normalized = typeof value === "string" ? value.trim().toLowerCase() : "";
  if (
    normalized === "healthy" ||
    normalized === "degraded" ||
    normalized === "offline" ||
    normalized === "unprobed"
  ) {
    return normalized;
  }

  return "unprobed";
}

function adaptTemplateLibraryItem(raw: Record<string, unknown>, index: number): OwnerTemplateLibraryItem {
  const templateKey = toString(raw.templateKey, `template-${index + 1}`);
  return {
    templateKey,
    name: toString(raw.name, templateKey),
    specialty: toString(raw.specialty, ""),
    tagline: toString(raw.tagline, ""),
    primaryColor: toString(raw.primaryColor, "#1E5BD6"),
    accentColor: toString(raw.accentColor, "#14B8A6"),
    surfaceTint: toString(raw.surfaceTint, "#F8FAFC"),
    defaultModules: toModuleCodes(raw.defaultModules),
    activeTenantCount: toNumber(raw.activeTenantCount, 0),
    version: toString(raw.version, "V3.0"),
    featured: toBoolean(raw.featured, false),
    supportedModes: toStringArray(raw.supportedModes),
    sections: toStringArray(raw.sections),
    previewImageUrl: toString(raw.previewImageUrl, "")
  };
}

function adaptTemplateListResponse(raw: unknown): OwnerTemplateListResponse {
  const obj = isRecord(raw) ? raw : {};
  const rawItems = Array.isArray(obj.items) ? obj.items.filter(isRecord) : [];
  const items = rawItems.map(adaptTemplateLibraryItem);

  return {
    items,
    totalTemplates: toNumber(obj.totalTemplates, items.length),
    totalActiveTenants: toNumber(
      obj.totalActiveTenants,
      items.reduce((sum, item) => sum + item.activeTenantCount, 0)
    ),
    source: toString(obj.source, "api")
  };
}

function adaptAuditLogEntry(raw: Record<string, unknown>, index: number): OwnerAuditLogEntry {
  const payload = isRecord(raw.payload) ? raw.payload : {};
  const action = toString(raw.action, "unknown.action");

  return {
    id: toString(raw.id, `audit-${index + 1}`),
    occurredAtUtc: toIsoString(raw.occurredAtUtc),
    action,
    actionLabel: toString(raw.actionLabel, action),
    severity: toAuditSeverity(raw.severity),
    tenantId: toNullableString(raw.tenantId),
    tenantSlug: toString(raw.tenantSlug, "platform"),
    tenantName: toString(raw.tenantName, "Platform"),
    actor: toString(raw.actor, "unknown"),
    actorRole: toString(raw.actorRole, "Unknown"),
    correlationId: toNullableString(raw.correlationId),
    retentionPolicy: toRetentionPolicy(raw.retentionPolicy),
    summary: toString(raw.summary, ""),
    payload
  };
}

function adaptAuditLogListResponse(raw: unknown): OwnerAuditLogListResponse {
  const obj = isRecord(raw) ? raw : {};
  const rawItems = Array.isArray(obj.items) ? obj.items.filter(isRecord) : [];
  const items = rawItems.map(adaptAuditLogEntry);

  return {
    items,
    total: toNumber(obj.total, items.length),
    limit: toNumber(obj.limit, 50),
    offset: toNumber(obj.offset, 0),
    criticalCount: toNumber(obj.criticalCount, 0),
    piiAccessCount: toNumber(obj.piiAccessCount, 0),
    source: toString(obj.source, "api")
  };
}

function adaptMicroserviceHealth(raw: Record<string, unknown>, index: number): OwnerMicroserviceHealth {
  const name = toString(raw.name, `service-${index + 1}`);
  return {
    id: toString(raw.id, name),
    name,
    displayName: toString(raw.displayName, name),
    group: toServiceGroup(raw.group),
    groupLabel: toString(raw.groupLabel, ""),
    runtime: toString(raw.runtime, ".NET 9"),
    port: toNumber(raw.port, 0),
    status: toServiceHealthStatus(raw.status),
    latencyMs: toNumber(raw.latencyMs, 0),
    errorRatePercent: toNumber(raw.errorRatePercent, 0),
    uptimePercent: toNumber(raw.uptimePercent, 0),
    note: toString(raw.note, ""),
    checkedAtUtc: toIsoString(raw.checkedAtUtc)
  };
}

function adaptInfrastructureHealth(raw: Record<string, unknown>, index: number): OwnerInfrastructureNodeHealth {
  return {
    name: toString(raw.name, `Infrastructure ${index + 1}`),
    engine: toString(raw.engine, ""),
    status: toInfraHealthStatus(raw.status),
    metricLabel: toString(raw.metricLabel, "Probe"),
    metricValue: toString(raw.metricValue, "Chưa kết nối"),
    detail: toString(raw.detail, "")
  };
}

function adaptMonitoringHealthResponse(raw: unknown): OwnerMonitoringHealthResponse {
  const obj = isRecord(raw) ? raw : {};
  const services = Array.isArray(obj.services)
    ? obj.services.filter(isRecord).map(adaptMicroserviceHealth)
    : [];
  const infrastructure = Array.isArray(obj.infrastructure)
    ? obj.infrastructure.filter(isRecord).map(adaptInfrastructureHealth)
    : [];

  return {
    overallStatus: toServiceHealthStatus(obj.overallStatus),
    healthyCount: toNumber(
      obj.healthyCount,
      services.filter((svc) => svc.status === "healthy").length
    ),
    degradedCount: toNumber(
      obj.degradedCount,
      services.filter((svc) => svc.status === "degraded").length
    ),
    offlineCount: toNumber(
      obj.offlineCount,
      services.filter((svc) => svc.status === "offline").length
    ),
    totalCount: toNumber(obj.totalCount, services.length),
    gatewayLatencyMs: toNumber(obj.gatewayLatencyMs, 0),
    averageErrorRatePercent: toNumber(obj.averageErrorRatePercent, 0),
    checkedAtUtc: toIsoString(obj.checkedAtUtc),
    services,
    infrastructure,
    source: toString(obj.source, "api")
  };
}

function adaptToggleIntegration(raw: Record<string, unknown>, index: number): PlatformToggleIntegration {
  const id = toString(raw.id, `integration-${index + 1}`);
  return {
    id,
    name: toString(raw.name, id),
    channel: toString(raw.channel, ""),
    enabled: toBoolean(raw.enabled, false),
    modeNote: toString(raw.modeNote, "")
  };
}

function adaptPlatformSettings(raw: unknown): OwnerPlatformSettings {
  const obj = isRecord(raw) ? raw : {};

  return {
    defaultSubdomainSuffix: toString(obj.defaultSubdomainSuffix, "clinicos.vn"),
    cnameTarget: toString(obj.cnameTarget, "edge.clinicos.vn"),
    txtVerifyPrefix: toString(obj.txtVerifyPrefix, "_clinicos"),
    autoSslEnabled: toBoolean(obj.autoSslEnabled, true),
    linearAuditDays: toNumber(obj.linearAuditDays, 90),
    hipaaArchiveYears: toNumber(obj.hipaaArchiveYears, 6),
    maskPiiPayload: toBoolean(obj.maskPiiPayload, true),
    requireAuditReason: toBoolean(obj.requireAuditReason, true),
    paymentProviders: Array.isArray(obj.paymentProviders)
      ? obj.paymentProviders.filter(isRecord).map(adaptToggleIntegration)
      : [],
    notificationWorkers: Array.isArray(obj.notificationWorkers)
      ? obj.notificationWorkers.filter(isRecord).map(adaptToggleIntegration)
      : [],
    updatedAtUtc: toIsoString(obj.updatedAtUtc),
    updatedBy: toNullableString(obj.updatedBy),
    lastAuditReason: toNullableString(obj.lastAuditReason),
    source: toString(obj.source, "api")
  };
}

function buildQuerySuffix(params: URLSearchParams): string {
  const serialized = params.toString();
  return serialized.length > 0 ? `?${serialized}` : "";
}

export function createOwnerOperationsClient(
  options: OwnerOperationsClientOptions
): OwnerOperationsClient {
  const http = createOwnerHttpClient(options);

  return {
    async listTemplates(query) {
      const params = new URLSearchParams();
      if (query?.search?.trim()) {
        params.set("search", query.search.trim());
      }
      if (query?.specialty?.trim() && query.specialty.trim().toLowerCase() !== "all") {
        params.set("specialty", query.specialty.trim());
      }

      const raw = await http.request<unknown>(`/api/owner/templates${buildQuerySuffix(params)}`);
      return adaptTemplateListResponse(raw);
    },

    async listAuditLogs(query) {
      const params = new URLSearchParams();
      if (query?.severity && query.severity !== "all") {
        params.set("severity", query.severity);
      }
      if (query?.action && query.action !== "all") {
        params.set("action", query.action);
      }
      if (query?.tenant?.trim()) {
        params.set("tenant", query.tenant.trim());
      }
      if (query?.search?.trim()) {
        params.set("search", query.search.trim());
      }
      if (query?.limit !== undefined) {
        params.set("limit", String(query.limit));
      }
      if (query?.offset !== undefined) {
        params.set("offset", String(query.offset));
      }

      const raw = await http.request<unknown>(`/api/owner/audit-logs${buildQuerySuffix(params)}`);
      return adaptAuditLogListResponse(raw);
    },

    async getMonitoringHealth(query) {
      const params = new URLSearchParams();
      if (query?.group && query.group !== "all") {
        params.set("group", query.group);
      }
      if (query?.status && query.status !== "all") {
        params.set("status", query.status);
      }
      if (query?.search?.trim()) {
        params.set("search", query.search.trim());
      }

      const raw = await http.request<unknown>(`/api/owner/monitoring/health${buildQuerySuffix(params)}`);
      return adaptMonitoringHealthResponse(raw);
    },

    async getPlatformSettings() {
      const raw = await http.request<unknown>("/api/owner/platform-settings");
      return adaptPlatformSettings(raw);
    },

    async updatePlatformSettings(payload) {
      const raw = await http.request<unknown>("/api/owner/platform-settings", {
        method: "PUT",
        body: payload
      });
      return adaptPlatformSettings(raw);
    }
  };
}
