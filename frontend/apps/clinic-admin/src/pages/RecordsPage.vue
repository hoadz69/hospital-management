<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { useRoute } from "vue-router";
import {
  Activity,
  AlertTriangle,
  CheckCircle2,
  ChevronDown,
  ChevronUp,
  FileCheck2,
  HeartPulse,
  Lock,
  Paperclip,
  Pill,
  Plus,
  Save,
  Scale,
  ShieldCheck,
  Stethoscope,
  Thermometer,
  Trash2,
  Wind,
  X
} from "lucide-vue-next";
import type {
  ClinicalPrescriptionItem,
  ClinicalRecordAttachment,
  ClinicalRecordDetail,
  ClinicalRecordStatus,
  ClinicalRecordSummary,
  Patient
} from "@clinic-saas/shared-types";
import { EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import {
  calculateAgeVn,
  formatAllergyItems,
  formatDateTimeVn,
  getVietnameseNameInitials,
  normalizeDoctorDisplayName
} from "../utils/vietnameseName";
import { genderLabel } from "../components/patientDirectoryModel";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

type StructuredPrescriptionRow = {
  medicationName: string;
  route: string;
  morning: number;
  noon: number;
  afternoon: number;
  evening: number;
  durationDays: number;
  instructions: string;
};

type VitalsDraft = {
  bloodPressure: string;
  heartRate: string;
  temperature: string;
  spo2: string;
  weightKg: string;
  heightCm: string;
};

const ICD10_QUICK_CHIPS = [
  { code: "J30.4", label: "Viêm mũi dị ứng" },
  { code: "I10", label: "Tăng huyết áp" },
  { code: "E11", label: "Đái tháo đường týp 2" },
  { code: "K29", label: "Viêm dạ dày" }
] as const;

const ROUTE_OPTIONS = ["Uống", "Bôi ngoài da", "Xịt mũi", "Nhỏ mắt", "Tiêm"] as const;
const INSTRUCTION_CHIPS = ["Sau ăn", "Trước ăn", "Khi đau/sốt"] as const;

const route = useRoute();
const loading = ref(true);
const detailLoading = ref(false);
const saving = ref(false);
const errorMessage = ref("");
const recordsActionStatus = ref("");
const recordsActionError = ref("");

const patients = ref<Patient[]>([]);
const selectedPatientId = ref<string>("all");
const records = ref<ClinicalRecordSummary[]>([]);
const selectedRecordId = ref<string>("");
const activeRecord = ref<ClinicalRecordDetail | null>(null);

const assessmentDraft = ref("");
const planDraft = ref("");
const subjectiveDraft = ref("");
const objectiveDraft = ref("");
const visitSummaryDraft = ref("");
const doctorNameDraft = ref("");
const subjectiveExpanded = ref(false);
const objectiveExpanded = ref(false);

const amendmentMode = ref(false);
const amendmentReason = ref("");
const signReason = ref("Hoàn tất khám và ký xác nhận hồ sơ APSO");
const showSignBox = ref(false);

const showVitalsEditor = ref(false);
const vitals = ref<VitalsDraft>(buildEmptyVitals());

const showNewRecordForm = ref(false);
const newRecordForm = ref({
  patientId: "",
  visitSummary: "",
  doctorName: "BS. Nguyễn Thành Lan",
  visitDate: new Date().toISOString().slice(0, 16),
  assessmentText: "",
  planText: "",
  subjectiveText: "",
  objectiveText: ""
});

const showEprescribeModal = ref(false);
const eprescribeModalError = ref("");
const prescriptionDraft = ref<{
  prescribedBy: string;
  diagnosis: string;
  notes: string;
  rows: StructuredPrescriptionRow[];
}>({
  prescribedBy: "",
  diagnosis: "",
  notes: "",
  rows: [createEmptyPrescriptionRow()]
});

const showAttachmentForm = ref(false);
const attachmentForm = ref({
  fileName: "",
  contentType: "application/pdf",
  fileSizeBytes: 128000,
  storageKey: "",
  category: "diagnostic",
  uploadedBy: "BS. Phụ trách"
});
const previewedAttachment = ref<ClinicalRecordAttachment | null>(null);

const selectedFilterPatient = computed(() =>
  selectedPatientId.value !== "all"
    ? patients.value.find((patient) => patient.id === selectedPatientId.value) ?? null
    : null
);
const activePatient = computed(
  () =>
    patients.value.find((patient) => patient.id === activeRecord.value?.patientId) ??
    selectedFilterPatient.value ??
    null
);
const activePatientAllergies = computed(() => formatAllergyItems(activePatient.value));
const activePatientAgeGender = computed(() => {
  if (!activePatient.value) return "";
  const age = calculateAgeVn(activePatient.value.dateOfBirth);
  const gender = genderLabel(activePatient.value.gender);
  return age !== null ? `${age} tuổi · ${gender}` : gender;
});

const computedBmi = computed(() => {
  const w = Number.parseFloat(vitals.value.weightKg);
  const hCm = Number.parseFloat(vitals.value.heightCm);
  if (!Number.isFinite(w) || !Number.isFinite(hCm) || w <= 0 || hCm <= 0) {
    return null;
  }
  const hM = hCm / 100;
  return (w / (hM * hM)).toFixed(1);
});

const isSignedOrAmended = computed(
  () => activeRecord.value?.status === "signed" || activeRecord.value?.status === "amended"
);
const isApsoLocked = computed(() => isSignedOrAmended.value && !amendmentMode.value);

const validPreviewRows = computed(() =>
  prescriptionDraft.value.rows.filter((row) => row.medicationName.trim().length > 0)
);

const hasAnyVitalValue = computed(() => {
  const v = vitals.value;
  return Boolean(
    v.bloodPressure.trim() ||
      v.heartRate.trim() ||
      v.temperature.trim() ||
      v.spo2.trim() ||
      v.weightKg.trim() ||
      v.heightCm.trim()
  );
});

function buildEmptyVitals(): VitalsDraft {
  return {
    bloodPressure: "",
    heartRate: "",
    temperature: "",
    spo2: "",
    weightKg: "",
    heightCm: ""
  };
}

function parseVitalsFromObjective(text: string): VitalsDraft {
  const empty = buildEmptyVitals();
  if (!text) return empty;

  const bpMatch = /(?:HA|Huyết áp)[:\s]+(\d{2,3}\s*\/\s*\d{2,3})/i.exec(text);
  const hrMatch = /(?:Mạch|Nhịp tim)[:\s]+(\d{2,3})/i.exec(text);
  const tempMatch = /(?:Nhiệt độ|T)[:\s]+(\d{2}(?:[.,]\d)?)/i.exec(text);
  const spo2Match = /SpO2[:\s]+(\d{2,3})/i.exec(text);
  const weightMatch = /(?:Cân nặng|CN)[:\s]+(\d{2,3}(?:[.,]\d)?)/i.exec(text);
  const heightMatch = /(?:Chiều cao|CC)[:\s]+(\d{2,3})/i.exec(text);

  return {
    bloodPressure: bpMatch ? bpMatch[1]!.replace(/\s+/g, "") : "",
    heartRate: hrMatch ? hrMatch[1]! : "",
    temperature: tempMatch ? tempMatch[1]!.replace(",", ".") : "",
    spo2: spo2Match ? spo2Match[1]! : "",
    weightKg: weightMatch ? weightMatch[1]!.replace(",", ".") : "",
    heightCm: heightMatch ? heightMatch[1]! : ""
  };
}

function formatVitalsSummaryLine(): string {
  const parts: string[] = [];
  if (vitals.value.bloodPressure.trim()) parts.push(`HA ${vitals.value.bloodPressure.trim()} mmHg`);
  if (vitals.value.heartRate.trim()) parts.push(`Mạch ${vitals.value.heartRate.trim()} l/p`);
  if (vitals.value.temperature.trim()) parts.push(`Nhiệt độ ${vitals.value.temperature.trim()} °C`);
  if (vitals.value.spo2.trim()) parts.push(`SpO2 ${vitals.value.spo2.trim()}%`);
  if (vitals.value.weightKg.trim() || vitals.value.heightCm.trim()) {
    const bodyParts: string[] = [];
    if (vitals.value.weightKg.trim()) bodyParts.push(`Cân nặng ${vitals.value.weightKg.trim()} kg`);
    if (vitals.value.heightCm.trim()) bodyParts.push(`Chiều cao ${vitals.value.heightCm.trim()} cm`);
    const bmiText = computedBmi.value ? ` (BMI ${computedBmi.value})` : "";
    parts.push(`${bodyParts.join(" / ")}${bmiText}`);
  }
  return parts.length > 0 ? `Sinh hiệu: ${parts.join(" | ")}` : "";
}

function insertVitalsIntoObjective() {
  if (isApsoLocked.value) {
    recordsActionError.value = "Hồ sơ đã ký xác nhận. Bật chế độ Đính chính nếu muốn cập nhật mục O.";
    return;
  }
  const line = formatVitalsSummaryLine();
  if (!line) {
    recordsActionError.value = "Vui lòng nhập ít nhất một chỉ số sinh hiệu trước khi chèn vào mục O.";
    return;
  }
  const current = objectiveDraft.value.trim();
  if (/^Sinh hiệu:/i.test(current)) {
    const rest = current.split("\n").slice(1).join("\n").trim();
    objectiveDraft.value = rest ? `${line}\n${rest}` : line;
  } else {
    objectiveDraft.value = current ? `${line}\n${current}` : line;
  }
  objectiveExpanded.value = true;
  showVitalsEditor.value = false;
  recordsActionError.value = "";
  recordsActionStatus.value = "Đã chèn chỉ số sinh hiệu vào mục O — bấm 'Lưu bệnh án' để lưu trữ.";
}

function createEmptyPrescriptionRow(): StructuredPrescriptionRow {
  return {
    medicationName: "",
    route: "Uống",
    morning: 1,
    noon: 0,
    afternoon: 1,
    evening: 0,
    durationDays: 7,
    instructions: "Sau ăn"
  };
}

function calcRowTotalQuantity(row: StructuredPrescriptionRow): number {
  const perDay =
    Math.max(0, Number(row.morning) || 0) +
    Math.max(0, Number(row.noon) || 0) +
    Math.max(0, Number(row.afternoon) || 0) +
    Math.max(0, Number(row.evening) || 0);
  const days = Math.max(1, Number(row.durationDays) || 1);
  return Math.round(perDay * days * 10) / 10;
}

function formatRowScheduleSummary(row: StructuredPrescriptionRow): string {
  const parts: string[] = [];
  if (Number(row.morning) > 0) parts.push(`Sáng ${row.morning}`);
  if (Number(row.noon) > 0) parts.push(`Trưa ${row.noon}`);
  if (Number(row.afternoon) > 0) parts.push(`Chiều ${row.afternoon}`);
  if (Number(row.evening) > 0) parts.push(`Tối ${row.evening}`);
  return parts.length > 0 ? parts.join(", ") : "Theo chỉ định bác sĩ";
}

function appendInstructionChip(row: StructuredPrescriptionRow, chip: string) {
  const current = row.instructions.trim();
  if (!current) {
    row.instructions = chip;
    return;
  }
  if (current.toLowerCase().includes(chip.toLowerCase())) {
    return;
  }
  row.instructions = `${current}, ${chip.toLowerCase()}`;
}

function appendIcd10Chip(code: string, label: string) {
  if (isApsoLocked.value) return;
  const entry = `${code} — ${label}`;
  const current = assessmentDraft.value.trim();
  if (current.includes(code)) return;
  assessmentDraft.value = current ? `${current}\n${entry}` : entry;
}

function recordStatusLabel(status: ClinicalRecordStatus): string {
  const labels: Record<ClinicalRecordStatus, string> = {
    draft: "Bản nháp",
    in_review: "Chờ duyệt",
    signed: "Đã ký duyệt",
    amended: "Đã đính chính"
  };
  return labels[status];
}

function recordStatusTone(status: ClinicalRecordStatus): PillTone {
  const tones: Record<ClinicalRecordStatus, PillTone> = {
    draft: "neutral",
    in_review: "warning",
    signed: "success",
    amended: "info"
  };
  return tones[status];
}

function categoryAttachmentLabel(category: string): string {
  const map: Record<string, string> = {
    diagnostic: "Chẩn đoán",
    imaging: "Hình ảnh / Siêu âm",
    laboratory: "Xét nghiệm",
    other: "Khác"
  };
  return map[category] ?? category;
}

function syncDraftsFromDetail(detail: ClinicalRecordDetail | null) {
  amendmentMode.value = false;
  amendmentReason.value = "";
  showSignBox.value = false;
  showVitalsEditor.value = false;
  previewedAttachment.value = detail?.attachments[0] ?? null;

  if (!detail) {
    assessmentDraft.value = "";
    planDraft.value = "";
    subjectiveDraft.value = "";
    objectiveDraft.value = "";
    visitSummaryDraft.value = "";
    doctorNameDraft.value = "";
    vitals.value = buildEmptyVitals();
    return;
  }

  assessmentDraft.value = detail.assessmentText;
  planDraft.value = detail.planText;
  subjectiveDraft.value = detail.subjectiveText;
  objectiveDraft.value = detail.objectiveText;
  visitSummaryDraft.value = detail.visitSummary;
  doctorNameDraft.value = detail.doctorName;
  vitals.value = parseVitalsFromObjective(detail.objectiveText);
  prescriptionDraft.value.prescribedBy = normalizeDoctorDisplayName(detail.doctorName);
  prescriptionDraft.value.diagnosis = detail.assessmentText.slice(0, 140);
}

async function loadRecordDetail(recordId: string) {
  if (!recordId) {
    activeRecord.value = null;
    syncDraftsFromDetail(null);
    return;
  }

  detailLoading.value = true;
  recordsActionError.value = "";
  try {
    const result = await clinicOperationsClient.getClinicalRecord(recordId);
    activeRecord.value = result.items;
    syncDraftsFromDetail(result.items);
  } catch (error) {
    recordsActionError.value =
      error instanceof Error ? error.message : "Không tải được chi tiết hồ sơ khám.";
  } finally {
    detailLoading.value = false;
  }
}

async function loadRecordsForSelection(preferredRecordId?: string) {
  const query = selectedPatientId.value !== "all" ? { patientId: selectedPatientId.value } : undefined;
  const result = await clinicOperationsClient.listClinicalRecords(query);
  records.value = result.items;

  const targetId =
    preferredRecordId && result.items.some((item) => item.id === preferredRecordId)
      ? preferredRecordId
      : result.items[0]?.id ?? "";

  selectedRecordId.value = targetId;
  await loadRecordDetail(targetId);
}

function getRoutePatientId(): string | null {
  const raw = route.query.patientId;
  if (typeof raw === "string" && raw.trim()) {
    return raw.trim();
  }
  return null;
}

async function initializePage() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const requestedPatientId = getRoutePatientId();
    const patientsResult = await clinicOperationsClient.listPatients();
    patients.value = patientsResult.items;

    const validRequestedPatient =
      requestedPatientId && patientsResult.items.some((patient) => patient.id === requestedPatientId)
        ? requestedPatientId
        : null;

    if (validRequestedPatient) {
      selectedPatientId.value = validRequestedPatient;
      newRecordForm.value.patientId = validRequestedPatient;
    } else if (patientsResult.items.length > 0 && !newRecordForm.value.patientId) {
      newRecordForm.value.patientId = patientsResult.items[0]!.id;
    }

    const recordQuery = selectedPatientId.value !== "all" ? { patientId: selectedPatientId.value } : undefined;
    const recordsResult = await clinicOperationsClient.listClinicalRecords(recordQuery);
    records.value = recordsResult.items;

    const firstRecordId = recordsResult.items[0]?.id ?? "";
    selectedRecordId.value = firstRecordId;
    if (firstRecordId) {
      await loadRecordDetail(firstRecordId);
    } else {
      activeRecord.value = null;
      syncDraftsFromDetail(null);
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu bệnh án điện tử.";
  } finally {
    loading.value = false;
  }
}

