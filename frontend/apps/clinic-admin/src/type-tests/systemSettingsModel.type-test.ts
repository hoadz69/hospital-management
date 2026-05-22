import {
  clinicInfoFields,
  createClinicInfoDraft,
  createHolidayCalendarDraft,
  createWorkingHoursDraft,
  getSystemSettingsSectionContent,
  holidayCalendarRows,
  toggleHolidayCalendarRow,
  toggleWorkingHoursRow,
  updateClinicInfoField,
  type ClinicInfoField,
  type HolidayCalendarRow,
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
const draft = createWorkingHoursDraft(workingHoursRows);
const toggledDraft = toggleWorkingHoursRow(draft, "sunday");
const missingToggleDraft = toggleWorkingHoursRow(draft, "unknown-row");
const clinicInfoContent = getSystemSettingsSectionContent("clinic-info");
const holidayCalendarContent = getSystemSettingsSectionContent("holiday-calendar");
const integrationsContent = getSystemSettingsSectionContent("integrations");
const securityContent = getSystemSettingsSectionContent("security-2fa");

toggledDraft[0].enabled satisfies boolean;
toggledDraft[0].hours satisfies string;
integrationsContent satisfies SystemSettingsSectionContent;
clinicInfoDraft satisfies ClinicInfoField[];
holidayDraft satisfies HolidayCalendarRow[];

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
assert(integrationsContent.kind === "handoff", "Integrations should render a local handoff panel.");
assert(
  integrationsContent.title.includes("Integrations"),
  "Integrations handoff content should identify the selected settings section."
);
assert(
  securityContent.kind === "handoff" && securityContent.nextScope.includes("2FA"),
  "Security section should explain that 2FA persistence is a future API scope."
);
