import { createClinicDomainClient, type ClinicDomainClient } from "@clinic-saas/api-client";
import type { DomainDnsSslState, DomainResponse, RegisterDomainRequest } from "@clinic-saas/shared-types";
import {
  buildClinicAuthHeaders,
  clinicApiContext,
  refreshClinicAccessToken,
  type ClinicApiMode
} from "./clinicApiContext";

export type DomainSettingsSource = "api" | "mock";

export type DomainSettingsResult = {
  items: DomainDnsSslState[];
  source: DomainSettingsSource;
};

export type DomainSettingsClientOptions = {
  baseUrl?: string;
  tenantId: string;
  clinicRole?: string;
  mode: ClinicApiMode;
  fallbackToMock?: boolean;
};

export type DomainSettingsClient = {
  listDomainStates(): Promise<DomainSettingsResult>;
  registerDomain(request: RegisterDomainRequest): Promise<DomainResponse>;
  retryDns(domainId: string): Promise<DomainDnsSslState>;
  refreshSslStatus(domainId: string): Promise<DomainDnsSslState>;
  requestSsl(domainId: string): Promise<DomainDnsSslState>;
};

const now = new Date().toISOString();

const mockDomainStates: DomainDnsSslState[] = [
  {
    domainId: "11111111-1111-1111-1111-111111111111",
    domainName: "clinic-saigon.vn",
    dnsStatus: "verified",
    dnsRecords: [
      {
        recordType: "CNAME",
        host: "www",
        expectedValue: "cname.clinicos.vn",
        actualValue: "cname.clinicos.vn",
        status: "verified",
        message: "Đã xác minh bản ghi CNAME."
      },
      {
        recordType: "TXT",
        host: "_clinicos-verify",
        expectedValue: "clinicos-tenant-verify=8a7f3e2c",
        actualValue: "clinicos-tenant-verify=8a7f3e2c",
        status: "verified",
        message: "Đã xác minh bản ghi TXT."
      }
    ],
    lastCheckedAt: now,
    retryCount: 2,
    nextRetryAt: null,
    sslStatus: "issued",
    sslIssuer: "ACME staging",
    expiresAt: "2026-08-12T00:00:00.000Z",
    message: "Tên miền đang hoạt động."
  },
  {
    domainId: "22222222-2222-2222-2222-222222222222",
    domainName: "saigon-clinic.com",
    dnsStatus: "propagating",
    dnsRecords: [
      {
        recordType: "CNAME",
        host: "www",
        expectedValue: "cname.clinicos.vn",
        actualValue: "pending",
        status: "propagating",
        message: "Đang đồng bộ DNS toàn cầu."
      }
    ],
    lastCheckedAt: now,
    retryCount: 1,
    nextRetryAt: new Date(Date.now() + 5 * 60 * 1000).toISOString(),
    sslStatus: "none",
    sslIssuer: null,
    expiresAt: null,
    message: "Đang chờ hệ thống DNS cập nhật."
  }
];

function cloneMockStates(): DomainDnsSslState[] {
  return structuredClone(mockDomainStates);
}

function createMockDomainResponse(request: RegisterDomainRequest): DomainResponse {
  const domainName = request.domainName.trim();
  const normalizedDomainName = domainName.toLowerCase();

  return {
    id: crypto.randomUUID(),
    tenantId: clinicApiContext.tenantId || "mock-tenant",
    domainName,
    normalizedDomainName,
    domainType: request.domainType ?? "CustomDomain",
    status: "Pending",
    isPrimary: request.isPrimary,
    sslState: "None",
    dnsTarget: "cname.clinicos.vn",
    verifiedAtUtc: null,
    lastCheckedAtUtc: null,
    lastErrorMessage: null
  };
}

function hasBaseUrl(value: string | undefined): value is string {
  return typeof value === "string" && value.trim() !== "";
}

function createRealClient(options: DomainSettingsClientOptions): ClinicDomainClient | null {
  const baseUrl = hasBaseUrl(options.baseUrl) ? options.baseUrl : null;
  const missingConfig = baseUrl === null || !options.tenantId.trim();
  if (missingConfig && options.mode === "real") {
    throw new Error("Domain settings real mode requires VITE_API_BASE_URL and VITE_CLINIC_TENANT_ID.");
  }

  if (missingConfig) {
    return null;
  }

  return createClinicDomainClient({
    baseUrl,
    tenantId: options.tenantId,
    headers: () => buildClinicAuthHeaders(options.clinicRole),
    refreshAccessToken: () => refreshClinicAccessToken(options.baseUrl)
  });
}

export function createDomainSettingsClient(options: DomainSettingsClientOptions): DomainSettingsClient {
  const fallbackEnabled = options.fallbackToMock !== false;
  const realClient = options.mode === "mock" ? null : createRealClient(options);

  async function withFallback<T>(operation: (client: ClinicDomainClient) => Promise<T>, fallback: () => T): Promise<T> {
    if (!realClient) {
      return fallback();
    }

    try {
      return await operation(realClient);
    } catch (error) {
      if (!fallbackEnabled) {
        throw error;
      }

      return fallback();
    }
  }

  return {
    async listDomainStates() {
      if (!realClient) {
        return { items: cloneMockStates(), source: "mock" };
      }

      try {
        return { items: await realClient.listDomainDnsSslStates(), source: "api" };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return { items: cloneMockStates(), source: "mock" };
      }
    },

    registerDomain(request) {
      return withFallback(
        (client) => client.registerDomain(request),
        () => createMockDomainResponse(request)
      );
    },

    retryDns(domainId) {
      return withFallback(
        (client) => client.retryDomainDns(domainId),
        () => cloneMockStates().find((item) => item.domainId === domainId) ?? cloneMockStates()[0]!
      );
    },

    refreshSslStatus(domainId) {
      return withFallback(
        (client) => client.getDomainSslStatus(domainId),
        () => cloneMockStates().find((item) => item.domainId === domainId) ?? cloneMockStates()[0]!
      );
    },

    requestSsl(domainId) {
      return withFallback(
        (client) => client.requestDomainSslIssuance(domainId),
        () => ({
          ...(cloneMockStates().find((item) => item.domainId === domainId) ?? cloneMockStates()[0]!),
          sslStatus: "pending",
          message: "SSL issuance queued."
        })
      );
    }
  };
}

export const domainSettingsClient = createDomainSettingsClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: clinicApiContext.tenantId,
  clinicRole: clinicApiContext.clinicRole,
  mode: (import.meta.env.VITE_CLINIC_OPERATIONS_API_MODE ?? "auto") as ClinicApiMode,
  fallbackToMock: import.meta.env.VITE_CLINIC_OPERATIONS_API_FALLBACK !== "false"
});
