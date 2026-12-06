<script setup lang="ts">
// Trang quản trị Tên miền & SSL bám Figma V3 125:2 (DNS Retry) và 125:122 (SSL Pending).
// Nối trực tiếp API thật từ tenantClient: listTenants -> listTenantDomainDnsSslStates, retryTenantDomainDns, getTenantDomainSslStatus.
import type {
  DomainDnsSslState,
  DomainDnsStatus,
  DomainSslStatus,
  TenantSummary
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import DomainDnsRetryState, { type DomainDnsRetryRow } from "../components/DomainDnsRetryState.vue";
import SslPendingState, { type SslPendingRow } from "../components/SslPendingState.vue";
import { tenantClient } from "../services/tenantClient";

type DomainTypeFilter = "all" | "subdomain" | "custom";
type DomainStatusFilter = "all" | DomainDnsStatus;
type DomainDataSource = "api" | "partial" | "mock";
type SurfaceState = "ready" | "loading" | "empty" | "error" | "success";

type DomainInventoryItem = {
  rowKey: string;
  domainId: string;
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  domainName: string;
  domainType: "subdomain" | "custom";
  dnsStatus: DomainDnsStatus;
  sslStatus: DomainSslStatus;
  sslIssuer: string | null;
  expiresAt: string | null;
  cnameHost: string;
  cnameTarget: string;
  txtHost: string;
  txtValue: string;
  lastCheckedAt: string | null;
  nextRetryAt: string | null;
  message: string | null;
  dnsRecords: DomainDnsSslState["dnsRecords"];
};

const MAX_TENANTS_FETCH = 50;

// Dữ liệu mẫu offline CHỈ dùng khi listTenants() thất bại hoàn toàn hoặc tenantClient ở chế độ mock.
// Tuyệt đối không trộn dữ liệu này vào kết quả trả về từ API thật.
const fallbackInventory: DomainInventoryItem[] = [
  {
    rowKey: "tenant-medicare-demo::dom-medicare",
    domainId: "dom-medicare",
    tenantId: "tenant-medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    tenantSlug: "medicare-demo",
    domainName: "medicare-demo.clinicos.vn",
    domainType: "subdomain",
    dnsStatus: "verified",
    sslStatus: "issued",
    sslIssuer: "Let's Encrypt",
    expiresAt: null,
    cnameHost: "medicare-demo.clinicos.vn",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.medicare-demo.clinicos.vn",
    txtValue: "clinicos-verify=medicare-demo",
    lastCheckedAt: null,
    nextRetryAt: null,
    message: "Dữ liệu mẫu offline",
    dnsRecords: [
      {
        recordType: "CNAME",
        host: "medicare-demo.clinicos.vn",
        expectedValue: "edge.clinicos.vn",
        actualValue: "edge.clinicos.vn",
        status: "verified",
        message: "CNAME hợp lệ (dữ liệu mẫu)"
      }
    ]
  },
  {
    rowKey: "tenant-saigon-q1::dom-phongkham-q1",
    domainId: "dom-phongkham-q1",
    tenantId: "tenant-saigon-q1",
    tenantName: "Phòng khám Sài Gòn Quận 1",
    tenantSlug: "clinic-saigon-q1",
    domainName: "phongkham-q1.net",
    domainType: "custom",
    dnsStatus: "failed",
    sslStatus: "failed",
    sslIssuer: null,
    expiresAt: null,
    cnameHost: "www.phongkham-q1.net",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.phongkham-q1.net",
    txtValue: "clinicos-tenant-verify=clinic-saigon-q1",
    lastCheckedAt: null,
    nextRetryAt: null,
    message: "Bản ghi TXT chưa khớp (dữ liệu mẫu offline)",
    dnsRecords: [
      {
        recordType: "TXT",
        host: "_clinicos.phongkham-q1.net",
        expectedValue: "clinicos-tenant-verify=clinic-saigon-q1",
        actualValue: "clinicos-tenant-verify=OLD",
        status: "failed",
        message: "TXT mismatch (dữ liệu mẫu)"
      }
    ]
  },
  {
    rowKey: "tenant-tamduc-derm::dom-tamduc-derm",
    domainId: "dom-tamduc-derm",
    tenantId: "tenant-tamduc-derm",
    tenantName: "Phòng khám Da liễu Tâm Đức",
    tenantSlug: "tamduc-derm",
    domainName: "tamduc-derm.com.vn",
    domainType: "custom",
    dnsStatus: "pending",
    sslStatus: "pending",
    sslIssuer: null,
    expiresAt: null,
    cnameHost: "www.tamduc-derm.com.vn",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.tamduc-derm.com.vn",
    txtValue: "clinicos-tenant-verify=tamduc-derm",
    lastCheckedAt: null,
    nextRetryAt: null,
    message: "Đang chờ lan truyền DNS (dữ liệu mẫu offline)",
    dnsRecords: [
      {
        recordType: "CNAME",
        host: "www.tamduc-derm.com.vn",
        expectedValue: "edge.clinicos.vn",
        actualValue: null,
        status: "pending",
        message: "Đang chờ resolver (dữ liệu mẫu)"
      }
    ]
  }
];

const inventory = ref<DomainInventoryItem[]>([]);
const loading = ref(false);
const dataSource = ref<DomainDataSource>("api");
const failedTenantCount = ref(0);
const loadWarning = ref<string | null>(null);
const searchQuery = ref("");
const typeFilter = ref<DomainTypeFilter>("all");
const statusFilter = ref<DomainStatusFilter>("all");
const selectedRowKey = ref<string | null>(null);

// Trạng thái thao tác thực tế cho 2 surface Figma V3 125:2 & 125:122.
const dnsActionState = ref<SurfaceState>("ready");
const dnsActionMessage = ref<string | undefined>(undefined);
const sslActionState = ref<SurfaceState>("ready");
const sslActionMessage = ref<string | undefined>(undefined);
const expandedDnsRowKeys = ref<Set<string>>(new Set());

function isTenantClientConfiguredMock(): boolean {
  const mode = import.meta.env.VITE_TENANT_API_MODE;
  if (mode === "mock") {
    return true;
  }
  return !import.meta.env.VITE_API_BASE_URL && mode !== "real";
}

function formatDomainTimestamp(value: string | null): string {
  if (!value) {
    return "Chưa có lượt kiểm tra";
  }

  const timestamp = new Date(value).getTime();
  if (Number.isNaN(timestamp)) {
    return "—";
  }

  const minutes = Math.max(0, Math.round((Date.now() - timestamp) / 60000));
  if (minutes < 1) {
    return "Vừa xong";
  }
  if (minutes < 60) {
    return `${minutes} phút trước`;
  }
  if (minutes < 1440) {
    return `${Math.round(minutes / 60)} giờ trước`;
  }
  return `${Math.round(minutes / 1440)} ngày trước`;
}

function mapDomainStateToItem(tenant: TenantSummary, state: DomainDnsSslState): DomainInventoryItem {
  const isSubdomain = state.domainName.endsWith(".clinicos.vn");
  const cnameRecord = state.dnsRecords.find((record) => record.recordType === "CNAME");
  const txtRecord = state.dnsRecords.find((record) => record.recordType === "TXT");

  return {
    rowKey: `${tenant.id}::${state.domainId}`,
    domainId: state.domainId,
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    domainName: state.domainName,
    domainType: isSubdomain ? "subdomain" : "custom",
    dnsStatus: state.dnsStatus,
    sslStatus: state.sslStatus,
    sslIssuer: state.sslIssuer,
    expiresAt: state.expiresAt,
    cnameHost: cnameRecord?.host ?? (isSubdomain ? state.domainName : `www.${state.domainName}`),
    cnameTarget: cnameRecord?.expectedValue ?? "edge.clinicos.vn",
    txtHost: txtRecord?.host ?? `_clinicos.${state.domainName}`,
    txtValue: txtRecord?.expectedValue ?? `clinicos-tenant-verify=${tenant.slug}`,
    lastCheckedAt: state.lastCheckedAt,
    nextRetryAt: state.nextRetryAt,
    message: state.message,
    dnsRecords: state.dnsRecords
  };
}

const filteredDomains = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return inventory.value.filter((item) => {
    if (typeFilter.value !== "all" && item.domainType !== typeFilter.value) {
      return false;
    }
    if (statusFilter.value !== "all" && item.dnsStatus !== statusFilter.value) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return [item.domainName, item.tenantName, item.tenantSlug].some((field) =>
      field.toLowerCase().includes(keyword)
    );
  });
});

