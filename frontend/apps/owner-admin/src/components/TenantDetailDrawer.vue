<script setup lang="ts">
// Drawer hiển thị tenant detail khi Owner Admin chọn row trong TenantTable.
// Component overlay-side, đóng được bằng click backdrop hoặc nút X, hỗ trợ Escape.
import type { DomainDnsSslState, TenantDetail, TenantDomain, TenantDomainStatus, TenantStatus } from "@clinic-saas/shared-types";
import { AppButton, AppCard, DomainStateRow, ModuleChips, PlanBadge, StatusPill } from "@clinic-saas/ui";
import { HeartPulse, X } from "lucide-vue-next";
import { computed, onBeforeUnmount, ref, watch } from "vue";
import DomainDnsRetryState, { type DomainDnsRetryRow } from "./DomainDnsRetryState.vue";
import SslPendingState, { type SslPendingRow } from "./SslPendingState.vue";
import TenantLifecycleConfirmModal from "./TenantLifecycleConfirmModal.vue";
import { formatDomainStatus, formatModuleCode, formatTenantStatus } from "../services/labels";

type LifecycleAction = "activate" | "suspend" | "archive" | "restore";
type DomainSurface = "dns" | "ssl" | null;
type DomainOperationState = "ready" | "loading" | "empty" | "error" | "success";

const props = defineProps<{
  /** Hồ sơ tenant đang được xem; có thể undefined trong lúc loading. */
  tenant?: TenantDetail;
  /** Trạng thái mở/đóng drawer; parent giữ để cho phép undo state khi route đổi. */
  open: boolean;
  /** Loading flag cho phần body khi đang fetch detail. */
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

const lifecycleAction = ref<LifecycleAction>("suspend");
const lifecycleModalOpen = ref(false);
const activeDomainSurface = ref<DomainSurface>(null);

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
            domainName: props.tenant.defaultDomainName || `${props.tenant.slug}.clinicos.vn`,
            isPrimary: true,
            status: props.tenant.domainStatus
          }
        ];

  return domains.map((domain) => ({
    ...domain,
    helper: domain.isPrimary ? "Tên miền phụ mặc định" : domain.status === "verified" ? "Tên miền riêng · Đã trỏ CNAME" : domainHint(domain.status),
    action: domainAction(domain.status)
  }));
});

const domainCountLabel = computed(() => {
  const count = domainCards.value.length;
  const primaryCount = domainCards.value.filter((domain) => domain.isPrimary).length;
  const customCount = Math.max(count - primaryCount, 0);

  return `${count} tên miền · ${primaryCount} mặc định + ${customCount} tên miền riêng`;
});

const moduleTotal = 6;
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
        tenantSlug: props.tenant?.slug ?? "unknown-tenant",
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
      tenantSlug: props.tenant?.slug ?? "unknown-tenant",
      orderId: domain.sslIssuer ? `${domain.sslIssuer}-${domain.domainId.slice(0, 8)}` : `ssl-${domain.domainId.slice(0, 8)}`,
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
    return `Đang gửi yêu cầu xác minh lại DNS cho ${props.retryingDomainId}...`;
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
        expectedValue: domain.isPrimary ? "cname.clinicos.local" : `clinicos-tenant-verify=${currentTenant.slug}`,
        actualValue: domain.status === "failed" ? "legacy-gateway.clinicos.local" : null,
        status: dnsStatus,
        message: domain.status === "failed" ? "DNS record mismatch." : "DNS record is waiting for propagation."
      }
    ],
    lastCheckedAt: null,
    retryCount: 0,
    nextRetryAt: null,
    sslStatus,
    sslIssuer: sslStatus === "issued" ? "Mock CA" : null,
    expiresAt: null,
    message: domain.status === "verified" ? "Domain DNS verified." : "Domain is waiting for DNS/SSL checks."
  };
}

function retryDomainRows(rowIds: string[]) {
  rowIds.forEach((rowId) => emit("retryDomainDns", rowId));
}

