import type { Patient, PatientStatus } from "@clinic-saas/shared-types";
import {
  calculateAgeVn,
  formatAllergyItems,
  formatDateVn,
  getBirthYearVn,
  getVietnameseNameInitials,
  hasPatientAllergies,
  normalizeVietnameseText
} from "../utils/vietnameseName";

export type PatientTagTone = "vip" | "active" | "insurance" | "pediatric" | "chronic" | "senior";

export type PatientTag = {
  label: string;
  tone: PatientTagTone;
};

export type PatientLastVisitFilter = "all" | "recent" | "stale" | "none";

export type PatientDirectoryFilter = {
  query: string;
  status: PatientStatus | "all";
  lastVisit: PatientLastVisitFilter;
  tag: PatientTagTone | "all";
};

export type PatientDirectoryRow = {
  id: string;
  name: string;
  initials: string;
  birthYear: string;
  age: number;
  genderLabel: string;
  phone: string;
  email: string;
  lastVisit: string;
  totalVisits: number;
  hasAllergy: boolean;
  allergyCount: number;
  tag: PatientTag;
};

export type PatientProfileTab = "Info" | "History" | "Files" | "Notes" | "Communication log";

export type PatientTimelineItem = {
  date: string;
  status: "Done" | "Pending";
  title: string;
  summary: string;
};

export type PatientDetail = {
  title: string;
  initials: string;
  summary: string;
  tags: PatientTag[];
  tabs: PatientProfileTab[];
  timeline: PatientTimelineItem[];
  piiRows: { label: string; value: string }[];
};

export const patientProfileTabs: PatientProfileTab[] = ["History", "Info", "Files", "Notes", "Communication log"];

export const patientProfileTabLabels: Record<PatientProfileTab, string> = {
  Info: "Thông tin",
  History: "Lịch sử khám",
  Files: "Tài liệu",
  Notes: "Ghi chú",
  "Communication log": "Nhật ký liên hệ"
};

export const patientLastVisitOptions: { value: PatientLastVisitFilter; label: string }[] = [
  { value: "all", label: "Lần khám: Tất cả" },
  { value: "recent", label: "Gần đây (30 ngày)" },
  { value: "stale", label: "Quá 30 ngày" },
  { value: "none", label: "Chưa khám" }
];

export const patientTagOptions: { value: PatientTagTone | "all"; label: string }[] = [
  { value: "all", label: "Phân loại: Tất cả" },
  { value: "vip", label: "Khách VIP" },
  { value: "insurance", label: "Bảo hiểm" },
  { value: "chronic", label: "Bệnh mạn tính" },
  { value: "senior", label: "Cao tuổi" },
  { value: "active", label: "Đang theo dõi" }
];

export function maskPatientPhone(phone: string): string {
  const compact = phone.replace(/\s+/g, "");
  if (compact.length < 7) {
    return phone || "Chưa cập nhật";
  }

  return `${compact.slice(0, 4)} *** ${compact.slice(-3)}`;
}

export function getPatientTag(patient: Patient): PatientTag {
  const text = normalizeVietnameseText(
    `${patient.fullName} ${patient.address} ${patient.insurance?.provider ?? ""} ${patient.medicalNotes.map((note) => note.content).join(" ")}`
  );
  if (patient.totalVisits >= 12) {
    return { label: "Khách VIP", tone: "vip" };
  }
  if (
    Boolean(patient.insurance?.policyCode?.trim()) ||
    text.includes("bao hiem") ||
    text.includes("bhyt") ||
    text.includes("insurance")
  ) {
    return { label: "Bảo hiểm", tone: "insurance" };
  }
  if (text.includes("nhi") || text.includes("pediatric")) {
    return { label: "Nhi khoa", tone: "pediatric" };
  }
  if (
    text.includes("man tinh") ||
    text.includes("chronic") ||
    Boolean(patient.medicalBackground?.history?.chronic?.trim()) ||
    patient.totalVisits >= 8
  ) {
    return { label: "Bệnh mạn tính", tone: "chronic" };
  }
  if ((calculateAgeVn(patient.dateOfBirth) ?? 0) >= 60) {
    return { label: "Cao tuổi", tone: "senior" };
  }

  return { label: patient.status === "active" ? "Đang theo dõi" : "Lưu trữ", tone: "active" };
}

