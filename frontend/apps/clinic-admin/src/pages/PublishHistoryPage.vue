<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type {
  WebsitePublishHistoryExportResponse,
  WebsitePublishHistoryItem,
  WebsitePublishRollbackResponse
} from "@clinic-saas/shared-types";
import {
  buildBuilderPublishHistoryCsv,
  buildBuilderPublishHistoryExportFileName,
  builderPublishHistoryRows,
  builderPublishRetentionNote,
  getBuilderPublishHistoryActionMessage,
  getBuilderPublishHistoryDiffRows,
  type BuilderPublishHistoryRow,
  type BuilderPublishHistoryDiffRow,
  type BuilderPublishHistoryAction
} from "../components/websiteBuilderContentModel";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

const historyRows = ref<BuilderPublishHistoryRow[]>([...builderPublishHistoryRows]);
const selectedHistoryId = ref(builderPublishHistoryRows[1]?.id ?? builderPublishHistoryRows[0].id);
const activeHistoryAction = ref<BuilderPublishHistoryAction>("diff");
const actionStatus = ref("Diff preview v23 đang mở từ dữ liệu mock.");
const loadingHistory = ref(false);
const loadingError = ref("");
const dataSource = ref<"api" | "mock">("mock");
const diffRowsByVersion = ref<Record<string, BuilderPublishHistoryDiffRow[]>>({});
const auditRows = ref<{
  id: string;
  label: string;
  detail: string;
  status: string;
  createdAt: string;
  sortKey: string;
}[]>([]);
const historyActionDraft = ref<{
  action: Exclude<BuilderPublishHistoryAction, "export">;
  versionLabel: string;
  publishedAt: string;
  actor: string;
  diffRowCount: number;
  statusMessage: string;
} | null>(null);

const dataSourceLabel = computed(() => (dataSource.value === "api" ? "API-backed" : "Mock fallback"));

const selectedHistoryRow = computed(
  () => historyRows.value.find((row) => row.id === selectedHistoryId.value) ?? historyRows.value[0]
);

const selectedDiffRows = computed(() => {
  const row = selectedHistoryRow.value;
  if (!row) {
    return [];
  }

  const apiRows = diffRowsByVersion.value[row.id] ?? [];
  if (apiRows.length > 0) {
    return apiRows;
  }

  const staticRows = getBuilderPublishHistoryDiffRows(row.id);
  if (staticRows.length > 0) {
    return staticRows;
  }

  return [
    {
      id: `${row.id}-metadata`,
      label: "Publish metadata",
      before: "Version trước đó trong Website CMS",
      after: row.summary
    }
  ];
});

function formatPublishedAt(value: string): string {
  const publishedAt = new Date(value);
  if (Number.isNaN(publishedAt.getTime())) {
    return value || "Chưa có thời điểm";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit",
    year: "numeric"
  }).format(publishedAt);
}

function toHistoryRow(item: WebsitePublishHistoryItem, index: number): BuilderPublishHistoryRow {
  const version = item.version.trim() || `version-${index + 1}`;
  const status = item.status.trim() || "published";

  return {
    id: version,
    versionLabel: index === 0 && status === "published" ? "LIVE" : version,
    publishedAt: formatPublishedAt(item.publishedAt),
    actor: item.publishedBy ?? "Website CMS",
    summary: `Website CMS ${status} snapshot ${version}`,
    isLive: index === 0 && status === "published",
    canRestore: item.canRestore
  };
}

function toDiffRows(rows: Awaited<ReturnType<typeof websiteSettingsClient.getPublishDiff>>["rows"]): BuilderPublishHistoryDiffRow[] {
  return rows.map((row) => ({
    id: row.key,
    label: row.label,
    before: row.before,
    after: row.after
  }));
}

function toExportAuditRow(item: WebsitePublishHistoryExportResponse) {
  return {
    id: `export-${item.requestId}`,
    label: `Export ${item.format.toUpperCase()}`,
    detail: `${item.itemCount} snapshot · ${item.requestedBy}`,
    status: item.status,
    createdAt: formatPublishedAt(item.createdAt),
    sortKey: item.createdAt
  };
}

function toRollbackAuditRow(item: WebsitePublishRollbackResponse) {
  return {
    id: `rollback-${item.requestId}`,
    label: `Rollback ${item.sourceVersion}`,
    detail: `${item.auditReason} · ${item.requestedBy}`,
    status: item.status,
    createdAt: formatPublishedAt(item.createdAt),
    sortKey: item.createdAt
  };
}