function moduleChipItems(moduleCodes: TenantDetail["moduleCodes"]) {
  return moduleCodes.map((moduleCode) => ({
    key: moduleCode,
    label: formatModuleCode(moduleCode),
    enabled: true,
    tone: "success" as const
  }));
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

// Đóng drawer bằng phím Escape để tăng accessibility cho keyboard user.
function handleEscape(event: KeyboardEvent) {
  if (lifecycleModalOpen.value) {
    return;
  }

  if (event.key === "Escape" && props.open) {
    emit("close");
  }
}

watch(
  () => props.open,
  (open) => {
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
      <aside class="drawer" aria-label="Drawer chi tiết phòng khám">
        <header class="drawer-header">
          <div class="drawer-title">
            <div class="tenant-avatar" aria-hidden="true">
              <HeartPulse :size="22" :stroke-width="2" />
            </div>
            <div>
              <h2>{{ tenant?.displayName ?? "Đang tải phòng khám..." }}</h2>
              <p v-if="tenant">{{ tenant.slug }} · {{ tenant.defaultDomainName || "chưa có tên miền" }}</p>
              <p v-else>Đang đồng bộ hồ sơ phòng khám</p>
            </div>
          </div>
          <button type="button" class="close-button" aria-label="Đóng bảng chi tiết" @click="$emit('close')">
            <X :size="18" :stroke-width="2" aria-hidden="true" />
          </button>
        </header>

        <nav class="drawer-tabs" aria-label="Nhóm thông tin phòng khám">
          <span>Tổng quan</span>
          <span class="active">Tên miền</span>
          <span>Tính năng</span>
          <span>Thanh toán</span>
          <span>Nhật ký</span>
        </nav>

        <div v-if="loading" class="drawer-state">Đang tải hồ sơ phòng khám...</div>

        <template v-else-if="tenant">
          <div class="drawer-status">
            <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
            <StatusPill :label="formatDomainStatus(tenant.domainStatus)" tone="info" />
          </div>

          <AppCard class="summary-card">
            <dl class="detail-grid">
              <div>
                <dt>Mã định danh</dt>
                <dd>{{ tenant.slug }}</dd>
              </div>
              <div>
                <dt>Gói</dt>
                <dd>
                  <PlanBadge :label="tenant.planDisplayName" :tone="planTone(tenant.planCode)" />
                </dd>
              </div>
              <div>
                <dt>Chuyên khoa</dt>
                <dd>{{ tenant.specialty }}</dd>
              </div>
              <!-- ownerName từ backend hiện chưa có; chỉ render khi adapter đã set giá trị. -->
              <div v-if="tenant.ownerName">
                <dt>Chủ sở hữu</dt>
                <dd>{{ tenant.ownerName }}</dd>
              </div>
              <div>
                <dt>Ngày tạo</dt>
                <dd>{{ new Date(tenant.createdAt).toLocaleDateString("vi-VN") }}</dd>
              </div>
            </dl>
          </AppCard>

          <AppCard class="domain-section">
            <div class="section-heading">
              <div>
                <h3>Tên miền</h3>
                <p>{{ domainCountLabel }}</p>
              </div>
              <AppButton label="Thêm tên miền" variant="primary" disabled />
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
                @retry="$emit('retryDomainDns', $event)"
                @bulk-retry="retryDomainRows"
              />
              <SslPendingState
                v-else
                :rows="sslPendingRows"
                :state="sslSurfaceState"
                :state-message="domainOperationMessage"
                @reissue="$emit('retryDomainDns', $event)"
              />
            </div>
          </AppCard>

          <AppCard class="module-card">
            <div class="section-heading compact">
              <div>
                <h3>Tính năng</h3>
                <p>{{ tenant.moduleCodes.length }} tính năng đang bật</p>
              </div>
            </div>
            <ModuleChips :items="moduleChipItems(tenant.moduleCodes)" :total="moduleTotal" />
          </AppCard>

          <div class="drawer-actions">
            <RouterLink :to="`/clinics/${tenant.id}`">
              <AppButton label="Mở trang chi tiết" variant="secondary" />
            </RouterLink>
            <AppButton
              :label="primaryLifecycleLabel"
              :variant="primaryLifecycleAction === 'suspend' ? 'danger' : 'primary'"
              @click="openLifecycleModal(primaryLifecycleAction)"
            />
            <AppButton
              v-if="tenant.status !== 'Archived'"
              label="Lưu trữ phòng khám"
              variant="danger"
              @click="openLifecycleModal('archive')"
            />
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
  background: color-mix(in srgb, var(--color-text-primary) 32%, transparent);
}

.drawer {
  width: min(560px, 100vw);
  min-height: 100vh;
  display: grid;
  align-content: start;
  gap: var(--space-4);
  overflow-y: auto;
  padding: var(--space-6);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-3);
}

.drawer-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  border-bottom: 1px solid var(--color-border-subtle);
  margin: calc(var(--space-6) * -1) calc(var(--space-6) * -1) 0;
  padding: var(--space-6);
  background: var(--color-surface-page);
}

.drawer-title {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  min-width: 0;
}

.drawer-tabs {
  display: flex;
  gap: var(--space-6);
  border-bottom: 1px solid var(--color-border-subtle);
  margin: 0 calc(var(--space-6) * -1);
  padding: 0 var(--space-6);
  overflow-x: auto;
}

.drawer-tabs span {
  min-height: 44px;
  display: inline-flex;
  align-items: center;
  border-bottom: 2px solid transparent;
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 700;
  white-space: nowrap;
}

.drawer-tabs span.active {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary);
}

.tenant-avatar {
  width: 48px;
  height: 48px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 14px;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-weight: 900;
}

.drawer-header p,
.drawer-header h2,
h3,
dl {
  margin: 0;
}

.drawer-header p {
  margin-top: var(--space-1);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 600;
  overflow-wrap: anywhere;
}

.drawer-header h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  line-height: 1.25;
  overflow-wrap: anywhere;
}

.close-button {
  width: 36px;
  height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  cursor: pointer;
  font-weight: 800;
}

.drawer-status,
.module-list,
.drawer-actions {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2);
}

.summary-card {
  box-shadow: none;
}

.detail-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

dt {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
}

dd {
  margin: var(--space-1) 0 0;
  color: var(--color-text-primary);
  overflow-wrap: anywhere;
  font-weight: 700;
}

.domain-section,
.module-card {
  box-shadow: none;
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
  font-size: 18px;
}

.section-heading p {
  margin: var(--space-1) 0 0;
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
  min-height: 32px;
  justify-self: end;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  cursor: pointer;
  font: inherit;
  font-size: 12px;
  font-weight: 800;
}

.state-close:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 28%, transparent);
  outline-offset: 2px;
}

.drawer-state {
  border: 1px dashed var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: 32px;
  color: var(--color-text-secondary);
  text-align: center;
}

.drawer-actions a {
  text-decoration: none;
}

@media (max-width: 560px) {
  .drawer {
    padding: var(--space-5);
  }

  .drawer-header {
    margin: calc(var(--space-5) * -1) calc(var(--space-5) * -1) 0;
    padding: var(--space-5);
  }

  .drawer-tabs {
    margin: 0 calc(var(--space-5) * -1);
    padding: 0 var(--space-5);
  }

  .detail-grid,
  .section-heading,
  .drawer-actions {
    grid-template-columns: 1fr;
    flex-direction: column;
  }
}
</style>