const selectedDomain = computed(
  () => inventory.value.find((item) => item.rowKey === selectedRowKey.value) ?? filteredDomains.value[0] ?? null
);

const totalCount = computed(() => inventory.value.length);
const verifiedCount = computed(() => inventory.value.filter((item) => item.dnsStatus === "verified").length);
const pendingCount = computed(() =>
  inventory.value.filter((item) => item.dnsStatus === "pending" || item.dnsStatus === "propagating").length
);
const failedCount = computed(() => inventory.value.filter((item) => item.dnsStatus === "failed").length);

const dnsRetryRows = computed<DomainDnsRetryRow[]>(() =>
  inventory.value
    .filter((item) => item.dnsStatus !== "verified")
    .map((item) => {
      const record = item.dnsRecords[0];
      return {
        id: item.rowKey,
        domainName: item.domainName,
        tenantSlug: item.tenantSlug,
        recordType: record?.recordType ?? (item.domainType === "custom" ? "TXT" : "CNAME"),
        host: record?.host ?? (item.domainType === "custom" ? item.txtHost : item.cnameHost),
        issue: item.message ?? record?.message ?? dnsStatusLabel(item.dnsStatus),
        lastCheck: formatDomainTimestamp(item.lastCheckedAt),
        status: item.dnsStatus,
        selected: item.dnsStatus === "failed",
        expanded: expandedDnsRowKeys.value.has(item.rowKey) || item.dnsStatus === "failed",
        expected: record?.expectedValue ?? (item.domainType === "custom" ? item.txtValue : item.cnameTarget),
        actual: record?.actualValue ?? "Chưa có bản ghi từ resolver"
      };
    })
);

