import { createOwnerOnboardingClient, type OwnerOnboardingClient as RealOwnerOnboardingClient } from "@clinic-saas/api-client";
import type {
  OwnerOnboardingOperation,
  OwnerOnboardingOperationList,
  OwnerOnboardingOperationRequest
} from "@clinic-saas/shared-types";
import { buildOwnerAuthHeaders, ownerApiContext, refreshOwnerAccessToken } from "./ownerApiContext";

export type OwnerOnboardingClient = {
  requestTemplateApply(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestLogoUpload(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestCustomDomain(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  requestAdminInvite(tenantId: string, request: OwnerOnboardingOperationRequest): Promise<OwnerOnboardingOperation>;
  listOnboardingOperations(tenantId: string): Promise<OwnerOnboardingOperationList>;
};

function createAppOwnerOnboardingClient(options: {
  baseUrl?: string;
  ownerRole: string;
}): OwnerOnboardingClient {
  if (options.baseUrl === undefined) {
    return {
      async requestTemplateApply() {
        throw new Error("Owner onboarding API baseUrl is required before creating onboarding operations.");
      },
      async requestLogoUpload() {
        throw new Error("Owner onboarding API baseUrl is required before creating onboarding operations.");
      },
      async requestCustomDomain() {
        throw new Error("Owner onboarding API baseUrl is required before creating onboarding operations.");
      },
      async requestAdminInvite() {
        throw new Error("Owner onboarding API baseUrl is required before creating onboarding operations.");
      },
      async listOnboardingOperations() {
        throw new Error("Owner onboarding API baseUrl is required before listing onboarding operations.");
      }
    };
  }

  const realClient: RealOwnerOnboardingClient = createOwnerOnboardingClient({
    baseUrl: options.baseUrl,
    ownerRole: options.ownerRole,
    headers: () => buildOwnerAuthHeaders(),
    refreshAccessToken: () => refreshOwnerAccessToken(options.baseUrl)
  });

  return {
    requestTemplateApply(tenantId, request) {
      return realClient.requestTemplateApply(tenantId, request);
    },
    requestLogoUpload(tenantId, request) {
      return realClient.requestLogoUpload(tenantId, request);
    },
    requestCustomDomain(tenantId, request) {
      return realClient.requestCustomDomain(tenantId, request);
    },
    requestAdminInvite(tenantId, request) {
      return realClient.requestAdminInvite(tenantId, request);
    },
    listOnboardingOperations(tenantId) {
      return realClient.listOnboardingOperations(tenantId);
    }
  };
}

export const ownerOnboardingClient = createAppOwnerOnboardingClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  ownerRole: ownerApiContext.ownerRole
});
