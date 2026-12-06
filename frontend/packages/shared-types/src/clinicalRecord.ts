export type ClinicalRecordStatus = "draft" | "in_review" | "signed" | "amended";

export type ClinicalPrescriptionStatus = "draft" | "active" | "dispensed" | "cancelled";

export type ClinicalPrescriptionItem = {
  medicationName: string;
  dosage: string;
  frequency: string;
  durationDays: number;
  instructions: string;
};

export type ClinicalPrescription = {
  id: string;
  tenantId: string;
  clinicalRecordId: string;
  patientId: string;
  prescribedBy: string;
  diagnosis: string;
  items: ClinicalPrescriptionItem[];
  notes: string;
  status: ClinicalPrescriptionStatus;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type CreateClinicalPrescriptionRequest = {
  prescribedBy: string;
  diagnosis: string;
  items: ClinicalPrescriptionItem[];
  notes?: string | null;
  status?: ClinicalPrescriptionStatus | null;
  auditReason?: string | null;
};

export type ClinicalRecordAttachment = {
  id: string;
  tenantId: string;
  clinicalRecordId: string;
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  storageKey: string;
  category: string;
  uploadedBy: string;
  createdAtUtc: string;
};

export type CreateClinicalRecordAttachmentRequest = {
  fileName: string;
  contentType: string;
  fileSizeBytes: number;
  storageKey: string;
  category?: string | null;
  uploadedBy: string;
  auditReason?: string | null;
};

export type ClinicalRecordSummary = {
  id: string;
  tenantId: string;
  patientId: string;
  patientName: string;
  visitCode: string;
  visitSummary: string;
  doctorName: string;
  visitDate: string;
  status: ClinicalRecordStatus;
  assessmentText: string;
  planText: string;
  subjectiveText: string;
  objectiveText: string;
  signedBy: string | null;
  signedAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
};

export type ClinicalRecordListResponse = {
  items: ClinicalRecordSummary[];
  total: number;
  source: string;
};

export type ClinicalRecordDetail = ClinicalRecordSummary & {
  prescriptions: ClinicalPrescription[];
  attachments: ClinicalRecordAttachment[];
  source: string;
};

export type ClinicalRecordListQuery = {
  patientId?: string;
  limit?: number;
};

export type CreateClinicalRecordRequest = {
  patientId: string;
  visitCode?: string | null;
  visitSummary: string;
  doctorName: string;
  visitDate?: string | null;
  status?: ClinicalRecordStatus | null;
  assessmentText?: string | null;
  planText?: string | null;
  subjectiveText?: string | null;
  objectiveText?: string | null;
  auditReason?: string | null;
};

export type UpdateClinicalRecordRequest = {
  visitSummary: string;
  doctorName: string;
  visitDate?: string | null;
  assessmentText: string;
  planText: string;
  subjectiveText: string;
  objectiveText: string;
  isAmendment: boolean;
  auditReason?: string | null;
};

export type SignClinicalRecordRequest = {
  signedBy?: string | null;
  auditReason: string;
};