// Ánh xạ tiến trình SSL trung thực theo đúng sslStatus từ backend (không bịa orderId/ETA/progress theo index).
function sslProgressFromStatus(status: DomainSslStatus): number {
  if (status === "issued") return 100;
  if (status === "pending") return 50;
  if (status === "none") return 10;
  return 0;
}

const sslPendingRows = computed<SslPendingRow[]>(() =>
  inventory.value
    .filter((item) => item.sslStatus !== "issued")
    .map((item) => ({
      id: item.rowKey,
      domainName: item.domainName,
      tenantSlug: item.tenantSlug,
      orderId: item.sslIssuer
        ? `${item.sslIssuer}-${item.domainId.slice(0, 8)}`
        : `ssl-${item.domainId.slice(0, 8)}`,
      status: sslLabel(item.sslStatus),
      eta: item.nextRetryAt ? `Retry ${formatDomainTimestamp(item.nextRetryAt)}` : "—",
      progress: sslProgressFromStatus(item.sslStatus)
    }))
);

// Tránh để DomainDnsRetryState/SslPendingState tự rơi về fallback nội bộ khi API thật trả về 0 dòng lỗi/pending.
const effectiveDnsSurfaceState = computed<SurfaceState>(() => {
  if (loading.value) {
    return "loading";
  }
  if (dnsActionState.value !== "ready") {
    return dnsActionState.value;
  }
  return dnsRetryRows.value.length === 0 ? "empty" : "ready";
});

const effectiveSslSurfaceState = computed<SurfaceState>(() => {
  if (loading.value) {
    return "loading";
  }
  if (sslActionState.value !== "ready") {
    return sslActionState.value;
  }
  return sslPendingRows.value.length === 0 ? "empty" : "ready";
});

const dataSourceLabel = computed(() => {
  if (dataSource.value === "partial") {
    return `Cảnh báo: ${failedTenantCount.value} phòng khám chưa tải được tên miền`;
  }
  if (dataSource.value === "mock") {
    return "Chế độ dữ liệu mẫu";
  }
  return "Đang đồng bộ";
});

const dataSourceTone = computed(() => {
  if (dataSource.value === "api") {
    return "success" as const;
  }
  return "warning" as const;
});

