// Type-test kiểm tra toàn bộ exported route constants và page modules mới của Owner Admin.
import OwnerAuditLogsPage from "../pages/OwnerAuditLogsPage.vue";
import OwnerBillingOverviewPage from "../pages/OwnerBillingOverviewPage.vue";
import OwnerDomainsPage from "../pages/OwnerDomainsPage.vue";
import OwnerMonitoringPage from "../pages/OwnerMonitoringPage.vue";
import OwnerPlatformSettingsPage from "../pages/OwnerPlatformSettingsPage.vue";
import OwnerTemplatesPage from "../pages/OwnerTemplatesPage.vue";
import PlatformPanoramaPage from "../pages/PlatformPanoramaPage.vue";
import {
  ownerAuditLogsRoutePath,
  ownerBillingOverviewRoutePath,
  ownerDomainsRoutePath,
  ownerMonitoringRoutePath,
  ownerOverviewRoutePath,
  ownerPlatformRoutePaths,
  ownerPlatformSettingsRoutePath,
  ownerTemplatesRoutePath,
  ownerTenantBillingRoutePath,
  ownerTenantOnboardingRoutePath,
  router
} from "../router";

ownerOverviewRoutePath satisfies "/overview";
ownerDomainsRoutePath satisfies "/domains";
ownerTemplatesRoutePath satisfies "/templates";
ownerBillingOverviewRoutePath satisfies "/billing";
ownerMonitoringRoutePath satisfies "/monitoring";
ownerAuditLogsRoutePath satisfies "/audit-logs";
ownerPlatformSettingsRoutePath satisfies "/settings";
ownerTenantBillingRoutePath satisfies "/clinics/:tenantId/billing";
ownerTenantOnboardingRoutePath satisfies "/owner/tenants/onboard";

ownerPlatformRoutePaths.overview satisfies "/overview";
ownerPlatformRoutePaths.domains satisfies "/domains";
ownerPlatformRoutePaths.templates satisfies "/templates";
ownerPlatformRoutePaths.billing satisfies "/billing";
ownerPlatformRoutePaths.monitoring satisfies "/monitoring";
ownerPlatformRoutePaths.auditLogs satisfies "/audit-logs";
ownerPlatformRoutePaths.settings satisfies "/settings";

PlatformPanoramaPage satisfies object;
OwnerDomainsPage satisfies object;
OwnerTemplatesPage satisfies object;
OwnerBillingOverviewPage satisfies object;
OwnerMonitoringPage satisfies object;
OwnerAuditLogsPage satisfies object;
OwnerPlatformSettingsPage satisfies object;
router satisfies object;
