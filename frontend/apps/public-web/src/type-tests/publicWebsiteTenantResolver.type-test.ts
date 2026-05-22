import {
  createPublicWebsiteClient,
  resolvePublicTenantId,
  selectPublicHomePageSection,
  type PublicWebsiteClientOptions
} from "../services/publicWebsiteClient";

const resolverOptions = {
  baseUrl: "http://localhost:5173",
  tenantDomain: "0123456789abcdef0123456789abcdef.clinicos.local",
  mode: "real",
  fallbackToMock: false
} satisfies PublicWebsiteClientOptions;

const resolvedTenantId: Promise<string | null> = resolvePublicTenantId(resolverOptions);
const snapshot = await createPublicWebsiteClient({
  baseUrl: "http://localhost:5173",
  tenantId: "11111111-1111-4111-8111-111111111111",
  mode: "mock",
  fallbackToMock: true
}).getWebsiteSnapshot();
const homeSection = selectPublicHomePageSection(snapshot.data.pages);

createPublicWebsiteClient({
  baseUrl: "http://localhost:5173",
  tenantDomain: "0123456789abcdef0123456789abcdef.clinicos.local",
  mode: "real",
  fallbackToMock: false
});

snapshot.data.pages[0]?.pageKey satisfies string | undefined;
homeSection?.content.title satisfies string | undefined;
void resolvedTenantId;