function dnsStatusLabel(status: DomainDnsStatus): string {
  switch (status) {
    case "verified":
      return "Đã xác minh";
    case "propagating":
      return "Đang lan truyền DNS";
    case "failed":
      return "Xác minh thất bại";
    default:
      return "Đang chờ xác minh";
  }
}

function dnsTone(status: DomainDnsStatus) {
  if (status === "verified") return "success";
  if (status === "failed") return "danger";
  return "warning";
}

function sslLabel(status: DomainSslStatus): string {
  if (status === "issued") return "SSL hoạt động";
  if (status === "failed") return "SSL lỗi cấp";
  if (status === "none") return "Chưa tạo chứng chỉ";
  return "SSL đang chờ cấp";
}

function sslTone(status: DomainSslStatus) {
  if (status === "issued") return "success";
  if (status === "failed") return "danger";
  if (status === "none") return "neutral";
  return "warning";
}

function upsertInventoryFromState(tenantId: string, nextState: DomainDnsSslState) {
  const existing = inventory.value.find(
    (item) => item.tenantId === tenantId && item.domainId === nextState.domainId
  );
  if (!existing) {
    return;
  }

  const fakeTenantSummary: TenantSummary = {
    id: existing.tenantId,
    slug: existing.tenantSlug,
    displayName: existing.tenantName,
    clinicName: existing.tenantName,
    status: "Active",
    planCode: "growth",
    planDisplayName: "Growth",
    specialty: "",
    defaultDomainName: existing.domainName,
    domainStatus: nextState.dnsStatus === "propagating" ? "pending" : nextState.dnsStatus,
    moduleCodes: [],
    createdAt: "",
    contactEmail: ""
  };
  const updated = mapDomainStateToItem(fakeTenantSummary, nextState);
  inventory.value = inventory.value.map((item) => (item.rowKey === existing.rowKey ? updated : item));
}

async function handleDnsRetry(rowKey: string) {
  const target = inventory.value.find((item) => item.rowKey === rowKey);
  if (!target) {
    return;
  }

  dnsActionState.value = "loading";
  dnsActionMessage.value = `Đang gửi yêu cầu xác minh lại DNS cho ${target.domainName}...`;

  try {
    const nextState = await tenantClient.retryTenantDomainDns(target.tenantId, target.domainId);
    upsertInventoryFromState(target.tenantId, nextState);
    dnsActionState.value = "success";
    dnsActionMessage.value = `${nextState.domainName} đã cập nhật trạng thái DNS: ${dnsStatusLabel(nextState.dnsStatus)}.`;
  } catch (retryError) {
    dnsActionState.value = "error";
    dnsActionMessage.value =
      retryError instanceof Error ? retryError.message : `Không thể gửi DNS retry cho ${target.domainName}.`;
  }
}

async function handleDnsBulkRetry(rowKeys: string[]) {
  const targets = rowKeys
    .map((key) => inventory.value.find((item) => item.rowKey === key))
    .filter((item): item is DomainInventoryItem => item !== undefined);

  if (targets.length === 0) {
    return;
  }

  dnsActionState.value = "loading";
  dnsActionMessage.value = `Đang gửi DNS retry cho ${targets.length} tên miền...`;

  const results = await Promise.allSettled(
    targets.map(async (target) => {
      const nextState = await tenantClient.retryTenantDomainDns(target.tenantId, target.domainId);
      return { tenantId: target.tenantId, nextState };
    })
  );

  let succeeded = 0;
  let failed = 0;
  let firstError = "";

  for (const result of results) {
    if (result.status === "fulfilled") {
      upsertInventoryFromState(result.value.tenantId, result.value.nextState);
      succeeded += 1;
    } else {
      failed += 1;
      if (!firstError) {
        firstError = result.reason instanceof Error ? result.reason.message : "Lỗi gửi DNS retry.";
      }
    }
  }

  if (failed > 0) {
    dnsActionState.value = "error";
    dnsActionMessage.value = `Retry xong ${succeeded}/${targets.length} tên miền (${failed} thất bại: ${firstError}).`;
    return;
  }

  dnsActionState.value = "success";
  dnsActionMessage.value = `Đã cập nhật trạng thái DNS cho toàn bộ ${succeeded} tên miền được chọn.`;
}

