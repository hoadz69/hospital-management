import type { TenantDetail } from "@clinic-saas/shared-types";
import {
  buildTenantBillingDetail,
  tenantBillingTabs,
  type TenantBillingDetail
} from "../components/tenantBillingDetailModel";
import TenantBillingDetailPage from "../pages/TenantBillingDetailPage.vue";
import { ownerTenantBillingRoutePath, router } from "../router";

ownerTenantBillingRoutePath satisfies "/clinics/:tenantId/billing";
TenantBillingDetailPage satisfies object;
tenantBillingTabs[0] satisfies "Invoices";

declare const tenant: TenantDetail;
const detail = buildTenantBillingDetail(tenant);

detail satisfies TenantBillingDetail;
detail.tenantName satisfies string;
detail.invoices[0]?.status satisfies string | undefined;
router satisfies object;
