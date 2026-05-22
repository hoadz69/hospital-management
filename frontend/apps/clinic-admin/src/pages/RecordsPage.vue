<script setup lang="ts">
import { computed, ref } from "vue";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildRecordsApsoSections,
  createRecordsApsoDraft,
  expandRecordsApsoSection,
  recordsApsoAttachments,
  visitContext,
  type RecordsApsoSection,
  type RecordsApsoSectionTone
} from "../components/recordsApsoModel";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const recordsActionStatus = ref("");
const sections = ref(createRecordsApsoDraft(buildRecordsApsoSections()));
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
    recordsActionStatus.value =
      "UI-only: e-Prescribe chờ EMR/e-prescribe contract và audit trail; chưa gọi persistence.";
    return;
  }

  if (section) {
    sections.value = expandRecordsApsoSection(sections.value, section.key);
  }
  recordsActionStatus.value =
    `Da mo ${section?.title ?? "section"} trong APSO draft local; EMR section detail/audit persistence van la backend slice sau.`;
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
            <AppButton v-if="section.key === 'plan'" label="e-Prescribe" @click="recordRecordsAction('prescribe')" />
          </header>

          <p class="section-body">{{ section.body }}</p>

          <div v-if="section.key === 'plan'" class="attachment-row" aria-label="File dinh kem">
            <span v-for="attachment in recordsApsoAttachments" :key="attachment.id">
              {{ attachment.label }}
            </span>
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

.attachment-row span {
  border-radius: 6px;
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 800;
  line-height: 15px;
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
