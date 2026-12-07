<script setup lang="ts">
// Drawer hiển thị chi tiết phòng khám khi Owner Admin chọn hàng trong danh sách.
// Có 3 tab tương tác thực sự (Tổng quan, Tên miền, Tính năng), hỗ trợ đóng bằng Esc, nút X, click nền.
import type { DomainDnsSslState, TenantDetail, TenantDomain, TenantDomainStatus, TenantStatus } from "@clinic-saas/shared-types";
import { AppButton, AppCard, DomainStateRow, PlanBadge, StatusPill } from "@clinic-saas/ui";
import { Archive, CheckCircle2, CircleDashed, HeartPulse, X } from "lucide-vue-next";
import { computed, onBeforeUnmount, ref, watch } from "vue";
import {
  STANDARD_TENANT_MODULES,
  formatDateVi,
  formatDomainStatus,
  formatModuleCode,
  formatPlanLabel,
  formatTenantStatus,
  hasTenantModule,
  normalizeModuleKey,
  resolveTenantDomain,
  resolveTenantModules
} from "../services/labels";
import DomainDnsRetryState, { type DomainDnsRetryRow } from "./DomainDnsRetryState.vue";
import SslPendingState, { type SslPendingRow } from "./SslPendingState.vue";
import TenantLifecycleConfirmModal from "./TenantLifecycleConfirmModal.vue";

type LifecycleAction = "activate" | "suspend" | "archive" | "restore";
type DomainSurface = "dns" | "ssl" | null;
type DomainOperationState = "ready" | "loading" | "empty" | "error" | "success";
type DrawerTab = "overview" | "domains" | "modules";

const props = defineProps<{
  /** Hồ sơ phòng khám đang được xem; có thể undefined trong lúc loading. */
  tenant?: TenantDetail;
  /** Trạng thái mở/đóng drawer; parent giữ để quản lý luồng tương tác. */
  open: boolean;
  /** Cờ đang tải cho phần nội dung khi đang lấy hồ sơ chi tiết. */
  loading?: boolean;
  domainStates?: DomainDnsSslState[];
  domainOperationsLoading?: boolean;
  domainOperationsError?: string | null;
  retryingDomainId?: string | null;
}>();

const emit = defineEmits<{
  close: [];
  updateStatus: [status: TenantStatus];
  retryDomainDns: [domainId: string];
}>();

const activeTab = ref<DrawerTab>("overview");
const lifecycleAction = ref<LifecycleAction>("suspend");
const lifecycleModalOpen = ref(false);
const activeDomainSurface = ref<DomainSurface>(null);

const drawerTabs: { id: DrawerTab; label: string }[] = [
  { id: "overview", label: "Tổng quan" },
  { id: "domains", label: "Tên miền" },
  { id: "modules", label: "Tính năng" }
];

const primaryLifecycleAction = computed<LifecycleAction>(() => {
  if (!props.tenant) {
    return "activate";
  }

  if (props.tenant.status === "Draft") {
    return "activate";
  }

  if (props.tenant.status === "Active") {
    return "suspend";
  }

  return "restore";
});
const primaryLifecycleLabel = computed(() => lifecycleActionLabel(primaryLifecycleAction.value));
const lifecycleTargetStatus = computed(() => targetStatusForAction(lifecycleAction.value));

const resolvedDomain = computed(() => (props.tenant ? resolveTenantDomain(props.tenant) : ""));
const resolvedModules = computed(() => (props.tenant ? resolveTenantModules(props.tenant) : []));
const planDisplayLabel = computed(() =>
  props.tenant ? formatPlanLabel(props.tenant.planCode, props.tenant.planDisplayName) : ""
);

const allModuleRows = computed(() => {
  const activeList = resolvedModules.value;
  const rows: { key: string; label: string; enabled: boolean }[] = STANDARD_TENANT_MODULES.map((code) => ({
    key: code,
    label: formatModuleCode(code),
    enabled: hasTenantModule(activeList, code)
  }));

  const knownKeys = new Set(STANDARD_TENANT_MODULES.map((code) => normalizeModuleKey(code)));
  for (const code of activeList) {
    const normalized = normalizeModuleKey(code);
    if (!knownKeys.has(normalized)) {
      knownKeys.add(normalized);
      rows.push({
        key: code,
        label: formatModuleCode(code),
        enabled: true
      });
    }
  }

  return rows;
});

