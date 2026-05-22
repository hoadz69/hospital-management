export type SystemSettingsSectionValue =
  | "clinic-info"
  | "working-hours"
  | "holiday-calendar"
  | "notification-preferences"
  | "integrations"
  | "payment-provider"
  | "domain-dns"
  | "analytics-tracker"
  | "security-2fa";

export type SystemSettingsSection = {
  value: SystemSettingsSectionValue;
  label: string;
  active: boolean;
  routePath?: string;
};

export type ClinicInfoField = {
  id: string;
  label: string;
  value: string;
  required?: boolean;
};

export type WorkingHoursRow = {
  id: string;
  label: string;
  hours: string;
  enabled: boolean;
};

export type HolidayCalendarRow = {
  id: string;
  label: string;
  dateRange: string;
  staffing: string;
  enabled: boolean;
};

export type AnalyticsTrackerField = {
  id: string;
  label: string;
  value: string;
  helper: string;
  enabled?: boolean;
};

export type SystemSettingsSectionContent =
  | {
      kind: "clinic-info";
      title: string;
      helper: string;
    }
  | {
      kind: "working-hours";
      title: string;
      helper: string;
    }
  | {
      kind: "holiday-calendar";
      title: string;
      helper: string;
    }
  | {
      kind: "analytics-tracker";
      title: string;
      helper: string;
    }
  | {
      kind: "handoff";
      title: string;
      helper: string;
      nextScope: string;
    };

export function buildSystemSettingsSections(): SystemSettingsSection[] {
  return [
    { value: "clinic-info", label: "Clinic info", active: true },
    { value: "working-hours", label: "Working hours", active: false },
    { value: "holiday-calendar", label: "Holiday calendar", active: false },
    { value: "notification-preferences", label: "Notification preferences", active: false, routePath: "/settings/notifications" },
    { value: "integrations", label: "Integrations (Zalo / SMS)", active: false },
    { value: "payment-provider", label: "Payment provider", active: false },
    { value: "domain-dns", label: "Domain & DNS", active: false },
    { value: "analytics-tracker", label: "Analytics tracker", active: false },
    { value: "security-2fa", label: "Security & 2FA", active: false }
  ];
}

export function getSystemSettingsSectionContent(value: SystemSettingsSectionValue): SystemSettingsSectionContent {
  const handoffContent: Partial<Record<SystemSettingsSectionValue, SystemSettingsSectionContent>> = {
    integrations: {
      kind: "handoff",
      title: "Integrations (Zalo / SMS)",
      helper: "Thông tin provider chỉ hiển thị hướng tích hợp; chưa lưu credential hay gửi test message.",
      nextScope: "Notification provider API sẽ quản lý Zalo OA, SMS gateway và secret ngoài repo."
    },
    "payment-provider": {
      kind: "handoff",
      title: "Payment provider",
      helper: "Thanh toán đang chờ billing provider contract; UI không lưu credential hoặc webhook secret.",
      nextScope: "Billing provider API sẽ cấu hình PSP, webhook, refund và reconciliation thật."
    },
    "domain-dns": {
      kind: "handoff",
      title: "Domain & DNS",
      helper: "Domain Settings có route riêng cho DNS/SSL API-backed; section này chỉ giữ chỉ dẫn local.",
      nextScope: "Dùng Domain Settings để đăng ký domain, verify DNS và request SSL qua Gateway."
    },
    "security-2fa": {
      kind: "handoff",
      title: "Security & 2FA",
      helper: "2FA policy đang là local handoff; chưa bật bắt buộc cho người dùng clinic.",
      nextScope: "Identity/OIDC security API sẽ quản lý 2FA enrollment, recovery code và backend token revoke."
    }
  };

  if (value === "clinic-info") {
    return {
      kind: "clinic-info",
      title: "Clinic info",
      helper: "Thông tin phòng khám đang đọc từ snapshot hiện tại; tenant info persistence là API scope sau."
    };
  }

  if (value === "working-hours") {
    return {
      kind: "working-hours",
      title: "Working hours weekly",
      helper: "Working-hours draft local active; tenant working-hours API vẫn là slice backend sau."
    };
  }

  if (value === "holiday-calendar") {
    return {
      kind: "holiday-calendar",
      title: "Holiday calendar",
      helper: "Holiday-calendar draft local active; tenant holiday calendar API vẫn là slice backend sau."
    };
  }

  if (value === "analytics-tracker") {
    return {
      kind: "analytics-tracker",
      title: "Analytics tracker",
      helper: "Analytics tracker draft local active; Website CMS analytics API và script publish validation vẫn là slice sau."
    };
  }

  return handoffContent[value] ?? {
    kind: "handoff",
    title: "Settings handoff",
    helper: "Section này chưa có API ổn định trong scope hiện tại.",
    nextScope: "Lead sẽ tách backend contract riêng trước khi nối persistence thật."
  };
}

