import { createHttpClient, resolveHttpHeaders, type HttpClient, type HttpHeaderSource } from "./httpClient";

export type OwnerAccessTokenSource = string | (() => string | undefined | null);

export type OwnerHttpClientOptions = {
  baseUrl: string;
  ownerRole: string;
  headers?: HttpHeaderSource;
  accessToken?: OwnerAccessTokenSource;
  refreshAccessToken?: () => Promise<string | null>;
};

function resolveAccessToken(source: OwnerAccessTokenSource | undefined): string | undefined {
  const token = typeof source === "function" ? source() : source;
  return token && token.trim() !== "" ? token.trim() : undefined;
}

export function createOwnerHttpClient(options: OwnerHttpClientOptions): HttpClient {
  const ownerRole = options.ownerRole.trim();
  if (!ownerRole) {
    throw new Error("Owner API client requires a non-empty ownerRole.");
  }

  return createHttpClient({
    baseUrl: options.baseUrl,
    refreshAccessToken: options.refreshAccessToken,
    headers: () => {
      const resolvedHeaders = resolveHttpHeaders(options.headers);
      const token = resolveAccessToken(options.accessToken);
      return {
        ...resolvedHeaders,
        ...(token && !resolvedHeaders.Authorization ? { Authorization: `Bearer ${token}` } : {}),
        "X-Owner-Role": ownerRole
      };
    }
  });
}
