import { createOwnerPlanCatalogClient, createTenantClient } from "@clinic-saas/api-client";
import { resolveOwnerApiContext } from "../services/ownerApiContext";

const context = resolveOwnerApiContext({
  envOwnerRole: "OwnerSuperAdmin"
});

context.ownerRole satisfies string;

createTenantClient({
  baseUrl: "http://127.0.0.1:5005",
  mode: "real",
  ownerRole: context.ownerRole
});

createOwnerPlanCatalogClient({
  baseUrl: "http://127.0.0.1:5005",
  ownerRole: context.ownerRole
});