const enabledModuleCount = computed(() => allModuleRows.value.filter((item) => item.enabled).length);

const domainCards = computed(() => {
  if (!props.tenant) {
    return [];
  }

  const domains =
    props.tenant.domains.length > 0
      ? props.tenant.domains
      : [
          {
            id: `${props.tenant.id}-default-domain`,
            domainName: resolveTenantDomain(props.tenant),
            isPrimary: true,
            status: props.tenant.domainStatus
          }
        ];

  return domains.map((domain) => ({
    ...domain,
    helper: domain.isPrimary
      ? "Tên miền phụ mặc định"
      : domain.status === "verified"
        ? "Tên miền riêng · Đã trỏ CNAME"
        : domainHint(domain.status),
    action: domainAction(domain.status)
  }));
});

const domainCountLabel = computed(() => {
  const count = domainCards.value.length;
  const primaryCount = domainCards.value.filter((domain) => domain.isPrimary).length;
  const customCount = Math.max(count - primaryCount, 0);

  return `${count} tên miền · ${primaryCount} mặc định + ${customCount} tên miền riêng`;
});

const domainOperationSource = computed<DomainDnsSslState[]>(() => {
  if (props.domainStates && props.domainStates.length > 0) {
    return props.domainStates;
  }

  if (!props.tenant) {
    return [];
  }

  return domainCards.value.map((domain) => domainCardToOperationState(props.tenant!, domain));
});

const dnsRetryRows = computed<DomainDnsRetryRow[]>(() =>
  domainOperationSource.value
    .filter((domain) => domain.dnsStatus !== "verified")
    .map((domain) => {
      const record = domain.dnsRecords[0];

      return {
        id: domain.domainId,
        domainName: domain.domainName,
        tenantSlug: props.tenant?.slug ?? "phong-kham",
        recordType: record?.recordType ?? "TXT",
        host: record?.host ?? domain.domainName,
        issue: domain.message ?? record?.message ?? "Đang chờ xác minh DNS",
        lastCheck: formatDomainTimestamp(domain.lastCheckedAt),
        status: domain.dnsStatus,
        selected: domain.dnsStatus !== "verified",
        expanded: domain.dnsStatus === "failed",
        expected: record?.expectedValue ?? undefined,
        actual: record?.actualValue ?? undefined
      };
    })
);

const sslPendingRows = computed<SslPendingRow[]>(() =>
  domainOperationSource.value
    .filter((domain) => domain.sslStatus !== "issued")
    .map((domain, index) => ({
      id: domain.domainId,
      domainName: domain.domainName,
      tenantSlug: props.tenant?.slug ?? "phong-kham",
      orderId: `ssl-${domain.domainId.slice(0, 8)}`,
      status: sslStatusLabel(domain.sslStatus),
      eta: domain.nextRetryAt ? `Thử lại ${formatDomainTimestamp(domain.nextRetryAt)}` : "Theo dõi tự động",
      progress: sslProgress(domain.sslStatus, index)
    }))
);

const dnsSurfaceState = computed<DomainOperationState>(() => domainSurfaceState(dnsRetryRows.value.length));
const sslSurfaceState = computed<DomainOperationState>(() => domainSurfaceState(sslPendingRows.value.length));
const domainOperationMessage = computed(() => {
  if (props.domainOperationsError) {
    return props.domainOperationsError;
  }

  if (props.domainOperationsLoading) {
    return "Đang tải trạng thái DNS và chứng chỉ SSL...";
  }

  if (props.retryingDomainId) {
    return "Đang gửi yêu cầu xác minh lại DNS...";
  }

  return props.domainStates && props.domainStates.length > 0
    ? "Trạng thái DNS và SSL đã được đồng bộ mới nhất."
    : "Đang hiển thị trạng thái tên miền từ hồ sơ phòng khám.";
});

function statusTone(status: TenantStatus) {
  if (status === "Active") {
    return "success";
  }

  if (status === "Suspended" || status === "Archived") {
    return "danger";
  }

  return "warning";
}

function domainTone(status: TenantDomainStatus) {
  if (status === "verified") {
    return "success";
  }

  if (status === "failed") {
    return "danger";
  }

  if (status === "pending") {
    return "warning";
  }

  return "info";
}

