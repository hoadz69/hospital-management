export type ClinicInfoSettings = {
  clinicName: string;
  taxCode: string;
  licenseNumber: string;
  address: string;
  hotline: string;
  contactEmail: string;
};

export type WorkingHoursDay = {
  id: string;
  label: string;
  hours: string;
  enabled: boolean;
};

export type HolidayCalendarEntry = {
  id: string;
  label: string;
  dateRange: string;
  staffing: string;
  enabled: boolean;
};

export type IntegrationToggle = {
  id: string;
  label: string;
  channel: string;
  helper: string;
  enabled: boolean;
};

export type PaymentProviderToggle = {
  id: string;
  label: string;
  provider: string;
  helper: string;
  enabled: boolean;
};

export type AnalyticsTrackerSettings = {
  gaMeasurementId: string;
  fbPixelId: string;
  consentBannerEnabled: boolean;
  anonymizeIp: boolean;
  publishValidationRequired?: boolean;
};

export type SecurityPolicyToggle = {
  id: string;
  label: string;
  description: string;
  enabled: boolean;
};

export type TenantSystemSettings = {
  tenantId: string;
  clinicInfo: ClinicInfoSettings;
  workingHours: WorkingHoursDay[];
  holidayCalendar: HolidayCalendarEntry[];
  integrations: IntegrationToggle[];
  paymentProviders: PaymentProviderToggle[];
  analyticsTracker: AnalyticsTrackerSettings;
  securityPolicies: SecurityPolicyToggle[];
  auditReason: string | null;
  updatedBy: string | null;
  updatedAtUtc: string;
  source: string;
};

export type UpsertTenantSystemSettingsRequest = {
  clinicInfo: ClinicInfoSettings;
  workingHours: WorkingHoursDay[];
  holidayCalendar: HolidayCalendarEntry[];
  integrations: IntegrationToggle[];
  paymentProviders: PaymentProviderToggle[];
  analyticsTracker: AnalyticsTrackerSettings;
  securityPolicies: SecurityPolicyToggle[];
  auditReason: string;
  updatedBy?: string | null;
};
