import type { DomainDnsSslState, DomainResponse, RegisterDomainRequest } from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";

type ClinicDomainClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

type DomainDnsSslStateListResponse = {
  items?: DomainDnsSslState[];
};

export type ClinicDomainClient = {
  listDomainDnsSslStates(): Promise<DomainDnsSslState[]>;
  registerDomain(request: RegisterDomainRequest): Promise<DomainResponse>;
  retryDomainDns(domainId: string): Promise<DomainDnsSslState>;
  getDomainSslStatus(domainId: string): Promise<DomainDnsSslState>;
  requestDomainSslIssuance(domainId: string): Promise<DomainDnsSslState>;
};

function resolveTenantId(source: ClinicTenantContext): string {
  const tenantId = typeof source === "function" ? source() : source;
  if (!tenantId || tenantId.trim() === "") {
    throw new Error("Clinic domain client requires tenant context.");
  }

  return tenantId.trim();
}

function unwrapDomainStates(payload: DomainDnsSslStateListResponse | DomainDnsSslState[]): DomainDnsSslState[] {
  return Array.isArray(payload) ? payload : payload.items ?? [];
}

export function createClinicDomainClient(options: ClinicDomainClientOptions): ClinicDomainClient {
  const tenantId = () => resolveTenantId(options.tenantId);
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId,
    headers: options.headers,
    refreshAccessToken: options.refreshAccessToken
  });

  return {
    async listDomainDnsSslStates() {
      const raw = await http.request<DomainDnsSslStateListResponse | DomainDnsSslState[]>(
        `/api/tenants/${tenantId()}/domains`
      );

      return unwrapDomainStates(raw);
    },

    registerDomain(request) {
      return http.request<DomainResponse>(`/api/tenants/${tenantId()}/domains`, {
        method: "POST",
        body: request
      });
    },

    retryDomainDns(domainId) {
      return http.request<DomainDnsSslState>(
        `/api/tenants/${tenantId()}/domains/${encodeURIComponent(domainId)}/dns-retry`,
        { method: "POST" }
      );
    },

    getDomainSslStatus(domainId) {
      return http.request<DomainDnsSslState>(
        `/api/tenants/${tenantId()}/domains/${encodeURIComponent(domainId)}/ssl-status`
      );
    },

    requestDomainSslIssuance(domainId) {
      return http.request<DomainDnsSslState>(
        `/api/tenants/${tenantId()}/domains/${encodeURIComponent(domainId)}/ssl-request`,
        { method: "POST" }
      );
    }
  };
}
