import type { Patient, PatientAllergyProfile } from "@clinic-saas/shared-types";

export type AllergySummaryItem = {
  key: "drug" | "food" | "environmental";
  label: string;
  value: string;
};

const EMPTY_ALLERGY_PREFIXES = [
  "khong",
  "chua ghi nhan",
  "khong ghi nhan",
  "khong co",
  "khong di ung",
  "chua co",
  "chua phat hien",
  "khong phat hien",
  "chua cap nhat",
  "none",
  "no known",
  "no allergy",
  "no allergies",
  "nkda",
  "n/a",
  "na",
  "nil",
  "-",
  "—"
];

/**
 * Chuẩn hóa chuỗi tiếng Việt về dạng không dấu, chữ thường để so khớp/tìm kiếm.
 */
export function normalizeVietnameseText(input: string): string {
  return input
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .trim();
}

/**
 * Chuẩn hóa khoảng trắng sau các học vị / chức danh bác sĩ nhất quán.
 * VD: "BS.CKI Lê Thảo Nhi" -> "BS. CKI Lê Thảo Nhi", "ThS.BS Phạm Gia Hân" -> "ThS. BS Phạm Gia Hân".
 */
export function normalizeDoctorDisplayName(fullName: string): string {
  const trimmed = fullName.replace(/\s+/g, " ").trim();
  if (!trimmed) {
    return "";
  }

  let result = trimmed;

  // Chuẩn hóa các tổ hợp học vị phổ biến ở đầu tên (theo thứ tự từ dài tới ngắn)
  const prefixRules: Array<[RegExp, string]> = [
    [/^PGS\.\s*TS\.\s*BS\.?\s*/i, "PGS. TS. BS "],
    [/^GS\.\s*TS\.\s*BS\.?\s*/i, "GS. TS. BS "],
    [/^PGS\.\s*TS\.?\s*/i, "PGS. TS "],
    [/^TS\.\s*BS\.?\s*/i, "TS. BS "],
    [/^ThS\.\s*BS\.?\s*/i, "ThS. BS "],
    [/^BS\.\s*CK\s*II\.?\s*/i, "BS. CKII "],
    [/^BSCK\s*II\.?\s*/i, "BS. CKII "],
    [/^BS\.\s*CK\s*I\.?\s*/i, "BS. CKI "],
    [/^BSCK\s*I\.?\s*/i, "BS. CKI "],
    [/^BS\.\s*/i, "BS. "],
    [/^BS\s+/i, "BS. "]
  ];

  for (const [pattern, replacement] of prefixRules) {
    if (pattern.test(result)) {
      result = result.replace(pattern, replacement);
      break;
    }
  }

  return result.replace(/\s+/g, " ").trim();
}

/**
 * Trích xuất 2 chữ cái đầu của Họ + Tên thật tiếng Việt (bỏ toàn bộ tiền tố học vị/chức danh).
 * VD: "BS. CKI Đặng Quốc Huy" -> "ĐH", "ThS.BS Phạm Gia Hân" -> "PH".
 */
export function getVietnameseNameInitials(fullName: string): string {
  let clean = fullName.replace(/\s+/g, " ").trim();
  if (!clean) {
    return "BS";
  }

  const titlePrefixPattern =
    /^(?:GS\.?\s*TS\.?\s*BS\.?|PGS\.?\s*TS\.?\s*BS\.?|PGS\.?\s*TS\.?|GS\.?\s*TS\.?|TS\.?\s*BS\.?|ThS\.?\s*BS\.?|BS\.?\s*CK\s*II\.?|BSCK\s*II\.?|BS\.?\s*CK\s*I\.?|BSCK\s*I\.?|BS\.?|ĐD\.?|KTV\.?|DS\.?|PGS\.?|GS\.?|TS\.?|ThS\.?)\s+/i;

  // Lặp để loại bỏ cả trường hợp học vị ghép nhiều tầng
  for (let i = 0; i < 4; i += 1) {
    const next = clean.replace(titlePrefixPattern, "").trim();
    if (next === clean) {
      break;
    }
    clean = next;
  }

  // Trường hợp dính liền không khoảng trắng như "BS.Nguyễn"
  clean = clean.replace(/^(?:BS\.CKII|BS\.CKI|ThS\.BS|TS\.BS|PGS\.TS|BS\.|ĐD\.|KTV\.|DS\.)/i, "").trim();

  const words = clean.split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return "BS";
  }

  if (words.length === 1) {
    const chars = Array.from(words[0]!);
    return chars.slice(0, 2).join("").toLocaleUpperCase("vi-VN");
  }

  const firstChar = Array.from(words[0]!)[0] ?? "";
  const lastChar = Array.from(words[words.length - 1]!)[0] ?? "";
  return `${firstChar}${lastChar}`.toLocaleUpperCase("vi-VN");
}

