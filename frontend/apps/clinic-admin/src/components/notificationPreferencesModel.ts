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
  start: string;
  end: string;
};

export type NotificationPreferenceDraft = {
  rows: PreferenceRow[];
  quietHours: QuietHoursPreference;
  digestMode: DigestModeValue;
};

export type NotificationTestProbe = {
  eventId: string;
  eventLabel: string;
  channels: PreferenceChannelValue[];
  digestMode: DigestModeValue;
  quietHoursEnabled: boolean;
};

export const notificationPreferenceChannels: PreferenceChannel[] = [
  { value: "in-app", label: "Trong hệ thống" },
  { value: "email", label: "Email" },
  { value: "sms", label: "Tin nhắn SMS" },
  { value: "zalo-oa", label: "Zalo OA" }
];

export const notificationPreferenceRows: PreferenceRow[] = [
  {
    id: "booking-created",
    label: "Lịch hẹn mới",
    description: "Lịch mới từ khách đặt trực tuyến hoặc lễ tân tạo",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "booking-cancelled",
    label: "Hủy lịch hẹn",
    description: "Bệnh nhân hoặc lễ tân hủy lịch khám",
    enabledChannels: ["in-app", "email", "sms"]
  },
  {
    id: "payment-received",
    label: "Thanh toán thành công",
    description: "Thanh toán hóa đơn hoặc đặt cọc đã được ghi nhận",
    enabledChannels: ["in-app", "email"]
  },
  {
    id: "no-show",
    label: "Khách vắng mặt",
    description: "Lịch hẹn quá giờ nhưng bệnh nhân chưa đến phòng khám",
    enabledChannels: ["in-app", "sms"]
  },
  {
    id: "reschedule",
    label: "Đổi lịch khám",
    description: "Thay đổi bác sĩ, phòng khám hoặc khung giờ hẹn",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "lab-result-ready",
    label: "Có kết quả xét nghiệm",
    description: "Kết quả cận lâm sàng đã sẵn sàng cho bác sĩ và bệnh nhân",
    enabledChannels: ["in-app", "email", "zalo-oa"]
  },
  {
    id: "system-alert",
    label: "Cảnh báo hệ thống",
    description: "Cảnh báo vận hành, kết nối tích hợp hoặc bảo mật",
    enabledChannels: ["in-app", "email", "sms", "zalo-oa"]
  }
];

export const quietHoursPreference: QuietHoursPreference = {
  enabled: true,
  start: "22:00",
  end: "07:00"
};

export const quietHoursTimeOptions: readonly string[] = Array.from(
  { length: 24 },
  (_, hour) => `${String(hour).padStart(2, "0")}:00`
);

export const notificationDigestOptions: DigestOption[] = [
  { value: "realtime", label: "Ngay lập tức" },
  { value: "hourly", label: "Tổng hợp mỗi giờ" },
  { value: "daily-summary", label: "Báo cáo cuối ngày" }
];

export const defaultDigestMode = "realtime" as const satisfies DigestModeValue;

export function formatPreferenceChannelLabel(channel: string): string {
  const matched = notificationPreferenceChannels.find((item) => item.value === channel);
  if (matched) {
    return matched.label;
  }
  switch (channel.toLowerCase()) {
    case "in_app":
    case "inapp":
      return "Trong hệ thống";
    case "zalo":
    case "zalo_oa":
      return "Zalo OA";
    default:
      return channel;
  }
}

export function isChannelEnabled(
  row: PreferenceRow,
  channel: PreferenceChannelValue
) {
  return row.enabledChannels.includes(channel);
}

export function createNotificationPreferenceDraft(
  rows: readonly PreferenceRow[],
  quietHours: QuietHoursPreference,
  digestMode: DigestModeValue
): NotificationPreferenceDraft {
  return {
    rows: rows.map((row) => ({
      ...row,
      enabledChannels: [...row.enabledChannels]
    })),
    quietHours: { ...quietHours },
    digestMode
  };
}

export function toggleNotificationChannel(
  draft: NotificationPreferenceDraft,
  rowId: string,
  channel: PreferenceChannelValue
): NotificationPreferenceDraft {
  return {
    ...draft,
    rows: draft.rows.map((row) => {
      if (row.id !== rowId) {
        return { ...row, enabledChannels: [...row.enabledChannels] };
      }

      const nextChannels = row.enabledChannels.includes(channel)
        ? row.enabledChannels.filter((value) => value !== channel)
        : [...row.enabledChannels, channel];

      return {
        ...row,
        enabledChannels: nextChannels
      };
    })
  };
}

export function toggleQuietHours(draft: NotificationPreferenceDraft): NotificationPreferenceDraft {
  return {
    ...draft,
    quietHours: {
      ...draft.quietHours,
      enabled: !draft.quietHours.enabled
    },
    rows: draft.rows.map((row) => ({ ...row, enabledChannels: [...row.enabledChannels] }))
  };
}

export function updateQuietHoursRange(
  draft: NotificationPreferenceDraft,
  start: string,
  end: string
): NotificationPreferenceDraft {
  return {
    ...draft,
    quietHours: {
      ...draft.quietHours,
      start,
      end
    },
    rows: draft.rows.map((row) => ({ ...row, enabledChannels: [...row.enabledChannels] }))
  };
}

export function selectDigestMode(
  draft: NotificationPreferenceDraft,
  digestMode: DigestModeValue
): NotificationPreferenceDraft {
  return {
    ...draft,
    digestMode,
    rows: draft.rows.map((row) => ({ ...row, enabledChannels: [...row.enabledChannels] })),
    quietHours: { ...draft.quietHours }
  };
}

export function createNotificationTestProbe(
  draft: NotificationPreferenceDraft,
  rowId: string
): NotificationTestProbe {
  const row = draft.rows.find((item) => item.id === rowId);

  return {
    eventId: rowId,
    eventLabel: row?.label ?? "Sự kiện khác",
    channels: row ? [...row.enabledChannels] : [],
    digestMode: draft.digestMode,
    quietHoursEnabled: draft.quietHours.enabled
  };
}
