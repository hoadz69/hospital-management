import {
  createPatientLabResultDraft,
  markPatientLabResultRead,
  type PatientLabResultRow,
  patientLabResultRows
} from "../components/patientLabResultsModel";

const draft = createPatientLabResultDraft(patientLabResultRows);
const readDraft = markPatientLabResultRead(draft, "lab-cbc-20260510");
const missingReadDraft = markPatientLabResultRead(draft, "lab-missing");

draft[0].status satisfies "normal" | "abnormal" | "pending";
draft[0].values[0].label satisfies string;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

const readRow = readDraft.find((row: PatientLabResultRow) => row.id === "lab-cbc-20260510");
const originalRow = draft.find((row: PatientLabResultRow) => row.id === "lab-cbc-20260510");

assert(!Object.is(draft, patientLabResultRows), "Lab result draft should clone the fixture array.");
assert(draft[0] !== patientLabResultRows[0], "Lab result draft should clone rows.");
assert(draft[0].values !== patientLabResultRows[0].values, "Lab result draft should clone value arrays.");
assert(readRow?.unread === false, "Mark-read should clear unread flag for selected lab result.");
assert(originalRow?.unread === true, "Mark-read must not mutate the current draft source.");
assert(missingReadDraft.length === draft.length, "Unknown result id should keep row count.");
assert(
  missingReadDraft.every((row: PatientLabResultRow, index: number) => row.unread === draft[index].unread),
  "Unknown result id should keep unread flags unchanged."
);
