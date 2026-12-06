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

export type PublicIdentityClient = {
  completePasswordSetup(request: CompletePasswordSetupRequest): Promise<CompletePasswordSetupResponse>;
  clinicAdminLogin(request: ClinicAdminLoginRequest): Promise<ClinicAdminLoginResponse>;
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
      return http.request<ClinicAdminLoginResponse>("/api/identity/clinic-admin/login", {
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
