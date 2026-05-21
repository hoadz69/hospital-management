import type {
  ClinicAdminLoginRequest,
  ClinicAdminLoginResponse,
  CompletePasswordSetupRequest,
  CompletePasswordSetupResponse
} from "@clinic-saas/shared-types";
import { createPublicHttpClient, type PublicHttpClientOptions } from "./public";

export type {
  ClinicAdminLoginRequest,
  ClinicAdminLoginResponse,
  CompletePasswordSetupRequest,
  CompletePasswordSetupResponse
} from "@clinic-saas/shared-types";

export type PublicIdentityClient = {
  completePasswordSetup(request: CompletePasswordSetupRequest): Promise<CompletePasswordSetupResponse>;
  clinicAdminLogin(request: ClinicAdminLoginRequest): Promise<ClinicAdminLoginResponse>;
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
    }
  };
}