export const clinicInfoFields: ClinicInfoField[] = [
  {
    id: "clinic-name",
    label: "Tên phòng khám",
    value: "Phòng khám Đa khoa Sài Gòn Q1",
    required: true
  },
  {
    id: "business-code",
    label: "Mã số doanh nghiệp",
    value: "0314123456"
  },
  {
    id: "primary-address",
    label: "Địa chỉ chính",
    value: "256 Trần Hưng Đạo, Phường Cô Giang, Q1, TP.HCM",
    required: true
  },
  {
    id: "hotline",
    label: "Hotline",
    value: "1900-XXXX"
  },
  {
    id: "contact-email",
    label: "Email liên hệ",
    value: "contact@clinicos.vn"
  }
];

export const workingHoursRows: WorkingHoursRow[] = [
  {
    id: "weekday",
    label: "Thứ 2 - Thứ 6",
    hours: "07:00 - 20:00",
    enabled: true
  },
  {
    id: "saturday",
    label: "Thứ 7",
    hours: "07:00 - 17:00",
    enabled: true
  },
  {
    id: "sunday",
    label: "Chủ nhật",
    hours: "08:00 - 12:00",
    enabled: true
  },
  {
    id: "emergency",
    label: "Cấp cứu",
    hours: "24/7",
    enabled: true
  }
];

export const holidayCalendarRows: HolidayCalendarRow[] = [
  {
    id: "tet",
    label: "Tết Nguyên đán",
    dateRange: "08/02 - 14/02",
    staffing: "Luân phiên theo khoa",
    enabled: true
  },
  {
    id: "liberation-day",
    label: "30/04 - 01/05",
    dateRange: "30/04 - 01/05",
    staffing: "Trực cấp cứu",
    enabled: true
  },
  {
    id: "national-day",
    label: "Quốc khánh",
    dateRange: "02/09",
    staffing: "Nghỉ khám thường",
    enabled: false
  }
];

export const analyticsTrackerFields: AnalyticsTrackerField[] = [
  {
    id: "measurement-id",
    label: "Measurement ID",
    value: "G-XXXXXXX",
    helper: "Chỉ lưu trong UI hiện tại; chưa inject script hay publish vào Website CMS."
  },
  {
    id: "consent-mode",
    label: "Consent mode",
    value: "required-before-track",
    helper: "Tracking chỉ nên bật sau khi có consent mode backend/publish validation."
  },
  {
    id: "publish-validation",
    label: "Publish validation",
    value: "required",
    helper: "Bật local guard để nhắc kiểm duyệt trước khi publish.",
    enabled: false
  }
];

export function createWorkingHoursDraft(rows: readonly WorkingHoursRow[]): WorkingHoursRow[] {
  return rows.map((row) => ({ ...row }));
}

export function createClinicInfoDraft(fields: readonly ClinicInfoField[]): ClinicInfoField[] {
  return fields.map((field) => ({ ...field }));
}

export function updateClinicInfoField(
  fields: readonly ClinicInfoField[],
  fieldId: string,
  value: string
): ClinicInfoField[] {
  return fields.map((field) => (field.id === fieldId ? { ...field, value } : { ...field }));
}

export function createHolidayCalendarDraft(rows: readonly HolidayCalendarRow[]): HolidayCalendarRow[] {
  return rows.map((row) => ({ ...row }));
}

export function toggleHolidayCalendarRow(rows: readonly HolidayCalendarRow[], rowId: string): HolidayCalendarRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}

export function createAnalyticsTrackerDraft(fields: readonly AnalyticsTrackerField[]): AnalyticsTrackerField[] {
  return fields.map((field) => ({ ...field }));
}

export function updateAnalyticsTrackerField(
  fields: readonly AnalyticsTrackerField[],
  fieldId: string,
  value: string
): AnalyticsTrackerField[] {
  return fields.map((field) => (field.id === fieldId ? { ...field, value } : { ...field }));
}

export function toggleAnalyticsTrackerFlag(
  fields: readonly AnalyticsTrackerField[],
  fieldId: string
): AnalyticsTrackerField[] {
  return fields.map((field) => (field.id === fieldId ? { ...field, enabled: !field.enabled } : { ...field }));
}

export function toggleWorkingHoursRow(rows: readonly WorkingHoursRow[], rowId: string): WorkingHoursRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}
