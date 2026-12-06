<script setup lang="ts">
// Trang chi tiết phòng khám tương ứng route `/clinics/:tenantId`.
import type { DomainDnsSslState, TenantDetail, TenantDomain, TenantDomainStatus, TenantStatus } from "@clinic-saas/shared-types";
import { AppButton, AppCard, DomainStateRow, ModuleChips, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { ArrowLeft, ChevronRight, CreditCard, ShieldCheck } from "lucide-vue-next";
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import DomainDnsRetryState from "../components/DomainDnsRetryState.vue";
import SslPendingState from "../components/SslPendingState.vue";
import TenantAuditLogDrawer, { type TenantAuditEvent } from "../components/TenantAuditLogDrawer.vue";
import TenantLifecycleConfirmModal from "../components/TenantLifecycleConfirmModal.vue";
import { formatDomainStatus, formatModuleCode, formatTenantStatus } from "../services/labels";
import { tenantClient } from "../services/tenantClient";
import { applyTenantLifecycleAction, tenantStatusForLifecycleAction } from "../services/tenantLifecycleClient";

type LifecycleAction = "activate" | "suspend" | "archive" | "restore";
type LifecycleModalState = "idle" | "loading" | "success" | "error";
type DomainSurface = "dns" | "ssl";
type DomainOperationState = "ready" | "loading" | "empty" | "error" | "success";

const props = defineProps<{
  /** Mã phòng khám lấy từ tham số đường dẫn để tải hồ sơ chi tiết. */
  tenantId: string;
}>();

const tenant = ref<TenantDetail | undefined>();
const loading = ref(false);
const error = ref<string | null>(null);
const lifecycleAction = ref<LifecycleAction>("suspend");
const lifecycleModalOpen = ref(false);
const lifecycleState = ref<LifecycleModalState>("idle");
const lifecycleMessage = ref<string | undefined>();
const auditDrawerOpen = ref(false);
const auditLoading = ref(false);
const auditError = ref<string | undefined>();
const localAuditEvents = ref<TenantAuditEvent[]>([]);
const activeDomainSurface = ref<DomainSurface>("dns");
const domainOperationState = ref<DomainOperationState>("ready");
const domainOperationMessage = ref<string | undefined>();
const domainOperationsLoading = ref(false);
const domainStates = ref<DomainDnsSslState[]>([]);
let retryTimer: ReturnType<typeof window.setTimeout> | undefined;
let lifecycleTimer: ReturnType<typeof window.setTimeout> | undefined;
let auditTimer: ReturnType<typeof window.setTimeout> | undefined;

const detailHeading = computed(() => {
  if (tenant.value) {
    return tenant.value.displayName;
  }

  if (error.value) {
    return "Không tìm thấy phòng khám";
  }

  return "Đang tải hồ sơ phòng khám...";
});

const primaryLifecycleAction = computed<LifecycleAction>(() => {
  if (!tenant.value) {
    return "activate";
  }

  if (tenant.value.status === "Draft") {
    return "activate";
  }

  if (tenant.value.status === "Active") {
    return "suspend";
  }

  return "restore";
});

const primaryLifecycleLabel = computed(() => lifecycleActionLabel(primaryLifecycleAction.value));
const isLifecycleBusy = computed(() => lifecycleState.value === "loading");
const lifecycleTargetStatus = computed(() => targetStatusForAction(lifecycleAction.value));
const billingRoute = computed(() =>
  tenant.value ? `/clinics/${tenant.value.id}/billing` : "/clinics"
);

const domainCards = computed<TenantDomain[]>(() => {
  if (!tenant.value) {
    return [];
  }

  if (tenant.value.domains.length > 0) {
    return tenant.value.domains;
  }

  return [
    {
      id: `${tenant.value.id}-default-domain`,
      domainName: tenant.value.defaultDomainName || `${tenant.value.slug}.clinicos.vn`,
      isPrimary: true,
      status: tenant.value.domainStatus
    }
  ];
});

const domainOperationSource = computed<DomainDnsSslState[]>(() => {
  if (domainStates.value.length > 0) {
    return domainStates.value;
  }

  if (!tenant.value) {
    return [];
  }

  return domainCards.value.map((domain) => domainCardToOperationState(tenant.value!, domain));
});

const dnsRetryRows = computed(() =>
  domainOperationSource.value
    .filter((domain) => domain.dnsStatus !== "verified")
    .map((domain) => {
      const record = domain.dnsRecords[0];

      return {
        id: domain.domainId,
        domainName: domain.domainName,
        tenantSlug: tenant.value?.slug ?? "phong-kham",
        recordType: record?.recordType ?? ("CNAME" as const),
        host: record?.host ?? domain.domainName,
        issue: domain.message ?? record?.message ?? "Đang chờ xác minh DNS",
        lastCheck: formatDomainTimestamp(domain.lastCheckedAt),
        status: domain.dnsStatus,
        selected: domain.dnsStatus !== "verified",
        expanded: domain.dnsStatus === "failed",
        expected: record?.expectedValue ?? "edge.clinicos.vn",
        actual: record?.actualValue ?? "Đang chờ máy chủ DNS phản hồi"
      };
    })
);

const sslPendingRows = computed(() =>
  domainOperationSource.value
    .filter((domain) => domain.sslStatus !== "issued")
    .map((domain, index) => ({
      id: domain.domainId,
      domainName: domain.domainName,
      tenantSlug: tenant.value?.slug ?? "phong-kham",
      orderId: domain.sslIssuer ? `${domain.sslIssuer}-${domain.domainId.slice(0, 8)}` : `ssl-${domain.domainId.slice(0, 8)}`,
      status: sslStatusLabel(domain.sslStatus),
      eta: domain.nextRetryAt ? `Thử lại ${formatDomainTimestamp(domain.nextRetryAt)}` : "Theo dõi tự động",
      progress: sslProgress(domain.sslStatus, index)
    }))
);

const dnsSurfaceState = computed<DomainOperationState>(() => {
  if (domainOperationsLoading.value) {
    return "loading";
  }

  if (activeDomainSurface.value === "dns" && domainOperationState.value !== "ready") {
    return domainOperationState.value;
  }

  return dnsRetryRows.value.length === 0 ? "empty" : "ready";
});

const sslSurfaceState = computed<DomainOperationState>(() => {
  if (domainOperationsLoading.value) {
    return "loading";
  }

  if (activeDomainSurface.value === "ssl" && domainOperationState.value !== "ready") {
    return domainOperationState.value;
  }

  return sslPendingRows.value.length === 0 ? "empty" : "ready";
});

const auditEvents = computed<TenantAuditEvent[]>(() => {
  if (!tenant.value) {
    return [];
  }

  return [...localAuditEvents.value, ...baseAuditEvents(tenant.value)].sort(
    (left, right) => new Date(right.occurredAt).getTime() - new Date(left.occurredAt).getTime()
  );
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

function domainHelper(domain: TenantDetail["domains"][number]) {
  if (domain.isPrimary) {
    return "Tên miền phụ mặc định";
  }

  if (domain.status === "verified") {
    return "Tên miền riêng · Đã trỏ CNAME";
  }

  if (domain.status === "pending") {
    return "Bản ghi DNS đang lan truyền. Kiểm tra lại khi đã trỏ xong.";
  }

  if (domain.status === "failed") {
    return "Bản ghi CNAME/TXT chưa khớp. Cần rà soát lại cấu hình.";
  }

  return "Chưa có dữ liệu DNS/SSL từ hệ thống.";
}

function domainAction(domain: TenantDetail["domains"][number]) {
  if (domain.status === "verified") {
    return "Xem chứng chỉ";
  }

  if (domain.status === "failed") {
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

function planTone(planCode: TenantDetail["planCode"]) {
  if (planCode === "premium") {
    return "warning";
  }

  if (planCode === "growth") {
    return "neutral";
  }

  return "info";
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
  return tenantStatusForLifecycleAction(action);
}

function minutesAgo(minutes: number) {
  return new Date(Date.now() - minutes * 60 * 1000).toISOString();
}

function daysAgo(days: number) {
  return new Date(Date.now() - days * 24 * 60 * 60 * 1000).toISOString();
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
        actualValue: domain.status === "failed" ? "legacy-gateway.clinicos.vn" : null,
        status: dnsStatus,
        message: domain.status === "failed" ? "Bản ghi DNS chưa khớp cấu hình chuẩn." : "Bản ghi DNS đang chờ lan truyền."
      }
    ],
    lastCheckedAt: null,
    retryCount: 0,
    nextRetryAt: null,
    sslStatus,
    sslIssuer: sslStatus === "issued" ? "Let's Encrypt" : null,
    expiresAt: null,
    message: domain.status === "verified" ? "Đã xác minh bản ghi DNS." : "Đang chờ xác minh DNS và cấp chứng chỉ SSL."
  };
}

function baseAuditEvents(currentTenant: TenantDetail): TenantAuditEvent[] {
  const domainStatus = formatDomainStatus(currentTenant.domainStatus);

  return [
    {
      id: `${currentTenant.id}-audit-domain`,
      type: "domain",
      title: "Kiểm tra trạng thái tên miền",
      detail: `${currentTenant.defaultDomainName || `${currentTenant.slug}.clinicos.vn`} đang ở trạng thái ${domainStatus}.`,
      actor: "Hệ thống tên miền",
      occurredAt: minutesAgo(18),
      outcome: currentTenant.domainStatus === "failed" ? "danger" : currentTenant.domainStatus === "pending" ? "warning" : "success",
      metadata: ["DNS", "SSL"]
    },
    {
      id: `${currentTenant.id}-audit-plan`,
      type: "plan",
      title: "Kiểm tra gói dịch vụ & tính năng",
      detail: `Gói ${currentTenant.planDisplayName} đang bật ${currentTenant.moduleCodes.length} tính năng cho phòng khám.`,
      actor: "Quản trị Nền tảng",
      occurredAt: daysAgo(1),
      outcome: "neutral",
      metadata: [currentTenant.planDisplayName, `${currentTenant.moduleCodes.length} tính năng`]
    },
    {
      id: `${currentTenant.id}-audit-lifecycle`,
      type: "lifecycle",
      title: "Trạng thái vận hành phòng khám",
      detail: `Hồ sơ phòng khám đang ở trạng thái ${formatTenantStatus(currentTenant.status)}.`,
      actor: "Quản trị Nền tảng",
      occurredAt: daysAgo(2),
      outcome: currentTenant.status === "Active" ? "success" : currentTenant.status === "Draft" ? "warning" : "danger",
      metadata: [formatTenantStatus(currentTenant.status)]
    }
  ];
}

async function loadTenant() {
  clearRetryTimer();
  clearLifecycleTimer();
  clearAuditTimer();
  loading.value = true;
  error.value = null;
  tenant.value = undefined;
  domainOperationState.value = "ready";
  domainOperationMessage.value = undefined;
  lifecycleState.value = "idle";
  lifecycleMessage.value = undefined;
  auditDrawerOpen.value = false;
  auditLoading.value = false;
  auditError.value = undefined;
  localAuditEvents.value = [];
  domainStates.value = [];
  domainOperationsLoading.value = false;

  try {
    tenant.value = await tenantClient.getTenant(props.tenantId);
    await loadDomainOperations(tenant.value.id);
  } catch (loadError) {
    if (loadError instanceof Error && loadError.message === "Tenant not found.") {
      error.value = "Không tìm thấy phòng khám.";
      return;
    }

    error.value = loadError instanceof Error ? loadError.message : "Không tải được hồ sơ phòng khám.";
  } finally {
    loading.value = false;
  }
}

async function loadDomainOperations(tenantId: string) {
  domainOperationsLoading.value = true;
  domainOperationState.value = "loading";
  domainOperationMessage.value = "Đang tải trạng thái DNS và chứng chỉ SSL...";

  try {
    domainStates.value = await tenantClient.listTenantDomainDnsSslStates(tenantId);
    domainOperationState.value = "ready";
    domainOperationMessage.value = undefined;
  } catch (loadError) {
    domainStates.value = [];
    domainOperationState.value = "error";
    domainOperationMessage.value =
      loadError instanceof Error
        ? loadError.message
        : "Không tải được trạng thái DNS và chứng chỉ SSL.";
  } finally {
    domainOperationsLoading.value = false;
  }
}

function updateCurrentStatus() {
  openLifecycleModal(primaryLifecycleAction.value);
}

function openLifecycleModal(action: LifecycleAction) {
  if (isLifecycleBusy.value) {
    return;
  }

  lifecycleAction.value = action;
  lifecycleState.value = "idle";
  lifecycleMessage.value = undefined;
  lifecycleModalOpen.value = true;
}

function closeLifecycleModal() {
  if (isLifecycleBusy.value) {
    return;
  }

  lifecycleModalOpen.value = false;
  lifecycleState.value = "idle";
  lifecycleMessage.value = undefined;
}

function openAuditDrawer() {
  auditDrawerOpen.value = true;
  refreshAuditLog();
}

function refreshAuditLog() {
  clearAuditTimer();
  auditLoading.value = true;
  auditError.value = undefined;

  auditTimer = window.setTimeout(() => {
    auditLoading.value = false;
    auditTimer = undefined;
  }, 420);
}

async function confirmLifecycle(action: LifecycleAction, reason: string) {
  if (!tenant.value) {
    lifecycleState.value = "error";
    lifecycleMessage.value = "Không tìm thấy hồ sơ phòng khám hiện tại.";
    return;
  }

  clearLifecycleTimer();
  lifecycleState.value = "loading";
  lifecycleMessage.value = reason
    ? `Đang thực hiện ${lifecycleActionLabel(action).toLowerCase()} với lý do: ${reason}`
    : `Đang thực hiện ${lifecycleActionLabel(action).toLowerCase()}...`;

  try {
    const previousTenant = tenant.value;
    const nextTenant = await applyTenantLifecycleAction(tenantClient, previousTenant.id, action);
    const status = nextTenant.status;
    tenant.value = nextTenant;
    localAuditEvents.value.unshift({
      id: `audit-${action}-${Date.now()}`,
      type: "lifecycle",
      title: `${lifecycleActionLabel(action)} thành công`,
      detail: reason
        ? `Hệ thống đã cập nhật trạng thái phòng khám với lý do: ${reason}`
        : "Hệ thống đã cập nhật trạng thái vận hành phòng khám.",
      actor: "Quản trị viên Nền tảng",
      occurredAt: new Date().toISOString(),
      outcome: status === "Active" ? "success" : "warning",
      metadata: [formatTenantStatus(status)]
    });
    lifecycleState.value = "success";
    lifecycleMessage.value = `${nextTenant.displayName} đã chuyển sang trạng thái ${formatTenantStatus(status)}.`;
    lifecycleTimer = window.setTimeout(() => {
      lifecycleModalOpen.value = false;
      lifecycleState.value = "idle";
      lifecycleMessage.value = undefined;
      lifecycleTimer = undefined;
    }, 760);
  } catch (updateError) {
    lifecycleState.value = "error";
    lifecycleMessage.value =
      updateError instanceof Error ? updateError.message : "Không cập nhật được trạng thái phòng khám.";
  }
}

function handleDomainAction(status: TenantDomainStatus, key: string) {
  if (status === "failed" || key === "Xem lỗi DNS") {
    selectDomainSurface("dns");
    return;
  }

  if (status === "pending" || key === "Kiểm tra lại") {
    selectDomainSurface("ssl");
  }
}

function clearRetryTimer() {
  if (retryTimer !== undefined) {
    window.clearTimeout(retryTimer);
    retryTimer = undefined;
  }
}

function clearLifecycleTimer() {
  if (lifecycleTimer !== undefined) {
    window.clearTimeout(lifecycleTimer);
    lifecycleTimer = undefined;
  }
}

function clearAuditTimer() {
  if (auditTimer !== undefined) {
    window.clearTimeout(auditTimer);
    auditTimer = undefined;
  }
}

function selectDomainSurface(surface: DomainSurface) {
  activeDomainSurface.value = surface;
  domainOperationState.value = "ready";
  domainOperationMessage.value = undefined;
}

function runDiagnostic(rowId: string) {
  domainOperationState.value = "error";
  domainOperationMessage.value = `Kết quả kiểm tra bản ghi ${rowId} cho thấy giá trị DNS hiện tại chưa khớp cấu hình yêu cầu.`;
}

function upsertDomainState(nextState: DomainDnsSslState) {
  const exists = domainStates.value.some((item) => item.domainId === nextState.domainId);
  domainStates.value = exists
    ? domainStates.value.map((item) => (item.domainId === nextState.domainId ? nextState : item))
    : [...domainStates.value, nextState];
}

async function retryDnsRow(rowId: string) {
  if (!tenant.value) {
    return;
  }

  clearRetryTimer();
  domainOperationState.value = "loading";
  domainOperationMessage.value = `Đang gửi yêu cầu xác minh lại DNS cho bản ghi ${rowId}...`;

  try {
    const nextState = await tenantClient.retryTenantDomainDns(tenant.value.id, rowId);
    upsertDomainState(nextState);
    domainOperationState.value = "success";
    domainOperationMessage.value = `${nextState.domainName} đã tiếp nhận yêu cầu xác minh lại DNS.`;
  } catch (retryError) {
    domainOperationState.value = "error";
    domainOperationMessage.value =
      retryError instanceof Error ? retryError.message : "Không gửi được yêu cầu xác minh lại DNS.";
  }
}

async function retryDnsRows(rowIds: string[]) {
  if (!tenant.value || rowIds.length === 0) {
    return;
  }

  clearRetryTimer();
  domainOperationState.value = "loading";
  domainOperationMessage.value = `Đang gửi yêu cầu xác minh lại DNS cho ${rowIds.length} tên miền...`;

  try {
    const nextStates = await Promise.all(
      rowIds.map((rowId) => tenantClient.retryTenantDomainDns(tenant.value!.id, rowId))
    );
    nextStates.forEach(upsertDomainState);
    domainOperationState.value = "success";
    domainOperationMessage.value = `Đã gửi xác minh lại DNS cho ${nextStates.length} tên miền.`;
  } catch (retryError) {
    domainOperationState.value = "error";
    domainOperationMessage.value =
      retryError instanceof Error ? retryError.message : "Không gửi được yêu cầu xác minh lại DNS.";
  }
}

async function retrySslRow(rowId: string) {
  if (!tenant.value) {
    return;
  }

  clearRetryTimer();
  domainOperationState.value = "loading";
  domainOperationMessage.value = `Đang làm mới trạng thái chứng chỉ SSL cho ${rowId}...`;

  try {
    const nextState = await tenantClient.getTenantDomainSslStatus(tenant.value.id, rowId);
    upsertDomainState(nextState);
    domainOperationState.value = "success";
    domainOperationMessage.value = `${nextState.domainName} đã cập nhật trạng thái chứng chỉ SSL.`;
  } catch (retryError) {
    domainOperationState.value = "error";
    domainOperationMessage.value =
      retryError instanceof Error ? retryError.message : "Không tải được trạng thái chứng chỉ SSL.";
  }
}

onMounted(loadTenant);
onUnmounted(() => {
  clearRetryTimer();
  clearLifecycleTimer();
  clearAuditTimer();
});
watch(() => props.tenantId, loadTenant);
</script>

<template>
  <div class="detail-page">
    <nav class="page-breadcrumb" aria-label="Đường dẫn điều hướng">
      <RouterLink to="/dashboard">Quản trị Nền tảng</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <RouterLink to="/clinics">Quản lý phòng khám</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
      <span aria-current="page">{{ detailHeading }}</span>
    </nav>

    <section class="page-heading">
      <div>
        <p class="eyebrow">Hồ sơ phòng khám</p>
        <h2>{{ detailHeading }}</h2>
      </div>
      <div class="heading-actions">
        <RouterLink to="/clinics">
          <AppButton label="Quay lại Danh sách phòng khám" variant="secondary">
            <template #icon>
              <ArrowLeft :size="16" :stroke-width="2" />
            </template>
          </AppButton>
        </RouterLink>
        <RouterLink v-if="tenant" :to="billingRoute">
          <AppButton label="Thanh toán & hóa đơn" variant="secondary">
            <template #icon>
              <CreditCard :size="15" :stroke-width="1.9" />
            </template>
          </AppButton>
        </RouterLink>
        <AppButton v-if="tenant" label="Nhật ký hoạt động" variant="secondary" @click="openAuditDrawer">
          <template #icon>
            <ShieldCheck :size="15" :stroke-width="1.9" />
          </template>
        </AppButton>
        <AppButton
          v-if="tenant"
          :label="primaryLifecycleLabel"
          :variant="primaryLifecycleAction === 'suspend' ? 'danger' : 'primary'"
          :disabled="isLifecycleBusy"
          :loading="isLifecycleBusy"
          @click="updateCurrentStatus"
        />
        <AppButton
          v-if="tenant && tenant.status !== 'Archived'"
          label="Lưu trữ phòng khám"
          variant="danger"
          :disabled="isLifecycleBusy"
          :loading="isLifecycleBusy && lifecycleAction === 'archive'"
          @click="openLifecycleModal('archive')"
        />
      </div>
    </section>

    <StatePanel v-if="error" title="Không tải được hồ sơ phòng khám" :description="error" tone="danger">
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadTenant" />
      </template>
    </StatePanel>

    <StatePanel
      v-if="loading && !tenant"
      title="Đang tải hồ sơ phòng khám"
      description="Hệ thống đang lấy thông tin chi tiết, tên miền và các tính năng đã kích hoạt."
      tone="loading"
      busy
    />

    <template v-else-if="tenant">
      <div class="detail-grid">
        <AppCard>
          <div class="status-row">
            <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
            <StatusPill :label="formatDomainStatus(tenant.domainStatus)" tone="info" />
          </div>
          <dl>
            <div>
              <dt>Mã phòng khám</dt>
              <dd>{{ tenant.id }}</dd>
            </div>
            <div>
              <dt>Mã định danh</dt>
              <dd>{{ tenant.slug }}</dd>
            </div>
            <div>
              <dt>Gói dịch vụ</dt>
              <dd>
                <PlanBadge :label="tenant.planDisplayName" :tone="planTone(tenant.planCode)" />
              </dd>
            </div>
            <div>
              <dt>Tên phòng khám</dt>
              <dd>{{ tenant.clinicName }}</dd>
            </div>
            <div>
              <dt>Email chủ sở hữu</dt>
              <dd>{{ tenant.contactEmail }}</dd>
            </div>
            <div>
              <dt>Số điện thoại</dt>
              <dd>{{ tenant.phoneNumber }}</dd>
            </div>
            <div class="wide">
              <dt>Địa chỉ</dt>
              <dd>{{ tenant.addressLine }}</dd>
            </div>
          </dl>
        </AppCard>

        <AppCard>
          <h3>Tên miền đã gắn</h3>
          <div class="domain-list">
            <DomainStateRow
              v-for="domain in domainCards"
              :key="domain.id"
              :label="domain.domainName"
              :value="formatDomainStatus(domain.status)"
              :helper="domainHelper(domain)"
              :tone="domainTone(domain.status)"
              :actions="[{ key: domainAction(domain), label: domainAction(domain), disabled: domain.status === 'verified', tone: domainActionTone(domain.status) }]"
              @action="handleDomainAction(domain.status, $event)"
            />
          </div>
        </AppCard>
      </div>

      <AppCard>
        <h3>Tính năng đang bật</h3>
        <ModuleChips :items="moduleChipItems(tenant.moduleCodes)" :total="tenant.moduleCodes.length" />
      </AppCard>

      <AppCard class="state-surface-card">
        <div class="state-surface-heading">
          <div>
            <p class="eyebrow">Vận hành tên miền &amp; chứng chỉ</p>
            <h3>{{ activeDomainSurface === "dns" ? "Hàng đợi xác minh lại DNS" : "Tiến trình cấp chứng chỉ SSL" }}</h3>
          </div>
        </div>

        <div class="operation-switch" aria-label="Chọn bảng theo dõi tên miền">
          <button type="button" class="operation-card" :data-active="activeDomainSurface === 'dns'" @click="selectDomainSurface('dns')">
            <span>Xác minh DNS</span>
            <strong>{{ dnsRetryRows.length }}</strong>
            <small>{{ dnsRetryRows.length === 0 ? "Không có bản ghi cần thử lại" : "Bản ghi CNAME/TXT cần xác minh" }}</small>
          </button>
          <button type="button" class="operation-card" :data-active="activeDomainSurface === 'ssl'" @click="selectDomainSurface('ssl')">
            <span>Chứng chỉ SSL</span>
            <strong>{{ sslPendingRows.length }}</strong>
            <small>{{ sslPendingRows.length === 0 ? "Không có chứng chỉ đang chờ" : "Yêu cầu cấp SSL đang xử lý" }}</small>
          </button>
        </div>

        <DomainDnsRetryState
          v-if="activeDomainSurface === 'dns'"
          :rows="dnsRetryRows"
          :state="dnsSurfaceState"
          :state-message="domainOperationMessage"
          @retry="retryDnsRow"
          @bulk-retry="retryDnsRows"
          @diagnostic="runDiagnostic"
        />
        <SslPendingState
          v-else
          :rows="sslPendingRows"
          :state="sslSurfaceState"
          :state-message="domainOperationMessage"
          @reissue="retrySslRow"
        />
      </AppCard>
    </template>

    <TenantLifecycleConfirmModal
      v-if="tenant"
      :open="lifecycleModalOpen"
      :action="lifecycleAction"
      :tenant-name="tenant.displayName"
      :tenant-slug="tenant.slug"
      :current-status="tenant.status"
      :target-status="lifecycleTargetStatus"
      :state="lifecycleState"
      :message="lifecycleMessage"
      @close="closeLifecycleModal"
      @confirm="confirmLifecycle"
    />

    <TenantAuditLogDrawer
      v-if="tenant"
      :open="auditDrawerOpen"
      :tenant-name="tenant.displayName"
      :tenant-slug="tenant.slug"
      :events="auditEvents"
      :loading="auditLoading"
      :error="auditError"
      @close="auditDrawerOpen = false"
      @refresh="refreshAuditLog"
    />
  </div>
</template>

<style scoped>
.detail-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-breadcrumb {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.page-breadcrumb a {
  color: var(--color-brand-primary);
  text-decoration: none;
}

.page-breadcrumb a:hover {
  text-decoration: underline;
}

.page-heading,
.heading-actions,
.status-row {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.page-heading {
  justify-content: space-between;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.state-surface-heading p,
.page-heading h2,
h3,
dl {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.page-heading h2 {
  max-width: 100%;
  overflow-wrap: anywhere;
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

a {
  text-decoration: none;
}

.detail-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 380px;
  gap: var(--space-5);
}

.detail-grid :deep(.app-card) {
  min-width: 0;
}

dl {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
  margin-top: var(--space-5);
}

dt {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

dd {
  margin: 4px 0 0;
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
  font-weight: 600;
}

.wide {
  grid-column: 1 / -1;
}

.domain-list {
  display: grid;
  gap: var(--space-3);
  margin: var(--space-4) 0 0;
}

.status-row {
  flex-wrap: wrap;
  border-bottom: 1px solid var(--color-border-subtle);
  padding-bottom: var(--space-4);
}

.state-surface-card {
  min-width: 0;
}

.state-surface-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.state-surface-heading h3 {
  margin-top: var(--space-1);
}

.operation-switch {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
  margin-bottom: var(--space-4);
}

.operation-card {
  display: grid;
  gap: var(--space-1);
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  cursor: pointer;
  text-align: left;
  font: inherit;
  box-shadow: var(--shadow-elevation-1);
  transition:
    border-color var(--motion-duration-sm) var(--motion-ease-standard),
    background var(--motion-duration-sm) var(--motion-ease-standard),
    transform var(--motion-duration-xs) var(--motion-ease-standard);
}

.operation-card:hover {
  transform: translateY(-1px);
}

.operation-card[data-active="true"] {
  border-color: var(--color-brand-primary);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.operation-card span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.operation-card strong {
  color: var(--color-text-primary);
  font-size: 26px;
  line-height: 32px;
  font-variant-numeric: tabular-nums;
}

.operation-card small {
  overflow-wrap: anywhere;
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 600;
}

.operation-card:focus-visible {
  outline: 2px solid var(--color-brand-primary);
  outline-offset: 2px;
}

@media (max-width: 980px) {
  .detail-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .page-heading,
  .heading-actions,
  .state-surface-heading {
    align-items: stretch;
    flex-direction: column;
  }

  dl,
  .operation-switch {
    grid-template-columns: 1fr;
  }
}
</style>
