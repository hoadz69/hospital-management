import type { ClinicAdminLoginResponse } from "@clinic-saas/api-client";

export const clinicAdminSessionStorageKey = "clinic-saas.public-web.clinic-admin-session";

export type ClinicAdminSession = {
  tenantId: string;
  userId: string;
  email: string;
  role: string;
  authMode: "jwt-internal";
  accessToken: string;
  tokenType: "Bearer";
  expiresAtUtc: string;
  claimsMode: "jwt-claims";
  storedAtUtc: string;
};

export function storeClinicAdminSession(response: ClinicAdminLoginResponse): ClinicAdminSession | null {
  if (!hasJwtSession(response)) {
    clearClinicAdminSession();
    return null;
  }

  const session: ClinicAdminSession = {
    tenantId: response.tenantId,
    userId: response.userId,
    email: response.email,
    role: response.role,
    authMode: "jwt-internal",
    accessToken: response.accessToken,
    tokenType: "Bearer",
    expiresAtUtc: response.expiresAtUtc,
    claimsMode: "jwt-claims",
    storedAtUtc: new Date().toISOString()
  };

  getSessionStorage()?.setItem(clinicAdminSessionStorageKey, JSON.stringify(session));
  return session;
}

export function readClinicAdminSession(): ClinicAdminSession | null {
  const raw = getSessionStorage()?.getItem(clinicAdminSessionStorageKey);
  if (!raw) {
    return null;
  }

  try {
    const session = JSON.parse(raw) as Partial<ClinicAdminSession>;
    if (!isStoredSession(session)) {
      clearClinicAdminSession();
      return null;
    }

    return session;
  } catch {
    clearClinicAdminSession();
    return null;
  }
}

export function clearClinicAdminSession(): void {
  getSessionStorage()?.removeItem(clinicAdminSessionStorageKey);
}

export function logoutClinicAdminSession(): void {
  clearClinicAdminSession();
}

function hasJwtSession(response: ClinicAdminLoginResponse): response is ClinicAdminLoginResponse & {
  accessToken: string;
  tokenType: "Bearer";
  expiresAtUtc: string;
  claimsMode: "jwt-claims";
  authMode: "jwt-internal";
} {
  return response.authMode === "jwt-internal"
    && response.claimsMode === "jwt-claims"
    && response.tokenType === "Bearer"
    && typeof response.accessToken === "string"
    && response.accessToken.length > 0
    && typeof response.expiresAtUtc === "string"
    && !Number.isNaN(Date.parse(response.expiresAtUtc))
    && Date.parse(response.expiresAtUtc) > Date.now();
}

function isStoredSession(session: Partial<ClinicAdminSession>): session is ClinicAdminSession {
  return session.authMode === "jwt-internal"
    && session.claimsMode === "jwt-claims"
    && session.tokenType === "Bearer"
    && typeof session.accessToken === "string"
    && session.accessToken.length > 0
    && typeof session.expiresAtUtc === "string"
    && !Number.isNaN(Date.parse(session.expiresAtUtc))
    && Date.parse(session.expiresAtUtc) > Date.now()
    && typeof session.tenantId === "string"
    && session.tenantId.length > 0
    && typeof session.userId === "string"
    && session.userId.length > 0
    && typeof session.email === "string"
    && session.email.length > 0
    && session.role === "clinic.admin";
}

function getSessionStorage(): Storage | null {
  return typeof window === "undefined" ? null : window.sessionStorage;
}
