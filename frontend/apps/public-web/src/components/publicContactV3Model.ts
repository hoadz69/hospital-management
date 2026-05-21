import type { WebsiteSettings } from "@clinic-saas/shared-types";

export type PublicContactInfo = {
  address: string;
  phone: string;
  email: string;
  mapUrl: string;
};

export type PublicContactFormField = {
  id: string;
  label: string;
  placeholder: string;
  required: boolean;
};

export const publicContactHours = [
  { label: "T2 - T6", value: "07:00 - 20:00" },
  { label: "T7", value: "07:00 - 17:00" },
  { label: "CN", value: "08:00 - 12:00" },
  { label: "Le Tet", value: "Dong cua" },
  { label: "Cap cuu", value: "24/7 - goi hotline" }
];

export const publicContactFormFields: PublicContactFormField[] = [
  { id: "fullName", label: "Ho ten", placeholder: "Nguyen Van A", required: true },
  { id: "email", label: "Email", placeholder: "name@email.com", required: true },
  { id: "phone", label: "So dien thoai", placeholder: "0901...", required: false },
  { id: "topic", label: "Chu de", placeholder: "Dat lich / Hoi gia / Khac", required: false }
];

export const publicContactParkingNote =
  "Do xe mien phi trong tang ham B1-B2. Loi vao xe lan o cua Tay va thang may tiep can theo WCAG.";

export function buildPublicContactInfo(settings: WebsiteSettings | undefined): PublicContactInfo {
  return {
    address: settings?.contactInfo.address || "256 Tran Hung Dao, Phuong Co Giang, Quan 1, TP.HCM",
    phone: settings?.contactInfo.phone || "1900 6688",
    email: settings?.contactInfo.email || "contact@clinicos.vn",
    mapUrl: settings?.contactInfo.mapUrl || ""
  };
}
