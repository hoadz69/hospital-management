<script setup lang="ts">
// Trang Báo cáo & Giám sát sức khỏe nền tảng nối GET /api/owner/monitoring/health với cơ chế tự thử lại chống cold timeout.
import type {
  OwnerInfraHealthStatus,
  OwnerInfrastructureNodeHealth,
  OwnerMicroserviceHealth,
  OwnerMonitoringHealthResponse,
  OwnerServiceGroup,
  OwnerServiceHealthStatus
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { RefreshCw } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { formatFriendlyApiError } from "../services/labels";
import { ownerOperationsClient, type OwnerDataSource } from "../services/ownerOperationsClient";

type ServiceGroupFilter = "all" | OwnerServiceGroup;

const groupOptions: { value: ServiceGroupFilter; label: string }[] = [
  { value: "all", label: "Tất cả (13)" },
  { value: "gateway", label: "Cổng & Thời gian thực" },
  { value: "core", label: "Nền tảng lõi & Định danh" },
  { value: "clinical", label: "Nghiệp vụ lâm sàng" },
  { value: "commerce", label: "Thương mại & Báo cáo" }
];

const SERVICE_BUSINESS_NAMES: Record<string, string> = {
  "api-gateway": "Cổng kết nối trung tâm",
  "realtime-gateway": "Cổng đồng bộ thời gian thực",
  "identity-service": "Dịch vụ Định danh & Phân quyền",
  "tenant-service": "Dịch vụ Quản trị Phòng khám",
  "domain-service": "Dịch vụ Tên miền & Chứng chỉ SSL",
  "website-cms-service": "Dịch vụ Nội dung Website",
  "template-service": "Dịch vụ Kho giao diện mẫu",
  "catalog-service": "Dịch vụ Danh mục & Bác sĩ",
  "booking-service": "Dịch vụ Đặt lịch khám",
  "customer-service": "Dịch vụ Hồ sơ Bệnh nhân",
  "billing-service": "Dịch vụ Thanh toán & Hóa đơn",
  "notification-service": "Dịch vụ Gửi thông báo tự động",
  "report-service": "Dịch vụ Báo cáo & Thống kê"
};

const healthSnapshot = ref<OwnerMonitoringHealthResponse | null>(null);
const dataSource = ref<OwnerDataSource>("api");
const loading = ref(false);
const loadError = ref<string | null>(null);

const selectedGroup = ref<ServiceGroupFilter>("all");
const statusFilter = ref<"all" | OwnerServiceHealthStatus>("all");
const searchQuery = ref("");

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Đang giám sát trực tiếp" : "Chế độ dữ liệu mẫu"
);
const dataSourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

function serviceBusinessTitle(svc: OwnerMicroserviceHealth): string {
  return SERVICE_BUSINESS_NAMES[svc.name.toLowerCase()] ?? SERVICE_BUSINESS_NAMES[svc.id.toLowerCase()] ?? svc.displayName;
}

function formatServiceNote(note: string | undefined | null, status: OwnerServiceHealthStatus): string {
  const raw = (note ?? "").trim();
  if (!raw) {
    return status === "offline" ? "Tạm gián đoạn kết nối" : "Phản hồi ổn định";
  }

  const lower = raw.toLowerCase();
  if (lower.includes("service offline") || lower.includes("connection refused") || lower.includes("timeout")) {
    return "Tạm gián đoạn kết nối";
  }
  if (lower === "http 200 ok" || lower === "self-check ok" || lower === "ok") {
    return "Phản hồi ổn định";
  }

  return raw
    .replace(/HTTP\s*200\s*OK/gi, "Phản hồi ổn định")
    .replace(/Self-check\s*OK/gi, "Phản hồi ổn định")
    .replace(/Service\s*offline/gi, "Tạm gián đoạn kết nối")
    .replace(/MongoDB\s*snapshot/gi, "Bản chụp nội dung website")
    .replace(/cross-tenant/gi, "đa phòng khám")
    .replace(/MRR/g, "doanh thu tháng")
    .replace(/backplane/gi, "bộ đệm đồng bộ")
    .replace(/broker/gi, "hàng đợi sự kiện");
}