function planTone(planCode: TenantDetail["planCode"]) {
  if (planCode === "premium") {
    return "warning";
  }

  if (planCode === "growth") {
    return "neutral";
  }

  return "info";
}

function domainHint(status: TenantDomainStatus) {
  if (status === "pending") {
    return "Bản ghi DNS đang cập nhật. Kiểm tra lại khi đã trỏ xong.";
  }

  if (status === "failed") {
    return "Bản ghi CNAME/TXT chưa khớp. Cần rà soát lại cấu hình.";
  }

  return "Chưa có dữ liệu DNS/SSL từ hệ thống.";
}

function domainAction(status: TenantDomainStatus) {
  if (status === "verified") {
    return "Xem chứng chỉ";
  }

  if (status === "failed") {
    return "Xem lỗi DNS";
  }

  return "Kiểm tra lại";
}

function domainActionTone(status: TenantDomainStatus) {
  if (status === "failed") {
    return "danger" as const;
  }

  if (status === "pending") {
    return "primary" as const;
  }

  return "secondary" as const;
}

function domainSurfaceState(rowCount: number): DomainOperationState {
  if (props.domainOperationsLoading || props.retryingDomainId) {
    return "loading";
  }

  if (props.domainOperationsError) {
    return "error";
  }

  return rowCount === 0 ? "empty" : "ready";
}

function formatDomainTimestamp(value: string | null) {
  if (!value) {
    return "Chưa có lượt kiểm tra";
  }

  const timestamp = new Date(value).getTime();
  if (Number.isNaN(timestamp)) {
    return "Hệ thống vừa cập nhật";
  }

  const minutes = Math.max(0, Math.round((Date.now() - timestamp) / 60000));
  if (minutes < 1) {
    return "Vừa xong";
  }

  if (minutes < 60) {
    return `${minutes} phút trước`;
  }

  return `${Math.round(minutes / 60)} giờ trước`;
}

function sslStatusLabel(status: DomainDnsSslState["sslStatus"]) {
  if (status === "issued") {
    return "Đã cấp chứng chỉ SSL";
  }

  if (status === "failed") {
    return "Lỗi xác thực SSL";
  }

  if (status === "none") {
    return "Chưa tạo yêu cầu SSL";
  }

  return "Đang chờ cấp SSL";
}

function sslProgress(status: DomainDnsSslState["sslStatus"], index: number) {
  if (status === "issued") {
    return 100;
  }

  if (status === "failed") {
    return 28;
  }

  if (status === "none") {
    return 12;
  }

  return index % 2 === 0 ? 58 : 72;
}

function domainCardToOperationState(currentTenant: TenantDetail, domain: TenantDomain): DomainDnsSslState {
  const dnsStatus =
    domain.status === "verified" ? "verified" : domain.status === "failed" ? "failed" : "pending";
  const sslStatus =
    domain.status === "verified" ? "issued" : domain.status === "failed" ? "failed" : "pending";

  return {
    domainId: domain.id,
    domainName: domain.domainName,
    dnsStatus,
    dnsRecords: [
      {
        recordType: domain.isPrimary ? "CNAME" : "TXT",
        host: domain.isPrimary ? domain.domainName : `_clinicos.${domain.domainName}`,
        expectedValue: domain.isPrimary ? "edge.clinicos.vn" : `clinicos-tenant-verify=${currentTenant.slug}`,
        actualValue: domain.status === "failed" ? "cau-hinh-cu.clinicos.vn" : null,
        status: dnsStatus,
        message: domain.status === "failed" ? "Bản ghi DNS chưa khớp cấu hình." : "Bản ghi DNS đang chờ lan truyền."
      }
    ],
    lastCheckedAt: null,
    retryCount: 0,
    nextRetryAt: null,
    sslStatus,
    sslIssuer: sslStatus === "issued" ? "Chứng chỉ SSL tự động" : null,
    expiresAt: null,
    message: domain.status === "verified" ? "Đã xác minh bản ghi DNS." : "Đang chờ kiểm tra DNS và SSL."
  };
}

function retryDomainRows(rowIds: string[]) {
  rowIds.forEach((rowId) => emit("retryDomainDns", rowId));
}

