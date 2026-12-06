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
  channels: readonly ["SMS", "Ứng dụng"];
  note: string;
};

export const patientLabResultStatusLabels: Record<PatientLabResultStatus, string> = {
  normal: "Bình thường",
  abnormal: "Cần lưu ý",
  pending: "Đang chờ kết quả"
};

export const patientLabResultRows = [
  {
    id: "lab-cbc-20260510",
    name: "Công thức máu toàn phần",
    date: "10/05/2026",
    orderingDoctor: "BS.CKII Nguyễn Minh Khoa",
    status: "normal",
    unread: true,
    values: [
      { label: "Bạch cầu (WBC)", value: "6.2 G/L", reference: "4.0 – 10.0 G/L" },
      { label: "Hồng cầu (RBC)", value: "4.6 T/L", reference: "3.8 – 5.2 T/L" },
      { label: "Huyết sắc tố (Hemoglobin)", value: "132 g/L", reference: "120 – 160 g/L" }
    ],
    notes: "Các chỉ số huyết học nằm trong giới hạn bình thường. Tiếp tục duy trì chế độ sinh hoạt và tái khám định kỳ."
  },
  {
    id: "lab-glucose-20260402",
    name: "Đường huyết lúc đói & HbA1c",
    date: "02/04/2026",
    orderingDoctor: "ThS.BS Trần Bảo Ngọc",
    status: "abnormal",
    unread: false,
    values: [
      { label: "Glucose lúc đói", value: "7.1 mmol/L", reference: "3.9 – 5.6 mmol/L" },
      { label: "HbA1c", value: "6.4%", reference: "< 5.7%" }
    ],
    notes: "Chỉ số đường huyết cao hơn ngưỡng tham chiếu. Nên giảm tinh bột nhanh và tái khám Nội tiết theo lịch hẹn."
  },
  {
    id: "lab-lipid-20260518",
    name: "Bộ xét nghiệm mỡ máu",
    date: "18/05/2026",
    orderingDoctor: "BS.CKII Nguyễn Minh Khoa",
    status: "pending",
    unread: true,
    values: [
      { label: "Cholesterol toàn phần", value: "Đang xử lý", reference: "< 5.2 mmol/L" },
      { label: "Triglyceride", value: "Đang xử lý", reference: "< 1.7 mmol/L" }
    ],
    notes: "Phòng xét nghiệm đang hoàn tất đối chiếu và sẽ cập nhật kết quả ngay khi có."
  }
] as const satisfies readonly PatientLabResultRow[];

export const patientLabResultsNotificationNote = "Kết quả xét nghiệm mới sẽ được thông báo tự động qua SMS và Sổ khám bệnh";

export const patientLabResultUnavailableStatus =
  "Đang hiển thị kết quả xét nghiệm gần nhất trong Sổ khám bệnh của bạn.";

function cloneLabResult(row: PatientLabResultRow): PatientLabResultRow {
  return {
    ...row,
    values: row.values.map((value) => ({ ...value }))
  };
}

function buildLabResultPdfFileName(row: PatientLabResultRow): string {
  const dateSegment = row.date.split("/").reverse().join("");
  const nameSegment = row.name
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/Đ/g, "d")
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "");

  return `${nameSegment || "ket-qua-xet-nghiem"}-${dateSegment}.pdf`;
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
    channels: ["SMS", "Ứng dụng"],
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
