<script setup lang="ts">
import { builderPublishHistoryRows } from "../components/websiteBuilderContentModel";
</script>

<template>
  <section class="publish-history-page" aria-labelledby="publish-history-title">
    <header class="publish-history-header">
      <div>
        <h2 id="publish-history-title">Lịch sử publish (24)</h2>
        <p>Version snapshots từ Website CMS service. Diff và rollback đang là handoff UI cho Phase 4.4.</p>
      </div>
      <button type="button">Export log</button>
    </header>

    <div class="history-list" role="table" aria-label="Publish history">
      <article v-for="row in builderPublishHistoryRows" :key="row.id" class="history-row" role="row">
        <span class="version-badge" :data-live="row.isLive">{{ row.versionLabel }}</span>
        <strong>{{ row.publishedAt }}</strong>
        <span>{{ row.actor }}</span>
        <p>{{ row.summary }}</p>
        <div class="row-actions">
          <button type="button">View diff</button>
          <button type="button">Rollback</button>
        </div>
      </article>
    </div>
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
.row-actions {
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

@media (max-width: 820px) {
  .publish-history-header,
  .history-row {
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
}
</style>