function lifecycleActionLabel(action: LifecycleAction) {
  if (action === "activate") {
    return "Kích hoạt phòng khám";
  }

  if (action === "restore") {
    return "Khôi phục phòng khám";
  }

  if (action === "archive") {
    return "Lưu trữ phòng khám";
  }

  return "Tạm ngưng phòng khám";
}

function targetStatusForAction(action: LifecycleAction): TenantStatus {
  if (action === "archive") {
    return "Archived";
  }

  if (action === "suspend") {
    return "Suspended";
  }

  return "Active";
}

function openLifecycleModal(action: LifecycleAction) {
  lifecycleAction.value = action;
  lifecycleModalOpen.value = true;
}

function confirmLifecycle(action: LifecycleAction) {
  lifecycleModalOpen.value = false;
  emit("updateStatus", targetStatusForAction(action));
}

function handleDomainAction(status: TenantDomainStatus, key: string) {
  if (status === "failed" || key === "Xem lỗi DNS") {
    activeDomainSurface.value = "dns";
    return;
  }

  if (status === "pending" || key === "Kiểm tra lại") {
    activeDomainSurface.value = "ssl";
  }
}

function handleEscape(event: KeyboardEvent) {
  if (lifecycleModalOpen.value) {
    return;
  }

  if (event.key === "Escape" && props.open) {
    emit("close");
  }
}

watch(
  () => [props.open, props.tenant?.id] as const,
  ([open]) => {
    if (open) {
      activeTab.value = "overview";
      activeDomainSurface.value = null;
    }

    if (typeof window === "undefined") {
      return;
    }

    if (open) {
      window.addEventListener("keydown", handleEscape);
    } else {
      window.removeEventListener("keydown", handleEscape);
    }
  },
  { immediate: true }
);

onBeforeUnmount(() => {
  if (typeof window !== "undefined") {
    window.removeEventListener("keydown", handleEscape);
  }
});
</script>

