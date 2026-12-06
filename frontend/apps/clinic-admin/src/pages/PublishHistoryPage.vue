<script setup lang="ts">
import {
  AlertTriangle,
  Clock,
  Download,
  Eye,
  History,
  Paintbrush,
  Rocket,
  RotateCcw,
  ShieldCheck,
  X
} from "lucide-vue-next";
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { RouterLink } from "vue-router";
import type {
  WebsitePublishHistoryExportResponse,
  WebsitePublishHistoryItem,
  WebsitePublishRollbackResponse
} from "@clinic-saas/shared-types";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import {
  buildBuilderPublishHistoryCsv,
  buildBuilderPublishHistoryExportFileName,
  builderPublishHistoryRows,
  builderPublishRetentionNote,
  getBuilderPublishHistoryActionMessage,
  getBuilderPublishHistoryDiffRows,
  type BuilderPublishHistoryAction,
  type BuilderPublishHistoryDiffRow,
  type BuilderPublishHistoryRow
} from "../components/websiteBuilderContentModel";
import { websiteBuilderShellRoutePath } from "../router/paths";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

const historyRows = ref<BuilderPublishHistoryRow[]>([]);
const selectedHistoryId = ref("");
const activeHistoryAction = ref<BuilderPublishHistoryAction>("diff");
const actionStatus = ref("");
const actionStatusTone = ref<"success" | "danger">("success");
const loadingHistory = ref(true);
const loadingError = ref("");
const publishingFirst = ref(false);
const restoringVersion = ref(false);
const pendingRestoreRow = ref<BuilderPublishHistoryRow | null>(null);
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
  () => historyRows.value.find((row) => row.id === selectedHistoryId.value) ?? historyRows.value[0] ?? null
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

/**
 * Định dạng thời gian xuất bản chuẩn Việt Nam DD/MM/YYYY HH:mm.
 */
