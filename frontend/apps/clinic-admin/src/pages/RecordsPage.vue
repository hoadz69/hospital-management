<script setup lang="ts">
import { computed, ref } from "vue";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildRecordsApsoSections,
  createRecordsAttachmentPreviewDraft,
  createRecordsEprescribeDraft,
  createRecordsApsoDraft,
  expandRecordsApsoSection,
  recordsApsoAttachments,
  visitContext,
  type RecordsAttachmentPreviewDraft,
  type RecordsEprescribeDraft,
  type RecordsApsoSection,
  type RecordsApsoSectionTone
} from "../components/recordsApsoModel";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const recordsActionStatus = ref("");
const sections = ref(createRecordsApsoDraft(buildRecordsApsoSections()));
const eprescribeDraft = ref<RecordsEprescribeDraft | null>(null);
const attachmentPreviewDraft = ref<RecordsAttachmentPreviewDraft | null>(null);
const primarySections = computed(() => sections.value.filter((section) => !section.collapsed));
const collapsedSections = computed(() => sections.value.filter((section) => section.collapsed));

function sectionClass(section: RecordsApsoSection) {
  return `apso-card apso-card--${section.tone}`;
}

function markerClass(tone: RecordsApsoSectionTone) {
  return `section-marker section-marker--${tone}`;
}

function statusTone(): PillTone {
  return "success";
}

function recordRecordsAction(action: "prescribe" | "expand", section?: RecordsApsoSection) {
  if (action === "prescribe") {
    eprescribeDraft.value = createRecordsEprescribeDraft(section, recordsApsoAttachments, visitContext);
    recordsActionStatus.value =
      eprescribeDraft.value?.statusMessage ??
      "Khong tao duoc draft e-Prescribe vi thieu Plan section trong ho so APSO.";
    return;
  }

  if (section) {
    sections.value = expandRecordsApsoSection(sections.value, section.key);
  }
  recordsActionStatus.value =
    `Da mo ${section?.title ?? "section"} trong APSO draft local; EMR section detail/audit persistence van la backend slice sau.`;
}

function previewAttachment(attachmentId: string) {
  attachmentPreviewDraft.value = createRecordsAttachmentPreviewDraft(attachmentId, recordsApsoAttachments, visitContext);
  recordsActionStatus.value =
    attachmentPreviewDraft.value?.statusMessage ??
    "Khong tao duoc preview attachment vi file khong co trong APSO draft.";
}
</script>

<template>
  <section class="records-page">
    <StatePanel
      v-if="loading"
      title="Dang tai ho so kham"
      description="Records APSO se hien thi noi dung scan-first theo Figma V3."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Khong tai duoc ho so kham"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="visit-context-card" aria-label="Thong tin lan kham">
        <strong>{{ visitContext.summary }}</strong>
        <StatusPill :label="visitContext.statusLabel" :tone="statusTone()" />
      </section>

      <section class="primary-apso-grid" aria-label="Assessment and Plan">
        <article v-for="section in primarySections" :key="section.key" :class="sectionClass(section)">
          <header class="section-heading">
            <span :class="markerClass(section.tone)" aria-hidden="true">{{ section.marker }}</span>
            <div>
              <h2>{{ section.title }}</h2>
              <p>{{ section.helper }}</p>
            </div>
            <AppButton v-if="section.key === 'plan'" label="e-Prescribe" @click="recordRecordsAction('prescribe', section)" />
          </header>

          <p class="section-body">{{ section.body }}</p>

          <div v-if="section.key === 'plan'" class="attachment-row" aria-label="File dinh kem">
            <button v-for="attachment in recordsApsoAttachments" :key="attachment.id" type="button" @click="previewAttachment(attachment.id)">
              {{ attachment.label }}
            </button>
          </div>
        </article>
      </section>

      <section class="collapsed-apso-grid" aria-label="Subjective and Objective">
        <article v-for="section in collapsedSections" :key="section.key" class="collapsed-card">
          <span :class="markerClass(section.tone)" aria-hidden="true">{{ section.marker }}</span>
          <div>
            <h2>{{ section.title }}</h2>
            <p>{{ section.helper }}</p>
          </div>
          <button type="button" @click="recordRecordsAction('expand', section)">Expand</button>
        </article>
      </section>

      <p v-if="recordsActionStatus" class="records-action-status" role="status" aria-live="polite">
        {{ recordsActionStatus }}
      </p>

      <section v-if="eprescribeDraft" class="eprescribe-draft-card" aria-labelledby="eprescribe-draft-title">
        <p>Local prescription draft</p>
        <h2 id="eprescribe-draft-title">e-Prescribe cho {{ eprescribeDraft.patient }}</h2>
        <span>{{ eprescribeDraft.visitSummary }}</span>
        <strong>{{ eprescribeDraft.medicationSummary }}</strong>
        <small>{{ eprescribeDraft.attachmentCount }} file dinh kem; EMR/e-prescribe API va audit trail van la backend slice sau.</small>
      </section>

      <section v-if="attachmentPreviewDraft" class="attachment-preview-card" aria-labelledby="attachment-preview-title">
        <p>Local attachment preview</p>
        <h2 id="attachment-preview-title">{{ attachmentPreviewDraft.fileName }}</h2>
        <span>{{ attachmentPreviewDraft.patient }} · {{ attachmentPreviewDraft.visitSummary }}</span>
        <small>Preview local; file download API, audit trail va attachment persistence van la backend slice sau.</small>
      </section>
    </template>
  </section>
