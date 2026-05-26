export type PatientGender = "male" | "female" | "other";

export type PatientStatus = "active" | "inactive";

export type MedicalNote = {
  id: string;
  date: string;
  staffName: string;
  content: string;
};

export type PatientLabResultStatus = "normal" | "abnormal" | "pending";

export type PatientLabResultValue = {
  label: string;
  value: string;
  reference: string;
};

export type PatientLabResult = {
  id: string;
  tenantId: string;
  patientId: string;
  name: string;
  resultDate: string;
  orderingDoctor: string;
  status: PatientLabResultStatus;
  unread: boolean;
  values: PatientLabResultValue[];
  notes: string;
  releasedAtUtc: string | null;
};

export type PatientLabResultListResponse = {
  items: PatientLabResult[];
  total: number;
};

export type PatientMessageSender = "patient" | "doctor";

export type PatientMessageItem = {
  id: string;
  sender: PatientMessageSender;
  body: string;
  sentAtUtc: string;
  attachmentName: string | null;
};

export type PatientMessageThread = {
  id: string;
  tenantId: string;
  patientId: string;
  doctorName: string;
  specialty: string;
  lastMessage: string;
  lastMessageAtUtc: string;
  unreadCount: number;
  messages: PatientMessageItem[];
};

export type PatientMessageThreadListResponse = {
  items: PatientMessageThread[];
  total: number;
};

export type MarkPatientMessageThreadReadRequest = {
  auditReason: string;
};

export type SendPatientMessageRequest = {
  body: string;
  attachmentName?: string | null;
  auditReason: string;
};

export type RegisterPatientPortalActionRequest = {
  actionType: string;
  surface: string;
  targetId?: string | null;
  targetLabel?: string | null;
  detail?: string | null;
  auditReason: string;
};

export type PatientPortalActionAudit = {
  id: string;
  tenantId: string;
  patientId: string;
  actionType: string;
  surface: string;
  targetId: string;
  targetLabel: string;
  detail: string;
  auditReason: string;
  createdAtUtc: string;
};

export type PatientPortalActionListResponse = {
  items: PatientPortalActionAudit[];
  total: number;
};

export type RegisterPatientProfileAccessRequest = {
  section: string;
  detail?: string | null;
  auditReason: string;
};

export type PatientProfileAccessAudit = {
  id: string;
  tenantId: string;
  patientId: string;
  section: string;
  detail: string;
  auditReason: string;
  createdAtUtc: string;
};

export type PatientProfileAccessAuditListResponse = {
  items: PatientProfileAccessAudit[];
  total: number;
};

export type Patient = {
  id: string;
  tenantId: string;
  fullName: string;
  gender: PatientGender;
  dateOfBirth: string;
  phone: string;
  email: string;
  address: string;
  status: PatientStatus;
  insurance: PatientInsurance;
  emergencyContact: PatientEmergencyContact;
  medicalBackground: PatientMedicalBackground;
  medicalNotes: MedicalNote[];
  lastVisit: string | null;
  totalVisits: number;
  createdAt: string;
  updatedAt: string;
};

export type PatientListResponse = {
  items: Patient[];
  total: number;
};

export type PatientListQuery = {
  query?: string;
  status?: PatientStatus | "all";
  lastVisit?: "all" | "recent" | "stale" | "none";
};

export type CreatePatientRequest = {
  fullName: string;
  gender: PatientGender;
  dateOfBirth: string;
  phone: string;
  email: string;
  address: string;
};

export type UpdatePatientRequest = CreatePatientRequest & {
  status: PatientStatus;
};

export type PatientInsurance = {
  provider: string;
  policyCode: string;
  expiresAt: string | null;
  plan: string;
  verifyStatus: string;
};

export type PatientSensitiveWriteAudit = {
  auditReason: string;
};

export type UpdatePatientInsuranceRequest = PatientInsurance & PatientSensitiveWriteAudit;

export type PatientEmergencyContact = {
  name: string;
  relationship: string;
  phone: string;
};

export type UpdatePatientEmergencyContactRequest = PatientEmergencyContact & PatientSensitiveWriteAudit;

export type PatientMedicalHistory = {
  chronic: string;
  surgeries: string;
  family: string;
};

export type PatientAllergyProfile = {
  drug: string;
  food: string;
  environmental: string;
};

export type PatientMedicalBackground = {
  history: PatientMedicalHistory;
  allergies: PatientAllergyProfile;
};

export type UpdatePatientMedicalBackgroundRequest = PatientMedicalBackground & PatientSensitiveWriteAudit;
