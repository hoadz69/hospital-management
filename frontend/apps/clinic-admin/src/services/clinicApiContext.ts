import { createPublicIdentityClient, HttpError } from "@clinic-saas/api-client";
import { mockTenant } from "@clinic-saas/shared-types";

const DEFAULT_CLINIC_ROLE = "clinic.admin";

export const CLINIC_ADMIN_SESSION_STORAGE_KEY = "clinic-saas.public-web.clinic-admin-session";
export const CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY = "clinic-saas.clinic-admin.access_token";
export const CLINIC_ADMIN_REFRESH_TOKEN_STORAGE_KEY = "clinic-saas.clinic-admin.refresh_token";

export type ClinicApiMode = "auto" | "real" | "mock";

export type ClinicApiContextInput = {
  envTenantId?: string;
  envClinicRole?: string;
  envMode?: string;
};

export type ClinicApiContext = {
  tenantId: string;
  clinicRole: string;
  mode: ClinicApiMode;
};

type StoredClinicSession = {
  role?: unknown;
  accessToken?: unknown;
  refreshToken?: unknown;
  expiresAtUtc?: unknown;
  tenantId?: unknown;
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

function isUsableClinicJwt(token: string): boolean {
  const claims = decodeJwtPayload(token);
  if (!claims) {
    return true;
  }

  if (typeof claims.exp === "number" && claims.exp * 1000 <= Date.now()) {
    return false;
  }

  const singleRole = typeof claims.role === "string" ? claims.role.trim() : "";
  if (singleRole === "public.tenant" || singleRole === "patient") {
    return false;
  }

  if (
    Array.isArray(claims.roles) &&
    claims.roles.some((role) => typeof role === "string" && (role.trim() === "public.tenant" || role.trim() === "patient")) &&
    !claims.roles.some(
      (role) => typeof role === "string" && (role.trim() === "clinic.admin" || role.trim() === "owner.super_admin")
    )
  ) {
    return false;
  }

  return true;
}

export function readClinicAccessToken(explicitEnvToken: string | undefined = import.meta.env.VITE_CLINIC_ACCESS_TOKEN): string | null {
  const envToken = explicitEnvToken?.trim() ?? "";
  if (envToken) {
    return isUsableClinicJwt(envToken) ? envToken : null;
  }

  if (typeof window === "undefined" || !window.sessionStorage) {
    return null;
  }

  try {
    const rawSession = window.sessionStorage.getItem(CLINIC_ADMIN_SESSION_STORAGE_KEY);
    if (rawSession) {
      const parsed = JSON.parse(rawSession) as StoredClinicSession;
      const role = typeof parsed.role === "string" ? parsed.role.trim() : "";
      const accessToken = typeof parsed.accessToken === "string" ? parsed.accessToken.trim() : "";
      const expiresAtUtc = typeof parsed.expiresAtUtc === "string" ? Date.parse(parsed.expiresAtUtc) : NaN;
      const notExpired = Number.isNaN(expiresAtUtc) || expiresAtUtc > Date.now();

      if (
        accessToken &&
        (role === "clinic.admin" || role === "owner.super_admin") &&
        notExpired &&
        isUsableClinicJwt(accessToken)
      ) {
        return accessToken;
      }
    }
  } catch {
    // Bỏ qua sessionStorage không hợp lệ để giữ fallback dev an toàn.
  }

  try {
    const rawToken = window.sessionStorage.getItem(CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY)?.trim() ?? "";
    if (rawToken && isUsableClinicJwt(rawToken)) {
      return rawToken;
    }
  } catch {
    // Bỏ qua lỗi đọc sessionStorage.
  }

  return null;
}

export function readClinicRefreshToken(): string | null {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return null;
  }

  try {
    const rawSession = window.sessionStorage.getItem(CLINIC_ADMIN_SESSION_STORAGE_KEY);
    if (rawSession) {
      const parsed = JSON.parse(rawSession) as StoredClinicSession;
      const refreshToken = typeof parsed.refreshToken === "string" ? parsed.refreshToken.trim() : "";
      if (refreshToken) {
        return refreshToken;
      }
    }
  } catch {
    // Bỏ qua lỗi đọc sessionStorage.
  }

  try {
    const rawToken = window.sessionStorage.getItem(CLINIC_ADMIN_REFRESH_TOKEN_STORAGE_KEY)?.trim() ?? "";
    return rawToken || null;
  } catch {
    return null;
  }
}

