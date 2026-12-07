<script setup lang="ts">
// Trang Nhật ký bảo mật & Kiểm toán đa phòng khám nối GET /api/owner/audit-logs, tự tổng hợp lịch sử khởi tạo phòng khám khi chưa có sự kiện kiểm toán mới.
import type {
  OwnerAuditActionType,
  OwnerAuditLogEntry,
  OwnerAuditSeverity,
  TenantSummary
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { Copy, RefreshCw } from "lucide-vue-next";
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import {
  formatActorLabel,
  formatFriendlyApiError,
  formatPlanLabel,
  formatTenantStatus,
  resolveTenantDomain
} from "../services/labels";
import { ownerOperationsClient, type OwnerDataSource } from "../services/ownerOperationsClient";
import { tenantClient } from "../services/tenantClient";

const auditEntries = ref<OwnerAuditLogEntry[]>([]);
const totalCount = ref(0);
const criticalCount = ref(0);
const piiCount = ref(0);
const dataSource = ref<OwnerDataSource>("api");
const derivedFromTenantHistory = ref(false);
const loading = ref(false);
const loadError = ref<string | null>(null);

const searchQuery = ref("");
const actionFilter = ref<"all" | OwnerAuditActionType>("all");
const severityFilter = ref<"all" | OwnerAuditSeverity>("all");
const selectedEntryId = ref<string>("");
const copyNotice = ref<string | null>(null);

let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null;
let latestRequestId = 0;

const hasActiveFilters = computed(
  () =>
    searchQuery.value.trim() !== "" ||
    actionFilter.value !== "all" ||
    severityFilter.value !== "all"
);

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Nhật ký trực tiếp" : "Chế độ dữ liệu mẫu"
);
const dataSourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

const selectedEntry = computed(
  () =>
    auditEntries.value.find((entry) => entry.id === selectedEntryId.value) ??
    auditEntries.value[0] ??
    null
);

const formattedDetailSnapshot = computed(() => {
  if (!selectedEntry.value) {
    return "{}";
  }

  return JSON.stringify(
    {
      maSuKien: selectedEntry.value.id,
      thoiGian: selectedEntry.value.occurredAtUtc,
      maTruyVet: selectedEntry.value.correlationId,
      chinhSachLuuTru:
        selectedEntry.value.retentionPolicy === "6y-hipaa"
          ? "6 năm lưu trữ dài hạn"
          : "90 ngày tra cứu nhanh",
      nguoiThucHien: formatActorLabel(selectedEntry.value.actor),
      chiTiet: selectedEntry.value.payload
    },
    null,
    2
  );
});

function maskEmail(email: string | undefined): string {
  if (!email || !email.includes("@")) {
    return "Đã ẩn thông tin liên hệ";
  }
  const [name, domainPart] = email.split("@");
  const prefix = name.slice(0, Math.min(2, name.length));
  return `${prefix}***@${domainPart}`;
}

function buildTenantHistoryEntries(tenants: TenantSummary[]): OwnerAuditLogEntry[] {
  return [...tenants]
    .sort((left, right) => new Date(right.createdAt).getTime() - new Date(left.createdAt).getTime())
    .slice(0, 10)
    .map((tenant) => {
      const displayName = tenant.displayName || tenant.clinicName;
      const planLabel = formatPlanLabel(tenant.planCode, tenant.planDisplayName);
      return {
        id: `init-${tenant.id.slice(0, 8)}`,
        occurredAtUtc: tenant.createdAt || new Date().toISOString(),
        action: "tenant.created",
        actionLabel: "Khởi tạo phòng khám",
        severity: "info",
        tenantId: tenant.id,
        tenantSlug: tenant.slug,
        tenantName: displayName,
        actor: "owner-super-admin",
        actorRole: "Quản trị viên Nền tảng",
        correlationId: `clinic-${tenant.id.slice(0, 8)}`,
        retentionPolicy: "90d-linear",
        summary: `Khởi tạo hồ sơ phòng khám ${displayName} với ${planLabel} (${formatTenantStatus(tenant.status)}).`,
        payload: {
          phongKham: displayName,
          maDinhDanh: tenant.slug,
          goiDichVu: planLabel,
          trangThai: formatTenantStatus(tenant.status),
          tenMienMacDinh: resolveTenantDomain(tenant),
          lienHeAnDanh: maskEmail(tenant.contactEmail)
        }
      };
    });
}