async function loadPublishAuditHistory() {
  try {
    const [exports, rollbacks] = await Promise.all([
      websiteSettingsClient.listPublishHistoryExports(3),
      websiteSettingsClient.listPublishRollbackRequests(3)
    ]);
    auditRows.value = [
      ...exports.items.map(toExportAuditRow),
      ...rollbacks.items.map(toRollbackAuditRow)
    ]
      .sort((left, right) => right.sortKey.localeCompare(left.sortKey))
      .slice(0, 4);
  } catch {
    auditRows.value = [];
  }
}

async function loadPublishHistory() {
  loadingHistory.value = true;
  loadingError.value = "";
  historyActionDraft.value = null;
  try {
    const history = await websiteSettingsClient.getPublishHistory();
    dataSource.value = history.source;
    if (history.items.length > 0) {
      historyRows.value = history.items.map(toHistoryRow);
      selectedHistoryId.value = historyRows.value[0]!.id;
      actionStatus.value = `${dataSourceLabel.value}: đã tải ${history.items.length} publish snapshot từ Website CMS.`;
      return;
    }

    historyRows.value = [];
    selectedHistoryId.value = "";
    actionStatus.value = `${dataSourceLabel.value}: Website CMS chưa có publish snapshot.`;
  } catch (error) {
    loadingError.value = error instanceof Error ? error.message : "Không tải được lịch sử publish.";
    dataSource.value = "mock";
    historyRows.value = [...builderPublishHistoryRows];
    selectedHistoryId.value = historyRows.value[0]?.id ?? "";
  } finally {
    loadingHistory.value = false;
    await loadPublishAuditHistory();
  }
}