export function storeClinicSessionTokens(tokens: {
  accessToken: string;
  refreshToken?: string | null;
  expiresAtUtc?: string | null;
  role?: string;
  tenantId?: string;
}): void {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return;
  }

  try {
    window.sessionStorage.setItem(CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY, tokens.accessToken);
    if (tokens.refreshToken) {
      window.sessionStorage.setItem(CLINIC_ADMIN_REFRESH_TOKEN_STORAGE_KEY, tokens.refreshToken);
    }

    const existingRaw = window.sessionStorage.getItem(CLINIC_ADMIN_SESSION_STORAGE_KEY);
    const existing = existingRaw ? (JSON.parse(existingRaw) as Record<string, unknown>) : {};
    window.sessionStorage.setItem(
      CLINIC_ADMIN_SESSION_STORAGE_KEY,
      JSON.stringify({
        ...existing,
        accessToken: tokens.accessToken,
        refreshToken: tokens.refreshToken ?? existing.refreshToken ?? null,
        expiresAtUtc: tokens.expiresAtUtc ?? existing.expiresAtUtc ?? null,
        role: tokens.role ?? existing.role ?? DEFAULT_CLINIC_ROLE,
        tenantId: tokens.tenantId ?? existing.tenantId ?? clinicApiContext.tenantId
      })
    );
  } catch {
    // Bỏ qua lỗi ghi sessionStorage ở môi trường bị khóa storage.
  }
}

export function clearClinicSessionTokens(): void {
  if (typeof window === "undefined" || !window.sessionStorage) {
    return;
  }

  try {
    window.sessionStorage.removeItem(CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY);
    window.sessionStorage.removeItem(CLINIC_ADMIN_REFRESH_TOKEN_STORAGE_KEY);
    window.sessionStorage.removeItem(CLINIC_ADMIN_SESSION_STORAGE_KEY);
  } catch {
    // Bỏ qua lỗi xóa sessionStorage.
  }
}

export async function refreshClinicAccessToken(
  baseUrl: string | undefined = import.meta.env.VITE_API_BASE_URL
): Promise<string | null> {
  const refreshToken = readClinicRefreshToken();
  if (!refreshToken || typeof baseUrl !== "string") {
    return null;
  }

  try {
    const client = createPublicIdentityClient({ baseUrl });
    const refreshed = await client.refreshToken({ refreshToken });
    storeClinicSessionTokens({
      accessToken: refreshed.accessToken,
      refreshToken: refreshed.refreshToken,
      expiresAtUtc: refreshed.expiresAtUtc,
      role: refreshed.role,
      tenantId: refreshed.tenantId
    });
    return refreshed.accessToken;
  } catch (error) {
    if (error instanceof HttpError && error.status === 401) {
      clearClinicSessionTokens();
    }
    return null;
  }
}

export function buildClinicAuthHeaders(clinicRole: string | undefined = clinicApiContext.clinicRole): Record<string, string | undefined> {
  const token = readClinicAccessToken();
  return {
    "X-Clinic-Role": clinicRole,
    ...(token ? { Authorization: `Bearer ${token}` } : {})
  };
}

function resolveMode(value: string | undefined): ClinicApiMode {
  if (value === "real" || value === "mock" || value === "auto") {
    return value;
  }

  return "auto";
}

export function resolveClinicApiContext(input: ClinicApiContextInput = {}): ClinicApiContext {
  const mode = resolveMode(input.envMode);
  const tenantId = input.envTenantId?.trim() || (mode === "mock" ? mockTenant.id : "");

  return {
    tenantId,
    clinicRole: input.envClinicRole?.trim() || DEFAULT_CLINIC_ROLE,
    mode
  };
}

export const clinicApiContext = resolveClinicApiContext({
  envTenantId: import.meta.env.VITE_CLINIC_TENANT_ID,
  envClinicRole: import.meta.env.VITE_CLINIC_API_ROLE,
  envMode: import.meta.env.VITE_WEBSITE_CMS_API_MODE
});
