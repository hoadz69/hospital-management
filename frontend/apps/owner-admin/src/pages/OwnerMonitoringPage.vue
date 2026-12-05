<script setup lang="ts">
// Trang Báo cáo & Giám sát nền tảng bám Figma V3 126:458 (13 Microservices .NET 9, DB/Messaging, SLA 99.95%).
import { AppButton, AppCard, EmptyState, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, ref } from "vue";

type ServiceGroup =
  | "all"
  | "gateway"
  | "core"
  | "clinical"
  | "commerce";

type ServiceHealthStatus = "healthy" | "degraded";

type MicroserviceTelemetry = {
  id: string;
  name: string;
  displayName: string;
  group: Exclude<ServiceGroup, "all">;
  groupLabel: string;
  runtime: string;
  port: number;
  status: ServiceHealthStatus;
  latencyP95Ms: number;
  errorRatePercent: number;
  uptimePercent: number;
  note: string;
};

type InfrastructureNode = {
  name: string;
  engine: string;
  status: "healthy" | "degraded";
  metricLabel: string;
  metricValue: string;
  detail: string;
};

// Dữ liệu telemetry cho đủ 13 Microservices .NET 9 (kể cả realtime-gateway).
const services = ref<MicroserviceTelemetry[]>([
  {
    id: "svc-api-gateway",
    name: "api-gateway",
    displayName: "YARP API Gateway",
    group: "gateway",
    groupLabel: "Gateway & Realtime",
    runtime: ".NET 9",
    port: 5018,
    status: "healthy",
    latencyP95Ms: 42,
    errorRatePercent: 0.02,
    uptimePercent: 99.98,
    note: "Định tuyến đa tenant, rate limit & X-Tenant-Id guard"
  },
  {
    id: "svc-realtime-gateway",
    name: "realtime-gateway",
    displayName: "SignalR Realtime Gateway",
    group: "gateway",
    groupLabel: "Gateway & Realtime",
    runtime: ".NET 9",
    port: 5035,
    status: "healthy",
    latencyP95Ms: 28,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "WebSocket / SignalR đẩy lịch hẹn & thông báo trực tiếp"
  },
  {
    id: "svc-identity",
    name: "identity-service",
    displayName: "Identity & RBAC Service",
    group: "core",
    groupLabel: "Core Tenant & Identity",
    runtime: ".NET 9",
    port: 5005,
    status: "healthy",
    latencyP95Ms: 36,
    errorRatePercent: 0.01,
    uptimePercent: 99.99,
    note: "JWT phát hành theo tenant, RBAC Owner/Clinic Admin"
  },
  {
    id: "svc-tenant",
    name: "tenant-service",
    displayName: "Tenant & Plan Service",
    group: "core",
    groupLabel: "Core Tenant & Identity",
    runtime: ".NET 9",
    port: 5006,
    status: "healthy",
    latencyP95Ms: 39,
    errorRatePercent: 0.0,
    uptimePercent: 99.99,
    note: "Vòng đời phòng khám, entitlement module & onboarding"
  },
  {
    id: "svc-domain",
    name: "domain-service",
    displayName: "Domain & SSL Service",
    group: "core",
    groupLabel: "Core Tenant & Identity",
    runtime: ".NET 9",
    port: 5007,
    status: "degraded",
    latencyP95Ms: 118,
    errorRatePercent: 0.14,
    uptimePercent: 99.84,
    note: "Đang xử lý 2 tên miền retry DNS & 3 ACME SSL pending"
  },
  {
    id: "svc-website-cms",
    name: "website-cms-service",
    displayName: "Website CMS Service",
    group: "core",
    groupLabel: "Core Tenant & Identity",
    runtime: ".NET 9",
    port: 5010,
    status: "healthy",
    latencyP95Ms: 54,
    errorRatePercent: 0.02,
    uptimePercent: 99.96,
    note: "MongoDB snapshot, Website Builder & publish history"
  },
  {
    id: "svc-catalog",
    name: "catalog-service",
    displayName: "Service & Doctor Catalog",
    group: "clinical",
    groupLabel: "Clinical Operations",
    runtime: ".NET 9",
    port: 5030,
    status: "healthy",
    latencyP95Ms: 33,
    errorRatePercent: 0.0,
    uptimePercent: 99.98,
    note: "Danh mục dịch vụ khám, chuyên khoa & lịch làm việc bác sĩ"
  },
  {
    id: "svc-booking",
    name: "booking-service",
    displayName: "Appointment Booking Service",
    group: "clinical",
    groupLabel: "Clinical Operations",
    runtime: ".NET 9",
    port: 5031,
    status: "healthy",
    latencyP95Ms: 49,
    errorRatePercent: 0.03,
    uptimePercent: 99.96,
    note: "Khóa slot nguyên tử, xác nhận lịch khám & audit trail"
  },
  {
    id: "svc-customer",
    name: "customer-service",
    displayName: "Patient & CRM Service",
    group: "clinical",
    groupLabel: "Clinical Operations",
    runtime: ".NET 9",
    port: 5032,
    status: "healthy",
    latencyP95Ms: 44,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "Hồ sơ bệnh nhân, BHYT, liên hệ khẩn & kiểm toán PII"
  },
  {
    id: "svc-payment",
    name: "payment-service",
    displayName: "Payment Intent Service",
    group: "commerce",
    groupLabel: "Commerce & Engagement",
    runtime: ".NET 9",
    port: 5033,
    status: "healthy",
    latencyP95Ms: 52,
    errorRatePercent: 0.02,
    uptimePercent: 99.95,
    note: "Chế độ provider-free an toàn, idempotency & outbox"
  },
  {
    id: "svc-billing",
    name: "billing-service",
    displayName: "SaaS Billing & Ledger Service",
    group: "commerce",
    groupLabel: "Commerce & Engagement",
    runtime: ".NET 9",
    port: 5034,
    status: "healthy",
    latencyP95Ms: 47,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "Hóa đơn gói SaaS, refund ledger & provider outbox"
  },
  {
    id: "svc-notification",
    name: "notification-service",
    displayName: "Notification Worker Service",
    group: "commerce",
    groupLabel: "Commerce & Engagement",
    runtime: ".NET 9",
    port: 5036,
    status: "healthy",
    latencyP95Ms: 61,
    errorRatePercent: 0.04,
    uptimePercent: 99.94,
    note: "Worker nhắc lịch & hóa đơn (mock/provider-free mode)"
  },
  {
    id: "svc-reporting",
    name: "reporting-service",
    displayName: "Analytics & Reporting Service",
    group: "commerce",
    groupLabel: "Commerce & Engagement",
    runtime: ".NET 9",
    port: 5037,
    status: "healthy",
    latencyP95Ms: 74,
    errorRatePercent: 0.02,
    uptimePercent: 99.95,
    note: "Tổng hợp KPI cross-tenant, MRR & xuất báo cáo CSV"
  }
]);