watch(
  () => route.query.patientId,
  (nextPatientId) => {
    if (loading.value) return;
    if (typeof nextPatientId === "string" && nextPatientId.trim()) {
      const normalizedId = nextPatientId.trim();
      if (selectedPatientId.value !== normalizedId) {
        selectedPatientId.value = normalizedId;
        newRecordForm.value.patientId = normalizedId;
        void loadRecordsForSelection();
      }
    }
  }
);

async function handlePatientFilterChange() {
  recordsActionStatus.value = "";
  recordsActionError.value = "";
  if (selectedPatientId.value !== "all") {
    newRecordForm.value.patientId = selectedPatientId.value;
  }
  await loadRecordsForSelection();
}

async function handleRecordSelectChange() {
  recordsActionStatus.value = "";
  recordsActionError.value = "";
  await loadRecordDetail(selectedRecordId.value);
}

function openCreateRecordForPatient(patientId?: string) {
  showNewRecordForm.value = true;
  recordsActionError.value = "";
  if (patientId) {
    newRecordForm.value.patientId = patientId;
  } else if (selectedPatientId.value !== "all") {
    newRecordForm.value.patientId = selectedPatientId.value;
  } else if (patients.value[0]) {
    newRecordForm.value.patientId = patients.value[0].id;
  }
}

function openCreateRecordForm() {
  showNewRecordForm.value = !showNewRecordForm.value;
  recordsActionError.value = "";
  if (showNewRecordForm.value) {
    if (selectedPatientId.value !== "all") {
      newRecordForm.value.patientId = selectedPatientId.value;
    } else if (!newRecordForm.value.patientId && patients.value[0]) {
      newRecordForm.value.patientId = patients.value[0].id;
    }
  }
}

