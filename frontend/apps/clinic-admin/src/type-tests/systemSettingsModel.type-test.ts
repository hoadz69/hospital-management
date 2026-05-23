import {
  analyticsTrackerFields,
  buildSystemSettingsSections,
  clinicInfoFields,
  createAnalyticsTrackerDraft,
  createClinicInfoDraft,
  createHolidayCalendarDraft,
  createIntegrationProviderDraft,
  createPaymentProviderDraft,
  createSecurityPolicyDraft,
  createWorkingHoursDraft,
  getSystemSettingsSectionContent,
  holidayCalendarRows,
  integrationProviderRows,
  paymentProviderRows,
  securityPolicyRows,
  toggleAnalyticsTrackerFlag,
  toggleHolidayCalendarRow,
  toggleIntegrationProvider,
  togglePaymentProvider,
  toggleSecurityPolicyItem,
  toggleWorkingHoursRow,
  updateAnalyticsTrackerField,
  type AnalyticsTrackerField,
  updateClinicInfoField,
  type ClinicInfoField,
  type HolidayCalendarRow,
  type IntegrationProviderRow,
  type PaymentProviderRow,
  type SecurityPolicyRow,
  type SystemSettingsSectionContent,
  type WorkingHoursRow,
  workingHoursRows
} from "../components/systemSettingsModel";

const clinicInfoDraft = createClinicInfoDraft(clinicInfoFields);
const updatedClinicInfoDraft = updateClinicInfoField(clinicInfoDraft, "hotline", "1900 6688");
const missingClinicInfoDraft = updateClinicInfoField(clinicInfoDraft, "missing-field", "ignored");
const holidayDraft = createHolidayCalendarDraft(holidayCalendarRows);
const toggledHolidayDraft = toggleHolidayCalendarRow(holidayDraft, "tet");
const missingHolidayToggleDraft = toggleHolidayCalendarRow(holidayDraft, "unknown-holiday");
const analyticsDraft = createAnalyticsTrackerDraft(analyticsTrackerFields);
const updatedAnalyticsDraft = updateAnalyticsTrackerField(analyticsDraft, "measurement-id", "G-CLINIC123");
const toggledAnalyticsDraft = toggleAnalyticsTrackerFlag(analyticsDraft, "publish-validation");
const missingAnalyticsDraft = updateAnalyticsTrackerField(analyticsDraft, "unknown-field", "ignored");
const integrationDraft = createIntegrationProviderDraft(integrationProviderRows);
const toggledIntegrationDraft = toggleIntegrationProvider(integrationDraft, "zalo-oa");
const missingIntegrationToggleDraft = toggleIntegrationProvider(integrationDraft, "unknown-provider");
const paymentDraft = createPaymentProviderDraft(paymentProviderRows);
const toggledPaymentDraft = togglePaymentProvider(paymentDraft, "vnpay");
const missingPaymentToggleDraft = togglePaymentProvider(paymentDraft, "unknown-provider");
const securityDraft = createSecurityPolicyDraft(securityPolicyRows);
const toggledSecurityDraft = toggleSecurityPolicyItem(securityDraft, "require-2fa");
const missingSecurityToggleDraft = toggleSecurityPolicyItem(securityDraft, "unknown-policy");
const draft = createWorkingHoursDraft(workingHoursRows);
const toggledDraft = toggleWorkingHoursRow(draft, "sunday");
const missingToggleDraft = toggleWorkingHoursRow(draft, "unknown-row");
const clinicInfoContent = getSystemSettingsSectionContent("clinic-info");
const holidayCalendarContent = getSystemSettingsSectionContent("holiday-calendar");
const analyticsTrackerContent = getSystemSettingsSectionContent("analytics-tracker");
const integrationsContent = getSystemSettingsSectionContent("integrations");
const paymentProviderContent = getSystemSettingsSectionContent("payment-provider");
const securityContent = getSystemSettingsSectionContent("security-2fa");
const domainDnsSection = buildSystemSettingsSections().find((section) => section.value === "domain-dns");

