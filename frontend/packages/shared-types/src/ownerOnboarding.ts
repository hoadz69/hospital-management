export type OwnerOnboardingOperationType = "template-apply" | "logo-upload" | "custom-domain" | "admin-invite";

export type OwnerOnboardingOperationRequest = {
  templateId?: string;
  logoFileName?: string;
  customDomainName?: string;
  inviteEmail?: string;
  reason: string;
  requestedBy: string;
};

export type OwnerOnboardingOperation = {
  operationId: string;
  tenantId: string;
  operationType: OwnerOnboardingOperationType;
  status: "queued" | "processing" | "completed" | "failed" | "cancelled" | string;
  templateId?: string;
  logoFileName?: string;
  customDomainName?: string;
  inviteEmail?: string;
  requestedBy: string;
  reason: string;
  createdAtUtc: string;
};

export type OwnerOnboardingOperationList = {
  tenantId: string;
  items: OwnerOnboardingOperation[];
};
