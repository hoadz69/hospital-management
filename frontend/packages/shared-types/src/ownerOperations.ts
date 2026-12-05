import type { TenantModuleCode } from "./tenant";

export type OwnerTemplateLibraryItem = {
  templateKey: string;
  name: string;
  specialty: string;
  tagline: string;
  primaryColor: string;
  accentColor: string;
  surfaceTint: string;
  defaultModules: TenantModuleCode[];
  activeTenantCount: number;
  version: string;
  featured: boolean;
  supportedModes: string[];
  sections: string[];
  previewImageUrl: string;
};

export type OwnerTemplateListResponse = {
  items: OwnerTemplateLibraryItem[];
  totalTemplates: number;
  totalActiveTenants: number;
  source: string;
};

export type OwnerAuditActionType =
  | "tenant.created"
  | "plan.changed"
  | "domain.dns_verified"
  | "billing.refund_intent"
  | "patient.pii_access"
  | "platform.settings_updated"
  | (string & {});

export type OwnerAuditSeverity = "info" | "warning" | "critical";

export type OwnerAuditRetentionPolicy = "90d-linear" | "6y-hipaa";

export type OwnerAuditLogEntry = {
  id: string;
  occurredAtUtc: string;
  action: OwnerAuditActionType;
  actionLabel: string;
  severity: OwnerAuditSeverity;
  tenantId: string | null;
  tenantSlug: string;
  tenantName: string;
  actor: string;
  actorRole: string;
  correlationId: string | null;
  retentionPolicy: OwnerAuditRetentionPolicy;
  summary: string;
  payload: Record<string, unknown>;
};

export type OwnerAuditLogQuery = {
  severity?: "all" | OwnerAuditSeverity;
  action?: "all" | OwnerAuditActionType;
  tenant?: string;
  search?: string;
  limit?: number;
  offset?: number;
};

export type OwnerAuditLogListResponse = {
  items: OwnerAuditLogEntry[];
  total: number;
  limit: number;
  offset: number;
  criticalCount: number;
  piiAccessCount: number;
  source: string;
};

export type OwnerServiceGroup = "gateway" | "core" | "clinical" | "commerce";

export type OwnerServiceHealthStatus = "healthy" | "degraded" | "offline";

export type OwnerInfraHealthStatus = "healthy" | "degraded" | "offline" | "unprobed";

export type OwnerMicroserviceHealth = {
  id: string;
  name: string;
  displayName: string;
  group: OwnerServiceGroup;
  groupLabel: string;
  runtime: string;
  port: number;
  status: OwnerServiceHealthStatus;
  latencyMs: number;
  errorRatePercent: number;
  uptimePercent: number;
  note: string;
  checkedAtUtc: string;
};

export type OwnerInfrastructureNodeHealth = {
  name: string;
  engine: string;
  status: OwnerInfraHealthStatus;
  metricLabel: string;
  metricValue: string;
  detail: string;
};

export type OwnerMonitoringHealthQuery = {
  group?: "all" | OwnerServiceGroup;
  status?: "all" | OwnerServiceHealthStatus;
  search?: string;
};

export type OwnerMonitoringHealthResponse = {
  overallStatus: OwnerServiceHealthStatus;
  healthyCount: number;
  degradedCount: number;
  offlineCount: number;
  totalCount: number;
  gatewayLatencyMs: number;
  averageErrorRatePercent: number;
  checkedAtUtc: string;
  services: OwnerMicroserviceHealth[];
  infrastructure: OwnerInfrastructureNodeHealth[];
  source: string;
};

export type PlatformToggleIntegration = {
  id: string;
  name: string;
  channel: string;
  enabled: boolean;
  modeNote: string;
};

export type OwnerPlatformSettings = {
  defaultSubdomainSuffix: string;
  cnameTarget: string;
  txtVerifyPrefix: string;
  autoSslEnabled: boolean;
  linearAuditDays: number;
  hipaaArchiveYears: number;
  maskPiiPayload: boolean;
  requireAuditReason: boolean;
  paymentProviders: PlatformToggleIntegration[];
  notificationWorkers: PlatformToggleIntegration[];
  updatedAtUtc: string;
  updatedBy: string | null;
  lastAuditReason: string | null;
  source: string;
};

export type UpdateOwnerPlatformSettingsRequest = {
  defaultSubdomainSuffix: string;
  cnameTarget: string;
  txtVerifyPrefix: string;
  autoSslEnabled: boolean;
  linearAuditDays: number;
  hipaaArchiveYears: number;
  maskPiiPayload: boolean;
  requireAuditReason: boolean;
  paymentProviders: PlatformToggleIntegration[];
  notificationWorkers: PlatformToggleIntegration[];
  auditReason: string;
};
