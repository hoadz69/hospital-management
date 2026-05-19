import {
  createPublicWebsiteClient,
  resolvePublicTenantId,
  type PublicWebsiteClientOptions
} from "../services/publicWebsiteClient";

const resolverOptions = {
  baseUrl: "http://localhost:5173",
  tenantDomain: "0123456789abcdef0123456789abcdef.clinicos.local",
  mode: "real",
  fallbackToMock: false
} satisfies PublicWebsiteClientOptions;

const resolvedTenantId: Promise<string | null> = resolvePublicTenantId(resolverOptions);

createPublicWebsiteClient({
  baseUrl: "http://localhost:5173",
  tenantDomain: "0123456789abcdef0123456789abcdef.clinicos.local",
  mode: "real",
  fallbackToMock: false
});

void resolvedTenantId;
