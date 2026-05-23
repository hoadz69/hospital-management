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

export type IntegrationProviderRow = {
  id: string;
  label: string;
  channel: string;
  helper: string;
  enabled: boolean;
};

export type PaymentProviderRow = {
  id: string;
  label: string;
  provider: string;
  helper: string;
  enabled: boolean;
};

export type SecurityPolicyRow = {
  id: string;
  label: string;
  description: string;
  enabled: boolean;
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
      kind: "integrations";
      title: string;
      helper: string;
    }
  | {
      kind: "payment-provider";
      title: string;
      helper: string;
    }
  | {
      kind: "security-2fa";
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
    { value: "domain-dns", label: "Domain & DNS", active: false, routePath: "/website/domains" },
    { value: "analytics-tracker", label: "Analytics tracker", active: false },
    { value: "security-2fa", label: "Security & 2FA", active: false }
  ];
}

export function getSystemSettingsSectionContent(value: SystemSettingsSectionValue): SystemSettingsSectionContent {
  const handoffContent: Partial<Record<SystemSettingsSectionValue, SystemSettingsSectionContent>> = {
    "domain-dns": {
      kind: "handoff",
      title: "Domain & DNS",
      helper: "Domain Settings có route riêng cho DNS/SSL API-backed; section này chỉ giữ chỉ dẫn local.",
      nextScope: "Dùng Domain Settings để đăng ký domain, verify DNS và request SSL qua Gateway."
    },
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

  if (value === "integrations") {
    return {
      kind: "integrations",
      title: "Integrations (Zalo / SMS)",
      helper: "Integration provider draft local active; notification provider API, credential vault và test delivery vẫn là slice sau."
    };
  }

  if (value === "payment-provider") {
    return {
      kind: "payment-provider",
      title: "Payment provider",
      helper: "Payment provider draft local active; billing provider API, webhook secret, refund và reconciliation vẫn là slice sau."
    };
  }

  if (value === "security-2fa") {
    return {
      kind: "security-2fa",
      title: "Security & 2FA",
      helper: "Security policy draft local active; Identity/OIDC security API, enrollment và backend token revoke vẫn là slice sau."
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

export const integrationProviderRows: IntegrationProviderRow[] = [
  {
    id: "zalo-oa",
    label: "Zalo Official Account",
    channel: "Zalo OA",
    helper: "Chỉ bật/tắt trong draft local; chưa lưu OA credential hoặc gửi test message.",
    enabled: false
  },
  {
    id: "sms-gateway",
    label: "SMS gateway",
    channel: "SMS",
    helper: "Nhắc cấu hình provider sau; secret và sender id không được lưu trong UI.",
    enabled: false
  },
  {
    id: "email-delivery",
    label: "Transactional email",
    channel: "Email",
    helper: "Email delivery runtime vẫn phụ thuộc SMTP/provider config và password setup base URL.",
    enabled: true
  }
];

export const paymentProviderRows: PaymentProviderRow[] = [
  {
    id: "vnpay",
    label: "VNPay",
    provider: "VNPay",
    helper: "Chỉ bật/tắt trong draft local; chưa lưu merchant key hoặc webhook secret.",
    enabled: false
  },
  {
    id: "momo",
    label: "MoMo Business",
    provider: "MoMo",
    helper: "Nhắc provider contract sau; refund và reconciliation vẫn do Billing Service xử lý.",
    enabled: false
  },
  {
    id: "bank-transfer",
    label: "Chuyển khoản thủ công",
    provider: "Bank",
    helper: "Hiển thị tùy chọn vận hành local; chưa tạo payment intent hoặc đối soát tự động.",
    enabled: true
  }
];

export const securityPolicyRows: SecurityPolicyRow[] = [
  {
    id: "require-2fa",
    label: "Bắt buộc 2FA cho Clinic Admin",
    description: "2FA chỉ bật trong draft local; enrollment và recovery code vẫn chờ Identity/OIDC security API.",
    enabled: false
  },
  {
    id: "remember-device",
    label: "Ghi nhớ thiết bị tin cậy",
    description: "Chỉ mô phỏng policy trong UI; chưa tạo trusted-device token hoặc revoke backend session.",
    enabled: true
  },
  {
    id: "recovery-code-review",
    label: "Nhắc rà soát recovery code",
    description: "Nhắc vận hành local trước khi có recovery-code lifecycle thật từ Identity Service.",
    enabled: true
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

export function createIntegrationProviderDraft(rows: readonly IntegrationProviderRow[]): IntegrationProviderRow[] {
  return rows.map((row) => ({ ...row }));
}

export function toggleIntegrationProvider(
  rows: readonly IntegrationProviderRow[],
  rowId: string
): IntegrationProviderRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}

export function createPaymentProviderDraft(rows: readonly PaymentProviderRow[]): PaymentProviderRow[] {
  return rows.map((row) => ({ ...row }));
}

export function togglePaymentProvider(rows: readonly PaymentProviderRow[], rowId: string): PaymentProviderRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}

export function createSecurityPolicyDraft(rows: readonly SecurityPolicyRow[]): SecurityPolicyRow[] {
  return rows.map((row) => ({ ...row }));
}

export function toggleSecurityPolicyItem(rows: readonly SecurityPolicyRow[], rowId: string): SecurityPolicyRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}

export function toggleWorkingHoursRow(rows: readonly WorkingHoursRow[], rowId: string): WorkingHoursRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}
