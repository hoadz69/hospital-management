import { createPublicIdentityClient, HttpError } from "@clinic-saas/api-client";

const DEFAULT_OWNER_API_ROLE = "OwnerSuperAdmin";

export const OWNER_ADMIN_SESSION_STORAGE_KEY = "clinic-saas.owner-admin.session";
export const OWNER_ADMIN_ACCESS_TOKEN_STORAGE_KEY = "clinic-saas.owner-admin.access_token";
export const OWNER_ADMIN_REFRESH_TOKEN_STORAGE_KEY = "clinic-saas.owner-admin.refresh_token";

export type OwnerApiContextInput = {
  envOwnerRole?: string;
};

export type OwnerApiContext = {
  ownerRole: string;
};

type StoredOwnerSession = {
  role?: unknown;
  accessToken?: unknown;
  refreshToken?: unknown;
  expiresAtUtc?: unknown;
};

type JwtPayloadClaims = {
  role?: unknown;
  roles?: unknown;
  exp?: unknown;
};

function decodeJwtPayload(token: string): JwtPayloadClaims | null {
  const parts = token.split(".");
  if (parts.length !== 3 || !parts[1]) {
    return null;
  }

  try {
    const base64 = parts[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), "=");
    const binary = typeof atob === "function" ? atob(padded) : "";
    if (!binary) {
      return null;
    }

    const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
    const json = new TextDecoder().decode(bytes);
    const parsed = JSON.parse(json) as unknown;
    return typeof parsed === "object" && parsed !== null ? (parsed as JwtPayloadClaims) : null;
  } catch {
    return null;
  }
}

function isUsableOwnerJwt(token: string): boolean {
  const claims = decodeJwtPayload(token);
  if (!claims) {
    return true;
  }

  if (typeof claims.exp === "number" && claims.exp * 1000 <= Date.now()) {
    return false;
  }

  const singleRole = typeof claims.role === "string" ? claims.role.trim() : "";
  if (singleRole === "patient" || singleRole === "public.tenant") {
    return false;
  }

  return true;
}

export function readOwnerAccessToken(explicitEnvToken: string | undefined = import.meta.env.VITE_OWNER_ACCESS_TOKEN): string | null {
  const envToken = explicitEnvToken?.trim() ?? "";
  if (envToken) {
    return isUsableOwnerJwt(envToken) ? envToken : null;
  }

  if (typeof window === "undefined" || !window.sessionStorage) {
    return null;
  }

  try {
    const rawSession = window.sessionStorage.getItem(OWNER_ADMIN_SESSION_STORAGE_KEY);
    if (rawSession) {
      const parsed = JSON.parse(rawSession) as StoredOwnerSession;
      const role = typeof parsed.role === "string" ? parsed.role.trim() : "";
      const accessToken = typeof parsed.accessToken === "string" ? parsed.accessToken.trim() : "";
      const expiresAtUtc = typeof parsed.expiresAtUtc === "string" ? Date.parse(parsed.expiresAtUtc) : NaN;
      const notExpired = Number.isNaN(expiresAtUtc) || expiresAtUtc > Date.now();

      if (
        accessToken &&
        (role === "" || role === "owner.super_admin" || role === "OwnerSuperAdmin") &&
        notExpired &&
        isUsableOwnerJwt(accessToken)
      ) {
        return accessToken;
      }
    }
  } catch {
    // Bỏ qua sessionStorage không hợp lệ.
  }

  try {
    const rawToken = window.sessionStorage.getItem(OWNER_ADMIN_ACCESS_TOKEN_STORAGE_KEY)?.trim() ?? "";
    if (rawToken && isUsableOwnerJwt(rawToken)) {
      return rawToken;
    }
  } catch {
    // Bỏ qua lỗi đọc sessionStorage.
  }

  return null;
}

