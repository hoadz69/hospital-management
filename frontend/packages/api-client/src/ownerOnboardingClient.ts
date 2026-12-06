import type {
  OwnerOnboardingOperation,
  OwnerOnboardingOperationList,
  OwnerOnboardingOperationRequest
} from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createOwnerHttpClient } from "./owner";

export type OwnerOnboardingClientOptions = {
  baseUrl: string;
  ownerRole: string;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

export type OwnerOnboardingClient = {
  requestTemplateApply(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestLogoUpload(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestCustomDomain(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestAdminInvite(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  listOnboardingOperations(tenantId: string): Promise<OwnerOnboardingOperationList>;
};

export function createOwnerOnboardingClient(options: OwnerOnboardingClientOptions): OwnerOnboardingClient {
  const http = createOwnerHttpClient(options);

  return {
    requestTemplateApply(tenantId, request) {
      return http.request<OwnerOnboardingOperation>(`/api/owner/tenants/${tenantId}/onboarding/template-apply-requests`, {
        method: "POST",
        body: request
      });
    },
    requestLogoUpload(tenantId, request) {
      return http.request<OwnerOnboardingOperation>(`/api/owner/tenants/${tenantId}/onboarding/logo-upload-requests`, {
        method: "POST",
        body: request
      });
    },
    requestCustomDomain(tenantId, request) {
      return http.request<OwnerOnboardingOperation>(`/api/owner/tenants/${tenantId}/onboarding/custom-domain-requests`, {
        method: "POST",
        body: request
      });
    },
    requestAdminInvite(tenantId, request) {
      return http.request<OwnerOnboardingOperation>(`/api/owner/tenants/${tenantId}/onboarding/admin-invite-requests`, {
        method: "POST",
        body: request
      });
    },
    listOnboardingOperations(tenantId) {
      return http.request<OwnerOnboardingOperationList>(`/api/owner/tenants/${tenantId}/onboarding/operation-requests`);
    }
  };
}