function formatTimestamp(value: string): string {
  if (!value) {
    return "—";
  }
  const parsed = new Date(value);
  if (Number.isNaN(parsed.getTime())) {
    return value;
  }
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit"
  }).format(parsed);
}

function severityLabel(severity: OwnerAuditSeverity) {
  if (severity === "critical") return "Nghiêm trọng";
  if (severity === "warning") return "Cảnh báo";
  return "Thông tin";
}

function severityTone(severity: OwnerAuditSeverity) {
  if (severity === "critical") return "danger";
  if (severity === "warning") return "warning";
  return "info";
}

async function loadAuditLogs() {
  const requestId = ++latestRequestId;
  loading.value = true;
  loadError.value = null;
  derivedFromTenantHistory.value = false;

  try {
    const result = await ownerOperationsClient.listAuditLogs({
      severity: severityFilter.value,
      action: actionFilter.value,
      search: searchQuery.value.trim() || undefined,
      limit: 50,
      offset: 0
    });

    if (requestId !== latestRequestId) {
      return;
    }

    dataSource.value = result.source;

    if (result.data.items.length === 0 && !hasActiveFilters.value) {
      const tenants = await tenantClient.listTenants().catch(() => [] as TenantSummary[]);
      if (requestId !== latestRequestId) {
        return;
      }

      if (tenants.length > 0) {
        const derivedEntries = buildTenantHistoryEntries(tenants);
        auditEntries.value = derivedEntries;
        totalCount.value = derivedEntries.length;
        criticalCount.value = 0;
        piiCount.value = 0;
        derivedFromTenantHistory.value = true;
        selectedEntryId.value = derivedEntries[0]?.id ?? "";
        return;
      }
    }

    auditEntries.value = result.data.items;
    totalCount.value = result.data.total;
    criticalCount.value = result.data.criticalCount;
    piiCount.value = result.data.piiAccessCount;

    if (result.source === "mock" && result.errorMessage) {
      loadError.value = formatFriendlyApiError(
        result.errorMessage,
        "Chưa đồng bộ được nhật ký trực tiếp từ máy chủ. Đang hiển thị bản ghi tham khảo."
      );
    }

    if (
      result.data.items.length > 0 &&
      !result.data.items.some((entry) => entry.id === selectedEntryId.value)
    ) {
      selectedEntryId.value = result.data.items[0].id;
    } else if (result.data.items.length === 0) {
      selectedEntryId.value = "";
    }
  } catch (error) {
    if (requestId !== latestRequestId) {
      return;
    }

    dataSource.value = "mock";
    auditEntries.value = [];
    totalCount.value = 0;
    criticalCount.value = 0;
    piiCount.value = 0;
    selectedEntryId.value = "";
    loadError.value = formatFriendlyApiError(
      error,
      "Không thể tải nhật ký kiểm toán. Vui lòng thử lại sau."
    );
  } finally {
    if (requestId === latestRequestId) {
      loading.value = false;
    }
  }
}

function resetFilters() {
  searchQuery.value = "";
  actionFilter.value = "all";
  severityFilter.value = "all";
}

async function copyDetails() {
  try {
    if (typeof navigator !== "undefined" && navigator.clipboard) {
      await navigator.clipboard.writeText(formattedDetailSnapshot.value);
    }
    copyNotice.value = `Đã sao chép chi tiết sự kiện ${selectedEntry.value?.id} đã được ẩn danh dữ liệu nhạy cảm.`;
  } catch {
    copyNotice.value = "Không thể truy cập bộ nhớ tạm trình duyệt. Bạn có thể chọn trực tiếp nội dung chi tiết bên dưới.";
  }
}

watch([actionFilter, severityFilter], () => {
  void loadAuditLogs();
});

watch(searchQuery, () => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
  }
  searchDebounceTimer = setTimeout(() => {
    void loadAuditLogs();
  }, 250);
});

onMounted(() => {
  void loadAuditLogs();
});

onBeforeUnmount(() => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
  }
});
</script>

