import {
  createOwnerOperationsClient,
  type OwnerOperationsClient,
  type OwnerOperationsClientOptions,
  type OwnerTemplatesQuery
} from "@clinic-saas/api-client";
import type {
  OwnerAuditActionType,
  OwnerAuditLogEntry,
  OwnerAuditLogListResponse,
  OwnerAuditLogQuery,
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
  TenantModuleCode,
  UpdateOwnerPlatformSettingsRequest
} from "@clinic-saas/shared-types";
import {
  createAppOwnerOperationsClient,
  createDefaultPlatformSettings,
  ownerOperationsClient,
  type OwnerDataSource,
  type OwnerOperationsClientMode,
  type OwnerOperationsResult,
  type OwnerOperationsService
} from "../services/ownerOperationsClient";

declare const clientOptions: OwnerOperationsClientOptions;
const directClient: OwnerOperationsClient = createOwnerOperationsClient(clientOptions);

const realService: OwnerOperationsService = createAppOwnerOperationsClient({
  baseUrl: "http://localhost:5018",
  mode: "real" satisfies OwnerOperationsClientMode,
  fallbackToMock: false,
  ownerRole: "OwnerSuperAdmin"
});

const singletonService: OwnerOperationsService = ownerOperationsClient;

async function assertOwnerOperationsContracts() {
  const templatesQuery: OwnerTemplatesQuery = { search: "dental", specialty: "all" };
  const directTemplates: OwnerTemplateListResponse = await directClient.listTemplates(templatesQuery);
  const firstTemplate: OwnerTemplateLibraryItem | undefined = directTemplates.items[0];
  if (firstTemplate) {
    firstTemplate.defaultModules satisfies TenantModuleCode[];
  }

  const auditQuery: OwnerAuditLogQuery = {
    severity: "critical" satisfies OwnerAuditSeverity,
    action: "platform.settings_updated" satisfies OwnerAuditActionType,
    limit: 20,
    offset: 0
  };
  const directAudit: OwnerAuditLogListResponse = await directClient.listAuditLogs(auditQuery);
  const firstAudit: OwnerAuditLogEntry | undefined = directAudit.items[0];
  if (firstAudit) {
    firstAudit.severity satisfies "info" | "warning" | "critical";
    firstAudit.retentionPolicy satisfies "90d-linear" | "6y-hipaa";
  }

  const monitoringQuery: OwnerMonitoringHealthQuery = {
    group: "core" satisfies OwnerServiceGroup,
    status: "healthy" satisfies OwnerServiceHealthStatus,
    search: "tenant"
  };
  const directMonitoring: OwnerMonitoringHealthResponse =
    await directClient.getMonitoringHealth(monitoringQuery);
  const firstService: OwnerMicroserviceHealth | undefined = directMonitoring.services[0];
  if (firstService) {
    firstService.status satisfies "healthy" | "degraded" | "offline";
  }
  const firstInfra: OwnerInfrastructureNodeHealth | undefined = directMonitoring.infrastructure[0];
  if (firstInfra) {
    firstInfra.status satisfies OwnerInfraHealthStatus;
    firstInfra.status satisfies "healthy" | "degraded" | "offline" | "unprobed";
  }

  const defaults: OwnerPlatformSettings = createDefaultPlatformSettings();
  const updatePayload: UpdateOwnerPlatformSettingsRequest = {
    defaultSubdomainSuffix: defaults.defaultSubdomainSuffix,
    cnameTarget: defaults.cnameTarget,
    txtVerifyPrefix: defaults.txtVerifyPrefix,
    autoSslEnabled: defaults.autoSslEnabled,
    linearAuditDays: defaults.linearAuditDays,
    hipaaArchiveYears: defaults.hipaaArchiveYears,
    maskPiiPayload: defaults.maskPiiPayload,
    requireAuditReason: defaults.requireAuditReason,
    paymentProviders: defaults.paymentProviders,
    notificationWorkers: defaults.notificationWorkers,
    auditReason: "Type-test validation update"
  };

  const directSettings: OwnerPlatformSettings = await directClient.getPlatformSettings();
  const directUpdated: OwnerPlatformSettings = await directClient.updatePlatformSettings(updatePayload);
  directSettings.source satisfies string;
  directUpdated.lastAuditReason satisfies string | null;

  const wrappedTemplates: OwnerOperationsResult<OwnerTemplateListResponse> =
    await singletonService.listTemplates();
  const wrappedAudit: OwnerOperationsResult<OwnerAuditLogListResponse> =
    await singletonService.listAuditLogs(auditQuery);
  const wrappedMonitoring: OwnerOperationsResult<OwnerMonitoringHealthResponse> =
    await realService.getMonitoringHealth();
  const wrappedSettings: OwnerOperationsResult<OwnerPlatformSettings> =
    await realService.getPlatformSettings();
  const wrappedUpdated: OwnerOperationsResult<OwnerPlatformSettings> =
    await realService.updatePlatformSettings(updatePayload);

  const source: OwnerDataSource = wrappedTemplates.source;
  source satisfies "api" | "mock";

  if (wrappedAudit.source === "api") {
    wrappedAudit.errorMessage satisfies undefined;
  } else {
    wrappedAudit.source satisfies "mock";
    wrappedAudit.errorMessage satisfies string | undefined;
  }

  void wrappedMonitoring;
  void wrappedSettings;
  void wrappedUpdated;
}

void assertOwnerOperationsContracts;
