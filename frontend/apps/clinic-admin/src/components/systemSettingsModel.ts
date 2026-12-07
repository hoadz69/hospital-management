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
    { value: "clinic-info", label: "Thông tin phòng khám", active: true },
    { value: "working-hours", label: "Giờ làm việc", active: false },
    { value: "holiday-calendar", label: "Lịch nghỉ lễ", active: false },
    { value: "notification-preferences", label: "Cài đặt thông báo", active: false, routePath: "/settings/notifications" },
    { value: "integrations", label: "Tích hợp (Zalo / SMS)", active: false },
    { value: "payment-provider", label: "Cổng thanh toán", active: false },
    { value: "domain-dns", label: "Tên miền & DNS", active: false, routePath: "/website/domains" },
    { value: "analytics-tracker", label: "Mã đo lường thống kê", active: false },
    { value: "security-2fa", label: "Bảo mật & 2FA", active: false }
  ];
}

export function getSystemSettingsSectionContent(value: SystemSettingsSectionValue): SystemSettingsSectionContent {
  const handoffContent: Partial<Record<SystemSettingsSectionValue, SystemSettingsSectionContent>> = {
    "domain-dns": {
      kind: "handoff",
      title: "Tên miền & DNS",
      helper: "Cấu hình tên miền riêng, bản ghi DNS và chứng chỉ SSL được quản lý tại mục Cài đặt Tên miền.",
      nextScope: "Mở trang Tên miền để đăng ký tên miền riêng và kiểm tra trạng thái SSL."
    },
  };

  if (value === "clinic-info") {
    return {
      kind: "clinic-info",
      title: "Thông tin phòng khám",
      helper: "Cập nhật thông tin định danh, giấy phép hoạt động và địa chỉ liên hệ của phòng khám."
    };
  }

  if (value === "working-hours") {
    return {
      kind: "working-hours",
      title: "Giờ làm việc hàng tuần",
      helper: "Cấu hình khung giờ tiếp nhận bệnh nhân theo các ngày trong tuần."
    };
  }

  if (value === "holiday-calendar") {
    return {
      kind: "holiday-calendar",
      title: "Lịch nghỉ lễ & trực",
      helper: "Quản lý lịch nghỉ lễ và phân công trực tại phòng khám."
    };
  }

  if (value === "analytics-tracker") {
    return {
      kind: "analytics-tracker",
      title: "Mã đo lường thống kê",
      helper: "Quản lý mã đo lường truy cập công khai trên website phòng khám."
    };
  }

  if (value === "integrations") {
    return {
      kind: "integrations",
      title: "Tích hợp gửi tin (Zalo / SMS)",
      helper: "Bật hoặc tắt các kênh gửi thông báo tự động tới bệnh nhân."
    };
  }

  if (value === "payment-provider") {
    return {
      kind: "payment-provider",
      title: "Cổng thanh toán",
      helper: "Quản lý các phương thức thanh toán áp dụng tại quầy và trực tuyến."
    };
  }

  if (value === "security-2fa") {
    return {
      kind: "security-2fa",
      title: "Bảo mật & Xác thực 2 lớp (2FA)",
      helper: "Thiết lập chính sách bảo vệ tài khoản và phiên đăng nhập của đội ngũ quản trị."
    };
  }

  return handoffContent[value] ?? {
    kind: "handoff",
    title: "Cài đặt mở rộng",
    helper: "Chọn một mục bên trái để xem và cập nhật cấu hình phòng khám.",
    nextScope: "Mọi thay đổi sẽ được lưu trực tiếp cho phòng khám hiện tại."
  };
}

export const clinicInfoFields: ClinicInfoField[] = [
  {
    id: "clinic-name",
    label: "Tên phòng khám",
    value: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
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
    value: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
    required: true
  },
  {
    id: "hotline",
    label: "Hotline",
    value: "1900 8668"
  },
  {
    id: "contact-email",
    label: "Email liên hệ",
    value: "lienhe@thucphamthuytrang.site"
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
    label: "Mã đo lường Google Analytics",
    value: "G-XXXXXXX",
    helper: "Mã theo dõi lưu lượng truy cập cho Website phòng khám."
  },
  {
    id: "consent-mode",
    label: "Chế độ đồng ý cookie",
    value: "Bắt buộc trước khi đo lường",
    helper: "Chỉ kích hoạt đo lường sau khi người dùng đồng ý chính sách bảo mật."
  },
  {
    id: "publish-validation",
    label: "Kiểm duyệt trước khi xuất bản",
    value: "Bắt buộc",
    helper: "Hiển thị cảnh báo rà soát cấu hình theo dõi trước khi xuất bản Website.",
    enabled: false
  }
];

export const integrationProviderRows: IntegrationProviderRow[] = [
  {
    id: "zalo-oa",
    label: "Zalo Official Account",
    channel: "Zalo OA",
    helper: "Gửi tin nhắn xác nhận và nhắc lịch hẹn khám qua Zalo OA phòng khám.",
    enabled: false
  },
  {
    id: "sms-gateway",
    label: "Cổng tin nhắn SMS",
    channel: "SMS",
    helper: "Gửi tin nhắn SMS thương hiệu xác nhận lịch hẹn và thông báo kết quả.",
    enabled: false
  },
  {
    id: "email-delivery",
    label: "Email giao dịch tự động",
    channel: "Email",
    helper: "Gửi email xác nhận đặt lịch, hóa đơn điện tử và hướng dẫn khám bệnh.",
    enabled: true
  }
];

export const paymentProviderRows: PaymentProviderRow[] = [
  {
    id: "vnpay",
    label: "Cổng thanh toán VNPay",
    provider: "VNPay",
    helper: "Cho phép bệnh nhân thanh toán viện phí qua QR và thẻ nội địa VNPay.",
    enabled: false
  },
  {
    id: "momo",
    label: "Ví điện tử MoMo",
    provider: "MoMo",
    helper: "Hỗ trợ thanh toán nhanh và đối soát giao dịch qua ví MoMo.",
    enabled: false
  },
  {
    id: "bank-transfer",
    label: "Chuyển khoản ngân hàng / VietQR",
    provider: "Ngân hàng",
    helper: "Thu ngân xác nhận chuyển khoản trực tiếp hoặc quét mã VietQR tại quầy.",
    enabled: true
  }
];

export const securityPolicyRows: SecurityPolicyRow[] = [
  {
    id: "require-2fa",
    label: "Bắt buộc xác thực 2 bước (2FA) cho Quản trị viên phòng khám",
    description: "Tăng cường bảo mật tài khoản quản trị và hồ sơ y tế bệnh nhân.",
    enabled: false
  },
  {
    id: "remember-device",
    label: "Ghi nhớ thiết bị tin cậy",
    description: "Cho phép duy trì phiên đăng nhập an toàn trên máy tính đã xác minh tại quầy.",
    enabled: true
  },
  {
    id: "recovery-code-review",
    label: "Nhắc rà soát mã khôi phục định kỳ",
    description: "Nhắc quản trị viên kiểm tra và cập nhật mã khôi phục tài khoản mỗi quý.",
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
