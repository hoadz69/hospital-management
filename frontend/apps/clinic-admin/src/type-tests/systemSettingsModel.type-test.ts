import {
  createWorkingHoursDraft,
  getSystemSettingsSectionContent,
  toggleWorkingHoursRow,
  type SystemSettingsSectionContent,
  type WorkingHoursRow,
  workingHoursRows
} from "../components/systemSettingsModel";

const draft = createWorkingHoursDraft(workingHoursRows);
const toggledDraft = toggleWorkingHoursRow(draft, "sunday");
const missingToggleDraft = toggleWorkingHoursRow(draft, "unknown-row");
const clinicInfoContent = getSystemSettingsSectionContent("clinic-info");
const integrationsContent = getSystemSettingsSectionContent("integrations");
const securityContent = getSystemSettingsSectionContent("security-2fa");

toggledDraft[0].enabled satisfies boolean;
toggledDraft[0].hours satisfies string;
integrationsContent satisfies SystemSettingsSectionContent;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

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
assert(integrationsContent.kind === "handoff", "Integrations should render a local handoff panel.");
assert(
  integrationsContent.title.includes("Integrations"),
  "Integrations handoff content should identify the selected settings section."
);
assert(
  securityContent.kind === "handoff" && securityContent.nextScope.includes("2FA"),
  "Security section should explain that 2FA persistence is a future API scope."
);