</template>

<style scoped>
.records-page {
  display: grid;
  gap: var(--space-4);
}

.visit-context-card,
.apso-card,
.collapsed-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.visit-context-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 14px 16px;
}

.visit-context-card strong {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 18px;
  text-overflow: ellipsis;
  white-space: nowrap;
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
.section-body,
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

.eprescribe-draft-card,
.attachment-preview-card {
  display: grid;
  gap: var(--space-2);
  border: 1px solid color-mix(in srgb, var(--color-status-success) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-success) 8%, var(--color-surface-elevated));
}

.attachment-preview-card {
  border-color: color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.eprescribe-draft-card p,
.eprescribe-draft-card h2,
.eprescribe-draft-card span,
.eprescribe-draft-card strong,
.eprescribe-draft-card small,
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
  line-height: 15px;
  text-transform: uppercase;
}

.attachment-preview-card p {
  color: var(--color-status-info);
}

.eprescribe-draft-card h2,
.attachment-preview-card h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
}

.eprescribe-draft-card span,
.eprescribe-draft-card small,
.attachment-preview-card span,
.attachment-preview-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.eprescribe-draft-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 21px;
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

.section-body {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 22px;
}

.attachment-row {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
  padding-top: 6px;
}

.attachment-row button {
  border: 0;
  border-radius: 6px;
  padding: 0;
  background: transparent;
  color: var(--color-brand-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  line-height: 15px;
  cursor: pointer;
}

.attachment-row button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

.collapsed-card {
  min-height: 64px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-3);
  padding: 14px 18px;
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

.collapsed-card button {
  border: 0;
  padding: 0;
  color: var(--color-text-secondary);
  background: transparent;
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
  white-space: nowrap;
}

.collapsed-card button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

@media (max-width: 980px) {
  .primary-apso-grid,
  .collapsed-apso-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .visit-context-card {
    align-items: flex-start;
    flex-direction: column;
  }

  .visit-context-card strong {
    white-space: normal;
  }

  .section-heading,
  .section-heading div {
    align-items: flex-start;
    flex-direction: column;
  }

  .section-heading :deep(.app-button) {
    width: 100%;
    margin-left: 0;
  }

  .apso-card,
  .collapsed-card {
    border-radius: 10px;
  }

  .collapsed-card {
    grid-template-columns: auto minmax(0, 1fr);
  }

  .collapsed-card button {
    grid-column: 2;
    justify-self: start;
  }
}
</style>