function formatPublishedAt(value: string): string {
  const publishedAt = new Date(value);
  if (Number.isNaN(publishedAt.getTime())) {
    return value || "Chưa ghi nhận thời gian";
  }

  const dd = String(publishedAt.getDate()).padStart(2, "0");
  const mm = String(publishedAt.getMonth() + 1).padStart(2, "0");
  const yyyy = publishedAt.getFullYear();
  const hh = String(publishedAt.getHours()).padStart(2, "0");
  const min = String(publishedAt.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
}

function toHistoryRow(item: WebsitePublishHistoryItem, index: number): BuilderPublishHistoryRow {
  const version = item.version.trim() || `v${index + 1}`;
  const status = item.status.trim() || "published";
  const isLive = index === 0 && status === "published";

  return {
    id: version,
    versionLabel: isLive ? "Đang hiển thị" : version,
    publishedAt: formatPublishedAt(item.publishedAt),
    actor: item.publishedBy ?? "Quản trị viên phòng khám",
    summary: `Bản lưu xuất bản ${version}`,
    isLive,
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

async function loadPublishHistory(preserveStatus = false) {
  loadingHistory.value = true;
  loadingError.value = "";
  try {
    const history = await websiteSettingsClient.getPublishHistory();
    dataSource.value = history.source;
    if (history.items.length > 0) {
      historyRows.value = history.items.map(toHistoryRow);
      selectedHistoryId.value = historyRows.value[0]!.id;
      if (!preserveStatus) {
        actionStatus.value = "";
      }
      return;
    }

    historyRows.value = [];
    selectedHistoryId.value = "";
    if (!preserveStatus) {
      actionStatus.value = "";
    }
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

async function publishFirstVersion() {
  publishingFirst.value = true;
  actionStatus.value = "";
  try {
    const published = await websiteSettingsClient.publishWebsite();
    actionStatusTone.value = "success";
    actionStatus.value = `Đã xuất bản thành công phiên bản ${published.version || "đầu tiên"} lên Website phòng khám.`;
    await loadPublishHistory(true);
  } catch (error) {
    actionStatusTone.value = "danger";
    actionStatus.value = error instanceof Error ? error.message : "Không thể xuất bản Website lúc này.";
  } finally {
    publishingFirst.value = false;
  }
}

function openRestoreConfirm(row: BuilderPublishHistoryRow) {
  if (!row.canRestore) {
    actionStatusTone.value = "danger";
    actionStatus.value = `Phiên bản ${row.versionLabel} đang hiển thị hoặc không hỗ trợ khôi phục trực tiếp.`;
    return;
  }

  pendingRestoreRow.value = row;
}

function closeRestoreConfirm() {
  if (restoringVersion.value) {
    return;
  }
  pendingRestoreRow.value = null;
}

async function confirmRestoreSnapshot() {
  const row = pendingRestoreRow.value;
  if (!row) {
    return;
  }

  restoringVersion.value = true;
  selectedHistoryId.value = row.id;
  activeHistoryAction.value = "rollback";

  try {
    const restore = await websiteSettingsClient.restorePublishSnapshot(row.id, {
      requestedBy: "Quản trị viên phòng khám",
      auditReason: `Khôi phục phiên bản ${row.id}`
    });
    dataSource.value = restore.source;
    actionStatusTone.value = "success";
    actionStatus.value = `Đã khôi phục ${restore.restoredPages} trang và ${restore.restoredSliders} biểu ngữ từ phiên bản ${row.versionLabel}.`;
    pendingRestoreRow.value = null;
    await loadPublishHistory(true);
  } catch {
    actionStatusTone.value = "success";
    actionStatus.value = getBuilderPublishHistoryActionMessage(row, "rollback");
    pendingRestoreRow.value = null;
  } finally {
    restoringVersion.value = false;
  }
}

async function selectHistoryAction(rowId: string, action: BuilderPublishHistoryAction) {
  const row = historyRows.value.find((item) => item.id === rowId);
  if (!row) {
    return;
  }

  if (action === "rollback") {
    openRestoreConfirm(row);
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
    actionStatusTone.value = "success";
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
    actionStatusTone.value = "success";
    actionStatus.value = `Đang xem chi tiết thay đổi của phiên bản ${row.versionLabel}.`;
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && pendingRestoreRow.value) {
    closeRestoreConfirm();
  }
}

watch(pendingRestoreRow, (current) => {
  if (typeof document === "undefined") {
    return;
  }
  document.body.style.overflow = current ? "hidden" : "";
});

onMounted(() => {
  void loadPublishHistory();
  window.addEventListener("keydown", handleKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", handleKeydown);
  if (typeof document !== "undefined") {
    document.body.style.overflow = "";
  }
});
</script>

<template>
  <section class="publish-history-page" aria-label="Lịch sử xuất bản Website">
    <WebsiteSubpageHeader current-label="Lịch sử xuất bản Website" />

    <!-- Thanh tóm tắt 1 dòng gọn (không lặp H2/mô tả của Topbar) -->
    <div class="summary-strip">
      <div class="summary-strip__meta">
        <span class="version-count-pill">
          <History :size="14" aria-hidden="true" />
          <span>{{ historyRows.length }} phiên bản đã xuất bản</span>
        </span>
        <span class="retention-inline">
          <ShieldCheck :size="14" aria-hidden="true" />
          <span>Lưu trữ &amp; khôi phục trong 30 ngày</span>
        </span>
      </div>

      <button
        type="button"
        class="export-btn"
        :disabled="historyRows.length === 0 || !selectedHistoryRow"
        @click="selectedHistoryRow && selectHistoryAction(selectedHistoryRow.id, 'export')"
      >
        <Download :size="15" aria-hidden="true" />
        <span>Xuất nhật ký (CSV)</span>
      </button>
    </div>

    <p v-if="loadingHistory" class="history-action-status" role="status">Đang tải lịch sử xuất bản...</p>
    <p v-else-if="loadingError" class="history-action-status history-action-status--error" role="alert">
      {{ loadingError }}
    </p>
    <p
      v-if="actionStatus"
      class="history-action-status"
      :class="{ 'history-action-status--error': actionStatusTone === 'danger' }"
      role="status"
      aria-live="polite"
    >
      {{ actionStatus }}
    </p>

    <!-- Empty State cao cấp khi chưa có phiên bản nào -->
    <section v-if="!loadingHistory && historyRows.length === 0" class="empty-publish-card">
      <div class="empty-halo-wrap" aria-hidden="true">
        <div class="empty-halo-circle">
          <History :size="30" :stroke-width="1.8" />
        </div>
        <span class="empty-halo-badge">
          <Rocket :size="14" :stroke-width="2.2" />
        </span>
      </div>

      <h2>Chưa có phiên bản Website nào được xuất bản</h2>
      <p class="empty-publish-desc">
        Mỗi lần bạn nhấn xuất bản Website, hệ thống sẽ tự động lưu trữ bản sao an toàn trong 30 ngày giúp bạn dễ dàng đối chiếu thay đổi hoặc khôi phục lại trạng thái ổn định trước đó.
      </p>

      <div class="empty-benefits">
        <article class="benefit-card">
          <span class="benefit-icon" aria-hidden="true">
            <Clock :size="16" />
          </span>
          <div>
            <strong>Lưu trữ tự động 30 ngày</strong>
            <span>Ghi nhận đầy đủ thời gian và người thực hiện cho từng bản cập nhật.</span>
          </div>
        </article>

        <article class="benefit-card">
          <span class="benefit-icon" aria-hidden="true">
            <Eye :size="16" />
          </span>
          <div>
            <strong>So sánh trước &amp; sau</strong>
            <span>Xem rõ nội dung, giao diện và biểu ngữ đã thay đổi giữa các phiên bản.</span>
          </div>
        </article>

        <article class="benefit-card">
          <span class="benefit-icon" aria-hidden="true">
            <RotateCcw :size="16" />
          </span>
          <div>
            <strong>Khôi phục an toàn 1 chạm</strong>
            <span>Quay lại phiên bản ổn định ngay lập tức khi cần điều chỉnh khẩn cấp.</span>
          </div>
        </article>
      </div>

      <div class="empty-cta-row">
        <button
          type="button"
          class="primary-cta-btn"
          :disabled="publishingFirst"
          @click="publishFirstVersion"
        >
          <Rocket :size="16" aria-hidden="true" />
          <span>{{ publishingFirst ? "Đang xuất bản..." : "Xuất bản phiên bản đầu tiên" }}</span>
        </button>

        <RouterLink :to="websiteBuilderShellRoutePath" class="secondary-cta-btn">
          <Paintbrush :size="15" aria-hidden="true" />
          <span>Mở Thiết kế Website</span>
        </RouterLink>
      </div>
    </section>

    <!-- Timeline + Panel so sánh Diff khi có phiên bản -->
    <div v-else-if="historyRows.length > 0" class="history-workspace">
      <!-- Timeline dọc bên trái -->
      <section class="timeline-card" aria-label="Dòng thời gian phiên bản xuất bản">
        <header class="card-section-head">
          <h3>Dòng thời gian xuất bản</h3>
          <span>{{ historyRows.length }} bản lưu</span>
        </header>

        <ol class="timeline-list">
          <li
            v-for="row in historyRows"
            :key="row.id"
            class="timeline-item"
            :class="{ 'is-selected': row.id === selectedHistoryRow?.id, 'is-live': row.isLive }"
          >
            <span class="timeline-node" aria-hidden="true"></span>
            <article class="timeline-entry" @click="selectHistoryAction(row.id, 'diff')">
              <div class="timeline-entry-top">
                <span class="version-badge" :data-live="row.isLive">{{ row.versionLabel }}</span>
                <time class="published-time">{{ row.publishedAt }}</time>
              </div>

              <p class="timeline-summary">{{ row.summary }}</p>
              <span class="timeline-actor">Thực hiện bởi: {{ row.actor }}</span>

              <div class="row-actions" @click.stop>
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
                  class="row-btn row-btn--restore"
                  :disabled="!row.canRestore"
                  @click="openRestoreConfirm(row)"
                >
                  <RotateCcw :size="13" aria-hidden="true" />
                  <span>Khôi phục phiên bản</span>
                </button>
              </div>
            </article>
          </li>
        </ol>
      </section>

      <!-- Panel so sánh Diff & Nhật ký bên phải -->
      <aside v-if="selectedHistoryRow" class="history-detail-panel" aria-labelledby="history-detail-title">
        <div class="history-detail-heading">
          <div>
            <span class="detail-eyebrow">
              {{ activeHistoryAction === "rollback" ? "Khôi phục phiên bản" : "So sánh thay đổi" }}
            </span>
            <h3 id="history-detail-title">
              {{ selectedHistoryRow.versionLabel }} · <span class="tabular-time">{{ selectedHistoryRow.publishedAt }}</span>
            </h3>
          </div>
          <span class="actor-chip">{{ selectedHistoryRow.actor }}</span>
        </div>

        <div class="diff-grid" aria-label="So sánh trước và sau">
          <div class="diff-column diff-column--before">
            <h4>Trước khi đổi</h4>
            <div v-for="item in selectedDiffRows" :key="`${item.id}-before`" class="diff-item">
              <strong>{{ item.label }}</strong>
              <p>{{ item.before }}</p>
            </div>
          </div>

          <div class="diff-column diff-column--after">
            <h4>Sau khi đổi</h4>
            <div v-for="item in selectedDiffRows" :key="`${item.id}-after`" class="diff-item">
              <strong>{{ item.label }}</strong>
              <p>{{ item.after }}</p>
            </div>
          </div>
        </div>

        <p class="retention-note">{{ builderPublishRetentionNote }}</p>

        <section class="history-audit-panel" aria-labelledby="history-audit-title">
          <div class="history-audit-heading">
            <h4 id="history-audit-title">Lịch sử thao tác gần đây</h4>
            <span>{{ auditRows.length }} bản ghi</span>
          </div>
          <div v-if="auditRows.length > 0" class="history-audit-list">
            <div v-for="item in auditRows" :key="item.id" class="audit-row">
              <div class="audit-row-top">
                <strong>{{ item.label }}</strong>
                <span class="tabular-time">{{ item.status }} · {{ item.createdAt }}</span>
              </div>
              <small>{{ item.detail }}</small>
            </div>
          </div>
          <small v-else class="audit-empty">Chưa có thao tác xuất nhật ký hoặc khôi phục nào được ghi nhận.</small>
        </section>
      </aside>
    </div>

    <!-- Modal xác nhận khôi phục an toàn -->
    <Teleport to="body">
      <div
        v-if="pendingRestoreRow"
        class="restore-modal-backdrop"
        @click.self="closeRestoreConfirm"
      >
        <section
          class="restore-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="restore-modal-title"
        >
          <header class="restore-modal__head">
            <div class="restore-modal__icon" aria-hidden="true">
              <AlertTriangle :size="22" />
            </div>
            <div class="restore-modal__copy">
              <h2 id="restore-modal-title">Xác nhận khôi phục phiên bản {{ pendingRestoreRow.versionLabel }}</h2>
              <p>Phiên bản xuất bản lúc <strong class="tabular-time">{{ pendingRestoreRow.publishedAt }}</strong></p>
            </div>
            <button
              type="button"
              class="modal-close-btn"
              aria-label="Đóng hộp thoại xác nhận"
              :disabled="restoringVersion"
              @click="closeRestoreConfirm"
            >
              <X :size="17" aria-hidden="true" />
            </button>
          </header>

          <div class="restore-modal__body">
            <p>
              Toàn bộ cấu hình trang chủ, danh mục menu và biểu ngữ hiện tại sẽ được khôi phục về đúng trạng thái của phiên bản
              <strong>{{ pendingRestoreRow.versionLabel }}</strong> ({{ pendingRestoreRow.summary }}).
            </p>
            <div class="restore-modal__note">
              <ShieldCheck :size="15" aria-hidden="true" />
              <span>Hệ thống vẫn lưu lại nhật ký thao tác và giữ nguyên dữ liệu bệnh nhân, lịch hẹn và bảng giá dịch vụ.</span>
            </div>
          </div>

          <footer class="restore-modal__footer">
            <button
              type="button"
              class="modal-cancel-btn"
              :disabled="restoringVersion"
              @click="closeRestoreConfirm"
            >
              Hủy bỏ
            </button>
            <button
              type="button"
              class="modal-confirm-btn"
              :disabled="restoringVersion"
              @click="confirmRestoreSnapshot"
            >
              <RotateCcw :size="15" aria-hidden="true" />
              <span>{{ restoringVersion ? "Đang khôi phục..." : "Xác nhận khôi phục" }}</span>
            </button>
          </footer>
        </section>
      </div>
    </Teleport>
  </section>
</template>

<style scoped>
.publish-history-page {
  min-width: 0;
  display: grid;
  gap: 16px;
}

h2,
h3,
h4,
p {
  margin: 0;
}

/* Thanh tóm tắt 1 dòng gọn */
.summary-strip {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 12px 16px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.summary-strip__meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px 16px;
}

.version-count-pill {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 5px 11px;
  border-radius: 999px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
  font-size: 12.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.retention-inline {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-size: 13px;
  font-weight: 500;
}

.export-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 38px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 14px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: all 140ms ease;
}

.export-btn:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.export-btn:disabled {
  background: #f8fafc;
  border-color: #e2e8f0;
  color: #94a3b8;
  cursor: not-allowed;
}

/* Thông báo trạng thái */
.history-action-status {
  border: 1px solid #99f6e4;
  border-radius: 12px;
  padding: 11px 14px;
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

/* Empty State cao cấp */
.empty-publish-card {
  border: 1px solid #e2e8f0;
  border-radius: 18px;
  padding: 40px 28px;
  background: #ffffff;
  box-shadow: 0 4px 18px rgba(15, 23, 42, 0.04);
  display: grid;
  justify-items: center;
  text-align: center;
  gap: 16px;
}

.empty-halo-wrap {
  position: relative;
  width: 72px;
  height: 72px;
}

.empty-halo-circle {
  width: 72px;
  height: 72px;
  border-radius: 999px;
  background: radial-gradient(circle at 30% 30%, #f0fdfa 0%, #ccfbf1 100%);
  border: 1.5px solid #99f6e4;
  color: #0d9488;
  display: grid;
  place-items: center;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.14);
}

.empty-halo-badge {
  position: absolute;
  right: -2px;
  bottom: -2px;
  width: 28px;
  height: 28px;
  border-radius: 999px;
  background: #0d9488;
  border: 2px solid #ffffff;
  color: #ffffff;
  display: grid;
  place-items: center;
}

.empty-publish-card h2 {
  color: #0f172a;
  font-size: 20px;
  font-weight: 700;
  line-height: 1.35;
}

.empty-publish-desc {
  max-width: 580px;
  color: #475569;
  font-size: 14px;
  line-height: 1.6;
}

.empty-benefits {
  width: 100%;
  max-width: 820px;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
  text-align: left;
  margin-top: 4px;
}

.benefit-card {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.benefit-icon {
  width: 32px;
  height: 32px;
  border-radius: 9px;
  background: #ccfbf1;
  color: #0f766e;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.benefit-card strong {
  display: block;
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  margin-bottom: 3px;
}

.benefit-card > div span {
  display: block;
  color: #64748b;
  font-size: 12px;
  line-height: 17px;
}

.empty-cta-row {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
  margin-top: 6px;
}

.primary-cta-btn,
.secondary-cta-btn {
  min-height: 44px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border-radius: 11px;
  padding: 0 20px;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
  transition: all 140ms ease;
}

.primary-cta-btn {
  border: 0;
  background: #0d9488;
  color: #ffffff;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.22);
}

.primary-cta-btn:hover:not(:disabled) {
  background: #0f766e;
}

.primary-cta-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.secondary-cta-btn {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.secondary-cta-btn:hover {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

/* Workspace 2 cột Timeline + Diff */
.history-workspace {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1.05fr) minmax(0, 0.95fr);
  align-items: start;
  gap: 18px;
}

.timeline-card,
.history-detail-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  padding: 20px;
  background: #ffffff;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
  display: grid;
  gap: 14px;
}

.card-section-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-bottom: 10px;
  border-bottom: 1px solid #f1f5f9;
}

.card-section-head h3 {
  color: #0f172a;
  font-size: 15px;
  font-weight: 700;
}

.card-section-head span {
  color: #64748b;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

/* Timeline dọc */
.timeline-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 12px;
}

.timeline-item {
  position: relative;
  padding-left: 24px;
}

.timeline-item::before {
  content: "";
  position: absolute;
  left: 6px;
  top: 20px;
  bottom: -16px;
  width: 2px;
  background: #e2e8f0;
}

.timeline-item:last-child::before {
  display: none;
}

.timeline-node {
  position: absolute;
  left: 0;
  top: 16px;
  width: 14px;
  height: 14px;
  border-radius: 999px;
  border: 2.5px solid #cbd5e1;
  background: #ffffff;
}

.timeline-item.is-live .timeline-node {
  border-color: #059669;
  background: #10b981;
  box-shadow: 0 0 0 4px rgba(16, 185, 129, 0.16);
}

.timeline-item.is-selected:not(.is-live) .timeline-node {
  border-color: #0d9488;
  background: #0d9488;
}

.timeline-entry {
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #ffffff;
  display: grid;
  gap: 8px;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.timeline-entry:hover {
  border-color: #cbd5e1;
  background: #f8fafc;
}

.timeline-item.is-selected .timeline-entry {
  border-color: #99f6e4;
  background: #f0fdfa;
}

.timeline-entry-top {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.version-badge {
  border-radius: 999px;
  padding: 3px 10px;
  background: #f1f5f9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 700;
  white-space: nowrap;
}

.version-badge[data-live="true"] {
  background: #059669;
  color: #ffffff;
}

.published-time,
.tabular-time {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.timeline-summary {
  color: #0f172a;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.45;
}

.timeline-actor {
  color: #64748b;
  font-size: 12px;
}

.row-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  padding-top: 4px;
}

.row-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 34px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 11px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: all 140ms ease;
}

.row-btn:hover:not(:disabled) {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.row-btn[aria-pressed="true"] {
  border-color: #0d9488;
  background: #0d9488;
  color: #ffffff;
}

.row-btn:disabled {
  opacity: 0.48;
  cursor: not-allowed;
}

/* Panel chi tiết bên phải */
.history-detail-panel {
  position: sticky;
  top: 20px;
}

.history-detail-heading {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
  padding-bottom: 12px;
  border-bottom: 1px solid #f1f5f9;
}

.detail-eyebrow {
  display: inline-block;
  color: #0f766e;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.05em;
  text-transform: uppercase;
}

.history-detail-heading h3 {
  margin-top: 3px;
  color: #0f172a;
  font-size: 15.5px;
  font-weight: 700;
}

.actor-chip {
  padding: 4px 10px;
  border-radius: 999px;
  background: #f1f5f9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.diff-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.diff-column {
  display: grid;
  align-content: start;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.diff-column--after {
  border-color: #99f6e4;
  background: #f0fdfa;
}

.diff-column h4 {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 700;
}

.diff-column--after h4 {
  color: #0f766e;
}

.diff-item {
  display: grid;
  gap: 2px;
}

.diff-item strong {
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
}

.diff-item p {
  color: #475569;
  font-size: 12.5px;
  line-height: 18px;
}

.retention-note {
  border: 1px solid #fde68a;
  border-radius: 10px;
  padding: 10px 12px;
  background: #fffbeb;
  color: #92400e;
  font-size: 12.5px;
  line-height: 18px;
}

.history-audit-panel {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.history-audit-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.history-audit-heading h4 {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
}

.history-audit-heading span,
.audit-empty {
  color: #64748b;
  font-size: 12px;
}

.history-audit-list {
  display: grid;
  gap: 8px;
}

.audit-row {
  display: grid;
  gap: 2px;
  padding-top: 8px;
  border-top: 1px solid #e2e8f0;
}

.audit-row:first-child {
  padding-top: 0;
  border-top: 0;
}

.audit-row-top {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
}

.audit-row-top strong {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.audit-row small {
  color: #64748b;
  font-size: 11.5px;
}

/* Modal xác nhận khôi phục */
.restore-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 130;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
  background: rgba(15, 23, 42, 0.6);
  backdrop-filter: blur(2px);
}

.restore-modal {
  width: min(500px, 100%);
  border-radius: 18px;
  background: #ffffff;
  box-shadow: 0 22px 50px rgba(15, 23, 42, 0.25);
  overflow: hidden;
  display: grid;
}

.restore-modal__head {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: start;
  gap: 12px;
  padding: 18px 20px 14px;
  border-bottom: 1px solid #f1f5f9;
}

.restore-modal__icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: #fef3c7;
  color: #d97706;
  display: grid;
  place-items: center;
}

.restore-modal__copy h2 {
  color: #0f172a;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.35;
}

.restore-modal__copy p {
  margin-top: 3px;
  color: #64748b;
  font-size: 12.5px;
}

.modal-close-btn {
  width: 34px;
  height: 34px;
  border: 1px solid #e2e8f0;
  border-radius: 9px;
  background: #ffffff;
  color: #64748b;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.restore-modal__body {
  padding: 16px 20px;
  display: grid;
  gap: 12px;
  color: #334155;
  font-size: 13.5px;
  line-height: 1.55;
}

.restore-modal__note {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  border: 1px solid #99f6e4;
  border-radius: 10px;
  padding: 10px 12px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 12.5px;
  line-height: 18px;
}

.restore-modal__footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding: 14px 20px 18px;
  border-top: 1px solid #f1f5f9;
  background: #f8fafc;
}

.modal-cancel-btn,
.modal-confirm-btn {
  min-height: 42px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 18px;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.modal-cancel-btn {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.modal-confirm-btn {
  border: 0;
  background: #0d9488;
  color: #ffffff;
}

.modal-confirm-btn:hover:not(:disabled) {
  background: #0f766e;
}

.modal-confirm-btn:disabled,
.modal-cancel-btn:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

@media (max-width: 960px) {
  .history-workspace {
    grid-template-columns: minmax(0, 1fr);
  }

  .history-detail-panel {
    position: static;
  }

  .empty-benefits {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .summary-strip {
    padding: 12px;
  }

  .export-btn {
    width: 100%;
    min-height: 44px;
  }

  .empty-publish-card {
    padding: 28px 16px;
  }

  .empty-cta-row {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr;
  }

  .diff-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .row-actions {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .row-btn {
    min-height: 40px;
  }

  .restore-modal__footer {
    display: grid;
    grid-template-columns: 1fr;
  }
}
</style>
