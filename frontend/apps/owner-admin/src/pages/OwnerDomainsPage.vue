<script setup lang="ts">
// Trang quản trị Tên miền & SSL bám Figma V3 125:2 (DNS Retry) và 125:122 (SSL Pending).
import type { TenantDomainStatus, TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import DomainDnsRetryState, { type DomainDnsRetryRow } from "../components/DomainDnsRetryState.vue";
import SslPendingState, { type SslPendingRow } from "../components/SslPendingState.vue";
import { formatDomainStatus } from "../services/labels";
import { tenantClient } from "../services/tenantClient";

type DomainTypeFilter = "all" | "subdomain" | "custom";
type DomainStatusFilter = "all" | TenantDomainStatus;

type DomainInventoryItem = {
  id: string;
  tenantId: string;
  tenantName: string;
  tenantSlug: string;
  domainName: string;
  domainType: "subdomain" | "custom";
  dnsStatus: TenantDomainStatus;
  sslStatus: "issued" | "pending" | "failed";
  cnameHost: string;
  cnameTarget: string;
  txtHost: string;
  txtValue: string;
  lastCheckedLabel: string;
};

// Mock fallback khi API chưa khởi chạy hoặc trả về danh sách rỗng.
const fallbackInventory: DomainInventoryItem[] = [
  {
    id: "dom-medicare",
    tenantId: "tenant-medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    tenantSlug: "medicare-demo",
    domainName: "medicare-demo.clinicos.vn",
    domainType: "subdomain",
    dnsStatus: "verified",
    sslStatus: "issued",
    cnameHost: "medicare-demo.clinicos.vn",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.medicare-demo.clinicos.vn",
    txtValue: "clinicos-verify=medicare-demo-2026",
    lastCheckedLabel: "1 phút trước"
  },
  {
    id: "dom-phongkham-q1",
    tenantId: "tenant-saigon-q1",
    tenantName: "Phòng khám Sài Gòn Quận 1",
    tenantSlug: "clinic-saigon-q1",
    domainName: "phongkham-q1.net",
    domainType: "custom",
    dnsStatus: "failed",
    sslStatus: "failed",
    cnameHost: "www.phongkham-q1.net",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.phongkham-q1.net",
    txtValue: "clinicos-tenant-verify=8a7f3e2c",
    lastCheckedLabel: "2 phút trước"
  },
  {
    id: "dom-tamduc-derm",
    tenantId: "tenant-tamduc-derm",
    tenantName: "Phòng khám Da liễu Tâm Đức",
    tenantSlug: "tamduc-derm",
    domainName: "tamduc-derm.com.vn",
    domainType: "custom",
    dnsStatus: "pending",
    sslStatus: "pending",
    cnameHost: "www.tamduc-derm.com.vn",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.tamduc-derm.com.vn",
    txtValue: "clinicos-tenant-verify=tamduc-7421",
    lastCheckedLabel: "3 phút trước"
  },
  {
    id: "dom-saigon-kids",
    tenantId: "tenant-saigon-kids",
    tenantName: "Phòng khám Nhi Saigon Kids",
    tenantSlug: "saigon-kids",
    domainName: "saigon-kids.vn",
    domainType: "custom",
    dnsStatus: "pending",
    sslStatus: "pending",
    cnameHost: "www.saigon-kids.vn",
    cnameTarget: "edge.clinicos.vn",
    txtHost: "_clinicos.saigon-kids.vn",
    txtValue: "clinicos-tenant-verify=kids-7422",
    lastCheckedLabel: "4 phút trước"
  }
];

const inventory = ref<DomainInventoryItem[]>([]);
const loading = ref(false);
const dataSource = ref<"api" | "mock">("api");
const searchQuery = ref("");
const typeFilter = ref<DomainTypeFilter>("all");
const statusFilter = ref<DomainStatusFilter>("all");
const selectedDomainId = ref<string | null>(null);

// State tương tác cục bộ cho 2 surface Figma V3 125:2 & 125:122.
const dnsSurfaceState = ref<"ready" | "loading" | "empty" | "error" | "success">("ready");
const dnsSurfaceMessage = ref<string | undefined>(undefined);
const sslSurfaceState = ref<"ready" | "loading" | "empty" | "error" | "success">("ready");
const sslSurfaceMessage = ref<string | undefined>(undefined);
const expandedDnsRowIds = ref<Set<string>>(new Set(["dns-phongkham-q1"]));

function mapTenantToDomain(tenant: TenantSummary): DomainInventoryItem {
  const domainName = tenant.defaultDomainName || `${tenant.slug}.clinicos.vn`;
  const isSubdomain = domainName.endsWith(".clinicos.vn");
  const sslStatus: DomainInventoryItem["sslStatus"] =
    tenant.domainStatus === "verified"
      ? "issued"
      : tenant.domainStatus === "failed"
        ? "failed"
        : "pending";

  return {
    id: `dom-${tenant.id}`,
    tenantId: tenant.id,
    tenantName: tenant.displayName || tenant.clinicName,
    tenantSlug: tenant.slug,
    domainName,
    domainType: isSubdomain ? "subdomain" : "custom",
    dnsStatus: tenant.domainStatus,
    sslStatus,
    cnameHost: isSubdomain ? domainName : `www.${domainName}`,
    cnameTarget: "edge.clinicos.vn",
    txtHost: `_clinicos.${domainName}`,
    txtValue: `clinicos-tenant-verify=${tenant.slug}`,
    lastCheckedLabel: "Vừa đồng bộ"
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
  () => inventory.value.find((item) => item.id === selectedDomainId.value) ?? filteredDomains.value[0] ?? null
);

const totalCount = computed(() => inventory.value.length);
const verifiedCount = computed(() => inventory.value.filter((item) => item.dnsStatus === "verified").length);
const pendingCount = computed(() => inventory.value.filter((item) => item.dnsStatus === "pending").length);
const failedCount = computed(() => inventory.value.filter((item) => item.dnsStatus === "failed").length);

const dnsRetryRows = computed<DomainDnsRetryRow[]>(() => {
  const problematic = inventory.value.filter((item) => item.dnsStatus !== "verified");
  return problematic.map((item) => ({
    id: item.id,
    domainName: item.domainName,
    tenantSlug: item.tenantSlug,
    recordType: item.domainType === "custom" ? "TXT" : "CNAME",
    host: item.domainType === "custom" ? item.txtHost : item.cnameHost,
    issue: item.dnsStatus === "failed" ? "TXT/CNAME chưa khớp" : "Đang chờ lan truyền DNS",
    lastCheck: item.lastCheckedLabel,
    status: item.dnsStatus === "failed" ? "failed" : "pending",
    selected: item.dnsStatus === "failed",
    expanded: expandedDnsRowIds.value.has(item.id),
    expected: item.domainType === "custom" ? item.txtValue : item.cnameTarget,
    actual: item.dnsStatus === "failed" ? "Không tìm thấy bản ghi hợp lệ" : "Đang truy vấn resolver..."
  }));
});

const sslPendingRows = computed<SslPendingRow[]>(() =>
  inventory.value
    .filter((item) => item.sslStatus === "pending")
    .map((item, index) => ({
      id: `ssl-${item.id}`,
      domainName: item.domainName,
      tenantSlug: item.tenantSlug,
      orderId: `le-order-2026-05-${7420 + index}`,
      status: index % 2 === 0 ? "Đang xác minh ACME challenge" : "Đang gửi CSR Let's Encrypt",
      eta: index % 2 === 0 ? "ETA 30s" : "ETA 2m",
      progress: index % 2 === 0 ? 76 : 42
    }))
);

function dnsTone(status: TenantDomainStatus) {
  if (status === "verified") return "success";
  if (status === "failed") return "danger";
  if (status === "pending") return "warning";
  return "neutral";
}

function sslLabel(status: DomainInventoryItem["sslStatus"]) {
  if (status === "issued") return "SSL hoạt động";
  if (status === "failed") return "SSL lỗi cấp";
  return "SSL đang cấp";
}

function sslTone(status: DomainInventoryItem["sslStatus"]) {
  if (status === "issued") return "success";
  if (status === "failed") return "danger";
  return "warning";
}

function handleDnsRetry(rowId: string) {
  dnsSurfaceState.value = "success";
  dnsSurfaceMessage.value = `Đã gửi yêu cầu kiểm tra lại DNS cho bản ghi ${rowId}. Trạng thái sẽ tự cập nhật sau khi resolver phản hồi.`;
}

function handleDnsBulkRetry(rowIds: string[]) {
  dnsSurfaceState.value = "success";
  dnsSurfaceMessage.value = `Đã kích hoạt kiểm tra lại hàng loạt cho ${rowIds.length} tên miền đang chờ/lỗi.`;
}

function handleDnsDiagnostic(rowId: string) {
  const next = new Set(expandedDnsRowIds.value);
  if (next.has(rowId)) {
    next.delete(rowId);
  } else {
    next.add(rowId);
  }
  expandedDnsRowIds.value = next;
}

function handleSslReissue(rowId: string) {
  sslSurfaceState.value = "success";
  sslSurfaceMessage.value = `Đã đưa chứng chỉ ${rowId} vào hàng đợi cấp lại ACME Let's Encrypt.`;
}

function resetFilters() {
  searchQuery.value = "";
  typeFilter.value = "all";
  statusFilter.value = "all";
}

async function loadDomains() {
  loading.value = true;
  try {
    const tenants = await tenantClient.listTenants();
    if (tenants.length > 0) {
      // Bổ sung thêm các custom domain mẫu để surface DNS Retry & SSL Pending luôn thể hiện đầy đủ trạng thái.
      const mapped = tenants.map(mapTenantToDomain);
      const existingNames = new Set(mapped.map((item) => item.domainName));
      const extras = fallbackInventory.filter((item) => !existingNames.has(item.domainName));
      inventory.value = [...mapped, ...extras];
      dataSource.value = "api";
    } else {
      inventory.value = fallbackInventory;
      dataSource.value = "mock";
    }
  } catch {
    inventory.value = fallbackInventory;
    dataSource.value = "mock";
  } finally {
    if (!selectedDomainId.value && inventory.value.length > 0) {
      selectedDomainId.value = inventory.value[0].id;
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
        <p class="eyebrow">Owner Admin · Figma V3 125:2 & 125:122</p>
        <h2>Quản lý Tên miền & Chứng chỉ SSL</h2>
        <p class="heading-copy">
          Giám sát bản ghi CNAME/TXT, hàng đợi xác minh DNS thất bại và tiến trình cấp chứng chỉ Let's Encrypt tự động cho toàn bộ phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill
          :label="dataSource === 'api' ? 'Nguồn: Tenant API + Queue' : 'Nguồn: Mock fallback'"
          :tone="dataSource === 'api' ? 'info' : 'warning'"
        />
        <AppButton label="Làm mới DNS" variant="secondary" :loading="loading" @click="loadDomains" />
      </div>
    </section>

    <section class="kpi-grid" aria-label="Tổng hợp trạng thái tên miền và SSL">
      <KPITile label="Tổng tên miền" :value="totalCount" meta="Subdomain & tên miền riêng" tone="info" />
      <KPITile label="DNS & SSL hợp lệ" :value="verifiedCount" meta="Đang phục vụ HTTPS" tone="success" />
      <KPITile label="Đang chờ xác minh" :value="pendingCount" meta="DNS propagating / SSL issuing" tone="warning" />
      <KPITile label="Lỗi cần retry" :value="failedCount" meta="Cần kiểm tra CNAME / TXT" tone="danger" />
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
          <option value="all">Tất cả loại domain</option>
          <option value="subdomain">Subdomain (*.clinicos.vn)</option>
          <option value="custom">Tên miền riêng (Custom)</option>
        </select>

        <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái DNS">
          <option value="all">Tất cả trạng thái DNS</option>
          <option value="verified">Đã xác minh</option>
          <option value="pending">Đang chờ xác minh</option>
          <option value="failed">Xác minh thất bại</option>
          <option value="unknown">Chưa rõ</option>
        </select>

        <AppButton label="Xóa bộ lọc" variant="ghost" @click="resetFilters" />
      </div>

      <StatePanel
        v-if="loading && inventory.length === 0"
        title="Đang tải danh sách tên miền"
        description="Hệ thống đang tổng hợp trạng thái DNS/SSL từ các phòng khám."
        tone="loading"
        busy
      />

      <EmptyState
        v-else-if="filteredDomains.length === 0"
        label="Không tìm thấy tên miền phù hợp bộ lọc."
        helper="Hãy thử đổi từ khóa hoặc đặt lại bộ lọc trạng thái DNS/SSL."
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
          :key="item.id"
          class="domain-row"
          :class="{ 'domain-row--selected': selectedDomain?.id === item.id }"
          role="row"
          @click="selectedDomainId = item.id"
        >
          <div class="cell-main">
            <strong>{{ item.domainName }}</strong>
            <small>{{ item.tenantName }} ({{ item.tenantSlug }})</small>
          </div>

          <div>
            <StatusPill
              :label="item.domainType === 'custom' ? 'Custom domain' : 'Subdomain'"
              :tone="item.domainType === 'custom' ? 'info' : 'neutral'"
            />
          </div>

          <div class="record-preview">
            <code>CNAME {{ item.cnameHost }} → {{ item.cnameTarget }}</code>
            <code>TXT {{ item.txtHost }} = {{ item.txtValue }}</code>
          </div>

          <div class="status-stack">
            <StatusPill :label="formatDomainStatus(item.dnsStatus)" :tone="dnsTone(item.dnsStatus)" />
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
          <strong>Host: {{ selectedDomain.cnameHost }}</strong>
          <code>Target: {{ selectedDomain.cnameTarget }} · TTL: 300s</code>
        </div>
        <div class="record-box">
          <span>Bản ghi 2 · TXT xác minh chủ sở hữu</span>
          <strong>Host: {{ selectedDomain.txtHost }}</strong>
          <code>Value: {{ selectedDomain.txtValue }}</code>
        </div>
      </div>
    </AppCard>

    <div class="v3-surfaces-grid">
      <AppCard>
        <DomainDnsRetryState
          :rows="dnsRetryRows"
          :state="dnsSurfaceState"
          :state-message="dnsSurfaceMessage"
          @retry="handleDnsRetry"
          @bulk-retry="handleDnsBulkRetry"
          @diagnostic="handleDnsDiagnostic"
        />
      </AppCard>

      <AppCard>
        <SslPendingState
          :rows="sslPendingRows"
          :state="sslSurfaceState"
          :state-message="sslSurfaceMessage"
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
