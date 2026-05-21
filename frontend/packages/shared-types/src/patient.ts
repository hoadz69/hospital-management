export type PatientGender = "male" | "female" | "other";

export type PatientStatus = "active" | "inactive";

export type MedicalNote = {
  id: string;
  date: string;
  staffName: string;
  content: string;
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
