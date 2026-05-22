import type { DomainDnsSslState, DomainResponse, RegisterDomainRequest } from "@clinic-saas/shared-types";
import { createDomainSettingsClient } from "../services/domainSettingsClient";

async function assertDomainSettingsClient() {
  const client = createDomainSettingsClient({
    baseUrl: "http://127.0.0.1:5018",
    tenantId: "11111111-1111-1111-1111-111111111111",
    clinicRole: "clinic.admin",
    mode: "mock",
    fallbackToMock: true
  });

  const list = await client.listDomainStates();
  const first = list.items[0]!;
  const retry = await client.retryDns(first.domainId);
  const sslStatus = await client.refreshSslStatus(first.domainId);
  const sslRequest = await client.requestSsl(first.domainId);
  const registerRequest: RegisterDomainRequest = {
    domainName: "clinic.example.vn",
    domainType: "CustomDomain",
    isPrimary: false
  };
  const registered = await client.registerDomain(registerRequest);

  list.source satisfies "api" | "mock";
  first satisfies DomainDnsSslState;
  retry.dnsStatus satisfies DomainDnsSslState["dnsStatus"];
  sslStatus.sslStatus satisfies DomainDnsSslState["sslStatus"];
  sslRequest.message satisfies string | null;
  registered satisfies DomainResponse;
}

void assertDomainSettingsClient;
