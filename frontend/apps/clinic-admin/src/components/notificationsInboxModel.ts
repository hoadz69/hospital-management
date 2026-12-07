export type NotificationFilterValue = "unread" | "all" | "booking" | "payment" | "alert";

export type NotificationFilter = {
  value: NotificationFilterValue;
  label: string;
};

export type NotificationInboxTone = "success" | "payment" | "danger" | "warning" | "info";

export type NotificationInboxType = Exclude<NotificationFilterValue, "unread" | "all">;

export type NotificationInboxItem = {
  id: string;
  title: string;
  message: string;
  timeAgo: string;
  type: NotificationInboxType;
  unread: boolean;
  icon: string;
  tone: NotificationInboxTone;
  actionTo?: string;
  actionLabel?: string;
};

export type NotificationFilterCounts = Record<NotificationFilterValue, number>;

export function buildNotificationFilters(counts: NotificationFilterCounts): NotificationFilter[] {
  return [
    { value: "unread", label: `Chưa đọc (${counts.unread})` },
    { value: "all", label: `Tất cả (${counts.all})` },
    { value: "booking", label: `Lịch hẹn (${counts.booking})` },
    { value: "payment", label: `Thanh toán (${counts.payment})` },
    { value: "alert", label: `Cảnh báo (${counts.alert})` }
  ];
}

export const notificationsInboxItems: NotificationInboxItem[] = [
  {
    id: "booking-confirmed",
    title: "Xác nhận lịch hẹn khám",
    message: "BS. CKI Lê Thảo Nhi đã xác nhận lịch khám tổng quát cho bệnh nhân Lê Thị Hồng Nhung vào 14:30 ngày 07/12/2026.",
    timeAgo: "2 phút trước",
    type: "booking",
    unread: true,
    icon: "check",
    tone: "success",
    actionTo: "/appointments",
    actionLabel: "Xem lịch hẹn"
  },
  {
    id: "payment-received",
    title: "Đã nhận thanh toán hóa đơn",
    message: "Bệnh nhân Trần Quốc Bảo đã thanh toán 750.000 ₫ qua chuyển khoản VietQR cho hóa đơn INV-2026-1208.",
    timeAgo: "15 phút trước",
    type: "payment",
    unread: true,
    icon: "card",
    tone: "payment",
    actionTo: "/billing",
    actionLabel: "Mở hóa đơn"
  },
  {
    id: "no-show-alert",
    title: "Cảnh báo quá giờ hẹn",
    message: "Bệnh nhân Phạm Văn Khải chưa làm thủ tục tiếp đón cho khung giờ 10:30 hôm nay với BS. CKI Võ Thanh Tùng.",
    timeAgo: "30 phút trước",
    type: "alert",
    unread: true,
    icon: "alert",
    tone: "danger",
    actionTo: "/appointments",
    actionLabel: "Kiểm tra lịch"
  },
  {
    id: "reschedule-request",
    title: "Yêu cầu đổi khung giờ khám",
    message: "Bệnh nhân Nguyễn Minh Anh đề nghị dời lịch tái khám từ 08/12/2026 sang 10/12/2026 — đang chờ lễ tân duyệt.",
    timeAgo: "1 giờ trước",
    type: "booking",
    unread: true,
    icon: "clock",
    tone: "warning",
    actionTo: "/appointments",
    actionLabel: "Duyệt đổi lịch"
  },
  {
    id: "lab-record-ready",
    title: "Cập nhật hồ sơ bệnh án mới",
    message: "BS. CKII Nguyễn Minh Quang vừa hoàn tất kết quả chụp OCT võng mạc và ký duyệt bệnh án cho bệnh nhân Lê Thị Hồng Nhung.",
    timeAgo: "2 giờ trước",
    type: "booking",
    unread: false,
    icon: "calendar",
    tone: "info",
    actionTo: "/records",
    actionLabel: "Xem bệnh án"
  },
  {
    id: "domain-verified",
    title: "Kích hoạt tên miền & SSL thành công",
    message: "Tên miền thucphamthuytrang.site của Phòng Khám Chuyên Khoa Mắt Ánh Sáng đã xác minh DNS và gia hạn chứng chỉ SSL an toàn.",
    timeAgo: "3 giờ trước",
    type: "alert",
    unread: false,
    icon: "globe",
    tone: "success",
    actionTo: "/website/domains",
    actionLabel: "Quản lý tên miền"
  }
];

export function buildNotificationFilterCounts(items: readonly NotificationInboxItem[]): NotificationFilterCounts {
  return {
    unread: items.filter((item) => item.unread).length,
    all: items.length,
    booking: items.filter((item) => item.type === "booking").length,
    payment: items.filter((item) => item.type === "payment").length,
    alert: items.filter((item) => item.type === "alert").length
  };
}

export function filterNotificationItems(
  items: readonly NotificationInboxItem[],
  activeFilter: NotificationFilterValue
): NotificationInboxItem[] {
  if (activeFilter === "all") {
    return [...items];
  }

  if (activeFilter === "unread") {
    return items.filter((item) => item.unread);
  }

  return items.filter((item) => item.type === activeFilter);
}

export function markNotificationItemsRead(items: readonly NotificationInboxItem[]): NotificationInboxItem[] {
  return items.map((item) => ({ ...item, unread: false }));
}

export function markSingleNotificationRead(
  items: readonly NotificationInboxItem[],
  id: string
): NotificationInboxItem[] {
  return items.map((item) => (item.id === id ? { ...item, unread: false } : { ...item }));
}
