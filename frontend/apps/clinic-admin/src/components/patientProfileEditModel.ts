import type { Patient } from "@clinic-saas/shared-types";
import { formatDateVn, getVietnameseNameInitials } from "../utils/vietnameseName";

export type PatientProfileEditTab = "Thông tin" | "Bảo hiểm" | "Liên hệ khẩn" | "Tiền sử" | "Dị ứng";

export type PatientInfoDraft = {
  fullName: string;
  phone: string;
  email: string;
  dateOfBirth: string;
  gender: string;
  identityNumber: string;
  address: string;
};

export type PatientInsuranceDraft = {
  provider: string;
  policyCode: string;
  expiresAt: string;
  plan: string;
  verifyStatus: string;
};

export type PatientEmergencyContactDraft = {
  name: string;
  relationship: string;
  phone: string;
};

export type PatientMedicalHistoryDraft = {
  chronic: string;
  surgeries: string;
  family: string;
};

export type PatientAllergyDraft = {
  drug: string;
  food: string;
  environmental: string;
};

export type PatientProfileEditDraft = {
  id: string;
  avatarInitial: string;
  status: string;
  tags: string[];
  info: PatientInfoDraft;
  insurance: PatientInsuranceDraft;
  emergencyContacts: PatientEmergencyContactDraft[];
  history: PatientMedicalHistoryDraft;
  allergies: PatientAllergyDraft;
};

export const patientProfileEditTabs = [
  "Thông tin",
  "Bảo hiểm",
  "Liên hệ khẩn",
  "Tiền sử",
  "Dị ứng"
] as const satisfies readonly PatientProfileEditTab[];

export function buildPatientProfileEditDraft(patient: Patient): PatientProfileEditDraft {
  return {
    id: patient.id,
    avatarInitial: getVietnameseNameInitials(patient.fullName),
    status: patient.status === "active" ? "Đang theo dõi" : "Đã lưu trữ",
    tags: buildProfileTags(patient),
    info: {
      fullName: patient.fullName,
      phone: patient.phone,
      email: patient.email,
      dateOfBirth: formatDateInput(patient.dateOfBirth),
      gender: genderLabel(patient.gender),
      identityNumber: "Chưa cập nhật số CCCD",
      address: patient.address
    },
    insurance: {
      provider: patient.insurance.provider,
      policyCode: patient.insurance.policyCode,
      expiresAt: patient.insurance.expiresAt ? formatDateInput(patient.insurance.expiresAt) : "",
      plan: patient.insurance.plan,
      verifyStatus: patient.insurance.verifyStatus
    },
    emergencyContacts: [
      {
        name: patient.emergencyContact.name || "Chưa có liên hệ khẩn cấp",
        relationship: patient.emergencyContact.relationship || "Chưa cập nhật quan hệ",
        phone: patient.emergencyContact.phone || "Chưa có số điện thoại"
      }
    ],
    history: {
      chronic: patient.medicalBackground.history.chronic,
      surgeries: patient.medicalBackground.history.surgeries,
      family: patient.medicalBackground.history.family
    },
    allergies: {
      drug: patient.medicalBackground.allergies.drug,
      food: patient.medicalBackground.allergies.food,
      environmental: patient.medicalBackground.allergies.environmental
    }
  };
}

function buildProfileTags(patient: Patient): string[] {
  const tags = [`${patient.totalVisits} lần khám`];
  if (patient.totalVisits >= 8) {
    tags.push("Theo dõi dài hạn");
  }
  if (patient.lastVisit) {
    tags.push(`Lần cuối ${formatDateVn(patient.lastVisit, "Chưa khám")}`);
  }
  return tags;
}

function formatDateInput(value: string): string {
  const pureMatch = /^(\d{4}-\d{2}-\d{2})/.exec(value.trim());
  if (pureMatch) {
    return pureMatch[1]!;
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  return date.toISOString().slice(0, 10);
}

function genderLabel(value: Patient["gender"]): string {
  if (value === "male") return "Nam";
  if (value === "female") return "Nữ";
  return "Khác";
}