const infrastructureNodes: InfrastructureNode[] = [
  {
    name: "PostgreSQL",
    engine: "PostgreSQL 16 · Multi-tenant Schemas",
    status: "healthy",
    metricLabel: "Query p95",
    metricValue: "8.4 ms",
    detail: "36 SQL migrations đồng bộ · Pool sử dụng 41/150 kết nối"
  },
  {
    name: "MongoDB",
    engine: "MongoDB 7 · Website CMS Store",
    status: "healthy",
    metricLabel: "Read p95",
    metricValue: "6.2 ms",
    detail: "Lưu trữ snapshot trang, lịch sử publish & diff nội dung"
  },
  {
    name: "Redis",
    engine: "Redis 7 · Cache & Distributed Lock",
    status: "healthy",
    metricLabel: "Hit rate",
    metricValue: "98.6%",
    detail: "Cache tenant domain mapping, rate limit & SignalR backplane"
  },
  {
    name: "Kafka",
    engine: "Apache Kafka · Integration Event Bus",
    status: "healthy",
    metricLabel: "Consumer lag",
    metricValue: "0 msg",
    detail: "Outbox relay cho booking, billing & notification events"
  }
];

const groupOptions: { value: ServiceGroup; label: string }[] = [
  { value: "all", label: "Tất cả (13)" },
  { value: "gateway", label: "Gateway & Realtime" },
  { value: "core", label: "Core Tenant & Identity" },
  { value: "clinical", label: "Clinical Operations" },
  { value: "commerce", label: "Commerce & Engagement" }
];

const selectedGroup = ref<ServiceGroup>("all");
const statusFilter = ref<"all" | ServiceHealthStatus>("all");
const searchQuery = ref("");
const previewRefreshNotice = ref<string | null>(null);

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
    return [svc.name, svc.displayName, svc.note, svc.groupLabel].some((value) =>
      value.toLowerCase().includes(keyword)
    );
  });
});

