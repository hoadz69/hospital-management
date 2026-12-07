<script setup lang="ts">
import { AppButton, StatePanel } from "@clinic-saas/ui";
import { CheckCircle2, ChevronRight } from "lucide-vue-next";
import { computed } from "vue";

export type SslPendingRow = {
  id: string;
  domainName: string;
  tenantSlug: string;
  orderId: string;
  status: string;
  eta: string;
  progress: number;
};

type SslPendingState = "ready" | "loading" | "empty" | "error" | "success";

const props = withDefaults(
  defineProps<{
    rows?: SslPendingRow[];
    state?: SslPendingState;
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
  reissue: [rowId: string];
}>();

const fallbackRows: SslPendingRow[] = [
  {
    id: "ssl-tamduc",
    domainName: "tamduc-derm.com.vn",
    tenantSlug: "tamduc-derm",
    orderId: "ssl-2026-05-10-7421",
    status: "Đang xác thực quyền sở hữu tên miền",
    eta: "Dự kiến 30 giây",
    progress: 78
  },
  {
    id: "ssl-saigonkids",
    domainName: "saigon-kids.vn",
    tenantSlug: "saigon-kids",
    orderId: "ssl-2026-05-10-7422",
    status: "Đang gửi yêu cầu chứng chỉ bảo mật",
    eta: "Dự kiến 2 phút",
    progress: 36
  },
  {
    id: "ssl-ndtp",
    domainName: "ndtp-pediatric.com",
    tenantSlug: "ndtp-pediatric",
    orderId: "ssl-2026-05-10-7423",
    status: "Đang tạo bản ghi xác thực",
    eta: "Dự kiến 3 phút",
    progress: 18
  }
];

const displayRows = computed(() => {
  if (props.state === "empty") {
    return [];
  }
  return props.rows.length > 0 ? props.rows : fallbackRows;
});
const pipelineSteps = [
  "DNS hợp lệ",
  "Tạo yêu cầu chứng chỉ",
  "Gửi xác thực",
  "Xác thực tự động",
  "Cấp chứng chỉ",
  "Đang hoạt động"
];

const averageProgress = computed(() => {
  if (displayRows.value.length === 0) {
    return 0;
  }

  return Math.round(displayRows.value.reduce((total, row) => total + row.progress, 0) / displayRows.value.length);
});

const stateTitle = computed(() => {
  if (props.state === "loading") {
    return "Đang kiểm tra lại chứng chỉ SSL";
  }

  if (props.state === "empty") {
    return "Không có chứng chỉ nào đang chờ cấp";
  }

  if (props.state === "error") {
    return "Chứng chỉ SSL cần kiểm tra lại";
  }

  if (props.state === "success") {
    return "Đã tiếp nhận yêu cầu kiểm tra SSL";
  }

  return "";
});

const stateDescription = computed(() => {
  if (props.stateMessage) {
    return props.stateMessage;
  }

  if (props.state === "loading") {
    return "Hệ thống đang kiểm tra xác thực tự động và tiến trình cấp chứng chỉ.";
  }

  if (props.state === "empty") {
    return "Tất cả chứng chỉ SSL của phòng khám đã được cấp phát đầy đủ.";
  }

  if (props.state === "error") {
    return "Chưa xác minh được chứng chỉ SSL. Vui lòng thử lại sau khi bản ghi DNS đã khớp.";
  }

  if (props.state === "success") {
    return "Trạng thái chứng chỉ SSL đã được cập nhật mới nhất.";
  }

  return "";
});

function progressWidth(progress: number) {
  return `${Math.min(Math.max(progress, 8), 100)}%`;
}
</script>

<template>
  <section class="ssl-pending-surface" aria-labelledby="ssl-pending-title">
    <header v-if="!hideHeader" class="surface-header">
      <div>
        <p class="surface-eyebrow">Quy trình chứng chỉ SSL</p>
        <h3 id="ssl-pending-title">Tiến trình cấp phát chứng chỉ SSL</h3>
      </div>
      <div class="ssl-summary">
        <span class="ssl-count">Đang cấp ({{ displayRows.length }})</span>
        <span class="ssl-count secondary">Trung bình {{ averageProgress }}%</span>
      </div>
    </header>

    <div v-else class="compact-meta-bar">
      <p class="eta-copy">Thời gian cấp dự kiến: 1–3 phút mỗi chứng chỉ · Tự động gia hạn trước 30 ngày hết hạn</p>
      <div class="ssl-summary">
        <span class="ssl-count">Đang cấp ({{ displayRows.length }})</span>
        <span class="ssl-count secondary">Trung bình {{ averageProgress }}%</span>
      </div>
    </div>

    <p v-if="!hideHeader" class="eta-copy">
      Thời gian cấp dự kiến: 1–3 phút mỗi chứng chỉ · Tự động gia hạn trước 30 ngày hết hạn
    </p>

    <div v-if="state === 'empty'" class="healthy-empty-card" role="status">
      <span class="healthy-empty-icon" aria-hidden="true">
        <CheckCircle2 :size="22" :stroke-width="2" />
      </span>
      <div class="healthy-empty-copy">
        <strong>Không có chứng chỉ SSL nào đang chờ cấp phát</strong>
        <p>{{ stateMessage || "Toàn bộ tên miền hợp lệ đã được bảo vệ bằng chứng chỉ SSL tự động." }}</p>
      </div>
    </div>

    <StatePanel
      v-else-if="state !== 'ready'"
      :title="stateTitle"
      :description="stateDescription"
      :tone="state === 'loading' ? 'loading' : state === 'success' ? 'success' : state === 'error' ? 'danger' : 'neutral'"
      :busy="state === 'loading'"
    >
      <template v-if="state === 'error' && displayRows.length > 0" #action>
        <AppButton label="Kiểm tra lại SSL" variant="secondary" @click="emit('reissue', displayRows[0].id)" />
      </template>
    </StatePanel>

    <div v-if="state !== 'loading' && state !== 'empty'" class="ssl-table" role="table" aria-label="Danh sách chứng chỉ SSL đang chờ cấp">
      <article v-for="row in displayRows" :key="row.id" class="ssl-row" role="row">
        <div class="ssl-row-top">
          <div class="domain-cell">
            <strong>{{ row.domainName }}</strong>
            <small>Phòng khám: {{ row.tenantSlug }} · Mã đơn: {{ row.orderId }}</small>
          </div>
          <div class="ssl-row-meta">
            <span class="status-pill">{{ row.status }}</span>
            <span class="eta">{{ row.eta }}</span>
            <AppButton label="Kiểm tra lại" variant="secondary" size="sm" @click="emit('reissue', row.id)" />
          </div>
        </div>
        <div class="progress-track" aria-hidden="true">
          <span :style="{ width: progressWidth(row.progress) }"></span>
        </div>
      </article>
    </div>

    <div class="state-machine" aria-label="Quy trình xác thực chứng chỉ tự động">
      <p>Các bước cấp phát chứng chỉ SSL tự động</p>
      <div class="pipeline">
        <template v-for="(step, index) in pipelineSteps" :key="step">
          <span class="pipeline-step" :data-step="index">{{ step }}</span>
          <ChevronRight
            v-if="index < pipelineSteps.length - 1"
            :size="15"
            :stroke-width="2"
            class="pipeline-arrow"
            aria-hidden="true"
          />
        </template>
      </div>
    </div>
  </section>
</template>

<style scoped>
.ssl-pending-surface {
  display: grid;
  gap: var(--space-4);
  min-width: 0;
  max-width: 100%;
}

.surface-header,
.compact-meta-bar,
.ssl-summary,
.ssl-row-top,
.ssl-row-meta {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.surface-header,
.compact-meta-bar,
.ssl-row-top {
  justify-content: space-between;
}

.surface-header h3,
.surface-header p,
.eta-copy,
.state-machine p {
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

.ssl-count {
  display: inline-flex;
  min-height: 28px;
  align-items: center;
  border-radius: var(--radius-pill, 999px);
  padding: 0 var(--space-3);
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.ssl-count.secondary {
  background: color-mix(in srgb, var(--color-status-info, #0284c7) 12%, var(--color-surface-elevated, #ffffff));
  border: 1px solid rgba(2, 132, 199, 0.22);
  color: var(--color-status-info, #0284c7);
}

.eta-copy {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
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

.ssl-table,
.state-machine {
  overflow: hidden;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-card, 14px);
  background: var(--color-surface-elevated, #ffffff);
  min-width: 0;
}

.ssl-row {
  display: grid;
  gap: var(--space-3);
  padding: var(--space-4);
}

.ssl-row + .ssl-row {
  border-top: 1px solid var(--color-border-subtle, #e2e8f0);
}

.ssl-row-top {
  min-width: 0;
  gap: var(--space-3);
}

.domain-cell {
  display: grid;
  gap: 2px;
  min-width: 200px;
  flex: 1 1 240px;
}

.domain-cell strong {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 700;
  word-break: break-word;
}

.domain-cell small {
  color: var(--color-text-muted);
  font-size: 12px;
  overflow-wrap: anywhere;
}

.ssl-row-meta {
  flex: 0 1 auto;
  justify-content: flex-end;
  gap: var(--space-2);
}

.status-pill {
  display: inline-flex;
  min-height: 26px;
  align-items: center;
  border-radius: 6px;
  padding: 4px 10px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 600;
  line-height: 1.35;
}

.eta {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.progress-track {
  height: 6px;
  overflow: hidden;
  border-radius: var(--radius-pill, 999px);
  background: var(--color-surface-muted, #f1f5f9);
}

.progress-track span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: linear-gradient(90deg, #14b8a6, #0d9488);
  transition: width 220ms ease;
}

.state-machine {
  display: grid;
  gap: var(--space-3);
  padding: var(--space-4);
}

.state-machine p {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
}

.pipeline {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.pipeline-step {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: var(--radius-pill, 999px);
  padding: 0 12px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
}

.pipeline-step[data-step="0"],
.pipeline-step[data-step="5"] {
  background: rgba(5, 150, 105, 0.14);
  color: var(--color-status-success, #059669);
}

.pipeline-step[data-step="1"] {
  background: rgba(2, 132, 199, 0.12);
  color: var(--color-status-info, #0284c7);
}

.pipeline-step[data-step="4"] {
  background: rgba(13, 148, 136, 0.18);
  color: var(--color-brand-primary-strong, #0f766e);
}

.pipeline-arrow {
  color: var(--color-text-muted);
  flex-shrink: 0;
}

@media (max-width: 720px) {
  .surface-header,
  .compact-meta-bar,
  .ssl-row-top {
    align-items: stretch;
    flex-direction: column;
  }

  .domain-cell {
    min-width: 0;
    flex: 1 1 auto;
  }

  .ssl-row-meta {
    justify-content: flex-start;
  }

  .ssl-row-meta :deep(.app-button) {
    min-height: 44px;
  }
}
</style>
