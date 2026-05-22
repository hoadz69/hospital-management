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
    { value: "unread", label: `Unread (${counts.unread})` },
    { value: "all", label: `All (${counts.all})` },
    { value: "booking", label: `Booking (${counts.booking})` },
    { value: "payment", label: `Payment (${counts.payment})` },
    { value: "alert", label: `Alert (${counts.alert})` }
  ];
}

export const notificationsInboxItems: NotificationInboxItem[] = [
  {
    id: "booking-confirmed",
    title: "Booking confirmed",
    message: "BS Linh đã xác nhận lịch khám của Trần Thị B vào 14:30 hôm nay",
    timeAgo: "2 phút trước",
    type: "booking",
    unread: true,
    icon: "✓",
    tone: "success"
  },
  {
    id: "payment-received",
    title: "Payment received",
    message: "Nguyễn Văn C đã thanh toán 750.000đ qua VNPay (INV-0584)",
    timeAgo: "15 phút trước",
    type: "payment",
    unread: true,
    icon: "card",
    tone: "payment"
  },
  {
    id: "no-show-alert",
    title: "No-show alert",
    message: "Phạm Thị E (BN VIP) đã no-show lịch hẹn 11:00 sáng nay — lần thứ 2",
    timeAgo: "30 phút trước",
    type: "alert",
    unread: true,
    icon: "!",
    tone: "danger"
  },
  {
    id: "reschedule-request",
    title: "Reschedule request",
    message: "Lê Hoàng D yêu cầu chuyển lịch từ 16/05 sang 18/05 — chờ duyệt",
    timeAgo: "1 giờ trước",
    type: "booking",
    unread: true,
    icon: "↻",
    tone: "warning"
  },
  {
    id: "new-booking",
    title: "New booking",
    message: "Vũ Văn H đặt lịch khám tim mạch với BS Linh vào T6 16/05",
    timeAgo: "2 giờ trước",
    type: "booking",
    unread: false,
    icon: "17",
    tone: "info"
  },
  {
    id: "domain-verified",
    title: "Domain verified",
    message: "Domain clinic-saigon.vn đã verify thành công và SSL active",
    timeAgo: "3 giờ trước",
    type: "alert",
    unread: false,
    icon: "www",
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
