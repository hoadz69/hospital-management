<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type {
  ClinicalPrescriptionItem,
  ClinicalRecordAttachment,
  ClinicalRecordDetail,
  ClinicalRecordStatus,
  ClinicalRecordSummary,
  Patient
} from "@clinic-saas/shared-types";
import { AppButton, EmptyState, StatePanel, StatusPill } from "@clinic-saas/ui";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(true);
const detailLoading = ref(false);
const saving = ref(false);
const errorMessage = ref("");
const recordsActionStatus = ref("");
const recordsActionError = ref("");

const dataSource = ref<ClinicOperationsSource>("mock");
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

const showEprescribeForm = ref(false);
const prescriptionDraft = ref<{
  prescribedBy: string;
  diagnosis: string;
  notes: string;
  items: ClinicalPrescriptionItem[];
}>({
  prescribedBy: "",
  diagnosis: "",
  notes: "",
  items: [
    {
      medicationName: "",
      dosage: "",
      frequency: "",
      durationDays: 7,
      instructions: ""
    }
  ]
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

const sourceLabel = computed(() =>
  dataSource.value === "api" ? "Nguồn: PostgreSQL API" : "Dữ liệu mẫu offline"
);
const sourceTone = computed<PillTone>(() => (dataSource.value === "api" ? "success" : "warning"));

const isSignedOrAmended = computed(
  () => activeRecord.value?.status === "signed" || activeRecord.value?.status === "amended"
);
const isApsoLocked = computed(() => isSignedOrAmended.value && !amendmentMode.value);

function recordStatusLabel(status: ClinicalRecordStatus): string {
  const labels: Record<ClinicalRecordStatus, string> = {
    draft: "Bản nháp",
    in_review: "Chờ duyệt",
    signed: "Đã ký",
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

function syncDraftsFromDetail(detail: ClinicalRecordDetail | null) {
  amendmentMode.value = false;
  amendmentReason.value = "";
  showSignBox.value = false;
  previewedAttachment.value = detail?.attachments[0] ?? null;

  if (!detail) {
    assessmentDraft.value = "";
    planDraft.value = "";
    subjectiveDraft.value = "";
    objectiveDraft.value = "";
    visitSummaryDraft.value = "";
    doctorNameDraft.value = "";
    return;
  }

  assessmentDraft.value = detail.assessmentText;
  planDraft.value = detail.planText;
  subjectiveDraft.value = detail.subjectiveText;
  objectiveDraft.value = detail.objectiveText;
  visitSummaryDraft.value = detail.visitSummary;
  doctorNameDraft.value = detail.doctorName;
  prescriptionDraft.value.prescribedBy = detail.doctorName;
  prescriptionDraft.value.diagnosis = detail.assessmentText.slice(0, 120);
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
  dataSource.value = result.source;
  records.value = result.items;

  const targetId =
    preferredRecordId && result.items.some((item) => item.id === preferredRecordId)
      ? preferredRecordId
      : result.items[0]?.id ?? "";

  selectedRecordId.value = targetId;
  await loadRecordDetail(targetId);
}

async function initializePage() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const [patientsResult, recordsResult] = await Promise.all([
      clinicOperationsClient.listPatients(),
      clinicOperationsClient.listClinicalRecords()
    ]);
    patients.value = patientsResult.items;
    records.value = recordsResult.items;
    dataSource.value = recordsResult.source === "api" || patientsResult.source === "api" ? "api" : "mock";

    if (patientsResult.items.length > 0 && !newRecordForm.value.patientId) {
      newRecordForm.value.patientId = patientsResult.items[0].id;
    }

    const firstRecordId = recordsResult.items[0]?.id ?? "";
    selectedRecordId.value = firstRecordId;
    if (firstRecordId) {
      await loadRecordDetail(firstRecordId);
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được dữ liệu EMR APSO.";
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void initializePage();
});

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

function openCreateRecordForm() {
  showNewRecordForm.value = !showNewRecordForm.value;
  recordsActionError.value = "";
  if (showNewRecordForm.value && !newRecordForm.value.patientId && patients.value[0]) {
    newRecordForm.value.patientId =
      selectedPatientId.value !== "all" ? selectedPatientId.value : patients.value[0].id;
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
  if (!activeRecord.value) {
    return;
  }

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (isSignedOrAmended.value && !amendmentMode.value) {
    recordsActionError.value = "Hồ sơ đã ký: vui lòng bật chế độ Đính chính (Amendment) và nhập lý do.";
    return;
  }
  if (isSignedOrAmended.value && amendmentMode.value && !amendmentReason.value.trim()) {
    recordsActionError.value = "Vui lòng nhập lý do đính chính (auditReason) khi sửa hồ sơ đã ký.";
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
        ? "Đã lưu bản đính chính (Amendment) vào PostgreSQL."
        : "Đã lưu nội dung APSO thành công.";
    await loadRecordsForSelection(updated.items.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không lưu được nội dung APSO.";
  } finally {
    saving.value = false;
  }
}

async function submitSignRecord() {
  if (!activeRecord.value) {
    return;
  }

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
    recordsActionStatus.value = `Đã ký xác nhận hồ sơ bởi ${signed.items.signedBy ?? "Bác sĩ"}.`;
    await loadRecordsForSelection(signed.items.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không ký được hồ sơ.";
  } finally {
    saving.value = false;
  }
}

function openEprescribeForm() {
  if (!activeRecord.value) {
    return;
  }
  showEprescribeForm.value = !showEprescribeForm.value;
  if (showEprescribeForm.value) {
    prescriptionDraft.value.prescribedBy = activeRecord.value.doctorName;
    if (!prescriptionDraft.value.diagnosis) {
      prescriptionDraft.value.diagnosis = assessmentDraft.value.slice(0, 120);
    }
  }
}

function addPrescriptionItem() {
  prescriptionDraft.value.items.push({
    medicationName: "",
    dosage: "",
    frequency: "",
    durationDays: 7,
    instructions: ""
  });
}

function removePrescriptionItem(index: number) {
  if (prescriptionDraft.value.items.length <= 1) {
    return;
  }
  prescriptionDraft.value.items.splice(index, 1);
}

async function submitPrescription() {
  if (!activeRecord.value) {
    return;
  }

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  const validItems = prescriptionDraft.value.items.filter((item) => item.medicationName.trim() !== "");
  if (!prescriptionDraft.value.prescribedBy.trim() || validItems.length === 0) {
    recordsActionError.value = "Vui lòng nhập bác sĩ kê toa và ít nhất 1 thuốc hợp lệ.";
    return;
  }

  saving.value = true;
  try {
    await clinicOperationsClient.createClinicalPrescription(activeRecord.value.id, {
      prescribedBy: prescriptionDraft.value.prescribedBy.trim(),
      diagnosis: prescriptionDraft.value.diagnosis.trim(),
      notes: prescriptionDraft.value.notes.trim(),
      status: "active",
      items: validItems.map((item) => ({
        medicationName: item.medicationName.trim(),
        dosage: item.dosage.trim() || "1 viên",
        frequency: item.frequency.trim() || "1 lần/ngày",
        durationDays: Math.max(1, Number(item.durationDays) || 1),
        instructions: item.instructions.trim()
      })),
      auditReason: "clinic-admin.records.eprescribe"
    });
    showEprescribeForm.value = false;
    prescriptionDraft.value.items = [
      { medicationName: "", dosage: "", frequency: "", durationDays: 7, instructions: "" }
    ];
    prescriptionDraft.value.notes = "";
    recordsActionStatus.value = "Đã lưu đơn thuốc điện tử (e-Prescribe) cho lần khám.";
    await loadRecordDetail(activeRecord.value.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không lưu được đơn thuốc.";
  } finally {
    saving.value = false;
  }
}

async function submitAttachment() {
  if (!activeRecord.value) {
    return;
  }

  recordsActionError.value = "";
  recordsActionStatus.value = "";
  if (!attachmentForm.value.fileName.trim()) {
    recordsActionError.value = "Vui lòng nhập tên file đính kèm.";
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
    recordsActionStatus.value = `Đã lưu metadata file đính kèm ${created.items.fileName}.`;
    await loadRecordDetail(activeRecord.value.id);
  } catch (error) {
    recordsActionError.value = error instanceof Error ? error.message : "Không lưu được file đính kèm.";
  } finally {
    saving.value = false;
  }
}

function formatDateTime(value: string | null | undefined): string {
  if (!value) {
    return "—";
  }
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString("vi-VN");
}

function formatFileSize(bytes: number): string {
  if (bytes < 1024) {
    return `${bytes} B`;
  }
  if (bytes < 1024 * 1024) {
    return `${Math.round(bytes / 1024)} KB`;
  }
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}
</script>

<template>
  <section class="records-page">
    <header class="records-toolbar" aria-label="Chọn bệnh nhân và lần khám">
      <div class="toolbar-selects">
        <label class="toolbar-field">
          <span>Bệnh nhân</span>
          <select v-model="selectedPatientId" @change="handlePatientFilterChange">
            <option value="all">Tất cả bệnh nhân ({{ patients.length }})</option>
            <option v-for="patient in patients" :key="patient.id" :value="patient.id">
              {{ patient.fullName }} · {{ patient.phone || "Chưa có SĐT" }}
            </option>
          </select>
        </label>

        <label class="toolbar-field">
          <span>Lần khám / Bệnh án APSO</span>
          <select v-model="selectedRecordId" :disabled="records.length === 0" @change="handleRecordSelectChange">
            <option v-if="records.length === 0" value="">Chưa có hồ sơ khám</option>
            <option v-for="record in records" :key="record.id" :value="record.id">
              {{ record.visitCode || record.id.slice(0, 8) }} · {{ record.patientName }} · {{ record.visitSummary }}
            </option>
          </select>
        </label>
      </div>

      <div class="toolbar-actions">
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
        <AppButton
          :label="showNewRecordForm ? 'Đóng form tạo mới' : '+ Tạo lần khám mới'"
          variant="primary"
          @click="openCreateRecordForm"
        />
      </div>
    </header>

    <section v-if="showNewRecordForm" class="records-form-card" aria-labelledby="new-record-title">
      <div class="form-card-header">
        <h2 id="new-record-title">Tạo lần khám bệnh án APSO mới</h2>
        <AppButton label="Hủy" variant="secondary" @click="showNewRecordForm = false" />
      </div>

      <div class="form-grid-3">
        <label class="form-field">
          <span>Bệnh nhân *</span>
          <select v-model="newRecordForm.patientId">
            <option v-for="patient in patients" :key="patient.id" :value="patient.id">
              {{ patient.fullName }}
            </option>
          </select>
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
          <span>A — Assessment (Chẩn đoán)</span>
          <textarea v-model="newRecordForm.assessmentText" rows="3" placeholder="Đánh giá lâm sàng và chẩn đoán..." />
        </label>
        <label class="form-field">
          <span>P — Plan (Kế hoạch điều trị)</span>
          <textarea v-model="newRecordForm.planText" rows="3" placeholder="Phác đồ điều trị, hẹn tái khám..." />
        </label>
        <label class="form-field">
          <span>S — Subjective (Triệu chứng chủ quan)</span>
          <textarea v-model="newRecordForm.subjectiveText" rows="2" placeholder="Lời kể bệnh nhân..." />
        </label>
        <label class="form-field">
          <span>O — Objective (Khám & xét nghiệm)</span>
          <textarea v-model="newRecordForm.objectiveText" rows="2" placeholder="Sinh hiệu, kết quả cận lâm sàng..." />
        </label>
      </div>

      <div class="form-actions">
        <AppButton :label="saving ? 'Đang tạo...' : 'Lưu lần khám mới'" :disabled="saving" @click="submitNewRecord" />
      </div>
    </section>

    <StatePanel
      v-if="loading || detailLoading"
      title="Đang tải hồ sơ khám"
      description="Records APSO đang đồng bộ dữ liệu từ hệ thống EMR."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được hồ sơ khám"
      :description="errorMessage"
      tone="danger"
    />

    <EmptyState
      v-else-if="!activeRecord"
      label="Chưa có hồ sơ khám APSO"
      helper="Chọn bệnh nhân khác hoặc bấm '+ Tạo lần khám mới' để bắt đầu ghi bệnh án."
    />

    <template v-else>
      <section class="visit-context-card" aria-label="Thông tin lần khám">
        <div class="visit-context-main">
          <strong>{{ activeRecord.visitSummary }}</strong>
          <span>
            BN: {{ activeRecord.patientName }} · Mã: {{ activeRecord.visitCode || activeRecord.id }} ·
            {{ formatDateTime(activeRecord.visitDate) }}
          </span>
          <span v-if="activeRecord.signedBy" class="signed-meta">
            Đã ký bởi {{ activeRecord.signedBy }} lúc {{ formatDateTime(activeRecord.signedAtUtc) }}
          </span>
        </div>
        <div class="visit-context-pills">
          <StatusPill :label="recordStatusLabel(activeRecord.status)" :tone="recordStatusTone(activeRecord.status)" />
        </div>
      </section>

      <section v-if="isSignedOrAmended" class="immutability-bar" aria-label="Chính sách khóa bệnh án đã ký">
        <div>
          <strong>Hồ sơ đã được ký xác nhận</strong>
          <span>Bật chế độ Đính chính (Amendment) và ghi rõ lý do nếu cần bổ sung thông tin lâm sàng.</span>
        </div>
        <label class="amendment-toggle">
          <input v-model="amendmentMode" type="checkbox" />
          <span>Bổ sung / Đính chính (Amendment)</span>
        </label>
        <input
          v-if="amendmentMode"
          v-model="amendmentReason"
          type="text"
          class="reason-input"
          placeholder="Nhập lý do đính chính (bắt buộc)..."
        />
      </section>

      <section class="primary-apso-grid" aria-label="Assessment and Plan">
        <article class="apso-card apso-card--danger">
          <header class="section-heading">
            <span class="section-marker section-marker--danger" aria-hidden="true">A</span>
            <div>
              <h2>Assessment</h2>
              <p>Đánh giá lâm sàng và chẩn đoán</p>
            </div>
          </header>

          <textarea
            v-model="assessmentDraft"
            class="section-textarea"
            rows="4"
            :readonly="isApsoLocked"
            placeholder="Nhập đánh giá lâm sàng và chẩn đoán..."
          />
        </article>

        <article class="apso-card apso-card--success">
          <header class="section-heading">
            <span class="section-marker section-marker--success" aria-hidden="true">P</span>
            <div>
              <h2>Plan</h2>
              <p>Kế hoạch điều trị và theo dõi</p>
            </div>
            <AppButton label="e-Prescribe" @click="openEprescribeForm" />
          </header>

          <textarea
            v-model="planDraft"
            class="section-textarea"
            rows="4"
            :readonly="isApsoLocked"
            placeholder="Nhập kế hoạch điều trị, thuốc và hẹn tái khám..."
          />

          <div class="attachment-row" aria-label="File đính kèm">
            <button
              v-for="attachment in activeRecord.attachments"
              :key="attachment.id"
              type="button"
              @click="previewedAttachment = attachment"
            >
              📎 {{ attachment.fileName }}
            </button>
            <button type="button" class="add-attachment-btn" @click="showAttachmentForm = !showAttachmentForm">
              {{ showAttachmentForm ? "Đóng đính kèm" : "+ Đính kèm tài liệu" }}
            </button>
          </div>
        </article>
      </section>

      <section class="collapsed-apso-grid" aria-label="Subjective and Objective">
        <article class="collapsed-card" :class="{ 'collapsed-card--expanded': subjectiveExpanded }">
          <div class="collapsed-card__head">
            <span class="section-marker section-marker--neutral" aria-hidden="true">S</span>
            <div>
              <h2>S — Subjective</h2>
              <p>{{ subjectiveExpanded ? "Lời kể bệnh nhân, triệu chứng chủ quan" : (subjectiveDraft || "Lời kể bệnh nhân, triệu chứng chủ quan") }}</p>
            </div>
            <button type="button" @click="subjectiveExpanded = !subjectiveExpanded">
              {{ subjectiveExpanded ? "Thu gọn" : "Expand" }}
            </button>
          </div>
          <textarea
            v-if="subjectiveExpanded"
            v-model="subjectiveDraft"
            class="section-textarea"
            rows="3"
            :readonly="isApsoLocked"
            placeholder="Nhập triệu chứng chủ quan..."
          />
        </article>

        <article class="collapsed-card" :class="{ 'collapsed-card--expanded': objectiveExpanded }">
          <div class="collapsed-card__head">
            <span class="section-marker section-marker--info" aria-hidden="true">O</span>
            <div>
              <h2>O — Objective</h2>
              <p>{{ objectiveExpanded ? "Kết quả khám và xét nghiệm khách quan" : (objectiveDraft || "Kết quả khám và xét nghiệm khách quan") }}</p>
            </div>
            <button type="button" @click="objectiveExpanded = !objectiveExpanded">
              {{ objectiveExpanded ? "Thu gọn" : "Expand" }}
            </button>
          </div>
          <textarea
            v-if="objectiveExpanded"
            v-model="objectiveDraft"
            class="section-textarea"
            rows="3"
            :readonly="isApsoLocked"
            placeholder="Nhập kết quả khám thực thể và cận lâm sàng..."
          />
        </article>
      </section>

      <section class="apso-actions-bar">
        <div class="apso-actions-left">
          <AppButton
            :label="saving ? 'Đang lưu...' : isSignedOrAmended ? 'Lưu đính chính (Amendment)' : 'Lưu APSO'"
            :disabled="saving || isApsoLocked"
            @click="saveApsoSections"
          />
          <AppButton
            v-if="!isSignedOrAmended"
            label="Ký xác nhận bệnh án"
            variant="secondary"
            :disabled="saving"
            @click="showSignBox = !showSignBox"
          />
        </div>

        <div v-if="showSignBox && !isSignedOrAmended" class="sign-inline-box">
          <input
            v-model="signReason"
            type="text"
            class="reason-input"
            placeholder="Lý do ký xác nhận hồ sơ..."
          />
          <AppButton :label="saving ? 'Đang ký...' : 'Xác nhận ký'" :disabled="saving" @click="submitSignRecord" />
        </div>
      </section>

      <p v-if="recordsActionError" class="records-action-status records-action-status--error" role="alert">
        {{ recordsActionError }}
      </p>
      <p v-else-if="recordsActionStatus" class="records-action-status" role="status" aria-live="polite">
        {{ recordsActionStatus }}
      </p>

      <section v-if="showAttachmentForm" class="records-form-card" aria-labelledby="attachment-form-title">
        <div class="form-card-header">
          <h2 id="attachment-form-title">Thêm metadata tài liệu đính kèm</h2>
          <AppButton label="Đóng" variant="secondary" @click="showAttachmentForm = false" />
        </div>
        <div class="form-grid-3">
          <label class="form-field">
            <span>Tên file *</span>
            <input v-model="attachmentForm.fileName" type="text" placeholder="ECG_2026-05-18.pdf" />
          </label>
          <label class="form-field">
            <span>Loại nội dung</span>
            <input v-model="attachmentForm.contentType" type="text" placeholder="application/pdf" />
          </label>
          <label class="form-field">
            <span>Nhóm tài liệu</span>
            <select v-model="attachmentForm.category">
              <option value="diagnostic">Chẩn đoán</option>
              <option value="imaging">Hình ảnh / Siêu âm</option>
              <option value="laboratory">Xét nghiệm</option>
              <option value="other">Khác</option>
            </select>
          </label>
        </div>
        <div class="form-grid-3">
          <label class="form-field">
            <span>Dung lượng (bytes)</span>
            <input v-model.number="attachmentForm.fileSizeBytes" type="number" min="1" />
          </label>
          <label class="form-field">
            <span>Storage key</span>
            <input v-model="attachmentForm.storageKey" type="text" placeholder="Tự sinh nếu để trống" />
          </label>
          <label class="form-field">
            <span>Người tải lên</span>
            <input v-model="attachmentForm.uploadedBy" type="text" />
          </label>
        </div>
        <div class="form-actions">
          <AppButton :label="saving ? 'Đang lưu...' : 'Lưu đính kèm'" :disabled="saving" @click="submitAttachment" />
        </div>
      </section>

      <section v-if="showEprescribeForm" class="eprescribe-draft-card" aria-labelledby="eprescribe-form-title">
        <div class="form-card-header">
          <div>
            <p>e-Prescribe (PostgreSQL)</p>
            <h2 id="eprescribe-form-title">Kê đơn thuốc cho {{ activeRecord.patientName }}</h2>
          </div>
          <AppButton label="Đóng" variant="secondary" @click="showEprescribeForm = false" />
        </div>

        <div class="form-grid-2">
          <label class="form-field">
            <span>Bác sĩ kê toa *</span>
            <input v-model="prescriptionDraft.prescribedBy" type="text" />
          </label>
          <label class="form-field">
            <span>Chẩn đoán</span>
            <input v-model="prescriptionDraft.diagnosis" type="text" />
          </label>
        </div>

        <div class="rx-items-list">
          <div v-for="(item, index) in prescriptionDraft.items" :key="index" class="rx-item-row">
            <input v-model="item.medicationName" type="text" placeholder="Tên thuốc & hàm lượng *" />
            <input v-model="item.dosage" type="text" placeholder="Liều dùng (1 viên)" />
            <input v-model="item.frequency" type="text" placeholder="Tần suất (2 lần/ngày)" />
            <input v-model.number="item.durationDays" type="number" min="1" placeholder="Số ngày" />
            <input v-model="item.instructions" type="text" placeholder="Hướng dẫn dùng" />
            <button
              type="button"
              class="rx-remove-btn"
              :disabled="prescriptionDraft.items.length <= 1"
              @click="removePrescriptionItem(index)"
            >
              ×
            </button>
          </div>
        </div>

        <label class="form-field">
          <span>Lời dặn bác sĩ</span>
          <input v-model="prescriptionDraft.notes" type="text" placeholder="Uống sau ăn, tái khám khi có dấu hiệu bất thường..." />
        </label>

        <div class="form-actions">
          <AppButton label="+ Thêm thuốc" variant="secondary" @click="addPrescriptionItem" />
          <AppButton :label="saving ? 'Đang lưu...' : 'Kê đơn & Lưu'" :disabled="saving" @click="submitPrescription" />
        </div>
      </section>

      <section v-if="activeRecord.prescriptions.length > 0" class="prescriptions-list-card" aria-label="Danh sách đơn thuốc">
        <h3>Đơn thuốc đã kê ({{ activeRecord.prescriptions.length }})</h3>
        <article v-for="rx in activeRecord.prescriptions" :key="rx.id" class="prescription-card">
          <header>
            <strong>{{ rx.diagnosis || "Đơn thuốc ngoại trú" }}</strong>
            <StatusPill :label="rx.status" tone="success" />
          </header>
          <span>BS: {{ rx.prescribedBy }} · {{ formatDateTime(rx.createdAtUtc) }}</span>
          <ul>
            <li v-for="(med, idx) in rx.items" :key="idx">
              <strong>{{ med.medicationName }}</strong> — {{ med.dosage }}, {{ med.frequency }} ({{ med.durationDays }} ngày)
              <span v-if="med.instructions"> · {{ med.instructions }}</span>
            </li>
          </ul>
          <small v-if="rx.notes">Ghi chú: {{ rx.notes }}</small>
        </article>
      </section>

      <section v-if="previewedAttachment" class="attachment-preview-card" aria-labelledby="attachment-preview-title">
        <p>Chi tiết tài liệu đính kèm</p>
        <h2 id="attachment-preview-title">{{ previewedAttachment.fileName }}</h2>
        <span>
          {{ previewedAttachment.contentType }} · {{ formatFileSize(previewedAttachment.fileSizeBytes) }} ·
          Nhóm: {{ previewedAttachment.category }} · Tải lên bởi {{ previewedAttachment.uploadedBy }}
        </span>
        <small>Storage key: {{ previewedAttachment.storageKey }} · {{ formatDateTime(previewedAttachment.createdAtUtc) }}</small>
      </section>
    </template>
  </section>
</template>

<style scoped>
.records-page {
  display: grid;
  gap: var(--space-4);
}

.records-toolbar,
.records-form-card,
.visit-context-card,
.immutability-bar,
.apso-card,
.collapsed-card,
.prescriptions-list-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.records-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: end;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 14px 16px;
}

.toolbar-selects {
  display: flex;
  flex: 1 1 520px;
  flex-wrap: wrap;
  gap: var(--space-3);
}

.toolbar-field,
.form-field {
  min-width: 220px;
  flex: 1 1 220px;
  display: grid;
  gap: 4px;
}

.toolbar-field span,
.form-field span {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.toolbar-field select,
.form-field input,
.form-field select,
.form-field textarea,
.reason-input,
.rx-item-row input {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 8px 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.toolbar-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.records-form-card,
.prescriptions-list-card {
  display: grid;
  gap: var(--space-3);
  padding: 16px;
}

.form-card-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.form-card-header h2,
.prescriptions-list-card h3 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
}

.form-grid-3 {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
}

.form-grid-2 {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.form-actions {
  display: flex;
  justify-content: flex-end;
  gap: var(--space-2);
}

.visit-context-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 14px 16px;
}

.visit-context-main {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.visit-context-main strong {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 20px;
}

.visit-context-main span {
  color: var(--color-text-secondary);
  font-size: 12px;
}

.signed-meta {
  color: var(--color-status-success) !important;
  font-weight: 700;
}

.immutability-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 12px 16px;
  border-color: color-mix(in srgb, var(--color-status-warning) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-warning) 8%, var(--color-surface-elevated));
}

.immutability-bar div {
  display: grid;
  gap: 2px;
}

.immutability-bar strong {
  color: var(--color-text-primary);
  font-size: 12px;
}

.immutability-bar span {
  color: var(--color-text-secondary);
  font-size: 11px;
}

.amendment-toggle {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12px;
  font-weight: 800;
  color: var(--color-text-primary);
}

.reason-input {
  min-width: 260px;
  flex: 1 1 260px;
  background: var(--color-surface-elevated);
}

.primary-apso-grid,
.collapsed-apso-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.apso-card {
  display: grid;
  align-content: start;
  gap: var(--space-3);
  border-width: 2px;
  border-color: var(--section-color, var(--color-border-subtle));
  padding: 18px 20px;
}

.apso-card--danger {
  --section-color: var(--color-status-danger);
}

.apso-card--success {
  --section-color: var(--color-status-success);
}

.section-heading {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.section-heading div {
  min-width: 0;
  display: flex;
  align-items: baseline;
  gap: var(--space-2);
}

.section-heading h2,
.section-heading p,
.collapsed-card h2,
.collapsed-card p {
  margin: 0;
}

.section-heading h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
  line-height: 24px;
  white-space: nowrap;
}

.section-heading p {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 15px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.section-heading :deep(.app-button) {
  min-height: 26px;
  margin-left: auto;
  padding: 0 8px;
  border-radius: 6px;
  font-size: 11px;
}

.section-textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  line-height: 20px;
  resize: vertical;
}

.section-textarea[readonly] {
  opacity: 0.85;
  cursor: not-allowed;
}

.section-marker {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--marker-color, var(--color-text-secondary));
  color: var(--color-on-brand);
  font-size: 14px;
  font-weight: 900;
}

.section-marker--danger {
  --marker-color: var(--color-status-danger);
}

.section-marker--success {
  --marker-color: var(--color-status-success);
}

.section-marker--neutral {
  --marker-color: var(--color-text-secondary);
}

.section-marker--info {
  --marker-color: var(--color-status-info);
}

.attachment-row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
  padding-top: 4px;
}

.attachment-row button {
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 4px 8px;
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
}

.attachment-row .add-attachment-btn {
  color: var(--color-text-secondary);
}

.collapsed-card {
  display: grid;
  gap: var(--space-2);
  padding: 14px 18px;
}

.collapsed-card__head {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-3);
}

.collapsed-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 900;
  line-height: 18px;
}

.collapsed-card p {
  overflow: hidden;
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 15px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.collapsed-card__head button {
  border: 0;
  padding: 0;
  color: var(--color-brand-primary);
  background: transparent;
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
  white-space: nowrap;
}

.apso-actions-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
}

.apso-actions-left,
.sign-inline-box {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-2);
}

