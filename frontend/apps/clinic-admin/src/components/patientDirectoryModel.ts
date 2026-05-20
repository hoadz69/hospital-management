import type { Patient, PatientStatus } from "@clinic-saas/shared-types";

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
  phone: string;
  email: string;
  lastVisit: string;
  totalVisits: number;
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
  summary: string;
  tags: PatientTag[];
  tabs: PatientProfileTab[];
  timeline: PatientTimelineItem[];
  piiRows: { label: string; value: string }[];
};

const fullDateFormatter = new Intl.DateTimeFormat("vi-VN");

export const patientProfileTabs: PatientProfileTab[] = ["Info", "History", "Files", "Notes", "Communication log"];

export const patientLastVisitOptions: { value: PatientLastVisitFilter; label: string }[] = [
  { value: "all", label: "Last visit: Tat ca" },
  { value: "recent", label: "Gan day" },
  { value: "stale", label: "Qua 30 ngay" },
  { value: "none", label: "Chua kham" }
];

export const patientTagOptions: { value: PatientTagTone | "all"; label: string }[] = [
  { value: "all", label: "Tag: Tat ca" },
  { value: "vip", label: "VIP" },
  { value: "insurance", label: "Insurance" },
  { value: "chronic", label: "Chronic" },
  { value: "senior", label: "Senior" },
  { value: "active", label: "Active" }
];

export function maskPatientPhone(phone: string): string {
  const compact = phone.replace(/\s+/g, "");
  if (compact.length < 7) {
    return phone;
  }

  return `${compact.slice(0, 4)} *** ${compact.slice(-3)}`;
}

export function getPatientTag(patient: Patient): PatientTag {
  const text = `${patient.fullName} ${patient.address} ${patient.medicalNotes.map((note) => note.content).join(" ")}`.toLowerCase();
  if (patient.totalVisits >= 12) {
    return { label: "VIP", tone: "vip" };
  }
  if (text.includes("bao hiem") || text.includes("insurance")) {
    return { label: "Insurance", tone: "insurance" };
  }
  if (text.includes("nhi") || text.includes("pediatric")) {
    return { label: "Pediatric", tone: "pediatric" };
  }
  if (text.includes("man tinh") || text.includes("chronic") || patient.totalVisits >= 8) {
    return { label: "Chronic", tone: "chronic" };
  }
  if (getAge(patient.dateOfBirth) >= 60) {
    return { label: "Senior", tone: "senior" };
  }

  return { label: patient.status === "active" ? "Active" : "Archived", tone: "active" };
}

export function toPatientDirectoryRows(patients: Patient[]): PatientDirectoryRow[] {
  return patients.map((patient) => ({
    id: patient.id,
    name: patient.fullName,
    phone: maskPatientPhone(patient.phone),
    email: patient.email,
    lastVisit: formatDate(patient.lastVisit),
    totalVisits: patient.totalVisits,
    tag: getPatientTag(patient)
  }));
}

export function filterPatientDirectoryRows(patients: Patient[], filters: PatientDirectoryFilter): Patient[] {
  const query = filters.query.trim().toLowerCase();
  return patients.filter((patient) => {
    const tag = getPatientTag(patient);
    const queryMatches =
      !query ||
      patient.fullName.toLowerCase().includes(query) ||
      patient.phone.includes(query) ||
      patient.email.toLowerCase().includes(query) ||
      patient.id.toLowerCase().includes(query);
    const statusMatches = filters.status === "all" || patient.status === filters.status;
    const tagMatches = filters.tag === "all" || tag.tone === filters.tag;
    const lastVisitMatches = matchesLastVisitFilter(patient.lastVisit, filters.lastVisit);
    return queryMatches && statusMatches && tagMatches && lastVisitMatches;
  });
}

export function buildPatientDetail(patient: Patient): PatientDetail {
  const tag = getPatientTag(patient);
  return {
    title: patient.fullName,
    summary: `${getBirthYear(patient.dateOfBirth)} (${getAge(patient.dateOfBirth)} tuoi) · ${genderLabel(patient.gender)}`,
    tags: [
      tag,
      { label: `${patient.totalVisits} lan kham`, tone: "active" }
    ],
    tabs: patientProfileTabs,
    timeline: buildTimeline(patient),
    piiRows: [
      { label: "Phone", value: maskPatientPhone(patient.phone) },
      { label: "Email", value: patient.email },
      { label: "DOB", value: formatDate(patient.dateOfBirth) },
      { label: "Last visit", value: formatDate(patient.lastVisit) }
    ]
  };
}

function buildTimeline(patient: Patient): PatientTimelineItem[] {
  const notes = patient.medicalNotes.map((note) => ({
    date: formatDate(note.date),
    status: "Done" as const,
    title: note.staffName,
    summary: note.content
  }));

  if (notes.length > 0) {
    return notes;
  }

  return [
    {
      date: formatDate(patient.lastVisit),
      status: patient.lastVisit ? "Done" : "Pending",
      title: "Chua co timeline chi tiet",
      summary: patient.lastVisit ? "Da co lan kham gan nhat tu Customer API." : "Chua co lan kham nao."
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
  const cutoff = new Date("2026-05-20T00:00:00Z");
  cutoff.setDate(cutoff.getDate() - 30);
  return filter === "recent" ? visitedAt >= cutoff : visitedAt < cutoff;
}

function formatDate(value: string | null): string {
  if (!value) {
    return "Chua kham";
  }
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return fullDateFormatter.format(date);
}

function getBirthYear(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }

  return String(date.getFullYear());
}

function getAge(value: string): number {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return 0;
  }

  return 2026 - date.getFullYear();
}

function genderLabel(value: Patient["gender"]): string {
  if (value === "male") return "Nam";
  if (value === "female") return "Nu";
  return "Khac";
}
