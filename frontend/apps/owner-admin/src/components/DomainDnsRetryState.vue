<script setup lang="ts">
import { AppButton, StatePanel } from "@clinic-saas/ui";
import { Check, CheckCircle2 } from "lucide-vue-next";
import { computed, ref } from "vue";

export type DomainDnsRetryRow = {
  id: string;
  domainName: string;
  tenantSlug: string;
  recordType: "CNAME" | "TXT";
  host: string;
  issue: string;
  lastCheck: string;
  status: "pending" | "propagating" | "failed" | "verified";
  selected?: boolean;
  expanded?: boolean;
  expected?: string;
  actual?: string;
};

type DomainDnsRetryState = "ready" | "loading" | "empty" | "error" | "success";
type DnsFilterKey = "all" | "pending" | "propagating" | "verified" | "failed";

const props = withDefaults(
  defineProps<{
    rows?: DomainDnsRetryRow[];
    state?: DomainDnsRetryState;
    stateMessage?: string;
    hideHeader?: boolean;
  }>(),
  {
    rows: () => [],
    state: "ready",
    stateMessage: undefined,
    hideHeader: false
  }
);

const emit = defineEmits<{
  retry: [rowId: string];
  bulkRetry: [rowIds: string[]];
  diagnostic: [rowId: string];
}>();

const selectedFilter = ref<DnsFilterKey>("all");

const fallbackRows: DomainDnsRetryRow[] = [
  {
    id: "dns-phongkham-q1",
    domainName: "phongkham-q1.net",
    tenantSlug: "clinic-saigon-q1",
    recordType: "TXT",
    host: "_clinicos.phongkham-q1.net",
    issue: "Bản ghi TXT chưa khớp",
    lastCheck: "2 phút trước",
    status: "failed",
    selected: true,
    expanded: true,
    expected: "clinicos-tenant-verify=8a7f3e2c",
    actual: "clinicos-tenant-verify=8a7f3e2c-OLD-2025"
  },
  {
    id: "dns-hongduc",
    domainName: "hongduc-obgyn.com.vn",
    tenantSlug: "hongduc-obgyn",
    recordType: "CNAME",
    host: "www.hongduc-obgyn.com.vn",
    issue: "Chưa tìm thấy bản ghi TXT",
    lastCheck: "2 phút trước",
    status: "pending",
    selected: true
  },
  {
    id: "dns-phuongmai",
    domainName: "phuongmaiclinic.com",
    tenantSlug: "phuong-mai-clinic",
    recordType: "CNAME",
    host: "phuongmaiclinic.com",
    issue: "Hết thời gian phản hồi DNS",
    lastCheck: "2 phút trước",
    status: "propagating",
    selected: true
  },
  {
    id: "dns-saigonkids",
    domainName: "saigonkidsclinic.vn",
    tenantSlug: "saigon-kids",
    recordType: "TXT",
    host: "_acme-challenge.saigonkidsclinic.vn",
    issue: "Lỗi xác thực chứng chỉ",
    lastCheck: "2 phút trước",
    status: "failed"
  }
];

const displayRows = computed(() => {
  if (props.state === "empty") {
    return [];
  }
  return props.rows.length > 0 ? props.rows : fallbackRows;
});
const filteredRows = computed(() => {
  if (selectedFilter.value === "all") {
    return displayRows.value;
  }
  return displayRows.value.filter((row) => row.status === selectedFilter.value);
});
const selectedRows = computed(() => displayRows.value.filter((row) => row.selected));
const statusCounts = computed(() => ({
  all: displayRows.value.length,
  pending: displayRows.value.filter((row) => row.status === "pending").length,
  propagating: displayRows.value.filter((row) => row.status === "propagating").length,
  verified: displayRows.value.filter((row) => row.status === "verified").length,
  failed: displayRows.value.filter((row) => row.status === "failed").length
}));

const filterTabs = computed<{ key: DnsFilterKey; label: string; count: number }[]>(() => [
  { key: "all", label: "Tất cả", count: statusCounts.value.all },
  { key: "pending", label: "Đang chờ", count: statusCounts.value.pending },
  { key: "propagating", label: "Đang lan truyền", count: statusCounts.value.propagating },
  { key: "verified", label: "Hợp lệ", count: statusCounts.value.verified },
  { key: "failed", label: "Lỗi", count: statusCounts.value.failed }
]);

const stateTitle = computed(() => {
  if (props.state === "loading") {
    return "Đang xác minh bản ghi DNS";
  }

  if (props.state === "empty") {
    return "Không có bản ghi DNS cần thử lại";
  }

  if (props.state === "error") {
    return "Xác minh DNS chưa hoàn tất";
  }

  if (props.state === "success") {
    return "Đã tiếp nhận yêu cầu xác minh DNS";
  }

  return "";
});

