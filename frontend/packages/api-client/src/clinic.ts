import { createHttpClient, resolveHttpHeaders, type HttpClient, type HttpHeaderSource } from "./httpClient";

export type ClinicTenantContext = string | (() => string | undefined | null);

export type ClinicAccessTokenSource = string | (() => string | undefined | null);

export type ClinicHttpClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  headers?: HttpHeaderSource;
  accessToken?: ClinicAccessTokenSource;
  refreshAccessToken?: () => Promise<string | null>;
};

function resolveTenantId(source: ClinicTenantContext): string {
  const tenantId = typeof source === "function" ? source() : source;
  if (!tenantId || tenantId.trim() === "") {
    throw new Error("Clinic API client requires tenant context.");
  }

  return tenantId.trim();
}

function resolveAccessToken(source: ClinicAccessTokenSource | undefined): string | undefined {
  const token = typeof source === "function" ? source() : source;
  return token && token.trim() !== "" ? token.trim() : undefined;
}

export function createClinicHttpClient(options: ClinicHttpClientOptions): HttpClient {
  return createHttpClient({
    baseUrl: options.baseUrl,
    refreshAccessToken: options.refreshAccessToken,
    headers: () => {
      const resolvedHeaders = resolveHttpHeaders(options.headers);
      const token = resolveAccessToken(options.accessToken);
      return {
        ...resolvedHeaders,
        ...(token && !resolvedHeaders.Authorization ? { Authorization: `Bearer ${token}` } : {}),
        "X-Tenant-Id": resolveTenantId(options.tenantId)
      };
    }
  });
}
