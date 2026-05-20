<script setup lang="ts">
import { computed, ref } from "vue";
import {
  builderPublishHistoryRows,
  builderPublishRetentionNote,
  getBuilderPublishHistoryActionMessage,
  getBuilderPublishHistoryDiffRows,
  type BuilderPublishHistoryAction
} from "../components/websiteBuilderContentModel";

const selectedHistoryId = ref(builderPublishHistoryRows[1]?.id ?? builderPublishHistoryRows[0].id);
const activeHistoryAction = ref<BuilderPublishHistoryAction>("diff");
const actionStatus = ref("Diff preview v23 đang mở ở chế độ UI-only.");

const selectedHistoryRow = computed(
  () => builderPublishHistoryRows.find((row) => row.id === selectedHistoryId.value) ?? builderPublishHistoryRows[0]
);

const selectedDiffRows = computed(() => getBuilderPublishHistoryDiffRows(selectedHistoryRow.value.id));

function selectHistoryAction(rowId: string, action: BuilderPublishHistoryAction) {
  const row = builderPublishHistoryRows.find((item) => item.id === rowId);

  if (!row) {
    return;
  }

  selectedHistoryId.value = row.id;
  activeHistoryAction.value = action;
  actionStatus.value = getBuilderPublishHistoryActionMessage(row, action);
}
</script>

<template>
  <section class="publish-history-page" aria-labelledby="publish-history-title">
    <header class="publish-history-header">
      <div>
        <h2 id="publish-history-title">Lịch sử publish (24)</h2>
        <p>Version snapshots từ Website CMS service. Diff và rollback đang là handoff UI cho Phase 4.4.</p>
      </div>
      <button type="button" @click="selectHistoryAction(selectedHistoryRow.id, 'export')">Export log</button>
    </header>

    <div class="history-list" role="table" aria-label="Publish history">
      <article
        v-for="row in builderPublishHistoryRows"
        :key="row.id"
        class="history-row"
        role="row"
        :data-selected="row.id === selectedHistoryRow.id"
      >
        <span class="version-badge" :data-live="row.isLive">{{ row.versionLabel }}</span>
        <strong>{{ row.publishedAt }}</strong>
        <span>{{ row.actor }}</span>
        <p>{{ row.summary }}</p>
        <div class="row-actions">
          <button
            type="button"
            :aria-pressed="row.id === selectedHistoryRow.id && activeHistoryAction === 'diff'"
            @click="selectHistoryAction(row.id, 'diff')"
          >
            View diff
          </button>
          <button
            type="button"
            :aria-pressed="row.id === selectedHistoryRow.id && activeHistoryAction === 'rollback'"
            @click="selectHistoryAction(row.id, 'rollback')"
          >
            Rollback
          </button>
        </div>
      </article>
    </div>

    <aside class="history-detail-panel" aria-labelledby="history-detail-title">
      <div class="history-detail-heading">
        <div>
          <span>{{ activeHistoryAction === "rollback" ? "Rollback handoff" : "Side-by-side diff" }}</span>
          <h3 id="history-detail-title">{{ selectedHistoryRow.versionLabel }} · {{ selectedHistoryRow.publishedAt }}</h3>
        </div>
        <strong>{{ selectedHistoryRow.actor }}</strong>
      </div>

      <div class="diff-grid" aria-label="Side-by-side diff preview">
        <div class="diff-column">
          <h4>Before</h4>
          <p v-for="item in selectedDiffRows" :key="`${item.id}-before`">
            <strong>{{ item.label }}</strong>
            {{ item.before }}
          </p>
        </div>
        <div class="diff-column">
          <h4>After</h4>
          <p v-for="item in selectedDiffRows" :key="`${item.id}-after`">
            <strong>{{ item.label }}</strong>
            {{ item.after }}
          </p>
        </div>
      </div>

      <p class="retention-note">{{ builderPublishRetentionNote }}</p>
      <p class="history-action-status" role="status" aria-live="polite">{{ actionStatus }}</p>
    </aside>
  </section>
</template>

<style scoped>
.publish-history-page {
  min-width: 0;
  display: grid;
  gap: 12px;
}

.publish-history-header,
.history-row,
.row-actions,
.history-detail-heading {
  min-width: 0;
  display: flex;
  align-items: center;
}

.publish-history-header {
  justify-content: space-between;
  gap: 16px;
}

h2,
p {
  margin: 0;
}

h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.publish-history-header p {
  margin-top: 4px;
  color: var(--color-text-muted);
  font-size: 12px;
  line-height: 18px;
}

.publish-history-header button,
.row-actions button {
  min-height: 30px;
  border: 1px solid var(--color-border-strong);
  border-radius: 6px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.row-actions button[aria-pressed="true"] {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.history-list {
  min-width: 0;
  overflow: hidden;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.history-row {
  gap: 16px;
  min-height: 52px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 12px 18px;
}

.history-row[data-selected="true"] {
  background: var(--color-surface-muted);
}

.history-row:last-child {
  border-bottom: 0;
}

.version-badge {
  border-radius: 5px;
  padding: 4px 7px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 800;
  line-height: 11px;
}

.version-badge[data-live="true"] {
  background: var(--color-status-success);
  color: var(--color-on-brand);
}

.history-row strong,
.history-row span,
.history-row p {
  font-size: 12px;
  line-height: 16px;
}

.history-row strong {
  flex: 0 0 112px;
  color: var(--color-text-primary);
}

.history-row > span:not(.version-badge) {
  flex: 0 0 92px;
  color: var(--color-text-muted);
}

.history-row p {
  min-width: 0;
  flex: 1 1 auto;
  color: var(--color-text-primary);
}

.row-actions {
  gap: 8px;
  margin-left: auto;
}

.history-detail-panel {
  min-width: 0;
  display: grid;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 14px;
  background: var(--color-surface-elevated);
}

.history-detail-heading {
  justify-content: space-between;
  gap: 12px;
}

.history-detail-heading span {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  letter-spacing: 0;
  line-height: 14px;
  text-transform: uppercase;
}

h3,
h4 {
  margin: 0;
  color: var(--color-text-primary);
}

h3 {
  margin-top: 2px;
  font-size: 14px;
  line-height: 18px;
}

.history-detail-heading > strong {
  color: var(--color-text-muted);
  font-size: 12px;
  line-height: 16px;
  white-space: nowrap;
}

.diff-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.diff-column {
  min-width: 0;
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 12px;
  background: var(--color-surface-muted);
}

h4 {
  font-size: 12px;
  line-height: 16px;
}

.diff-column p,
.retention-note,
.history-action-status {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.diff-column strong {
  display: block;
  color: var(--color-text-primary);
}

.retention-note {
  border: 1px solid var(--color-status-warning);
  border-radius: 8px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  color: var(--color-text-primary);
}

.history-action-status {
  color: var(--color-text-muted);
}

@media (max-width: 820px) {
  .publish-history-header,
  .history-row,
  .history-detail-heading {
    align-items: flex-start;
    flex-direction: column;
  }

  .history-row {
    gap: 8px;
  }

  .history-row strong,
  .history-row > span:not(.version-badge) {
    flex-basis: auto;
  }

  .row-actions {
    margin-left: 0;
  }

  .diff-grid {
    grid-template-columns: 1fr;
  }
}
</style>
