export type PreferenceChannelValue = "in-app" | "email" | "sms" | "zalo-oa";

export type PreferenceChannel = {
  value: PreferenceChannelValue;
  label: string;
};

export type PreferenceRow = {
  id: string;
  label: string;
  description: string;
  enabledChannels: readonly PreferenceChannelValue[];
};

export type DigestModeValue = "realtime" | "hourly" | "daily-summary";

export type DigestOption = {
  value: DigestModeValue;
  label: string;
};

export type QuietHoursPreference = {
  enabled: boolean;
  start: "22:00";
  end: "07:00";
};

export const notificationPreferenceChannels: PreferenceChannel[] = [
  { value: "in-app", label: "In-app" },
  { value: "email", label: "Email" },
  { value: "sms", label: "SMS" },
  { value: "zalo-oa", label: "Zalo OA" }
];

export const notificationPreferenceRows: PreferenceRow[] = [
  {
    id: "booking-created",
    label: "Booking mới",
    description: "Lịch mới từ public booking hoặc nhân viên tạo",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "booking-cancelled",
    label: "Booking hủy",
    description: "Bệnh nhân hoặc lễ tân hủy lịch",
    enabledChannels: ["in-app", "email", "sms"]
  },
  {
    id: "payment-received",
    label: "Payment received",
    description: "Thanh toán hóa đơn hoặc đặt cọc đã ghi nhận",
    enabledChannels: ["in-app", "email"]
  },
  {
    id: "no-show",
    label: "No-show",
    description: "Lịch hẹn quá giờ nhưng bệnh nhân chưa tới",
    enabledChannels: ["in-app", "sms"]
  },
  {
    id: "reschedule",
    label: "Reschedule",
    description: "Đổi bác sĩ, phòng hoặc khung giờ khám",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "lab-result-ready",
    label: "Lab result ready",
    description: "Kết quả xét nghiệm sẵn sàng cho bác sĩ hoặc bệnh nhân",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "system-alert",
    label: "System alert",
    description: "Cảnh báo vận hành, tích hợp hoặc bảo mật",
    enabledChannels: ["in-app", "email", "sms", "zalo-oa"]
  }
];

export const quietHoursPreference: QuietHoursPreference = {
  enabled: true,
  start: "22:00",
  end: "07:00"
};

export const notificationDigestOptions: DigestOption[] = [
  { value: "realtime", label: "Realtime" },
  { value: "hourly", label: "Hourly" },
  { value: "daily-summary", label: "Daily summary" }
];

export const defaultDigestMode = "realtime" as const satisfies DigestModeValue;

export function isChannelEnabled(
  row: PreferenceRow,
  channel: PreferenceChannelValue
) {
  return row.enabledChannels.includes(channel);
}
