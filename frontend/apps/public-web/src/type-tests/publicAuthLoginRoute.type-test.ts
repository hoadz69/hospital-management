import { authLoginRoutePath } from "../router";
import {
  clinicAdminSessionStorageKey,
  clearClinicAdminSession,
  readClinicAdminSession,
  storeClinicAdminSession,
  type ClinicAdminSession
} from "../services/clinicAdminSession";
import {
  publicAuthLoginFormFields,
  publicAuthLoginTrustMetrics,
  publicAuthRoleRedirectNote
} from "../components/publicAuthLoginModel";
import { publicIdentityClient } from "../services/publicIdentityClient";
import type {
  ClinicAdminLoginRequest,
  ClinicAdminLoginResponse,
  PublicIdentityClient
} from "@clinic-saas/api-client";

authLoginRoutePath satisfies "/auth/login";

publicAuthLoginFormFields satisfies ReadonlyArray<{
  id: string;
  label: string;
  type: "email" | "password";
  autocomplete: string;
}>;

publicAuthLoginTrustMetrics satisfies ReadonlyArray<{ label: string; value: string }>;
publicAuthRoleRedirectNote satisfies string;
publicIdentityClient satisfies PublicIdentityClient;
clinicAdminSessionStorageKey satisfies "clinic-saas.public-web.clinic-admin-session";

const loginRequest: ClinicAdminLoginRequest = {
  tenantId: "11111111-1111-4111-8111-111111111111",
  email: "admin@clinic.local",
  password: "StrongPassword!2026"
};

async function assertClinicAdminLoginContract() {
  const response = await publicIdentityClient.clinicAdminLogin(loginRequest);
  response satisfies ClinicAdminLoginResponse;
  response.authMode satisfies "placeholder-rbac" | "jwt-internal" | string;
  response.accessToken satisfies string | null;
  response.tokenType satisfies "Bearer" | string | null;
  response.expiresAtUtc satisfies string | null;
  response.claimsMode satisfies "none" | "jwt-claims" | string;

  const session = storeClinicAdminSession(response);
  session satisfies ClinicAdminSession | null;
  readClinicAdminSession() satisfies ClinicAdminSession | null;
  clearClinicAdminSession() satisfies void;
}

void assertClinicAdminLoginContract;