const healthyCount = computed(() => services.value.filter((svc) => svc.status === "healthy").length);
const gatewayLatency = computed(
  () => services.value.find((svc) => svc.name === "api-gateway")?.latencyP95Ms ?? 42
);
const avgErrorRate = computed(() => {
  const avg =
    services.value.reduce((total, svc) => total + svc.errorRatePercent, 0) /
    Math.max(services.value.length, 1);
  return `${avg.toFixed(2)}%`;
});

function refreshTelemetry() {
  // Chưa có API telemetry backend: không giả lập cập nhật số liệu mới.
  previewRefreshNotice.value =
    "Trang giám sát đang hiển thị dữ liệu mẫu tĩnh (chưa kết nối API telemetry owner), nên số liệu không thay đổi khi làm mới.";
}

function resetFilters() {
  selectedGroup.value = "all";
  statusFilter.value = "all";
  searchQuery.value = "";
}
</script>

<template>
  <div class="monitoring-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Owner Admin · Figma V3 126:458</p>
        <h2>Báo cáo & Giám sát sức khỏe nền tảng</h2>
        <p class="heading-copy">
          Quan sát tập trung 13 Microservices .NET 9 (bao gồm API Gateway và Realtime Gateway), độ trễ p95, hạ tầng dữ liệu và cam kết SLA 99.95%.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill label="Bản xem trước · dữ liệu mẫu, chưa nối API owner" tone="warning" />
        <AppButton label="Kiểm tra kết nối" variant="secondary" @click="refreshTelemetry" />
      </div>
    </section>

    <StatePanel
      v-if="previewRefreshNotice"
      title="Chưa kết nối API giám sát backend"
      :description="previewRefreshNotice"
      tone="warning"
    />

    <section class="kpi-grid" aria-label="Chỉ số giám sát hệ thống">
      <KPITile
        label="SLA nền tảng"
        value="99.95%"
        meta="Cam kết tháng hiện tại (mục tiêu ≥ 99.9%)"
        tone="success"
        :sparkline="[99.91, 99.93, 99.94, 99.95, 99.95, 99.95]"
      />
      <KPITile
        label="Microservices .NET 9"
        :value="`${healthyCount}/${services.length}`"
        meta="Bao gồm api-gateway & realtime-gateway"
        tone="info"
      />
      <KPITile
        label="API Gateway p95"
        :value="`${gatewayLatency} ms`"
        meta="Ngưỡng cảnh báo: > 150 ms"
        tone="primary"
        :sparkline="[48, 45, 44, 41, 43, gatewayLatency]"
      />
      <KPITile
        label="Tỷ lệ lỗi trung bình"
        :value="avgErrorRate"
        meta="5xx trên toàn cụm 13 dịch vụ"
        tone="warning"
      />
    </section>

    <section class="infra-section" aria-label="Trạng thái hạ tầng dữ liệu và hàng đợi">
      <div class="section-header">
        <div>
          <h3>Hạ tầng dữ liệu & Messaging</h3>
          <p>Trạng thái thời gian thực của PostgreSQL, MongoDB, Redis và Kafka.</p>
        </div>
        <StatusPill label="4/4 thành phần ổn định" tone="success" />
      </div>

      <div class="infra-grid">
        <AppCard v-for="node in infrastructureNodes" :key="node.name" class="infra-card">
          <div class="infra-top">
            <div>
              <strong>{{ node.name }}</strong>
              <small>{{ node.engine }}</small>
            </div>
            <StatusPill :label="node.status === 'healthy' ? 'Ổn định' : 'Cảnh báo'" :tone="node.status === 'healthy' ? 'success' : 'warning'" />
          </div>
          <div class="infra-metric">
            <span>{{ node.metricLabel }}</span>
            <strong>{{ node.metricValue }}</strong>
          </div>
          <p class="infra-detail">{{ node.detail }}</p>
        </AppCard>
      </div>
    </section>

    <AppCard>
      <div class="section-header">
        <div>
          <h3>Sức khỏe 13 Microservices (.NET 9)</h3>
          <p>Lọc theo nhóm chức năng hoặc trạng thái vận hành để khoanh vùng điểm nghẽn nhanh.</p>
        </div>
      </div>

      <div class="filter-controls">
        <div class="group-tabs" role="tablist" aria-label="Nhóm Microservices">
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
            placeholder="Tìm service hoặc port..."
            aria-label="Tìm microservice"
          />
          <select v-model="statusFilter" class="filter-select" aria-label="Lọc trạng thái service">
            <option value="all">Mọi trạng thái</option>
            <option value="healthy">Ổn định</option>
            <option value="degraded">Cảnh báo độ trễ</option>
          </select>
        </div>
      </div>

      <StatePanel
        v-if="services.some((svc) => svc.status === 'degraded')"
        class="alert-banner"
        title="Lưu ý vận hành: domain-service đang có độ trễ DNS cao hơn trung bình"
        description="Hệ thống đang theo dõi 2 bản ghi DNS retry và 3 chứng chỉ SSL pending. Không ảnh hưởng đến luồng đặt lịch khám."
        tone="warning"
      />

      <EmptyState
        v-if="filteredServices.length === 0"
        label="Không có microservice nào khớp bộ lọc."
        helper="Chọn lại nhóm 'Tất cả (13)' hoặc xóa từ khóa tìm kiếm."
      >
        <template #action>
          <AppButton label="Đặt lại bộ lọc" variant="secondary" @click="resetFilters" />
        </template>
      </EmptyState>

      <div v-else class="service-table" role="table" aria-label="Bảng trạng thái 13 Microservices">
        <div class="service-row service-row--head" role="row">
          <span>Service (.NET 9)</span>
          <span>Nhóm & Cổng</span>
          <span>p95 Latency</span>
          <span>Error Rate</span>
          <span>Uptime 30d</span>
          <span>Trạng thái</span>
        </div>

        <article v-for="svc in filteredServices" :key="svc.id" class="service-row" role="row">
          <div class="service-main">
            <strong>{{ svc.name }}</strong>
            <small>{{ svc.displayName }} · {{ svc.note }}</small>
          </div>
          <div class="service-meta">
            <span>{{ svc.groupLabel }}</span>
            <code>{{ svc.runtime }} · :{{ svc.port }}</code>
          </div>
          <strong class="metric-num" :class="{ warn: svc.latencyP95Ms > 100 }">{{ svc.latencyP95Ms }} ms</strong>
          <span class="metric-num">{{ svc.errorRatePercent.toFixed(2) }}%</span>
          <span class="metric-num">{{ svc.uptimePercent.toFixed(2) }}%</span>
          <div>
            <StatusPill
              :label="svc.status === 'healthy' ? 'Ổn định' : 'Cảnh báo'"
              :tone="svc.status === 'healthy' ? 'success' : 'warning'"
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
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-status-info));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-status-info) 10%, transparent), transparent 44%),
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