function normalizeInfraCard(node: OwnerInfrastructureNodeHealth) {
  const key = `${node.name} ${node.engine}`.toLowerCase();

  if (key.includes("postgres") || key.includes("cơ sở dữ liệu")) {
    return {
      ...node,
      displayName: "Cơ sở dữ liệu chính",
      displayEngine: "Hệ quản trị dữ liệu trung tâm",
      displayMetricLabel: "Trạng thái kiểm tra",
      displayMetricValue: node.status === "unprobed" ? "Chờ kiểm tra chuyên sâu" : node.metricValue,
      displayDetail:
        node.status === "healthy"
          ? "Kết nối ổn định — đang phục vụ dữ liệu phòng khám, bệnh nhân và lịch hẹn."
          : "Lưu trữ hồ sơ phòng khám, bệnh nhân, lịch hẹn và giao dịch vận hành."
    };
  }
  if (key.includes("mongo") || key.includes("nội dung")) {
    return {
      ...node,
      displayName: "Kho nội dung Website",
      displayEngine: "Hệ thống lưu trữ nội dung trang",
      displayMetricLabel: "Trạng thái kiểm tra",
      displayMetricValue: node.status === "unprobed" ? "Chờ kiểm tra chuyên sâu" : node.metricValue,
      displayDetail:
        node.status === "healthy"
          ? "Kết nối ổn định — đang đồng bộ giao diện website và lịch sử xuất bản."
          : "Lưu trữ giao diện website, banner, bài viết và lịch sử xuất bản của phòng khám."
    };
  }
  if (key.includes("redis") || key.includes("bộ nhớ đệm")) {
    return {
      ...node,
      displayName: "Bộ nhớ đệm phiên",
      displayEngine: "Tầng tăng tốc phản hồi & phiên",
      displayMetricLabel: "Trạng thái kiểm tra",
      displayMetricValue: node.status === "unprobed" ? "Chờ kiểm tra chuyên sâu" : node.metricValue,
      displayDetail:
        node.status === "healthy"
          ? "Kết nối ổn định — đang hỗ trợ phiên đăng nhập và thông báo tức thì."
          : "Tăng tốc độ tải trang và đồng bộ thông báo thời gian thực cho các quầy tiếp đón."
    };
  }
  if (key.includes("kafka") || key.includes("hàng đợi")) {
    return {
      ...node,
      displayName: "Hàng đợi sự kiện",
      displayEngine: "Tầng xử lý sự kiện nền",
      displayMetricLabel: "Trạng thái kiểm tra",
      displayMetricValue: node.status === "unprobed" ? "Chờ kiểm tra chuyên sâu" : node.metricValue,
      displayDetail:
        node.status === "healthy"
          ? "Kết nối ổn định — đang điều phối luồng sự kiện giữa các dịch vụ."
          : "Điều phối đồng bộ sự kiện đặt lịch, hóa đơn và thông báo giữa các dịch vụ."
    };
  }

  return {
    ...node,
    displayName: node.name,
    displayEngine: node.engine,
    displayMetricLabel: node.metricLabel.toLowerCase() === "probe" ? "Trạng thái kiểm tra" : node.metricLabel,
    displayMetricValue: node.status === "unprobed" ? "Chờ kiểm tra chuyên sâu" : node.metricValue,
    displayDetail: node.detail
  };
}

const services = computed<OwnerMicroserviceHealth[]>(() => healthSnapshot.value?.services ?? []);
const infrastructureNodes = computed(() =>
  (healthSnapshot.value?.infrastructure ?? []).map(normalizeInfraCard)
);

