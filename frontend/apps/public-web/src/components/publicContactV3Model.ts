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

export const publicContactQuickTopics = [
  "Đặt lịch khám",
  "Bảng giá & BHYT",
  "Kết quả xét nghiệm",
  "Gói khám doanh nghiệp"
] as const;

export type ClinicOpenStatus = {
  isOpen: boolean;
  badgeText: string;
  todayRowIndex: number;
};

/**
 * Xác định trạng thái tiếp đón hiện tại theo khung giờ làm việc chuẩn của phòng khám.
 */
export function getClinicOpenStatus(now: Date = new Date()): ClinicOpenStatus {
  const day = now.getDay(); // 0: Chủ nhật, 1..5: Thứ 2..6, 6: Thứ 7
  const totalMinutes = now.getHours() * 60 + now.getMinutes();

  if (day >= 1 && day <= 5) {
    const isOpen = totalMinutes >= 7 * 60 + 30 && totalMinutes < 20 * 60;
    return {
      isOpen,
      badgeText: isOpen
        ? "Đang mở cửa tiếp đón · Đến 20:00"
        : "Ngoài giờ khám · Tổng đài 24/7 vẫn hỗ trợ",
      todayRowIndex: 0
    };
  }

  if (day === 6) {
    const isOpen = totalMinutes >= 7 * 60 + 30 && totalMinutes < 17 * 60 + 30;
    return {
      isOpen,
      badgeText: isOpen
        ? "Đang mở cửa tiếp đón · Đến 17:30"
        : "Ngoài giờ khám · Tổng đài 24/7 vẫn hỗ trợ",
      todayRowIndex: 1
    };
  }

  const isOpen = totalMinutes >= 8 * 60 && totalMinutes < 12 * 60;
  return {
    isOpen,
    badgeText: isOpen
      ? "Đang mở cửa tiếp đón · Đến 12:00"
      : "Ngoài giờ khám · Tổng đài 24/7 vẫn hỗ trợ",
    todayRowIndex: 2
  };
}

export function buildPublicContactInfo(settings: WebsiteSettings | undefined): PublicContactInfo {
  const rawAddress = settings?.contactInfo.address?.trim() || "";
  const cleanAddress =
    !rawAddress || rawAddress.toLowerCase().includes("123 clinic street")
      ? "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
      : rawAddress;

  return {
    address: cleanAddress,
    phone: settings?.contactInfo.phone || "1900 8668",
    email: settings?.contactInfo.email || "lienhe@thucphamthuytrang.site",
    mapUrl: settings?.contactInfo.mapUrl || ""
  };
}