export function toPatientDirectoryRows(patients: Patient[]): PatientDirectoryRow[] {
  return patients.map((patient) => {
    const birthYear = getBirthYearVn(patient.dateOfBirth);
    const age = calculateAgeVn(patient.dateOfBirth) ?? 0;
    const allergyItems = formatAllergyItems(patient);
    return {
      id: patient.id,
      name: patient.fullName,
      initials: getVietnameseNameInitials(patient.fullName),
      birthYear: birthYear ? String(birthYear) : "—",
      age,
      genderLabel: genderLabel(patient.gender),
      phone: maskPatientPhone(patient.phone),
      email: patient.email || "Chưa cập nhật",
      lastVisit: formatDateVn(patient.lastVisit, "Chưa khám"),
      totalVisits: patient.totalVisits,
      hasAllergy: hasPatientAllergies(patient),
      allergyCount: allergyItems.length,
      tag: getPatientTag(patient)
    };
  });
}

export function filterPatientDirectoryRows(patients: Patient[], filters: PatientDirectoryFilter): Patient[] {
  const query = normalizeVietnameseText(filters.query);
  const rawQuery = filters.query.trim().toLowerCase();

  return patients.filter((patient) => {
    const tag = getPatientTag(patient);
    const queryMatches =
      !query ||
      normalizeVietnameseText(patient.fullName).includes(query) ||
      patient.phone.replace(/\s+/g, "").includes(rawQuery.replace(/\s+/g, "")) ||
      patient.email.toLowerCase().includes(rawQuery) ||
      patient.id.toLowerCase().includes(rawQuery);
    const statusMatches = filters.status === "all" || patient.status === filters.status;
    const tagMatches = filters.tag === "all" || tag.tone === filters.tag;
    const lastVisitMatches = matchesLastVisitFilter(patient.lastVisit, filters.lastVisit);
    return queryMatches && statusMatches && tagMatches && lastVisitMatches;
  });
}

export function buildPatientDetail(patient: Patient): PatientDetail {
  const tag = getPatientTag(patient);
  const birthYear = getBirthYearVn(patient.dateOfBirth);
  const age = calculateAgeVn(patient.dateOfBirth);
  const birthPart = birthYear
    ? `NS ${birthYear}${age !== null ? ` (${age} tuổi)` : ""}`
    : "Chưa rõ năm sinh";

  return {
    title: patient.fullName,
    initials: getVietnameseNameInitials(patient.fullName),
    summary: `${birthPart} · ${genderLabel(patient.gender)} · ${patient.totalVisits} lượt khám`,
    tags: [tag],
    tabs: patientProfileTabs,
    timeline: buildTimeline(patient),
    piiRows: [
      { label: "Số điện thoại", value: maskPatientPhone(patient.phone) },
      { label: "Email", value: patient.email || "Chưa cập nhật" },
      { label: "Ngày sinh", value: formatDateVn(patient.dateOfBirth, "Chưa cập nhật") },
      { label: "Lần khám gần nhất", value: formatDateVn(patient.lastVisit, "Chưa khám") },
      { label: "Địa chỉ", value: patient.address || "Chưa cập nhật" }
    ]
  };
}

export function translateInsuranceVerifyStatus(status: string | null | undefined): {
  label: string;
  tone: "success" | "warning" | "danger" | "neutral";
} {
  switch ((status ?? "").toLowerCase()) {
    case "verified":
      return { label: "Đã xác minh", tone: "success" };
    case "pending":
      return { label: "Đang chờ xác minh", tone: "warning" };
    case "expired":
      return { label: "Đã hết hạn", tone: "danger" };
    case "not_verified":
    default:
      return { label: "Chưa xác minh", tone: "neutral" };
  }
}