async function submitNewRecord() {
  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (!newRecordForm.value.patientId) {
    recordsActionError.value = "Vui lòng chọn bệnh nhân trước khi tạo lần khám.";
    return;
  }
  if (!newRecordForm.value.visitSummary.trim() || !newRecordForm.value.doctorName.trim()) {
    recordsActionError.value = "Vui lòng nhập tóm tắt lần khám và bác sĩ phụ trách.";
    return;
  }

  saving.value = true;
  try {
    const isoVisitDate = newRecordForm.value.visitDate
      ? new Date(newRecordForm.value.visitDate).toISOString()
      : new Date().toISOString();
    const created = await clinicOperationsClient.createClinicalRecord({
      patientId: newRecordForm.value.patientId,
      visitSummary: newRecordForm.value.visitSummary.trim(),
      doctorName: newRecordForm.value.doctorName.trim(),
      visitDate: isoVisitDate,
      status: "draft",
      assessmentText: newRecordForm.value.assessmentText.trim(),
      planText: newRecordForm.value.planText.trim(),
      subjectiveText: newRecordForm.value.subjectiveText.trim(),
      objectiveText: newRecordForm.value.objectiveText.trim(),
      auditReason: "clinic-admin.records.create"
    });
    showNewRecordForm.value = false;
    newRecordForm.value.visitSummary = "";
    newRecordForm.value.assessmentText = "";
    newRecordForm.value.planText = "";
    newRecordForm.value.subjectiveText = "";
    newRecordForm.value.objectiveText = "";
    recordsActionStatus.value = `Đã tạo hồ sơ khám ${created.items.visitCode || created.items.id}.`;
    await loadRecordsForSelection(created.items.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không tạo được hồ sơ khám.";
  } finally {
    saving.value = false;
  }
}

async function saveApsoSections() {
  if (!activeRecord.value) return;

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (isSignedOrAmended.value && !amendmentMode.value) {
    recordsActionError.value = "Hồ sơ đã ký xác nhận: vui lòng bật chế độ Đính chính và nhập lý do.";
    return;
  }
  if (isSignedOrAmended.value && amendmentMode.value && !amendmentReason.value.trim()) {
    recordsActionError.value = "Vui lòng nhập lý do đính chính khi cập nhật hồ sơ đã ký.";
    return;
  }

  saving.value = true;
  try {
    const updated = await clinicOperationsClient.updateClinicalRecord(activeRecord.value.id, {
      visitSummary: visitSummaryDraft.value.trim() || activeRecord.value.visitSummary,
      doctorName: doctorNameDraft.value.trim() || activeRecord.value.doctorName,
      visitDate: activeRecord.value.visitDate,
      assessmentText: assessmentDraft.value,
      planText: planDraft.value,
      subjectiveText: subjectiveDraft.value,
      objectiveText: objectiveDraft.value,
      isAmendment: isSignedOrAmended.value && amendmentMode.value,
      auditReason:
        isSignedOrAmended.value && amendmentMode.value
          ? amendmentReason.value.trim()
          : "clinic-admin.records.update_apso"
    });
    activeRecord.value = updated.items;
    syncDraftsFromDetail(updated.items);
    recordsActionStatus.value =
      updated.items.status === "amended"
        ? "Đã lưu bản đính chính hồ sơ thành công."
        : "Đã lưu nội dung bệnh án APSO thành công.";
    await loadRecordsForSelection(updated.items.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không lưu được nội dung bệnh án.";
  } finally {
    saving.value = false;
  }
}

async function submitSignRecord() {
  if (!activeRecord.value) return;

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (!signReason.value.trim()) {
    recordsActionError.value = "Vui lòng nhập lý do ký xác nhận hồ sơ.";
    return;
  }

  saving.value = true;
  try {
    const signed = await clinicOperationsClient.signClinicalRecord(activeRecord.value.id, {
      signedBy: doctorNameDraft.value.trim() || activeRecord.value.doctorName,
      auditReason: signReason.value.trim()
    });
    activeRecord.value = signed.items;
    syncDraftsFromDetail(signed.items);
    recordsActionStatus.value = `Đã ký duyệt & hoàn tất hồ sơ khám bởi ${normalizeDoctorDisplayName(signed.items.signedBy ?? "Bác sĩ")}.`;
    await loadRecordsForSelection(signed.items.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không ký duyệt được hồ sơ.";
  } finally {
    saving.value = false;
  }
}

function openEprescribeModal() {
  if (!activeRecord.value) return;
  eprescribeModalError.value = "";
  prescriptionDraft.value.prescribedBy = normalizeDoctorDisplayName(activeRecord.value.doctorName);
  prescriptionDraft.value.diagnosis = assessmentDraft.value.trim().slice(0, 140);
  if (prescriptionDraft.value.rows.length === 0) {
    prescriptionDraft.value.rows = [createEmptyPrescriptionRow()];
  }
  showEprescribeModal.value = true;
}

function closeEprescribeModal() {
  if (saving.value) return;
  showEprescribeModal.value = false;
  eprescribeModalError.value = "";
}

function addPrescriptionRow() {
  prescriptionDraft.value.rows.push(createEmptyPrescriptionRow());
}

function removePrescriptionRow(index: number) {
  if (prescriptionDraft.value.rows.length <= 1) return;
  prescriptionDraft.value.rows.splice(index, 1);
}

async function submitPrescription() {
  if (!activeRecord.value) return;

  eprescribeModalError.value = "";
  recordsActionStatus.value = "";
  const validRows = prescriptionDraft.value.rows.filter((row) => row.medicationName.trim() !== "");
  if (!prescriptionDraft.value.prescribedBy.trim() || validRows.length === 0) {
    eprescribeModalError.value = "Vui lòng nhập bác sĩ kê đơn và ít nhất 1 thuốc hợp lệ.";
    return;
  }

  const mappedItems: ClinicalPrescriptionItem[] = validRows.map((row) => {
    const total = calcRowTotalQuantity(row);
    const scheduleText = formatRowScheduleSummary(row);
    const durationDays = Math.max(1, Number(row.durationDays) || 1);
    const instructionsParts = [row.route, row.instructions.trim()].filter(Boolean);

    return {
      medicationName: row.medicationName.trim(),
      dosage: total > 0 ? `Tổng ${total} (${row.route})` : row.route,
      frequency: scheduleText,
      durationDays,
      instructions: instructionsParts.join(" · ")
    };
  });

  saving.value = true;
  try {
    await clinicOperationsClient.createClinicalPrescription(activeRecord.value.id, {
      prescribedBy: prescriptionDraft.value.prescribedBy.trim(),
      diagnosis: prescriptionDraft.value.diagnosis.trim(),
      notes: prescriptionDraft.value.notes.trim(),
      status: "active",
      items: mappedItems,
      auditReason: "clinic-admin.records.eprescribe"
    });
    showEprescribeModal.value = false;
    prescriptionDraft.value.rows = [createEmptyPrescriptionRow()];
    prescriptionDraft.value.notes = "";
    recordsActionStatus.value = `Đã lưu đơn thuốc điện tử (${mappedItems.length} loại thuốc) cho lần khám.`;
    await loadRecordDetail(activeRecord.value.id);
  } catch (error) {
    eprescribeModalError.value = error instanceof Error ? error.message : "Không lưu được đơn thuốc.";
  } finally {
    saving.value = false;
  }
}

async function submitAttachment() {
  if (!activeRecord.value) return;

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (!attachmentForm.value.fileName.trim()) {
    recordsActionError.value = "Vui lòng nhập tên tệp đính kèm.";
    return;
  }

  saving.value = true;
  try {
    const fileName = attachmentForm.value.fileName.trim();
    const storageKey =
      attachmentForm.value.storageKey.trim() ||
      `tenants/${activeRecord.value.tenantId}/records/${activeRecord.value.id}/${fileName}`;
    const created = await clinicOperationsClient.createClinicalRecordAttachment(activeRecord.value.id, {
      fileName,
      contentType: attachmentForm.value.contentType.trim() || "application/pdf",
      fileSizeBytes: Math.max(1, Number(attachmentForm.value.fileSizeBytes) || 1024),
      storageKey,
      category: attachmentForm.value.category.trim() || "diagnostic",
      uploadedBy: attachmentForm.value.uploadedBy.trim() || activeRecord.value.doctorName,
      auditReason: "clinic-admin.records.attachment_add"
    });
    showAttachmentForm.value = false;
    attachmentForm.value.fileName = "";
    attachmentForm.value.storageKey = "";
    previewedAttachment.value = created.items;
    recordsActionStatus.value = `Đã đính kèm tài liệu ${created.items.fileName} vào hồ sơ khám.`;
    await loadRecordDetail(activeRecord.value.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không lưu được tài liệu đính kèm.";
  } finally {
    saving.value = false;
  }
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

function handleWindowKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && showEprescribeModal.value) {
    closeEprescribeModal();
  }
}

onMounted(() => {
  void initializePage();
  window.addEventListener("keydown", handleWindowKeydown);
});

onUnmounted(() => {
  window.removeEventListener("keydown", handleWindowKeydown);
});
</script>

<template>
  <section class="records-page">
    <!-- Toolbar chọn bệnh nhân & lần khám -->
    <header class="records-toolbar" aria-label="Chọn bệnh nhân và lần khám">
      <div class="toolbar-selects">
        <label class="toolbar-field">
          <span>Bệnh nhân</span>
          <div class="select-wrap">
            <select v-model="selectedPatientId" @change="handlePatientFilterChange">
              <option value="all">Tất cả bệnh nhân ({{ patients.length }})</option>
              <option v-for="patient in patients" :key="patient.id" :value="patient.id">
                {{ patient.fullName }} · {{ patient.phone || "Chưa có SĐT" }}
              </option>
            </select>
            <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
          </div>
        </label>

        <label class="toolbar-field">
          <span>Lần khám / Bệnh án APSO</span>
          <div class="select-wrap">
            <select v-model="selectedRecordId" :disabled="records.length === 0" @change="handleRecordSelectChange">
              <option v-if="records.length === 0" value="">Chưa có hồ sơ khám</option>
              <option v-for="record in records" :key="record.id" :value="record.id">
                {{ record.visitCode || record.id.slice(0, 8) }} · {{ record.patientName }} · {{ record.visitSummary }}
              </option>
            </select>
            <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
          </div>
        </label>
      </div>

      <div class="toolbar-actions">
        <button type="button" class="btn-primary-teal" @click="openCreateRecordForm">
          <Plus :size="16" :stroke-width="2.2" aria-hidden="true" />
          <span>{{ showNewRecordForm ? "Đóng biểu mẫu" : "Tạo lần khám mới" }}</span>
        </button>
      </div>
    </header>

    <!-- Biểu mẫu tạo lần khám mới -->
    <section v-if="showNewRecordForm" class="records-form-card" aria-labelledby="new-record-title">
      <div class="form-card-header">
        <div>
          <h2 id="new-record-title">Tạo lần khám bệnh án APSO mới</h2>
          <p>Khởi tạo lượt khám mới để ghi nhận đánh giá lâm sàng và kê đơn điện tử.</p>
        </div>
        <button type="button" class="btn-secondary-outline btn-sm" @click="showNewRecordForm = false">
          Hủy bỏ
        </button>
      </div>

      <div class="form-grid-3">
        <label class="form-field">
          <span>Bệnh nhân *</span>
          <div class="select-wrap">
            <select v-model="newRecordForm.patientId">
              <option v-for="patient in patients" :key="patient.id" :value="patient.id">
                {{ patient.fullName }}
              </option>
            </select>
            <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
          </div>
        </label>
        <label class="form-field">
          <span>Bác sĩ phụ trách *</span>
          <input v-model="newRecordForm.doctorName" type="text" placeholder="BS. Nguyễn Thành Lan" />
        </label>
        <label class="form-field">
          <span>Ngày giờ khám</span>
          <input v-model="newRecordForm.visitDate" type="datetime-local" />
        </label>
      </div>

      <label class="form-field">
        <span>Tóm tắt lần khám *</span>
        <input v-model="newRecordForm.visitSummary" type="text" placeholder="Khám tim mạch định kỳ · Tái khám..." />
      </label>

      <div class="form-grid-2">
        <label class="form-field">
          <span>A — Đánh giá & Chẩn đoán</span>
          <textarea v-model="newRecordForm.assessmentText" rows="3" placeholder="Đánh giá lâm sàng và chẩn đoán..." />
        </label>
        <label class="form-field">
          <span>P — Kế hoạch điều trị</span>
          <textarea v-model="newRecordForm.planText" rows="3" placeholder="Phác đồ điều trị, hẹn tái khám..." />
        </label>
        <label class="form-field">
          <span>S — Triệu chứng chủ quan</span>
          <textarea v-model="newRecordForm.subjectiveText" rows="2" placeholder="Lời kể bệnh nhân..." />
        </label>
        <label class="form-field">
          <span>O — Khám lâm sàng & Cận lâm sàng</span>
          <textarea v-model="newRecordForm.objectiveText" rows="2" placeholder="Sinh hiệu, kết quả cận lâm sàng..." />
        </label>
      </div>

      <div class="form-actions">
        <button type="button" class="btn-primary-teal" :disabled="saving" @click="submitNewRecord">
          <Save :size="15" aria-hidden="true" />
          <span>{{ saving ? "Đang tạo..." : "Lưu lần khám mới" }}</span>
        </button>
      </div>
    </section>

    <StatePanel
      v-if="loading || detailLoading"
      title="Đang tải bệnh án điện tử..."
      description="Đang đồng bộ dữ liệu hồ sơ khám bệnh APSO."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được hồ sơ khám"
      :description="errorMessage"
      tone="danger"
    />

    <section v-else-if="!activeRecord" class="empty-record-panel">
      <EmptyState
        :label="
          selectedFilterPatient
            ? `Chưa có lần khám nào cho ${selectedFilterPatient.fullName}`
            : 'Chưa có hồ sơ khám APSO'
        "
        :helper="
          selectedFilterPatient
            ? 'Bấm nút bên dưới để tạo lần khám mới và bắt đầu ghi bệnh án APSO cho bệnh nhân này.'
            : 'Chọn bệnh nhân khác hoặc bấm Tạo lần khám mới để bắt đầu ghi bệnh án.'
        "
      />
      <div class="empty-record-action">
        <button
          type="button"
          class="btn-primary-teal"
          @click="openCreateRecordForPatient(selectedFilterPatient?.id)"
        >
          <Plus :size="16" aria-hidden="true" />
          <span>
            {{
              selectedFilterPatient
                ? `Tạo lần khám cho ${selectedFilterPatient.fullName}`
                : "Tạo lần khám mới"
            }}
          </span>
        </button>
      </div>
    </section>

    <template v-else>
      <!-- Clinical Context Header: 3 tầng (Thông tin BN + Dị ứng + Thanh Sinh hiệu) -->
      <section class="clinical-context-card" aria-label="Bối cảnh lâm sàng bệnh nhân">
        <!-- Tầng 1: Định danh bệnh nhân & lần khám -->
        <div class="context-tier-1">
          <div class="context-patient-block">
            <span class="patient-avatar" aria-hidden="true">
              {{ getVietnameseNameInitials(activeRecord.patientName) }}
            </span>
            <div class="context-patient-copy">
              <div class="context-name-line">
                <h2>{{ activeRecord.patientName }}</h2>
                <span v-if="activePatientAgeGender" class="context-sub-pill">
                  {{ activePatientAgeGender }}
                </span>
                <StatusPill
                  :label="recordStatusLabel(activeRecord.status)"
                  :tone="recordStatusTone(activeRecord.status)"
                  dot
                />
              </div>
              <p class="context-visit-summary">{{ activeRecord.visitSummary }}</p>
              <div class="context-meta-row tabular-num">
                <span>Mã lượt: <strong>{{ activeRecord.visitCode || activeRecord.id.slice(0, 8) }}</strong></span>
                <span>·</span>
                <span>{{ formatDateTimeVn(activeRecord.visitDate) }}</span>
                <span>·</span>
                <span class="doctor-meta-inline">
                  <Stethoscope :size="13" aria-hidden="true" />
                  {{ normalizeDoctorDisplayName(activeRecord.doctorName) }}
                </span>
              </div>
              <p v-if="activeRecord.signedBy" class="signed-meta tabular-num">
                <FileCheck2 :size="13" aria-hidden="true" />
                Đã ký duyệt bởi {{ normalizeDoctorDisplayName(activeRecord.signedBy) }} lúc
                {{ formatDateTimeVn(activeRecord.signedAtUtc) }}
              </p>
            </div>
          </div>
        </div>

        <!-- Tầng 2: Dải Cảnh báo Dị ứng -->
        <div
          v-if="activePatientAllergies.length > 0"
          class="context-allergy-strip context-allergy-strip--danger"
          role="alert"
        >
          <AlertTriangle :size="16" class="allergy-icon" aria-hidden="true" />
          <div class="allergy-strip-copy">
            <strong>Cảnh báo dị ứng:</strong>
            <span v-for="item in activePatientAllergies" :key="item.key" class="allergy-tag">
              {{ item.label }}: <b>{{ item.value }}</b>
            </span>
          </div>
        </div>
        <div v-else class="context-allergy-strip context-allergy-strip--safe">
          <ShieldCheck :size="16" class="allergy-icon" aria-hidden="true" />
          <span>Chưa ghi nhận dị ứng thuốc, thực phẩm hoặc môi trường trong hồ sơ bệnh nhân.</span>
        </div>

        <!-- Tầng 3: Thanh Sinh hiệu (Vitals Strip) -->
        <div class="vitals-section">
          <div class="vitals-head">
            <span class="vitals-title">Chỉ số sinh hiệu</span>
            <button
              type="button"
              class="vitals-edit-btn"
              @click="showVitalsEditor = !showVitalsEditor"
            >
              {{ showVitalsEditor ? "Đóng nhập sinh hiệu" : "Cập nhật sinh hiệu" }}
            </button>
          </div>

          <div class="vitals-grid tabular-num">
            <div class="vital-tile">
              <span class="vital-label"><HeartPulse :size="14" aria-hidden="true" /> Huyết áp</span>
              <strong v-if="vitals.bloodPressure.trim()">
                {{ vitals.bloodPressure }} <small>mmHg</small>
              </strong>
              <span v-else class="vital-unmeasured">
                <strong>—</strong>
                <small>Chưa đo</small>
              </span>
            </div>
            <div class="vital-tile">
              <span class="vital-label"><Activity :size="14" aria-hidden="true" /> Mạch</span>
              <strong v-if="vitals.heartRate.trim()">
                {{ vitals.heartRate }} <small>l/p</small>
              </strong>
              <span v-else class="vital-unmeasured">
                <strong>—</strong>
                <small>Chưa đo</small>
              </span>
            </div>
            <div class="vital-tile">
              <span class="vital-label"><Thermometer :size="14" aria-hidden="true" /> Nhiệt độ</span>
              <strong v-if="vitals.temperature.trim()">
                {{ vitals.temperature }} <small>°C</small>
              </strong>
              <span v-else class="vital-unmeasured">
                <strong>—</strong>
                <small>Chưa đo</small>
              </span>
            </div>
            <div class="vital-tile">
              <span class="vital-label"><Wind :size="14" aria-hidden="true" /> SpO2</span>
              <strong v-if="vitals.spo2.trim()">
                {{ vitals.spo2 }} <small>%</small>
              </strong>
              <span v-else class="vital-unmeasured">
                <strong>—</strong>
                <small>Chưa đo</small>
              </span>
            </div>
            <div class="vital-tile vital-tile--bmi">
              <span class="vital-label"><Scale :size="14" aria-hidden="true" /> Cân nặng / BMI</span>
              <strong v-if="vitals.weightKg.trim()">
                {{ vitals.weightKg }} <small>kg</small>
                <span v-if="computedBmi" class="bmi-badge">BMI {{ computedBmi }}</span>
              </strong>
              <span v-else class="vital-unmeasured">
                <strong>—</strong>
                <small>Chưa đo</small>
              </span>
            </div>
          </div>

          <!-- Form cập nhật sinh hiệu nhanh inline -->
          <div v-if="showVitalsEditor" class="vitals-editor-box">
            <div class="vitals-editor-grid">
              <label class="form-field">
                <span>Huyết áp (mmHg)</span>
                <input v-model="vitals.bloodPressure" type="text" placeholder="VD: 120/80" class="tabular-num" />
              </label>
              <label class="form-field">
                <span>Mạch (lần/phút)</span>
                <input v-model="vitals.heartRate" type="number" min="30" max="220" placeholder="VD: 76" class="tabular-num" />
              </label>
              <label class="form-field">
                <span>Nhiệt độ (°C)</span>
                <input v-model="vitals.temperature" type="number" step="0.1" min="34" max="42" placeholder="VD: 36.7" class="tabular-num" />
              </label>
              <label class="form-field">
                <span>SpO2 (%)</span>
                <input v-model="vitals.spo2" type="number" min="50" max="100" placeholder="VD: 98" class="tabular-num" />
              </label>
              <label class="form-field">
                <span>Cân nặng (kg)</span>
                <input v-model="vitals.weightKg" type="number" step="0.5" min="1" max="250" placeholder="VD: 62" class="tabular-num" />
              </label>
              <label class="form-field">
                <span>Chiều cao (cm)</span>
                <input v-model="vitals.heightCm" type="number" min="30" max="230" placeholder="VD: 166" class="tabular-num" />
              </label>
            </div>
            <div class="vitals-editor-footer">
              <span class="vitals-preview-text tabular-num">
                {{ formatVitalsSummaryLine() || "Nhập ít nhất một chỉ số sinh hiệu thực đo để chèn vào mục O." }}
              </span>
              <button
                type="button"
                class="btn-primary-teal btn-sm"
                :disabled="isApsoLocked || !hasAnyVitalValue"
                @click="insertVitalsIntoObjective"
              >
                Chèn vào mục O
              </button>
            </div>
          </div>
        </div>
      </section>

      <!-- Thanh khóa hồ sơ đã ký -->
      <section v-if="isSignedOrAmended" class="immutability-bar" aria-label="Chính sách khóa bệnh án đã ký">
        <div class="immutability-copy">
          <strong><Lock :size="14" aria-hidden="true" /> Hồ sơ đã được ký duyệt</strong>
          <span>Bật chế độ Đính chính và ghi rõ lý do nếu cần bổ sung thông tin lâm sàng.</span>
        </div>
        <label class="amendment-toggle">
          <input v-model="amendmentMode" type="checkbox" />
          <span>Bổ sung / Đính chính hồ sơ</span>
        </label>
        <input
          v-if="amendmentMode"
          v-model="amendmentReason"
          type="text"
          class="reason-input"
          placeholder="Nhập lý do đính chính (bắt buộc)..."
        />
      </section>

      <!-- Thông báo trạng thái -->
      <p v-if="recordsActionError" class="records-action-status records-action-status--error" role="alert">
        {{ recordsActionError }}
      </p>
      <p v-else-if="recordsActionStatus" class="records-action-status" role="status" aria-live="polite">
        {{ recordsActionStatus }}
      </p>

      <!-- 4 Khối APSO: Hàng 1 (A & P) -->
      <section class="apso-grid" aria-label="Đánh giá và Kế hoạch điều trị">
        <!-- Khối A — Đánh giá & Chẩn đoán (viền trái #0F766E, KHÔNG viền đỏ) -->
        <article class="apso-card apso-card--assessment">
          <header class="apso-card-header">
            <div class="apso-header-title">
              <span class="apso-badge apso-badge--assessment" aria-hidden="true">A</span>
              <div class="apso-title-copy">
                <h2>Đánh giá & Chẩn đoán</h2>
                <p>Kết luận lâm sàng, chẩn đoán xác định và mã bệnh ICD-10</p>
              </div>
            </div>
          </header>

          <!-- Chọn nhanh Mã bệnh ICD-10 -->
          <div class="icd-chip-row" aria-label="Chọn nhanh mã bệnh ICD-10">
            <span class="icd-row-label">Mã ICD-10 nhanh:</span>
            <button
              v-for="item in ICD10_QUICK_CHIPS"
              :key="item.code"
              type="button"
              class="icd-chip"
              :disabled="isApsoLocked"
              @click="appendIcd10Chip(item.code, item.label)"
            >
              <strong class="tabular-num">{{ item.code }}</strong>
              <span>— {{ item.label }}</span>
            </button>
          </div>

          <textarea
            v-model="assessmentDraft"
            class="apso-textarea"
            rows="5"
            :readonly="isApsoLocked"
            placeholder="Nhập đánh giá lâm sàng và chẩn đoán xác định..."
          />
        </article>

        <!-- Khối P — Kế hoạch điều trị & Đơn thuốc (viền trái #0D9488) -->
        <article class="apso-card apso-card--plan">
          <header class="apso-card-header">
            <div class="apso-header-title">
              <span class="apso-badge apso-badge--plan" aria-hidden="true">P</span>
              <div class="apso-title-copy">
                <h2>Kế hoạch điều trị & Đơn thuốc</h2>
                <p>Phác đồ điều trị, đơn thuốc điện tử và lịch hẹn tái khám</p>
              </div>
            </div>
            <button type="button" class="btn-eprescribe" @click="openEprescribeModal">
              <Pill :size="15" aria-hidden="true" />
              <span>Kê đơn thuốc</span>
            </button>
          </header>

          <textarea
            v-model="planDraft"
            class="apso-textarea"
            rows="4"
            :readonly="isApsoLocked"
            placeholder="Nhập phác đồ điều trị, hướng dẫn chăm sóc và lịch tái khám..."
          />

          <!-- Tóm tắt đơn thuốc đã kê ngay trong khối P -->
          <div v-if="activeRecord.prescriptions.length > 0" class="inline-rx-summary" aria-label="Tóm tắt đơn thuốc đã kê">
            <div class="inline-rx-head">
              <strong>
                <Pill :size="14" aria-hidden="true" />
                Đơn thuốc đã kê (<span class="tabular-num">{{ activeRecord.prescriptions.length }}</span>)
              </strong>
              <button type="button" class="inline-rx-add-link" @click="openEprescribeModal">
                + Kê thêm đơn
              </button>
            </div>
            <div class="inline-rx-list">
              <article v-for="rx in activeRecord.prescriptions" :key="rx.id" class="inline-rx-item">
                <div class="inline-rx-item-top">
                  <span>{{ rx.diagnosis || "Đơn thuốc ngoại trú" }}</span>
                  <StatusPill :label="rx.status === 'active' ? 'Đang áp dụng' : rx.status" tone="success" />
                </div>
                <ul>
                  <li v-for="(med, idx) in rx.items" :key="idx">
                    <strong>{{ med.medicationName }}</strong> — {{ med.frequency }}
                    <span class="tabular-num">({{ med.durationDays }} ngày)</span>
                    <template v-if="med.dosage"> · {{ med.dosage }}</template>
                    <template v-if="med.instructions"> · {{ med.instructions }}</template>
                  </li>
                </ul>
                <small v-if="rx.notes">Lời dặn: {{ rx.notes }}</small>
              </article>
            </div>
          </div>

          <!-- Tài liệu đính kèm -->
          <div class="attachment-row" aria-label="Tài liệu đính kèm">
            <button
              v-for="attachment in activeRecord.attachments"
              :key="attachment.id"
              type="button"
              class="attachment-chip"
              :class="{ 'attachment-chip--active': previewedAttachment?.id === attachment.id }"
              @click="previewedAttachment = attachment"
            >
              <Paperclip :size="13" aria-hidden="true" />
              <span>{{ attachment.fileName }}</span>
            </button>
            <button type="button" class="add-attachment-btn" @click="showAttachmentForm = !showAttachmentForm">
              <Paperclip :size="13" aria-hidden="true" />
              <span>{{ showAttachmentForm ? "Đóng đính kèm" : "+ Đính kèm tài liệu" }}</span>
            </button>
          </div>
        </article>
      </section>

      <!-- 4 Khối APSO: Hàng 2 (S & O) -->
      <section class="apso-grid" aria-label="Triệu chứng chủ quan và Khám lâm sàng">
        <!-- Khối S — Chủ quan -->
        <article class="apso-card apso-card--subjective">
          <header class="apso-card-header">
            <div class="apso-header-title">
              <span class="apso-badge apso-badge--subjective" aria-hidden="true">S</span>
              <div class="apso-title-copy">
                <h2>Chủ quan (Triệu chứng)</h2>
                <p>{{ subjectiveExpanded ? "Lời kể bệnh nhân, diễn tiến triệu chứng" : (subjectiveDraft || "Lời kể bệnh nhân, triệu chứng cơ năng") }}</p>
              </div>
            </div>
            <button
              type="button"
              class="btn-expand-toggle"
              :aria-expanded="subjectiveExpanded"
              @click="subjectiveExpanded = !subjectiveExpanded"
            >
              <span>{{ subjectiveExpanded ? "Thu gọn" : "Mở rộng" }}</span>
              <component :is="subjectiveExpanded ? ChevronUp : ChevronDown" :size="15" aria-hidden="true" />
            </button>
          </header>

          <textarea
            v-if="subjectiveExpanded"
            v-model="subjectiveDraft"
            class="apso-textarea"
            rows="4"
            :readonly="isApsoLocked"
            placeholder="Ghi nhận lý do khám, triệu chứng chủ quan và diễn tiến bệnh..."
          />
        </article>

        <!-- Khối O — Khách quan -->
        <article class="apso-card apso-card--objective">
          <header class="apso-card-header">
            <div class="apso-header-title">
              <span class="apso-badge apso-badge--objective" aria-hidden="true">O</span>
              <div class="apso-title-copy">
                <h2>Khách quan (Khám lâm sàng)</h2>
                <p>{{ objectiveExpanded ? "Sinh hiệu, kết quả khám thực thể & cận lâm sàng" : (objectiveDraft || "Sinh hiệu, khám thực thể và cận lâm sàng") }}</p>
              </div>
            </div>
            <button
              type="button"
              class="btn-expand-toggle"
              :aria-expanded="objectiveExpanded"
              @click="objectiveExpanded = !objectiveExpanded"
            >
              <span>{{ objectiveExpanded ? "Thu gọn" : "Mở rộng" }}</span>
              <component :is="objectiveExpanded ? ChevronUp : ChevronDown" :size="15" aria-hidden="true" />
            </button>
          </header>

          <textarea
            v-if="objectiveExpanded"
            v-model="objectiveDraft"
            class="apso-textarea"
            rows="4"
            :readonly="isApsoLocked"
            placeholder="Nhập kết quả sinh hiệu, khám thực thể và xét nghiệm cận lâm sàng..."
          />
        </article>
      </section>

      <!-- Biểu mẫu thêm tài liệu đính kèm -->
      <section v-if="showAttachmentForm" class="records-form-card" aria-labelledby="attachment-form-title">
        <div class="form-card-header">
          <div>
            <h2 id="attachment-form-title">Thêm tài liệu đính kèm</h2>
            <p>Đính kèm kết quả xét nghiệm, phim chụp hoặc phiếu điện tâm đồ vào lần khám.</p>
          </div>
          <button type="button" class="btn-secondary-outline btn-sm" @click="showAttachmentForm = false">
            Đóng
          </button>
        </div>
        <div class="form-grid-3">
          <label class="form-field">
            <span>Tên tệp *</span>
            <input v-model="attachmentForm.fileName" type="text" placeholder="ECG_07-12-2026.pdf" />
          </label>
          <label class="form-field">
            <span>Định dạng tệp</span>
            <input v-model="attachmentForm.contentType" type="text" placeholder="application/pdf" />
          </label>
          <label class="form-field">
            <span>Nhóm tài liệu</span>
            <div class="select-wrap">
              <select v-model="attachmentForm.category">
                <option value="diagnostic">Chẩn đoán</option>
                <option value="imaging">Hình ảnh / Siêu âm</option>
                <option value="laboratory">Xét nghiệm</option>
                <option value="other">Khác</option>
              </select>
              <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
            </div>
          </label>
        </div>
        <div class="form-grid-3">
          <label class="form-field">
            <span>Dung lượng (byte)</span>
            <input v-model.number="attachmentForm.fileSizeBytes" type="number" min="1" class="tabular-num" />
          </label>
          <label class="form-field">
            <span>Mã lưu trữ</span>
            <input v-model="attachmentForm.storageKey" type="text" placeholder="Tự tạo nếu để trống" />
          </label>
          <label class="form-field">
            <span>Người tải lên</span>
            <input v-model="attachmentForm.uploadedBy" type="text" />
          </label>
        </div>
        <div class="form-actions">
          <button type="button" class="btn-primary-teal btn-sm" :disabled="saving" @click="submitAttachment">
            <Save :size="14" aria-hidden="true" />
            <span>{{ saving ? "Đang lưu..." : "Lưu tài liệu" }}</span>
          </button>
        </div>
      </section>

      <!-- Xem nhanh tài liệu đính kèm -->
      <section v-if="previewedAttachment" class="attachment-preview-card" aria-labelledby="attachment-preview-title">
        <div class="attachment-preview-head">
          <span class="preview-eyebrow">Chi tiết tài liệu đính kèm</span>
          <span class="preview-category">{{ categoryAttachmentLabel(previewedAttachment.category) }}</span>
        </div>
        <h3 id="attachment-preview-title">{{ previewedAttachment.fileName }}</h3>
        <p class="tabular-num">
          {{ previewedAttachment.contentType }} · {{ formatFileSize(previewedAttachment.fileSizeBytes) }} ·
          Tải lên bởi {{ normalizeDoctorDisplayName(previewedAttachment.uploadedBy) }} ·
          {{ formatDateTimeVn(previewedAttachment.createdAtUtc) }}
        </p>
      </section>

      <!-- Thanh hành động tĩnh cuối bệnh án (không đè lên khối S/O hoặc sinh hiệu) -->
      <footer class="apso-footer">
        <div class="footer-status-info">
          <StatusPill
            :label="recordStatusLabel(activeRecord.status)"
            :tone="recordStatusTone(activeRecord.status)"
            dot
          />
          <span class="footer-meta-text">
            {{ isSignedOrAmended ? "Bệnh án đã ký duyệt" : "Đang soạn bệnh án APSO" }}
          </span>
        </div>

        <div v-if="showSignBox && !isSignedOrAmended" class="sign-inline-box">
          <input
            v-model="signReason"
            type="text"
            class="reason-input"
            placeholder="Nhập xác nhận ký duyệt hồ sơ..."
          />
          <button type="button" class="btn-secondary-outline" @click="showSignBox = false">Hủy</button>
          <button type="button" class="btn-primary-teal" :disabled="saving" @click="submitSignRecord">
            <CheckCircle2 :size="15" aria-hidden="true" />
            <span>{{ saving ? "Đang ký..." : "Xác nhận ký duyệt" }}</span>
          </button>
        </div>

        <div v-else class="footer-btn-group">
          <button
            type="button"
            class="btn-secondary-outline"
            :disabled="saving || isApsoLocked"
            @click="saveApsoSections"
          >
            <Save :size="15" aria-hidden="true" />
            <span>{{ saving ? "Đang lưu..." : isSignedOrAmended ? "Lưu đính chính" : "Lưu bệnh án" }}</span>
          </button>
          <button
            v-if="!isSignedOrAmended"
            type="button"
            class="btn-primary-teal"
            :disabled="saving"
            @click="showSignBox = true"
          >
            <CheckCircle2 :size="15" aria-hidden="true" />
            <span>Ký duyệt & Hoàn tất khám</span>
          </button>
        </div>
      </footer>
    </template>

    <!-- Hộp thoại Đơn thuốc điện tử (e-Prescription Modal) -->
    <div
      v-if="showEprescribeModal && activeRecord"
      class="modal-backdrop"
      role="presentation"
      @click.self="closeEprescribeModal"
    >
      <div
        class="modal-dialog modal-dialog--rx"
        role="dialog"
        aria-modal="true"
        aria-labelledby="eprescribe-modal-title"
      >
        <header class="modal-header">
          <div>
            <span class="modal-eyebrow">Đơn thuốc điện tử</span>
            <h2 id="eprescribe-modal-title">Kê đơn thuốc cho {{ activeRecord.patientName }}</h2>
          </div>
          <button type="button" class="modal-close-btn" aria-label="Đóng hộp thoại kê đơn" @click="closeEprescribeModal">
            <X :size="18" />
          </button>
        </header>

        <!-- Nhắc lại Banner Cảnh báo Dị ứng ngay đầu Modal -->
        <div
          v-if="activePatientAllergies.length > 0"
          class="context-allergy-strip context-allergy-strip--danger"
          role="alert"
        >
          <AlertTriangle :size="16" class="allergy-icon" aria-hidden="true" />
          <div class="allergy-strip-copy">
            <strong>Cảnh báo dị ứng cần kiểm tra trước khi kê đơn:</strong>
            <span v-for="item in activePatientAllergies" :key="item.key" class="allergy-tag">
              {{ item.label }}: <b>{{ item.value }}</b>
            </span>
          </div>
        </div>
        <div v-else class="context-allergy-strip context-allergy-strip--safe">
          <ShieldCheck :size="15" class="allergy-icon" aria-hidden="true" />
          <span>Hồ sơ chưa ghi nhận dị ứng thuốc — vẫn nên hỏi lại bệnh nhân trước khi kê đơn.</span>
        </div>

        <div v-if="eprescribeModalError" class="modal-error" role="alert">
          <AlertTriangle :size="15" aria-hidden="true" />
          <span>{{ eprescribeModalError }}</span>
        </div>

        <div class="form-grid-2">
          <label class="form-field">
            <span>Bác sĩ kê đơn *</span>
            <input v-model="prescriptionDraft.prescribedBy" type="text" placeholder="BS. Nguyễn Minh Khoa" />
          </label>
          <label class="form-field">
            <span>Chẩn đoán chính</span>
            <input v-model="prescriptionDraft.diagnosis" type="text" placeholder="Chẩn đoán kèm mã ICD-10..." />
          </label>
        </div>

        <!-- Danh sách dòng thuốc có cấu trúc -->
        <div class="rx-rows-stack">
          <article v-for="(row, index) in prescriptionDraft.rows" :key="index" class="rx-med-card">
            <div class="rx-med-top">
              <span class="rx-index-badge tabular-num">Thuốc {{ index + 1 }}</span>
              <span class="rx-total-pill tabular-num">
                Tổng số lượng: <strong>{{ calcRowTotalQuantity(row) }}</strong>
              </span>
              <button
                type="button"
                class="rx-remove-btn"
                aria-label="Xóa dòng thuốc"
                :disabled="prescriptionDraft.rows.length <= 1"
                @click="removePrescriptionRow(index)"
              >
                <Trash2 :size="15" />
              </button>
            </div>

            <div class="rx-med-row-1">
              <label class="form-field">
                <span>Tên thuốc & hàm lượng *</span>
                <input
                  v-model="row.medicationName"
                  type="text"
                  placeholder="Ví dụ: Cetirizine 10mg, Paracetamol 500mg..."
                />
              </label>

              <label class="form-field">
                <span>Đường dùng</span>
                <div class="select-wrap">
                  <select v-model="row.route">
                    <option v-for="routeOpt in ROUTE_OPTIONS" :key="routeOpt" :value="routeOpt">
                      {{ routeOpt }}
                    </option>
                  </select>
                  <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
                </div>
              </label>
            </div>

            <div class="rx-dosage-grid tabular-num">
              <label class="form-field">
                <span>Sáng</span>
                <input v-model.number="row.morning" type="number" min="0" step="0.5" />
              </label>
              <label class="form-field">
                <span>Trưa</span>
                <input v-model.number="row.noon" type="number" min="0" step="0.5" />
              </label>
              <label class="form-field">
                <span>Chiều</span>
                <input v-model.number="row.afternoon" type="number" min="0" step="0.5" />
              </label>
              <label class="form-field">
                <span>Tối</span>
                <input v-model.number="row.evening" type="number" min="0" step="0.5" />
              </label>
              <label class="form-field">
                <span>Số ngày</span>
                <input v-model.number="row.durationDays" type="number" min="1" />
              </label>
            </div>

            <div class="rx-instructions-block">
              <label class="form-field">
                <span>Lời dặn dùng thuốc</span>
                <input
                  v-model="row.instructions"
                  type="text"
                  placeholder="Uống sau ăn 30 phút, uống nhiều nước..."
                />
              </label>
              <div class="rx-quick-chips">
                <button
                  v-for="chip in INSTRUCTION_CHIPS"
                  :key="chip"
                  type="button"
                  class="quick-chip"
                  @click="appendInstructionChip(row, chip)"
                >
                  + {{ chip }}
                </button>
              </div>
            </div>
          </article>
        </div>

        <button type="button" class="btn-secondary-outline btn-add-med" @click="addPrescriptionRow">
          <Plus :size="15" aria-hidden="true" />
          <span>Thêm thuốc vào đơn</span>
        </button>

        <label class="form-field">
          <span>Lời dặn chung của bác sĩ</span>
          <input
            v-model="prescriptionDraft.notes"
            type="text"
            placeholder="Uống thuốc đúng liều, tái khám ngay nếu xuất hiện dấu hiệu bất thường..."
          />
        </label>

        <!-- Xem trước Đơn thuốc gọn -->
        <section class="rx-preview-card" aria-label="Xem trước đơn thuốc">
          <header class="rx-preview-head">
            <strong>Xem trước Đơn thuốc</strong>
            <span>{{ prescriptionDraft.prescribedBy || "Chưa nhập bác sĩ" }}</span>
          </header>
          <p v-if="prescriptionDraft.diagnosis" class="rx-preview-dx">
            Chẩn đoán: <strong>{{ prescriptionDraft.diagnosis }}</strong>
          </p>
          <p v-if="validPreviewRows.length === 0" class="rx-preview-empty">
            Nhập ít nhất 1 tên thuốc ở trên để xem trước nội dung đơn thuốc.
          </p>
          <ol v-else class="rx-preview-list">
            <li v-for="(row, idx) in validPreviewRows" :key="idx">
              <strong>{{ row.medicationName }}</strong>
              <span class="tabular-num"> — SL: {{ calcRowTotalQuantity(row) }} ({{ row.durationDays }} ngày)</span>
              <small>
                {{ row.route }} · {{ formatRowScheduleSummary(row) }}
                <template v-if="row.instructions.trim()"> · {{ row.instructions.trim() }}</template>
              </small>
            </li>
          </ol>
        </section>

        <footer class="modal-footer">
          <button type="button" class="btn-secondary-outline" :disabled="saving" @click="closeEprescribeModal">
            Hủy bỏ
          </button>
          <button type="button" class="btn-primary-teal" :disabled="saving" @click="submitPrescription">
            <Save :size="15" aria-hidden="true" />
            <span>{{ saving ? "Đang lưu..." : "Lưu đơn thuốc" }}</span>
          </button>
        </footer>
      </div>
    </div>
  </section>
</template>

<style scoped>
.records-page {
  min-width: 0;
  max-width: 100%;
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 16px;
  padding-bottom: 12px;
}

.empty-record-panel {
  min-width: 0;
  display: grid;
  gap: 14px;
}

.empty-record-action {
  display: flex;
  justify-content: center;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

/* Shared cards */
.records-toolbar,
.records-form-card,
.clinical-context-card,
.immutability-bar,
.apso-card,
.attachment-preview-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

/* Toolbar */
.records-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 12px;
  padding: 14px 16px;
}

.toolbar-selects {
  min-width: 0;
  max-width: 100%;
  display: flex;
  flex: 1 1 520px;
  flex-wrap: wrap;
  gap: 12px;
}

.toolbar-field,
.form-field {
  min-width: 0;
  max-width: 100%;
  flex: 1 1 220px;
  display: grid;
  align-content: start;
  gap: 5px;
}

.toolbar-field span,
.form-field span {
  color: #334155;
  font-size: 12px;
  font-weight: 600;
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
  min-width: 0;
}

.select-wrap select,
.form-field input,
.form-field textarea,
.reason-input {
  width: 100%;
  box-sizing: border-box;
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 8px 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  line-height: 20px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.select-wrap select {
  appearance: none;
  padding-right: 34px;
  cursor: pointer;
}

.select-wrap select:focus,
.form-field input:focus,
.form-field textarea:focus,
.reason-input:focus,
.apso-textarea:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.select-chevron {
  position: absolute;
  right: 11px;
  color: #64748B;
  pointer-events: none;
}

.toolbar-actions {
  display: flex;
  align-items: center;
  flex-shrink: 0;
}

/* Buttons */
.btn-primary-teal,
.btn-secondary-outline,
.btn-eprescribe {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 16px;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.btn-primary-teal {
  border: 0;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.22);
}

.btn-primary-teal:hover:not(:disabled) {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.btn-primary-teal:disabled,
.btn-secondary-outline:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.btn-secondary-outline {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.btn-secondary-outline:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-sm {
  min-height: 36px;
  padding: 0 13px;
  font-size: 12.5px;
}

/* Clinical Context Header (3 tiers) */
.clinical-context-card {
  display: grid;
  gap: 12px;
  padding: 16px 18px;
}

.context-patient-block {
  display: flex;
  align-items: flex-start;
  gap: 14px;
  min-width: 0;
}

.patient-avatar {
  width: 44px;
  height: 44px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 15px;
  font-weight: 700;
}

.context-patient-copy {
  min-width: 0;
  flex: 1 1 auto;
  display: grid;
  gap: 4px;
}

.context-name-line {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.context-name-line h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 700;
  line-height: 23px;
}

.context-sub-pill {
  border-radius: 999px;
  padding: 2px 9px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.context-visit-summary {
  margin: 0;
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
}

.context-meta-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  color: #64748B;
  font-size: 12.5px;
}

.context-meta-row strong {
  color: #0F172A;
}

.doctor-meta-inline {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #0F766E;
  font-weight: 600;
}

.signed-meta {
  margin: 2px 0 0;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #047857;
  font-size: 12px;
  font-weight: 600;
}

/* Tier 2: Allergy Strip */
.context-allergy-strip {
  display: flex;
  align-items: flex-start;
  gap: 9px;
  border-radius: 10px;
  padding: 9px 13px;
  font-size: 12.5px;
  line-height: 18px;
}

.context-allergy-strip--danger {
  border: 1px solid #FECACA;
  border-left: 4px solid #DC2626;
  background: #FEF2F2;
  color: #991B1B;
}

.context-allergy-strip--safe {
  border: 1px solid #CCFBF1;
  background: #F0FDFA;
  color: #0F766E;
}

.allergy-icon {
  flex: 0 0 auto;
  margin-top: 1px;
}

.allergy-strip-copy {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.allergy-tag {
  border-radius: 999px;
  padding: 2px 9px;
  background: #FFFFFF;
  border: 1px solid #FECACA;
  color: #991B1B;
  font-size: 12px;
}

/* Tier 3: Vitals Strip */
.vitals-section {
  display: grid;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.vitals-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.vitals-title {
  color: #475569;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.03em;
  text-transform: uppercase;
}

.vitals-edit-btn {
  min-height: 34px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.vitals-edit-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

.vitals-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 10px;
}

.vital-tile {
  display: grid;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #F8FAFC;
}

.vital-label {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.vital-label svg {
  color: #0D9488;
}

.vital-tile strong {
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 4px;
}

.vital-unmeasured {
  display: flex;
  align-items: baseline;
  gap: 6px;
}

.vital-unmeasured strong {
  color: #94A3B8;
  font-size: 15px;
  font-weight: 600;
}

.vital-unmeasured small {
  color: #94A3B8;
  font-size: 11.5px;
  font-weight: 500;
}

.vital-tile small {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 500;
}

.bmi-badge {
  border-radius: 999px;
  padding: 1px 7px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11px;
  font-weight: 600;
}

.vitals-editor-box {
  display: grid;
  gap: 12px;
  border: 1px solid #CCFBF1;
  border-radius: 12px;
  padding: 14px;
  background: #F0FDFA;
}

.vitals-editor-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 10px;
}

.vitals-editor-footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.vitals-preview-text {
  color: #0F766E;
  font-size: 12px;
  font-weight: 500;
}

/* Immutability Bar */
.immutability-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 12px 16px;
  border-color: #FDE68A;
  background: #FFFBEB;
}

.immutability-copy {
  display: grid;
  gap: 2px;
}

.immutability-copy strong {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #92400E;
  font-size: 13px;
  font-weight: 700;
}

.immutability-copy span {
  color: #78350F;
  font-size: 12px;
}

.amendment-toggle {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #0F172A;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.amendment-toggle input {
  width: 16px;
  height: 16px;
  accent-color: #0D9488;
}

.reason-input {
  min-width: 240px;
  flex: 1 1 240px;
}

/* Status banner */
.records-action-status {
  margin: 0;
  border: 1px solid #99F6E4;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.records-action-status--error {
  border-color: #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

/* APSO Cards */
.apso-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
  align-items: start;
}

.apso-card {
  display: grid;
  gap: 12px;
  padding: 16px 18px;
  border-left-width: 4px;
}

.apso-card--assessment {
  border-left-color: #0F766E;
}

.apso-card--plan {
  border-left-color: #0D9488;
}

.apso-card--subjective {
  border-left-color: #64748B;
}

.apso-card--objective {
  border-left-color: #0284C7;
}

.apso-card-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.apso-header-title {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  min-width: 0;
  flex: 1 1 210px;
}

.apso-badge {
  width: 30px;
  height: 30px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 9px;
  font-size: 14px;
  font-weight: 700;
}

.apso-badge--assessment {
  background: #CCFBF1;
  color: #0F766E;
}

.apso-badge--plan {
  background: #CCFBF1;
  color: #0D9488;
}

.apso-badge--subjective {
  background: #F1F5F9;
  color: #475569;
}

.apso-badge--objective {
  background: #E0F2FE;
  color: #0284C7;
}

.apso-title-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.apso-title-copy h2 {
  margin: 0;
  color: #0F172A;
  font-size: 15.5px;
  font-weight: 700;
  line-height: 21px;
}

.apso-title-copy p {
  margin: 0;
  color: #64748B;
  font-size: 12px;
  line-height: 17px;
}

.btn-eprescribe {
  min-height: 38px;
  padding: 0 14px;
  border: 0;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font-size: 13px;
  white-space: nowrap;
  flex-shrink: 0;
  box-shadow: 0 2px 5px rgba(13, 148, 136, 0.22);
}

.btn-eprescribe:hover {
  background: linear-gradient(135deg, #0F766E, #115E59);
}

.btn-expand-toggle {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 6px 12px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.btn-expand-toggle:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

/* ICD-10 quick chips */
.icd-chip-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.icd-row-label {
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
}

.icd-chip {
  min-height: 28px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px solid #CCFBF1;
  border-radius: 999px;
  padding: 2px 10px;
  background: #F0FDFA;
  color: #0F766E;
  font: inherit;
  font-size: 11.5px;
  font-weight: 500;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease;
}

.icd-chip:hover:not(:disabled) {
  border-color: #0D9488;
  background: #CCFBF1;
}

.icd-chip:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.apso-textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  line-height: 21px;
  resize: vertical;
}

.apso-textarea[readonly] {
  background: #F8FAFC;
  color: #475569;
  cursor: not-allowed;
}

/* Inline Prescription Summary inside Block P */
.inline-rx-summary {
  display: grid;
  gap: 8px;
  border: 1px solid #CCFBF1;
  border-radius: 10px;
  padding: 12px;
  background: #F0FDFA;
}

.inline-rx-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.inline-rx-head strong {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.inline-rx-add-link {
  border: 0;
  padding: 0;
  background: transparent;
  color: #0D9488;
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.inline-rx-add-link:hover {
  text-decoration: underline;
}

.inline-rx-list {
  display: grid;
  gap: 8px;
}

.inline-rx-item {
  display: grid;
  gap: 5px;
  border: 1px solid #E2E8F0;
  border-radius: 8px;
  padding: 10px 12px;
  background: #FFFFFF;
}

.inline-rx-item-top {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 700;
}

.inline-rx-item ul {
  margin: 0;
  padding-left: 18px;
  display: grid;
  gap: 3px;
  color: #334155;
  font-size: 12.5px;
  line-height: 18px;
}

.inline-rx-item small {
  color: #64748B;
  font-size: 12px;
}

/* Attachments */
.attachment-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.attachment-chip,
.add-attachment-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 11px;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.attachment-chip--active {
  border-color: #0D9488;
  background: #F0FDFA;
}

.add-attachment-btn {
  border-style: dashed;
  color: #475569;
}

.add-attachment-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.records-form-card {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.form-card-header {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.form-card-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
}

.form-card-header p {
  margin: 3px 0 0;
  color: #64748B;
  font-size: 12.5px;
}

.form-grid-3 {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.form-grid-2 {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.attachment-preview-card {
  display: grid;
  gap: 5px;
  padding: 14px 16px;
  border-color: #BAE6FD;
  background: #F0F9FF;
}

.attachment-preview-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.preview-eyebrow {
  color: #0369A1;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.preview-category {
  border-radius: 999px;
  padding: 2px 9px;
  background: #FFFFFF;
  color: #0284C7;
  font-size: 11.5px;
  font-weight: 600;
}

.attachment-preview-card h3 {
  margin: 0;
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.attachment-preview-card p {
  margin: 0;
  color: #475569;
  font-size: 12.5px;
}

/* Static Action Footer Bar */
.apso-footer {
  min-width: 0;
  max-width: 100%;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 18px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.footer-status-info {
  display: flex;
  align-items: center;
  gap: 10px;
}

.footer-meta-text {
  color: #475569;
  font-size: 12.5px;
  font-weight: 500;
}

.footer-btn-group,
.sign-inline-box {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

/* e-Prescription Modal */
.modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  display: grid;
  place-items: center;
  padding: 16px;
  background: rgba(15, 23, 42, 0.56);
  backdrop-filter: blur(3px);
}

.modal-dialog--rx {
  width: min(820px, 100%);
  max-height: calc(100vh - 32px);
  overflow-y: auto;
  display: grid;
  gap: 14px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 20px 22px;
  background: #FFFFFF;
  box-shadow: 0 24px 48px rgba(15, 23, 42, 0.24);
}

.modal-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
}

.modal-eyebrow {
  color: #0D9488;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.modal-header h2 {
  margin: 2px 0 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 700;
}

.modal-close-btn {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 9px;
  background: #FFFFFF;
  color: #475569;
  cursor: pointer;
}

.modal-close-btn:hover {
  background: #F8FAFC;
  color: #0F172A;
}

.modal-error {
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #FECACA;
  border-radius: 10px;
  padding: 10px 12px;
  background: #FEF2F2;
  color: #B91C1C;
  font-size: 13px;
  font-weight: 600;
}

.rx-rows-stack {
  display: grid;
  gap: 12px;
}

.rx-med-card {
  display: grid;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 14px;
  background: #F8FAFC;
}

.rx-med-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.rx-index-badge {
  border-radius: 999px;
  padding: 3px 10px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.rx-total-pill {
  margin-left: auto;
  color: #0F172A;
  font-size: 12.5px;
}

.rx-remove-btn {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 8px;
  background: #FFFFFF;
  color: #DC2626;
  cursor: pointer;
}

.rx-remove-btn:disabled {
  opacity: 0.4;
  cursor: not-allowed;
}

.rx-med-row-1 {
  display: grid;
  grid-template-columns: minmax(0, 1.8fr) minmax(150px, 1fr);
  gap: 10px;
}

.rx-dosage-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 8px;
}

.rx-instructions-block {
  display: grid;
  gap: 6px;
}

.rx-quick-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.quick-chip {
  min-height: 28px;
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  padding: 2px 10px;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
}

.quick-chip:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-add-med {
  width: fit-content;
  min-height: 38px;
}

/* Prescription Live Preview */
.rx-preview-card {
  display: grid;
  gap: 8px;
  border: 1px solid #CCFBF1;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F0FDFA;
}

.rx-preview-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  color: #0F766E;
  font-size: 13px;
}

.rx-preview-dx,
.rx-preview-empty {
  margin: 0;
  color: #334155;
  font-size: 12.5px;
}

.rx-preview-list {
  margin: 0;
  padding-left: 18px;
  display: grid;
  gap: 6px;
  color: #0F172A;
  font-size: 13px;
}

.rx-preview-list small {
  display: block;
  color: #475569;
  font-size: 12px;
}

.modal-footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
}

@media (max-width: 1024px) {
  .vitals-editor-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 960px) {
  .apso-grid,
  .form-grid-3,
  .form-grid-2 {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 760px) {
  .records-toolbar {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    padding: 12px;
  }

  .toolbar-selects {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    flex: none;
    width: 100%;
  }

  .toolbar-field {
    flex: none;
    width: 100%;
  }

  .toolbar-actions {
    width: 100%;
  }

  .toolbar-actions .btn-primary-teal {
    width: 100%;
  }

  .clinical-context-card,
  .apso-card {
    padding: 14px;
  }

  .vitals-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .vital-tile--bmi {
    grid-column: 1 / -1;
  }

  .vitals-editor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .rx-med-row-1 {
    grid-template-columns: minmax(0, 1fr);
  }

  .rx-dosage-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }

  .apso-footer {
    padding: 12px 14px;
  }

  .footer-meta-text {
    display: none;
  }

  .footer-btn-group,
  .sign-inline-box {
    width: 100%;
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .footer-btn-group button,
  .sign-inline-box button {
    width: 100%;
    white-space: normal;
    text-align: center;
  }

  .reason-input {
    min-width: 0;
    width: 100%;
  }

  .modal-footer {
    display: grid;
    grid-template-columns: 1fr 1fr;
  }
}
</style>