function handleDnsDiagnostic(rowKey: string) {
  const next = new Set(expandedDnsRowKeys.value);
  if (next.has(rowKey)) {
    next.delete(rowKey);
  } else {
    next.add(rowKey);
  }
  expandedDnsRowKeys.value = next;
}

async function handleSslReissue(rowKey: string) {
  const target = inventory.value.find((item) => item.rowKey === rowKey);
  if (!target) {
    return;
  }

  sslActionState.value = "loading";
  sslActionMessage.value = `Đang kiểm tra và làm mới trạng thái SSL cho ${target.domainName}...`;

  try {
    const nextState = await tenantClient.getTenantDomainSslStatus(target.tenantId, target.domainId);
    upsertInventoryFromState(target.tenantId, nextState);
    sslActionState.value = "success";
    sslActionMessage.value = `${nextState.domainName} đã cập nhật trạng thái SSL: ${sslLabel(nextState.sslStatus)}.`;
  } catch (sslError) {
    sslActionState.value = "error";
    sslActionMessage.value =
      sslError instanceof Error ? sslError.message : `Không thể làm mới trạng thái SSL cho ${target.domainName}.`;
  }
}

function resetFilters() {
  searchQuery.value = "";
  typeFilter.value = "all";
  statusFilter.value = "all";
}

async function loadDomains() {
  loading.value = true;
  loadWarning.value = null;
  failedTenantCount.value = 0;
  dnsActionState.value = "ready";
  dnsActionMessage.value = undefined;
  sslActionState.value = "ready";
  sslActionMessage.value = undefined;

  const mockConfigured = isTenantClientConfiguredMock();

  try {
    const tenants = (await tenantClient.listTenants()).slice(0, MAX_TENANTS_FETCH);

    if (tenants.length === 0) {
      inventory.value = [];
      dataSource.value = mockConfigured ? "mock" : "api";
      selectedRowKey.value = null;
      return;
    }

    const settled = await Promise.allSettled(
      tenants.map(async (tenant) => {
        const states = await tenantClient.listTenantDomainDnsSslStates(tenant.id);
        return states.map((state) => mapDomainStateToItem(tenant, state));
      })
    );

    const collected: DomainInventoryItem[] = [];
    let failedCountLocal = 0;

    for (const result of settled) {
      if (result.status === "fulfilled") {
        collected.push(...result.value);
      } else {
        failedCountLocal += 1;
      }
    }

    failedTenantCount.value = failedCountLocal;

    if (failedCountLocal === tenants.length) {
      inventory.value = [];
      dataSource.value = "partial";
      loadWarning.value = `Không thể tải trạng thái DNS/SSL cho toàn bộ ${failedCountLocal} phòng khám. Vui lòng kiểm tra Domain/Tenant API.`;
      dnsActionState.value = "error";
      dnsActionMessage.value = loadWarning.value;
      sslActionState.value = "error";
      sslActionMessage.value = loadWarning.value;
    } else {
      inventory.value = collected;
      if (failedCountLocal > 0) {
        dataSource.value = "partial";
        loadWarning.value = `Đã tải tên miền của ${tenants.length - failedCountLocal}/${tenants.length} phòng khám (${failedCountLocal} phòng khám lỗi khi truy vấn DNS/SSL).`;
      } else {
        dataSource.value = mockConfigured ? "mock" : "api";
      }
    }
  } catch (loadError) {
    // Chỉ dùng fallbackInventory khi listTenants() thất bại hoàn toàn.
    inventory.value = fallbackInventory;
    dataSource.value = "mock";
    loadWarning.value =
      loadError instanceof Error
        ? `Không kết nối được Tenant API (${loadError.message}). Đang hiển thị dữ liệu mẫu offline.`
        : "Không kết nối được Tenant API. Đang hiển thị dữ liệu mẫu offline.";
  } finally {
    if (!selectedRowKey.value || !inventory.value.some((item) => item.rowKey === selectedRowKey.value)) {
      selectedRowKey.value = inventory.value[0]?.rowKey ?? null;
    }
    loading.value = false;
  }
}

onMounted(() => {
  void loadDomains();
});
</script>