export function translateAuditSection(section: string | null | undefined): string {
  const normalized = (section ?? "").trim();
  const map: Record<string, string> = {
    History: "Lịch sử khám",
    Info: "Thông tin hồ sơ",
    Files: "Tài liệu khám bệnh",
    Notes: "Ghi chú lâm sàng",
    "Communication log": "Nhật ký liên hệ",
    "phone-reveal": "Xem SĐT đầy đủ",
    "profile-summary": "Xem tổng quan hồ sơ",
    insurance: "Cập nhật bảo hiểm y tế",
    emergency_contact: "Cập nhật liên hệ khẩn cấp",
    medical_background: "Cập nhật tiền sử & dị ứng"
  };

  if (map[normalized]) {
    return map[normalized]!;
  }

  const lower = normalized.toLowerCase();
  if (lower.includes("phone")) return "Xem SĐT đầy đủ";
  if (lower.includes("history")) return "Lịch sử khám";
  if (lower.includes("insurance")) return "Thông tin bảo hiểm";
  if (lower.includes("allergy") || lower.includes("medical")) return "Tiền sử & Dị ứng";
  if (lower.includes("note")) return "Ghi chú lâm sàng";
  if (lower.includes("file") || lower.includes("attachment")) return "Tài liệu khám bệnh";
  if (!normalized || /^[a-z0-9._-]+$/i.test(normalized)) {
    return "Xem hồ sơ bệnh nhân";
  }

  return normalized;
}

export function translateAuditReason(reason: string | null | undefined): string {
  const normalized = (reason ?? "").trim();
  const map: Record<string, string> = {
    "clinic-admin.patient.profile_access": "Mở xem hồ sơ bệnh nhân",
    "clinic-admin.patient.phone_reveal": "Mở xem số điện thoại đầy đủ",
    "clinic-admin.patient.update": "Cập nhật thông tin hành chính",
    "clinic-admin.patient.insurance_update": "Cập nhật thông tin bảo hiểm y tế",
    "clinic-admin.patient.emergency_contact_update": "Cập nhật người liên hệ khẩn cấp",
    "clinic-admin.patient.medical_background_update": "Cập nhật tiền sử bệnh và dị ứng"
  };

  if (map[normalized]) {
    return map[normalized]!;
  }

  const lower = normalized.toLowerCase();
  if (lower.includes("phone_reveal") || lower.includes("phone-reveal")) {
    return "Mở xem số điện thoại đầy đủ";
  }
  if (lower.includes("profile_access") || lower.includes("profile-access")) {
    return "Mở xem hồ sơ bệnh nhân";
  }
  if (lower.includes("insurance")) {
    return "Cập nhật thông tin bảo hiểm y tế";
  }
  if (lower.includes("emergency")) {
    return "Cập nhật liên hệ khẩn cấp";
  }
  if (lower.includes("medical") || lower.includes("allergy")) {
    return "Cập nhật tiền sử và dị ứng";
  }
  if (!normalized || /^[a-z0-9._-]+$/i.test(normalized)) {
    return "Truy cập hồ sơ bệnh nhân";
  }

  return normalized;
}

function buildTimeline(patient: Patient): PatientTimelineItem[] {
  const notes = patient.medicalNotes.map((note) => ({
    date: formatDateVn(note.date, "—"),
    status: "Done" as const,
    title: note.staffName,
    summary: note.content
  }));

  if (notes.length > 0) {
    return notes;
  }

  return [
    {
      date: formatDateVn(patient.lastVisit, "Chưa khám"),
      status: patient.lastVisit ? "Done" : "Pending",
      title: "Chưa có ghi chú khám chi tiết",
      summary: patient.lastVisit
        ? "Đã ghi nhận lần khám gần nhất trong hồ sơ."
        : "Bệnh nhân chưa phát sinh lần khám nào."
    }
  ];
}

function matchesLastVisitFilter(lastVisit: string | null, filter: PatientLastVisitFilter): boolean {
  if (filter === "all") {
    return true;
  }
  if (!lastVisit) {
    return filter === "none";
  }
  if (filter === "none") {
    return false;
  }

  const visitedAt = new Date(lastVisit);
  if (Number.isNaN(visitedAt.getTime())) {
    return true;
  }

  const cutoff = new Date();
  cutoff.setDate(cutoff.getDate() - 30);
  return filter === "recent" ? visitedAt >= cutoff : visitedAt < cutoff;
}

export function genderLabel(value: Patient["gender"]): string {
  if (value === "male") return "Nam";
  if (value === "female") return "Nữ";
  return "Khác";
}
