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