<template>
  <Teleport to="body">
    <div v-if="open" class="drawer-backdrop" role="dialog" aria-modal="true" @click.self="$emit('close')">
      <aside class="drawer" aria-label="Bảng chi tiết phòng khám">
        <header class="drawer-header">
          <div class="drawer-title">
            <div class="tenant-avatar" aria-hidden="true">
              <HeartPulse :size="22" :stroke-width="2" />
            </div>
            <div>
              <h2>{{ tenant?.displayName ?? "Đang tải phòng khám..." }}</h2>
              <p v-if="tenant">{{ tenant.slug }} · {{ resolvedDomain }}</p>
              <p v-else>Đang đồng bộ hồ sơ phòng khám</p>
            </div>
          </div>
          <button type="button" class="close-button" aria-label="Đóng bảng chi tiết" @click="$emit('close')">
            <X :size="18" :stroke-width="2" aria-hidden="true" />
          </button>
        </header>

        <nav class="drawer-tabs" role="tablist" aria-label="Nhóm thông tin phòng khám">
          <button
            v-for="tab in drawerTabs"
            :key="tab.id"
            type="button"
            role="tab"
            class="drawer-tab"
            :class="{ active: activeTab === tab.id }"
            :aria-selected="activeTab === tab.id"
            @click="activeTab = tab.id"
          >
            <span>{{ tab.label }}</span>
            <span v-if="tab.id === 'domains' && tenant" class="tab-badge">{{ domainCards.length }}</span>
            <span v-if="tab.id === 'modules' && tenant" class="tab-badge">{{ enabledModuleCount }}/{{ allModuleRows.length }}</span>
          </button>
        </nav>

        <div v-if="loading" class="drawer-state">Đang tải hồ sơ phòng khám...</div>

        <template v-else-if="tenant">
          <div class="drawer-status">
            <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
            <StatusPill :label="formatDomainStatus(tenant.domainStatus)" :tone="domainTone(tenant.domainStatus)" />
          </div>

          <!-- TAB 1: TỔNG QUAN -->
          <template v-if="activeTab === 'overview'">
            <AppCard class="summary-card">
              <dl class="detail-grid">
                <div>
                  <dt>Mã định danh</dt>
                  <dd class="mono-value">{{ tenant.slug }}</dd>
                </div>
                <div>
                  <dt>Gói dịch vụ</dt>
                  <dd>
                    <PlanBadge :label="planDisplayLabel" :tone="planTone(tenant.planCode)" />
                  </dd>
                </div>
                <div>
                  <dt>Chuyên khoa</dt>
                  <dd>{{ tenant.specialty || "Chuyên khoa Mắt" }}</dd>
                </div>
                <div v-if="tenant.ownerName">
                  <dt>Chủ sở hữu</dt>
                  <dd>{{ tenant.ownerName }}</dd>
                </div>
                <div>
                  <dt>Tên miền chính</dt>
                  <dd class="mono-value domain-accent">{{ resolvedDomain }}</dd>
                </div>
                <div>
                  <dt>Ngày tạo</dt>
                  <dd class="tabular-value">{{ formatDateVi(tenant.createdAt) }}</dd>
                </div>
                <div v-if="tenant.contactEmail">
                  <dt>Email liên hệ</dt>
                  <dd>{{ tenant.contactEmail }}</dd>
                </div>
                <div v-if="tenant.phoneNumber">
                  <dt>Số điện thoại</dt>
                  <dd class="tabular-value">{{ tenant.phoneNumber }}</dd>
                </div>
                <div v-if="tenant.addressLine" class="detail-wide">
                  <dt>Địa chỉ phòng khám</dt>
                  <dd>{{ tenant.addressLine }}</dd>
                </div>
              </dl>
            </AppCard>

            <div class="overview-shortcuts">
              <button type="button" class="shortcut-tile" @click="activeTab = 'domains'">
                <span>Tên miền đang gắn</span>
                <strong>{{ domainCards.length }} tên miền</strong>
                <small>{{ formatDomainStatus(tenant.domainStatus) }}</small>
              </button>
              <button type="button" class="shortcut-tile" @click="activeTab = 'modules'">
                <span>Tính năng kích hoạt</span>
                <strong>{{ enabledModuleCount }}/{{ allModuleRows.length }} tính năng</strong>
                <small>Xem danh sách chi tiết</small>
              </button>
            </div>
          </template>

          <!-- TAB 2: TÊN MIỀN -->
          <AppCard v-else-if="activeTab === 'domains'" class="domain-section">
            <div class="section-heading">
              <div>
                <h3>Tên miền</h3>
                <p>{{ domainCountLabel }}</p>
              </div>
              <AppButton label="Thêm tên miền" variant="secondary" size="sm" disabled />
            </div>

            <div class="domain-list">
              <DomainStateRow
                v-for="domain in domainCards"
                :key="domain.id"
                :label="domain.domainName"
                :value="formatDomainStatus(domain.status)"
                :helper="domain.helper"
                :tone="domainTone(domain.status)"
                :actions="[{ key: domain.action, label: domain.action, disabled: domain.status === 'verified', tone: domainActionTone(domain.status) }]"
                @action="handleDomainAction(domain.status, $event)"
              />
            </div>

            <div v-if="activeDomainSurface" class="domain-state-preview">
              <button type="button" class="state-close" @click="activeDomainSurface = null">Đóng bảng kiểm tra</button>
              <DomainDnsRetryState
                v-if="activeDomainSurface === 'dns'"
                :rows="dnsRetryRows"
                :state="dnsSurfaceState"
                :state-message="domainOperationMessage"
                hide-header
                @retry="$emit('retryDomainDns', $event)"
                @bulk-retry="retryDomainRows"
              />
              <SslPendingState
                v-else
                :rows="sslPendingRows"
                :state="sslSurfaceState"
                :state-message="domainOperationMessage"
                hide-header
                @reissue="$emit('retryDomainDns', $event)"
              />
            </div>
          </AppCard>

          <!-- TAB 3: TÍNH NĂNG -->
          <AppCard v-else class="module-card">
            <div class="section-heading compact">
              <div>
                <h3>Danh sách tính năng</h3>
                <p>{{ enabledModuleCount }}/{{ allModuleRows.length }} tính năng đang bật theo {{ planDisplayLabel }}</p>
              </div>
            </div>

            <ul class="module-checklist">
              <li
                v-for="item in allModuleRows"
                :key="item.key"
                class="module-checklist-item"
                :class="{ 'module-checklist-item--enabled': item.enabled }"
              >
                <span class="module-check-icon" aria-hidden="true">
                  <CheckCircle2 v-if="item.enabled" :size="18" :stroke-width="2" />
                  <CircleDashed v-else :size="18" :stroke-width="1.8" />
                </span>
                <span class="module-name">{{ item.label }}</span>
                <span class="module-state-pill" :class="{ active: item.enabled }">
                  {{ item.enabled ? "Đang bật" : "Chưa kích hoạt" }}
                </span>
              </li>
            </ul>
          </AppCard>

          <div class="drawer-footer">
            <div class="drawer-actions-primary">
              <RouterLink :to="`/clinics/${tenant.id}`" class="drawer-action-link" @click="$emit('close')">
                <AppButton label="Mở trang chi tiết" variant="secondary" />
              </RouterLink>
              <AppButton
                :label="primaryLifecycleLabel"
                :variant="primaryLifecycleAction === 'suspend' ? 'danger' : 'primary'"
                @click="openLifecycleModal(primaryLifecycleAction)"
              />
            </div>

            <div v-if="tenant.status !== 'Archived'" class="drawer-actions-danger">
              <button type="button" class="archive-outline-btn" @click="openLifecycleModal('archive')">
                <Archive :size="15" :stroke-width="2" aria-hidden="true" />
                <span>Lưu trữ phòng khám</span>
              </button>
            </div>
          </div>
        </template>
      </aside>

      <TenantLifecycleConfirmModal
        v-if="tenant"
        :open="lifecycleModalOpen"
        :action="lifecycleAction"
        :tenant-name="tenant.displayName"
        :tenant-slug="tenant.slug"
        :current-status="tenant.status"
        :target-status="lifecycleTargetStatus"
        @close="lifecycleModalOpen = false"
        @confirm="confirmLifecycle"
      />
    </div>
  </Teleport>
