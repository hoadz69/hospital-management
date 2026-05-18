import type { TenantClient } from "@clinic-saas/api-client";
import type { TenantDetail } from "@clinic-saas/shared-types";
import {
  applyTenantLifecycleAction,
  tenantStatusForLifecycleAction,
  type TenantLifecycleAction
} from "../services/tenantLifecycleClient";

declare const client: TenantClient;

async function assertLifecycleApiContract(action: TenantLifecycleAction) {
  const status = tenantStatusForLifecycleAction(action);
  status satisfies "Active" | "Suspended" | "Archived";

  const tenant: TenantDetail = await applyTenantLifecycleAction(client, "tenant-id", action);
  tenant.status satisfies "Draft" | "Active" | "Suspended" | "Archived";
}

void assertLifecycleApiContract;