function resolveAllergies(
  input: Patient | PatientAllergyProfile | null | undefined
): PatientAllergyProfile | null {
  if (!input) {
    return null;
  }
  if ("medicalBackground" in input) {
    return input.medicalBackground?.allergies ?? null;
  }
  return input;
}

function isMeaningfulAllergyValue(value: string | null | undefined): boolean {
  if (!value) {
    return false;
  }
  const normalized = normalizeVietnameseText(value).replace(/[.!,;:]+$/g, "").replace(/\s+/g, " ").trim();
  if (!normalized || normalized === "no") {
    return false;
  }
  return !EMPTY_ALLERGY_PREFIXES.some(
    (prefix) => normalized === prefix || normalized.startsWith(`${prefix} `) || normalized.startsWith(`${prefix}:`)
  );
}

/**
 * Trả về danh sách các mục dị ứng thực sự có giá trị (bỏ qua rỗng / "Không" / "Chưa ghi nhận" / "None").
 */
export function formatAllergyItems(
  input: Patient | PatientAllergyProfile | null | undefined
): AllergySummaryItem[] {
  const allergies = resolveAllergies(input);
  if (!allergies) {
    return [];
  }

  const items: AllergySummaryItem[] = [];
  if (isMeaningfulAllergyValue(allergies.drug)) {
    items.push({ key: "drug", label: "Thuốc", value: allergies.drug.trim() });
  }
  if (isMeaningfulAllergyValue(allergies.food)) {
    items.push({ key: "food", label: "Thực phẩm", value: allergies.food.trim() });
  }
  if (isMeaningfulAllergyValue(allergies.environmental)) {
    items.push({ key: "environmental", label: "Môi trường", value: allergies.environmental.trim() });
  }
  return items;
}

/**
 * Kiểm tra bệnh nhân có ghi nhận dị ứng thực tế hay không.
 */
export function hasPatientAllergies(
  input: Patient | PatientAllergyProfile | null | undefined
): boolean {
  return formatAllergyItems(input).length > 0;
}

function pad2(value: number): string {
  return String(value).padStart(2, "0");
}

/**
 * Định dạng ngày chuẩn DD/MM/YYYY an toàn không lệch múi giờ UTC đối với chuỗi YYYY-MM-DD.
 */
export function formatDateVn(
  isoOrDate: string | Date | null | undefined,
  emptyFallback = "—"
): string {
  if (!isoOrDate) {
    return emptyFallback;
  }

  if (isoOrDate instanceof Date) {
    if (Number.isNaN(isoOrDate.getTime())) {
      return emptyFallback;
    }
    return `${pad2(isoOrDate.getDate())}/${pad2(isoOrDate.getMonth() + 1)}/${isoOrDate.getFullYear()}`;
  }

  const trimmed = isoOrDate.trim();
  if (!trimmed) {
    return emptyFallback;
  }

  // Khớp định dạng ngày thuần YYYY-MM-DD hoặc ISO nửa đêm UTC T00:00:00 -> trích trực tiếp tránh lệch timezone
  const pureDateMatch = /^(\d{4})-(\d{2})-(\d{2})(?:$|T00:00:00(?:\.000)?Z?$)/.exec(trimmed);
  if (pureDateMatch) {
    return `${pureDateMatch[3]}/${pureDateMatch[2]}/${pureDateMatch[1]}`;
  }

  // Đã đúng chuẩn DD/MM/YYYY
  if (/^\d{2}\/\d{2}\/\d{4}$/.test(trimmed)) {
    return trimmed;
  }

  const parsed = new Date(trimmed);
  if (Number.isNaN(parsed.getTime())) {
    return trimmed;
  }

  return `${pad2(parsed.getDate())}/${pad2(parsed.getMonth() + 1)}/${parsed.getFullYear()}`;
}

