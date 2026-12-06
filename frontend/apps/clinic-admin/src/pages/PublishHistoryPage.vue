<script setup lang="ts">
import { Download, Eye, RotateCcw } from "lucide-vue-next";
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
const actionStatus = ref("");
const loadingHistory = ref(false);
const loadingError = ref("");
const dataSource = ref<"api" | "mock">("mock");
const diffRowsByVersion = ref<Record<string, BuilderPublishHistoryDiffRow[]>>({});
const auditRows = ref<
  {
    id: string;
    label: string;
    detail: string;
    status: string;
    createdAt: string;
    sortKey: string;
  }[]
>([]);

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
      label: "Thông tin phiên bản",
      before: "Phiên bản trước đó trên Website phòng khám",
      after: row.summary
    }
  ];
});

function formatPublishedAt(value: string): string {
  const publishedAt = new Date(value);
  if (Number.isNaN(publishedAt.getTime())) {
    return value || "Chưa ghi nhận thời gian";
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
  const version = item.version.trim() || `v${index + 1}`;
  const status = item.status.trim() || "published";

  return {
    id: version,
    versionLabel: index === 0 && status === "published" ? "ĐANG HIỂN THỊ" : version,
    publishedAt: formatPublishedAt(item.publishedAt),
    actor: item.publishedBy ?? "Quản trị viên phòng khám",
    summary: `Bản lưu xuất bản ${version}`,
    isLive: index === 0 && status === "published",
    canRestore: item.canRestore
  };
}

function toDiffRows(
  rows: Awaited<ReturnType<typeof websiteSettingsClient.getPublishDiff>>["rows"]
): BuilderPublishHistoryDiffRow[] {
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
    label: `Xuất tệp ${item.format.toUpperCase()}`,
    detail: `${item.itemCount} phiên bản · ${item.requestedBy}`,
    status: item.status === "completed" ? "Hoàn tất" : "Đã ghi nhận",
    createdAt: formatPublishedAt(item.createdAt),
    sortKey: item.createdAt
  };
}

function toRollbackAuditRow(item: WebsitePublishRollbackResponse) {
  return {
    id: `rollback-${item.requestId}`,
    label: `Khôi phục ${item.sourceVersion}`,
    detail: `${item.auditReason} · ${item.requestedBy}`,
    status: item.status === "restored" ? "Đã khôi phục" : "Đã ghi nhận",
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
    auditRows.value = [...exports.items.map(toExportAuditRow), ...rollbacks.items.map(toRollbackAuditRow)]
      .sort((left, right) => right.sortKey.localeCompare(left.sortKey))
      .slice(0, 4);
  } catch {
    auditRows.value = [];
  }
}

