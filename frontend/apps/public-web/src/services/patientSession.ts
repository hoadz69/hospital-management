import type { PatientLoginResponse, PatientVerifyOtpResponse } from "@clinic-saas/shared-types";

export const patientSessionStorageKey = "clinic-saas.public-web.patient-session";

export type PatientSession = {
  tenantId: string;
  accountId: string;
  patientId: string;
  fullName: string;
  email: string;
  role: "patient";
  authMode: string;
  accessToken: string;
  tokenType: "Bearer";
  expiresAtUtc: string;
  claimsMode: string;
  storedAtUtc: string;
};

export function storePatientSession(
  response: PatientLoginResponse | PatientVerifyOtpResponse
): PatientSession | null {
  if (!hasValidPatientJwt(response)) {
    return null;
  }

  const session: PatientSession = {
    tenantId: response.tenantId,
    accountId: response.accountId,
    patientId: response.patientId,
    fullName: response.fullName || response.email,
    email: response.email,
    role: "patient",
    authMode: response.authMode || "jwt-internal",
    accessToken: response.accessToken,
    tokenType: "Bearer",
    expiresAtUtc: response.expiresAtUtc,
    claimsMode: response.claimsMode || "jwt-claims",
    storedAtUtc: new Date().toISOString()
  };

  getSessionStorage()?.setItem(patientSessionStorageKey, JSON.stringify(session));
  return session;
}

export function readPatientSession(): PatientSession | null {
  const raw = getSessionStorage()?.getItem(patientSessionStorageKey);
  if (!raw) {
    return null;
  }

  try {
    const parsed = JSON.parse(raw) as Partial<PatientSession>;
    if (!isStoredPatientSession(parsed)) {
      clearPatientSession();
      return null;
    }

    return parsed;
  } catch {
    clearPatientSession();
    return null;
  }
}

export function clearPatientSession(): void {
  getSessionStorage()?.removeItem(patientSessionStorageKey);
}

export function logoutPatientSession(): void {
  clearPatientSession();
}

function hasValidPatientJwt(
  response: PatientLoginResponse | PatientVerifyOtpResponse
): response is (PatientLoginResponse | PatientVerifyOtpResponse) & {
  accessToken: string;
  tokenType: "Bearer";
  expiresAtUtc: string;
  accountId: string;
  patientId: string;
  fullName: string;
  role: "patient";
} {
  return (
    response.role === "patient" &&
    response.tokenType === "Bearer" &&
    typeof response.accessToken === "string" &&
    response.accessToken.trim().length > 0 &&
    typeof response.expiresAtUtc === "string" &&
    !Number.isNaN(Date.parse(response.expiresAtUtc)) &&
    Date.parse(response.expiresAtUtc) > Date.now() &&
    typeof response.tenantId === "string" &&
    response.tenantId.trim().length > 0 &&
    typeof response.patientId === "string" &&
    response.patientId.trim().length > 0 &&
    typeof response.accountId === "string" &&
    response.accountId.trim().length > 0 &&
    typeof response.email === "string" &&
    response.email.trim().length > 0
  );
}

function isStoredPatientSession(session: Partial<PatientSession>): session is PatientSession {
  return (
    session.role === "patient" &&
    session.tokenType === "Bearer" &&
    typeof session.accessToken === "string" &&
    session.accessToken.trim().length > 0 &&
    typeof session.expiresAtUtc === "string" &&
    !Number.isNaN(Date.parse(session.expiresAtUtc)) &&
    Date.parse(session.expiresAtUtc) > Date.now() &&
    typeof session.tenantId === "string" &&
    session.tenantId.trim().length > 0 &&
    typeof session.patientId === "string" &&
    session.patientId.trim().length > 0 &&
    typeof session.accountId === "string" &&
    session.accountId.trim().length > 0 &&
    typeof session.email === "string" &&
    session.email.trim().length > 0
  );
}

function getSessionStorage(): Storage | null {
  return typeof window === "undefined" ? null : window.sessionStorage;
}
