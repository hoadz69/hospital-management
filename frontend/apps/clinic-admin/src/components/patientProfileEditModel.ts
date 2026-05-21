import type { Patient } from "@clinic-saas/shared-types";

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
  const chronicNote = patient.medicalNotes.find((note) => /man tinh|chronic|tăng huyết áp|đái tháo đường/i.test(note.content));
  const allergyNote = patient.medicalNotes.find((note) => /di ung|dị ứng|allerg/i.test(note.content));

  return {
    id: patient.id,
    avatarInitial: patient.fullName.charAt(0),
    status: patient.status === "active" ? "Active" : "Archived",
    tags: buildProfileTags(patient),
    info: {
      fullName: patient.fullName,
      phone: patient.phone,
      email: patient.email,
      dateOfBirth: formatDateInput(patient.dateOfBirth),
      gender: genderLabel(patient.gender),
      identityNumber: "CCCD chờ customer-service encrypted field",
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
        name: patient.emergencyContact.name || "Chưa có liên hệ khẩn",
        relationship: patient.emergencyContact.relationship || "Chờ Customer emergency contact API",
        phone: patient.emergencyContact.phone || "Chưa có số điện thoại"
      }
    ],
    history: {
      chronic: chronicNote?.content ?? "Chưa có dữ liệu bệnh mạn tính từ customer-service.",
      surgeries: "Chưa có dữ liệu phẫu thuật từ customer-service.",
      family: "Chưa có dữ liệu tiền sử gia đình từ customer-service."
    },
    allergies: {
      drug: allergyNote?.content ?? "Penicillin - cần xác minh trước khi kê toa",
      food: "Hải sản - bệnh nhân tự khai",
      environmental: "Bụi mịn, phấn hoa theo mùa"
    }
  };
}

function buildProfileTags(patient: Patient): string[] {
  const tags = [`${patient.totalVisits} lần khám`];
  if (patient.totalVisits >= 8) {
    tags.push("Theo dõi dài hạn");
  }
  if (patient.lastVisit) {
    tags.push(`Lần cuối ${formatDisplayDate(patient.lastVisit)}`);
  }
  return tags;
}

function formatDateInput(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  return date.toISOString().slice(0, 10);
}

function formatDisplayDate(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat("vi-VN").format(date);
}

function genderLabel(value: Patient["gender"]): string {
  if (value === "male") return "Nam";
  if (value === "female") return "Nữ";
  return "Khác";
}