const stateDescription = computed(() => {
  if (props.stateMessage) {
    return props.stateMessage;
  }

  if (props.state === "loading") {
    return "Hệ thống đang kiểm tra lại bản ghi DNS cho các tên miền đã chọn.";
  }

  if (props.state === "empty") {
    return "Hiện không có bản ghi CNAME hoặc TXT nào cần xác minh lại.";
  }

  if (props.state === "error") {
    return "Kiểm tra DNS phát hiện bản ghi chưa khớp. Vui lòng đối chiếu giá trị yêu cầu và giá trị thực tế trước khi thử lại.";
  }

  if (props.state === "success") {
    return "Yêu cầu xác minh lại DNS đã được ghi nhận vào hàng đợi xử lý.";
  }

  return "";
});

function emitBulkRetry() {
  emit(
    "bulkRetry",
    selectedRows.value.map((row) => row.id)
  );
}
</script>

<template>
  <section class="dns-retry-surface" aria-labelledby="dns-retry-title">
    <header v-if="!hideHeader" class="surface-header">
      <div>
        <p class="surface-eyebrow">Vận hành tên miền</p>
        <h3 id="dns-retry-title">Hàng đợi xác minh lại DNS</h3>
      </div>
      <AppButton
        :label="`Xác minh lại mục đã chọn (${selectedRows.length})`"
        :disabled="selectedRows.length === 0"
        :loading="state === 'loading'"
        @click="emitBulkRetry"
      />
    </header>

    <div class="filter-toolbar">
      <div class="filter-row" role="group" aria-label="Bộ lọc trạng thái DNS">
        <span class="filter-prefix">Lọc:</span>
        <button
          v-for="tab in filterTabs"
          :key="tab.key"
          type="button"
          class="filter-chip"
          :class="{
            'filter-chip--active': selectedFilter === tab.key && tab.key !== 'failed',
            'filter-chip--danger-active': selectedFilter === 'failed' && tab.key === 'failed',
            'filter-chip--danger': tab.key === 'failed' && selectedFilter !== 'failed'
          }"
          :aria-pressed="selectedFilter === tab.key"
          @click="selectedFilter = tab.key"
        >
          <span v-if="tab.key === 'failed'" class="danger-dot" aria-hidden="true"></span>
          <span>{{ tab.label }} ({{ tab.count }})</span>
        </button>
      </div>

      <AppButton
        v-if="hideHeader"
        :label="`Xác minh lại mục đã chọn (${selectedRows.length})`"
        size="sm"
        :disabled="selectedRows.length === 0"
        :loading="state === 'loading'"
        @click="emitBulkRetry"
      />
    </div>

    <div v-if="state === 'empty'" class="healthy-empty-card" role="status">
      <span class="healthy-empty-icon" aria-hidden="true">
        <CheckCircle2 :size="22" :stroke-width="2" />
      </span>
      <div class="healthy-empty-copy">
        <strong>Tất cả tên miền đã xác minh DNS ổn định</strong>
        <p>{{ stateMessage || "Hiện không có bản ghi CNAME hoặc TXT nào lỗi hay đang chờ xác minh." }}</p>
      </div>
    </div>

    <StatePanel
      v-else-if="state !== 'ready'"
      :title="stateTitle"
      :description="stateDescription"
      :tone="state === 'loading' ? 'loading' : state === 'success' ? 'success' : state === 'error' ? 'danger' : 'neutral'"
      :busy="state === 'loading'"
    >
      <template v-if="state === 'error'" #action>
        <AppButton label="Thử xác minh lại" variant="secondary" @click="emitBulkRetry" />
      </template>
    </StatePanel>

    <div v-if="state !== 'loading' && state !== 'empty'" class="dns-table-scroll">
      <div class="dns-table" role="table" aria-label="Danh sách bản ghi DNS cần xác minh lại">
        <div class="dns-table-head" role="row">
          <span></span>
          <span>Tên miền</span>
          <span>Bản ghi</span>
          <span>Giá trị yêu cầu</span>
          <span>Giá trị thực tế</span>
          <span>Trạng thái</span>
          <span class="head-actions">Thao tác</span>
        </div>

        <div v-if="filteredRows.length === 0" class="dns-empty-filter">
          Không có bản ghi DNS nào ở trạng thái đã chọn.
        </div>

        <article v-for="row in filteredRows" v-else :key="row.id" class="dns-row" role="row">
          <div class="dns-row-main">
            <span class="checkmark" :data-selected="row.selected ? 'true' : 'false'" aria-hidden="true">
              <Check v-if="row.selected" :size="12" :stroke-width="2.6" />
            </span>

            <div class="domain-cell">
              <span class="mobile-label">Tên miền</span>
              <strong>{{ row.domainName }}</strong>
              <small>{{ row.tenantSlug }} · {{ row.lastCheck }}</small>
            </div>

            <div class="record-cell">
              <span class="mobile-label">Bản ghi</span>
              <strong>{{ row.recordType }}</strong>
              <small>{{ row.host }}</small>
            </div>

            <div class="code-cell">
              <span class="mobile-label">Giá trị yêu cầu</span>
              <code>{{ row.expected || "clinicos-tenant-verify" }}</code>
            </div>

            <div class="code-cell">
              <span class="mobile-label">Giá trị thực tế</span>
              <code :class="{ danger: row.status === 'failed' }">{{ row.actual || "Đang chờ máy chủ DNS" }}</code>
            </div>

            <div class="row-state">
              <span class="mobile-label">Trạng thái</span>
              <span class="issue-pill" :data-status="row.status">{{ row.issue }}</span>
              <small>Kiểm tra gần nhất: {{ row.lastCheck }}</small>
            </div>

            <div class="row-actions">
              <AppButton label="Kiểm tra" variant="secondary" size="sm" @click="$emit('diagnostic', row.id)" />
              <AppButton label="Thử lại" size="sm" @click="$emit('retry', row.id)" />
            </div>
          </div>

          <div v-if="row.expanded" class="diagnostic-panel">
            <p>Chẩn đoán — Kết quả truy vấn DNS</p>
            <div class="diagnostic-grid">
              <div>
                <span>Giá trị yêu cầu</span>
                <code>{{ row.expected }}</code>
              </div>
              <div>
                <span>Giá trị thực tế</span>
                <code class="danger">{{ row.actual }}</code>
              </div>
            </div>
            <div class="diagnostic-actions">
              <AppButton label="Thử xác minh lại" size="sm" @click="$emit('retry', row.id)" />
              <AppButton label="Xác nhận thủ công" variant="secondary" size="sm" disabled />
              <AppButton label="Liên hệ quản trị phòng khám" variant="secondary" size="sm" disabled />
            </div>
          </div>
        </article>
      </div>
    </div>
  </section>