toggledDraft[0].enabled satisfies boolean;
toggledDraft[0].hours satisfies string;
integrationsContent satisfies SystemSettingsSectionContent;
clinicInfoDraft satisfies ClinicInfoField[];
holidayDraft satisfies HolidayCalendarRow[];
analyticsDraft satisfies AnalyticsTrackerField[];
integrationDraft satisfies IntegrationProviderRow[];
paymentDraft satisfies PaymentProviderRow[];
securityDraft satisfies SecurityPolicyRow[];

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(clinicInfoDraft !== clinicInfoFields, "Clinic-info draft must be a cloned array.");
assert(clinicInfoDraft[0] !== clinicInfoFields[0], "Clinic-info draft must clone each field row.");
assert(updatedClinicInfoDraft !== clinicInfoDraft, "Updating clinic info should return a new draft array.");
assert(updatedClinicInfoDraft.find((field) => field.id === "hotline")?.value === "1900 6688", "Clinic-info update should replace the selected field value.");
assert(clinicInfoDraft.find((field) => field.id === "hotline")?.value === "1900-XXXX", "Clinic-info update must not mutate the previous draft.");
assert(
  missingClinicInfoDraft.every((field, index) => field.value === clinicInfoDraft[index].value),
  "Updating an unknown clinic-info field should keep existing draft values."
);
assert(holidayDraft !== holidayCalendarRows, "Holiday-calendar draft must be a cloned array.");
assert(holidayDraft[0] !== holidayCalendarRows[0], "Holiday-calendar draft must clone each row.");
assert(holidayDraft[0].staffing === "Luân phiên theo khoa", "Holiday-calendar fixture should expose staffing context.");
assert(toggledHolidayDraft !== holidayDraft, "Toggling a holiday row should return a new draft array.");
assert(toggledHolidayDraft.find((row) => row.id === "tet")?.enabled === false, "Toggling Tet should disable the current draft row.");
assert(holidayDraft.find((row) => row.id === "tet")?.enabled === true, "Toggling holiday row must not mutate the previous draft.");
assert(
  missingHolidayToggleDraft.every((row, index) => row.enabled === holidayDraft[index].enabled),
  "Toggling an unknown holiday row should keep existing draft values."
);
assert(analyticsDraft !== analyticsTrackerFields, "Analytics tracker draft must be a cloned array.");
assert(analyticsDraft[0] !== analyticsTrackerFields[0], "Analytics tracker draft must clone each field.");
assert(updatedAnalyticsDraft.find((field) => field.id === "measurement-id")?.value === "G-CLINIC123", "Analytics tracker update should replace the selected field value.");
assert(analyticsDraft.find((field) => field.id === "measurement-id")?.value === "G-XXXXXXX", "Analytics tracker update must not mutate the previous draft.");
assert(toggledAnalyticsDraft.find((field) => field.id === "publish-validation")?.enabled === true, "Analytics tracker toggle should update boolean flags.");
assert(
  missingAnalyticsDraft.every((field, index) => field.value === analyticsDraft[index].value),
  "Updating an unknown analytics field should keep existing values."
);
assert(integrationDraft !== integrationProviderRows, "Integration provider draft must be a cloned array.");
assert(integrationDraft[0] !== integrationProviderRows[0], "Integration provider draft must clone each provider row.");
assert(integrationDraft[0].channel === "Zalo OA", "Integration provider fixture should identify the Zalo OA channel.");
assert(toggledIntegrationDraft !== integrationDraft, "Toggling an integration provider should return a new draft array.");
assert(toggledIntegrationDraft.find((row) => row.id === "zalo-oa")?.enabled === true, "Zalo OA toggle should update the current draft row.");
assert(integrationDraft.find((row) => row.id === "zalo-oa")?.enabled === false, "Toggling integration provider must not mutate the previous draft.");
assert(
  missingIntegrationToggleDraft.every((row, index) => row.enabled === integrationDraft[index].enabled),
  "Toggling an unknown integration provider should keep existing draft values."
);
assert(paymentDraft !== paymentProviderRows, "Payment provider draft must be a cloned array.");
assert(paymentDraft[0] !== paymentProviderRows[0], "Payment provider draft must clone each provider row.");
assert(paymentDraft[0].provider === "VNPay", "Payment provider fixture should expose the VNPay provider.");
assert(toggledPaymentDraft !== paymentDraft, "Toggling a payment provider should return a new draft array.");
assert(toggledPaymentDraft.find((row) => row.id === "vnpay")?.enabled === true, "VNPay toggle should update the current draft row.");
assert(paymentDraft.find((row) => row.id === "vnpay")?.enabled === false, "Toggling payment provider must not mutate the previous draft.");
assert(
  missingPaymentToggleDraft.every((row, index) => row.enabled === paymentDraft[index].enabled),
  "Toggling an unknown payment provider should keep existing draft values."
);
assert(securityDraft !== securityPolicyRows, "Security policy draft must be a cloned array.");
assert(securityDraft[0] !== securityPolicyRows[0], "Security policy draft must clone each policy row.");
assert(securityDraft[0].description.includes("2FA"), "Security policy fixture should explain 2FA behavior.");
assert(toggledSecurityDraft !== securityDraft, "Toggling a security policy should return a new draft array.");
assert(toggledSecurityDraft.find((row) => row.id === "require-2fa")?.enabled === true, "Require 2FA toggle should update the current draft row.");
assert(securityDraft.find((row) => row.id === "require-2fa")?.enabled === false, "Toggling security policy must not mutate the previous draft.");
assert(
  missingSecurityToggleDraft.every((row, index) => row.enabled === securityDraft[index].enabled),
  "Toggling an unknown security policy should keep existing draft values."
);
assert(draft !== workingHoursRows, "Working-hours draft must be a cloned array.");
assert(draft[2].enabled === true, "Sunday fixture should start enabled.");
assert(toggledDraft[2].enabled === false, "Toggling Sunday should update the current draft row.");
assert(draft[2].enabled === true, "Toggling a row must not mutate the original draft.");
assert(
  missingToggleDraft.length === draft.length &&
    missingToggleDraft.every((row: WorkingHoursRow, index: number) => row.enabled === draft[index].enabled),
  "Toggling an unknown row should keep the draft unchanged."
);
assert(clinicInfoContent.kind === "clinic-info", "Clinic info section should render the clinic info form content.");
assert(holidayCalendarContent.kind === "holiday-calendar", "Holiday calendar section should render local holiday rows.");
assert(analyticsTrackerContent.kind === "analytics-tracker", "Analytics tracker section should render local analytics fields.");
assert(integrationsContent.kind === "integrations", "Integrations should render local provider rows.");
assert(
  integrationsContent.title.includes("Integrations"),
  "Integrations content should identify the selected settings section."
);
assert(paymentProviderContent.kind === "payment-provider", "Payment provider section should render local provider rows.");
assert(domainDnsSection?.routePath === "/website/domains", "Domain & DNS should route to the production Domain Settings page.");
assert(securityContent.kind === "security-2fa", "Security section should render local 2FA policy rows.");
