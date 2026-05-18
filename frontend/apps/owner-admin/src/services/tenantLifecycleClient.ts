import type { TenantClient } from "@clinic-saas/api-client";
import type { TenantDetail, TenantStatus } from "@clinic-saas/shared-types";

export type TenantLifecycleAction = "activate" | "suspend" | "archive" | "restore";
export type TenantLifecycleTargetStatus = Exclude<TenantStatus, "Draft">;

export function tenantStatusForLifecycleAction(action: TenantLifecycleAction): TenantLifecycleTargetStatus {
  if (action === "archive") {
    return "Archived";
  }

  if (action === "suspend") {
    return "Suspended";
  }

  return "Active";
}

export function applyTenantLifecycleAction(
  client: Pick<TenantClient, "updateTenantStatus">,
  tenantId: string,
  action: TenantLifecycleAction
): Promise<TenantDetail> {
  return client.updateTenantStatus(tenantId, {
    status: tenantStatusForLifecycleAction(action)
  });
}
