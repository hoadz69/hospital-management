import type { DomainDnsSslState, TenantClient } from "@clinic-saas/api-client";

declare const client: TenantClient;

async function assertDomainOperationsContract() {
  const list: DomainDnsSslState[] = await client.listTenantDomainDnsSslStates("tenant-id");
  const retry: DomainDnsSslState = await client.retryTenantDomainDns("tenant-id", "domain-id");
  const ssl: DomainDnsSslState = await client.getTenantDomainSslStatus("tenant-id", "domain-id");

  const [first] = list;
  const record = first.dnsRecords[0];

  record.recordType satisfies "CNAME" | "TXT";
  retry.retryCount satisfies number;
  ssl.sslStatus satisfies "none" | "pending" | "issued" | "failed";
}

void assertDomainOperationsContract;
