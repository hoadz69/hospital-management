import {
  createOneOffScheduleDraft,
  oneOffScheduleRows,
  selectOneOffScheduleRow,
  type OneOffScheduleRow
} from "../components/doctorDirectoryModel";

const draft = createOneOffScheduleDraft(oneOffScheduleRows);
const selectedDraft = selectOneOffScheduleRow(draft, "override-2026-05-16");
const unknownDraft = selectOneOffScheduleRow(draft, "missing-override");

draft[0].label satisfies string;
draft[0].status satisfies "open" | "pending" | "blocked";
selectedDraft[0].selected satisfies boolean;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(draft !== oneOffScheduleRows, "One-off schedule draft must clone the source rows.");
assert(draft[0] !== oneOffScheduleRows[0], "One-off schedule draft must clone each row.");
assert(draft.some((row) => row.selected) === false, "One-off schedule rows should start unselected.");
assert(
  selectedDraft.find((row) => row.id === "override-2026-05-16")?.selected === true,
  "Selecting a one-off row should mark that row selected."
);
assert(
  selectedDraft.filter((row) => row.selected).length === 1,
  "Selecting a one-off row should keep a single selected row."
);
assert(
  draft.every((row: OneOffScheduleRow) => row.selected === false),
  "Selecting a one-off row must not mutate the previous draft."
);
assert(
  unknownDraft.every((row, index) => row.selected === draft[index].selected),
  "Selecting an unknown one-off row should leave selection unchanged."
);