<template>
  <div class="audit-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng · Kiểm toán bảo mật</p>
        <h2>Nhật ký bảo mật &amp; Kiểm toán đa phòng khám</h2>
        <p class="heading-copy">
          Theo dõi toàn bộ sự kiện nhạy cảm trên toàn hệ thống: khởi tạo phòng khám, đổi gói dịch vụ, xác minh DNS, yêu cầu hoàn tiền và truy cập dữ liệu cá nhân.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <StatusPill
          v-if="derivedFromTenantHistory"
          label="Tổng hợp từ lịch sử phòng khám"
          tone="info"
        />
        <StatusPill label="Tự động ẩn danh dữ liệu nhạy cảm" tone="success" />
        <AppButton
          :label="loading ? 'Đang tải...' : 'Làm mới'"
          variant="secondary"
          :disabled="loading"
          @click="loadAuditLogs"
        >
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </section>

    <StatePanel
      v-if="loadError"
      title="Lưu ý đồng bộ nhật ký kiểm toán"
      :description="loadError"
      tone="warning"
    />

    <section class="kpi-grid" aria-label="Tổng hợp nhật ký bảo mật">
      <KPITile label="Sự kiện kiểm toán" :value="totalCount" meta="Nhật ký toàn hệ thống theo bộ lọc" tone="info" />
      <KPITile label="Mức nghiêm trọng" :value="criticalCount" meta="Hoàn tiền và truy cập hồ sơ y tế" tone="danger" />
      <KPITile label="Truy cập dữ liệu cá nhân" :value="piiCount" meta="Lưu trữ bảo mật 6 năm" tone="warning" />
      <KPITile
        label="Chính sách lưu trữ"
        value="90 ngày / 6 năm"
        meta="90 ngày tra cứu nhanh · 6 năm lưu trữ dài hạn"
        tone="specialty"
      />
    </section>

    <AppCard>
      <div class="filter-bar">
        <input
          v-model="searchQuery"
          type="search"
          class="filter-input"
          placeholder="Tìm theo phòng khám, người thực hiện, mã truy vết hoặc nội dung..."
          aria-label="Tìm nhật ký bảo mật"
        />

        <select v-model="actionFilter" class="filter-select" aria-label="Lọc theo hành động">
          <option value="all">Tất cả hành động</option>
          <option value="tenant.created">Tạo phòng khám mới</option>
          <option value="plan.changed">Đổi gói dịch vụ</option>
          <option value="domain.dns_verified">Xác minh DNS</option>
          <option value="billing.refund_intent">Yêu cầu hoàn tiền</option>
          <option value="patient.pii_access">Truy cập dữ liệu cá nhân</option>
          <option value="platform.settings_updated">Cập nhật cài đặt nền tảng</option>
        </select>

        <select v-model="severityFilter" class="filter-select" aria-label="Lọc theo mức độ">
          <option value="all">Mọi mức độ</option>
          <option value="info">Thông tin</option>
          <option value="warning">Cảnh báo</option>
          <option value="critical">Nghiêm trọng</option>
        </select>

        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <EmptyState
        v-if="!loading && auditEntries.length === 0"
        label="Không tìm thấy sự kiện nhật ký phù hợp."
        helper="Thử thay đổi loại hành động, mức độ cảnh báo hoặc xóa từ khóa tìm kiếm để xem toàn bộ sự kiện."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else-if="auditEntries.length > 0" class="audit-layout">
        <div class="audit-list" role="table" aria-label="Danh sách nhật ký bảo mật đa phòng khám">
          <article
            v-for="entry in auditEntries"
            :key="entry.id"
            class="audit-row"
            :class="{ 'audit-row--active': selectedEntry?.id === entry.id }"
            role="row"
            @click="selectedEntryId = entry.id"
          >
            <div class="audit-row-top">
              <div class="audit-badges">
                <StatusPill :label="entry.actionLabel" tone="neutral" />
                <StatusPill :label="severityLabel(entry.severity)" :tone="severityTone(entry.severity)" />
              </div>
              <span class="audit-time tabular">{{ formatTimestamp(entry.occurredAtUtc) }}</span>
            </div>

            <p class="audit-summary">{{ entry.summary }}</p>

            <div class="audit-meta">
              <span>Phòng khám: <strong>{{ entry.tenantName || entry.tenantSlug }}</strong></span>
              <span>Người thực hiện: <strong>{{ formatActorLabel(entry.actor) }}</strong></span>
              <span>Mã truy vết: <code>{{ entry.correlationId ?? "—" }}</code></span>
            </div>
          </article>
        </div>

        <aside v-if="selectedEntry" class="detail-panel" aria-label="Chi tiết sự kiện kiểm toán đã ẩn danh">
          <div class="detail-header">
            <div>
              <p class="eyebrow">Dữ liệu chi tiết đã ẩn danh</p>
              <h3>{{ selectedEntry.actionLabel }} · {{ selectedEntry.id }}</h3>
            </div>
            <AppButton label="Sao chép chi tiết" variant="secondary" @click="copyDetails">
              <template #icon>
                <Copy :size="14" :stroke-width="2" />
              </template>
            </AppButton>
          </div>

          <StatePanel
            v-if="copyNotice"
            title="Thao tác sao chép"
            :description="copyNotice"
            tone="success"
          />

          <div class="detail-meta-grid">
            <div>
              <span>Phòng khám</span>
              <strong>{{ selectedEntry.tenantName || selectedEntry.tenantSlug }}</strong>
            </div>
            <div>
              <span>Chính sách lưu trữ</span>
              <strong>{{ selectedEntry.retentionPolicy === "6y-hipaa" ? "6 năm lưu trữ dài hạn" : "90 ngày tra cứu nhanh" }}</strong>
            </div>
          </div>

          <pre class="detail-viewer"><code>{{ formattedDetailSnapshot }}</code></pre>
        </aside>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.audit-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 46%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading h2,