const filteredServices = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  return services.value.filter((svc) => {
    if (selectedGroup.value !== "all" && svc.group !== selectedGroup.value) {
      return false;
    }
    if (statusFilter.value !== "all" && svc.status !== statusFilter.value) {
      return false;
    }
    if (!keyword) {
      return true;
    }
    return [
      serviceBusinessTitle(svc),
      svc.name,
      svc.displayName,
      formatServiceNote(svc.note, svc.status),
      svc.groupLabel,
      String(svc.port)
    ].some((value) => value.toLowerCase().includes(keyword));
  });
});

const healthyCount = computed(() =>
  healthSnapshot.value
    ? healthSnapshot.value.healthyCount
    : services.value.filter((svc) => svc.status === "healthy").length
);

const totalCount = computed(() =>
  healthSnapshot.value ? healthSnapshot.value.totalCount : services.value.length
);

const gatewayLatency = computed(() => healthSnapshot.value?.gatewayLatencyMs ?? 0);

const avgErrorRate = computed(() => {
  if (!healthSnapshot.value) {
    return "0.00%";
  }
  return `${healthSnapshot.value.averageErrorRatePercent.toFixed(2)}%`;
});

const platformSlaDisplay = computed(() => {
  if (services.value.length === 0) {
    return "—";
  }
  const avgUptime =
    services.value.reduce((sum, svc) => sum + svc.uptimePercent, 0) / services.value.length;
  return `${avgUptime.toFixed(2)}%`;
});

const checkedAtDisplay = computed(() => {
  const raw = healthSnapshot.value?.checkedAtUtc;
  if (!raw) {
    return "Chưa kiểm tra";
  }
  const parsed = new Date(raw);
  if (Number.isNaN(parsed.getTime())) {
    return raw;
  }
  return `Kiểm tra lúc ${new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    second: "2-digit"
  }).format(parsed)}`;
});

const infraSummaryBadge = computed<{
  label: string;
  tone: "success" | "warning" | "danger" | "neutral";
}>(() => {
  const nodes = infrastructureNodes.value;
  if (nodes.length === 0) {
    return { label: "Chờ kiểm tra chuyên sâu", tone: "neutral" };
  }
  const healthy = nodes.filter((node) => node.status === "healthy").length;
  const unprobed = nodes.filter((node) => node.status === "unprobed").length;
  const offline = nodes.filter((node) => node.status === "offline").length;

  if (healthy === nodes.length) {
    return { label: `${healthy}/${nodes.length} thành phần ổn định`, tone: "success" };
  }
  if (unprobed === nodes.length) {
    return { label: "Chờ kiểm tra chuyên sâu", tone: "neutral" };
  }
  if (offline > 0) {
    return { label: `${offline}/${nodes.length} thành phần tạm gián đoạn`, tone: "danger" };
  }
  return { label: `${healthy}/${nodes.length} thành phần ổn định`, tone: "warning" };
});

const impactedServices = computed(() =>
  services.value.filter((svc) => svc.status !== "healthy")
);

function serviceStatusLabel(status: OwnerServiceHealthStatus) {
  if (status === "healthy") return "Đang hoạt động";
  if (status === "degraded") return "Cảnh báo độ trễ";
  return "Tạm gián đoạn";
}

function serviceStatusTone(status: OwnerServiceHealthStatus) {
  if (status === "healthy") return "success";
  if (status === "degraded") return "warning";
  return "danger";
}

function infraStatusLabel(status: OwnerInfraHealthStatus) {
  if (status === "healthy") return "Đang hoạt động";
  if (status === "degraded") return "Cảnh báo độ trễ";
  if (status === "offline") return "Tạm gián đoạn";
  return "Chờ kiểm tra chuyên sâu";
}

function infraStatusTone(status: OwnerInfraHealthStatus) {
  if (status === "healthy") return "success";
  if (status === "degraded") return "warning";
  if (status === "offline") return "danger";
  return "neutral";
}

function sleep(ms: number) {
  return new Promise<void>((resolve) => {
    setTimeout(resolve, ms);
  });
}

