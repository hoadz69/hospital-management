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
    eventLabel: row?.label ?? "Unknown event",
    channels: row ? [...row.enabledChannels] : [],
    digestMode: draft.digestMode,
    quietHoursEnabled: draft.quietHours.enabled
  };
}