.page-heading p,
.detail-header h3,
.detail-header p,
.audit-summary {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 700;
  line-height: 32px;
}

.heading-copy {
  margin-top: var(--space-2);
  max-width: 720px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.heading-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.filter-bar {
  display: grid;
  grid-template-columns: minmax(220px, 1.4fr) repeat(2, minmax(160px, 0.7fr)) auto;
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.filter-input,
.filter-select {
  min-height: 40px;
  width: 100%;
  min-width: 0;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.filter-input:focus,
.filter-select:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
}

.audit-layout {
  display: grid;
  grid-template-columns: minmax(0, 1.25fr) minmax(320px, 0.95fr);
  gap: var(--space-4);
  align-items: start;
}

.audit-list {
  display: grid;
  gap: var(--space-3);
  min-width: 0;
}

.audit-row {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  cursor: pointer;
  transition: border-color 150ms ease, background 150ms ease;
}

.audit-row:hover {
  border-color: rgba(13, 148, 136, 0.4);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.audit-row--active {
  border-color: var(--color-brand-primary);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.audit-row-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.audit-badges {
  display: flex;
  gap: 6px;
  flex-wrap: wrap;
}

.audit-time {
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-muted);
}

.tabular {
  font-variant-numeric: tabular-nums;
}

.audit-summary {
  font-size: 13px;
  line-height: 20px;
  color: var(--color-text-primary);
}

.audit-meta {
  display: flex;
  gap: var(--space-3);
  flex-wrap: wrap;
  font-size: 11px;
  color: var(--color-text-secondary);
}

.audit-meta code {
  font-family: var(--font-family-mono);
  color: var(--color-brand-primary-strong, #0f766e);
}

.detail-panel {
  display: grid;
  gap: var(--space-3);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-page);
  min-width: 0;
}

.detail-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.detail-header h3 {
  margin-top: 4px;
  font-size: 15px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.detail-meta-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-2);
}

.detail-meta-grid div {
  padding: var(--space-3);
  border-radius: var(--radius-input);
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  min-width: 0;
}

.detail-meta-grid span,
.detail-meta-grid strong {
  display: block;
}

.detail-meta-grid span {
  font-size: 11px;
  color: var(--color-text-muted);
}

.detail-meta-grid strong {
  margin-top: 2px;
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text-primary);
  overflow-wrap: anywhere;
}

.detail-viewer {
  margin: 0;
  padding: var(--space-4);
  border-radius: var(--radius-input);
  background: var(--color-admin-sidebar, #0f172a);
  color: #e2e8f0;
  font-family: var(--font-family-mono);
  font-size: 12px;
  line-height: 19px;
  overflow-x: auto;
}

@media (max-width: 1120px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .filter-bar {
    grid-template-columns: 1fr 1fr;
  }

  .audit-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .filter-bar,
  .detail-meta-grid {
    grid-template-columns: 1fr;
  }
}
</style>