async function loadPublishHistory() {
  loadingHistory.value = true;
  loadingError.value = "";
  try {
    const history = await websiteSettingsClient.getPublishHistory();
    dataSource.value = history.source;
    if (history.items.length > 0) {
      historyRows.value = history.items.map(toHistoryRow);
      selectedHistoryId.value = historyRows.value[0]!.id;
      actionStatus.value = `Đã tải ${history.items.length} phiên bản xuất bản gần đây.`;
      return;
    }

    historyRows.value = [];
    selectedHistoryId.value = "";
    actionStatus.value = "Chưa có phiên bản nào được xuất bản.";
  } catch (error) {
    loadingError.value = error instanceof Error ? error.message : "Không thể tải lịch sử xuất bản.";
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
    try {
      const exportAudit = await websiteSettingsClient.recordPublishHistoryExport({
        requestedBy: "Quản trị viên phòng khám",
        auditReason: `Xuất nhật ký ${historyRows.value.length} phiên bản`,
        format: "csv"
      });
      dataSource.value = exportAudit.source;
    } catch {
      // Vẫn xuất tệp CSV trực tiếp trên trình duyệt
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
    actionStatus.value = `Đã xuất tệp nhật ký ${fileName} gồm ${historyRows.value.length} phiên bản.`;
    await loadPublishAuditHistory();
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
    actionStatus.value = `Đang xem chi tiết thay đổi của phiên bản ${row.versionLabel}.`;
    return;
  }

  if (action === "rollback") {
    if (!row.canRestore) {
      actionStatus.value = `Phiên bản ${row.versionLabel} đang hiển thị hoặc không hỗ trợ khôi phục trực tiếp.`;
      return;
    }

    try {
      const restore = await websiteSettingsClient.restorePublishSnapshot(row.id, {
        requestedBy: "Quản trị viên phòng khám",
        auditReason: `Khôi phục phiên bản ${row.id}`
      });
      dataSource.value = restore.source;
      actionStatus.value = `Đã khôi phục ${restore.restoredPages} trang và ${restore.restoredSliders} biểu ngữ từ phiên bản ${row.versionLabel}.`;
      await loadPublishAuditHistory();
    } catch {
      actionStatus.value = getBuilderPublishHistoryActionMessage(row, action);
    }
  }
}

onMounted(loadPublishHistory);
</script>

<template>
  <section class="publish-history-page" aria-labelledby="publish-history-title">
    <header class="publish-history-header">
      <div>
        <h2 id="publish-history-title">Lịch sử xuất bản Website ({{ historyRows.length }})</h2>
        <p>Theo dõi các phiên bản đã xuất bản, so sánh thay đổi và khôi phục phiên bản trước khi cần.</p>
      </div>
      <button
        type="button"
        class="export-btn"
        :disabled="!selectedHistoryRow"
        @click="selectedHistoryRow && selectHistoryAction(selectedHistoryRow.id, 'export')"
      >
        <Download :size="15" aria-hidden="true" />
        <span>Xuất nhật ký (CSV)</span>
      </button>
    </header>

    <p v-if="loadingHistory" class="history-action-status" role="status">Đang tải lịch sử xuất bản...</p>
    <p v-else-if="loadingError" class="history-action-status history-action-status--error" role="alert">
      {{ loadingError }}
    </p>

    <div class="history-list" role="table" aria-label="Danh sách phiên bản xuất bản">
      <p v-if="!loadingHistory && historyRows.length === 0" class="history-empty">
        Chưa có phiên bản xuất bản nào được ghi nhận.
      </p>
      <article
        v-for="row in historyRows"
        :key="row.id"
        class="history-row"
        role="row"
        :data-selected="row.id === selectedHistoryRow?.id"
      >
        <span class="version-badge" :data-live="row.isLive">{{ row.versionLabel }}</span>
        <strong>{{ row.publishedAt }}</strong>
        <span>{{ row.actor }}</span>
        <p>{{ row.summary }}</p>
        <div class="row-actions">
          <button
            type="button"
            class="row-btn"
            :aria-pressed="row.id === selectedHistoryRow?.id && activeHistoryAction === 'diff'"
            @click="selectHistoryAction(row.id, 'diff')"
          >
            <Eye :size="13" aria-hidden="true" />
            <span>Xem thay đổi</span>
          </button>
          <button
            type="button"
            class="row-btn"
            :aria-pressed="row.id === selectedHistoryRow?.id && activeHistoryAction === 'rollback'"
            :disabled="!row.canRestore"
            @click="selectHistoryAction(row.id, 'rollback')"
          >
            <RotateCcw :size="13" aria-hidden="true" />
            <span>Khôi phục</span>
          </button>
        </div>
      </article>
    </div>

    <aside v-if="selectedHistoryRow" class="history-detail-panel" aria-labelledby="history-detail-title">
      <div class="history-detail-heading">
        <div>
          <span>{{ activeHistoryAction === "rollback" ? "Khôi phục phiên bản" : "So sánh thay đổi" }}</span>
          <h3 id="history-detail-title">{{ selectedHistoryRow.versionLabel }} · {{ selectedHistoryRow.publishedAt }}</h3>
        </div>
        <strong>{{ selectedHistoryRow.actor }}</strong>
      </div>

      <div class="diff-grid" aria-label="So sánh trước và sau">
        <div class="diff-column">
          <h4>Trước khi đổi</h4>
          <p v-for="item in selectedDiffRows" :key="`${item.id}-before`">
            <strong>{{ item.label }}</strong>
            {{ item.before }}
          </p>
        </div>
        <div class="diff-column">
          <h4>Sau khi đổi</h4>
          <p v-for="item in selectedDiffRows" :key="`${item.id}-after`">
            <strong>{{ item.label }}</strong>
            {{ item.after }}
          </p>
        </div>
      </div>

      <p class="retention-note">{{ builderPublishRetentionNote }}</p>

      <section class="history-audit-panel" aria-labelledby="history-audit-title">
        <div class="history-audit-heading">
          <p id="history-audit-title">Lịch sử thao tác gần đây</p>
          <span>{{ auditRows.length }} bản ghi</span>
        </div>
        <div v-if="auditRows.length > 0" class="history-audit-list">
          <p v-for="item in auditRows" :key="item.id">
            <strong>{{ item.label }}</strong>
            <span>{{ item.status }} · {{ item.createdAt }}</span>
            <small>{{ item.detail }}</small>
          </p>
        </div>
        <small v-else>Chưa có thao tác xuất nhật ký hoặc khôi phục nào được ghi nhận.</small>
      </section>

      <p v-if="actionStatus" class="history-action-status" role="status" aria-live="polite">{{ actionStatus }}</p>
    </aside>
  </section>
</template>

<style scoped>
.publish-history-page {
  min-width: 0;
  display: grid;
  gap: 16px;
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
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 14px;
}

h2,
h3,
h4,
p {
  margin: 0;
}

h2 {
  color: #0f172a;
  font-size: 16px;
  font-weight: 800;
}

.publish-history-header p {
  margin-top: 4px;
  color: #475569;
  font-size: 13px;
}

.export-btn,
.row-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 34px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.export-btn:hover:not(:disabled),
.row-btn:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.row-btn[aria-pressed="true"] {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.history-list,
.history-detail-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.history-list {
  overflow: hidden;
}

.history-empty {
  padding: 20px;
  color: #64748b;
  font-size: 13px;
}

.history-row {
  gap: 16px;
  min-height: 56px;
  border-bottom: 1px solid #f1f5f9;
  padding: 12px 18px;
}

.history-row[data-selected="true"] {
  background: #f0fdfa;
}

.history-row:last-child {
  border-bottom: 0;
}

.version-badge {
  border-radius: 6px;
  padding: 4px 8px;
  background: #f1f5f9;
  color: #475569;
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.version-badge[data-live="true"] {
  background: #059669;
  color: #ffffff;
}

.history-row strong,
.history-row span,
.history-row p {
  font-size: 13px;
  line-height: 18px;
}

.history-row strong {
  flex: 0 0 140px;
  color: #0f172a;
}

.history-row > span:not(.version-badge) {
  flex: 0 0 150px;
  color: #64748b;
}

.history-row p {
  min-width: 0;
  flex: 1 1 auto;
  color: #0f172a;
}

.row-actions {
  gap: 8px;
  margin-left: auto;
}

.history-detail-panel {
  display: grid;
  gap: 14px;
  padding: 20px;
}

.history-detail-heading {
  justify-content: space-between;
  gap: 12px;
}

.history-detail-heading span {
  color: var(--color-brand-primary, #0d9488);
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
}

h3 {
  margin-top: 2px;
  color: #0f172a;
  font-size: 15px;
  font-weight: 800;
}

.history-detail-heading > strong {
  color: #64748b;
  font-size: 13px;
  white-space: nowrap;
}

.diff-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.diff-column {
  display: grid;
  gap: 8px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 14px;
  background: #f8fafc;
}

h4 {
  color: #0f172a;
  font-size: 13px;
  font-weight: 800;
}

.diff-column p,
.retention-note {
  color: #475569;
  font-size: 13px;
  line-height: 19px;
}

.diff-column strong {
  display: block;
  color: #0f172a;
}

.retention-note {
  border: 1px solid #fde68a;
  border-radius: 10px;
  padding: 10px 14px;
  background: #fffbeb;
  color: #92400e;
}

.history-audit-panel {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 14px;
  background: #f8fafc;
}

.history-audit-heading,
.history-audit-list p {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.history-audit-heading p {
  color: #0f172a;
  font-size: 13px;
  font-weight: 800;
}

.history-audit-heading span,
.history-audit-list span,
.history-audit-list small,
.history-audit-panel > small {
  color: #64748b;
  font-size: 12px;
}

.history-audit-list {
  display: grid;
  gap: 8px;
}

.history-audit-list strong {
  color: #0f172a;
  font-size: 12px;
}

.history-action-status {
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.history-action-status--error {
  border-color: #fecaca;
  background: #fef2f2;
  color: #dc2626;
}

@media (max-width: 820px) {
  .history-row,
  .history-detail-heading {
    align-items: flex-start;
    flex-direction: column;
  }

  .history-row strong,
  .history-row > span:not(.version-badge) {
    flex-basis: auto;
  }

  .row-actions {
    margin-left: 0;
  }

  .diff-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