/**
 * Định dạng ngày giờ chuẩn DD/MM/YYYY HH:mm (24h).
 */
export function formatDateTimeVn(
  isoOrDate: string | Date | null | undefined,
  emptyFallback = "—"
): string {
  if (!isoOrDate) {
    return emptyFallback;
  }

  const parsed = isoOrDate instanceof Date ? isoOrDate : new Date(isoOrDate);
  if (Number.isNaN(parsed.getTime())) {
    return typeof isoOrDate === "string" ? isoOrDate : emptyFallback;
  }

  return `${pad2(parsed.getDate())}/${pad2(parsed.getMonth() + 1)}/${parsed.getFullYear()} ${pad2(parsed.getHours())}:${pad2(parsed.getMinutes())}`;
}

/**
 * Tính năm sinh và tuổi an toàn không lệch múi giờ UTC.
 */
export function getBirthYearVn(dateOfBirth: string | null | undefined): number | null {
  if (!dateOfBirth) {
    return null;
  }
  const match = /^(\d{4})-(\d{2})-(\d{2})/.exec(dateOfBirth.trim());
  if (match) {
    return Number.parseInt(match[1]!, 10);
  }
  const parsed = new Date(dateOfBirth);
  return Number.isNaN(parsed.getTime()) ? null : parsed.getFullYear();
}

export function calculateAgeVn(dateOfBirth: string | null | undefined): number | null {
  const birthYear = getBirthYearVn(dateOfBirth);
  if (birthYear === null) {
    return null;
  }
  const now = new Date();
  const age = now.getFullYear() - birthYear;
  return age >= 0 && age <= 130 ? age : null;
}

/**
 * Chuyển chuỗi ngày chuẩn Việt Nam DD/MM/YYYY (hoặc YYYY-MM-DD) sang ISO YYYY-MM-DD hợp lệ.
 */
export function parseDateVnToIso(input: string | null | undefined): string | null {
  if (!input) {
    return null;
  }
  const trimmed = input.trim();
  if (!trimmed) {
    return null;
  }

  let year: number;
  let month: number;
  let day: number;

  const vnMatch = /^(\d{1,2})[/-](\d{1,2})[/-](\d{4})$/.exec(trimmed);
  if (vnMatch) {
    day = Number.parseInt(vnMatch[1]!, 10);
    month = Number.parseInt(vnMatch[2]!, 10);
    year = Number.parseInt(vnMatch[3]!, 10);
  } else {
    const isoMatch = /^(\d{4})-(\d{2})-(\d{2})/.exec(trimmed);
    if (!isoMatch) {
      return null;
    }
    year = Number.parseInt(isoMatch[1]!, 10);
    month = Number.parseInt(isoMatch[2]!, 10);
    day = Number.parseInt(isoMatch[3]!, 10);
  }

  if (year < 1900 || year > 2100 || month < 1 || month > 12 || day < 1 || day > 31) {
    return null;
  }

  const check = new Date(year, month - 1, day);
  if (
    check.getFullYear() !== year ||
    check.getMonth() !== month - 1 ||
    check.getDate() !== day
  ) {
    return null;
  }

  return `${year}-${pad2(month)}-${pad2(day)}`;
}

/**
 * Chuyển ISO YYYY-MM-DD sang chuỗi hiển thị ô nhập DD/MM/YYYY (trả "" nếu rỗng).
 */
export function formatIsoToDateVnInput(iso: string | null | undefined): string {
  if (!iso || !iso.trim()) {
    return "";
  }
  return formatDateVn(iso, "");
}
