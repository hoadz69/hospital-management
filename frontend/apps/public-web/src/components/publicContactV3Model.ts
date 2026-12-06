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
  { label: "Thứ 2 – Thứ 6", value: "07:30 – 20:00" },
  { label: "Thứ 7", value: "07:30 – 17:30" },
  { label: "Chủ nhật", value: "08:00 – 12:00" },
  { label: "Ngày lễ, Tết", value: "Thông báo riêng" },
  { label: "Tổng đài hỗ trợ", value: "24/7 qua hotline" }
];

export const publicContactFormFields: PublicContactFormField[] = [
  { id: "fullName", label: "Họ và tên", placeholder: "Nguyễn Văn An", required: true },
  { id: "email", label: "Email liên hệ", placeholder: "ban@email.com", required: true },
  { id: "phone", label: "Số điện thoại", placeholder: "0901 234 567", required: false },
  { id: "topic", label: "Chủ đề cần hỗ trợ", placeholder: "Đặt lịch khám / Bảng giá / Bảo hiểm", required: false }
];

export const publicContactParkingNote =
  "Miễn phí gửi xe máy và ô tô tại hầm B1–B2. Có lối đi riêng dành cho xe lăn, thang máy ưu tiên và đội ngũ điều phối viên hỗ trợ người cao tuổi ngay tại sảnh đón tiếp.";

export function buildPublicContactInfo(settings: WebsiteSettings | undefined): PublicContactInfo {
  const rawAddress = settings?.contactInfo.address?.trim() || "";
  const cleanAddress =
    !rawAddress || rawAddress.toLowerCase().includes("123 clinic street")
      ? "128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
      : rawAddress;

  return {
    address: cleanAddress,
    phone: settings?.contactInfo.phone || "1900 6868",
    email: settings?.contactInfo.email || "lienhe@antamclinic.vn",
    mapUrl: settings?.contactInfo.mapUrl || ""
  };
}