.kpi-grid,
.infra-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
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
}

.infra-top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-2);
}

.infra-top strong,
.infra-top small {
  display: block;
}

.infra-top strong {
  font-size: 15px;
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
  padding: var(--space-2) var(--space-3);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
}

.infra-metric span {
  font-size: 11px;
  font-weight: 700;
  color: var(--color-text-secondary);
}

.infra-metric strong {
  font-family: var(--font-family-mono);
  font-size: 15px;
  color: var(--color-brand-primary);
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
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.group-tab.active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.filter-right {
  display: flex;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.filter-input,
.filter-select {
  min-height: 38px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.alert-banner {
  margin-bottom: var(--space-4);
}

.service-table {
  display: grid;
  gap: var(--space-2);
}

.service-row {
  display: grid;
  grid-template-columns: minmax(220px, 1.6fr) minmax(160px, 1fr) 96px 90px 96px 104px;
  align-items: center;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3) var(--space-4);
  background: var(--color-surface-elevated);
}

.service-row--head {
  border: 0;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
}

.service-main strong,
.service-main small,
.service-meta span,
.service-meta code {
  display: block;
}

.service-main strong {
  font-family: var(--font-family-mono);
  font-size: 13px;
  color: var(--color-text-primary);
}

.service-main small {
  margin-top: 2px;
  font-size: 11px;
  color: var(--color-text-secondary);
}

.service-meta span {
  font-size: 12px;
  font-weight: 700;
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

@media (max-width: 1140px) {
  .kpi-grid,
  .infra-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .service-row--head {
    display: none;
  }

  .service-row {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .kpi-grid,
  .infra-grid {
    grid-template-columns: 1fr;
  }
}
</style>
