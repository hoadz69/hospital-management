<script setup lang="ts">
import { computed } from "vue";
import { AppButton, StatePanel } from "@clinic-saas/ui";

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
  }>(),
  {
    rows: () => [],
    state: "ready",
    stateMessage: undefined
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
    orderId: "le-order-2026-05-10-7421",
    status: "Verifying ACME challenge",
    eta: "ETA 30s",
    progress: 78
  },
  {
    id: "ssl-saigonkids",
    domainName: "saigon-kids.vn",
    tenantSlug: "saigon-kids",
    orderId: "le-order-2026-05-10-7422",
    status: "Submitting CSR",
    eta: "ETA 2m",
    progress: 36
  },
  {
    id: "ssl-ndtp",
    domainName: "ndtp-pediatric.com",
    tenantSlug: "ndtp-pediatric",
    orderId: "le-order-2026-05-10-7423",
    status: "Creating challenge",
    eta: "ETA 3m",
    progress: 18
  }
];

const displayRows = computed(() => (props.rows.length > 0 ? props.rows : fallbackRows));
const pipelineSteps = ["DNS hợp lệ", "Tạo yêu cầu CSR", "Gửi xác thực", "Kiểm duyệt ACME", "Cấp chứng chỉ", "Đang hoạt động"];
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
    return "Hệ thống đang kiểm tra xác thực ACME và tiến trình cấp chứng chỉ.";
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
    <header class="surface-header">
      <div>
        <p class="surface-eyebrow">Quy trình chứng chỉ SSL</p>
        <h3 id="ssl-pending-title">Tiến trình cấp phát chứng chỉ SSL</h3>
      </div>
      <div class="ssl-summary">
        <span class="ssl-count">Đang cấp ({{ displayRows.length }})</span>
        <span class="ssl-count secondary">Trung bình {{ averageProgress }}%</span>
      </div>
    </header>

    <p class="eta-copy">Thời gian cấp dự kiến: 1–3 phút mỗi chứng chỉ · Tự động gia hạn trước 30 ngày hết hạn</p>

    <StatePanel
      v-if="state !== 'ready'"
      :title="stateTitle"
      :description="stateDescription"
      :tone="state === 'loading' ? 'loading' : state === 'success' ? 'success' : state === 'error' ? 'danger' : 'neutral'"
      :busy="state === 'loading'"
    >
      <template v-if="state === 'error' && displayRows.length > 0" #action>
        <AppButton label="Kiểm tra lại SSL" variant="secondary" @click="$emit('reissue', displayRows[0].id)" />
      </template>
    </StatePanel>

    <div v-if="state !== 'loading' && state !== 'empty'" class="ssl-table" role="table" aria-label="Danh sách chứng chỉ SSL đang chờ cấp">
      <article v-for="row in displayRows" :key="row.id" class="ssl-row" role="row">
        <div class="ssl-row-top">
          <div class="domain-cell">
            <strong>{{ row.domainName }}</strong>
            <small>Phòng khám: {{ row.tenantSlug }} · Mã đơn: {{ row.orderId }}</small>
          </div>
          <span class="status-pill">{{ row.status }}</span>
          <span class="eta">{{ row.eta }}</span>
          <AppButton label="Kiểm tra lại" variant="secondary" @click="$emit('reissue', row.id)" />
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
          <span :data-step="index">{{ step }}</span>
          <i v-if="index < pipelineSteps.length - 1" aria-hidden="true"></i>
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
}

.surface-header,
.ssl-summary,
.ssl-row-top,
.pipeline {
  display: flex;
  align-items: center;
  gap: var(--space-3);
}

.surface-header {
  justify-content: space-between;
}

.surface-header h3,
.surface-header p,
.eta-copy,
.state-machine p {
  margin: 0;
}

.surface-eyebrow {
  color: var(--color-status-specialty);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.surface-header h3 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 18px;
}

.ssl-count {
  display: inline-flex;
  min-height: 28px;
  align-items: center;
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-status-specialty);
  color: var(--color-surface-elevated);
  font-size: 11px;
  font-weight: 900;
  white-space: nowrap;
}

.ssl-count.secondary {
  background: color-mix(in srgb, var(--color-status-info) 14%, var(--color-surface-muted));
  color: var(--color-status-info);
}

.eta-copy {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.ssl-table,
.state-machine {
  overflow: hidden;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
}

.ssl-row {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
}

.ssl-row + .ssl-row {
  border-top: 1px solid var(--color-border-subtle);
}

.ssl-row-top {
  min-width: 0;
}

.domain-cell {
  display: grid;
  gap: 2px;
  min-width: 0;
  flex: 1 1 auto;
}

.domain-cell strong {
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
  font-size: 14px;
}

.domain-cell small {
  overflow-wrap: anywhere;
  color: var(--color-text-muted);
  font-size: 11px;
}

.status-pill {
  display: inline-flex;
  min-height: 24px;
  align-items: center;
  border-radius: 5px;
  padding: 0 var(--space-2);
  background: var(--color-status-specialty);
  color: var(--color-surface-elevated);
  font-size: 11px;
  font-weight: 900;
  white-space: nowrap;
}

.eta {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.progress-track {
  height: 6px;
  overflow: hidden;
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
}

.progress-track span {
  display: block;
  height: 100%;
  border-radius: inherit;
  background: var(--color-status-specialty);
}

.state-machine {
  display: grid;
  gap: var(--space-4);
  padding: var(--space-4);
}

.state-machine p {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
}

.pipeline span {
  min-height: 32px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-status-specialty);
  color: var(--color-surface-elevated);
  font-size: 11px;
  font-weight: 900;
  white-space: nowrap;
}

.pipeline span[data-step="0"],
.pipeline span[data-step="5"] {
  background: var(--color-status-success);
}

.pipeline span[data-step="1"] {
  background: var(--color-status-info);
}

.pipeline span[data-step="4"] {
  background: var(--color-brand-accent);
}

.pipeline i {
  height: 2px;
  flex: 1 1 24px;
  background: var(--color-text-muted);
}

@media (max-width: 900px) {
  .surface-header,
  .ssl-summary,
  .ssl-row-top {
    align-items: stretch;
    flex-direction: column;
  }

  .pipeline {
    align-items: stretch;
    flex-direction: column;
  }

  .pipeline i {
    width: 2px;
    height: 16px;
    flex: 0 0 16px;
    margin-left: var(--space-4);
  }
}
</style>