</template>

<style scoped>
.drawer-backdrop {
  position: fixed;
  inset: 0;
  z-index: 80;
  display: flex;
  justify-content: flex-end;
  background: color-mix(in srgb, var(--color-text-primary) 34%, transparent);
}

.drawer {
  width: min(560px, 100vw);
  min-height: 100vh;
  max-height: 100vh;
  display: grid;
  align-content: start;
  gap: var(--space-4);
  overflow-y: auto;
  padding: var(--space-6);
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: var(--shadow-elevation-3);
}

.drawer-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  margin: calc(var(--space-6) * -1) calc(var(--space-6) * -1) 0;
  padding: var(--space-5) var(--space-6);
  background: var(--color-surface-page, #f8fafc);
}

.drawer-title {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  min-width: 0;
}

.drawer-tabs {
  display: flex;
  gap: var(--space-2);
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  margin: 0 calc(var(--space-6) * -1);
  padding: 0 var(--space-6);
  overflow-x: auto;
}

.drawer-tab {
  min-height: 44px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 0;
  border-bottom: 2px solid transparent;
  padding: 0 12px;
  background: transparent;
  color: var(--color-text-secondary, #475569);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: color 150ms ease, border-color 150ms ease;
}

.drawer-tab:hover {
  color: var(--color-brand-primary-strong, #0f766e);
}

.drawer-tab.active {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary-strong, #0f766e);
  font-weight: 700;
}

.tab-badge {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 20px;
  padding: 0 7px;
  border-radius: var(--radius-pill, 999px);
  background: var(--color-surface-muted, #f1f5f9);
  color: var(--color-text-secondary, #475569);
  font-size: 11px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.drawer-tab.active .tab-badge {
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.tenant-avatar {
  width: 46px;
  height: 46px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 12px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.drawer-header p,
.drawer-header h2,
h3,
dl {
  margin: 0;
}

.drawer-header p {
  margin-top: 3px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.drawer-header h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 700;
  line-height: 1.3;
  overflow-wrap: anywhere;
}

.close-button {
  width: 38px;
  height: 38px;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 10px;
  background: #ffffff;
  color: var(--color-text-secondary);
  cursor: pointer;
}

.close-button:hover {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.drawer-status {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
}

.drawer-footer {
  display: grid;
  gap: 12px;
  padding-top: var(--space-2);
}

.drawer-actions-primary {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.drawer-action-link {
  display: block;
  text-decoration: none;
}

.drawer-actions-primary :deep(.app-button) {
  width: 100%;
  min-height: 42px;
}

.drawer-actions-danger {
  padding-top: 12px;
  border-top: 1px solid var(--color-border-subtle, #e2e8f0);
}

.archive-outline-btn {
  width: 100%;
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: 1px solid rgba(220, 38, 38, 0.32);
  border-radius: var(--radius-input, 10px);
  padding: 0 14px;
  background: #ffffff;
  color: var(--color-status-danger, #dc2626);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: background 150ms ease, border-color 150ms ease;
}

.archive-outline-btn:hover {
  background: #fef2f2;
  border-color: var(--color-status-danger, #dc2626);
}

.archive-outline-btn:focus-visible {
  outline: 2px solid var(--color-status-danger, #dc2626);
  outline-offset: 2px;
}

.summary-card,
.domain-section,
.module-card {
  box-shadow: none;
  min-width: 0;
}

.detail-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.detail-wide {
  grid-column: 1 / -1;
}

dt {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

dd {
  margin: 4px 0 0;
  color: var(--color-text-primary);
  overflow-wrap: anywhere;
  font-size: 13px;
  font-weight: 600;
}

.mono-value {
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 12px;
}

.domain-accent {
  color: var(--color-brand-primary-strong, #0f766e);
}

.tabular-value {
  font-variant-numeric: tabular-nums;
}

.overview-shortcuts {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.shortcut-tile {
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 12px;
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-primary);
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 150ms ease, background 150ms ease;
}

.shortcut-tile:hover {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.shortcut-tile span {
  font-size: 11px;
  font-weight: 700;
  color: var(--color-text-muted);
  text-transform: uppercase;
}

.shortcut-tile strong {
  font-size: 16px;
  font-weight: 700;
  color: var(--color-text-primary);
  font-variant-numeric: tabular-nums;
}

.shortcut-tile small {
  font-size: 12px;
  color: var(--color-brand-primary-strong, #0f766e);
  font-weight: 600;
}

.section-heading {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-3);
}

.section-heading.compact {
  margin-bottom: var(--space-3);
}

.section-heading h3 {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 700;
}

.section-heading p {
  margin: 4px 0 0;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.domain-list {
  display: grid;
  gap: var(--space-3);
  margin: var(--space-4) 0 0;
}

.domain-state-preview {
  display: grid;
  gap: var(--space-3);
  margin-top: var(--space-4);
}

.state-close {
  min-height: 34px;
  justify-self: end;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: var(--color-text-secondary);
  cursor: pointer;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
}

.module-checklist {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: var(--space-2);
}

.module-checklist-item {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  padding: 10px 12px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 10px;
  background: var(--color-surface-page, #f8fafc);
}

.module-checklist-item--enabled {
  border-color: rgba(13, 148, 136, 0.28);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.module-check-icon {
  display: inline-grid;
  place-items: center;
  color: var(--color-text-muted);
  flex-shrink: 0;
}

.module-checklist-item--enabled .module-check-icon {
  color: var(--color-brand-primary, #0d9488);
}

.module-name {
  flex: 1 1 auto;
  min-width: 0;
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-secondary);
}

.module-checklist-item--enabled .module-name {
  color: var(--color-text-primary);
  font-weight: 700;
}

.module-state-pill {
  display: inline-flex;
  align-items: center;
  min-height: 24px;
  padding: 0 10px;
  border-radius: var(--radius-pill, 999px);
  background: var(--color-surface-muted, #f1f5f9);
  color: var(--color-text-muted, #64748b);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.module-state-pill.active {
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.drawer-state {
  border: 1px dashed var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: 32px;
  color: var(--color-text-secondary);
  text-align: center;
}

.drawer-actions {
  padding-top: var(--space-2);
}

.drawer-actions a {
  text-decoration: none;
}

@media (max-width: 560px) {
  .drawer {
    padding: var(--space-4);
  }

  .drawer-header {
    margin: calc(var(--space-4) * -1) calc(var(--space-4) * -1) 0;
    padding: var(--space-4);
  }

  .drawer-tabs {
    margin: 0 calc(var(--space-4) * -1);
    padding: 0 var(--space-4);
  }

  .detail-grid,
  .overview-shortcuts {
    grid-template-columns: 1fr;
  }

  .section-heading {
    flex-direction: column;
    align-items: stretch;
  }

  .drawer-actions-primary {
    grid-template-columns: 1fr;
  }

  .drawer-actions-primary :deep(.app-button),
  .archive-outline-btn {
    min-height: 44px;
  }
}
</style>