async function selectHistoryAction(rowId: string, action: BuilderPublishHistoryAction) {
  const row = historyRows.value.find((item) => item.id === rowId);

  if (!row) {
    return;
  }

  selectedHistoryId.value = row.id;
  activeHistoryAction.value = action;
  if (action === "export") {
    historyActionDraft.value = null;
    let exportSource: "api" | "mock" = dataSource.value;
    let exportStatus = "";
    try {
      const exportAudit = await websiteSettingsClient.recordPublishHistoryExport({
        requestedBy: "clinic-admin-ui",
        auditReason: `publish history export for ${historyRows.value.length} snapshots`,
        format: "csv"
      });
      exportSource = exportAudit.source;
      exportStatus = ` audit ${exportAudit.status} (${exportAudit.itemCount} snapshot).`;
    } catch {
      exportStatus = " audit chưa gửi được, vẫn export CSV local.";
    }

    const fileName = buildBuilderPublishHistoryExportFileName(dataSource.value);
    const csv = buildBuilderPublishHistoryCsv(historyRows.value);
    const blob = new Blob([csv], { type: "text/csv;charset=utf-8" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.click();
    URL.revokeObjectURL(url);
    dataSource.value = exportSource;
    actionStatus.value =
      `${dataSourceLabel.value}: đã tạo ${fileName} từ ${historyRows.value.length} publish snapshot.${exportStatus}`;
    return;
  }

  if (action === "diff") {
    try {
      const diff = await websiteSettingsClient.getPublishDiff(row.id);
      diffRowsByVersion.value = {
        ...diffRowsByVersion.value,
        [row.id]: toDiffRows(diff.rows)
      };
      dataSource.value = diff.source;
    } catch {
      diffRowsByVersion.value = {
        ...diffRowsByVersion.value,
        [row.id]: [...selectedDiffRows.value]
      };
    }
  }

  let rollbackStatus: string | null = null;
  if (action === "rollback") {
    if (!row.canRestore) {
      historyActionDraft.value = {
        action,
        versionLabel: row.versionLabel,
        publishedAt: row.publishedAt,
        actor: row.actor,
        diffRowCount: selectedDiffRows.value.length,
        statusMessage: `${dataSourceLabel.value}: ${row.versionLabel} đang là bản LIVE hoặc không có snapshot restore an toàn; chỉ cho phép xem diff/export.`
      };
      actionStatus.value = historyActionDraft.value.statusMessage;
      return;
    }

    try {
      const restore = await websiteSettingsClient.restorePublishSnapshot(row.id, {
        requestedBy: "clinic-admin-ui",
        auditReason: `restore requested for ${row.id}`
      });
      dataSource.value = restore.source;
      rollbackStatus = `${dataSourceLabel.value}: đã restore ${restore.restoredPages} page, ${restore.restoredSliders} slider từ ${row.versionLabel}; status ${restore.status}.`;
    } catch {
      rollbackStatus = `${dataSourceLabel.value}: restore chưa gửi được, giữ local rollback draft cho ${row.versionLabel}.`;
    }
  }

  historyActionDraft.value = {
    action,
    versionLabel: row.versionLabel,
    publishedAt: row.publishedAt,
    actor: row.actor,
    diffRowCount: selectedDiffRows.value.length,
    statusMessage:
      action === "diff"
        ? `${dataSourceLabel.value}: đã tải diff metadata cho ${row.versionLabel}; restore API đã sẵn sàng khi chọn rollback.`
        : rollbackStatus ?? `${dataSourceLabel.value}: ${getBuilderPublishHistoryActionMessage(row, action)}`
  };
  actionStatus.value = historyActionDraft.value.statusMessage;
}

onMounted(loadPublishHistory);
</script>

<template>
  <section class="publish-history-page" aria-labelledby="publish-history-title">
    <header class="publish-history-header">
      <div>
        <h2 id="publish-history-title">Lịch sử publish ({{ historyRows.length }})</h2>
        <p>{{ dataSourceLabel }} version snapshots từ Website CMS. Rollback chỉ bật cho snapshot restorable.</p>
      </div>
      <button type="button" :disabled="!selectedHistoryRow" @click="selectHistoryAction(selectedHistoryRow.id, 'export')">
        Export log
      </button>
    </header>

    <p v-if="loadingHistory" class="history-action-status" role="status">Đang tải publish history từ Website CMS...</p>
    <p v-else-if="loadingError" class="history-action-status" role="alert">{{ loadingError }}</p>

    <div class="history-list" role="table" aria-label="Publish history">
      <p v-if="!loadingHistory && historyRows.length === 0" class="history-empty">
        Chưa có publish snapshot từ Website CMS.
      </p>
      <article
        v-for="row in historyRows"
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
            :disabled="!row.canRestore"
            @click="selectHistoryAction(row.id, 'rollback')"
          >
            Rollback
          </button>
        </div>
      </article>
    </div>

    <aside v-if="selectedHistoryRow" class="history-detail-panel" aria-labelledby="history-detail-title">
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
      <section v-if="historyActionDraft" class="history-local-draft-card" aria-labelledby="history-local-draft-title">
        <p>{{ historyActionDraft.action === "rollback" ? "Rollback request" : "Diff metadata" }}</p>
        <h4 id="history-local-draft-title">{{ historyActionDraft.versionLabel }}</h4>
        <span>{{ historyActionDraft.publishedAt }} · {{ historyActionDraft.actor }}</span>
        <small>{{ historyActionDraft.diffRowCount }} diff row; rollback restore chỉ chạy khi snapshot được API đánh dấu restorable.</small>
      </section>
      <section class="history-audit-panel" aria-labelledby="history-audit-title">
        <div class="history-audit-heading">
          <p id="history-audit-title">Recent audit</p>
          <span>{{ auditRows.length }} row</span>
        </div>
        <div v-if="auditRows.length > 0" class="history-audit-list">
          <p v-for="item in auditRows" :key="item.id">
            <strong>{{ item.label }}</strong>
            <span>{{ item.status }} · {{ item.createdAt }}</span>
            <small>{{ item.detail }}</small>
          </p>
        </div>
        <small v-else>Chưa có export/rollback audit từ Website CMS runtime.</small>
      </section>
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

.publish-history-header button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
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

.history-empty {
  padding: 18px;
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 700;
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

.history-local-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 12px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.history-audit-panel {
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 12px;
  background: var(--color-surface-muted);
}

.history-audit-heading,
.history-audit-list p {
  min-width: 0;
  display: flex;
  align-items: center;
}

.history-audit-heading {
  justify-content: space-between;
  gap: 12px;
}

.history-audit-heading p,
.history-audit-heading span,
.history-audit-list p,
.history-audit-list strong,
.history-audit-list span,
.history-audit-list small,
.history-audit-panel > small {
  margin: 0;
  font-size: 11px;
  line-height: 15px;
}

.history-audit-heading p,
.history-audit-list strong {
  color: var(--color-text-primary);
  font-weight: 900;
}

.history-audit-heading span,
.history-audit-list span,
.history-audit-list small,
.history-audit-panel > small {
  color: var(--color-text-muted);
}

.history-audit-list {
  display: grid;
  gap: 8px;
}

.history-audit-list p {
  gap: 8px;
  justify-content: space-between;
}

.history-audit-list strong,
.history-audit-list small {
  min-width: 0;
  flex: 1 1 0;
}

.history-audit-list span {
  flex: 0 0 auto;
  white-space: nowrap;
}

.history-local-draft-card p,
.history-local-draft-card h4,
.history-local-draft-card span,
.history-local-draft-card small {
  margin: 0;
}

.history-local-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.history-local-draft-card span,
.history-local-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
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
