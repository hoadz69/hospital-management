import { createOwnerBillingClient, type OwnerBillingClient as RealOwnerBillingClient } from "@clinic-saas/api-client";
import type { OwnerTenantBillingDetail } from "@clinic-saas/shared-types";
import { ownerApiContext } from "./ownerApiContext";

export type OwnerBillingClient = {
  getTenantBillingDetail(tenantId: string): Promise<OwnerTenantBillingDetail>;
};

function createAppOwnerBillingClient(options: {
  baseUrl?: string;
  ownerRole: string;
}): OwnerBillingClient {
  if (options.baseUrl === undefined) {
    return {
      async getTenantBillingDetail() {
        throw new Error("Owner billing API baseUrl is required. Set VITE_API_BASE_URL before opening tenant billing detail.");
      }
    };
  }

  const realClient: RealOwnerBillingClient = createOwnerBillingClient({
    baseUrl: options.baseUrl,
    ownerRole: options.ownerRole
  });

  return {
    getTenantBillingDetail(tenantId) {
      return realClient.getTenantBillingDetail(tenantId);
    }
  };
}

export const ownerBillingClient = createAppOwnerBillingClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  ownerRole: ownerApiContext.ownerRole
});
