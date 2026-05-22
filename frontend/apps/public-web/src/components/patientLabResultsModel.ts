export type PatientLabResultStatus = "normal" | "abnormal" | "pending";

export type PatientLabResultValue = {
  label: string;
  value: string;
  reference: string;
};

export type PatientLabResultRow = {
  id: string;
  name: string;
  date: string;
  orderingDoctor: string;
  status: PatientLabResultStatus;
  unread: boolean;
  values: readonly PatientLabResultValue[];
  notes: string;
};

export type PatientLabResultPdfDraft = {
  resultId: string;
  title: string;
  fileName: string;
  date: string;
  orderingDoctor: string;
  values: PatientLabResultValue[];
  notes: string;
};

export type PatientLabNotificationDraft = {
  resultId: string;
  resultName: string;
  date: string;
  channels: readonly ["SMS", "App"];
  note: string;
};

export const patientLabResultStatusLabels: Record<PatientLabResultStatus, string> = {
  normal: "Binh thuong",
  abnormal: "Bat thuong",
  pending: "Cho ket qua"
};

export const patientLabResultRows = [
  {
    id: "lab-cbc-20260510",
    name: "Cong thuc mau",
    date: "10/05/2026",
    orderingDoctor: "BS. Le Ha",
    status: "normal",
    unread: true,
    values: [
      { label: "WBC", value: "6.2 G/L", reference: "4.0 - 10.0 G/L" },
      { label: "RBC", value: "4.6 T/L", reference: "3.8 - 5.2 T/L" },
      { label: "Hemoglobin", value: "132 g/L", reference: "120 - 160 g/L" }
    ],
    notes: "Cac chi so trong gioi han binh thuong. Tiep tuc theo doi dinh ky."
  },
  {
    id: "lab-glucose-20260402",
    name: "Duong huyet luc doi",
    date: "02/04/2026",
    orderingDoctor: "BS. Le Ha",
    status: "abnormal",
    unread: false,
    values: [
      { label: "Glucose", value: "7.1 mmol/L", reference: "3.9 - 5.6 mmol/L" },
      { label: "HbA1c", value: "6.4%", reference: "< 5.7%" }
    ],
    notes: "Chi so cao hon muc tham chieu. Nen tai kham noi tiet theo hen."
  },
  {
    id: "lab-lipid-20260518",
    name: "Mo mau",
    date: "18/05/2026",
    orderingDoctor: "BS. Nguyen Thanh Lan",
    status: "pending",
    unread: true,
    values: [
      { label: "Cholesterol", value: "Dang xu ly", reference: "< 5.2 mmol/L" },
      { label: "Triglyceride", value: "Dang xu ly", reference: "< 1.7 mmol/L" }
    ],
    notes: "Phong xet nghiem dang cap nhat ket qua cuoi."
  }
] as const satisfies readonly PatientLabResultRow[];

export const patientLabResultsNotificationNote = "Ket qua moi se thong bao qua SMS/app";

export const patientLabResultUnavailableStatus =
  "Dang cho patient-service lab result contract. Chua doc chi tiet that, ghi nhat ky PII, tai PDF hay dang ky thong bao.";

function cloneLabResult(row: PatientLabResultRow): PatientLabResultRow {
  return {
    ...row,
    values: row.values.map((value) => ({ ...value }))
  };
}

function buildLabResultPdfFileName(row: PatientLabResultRow): string {
  const dateSegment = row.date.split("/").reverse().join("");
  const nameSegment = row.name
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");

  return `${nameSegment || "lab-result"}-${dateSegment}.pdf`;
}

export function createPatientLabResultDraft(results: readonly PatientLabResultRow[]): PatientLabResultRow[] {
  return results.map(cloneLabResult);
}

export function createPatientLabResultPdfDraft(
  result: PatientLabResultRow | null | undefined
): PatientLabResultPdfDraft | null {
  if (!result) {
    return null;
  }

  return {
    resultId: result.id,
    title: result.name,
    fileName: buildLabResultPdfFileName(result),
    date: result.date,
    orderingDoctor: result.orderingDoctor,
    values: result.values.map((value) => ({ ...value })),
    notes: result.notes
  };
}

export function createPatientLabNotificationDraft(
  result: PatientLabResultRow | null | undefined,
  note: string
): PatientLabNotificationDraft | null {
  if (!result) {
    return null;
  }

  return {
    resultId: result.id,
    resultName: result.name,
    date: result.date,
    channels: ["SMS", "App"],
    note
  };
}

export function markPatientLabResultRead(
  results: readonly PatientLabResultRow[],
  resultId: string
): PatientLabResultRow[] {
  return results.map((row) => ({
    ...cloneLabResult(row),
    unread: row.id === resultId ? false : row.unread
  }));
}