export function readOwnerRefreshToken(): string | null {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return null;
  }

  try {
    const rawSession = window.sessionStorage.getItem(OWNER_ADMIN_SESSION_STORAGE_KEY);
    if (rawSession) {
      const parsed = JSON.parse(rawSession) as StoredOwnerSession;
      const refreshToken = typeof parsed.refreshToken === "string" ? parsed.refreshToken.trim() : "";
      if (refreshToken) {
        return refreshToken;
      }
    }
  } catch {
    // Bỏ qua lỗi đọc sessionStorage.
  }

  try {
    const rawToken = window.sessionStorage.getItem(OWNER_ADMIN_REFRESH_TOKEN_STORAGE_KEY)?.trim() ?? "";
    return rawToken || null;
  } catch {
    return null;
  }
}

export function storeOwnerSessionTokens(tokens: {
  accessToken: string;
  refreshToken?: string | null;
  expiresAtUtc?: string | null;
  role?: string;
}): void {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return;
  }

  try {
    window.sessionStorage.setItem(OWNER_ADMIN_ACCESS_TOKEN_STORAGE_KEY, tokens.accessToken);
    if (tokens.refreshToken) {
      window.sessionStorage.setItem(OWNER_ADMIN_REFRESH_TOKEN_STORAGE_KEY, tokens.refreshToken);
    }

    const existingRaw = window.sessionStorage.getItem(OWNER_ADMIN_SESSION_STORAGE_KEY);
    const existing = existingRaw ? (JSON.parse(existingRaw) as Record<string, unknown>) : {};
    window.sessionStorage.setItem(
      OWNER_ADMIN_SESSION_STORAGE_KEY,
      JSON.stringify({
        ...existing,
        accessToken: tokens.accessToken,
        refreshToken: tokens.refreshToken ?? existing.refreshToken ?? null,
        expiresAtUtc: tokens.expiresAtUtc ?? existing.expiresAtUtc ?? null,
        role: tokens.role ?? existing.role ?? ownerApiContext.ownerRole
      })
    );
  } catch {
    // Bỏ qua lỗi ghi sessionStorage.
  }
}

export function clearOwnerSessionTokens(): void {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return;
  }

  try {
    window.sessionStorage.removeItem(OWNER_ADMIN_ACCESS_TOKEN_STORAGE_KEY);
    window.sessionStorage.removeItem(OWNER_ADMIN_REFRESH_TOKEN_STORAGE_KEY);
    window.sessionStorage.removeItem(OWNER_ADMIN_SESSION_STORAGE_KEY);
  } catch {
    // Bỏ qua lỗi xóa sessionStorage.
  }
}

export async function refreshOwnerAccessToken(
  baseUrl: string | undefined = import.meta.env.VITE_API_BASE_URL
): Promise<string | null> {
  const refreshToken = readOwnerRefreshToken();
  if (!refreshToken || typeof baseUrl !== "string") {
    return null;
  }

  try {
    const client = createPublicIdentityClient({ baseUrl });
    const refreshed = await client.refreshToken({ refreshToken });
    storeOwnerSessionTokens({
      accessToken: refreshed.accessToken,
      refreshToken: refreshed.refreshToken,
      expiresAtUtc: refreshed.expiresAtUtc,
      role: refreshed.role
    });
    return refreshed.accessToken;
  } catch (error) {
    if (error instanceof HttpError && error.status === 401) {
      clearOwnerSessionTokens();
    }
    return null;
  }
}

export function buildOwnerAuthHeaders(): Record<string, string | undefined> {
  const token = readOwnerAccessToken();
  return token ? { Authorization: `Bearer ${token}` } : {};
}

export function resolveOwnerApiContext(input: OwnerApiContextInput = {}): OwnerApiContext {
  const ownerRole = input.envOwnerRole?.trim() || DEFAULT_OWNER_API_ROLE;

  return {
    ownerRole
  };
}

export const ownerApiContext = resolveOwnerApiContext({
  envOwnerRole: import.meta.env.VITE_OWNER_API_ROLE
});