<template>
  <div class="domains-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng · Tên miền &amp; Bảo mật</p>
        <h2>Quản lý Tên miền &amp; Chứng chỉ SSL</h2>
        <p class="heading-copy">
          Giám sát bản ghi CNAME/TXT, hàng đợi xác minh DNS và tiến trình cấp chứng chỉ SSL tự động cho toàn bộ phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton label="Làm mới DNS" variant="secondary" :loading="loading" @click="loadDomains" />
      </div>
    </section>

    <StatePanel
      v-if="loadWarning"
      title="Lưu ý nguồn dữ liệu DNS/SSL"
      :description="loadWarning"
      tone="warning"
    >
      <template #action>
        <AppButton label="Tải lại" variant="secondary" @click="loadDomains" />
      </template>
    </StatePanel>

    <section class="kpi-grid" aria-label="Tổng hợp trạng thái tên miền và SSL">
      <KPITile label="Tổng tên miền" :value="totalCount" meta="Tên miền phụ và tên miền riêng" tone="info" />
      <KPITile label="DNS hợp lệ" :value="verifiedCount" meta="Bản ghi DNS đã xác minh" tone="success" />
      <KPITile label="Đang chờ xác minh" :value="pendingCount" meta="Đang chờ cập nhật DNS" tone="warning" />
      <KPITile label="Lỗi cần kiểm tra" :value="failedCount" meta="Cần kiểm tra CNAME / TXT" tone="danger" />
    </section>

    <AppCard>
      <div class="filter-bar">
        <input
          v-model="searchQuery"
          type="search"
          class="filter-input"
          placeholder="Tìm theo tên miền, tên phòng khám hoặc slug..."
          aria-label="Tìm tên miền"
        />

        <select v-model="typeFilter" class="filter-select" aria-label="Lọc loại tên miền">
          <option value="all">Tất cả loại tên miền</option>
          <option value="subdomain">Tên miền phụ (*.clinicos.vn)</option>
          <option value="custom">Tên miền riêng</option>
        </select>

        <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái DNS">
          <option value="all">Tất cả trạng thái DNS</option>
          <option value="verified">Đã xác minh</option>
          <option value="pending">Đang chờ xác minh</option>
          <option value="propagating">Đang lan truyền DNS</option>
          <option value="failed">Xác minh thất bại</option>
        </select>

        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <StatePanel
        v-if="loading && inventory.length === 0"
        title="Đang tải danh sách tên miền"
        description="Hệ thống đang truy vấn trạng thái DNS/SSL từ Tenant API."
        tone="loading"
        busy
      />

      <EmptyState
        v-else-if="filteredDomains.length === 0"
        label="Không tìm thấy tên miền phù hợp."
        helper="Chưa có tên miền nào khớp điều kiện lọc hoặc phòng khám chưa đăng ký domain."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else class="domain-table" role="table" aria-label="Danh sách tên miền phòng khám">
        <div class="domain-row domain-row--head" role="row">
          <span>Tên miền & Phòng khám</span>
          <span>Loại</span>
          <span>Bản ghi chuẩn (CNAME / TXT)</span>
          <span>DNS / SSL</span>
          <span>Thao tác</span>
        </div>

        <article
          v-for="item in filteredDomains"
          :key="item.rowKey"
          class="domain-row"
          :class="{ 'domain-row--selected': selectedDomain?.rowKey === item.rowKey }"
          role="row"
          @click="selectedRowKey = item.rowKey"
        >
          <div class="cell-main">
            <strong>{{ item.domainName }}</strong>
            <small>{{ item.tenantName }} ({{ item.tenantSlug }})</small>
          </div>

          <div>
            <StatusPill
              :label="item.domainType === 'custom' ? 'Tên miền riêng' : 'Tên miền phụ'"
              :tone="item.domainType === 'custom' ? 'info' : 'neutral'"
            />
          </div>

          <div class="record-preview">
            <code>CNAME {{ item.cnameHost }} → {{ item.cnameTarget }}</code>
            <code>TXT {{ item.txtHost }} = {{ item.txtValue }}</code>
          </div>

          <div class="status-stack">
            <StatusPill :label="dnsStatusLabel(item.dnsStatus)" :tone="dnsTone(item.dnsStatus)" />
            <StatusPill :label="sslLabel(item.sslStatus)" :tone="sslTone(item.sslStatus)" />
          </div>

          <div class="row-actions" @click.stop>
            <RouterLink :to="`/clinics/${item.tenantId}`">
              <AppButton label="Chi tiết phòng khám" variant="secondary" />
            </RouterLink>
          </div>
        </article>
      </div>
    </AppCard>

    <AppCard v-if="selectedDomain" class="dns-guide-card">
      <div class="guide-header">
        <div>
          <p class="eyebrow">Hướng dẫn cấu hình bản ghi chuẩn</p>
          <h3>{{ selectedDomain.domainName }}</h3>
        </div>
        <RouterLink :to="`/clinics/${selectedDomain.tenantId}`">
          <AppButton label="Mở hồ sơ phòng khám →" variant="ghost" />
        </RouterLink>
      </div>

      <div class="record-cards">
        <div class="record-box">
          <span>Bản ghi 1 · CNAME định tuyến</span>
          <strong>Tên máy chủ (Host): {{ selectedDomain.cnameHost }}</strong>
          <code>Đích trỏ: {{ selectedDomain.cnameTarget }} · TTL: 300s</code>
        </div>
        <div class="record-box">
          <span>Bản ghi 2 · TXT xác minh chủ sở hữu</span>
          <strong>Tên máy chủ (Host): {{ selectedDomain.txtHost }}</strong>
          <code>Giá trị: {{ selectedDomain.txtValue }}</code>
        </div>
      </div>
    </AppCard>

    <div class="v3-surfaces-grid">
      <AppCard>
        <DomainDnsRetryState
          :rows="dnsRetryRows"
          :state="effectiveDnsSurfaceState"
          :state-message="dnsActionMessage"
          @retry="handleDnsRetry"
          @bulk-retry="handleDnsBulkRetry"
          @diagnostic="handleDnsDiagnostic"
        />
      </AppCard>

      <AppCard>
        <SslPendingState
          :rows="sslPendingRows"
          :state="effectiveSslSurfaceState"
          :state-message="sslActionMessage"
          @reissue="handleSslReissue"
        />
      </AppCard>
    </div>
  </div>
