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
    title: "Xác nhận lịch hẹn",
    message: "BS. Linh đã xác nhận lịch khám của bệnh nhân Trần Thị B vào 14:30 hôm nay",
    timeAgo: "2 phút trước",
    type: "booking",
    unread: true,
    icon: "check",
    tone: "success"
  },
  {
    id: "payment-received",
    title: "Đã nhận thanh toán",
    message: "Bệnh nhân Nguyễn Văn C đã thanh toán 750.000 ₫ qua VNPay (INV-0584)",
    timeAgo: "15 phút trước",
    type: "payment",
    unread: true,
    icon: "card",
    tone: "payment"
  },
  {
    id: "no-show-alert",
    title: "Cảnh báo vắng mặt",
    message: "Bệnh nhân Phạm Thị E (Khách VIP) chưa tới lịch hẹn 11:00 sáng nay",
    timeAgo: "30 phút trước",
    type: "alert",
    unread: true,
    icon: "alert",
    tone: "danger"
  },
  {
    id: "reschedule-request",
    title: "Yêu cầu đổi lịch hẹn",
    message: "Bệnh nhân Lê Hoàng D yêu cầu chuyển lịch từ 16/05 sang 18/05 — chờ duyệt",
    timeAgo: "1 giờ trước",
    type: "booking",
    unread: true,
    icon: "clock",
    tone: "warning"
  },
  {
    id: "new-booking",
    title: "Lịch hẹn mới",
    message: "Bệnh nhân Vũ Văn H đặt lịch khám tim mạch với BS. Linh vào Thứ 6 (16/05)",
    timeAgo: "2 giờ trước",
    type: "booking",
    unread: false,
    icon: "calendar",
    tone: "info"
  },
  {
    id: "domain-verified",
    title: "Xác minh tên miền thành công",
    message: "Tên miền clinic-saigon.vn đã xác minh DNS thành công và kích hoạt SSL",
    timeAgo: "3 giờ trước",
    type: "alert",
    unread: false,
    icon: "globe",
    tone: "success"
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
