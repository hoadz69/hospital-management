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

export function createWorkingHoursDraft(rows: readonly WorkingHoursRow[]): WorkingHoursRow[] {
  return rows.map((row) => ({ ...row }));
}

export function toggleWorkingHoursRow(rows: readonly WorkingHoursRow[], rowId: string): WorkingHoursRow[] {
  return rows.map((row) => (row.id === rowId ? { ...row, enabled: !row.enabled } : { ...row }));
}