async function refreshTelemetry() {
  loading.value = true;
  loadError.value = null;
  try {
    let result = await ownerOperationsClient.getMonitoringHealth();

    // Chống lỗi cold timeout khi dịch vụ mới khởi động: nếu có dịch vụ tạm gián đoạn ở lượt đầu, chờ 700ms và kiểm tra lại 1 lần.
    if (
      result.data.offlineCount > 0 &&
      result.data.healthyCount < result.data.totalCount
    ) {
      await sleep(700);
      try {
        result = await ownerOperationsClient.getMonitoringHealth();
      } catch {
        // Giữ kết quả lượt đầu nếu lượt thử lại thất bại
      }
    }

    dataSource.value = result.source;
    healthSnapshot.value = result.data;
    if (result.source === "mock" && result.errorMessage) {
      loadError.value = formatFriendlyApiError(
        result.errorMessage,
        "Chưa đồng bộ được trạng thái giám sát trực tiếp. Đang hiển thị số liệu tham khảo."
      );
    }
  } catch (error) {
    dataSource.value = "mock";
    healthSnapshot.value = null;
    loadError.value = formatFriendlyApiError(
      error,
      "Không thể kiểm tra sức khỏe các dịch vụ hệ thống. Vui lòng thử lại."
    );
  } finally {
    loading.value = false;
  }
}

function resetFilters() {
  selectedGroup.value = "all";
  statusFilter.value = "all";
  searchQuery.value = "";
}

onMounted(() => {
  void refreshTelemetry();
});
</script>

