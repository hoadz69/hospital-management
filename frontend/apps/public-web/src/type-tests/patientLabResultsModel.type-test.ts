import {
  createPatientLabNotificationDraft,
  createPatientLabResultPdfDraft,
  createPatientLabResultDraft,
  markPatientLabResultRead,
  type PatientLabNotificationDraft,
  type PatientLabResultPdfDraft,
  type PatientLabResultRow,
  patientLabResultsNotificationNote,
  patientLabResultRows
} from "../components/patientLabResultsModel";

const draft = createPatientLabResultDraft(patientLabResultRows);
const readDraft = markPatientLabResultRead(draft, "lab-cbc-20260510");
const missingReadDraft = markPatientLabResultRead(draft, "lab-missing");
const pdfDraft = createPatientLabResultPdfDraft(draft[0]);
const missingPdfDraft = createPatientLabResultPdfDraft(undefined);
const notificationDraft = createPatientLabNotificationDraft(draft[0], patientLabResultsNotificationNote);
const missingNotificationDraft = createPatientLabNotificationDraft(null, patientLabResultsNotificationNote);

draft[0].status satisfies "normal" | "abnormal" | "pending";
draft[0].values[0].label satisfies string;
pdfDraft satisfies PatientLabResultPdfDraft | null;
notificationDraft satisfies PatientLabNotificationDraft | null;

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
assert(pdfDraft?.resultId === "lab-cbc-20260510", "PDF draft should keep the selected result id.");
assert(pdfDraft?.fileName === "cong-thuc-mau-20260510.pdf", "PDF draft should build a stable file name.");
assert(pdfDraft?.values.length === draft[0].values.length, "PDF draft should include all visible result values.");
assert(pdfDraft?.values !== draft[0].values, "PDF draft should clone value rows.");
assert(missingPdfDraft === null, "Missing lab result should not create a PDF draft.");
assert(notificationDraft?.resultId === "lab-cbc-20260510", "Notification draft should keep selected result id.");
assert(notificationDraft?.resultName === "Cong thuc mau", "Notification draft should keep selected result name.");
assert(notificationDraft?.channels.join("/") === "SMS/App", "Notification draft should use patient portal channels.");
assert(notificationDraft?.note === patientLabResultsNotificationNote, "Notification draft should carry display note.");
assert(missingNotificationDraft === null, "Missing lab result should not create a notification draft.");