</template>

<style scoped>
.dns-retry-surface {
  display: grid;
  gap: var(--space-4);
  min-width: 0;
  max-width: 100%;
}

.surface-header,
.filter-toolbar,
.row-actions,
.diagnostic-actions {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.surface-header,
.filter-toolbar {
  justify-content: space-between;
}

.surface-header h3,
.surface-header p,
.diagnostic-panel p {
  margin: 0;
}

.surface-eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.surface-header h3 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 700;
}

.filter-row {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.filter-prefix {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.filter-chip {
  min-height: 32px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-pill, 999px);
  padding: 0 12px;
  background: var(--color-surface-elevated, #ffffff);
  color: var(--color-text-secondary, #475569);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: background 150ms ease, border-color 150ms ease, color 150ms ease;
}

.filter-chip:hover {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary-strong, #0f766e);
}

.filter-chip:focus-visible {
  outline: 2px solid var(--color-brand-primary, #0d9488);
  outline-offset: 2px;
}

.filter-chip--active {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.filter-chip--active:hover {
  color: #ffffff;
}

.filter-chip--danger {
  border-color: var(--color-border-subtle, #e2e8f0);
  background: var(--color-surface-elevated, #ffffff);
  color: var(--color-text-primary, #0f172a);
}

.filter-chip--danger:hover {
  border-color: rgba(220, 38, 38, 0.45);
  color: var(--color-status-danger, #dc2626);
}

.filter-chip--danger-active {
  border-color: var(--color-status-danger, #dc2626);
  background: var(--color-status-danger, #dc2626);
  color: #ffffff;
}

.filter-chip--danger-active:hover {
  color: #ffffff;
}

.danger-dot {
  width: 6px;
  height: 6px;
  border-radius: 999px;
  background: var(--color-status-danger, #dc2626);
  flex-shrink: 0;
}

.filter-chip--danger-active .danger-dot {
  background: #ffffff;
}

.healthy-empty-card {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid #a7f3d0;
  border-radius: var(--radius-card, 14px);
  padding: var(--space-4) var(--space-5);
  background: linear-gradient(135deg, #f0fdfa 0%, #ecfdf5 100%);
}

.healthy-empty-icon {
  width: 40px;
  height: 40px;
  flex-shrink: 0;
  display: inline-grid;
  place-items: center;
  border-radius: 999px;
  background: #ffffff;
  border: 1px solid #a7f3d0;
  color: #059669;
}

.healthy-empty-copy {
  display: grid;
  gap: 2px;
  min-width: 0;
}

.healthy-empty-copy strong {
  color: #065f46;
  font-size: 14px;
  font-weight: 700;
}

.healthy-empty-copy p {
  margin: 0;
  color: #047857;
  font-size: 13px;
  line-height: 1.45;
}

.dns-table-scroll {
  width: 100%;
  min-width: 0;
  overflow-x: auto;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-card, 14px);
  background: var(--color-surface-elevated, #ffffff);
}

.dns-table {
  width: 100%;
  min-width: 1020px;
}

.dns-table-head {
  display: grid;
  grid-template-columns:
    22px
    minmax(170px, 1.1fr)
    minmax(200px, 1.25fr)
    minmax(150px, 1fr)
    minmax(150px, 1fr)
    minmax(150px, 0.9fr)
    minmax(164px, auto);
  align-items: center;
  gap: var(--space-3);
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted, #64748b);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.head-actions {
  text-align: right;
}

.dns-empty-filter {
  padding: var(--space-6) var(--space-4);
  text-align: center;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.dns-row + .dns-row {
  border-top: 1px solid var(--color-border-subtle, #e2e8f0);
}

.dns-row-main {
  display: grid;
  grid-template-columns:
    22px
    minmax(170px, 1.1fr)
    minmax(200px, 1.25fr)
    minmax(150px, 1fr)
    minmax(150px, 1fr)
    minmax(150px, 0.9fr)
    minmax(164px, auto);
  align-items: start;
  gap: var(--space-3);
  min-width: 0;
  padding: var(--space-4);
}

.mobile-label {
  display: none;
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
}

.checkmark {
  width: 18px;
  height: 18px;
  margin-top: 2px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: 5px;
  color: var(--color-surface-elevated);
}

.checkmark[data-selected="true"] {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
}

.domain-cell,
.record-cell,
.code-cell,
.row-state {
  display: grid;
  align-content: start;
  gap: 3px;
  min-width: 0;
}

.domain-cell strong,
.record-cell strong {
  overflow-wrap: break-word;
  word-break: normal;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
}

.domain-cell small,
.record-cell small,
.row-state small {
  overflow-wrap: break-word;
  word-break: normal;
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 1.45;
}

.issue-pill {
  display: inline-flex;
  min-height: 24px;
  max-width: 100%;
  align-items: center;
  justify-self: start;
  border-radius: 6px;
  padding: 4px 8px;
  background: rgba(217, 119, 6, 0.14);
  color: #b45309;
  font-size: 11px;
  font-weight: 700;
  white-space: normal;
  line-height: 1.35;
  overflow-wrap: anywhere;
}

.issue-pill[data-status="failed"] {
  background: rgba(220, 38, 38, 0.12);
  color: var(--color-status-danger, #dc2626);
}

.issue-pill[data-status="verified"] {
  background: rgba(5, 150, 105, 0.14);
  color: var(--color-status-success, #059669);
}

.issue-pill[data-status="propagating"] {
  background: rgba(2, 132, 199, 0.12);
  color: var(--color-status-info, #0284c7);
}

.row-actions {
  justify-content: flex-end;
  gap: var(--space-2);
  flex-wrap: nowrap;
}

.diagnostic-panel {
  display: grid;
  gap: var(--space-3);
  padding: var(--space-4) var(--space-5);
  background: #0f172a;
  color: #cbd5e1;
}

.diagnostic-panel p,
.diagnostic-grid span {
  color: #94a3b8;
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.diagnostic-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.diagnostic-grid div {
  display: grid;
  gap: var(--space-1);
  border: 1px solid rgba(148, 163, 184, 0.16);
  border-radius: 10px;
  padding: var(--space-3);
  background: #1e293b;
}

code {
  overflow-wrap: anywhere;
  color: var(--color-status-success, #059669);
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 12px;
  line-height: 1.45;
}

.diagnostic-panel code {
  color: #5eead4;
}

code.danger,
.diagnostic-panel code.danger {
  color: #f87171;
}

.code-cell code.danger {
  color: var(--color-status-danger, #dc2626);
}

@media (max-width: 900px) {
  .surface-header,
  .filter-toolbar {
    align-items: stretch;
    flex-direction: column;
  }

  .dns-table-scroll {
    overflow-x: visible;
  }

  .dns-table {
    min-width: 0;
  }

  .dns-table-head {
    display: none;
  }

  .dns-row-main {
    grid-template-columns: 1fr;
    gap: var(--space-3);
    padding: var(--space-4);
  }

  .checkmark {
    display: none;
  }

  .mobile-label {
    display: block;
  }

  .row-actions {
    justify-content: flex-start;
    flex-wrap: wrap;
    padding-top: var(--space-1);
  }

  .row-actions :deep(.app-button) {
    min-height: 44px;
  }

  .diagnostic-grid {
    grid-template-columns: 1fr;
  }

  .diagnostic-panel {
    padding: var(--space-4);
  }
}
</style>