<template>
  <div class="monitoring-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng · Giám sát hệ thống</p>
        <h2>Báo cáo &amp; Giám sát sức khỏe nền tảng</h2>
        <p class="heading-copy">
          Quan sát tập trung 13 dịch vụ hệ thống, độ trễ phản hồi, hạ tầng lưu trữ dữ liệu và trạng thái vận hành thực tế.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton
          :label="loading ? 'Đang kiểm tra...' : 'Kiểm tra kết nối'"
          variant="secondary"
          :disabled="loading"
          @click="refreshTelemetry"
        >
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </section>

    <StatePanel
      v-if="loadError"
      title="Lưu ý kết nối giám sát hệ thống"
      :description="loadError"
      tone="warning"
    />

    <section class="kpi-grid" aria-label="Chỉ số giám sát hệ thống">
      <KPITile
        label="Độ ổn định hệ thống (SLA)"
        :value="platformSlaDisplay"
        :meta="checkedAtDisplay"
        :tone="healthSnapshot?.overallStatus === 'healthy' ? 'success' : 'warning'"
      />
      <KPITile
        label="Dịch vụ hoạt động"
        :value="`${healthyCount}/${totalCount}`"
        meta="Bao gồm cổng kết nối và đồng bộ thời gian thực"
        tone="info"
      />
      <KPITile
        label="Độ trễ Cổng kết nối"
        :value="`${gatewayLatency} ms`"
        meta="Ngưỡng cảnh báo: > 500 ms"
        tone="primary"
      />
      <KPITile
        label="Tỷ lệ lỗi trung bình"
        :value="avgErrorRate"
        :meta="`Trên ${totalCount} dịch vụ được kiểm tra`"
        tone="warning"
      />
    </section>

    <section class="infra-section" aria-label="Trạng thái hạ tầng dữ liệu và hàng đợi">
      <div class="section-header">
        <div>
          <h3>Hạ tầng Dữ liệu &amp; Hàng đợi</h3>
          <p>Trạng thái kết nối thực tế của Cơ sở dữ liệu chính, Kho nội dung Website, Bộ nhớ đệm phiên và Hàng đợi sự kiện.</p>
        </div>
        <StatusPill :label="infraSummaryBadge.label" :tone="infraSummaryBadge.tone" />
      </div>

      <div class="infra-grid">
        <AppCard v-for="node in infrastructureNodes" :key="node.displayName" class="infra-card">
          <div class="infra-top">
            <div>
              <strong>{{ node.displayName }}</strong>
              <small>{{ node.displayEngine }}</small>
            </div>
            <StatusPill :label="infraStatusLabel(node.status)" :tone="infraStatusTone(node.status)" />
          </div>
          <div class="infra-metric">
            <span>{{ node.displayMetricLabel }}</span>
            <strong>{{ node.displayMetricValue }}</strong>
          </div>
          <p class="infra-detail">{{ node.displayDetail }}</p>
        </AppCard>
      </div>
    </section>

    <AppCard>
      <div class="section-header">
        <div>
          <h3>Sức khỏe 13 Dịch vụ Hệ thống</h3>
          <p>Lọc theo nhóm chức năng hoặc trạng thái vận hành để khoanh vùng điểm nghẽn nhanh.</p>
        </div>
      </div>

      <div class="filter-controls">
        <div class="group-tabs" role="tablist" aria-label="Nhóm dịch vụ hệ thống">
          <button
            v-for="group in groupOptions"
            :key="group.value"
            type="button"
            class="group-tab"
            :class="{ active: selectedGroup === group.value }"
            @click="selectedGroup = group.value"
          >
            {{ group.label }}
          </button>
        </div>

        <div class="filter-right">
          <input
            v-model="searchQuery"
            type="search"
            class="filter-input"
            placeholder="Tìm dịch vụ hoặc cổng..."
            aria-label="Tìm dịch vụ hoặc cổng"
          />
          <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái dịch vụ">
            <option value="all">Mọi trạng thái</option>
            <option value="healthy">Đang hoạt động</option>
            <option value="degraded">Cảnh báo độ trễ</option>
            <option value="offline">Tạm gián đoạn</option>
          </select>
        </div>
      </div>

      <StatePanel
        v-if="impactedServices.length > 0"
        class="alert-banner"
        :title="`Lưu ý vận hành: ${impactedServices.length} dịch vụ cần theo dõi`"
        :description="impactedServices.map((svc) => `${serviceBusinessTitle(svc)} (${serviceStatusLabel(svc.status)}): ${formatServiceNote(svc.note, svc.status)}`).join(' · ')"
        :tone="impactedServices.some((svc) => svc.status === 'offline') ? 'danger' : 'warning'"
      />

      <EmptyState
        v-if="!loading && filteredServices.length === 0"
        label="Không có dịch vụ nào khớp bộ lọc."
        helper="Chọn lại nhóm 'Tất cả (13)' hoặc xóa từ khóa tìm kiếm."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else-if="filteredServices.length > 0" class="service-table" role="table" aria-label="Bảng trạng thái 13 dịch vụ hệ thống">
        <div class="service-row service-row--head" role="row">
          <span>Dịch vụ hệ thống</span>
          <span>Nhóm &amp; Cổng</span>
          <span>Độ trễ</span>
          <span>Tỷ lệ lỗi</span>
          <span>Thời gian chạy</span>
          <span>Trạng thái</span>
        </div>

        <article v-for="svc in filteredServices" :key="svc.id" class="service-row" role="row">
          <div class="service-main">
            <strong>{{ serviceBusinessTitle(svc) }}</strong>
            <small>
              <code>{{ svc.name }}</code>
              <span> · {{ formatServiceNote(svc.note, svc.status) }}</span>
            </small>
          </div>
          <div class="service-meta">
            <span>{{ svc.groupLabel }}</span>
            <code class="tabular">{{ svc.runtime }} · :{{ svc.port }}</code>
          </div>
          <strong class="metric-num tabular nowrap" :class="{ warn: svc.latencyMs > 100 }">{{ svc.latencyMs }} ms</strong>
          <span class="metric-num tabular nowrap">{{ svc.errorRatePercent.toFixed(2) }}%</span>
          <span class="metric-num tabular nowrap">{{ svc.uptimePercent.toFixed(2) }}%</span>
          <div>
            <StatusPill
              :label="serviceStatusLabel(svc.status)"
              :tone="serviceStatusTone(svc.status)"
            />
          </div>
        </article>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.monitoring-page {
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
.section-header h3,
.section-header p,
.infra-detail {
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
  max-width: 740px;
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

.infra-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.infra-section {
  display: grid;
  gap: var(--space-3);
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.section-header h3 {
  font-size: 17px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.section-header p {
  margin-top: 4px;
  font-size: 12px;
  color: var(--color-text-secondary);
}

.infra-card {
  display: grid;
  gap: var(--space-3);
  align-content: start;
}

.infra-top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.infra-top > div {
  min-width: 0;
  flex: 1 1 200px;
}

.infra-top strong,
.infra-top small {
  display: block;
}

.infra-top strong {
  font-size: 15px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.infra-top small {
  margin-top: 2px;
  font-size: 11px;
  color: var(--color-text-secondary);
}

.infra-metric {
  display: flex;
  align-items: baseline;
  justify-content: space-between;
  gap: var(--space-2);
  padding: var(--space-2) var(--space-3);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
  border: 1px solid var(--color-border-subtle);
}

.infra-metric span {
  font-size: 11px;
  font-weight: 600;
  color: var(--color-text-secondary);
}

.infra-metric strong {
  font-size: 12px;
  font-weight: 700;
  color: var(--color-brand-primary-strong, #0f766e);
  text-align: right;
}

.infra-detail {
  font-size: 12px;
  line-height: 18px;
  color: var(--color-text-secondary);
}

.filter-controls {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
  margin: var(--space-4) 0;
}

.group-tabs {
  display: flex;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.group-tab {
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background 150ms ease, color 150ms ease;
}

.group-tab:hover {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong);
}

.group-tab.active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: #ffffff;
}

.filter-right {
  display: flex;
  gap: var(--space-2);
  flex-wrap: wrap;
  flex: 1 1 360px;
  justify-content: flex-end;
  min-width: 0;
}

.filter-input {
  min-width: 240px;
  flex: 1 1 240px;
  max-width: 340px;
}

.filter-select {
  min-width: 168px;
}

.filter-input,
.filter-select {
  min-height: 40px;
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

.alert-banner {
  margin-bottom: var(--space-4);
}

.service-table {
  display: grid;
  gap: var(--space-2);
  min-width: 0;
}

.service-row {
  display: grid;
  grid-template-columns: minmax(240px, 1.6fr) minmax(160px, 1fr) 92px 86px 96px 136px;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-elevated);
  min-width: 0;
  transition: border-color 150ms ease, background 150ms ease;
}

.service-row:not(.service-row--head):hover {
  border-color: rgba(13, 148, 136, 0.35);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.service-row--head {
  border: 0;
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.service-main,
.service-meta {
  min-width: 0;
}

.service-main strong,
.service-main small,
.service-meta span,
.service-meta code {
  display: block;
}

.service-main strong {
  font-size: 13px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.service-main small {
  margin-top: 2px;
  font-size: 11px;
  color: var(--color-text-secondary);
  overflow-wrap: anywhere;
}

.service-main small code {
  font-family: var(--font-family-mono);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 11px;
}

.service-meta span {
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text-primary);
}

.service-meta code {
  margin-top: 2px;
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-muted);
}

.metric-num {
  font-family: var(--font-family-mono);
  font-size: 12px;
  color: var(--color-text-primary);
}

.metric-num.warn {
  color: var(--color-status-warning);
}

.tabular {
  font-variant-numeric: tabular-nums;
}

.nowrap {
  white-space: nowrap;
}

@media (max-width: 1140px) {
  .kpi-grid,
  .infra-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .filter-right {
    justify-content: flex-start;
  }

  .service-row--head {
    display: none;
  }

  .service-row {
    grid-template-columns: 1fr;
    gap: var(--space-2);
    padding: var(--space-4);
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .infra-grid {
    grid-template-columns: 1fr;
  }

  .filter-input,
  .filter-select {
    min-width: 0;
    max-width: none;
    width: 100%;
    flex: 1 1 100%;
  }
}
</style>
