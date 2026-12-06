import type {
  ClinicAdminLoginRequest,
  ClinicAdminLoginResponse,
  CompletePasswordSetupRequest,
  CompletePasswordSetupResponse,
  PatientForgotPasswordRequest,
  PatientForgotPasswordResponse,
  PatientLoginRequest,
  PatientLoginResponse,
  PatientRegisterRequest,
  PatientRegisterResponse,
  PatientVerifyOtpRequest,
  PatientVerifyOtpResponse,
  PublicTenantStatusResponse
} from "@clinic-saas/shared-types";
import { createPublicHttpClient, type PublicHttpClientOptions } from "./public";

export type {
  ClinicAdminLoginRequest,
  ClinicAdminLoginResponse,
  CompletePasswordSetupRequest,
  CompletePasswordSetupResponse,
  PatientForgotPasswordRequest,
  PatientForgotPasswordResponse,
  PatientLoginRequest,
  PatientLoginResponse,
  PatientOtpPurpose,
  PatientRegisterRequest,
  PatientRegisterResponse,
  PatientVerifyOtpRequest,
  PatientVerifyOtpResponse,
  PublicTenantStatusResponse
} from "@clinic-saas/shared-types";

export type RefreshTokenRequest = {
  refreshToken: string;
};

export type RefreshTokenResponse = {
  accessToken: string;
  refreshToken: string;
  tokenType: string;
  expiresAtUtc: string;
  refreshTokenExpiresAtUtc: string;
  tenantId: string;
  subjectId: string;
  subjectType: string;
  role: string;
  email?: string | null;
  patientId?: string | null;
};

export type ClinicAdminLoginResponseWithRefresh = ClinicAdminLoginResponse & {
  refreshToken?: string | null;
};

export type PublicIdentityClient = {
  completePasswordSetup(request: CompletePasswordSetupRequest): Promise<CompletePasswordSetupResponse>;
  clinicAdminLogin(request: ClinicAdminLoginRequest): Promise<ClinicAdminLoginResponseWithRefresh>;
  refreshToken(request: RefreshTokenRequest): Promise<RefreshTokenResponse>;
  patientRegister(tenantId: string, request: PatientRegisterRequest): Promise<PatientRegisterResponse>;
  patientLogin(tenantId: string, request: PatientLoginRequest): Promise<PatientLoginResponse>;
  patientForgotPassword(tenantId: string, request: PatientForgotPasswordRequest): Promise<PatientForgotPasswordResponse>;
  patientVerifyOtp(tenantId: string, request: PatientVerifyOtpRequest): Promise<PatientVerifyOtpResponse>;
  getPublicTenantStatus(tenantId: string): Promise<PublicTenantStatusResponse>;
};

export function createPublicIdentityClient(options: PublicHttpClientOptions): PublicIdentityClient {
  const http = createPublicHttpClient(options);

  return {
    completePasswordSetup(request) {
      return http.request<CompletePasswordSetupResponse>("/api/identity/password-setup/complete", {
        method: "POST",
        body: request
      });
    },
    clinicAdminLogin(request) {
      return http.request<ClinicAdminLoginResponseWithRefresh>("/api/identity/clinic-admin/login", {
        method: "POST",
        body: request
      });
    },
    refreshToken(request) {
      return http.request<RefreshTokenResponse>("/api/identity/token/refresh", {
        method: "POST",
        body: request
      });
    },
    patientRegister(tenantId, request) {
      return http.request<PatientRegisterResponse>(`/api/public/tenants/${encodeURIComponent(tenantId)}/auth/register`, {
        method: "POST",
        body: request
      });
    },
    patientLogin(tenantId, request) {
      return http.request<PatientLoginResponse>(`/api/public/tenants/${encodeURIComponent(tenantId)}/auth/login`, {
        method: "POST",
        body: request
      });
    },
    patientForgotPassword(tenantId, request) {
      return http.request<PatientForgotPasswordResponse>(
        `/api/public/tenants/${encodeURIComponent(tenantId)}/auth/forgot-password`,
        {
          method: "POST",
          body: request
        }
      );
    },
    patientVerifyOtp(tenantId, request) {
      return http.request<PatientVerifyOtpResponse>(
        `/api/public/tenants/${encodeURIComponent(tenantId)}/auth/verify-otp`,
        {
          method: "POST",
          body: request
        }
      );
    },
    getPublicTenantStatus(tenantId) {
      return http.request<PublicTenantStatusResponse>(`/api/public/tenants/${encodeURIComponent(tenantId)}/status`);
    }
  };
}
