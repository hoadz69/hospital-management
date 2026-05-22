import {
  createWorkingHoursDraft,
  toggleWorkingHoursRow,
  type WorkingHoursRow,
  workingHoursRows
} from "../components/systemSettingsModel";

const draft = createWorkingHoursDraft(workingHoursRows);
const toggledDraft = toggleWorkingHoursRow(draft, "sunday");
const missingToggleDraft = toggleWorkingHoursRow(draft, "unknown-row");

toggledDraft[0].enabled satisfies boolean;
toggledDraft[0].hours satisfies string;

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