.records-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.records-action-status--error {
  border-color: color-mix(in srgb, var(--color-status-danger) 40%, var(--color-border-subtle));
  color: var(--color-status-danger);
}

.eprescribe-draft-card,
.attachment-preview-card {
  display: grid;
  gap: var(--space-3);
  border: 1px solid color-mix(in srgb, var(--color-status-success) 36%, var(--color-border-subtle));
  border-radius: 12px;
  padding: 16px;
  background: color-mix(in srgb, var(--color-status-success) 6%, var(--color-surface-elevated));
}

.attachment-preview-card {
  gap: var(--space-2);
  border-color: color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-info) 6%, var(--color-surface-elevated));
}

.eprescribe-draft-card p,
.eprescribe-draft-card h2,
.attachment-preview-card p,
.attachment-preview-card h2,
.attachment-preview-card span,
.attachment-preview-card small {
  margin: 0;
}

.eprescribe-draft-card p,
.attachment-preview-card p {
  color: var(--color-status-success);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.attachment-preview-card p {
  color: var(--color-status-info);
}

.rx-items-list {
  display: grid;
  gap: var(--space-2);
}

.rx-item-row {
  display: grid;
  grid-template-columns: 1.4fr 0.8fr 1fr 0.6fr 1.4fr auto;
  gap: var(--space-2);
  align-items: center;
}

.rx-remove-btn {
  width: 30px;
  height: 30px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  background: var(--color-surface-elevated);
  color: var(--color-status-danger);
  font-weight: 900;
  cursor: pointer;
}

.prescription-card {
  display: grid;
  gap: 6px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 12px;
  background: var(--color-surface-muted);
}

.prescription-card header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.prescription-card span,
.prescription-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
}

.prescription-card ul {
  margin: 0;
  padding-left: 18px;
  font-size: 12px;
  color: var(--color-text-primary);
}

@media (max-width: 980px) {
  .primary-apso-grid,
  .collapsed-apso-grid,
  .form-grid-3,
  .form-grid-2,
  .rx-item-row {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