</template>

<style scoped>
.domains-page {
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
    linear-gradient(135deg, color-mix(in srgb, var(--color-brand-primary) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading h2,
.page-heading p,
.guide-header h3,
.guide-header p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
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
  gap: var(--space-3);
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
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.domain-table {
  display: grid;
  gap: var(--space-2);
}

.domain-row {
  display: grid;
  grid-template-columns: minmax(190px, 1.1fr) 128px minmax(240px, 1.4fr) 150px auto;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-elevated);
  cursor: pointer;
  transition: border-color var(--motion-duration-xs) var(--motion-ease-standard);
}

.domain-row:hover {
  border-color: color-mix(in srgb, var(--color-brand-primary) 36%, var(--color-border-subtle));
}

.domain-row--selected {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.domain-row--head {
  border: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
  cursor: default;
}

.cell-main strong,
.cell-main small {
  display: block;
}

.cell-main strong {
  color: var(--color-text-primary);
  font-size: 13px;
  overflow-wrap: anywhere;
}

.cell-main small {
  margin-top: 2px;
  color: var(--color-text-secondary);
  font-size: 11px;
}

.record-preview {
  display: grid;
  gap: 4px;
  min-width: 0;
}

.record-preview code,
.record-box code {
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-secondary);
  background: var(--color-surface-muted);
  padding: 3px 8px;
  border-radius: 6px;
  overflow-wrap: anywhere;
}

.status-stack {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.guide-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
  margin-bottom: var(--space-4);
}

.guide-header h3 {
  margin-top: var(--space-1);
  font-size: 18px;
  color: var(--color-text-primary);
}

.record-cards {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-3);
}

.record-box {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
}

.record-box span {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
}

.record-box strong {
  color: var(--color-text-primary);
  font-size: 13px;
}

.v3-surfaces-grid {
  display: grid;
  gap: var(--space-4);
}

a {
  text-decoration: none;
}

@media (max-width: 1120px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .filter-bar {
    grid-template-columns: 1fr 1fr;
  }

  .domain-row--head {
    display: none;
  }

  .domain-row {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .filter-bar,
  .record-cards {
    grid-template-columns: 1fr;
  }
}
</style>
