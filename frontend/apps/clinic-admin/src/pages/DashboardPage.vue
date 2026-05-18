<script setup lang="ts">
import { computed, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import { AppButton, MetricCard, StatePanel, StatusPill } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type MetricTone = "primary" | "success" | "warning" | "danger" | "neutral";

type ClinicMetric = {
  label: string;
  value: string;
  meta: string;
  tone: MetricTone;
};

type Appointment = {
  time: string;
  patient: string;
  service: string;
  doctor: string;
  status: string;
  tone: PillTone;
};

type QueueItem = {
  room: string;
  patient: string;
  wait: string;
  priority: string;
  tone: PillTone;
};

type OperationState = {
  label: string;
  value: string;
  detail: string;
  tone: PillTone;
};

const loading = ref(false);
const errorMessage = ref("");

const metrics: ClinicMetric[] = [
  { label: "Lịch hẹn hôm nay", value: "24", meta: "18 đã xác nhận", tone: "primary" },
  { label: "Đang chờ khám", value: "7", meta: "2 ca ưu tiên", tone: "warning" },
  { label: "Đã hoàn tất", value: "15", meta: "+12% so với hôm qua", tone: "success" },
  { label: "Thanh toán chờ xử lý", value: "3", meta: "Cần đối soát", tone: "neutral" }
];

const appointments: Appointment[] = [
  {
    time: "08:30",
    patient: "Nguyễn Minh Anh",
    service: "Khám tổng quát",
    doctor: "BS. Lan",
    status: "Đang khám",
    tone: "success"
  },
  {
    time: "09:10",
    patient: "Trần Quốc Bảo",
    service: "Tái khám tim mạch",
    doctor: "BS. Huy",
    status: "Chờ nhận phòng",
    tone: "warning"
  },
  {
    time: "10:00",
    patient: "Lê Hoàng Yến",
    service: "Tư vấn dinh dưỡng",
    doctor: "CN. Mai",
    status: "Đã xác nhận",
    tone: "info"
  }
];

const queueItems: QueueItem[] = [
  { room: "Phòng 01", patient: "Nguyễn Minh Anh", wait: "04 phút", priority: "Đúng hẹn", tone: "success" },
  { room: "Phòng 03", patient: "Trần Quốc Bảo", wait: "18 phút", priority: "Ưu tiên", tone: "warning" },
  { room: "Xét nghiệm", patient: "Lê Hoàng Yến", wait: "09 phút", priority: "Chờ mẫu", tone: "neutral" }
];

const operationStates: OperationState[] = [
  { label: "Tiếp đón", value: "Mở", detail: "2 quầy sẵn sàng", tone: "success" },
  { label: "Phòng khám", value: "5/6", detail: "1 phòng bảo trì", tone: "warning" },
  { label: "Nhà thuốc", value: "Ổn định", detail: "Không có cảnh báo tồn kho", tone: "success" },
  { label: "Website", value: "Online", detail: mockTenant.defaultDomainName, tone: "info" }
];

const hasAppointments = computed(() => appointments.length > 0);
</script>

<template>
  <section class="dashboard-page">
    <StatePanel
      v-if="loading"
      title="Đang tải dữ liệu vận hành"
      description="Dashboard sẽ hiển thị lịch hẹn và hàng đợi trong tenant hiện tại."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Không tải được dashboard"
      :description="errorMessage"
      tone="danger"
    >
      <template #action>
        <AppButton label="Thử lại" variant="secondary" />
      </template>
    </StatePanel>

    <template v-else>
      <section class="hero-strip" aria-labelledby="clinic-dashboard-title">
        <div>
          <p>{{ mockTenant.specialty }}</p>
          <h2 id="clinic-dashboard-title">{{ mockTenant.clinicName }}</h2>
          <span>Tenant: {{ mockTenant.slug }} · {{ mockTenant.defaultDomainName }}</span>
        </div>
        <div class="hero-actions">
          <AppButton label="Tạo lịch hẹn" />
          <AppButton label="Xem hàng đợi" variant="secondary" />
        </div>
      </section>

      <section class="metric-grid" aria-label="Chỉ số vận hành hôm nay">
        <MetricCard
          v-for="metric in metrics"
          :key="metric.label"
          :label="metric.label"
          :value="metric.value"
          :meta="metric.meta"
          :tone="metric.tone"
        />
      </section>

      <div class="dashboard-grid">
        <section class="work-panel appointments-panel" aria-labelledby="appointments-title">
          <div class="panel-heading">
            <div>
              <p>Timeline</p>
              <h2 id="appointments-title">Lịch hẹn gần nhất</h2>
            </div>
            <StatusPill label="Mock data" tone="neutral" />
          </div>

          <StatePanel
            v-if="!hasAppointments"
            title="Chưa có lịch hẹn"
            description="Khi có lịch hẹn hôm nay, danh sách sẽ xuất hiện tại đây."
            tone="neutral"
          />

          <div v-else class="appointment-list">
            <article v-for="item in appointments" :key="`${item.time}-${item.patient}`" class="appointment-row">
              <time>{{ item.time }}</time>
              <div>
                <strong>{{ item.patient }}</strong>
                <span>{{ item.service }} · {{ item.doctor }}</span>
              </div>
              <StatusPill :label="item.status" :tone="item.tone" />
            </article>
          </div>
        </section>

        <section class="work-panel queue-panel" aria-labelledby="queue-title">
          <div class="panel-heading">
            <div>
              <p>Queue</p>
              <h2 id="queue-title">Hàng đợi bệnh nhân</h2>
            </div>
            <StatusPill label="Live mock" tone="info" />
          </div>

          <div class="queue-list">
            <article v-for="item in queueItems" :key="`${item.room}-${item.patient}`" class="queue-row">
              <div>
                <strong>{{ item.room }}</strong>
                <span>{{ item.patient }}</span>
              </div>
              <div>
                <b>{{ item.wait }}</b>
                <StatusPill :label="item.priority" :tone="item.tone" />
              </div>
            </article>
          </div>
        </section>
      </div>

      <section class="operation-grid" aria-label="Trạng thái vận hành">
        <article v-for="item in operationStates" :key="item.label" class="operation-card">
          <div>
            <p>{{ item.label }}</p>
            <strong>{{ item.value }}</strong>
            <span>{{ item.detail }}</span>
          </div>
          <StatusPill label="OK" :tone="item.tone" />
        </article>
      </section>
    </template>
  </section>
</template>

<style scoped>
.dashboard-page {
  display: grid;
  gap: 18px;
}

.hero-strip {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  padding: 20px;
  background: #ffffff;
}

.hero-strip p,
.hero-strip h2,
.hero-strip span,
.panel-heading p,
.panel-heading h2,
.appointment-row strong,
.appointment-row span,
.queue-row strong,
.queue-row span,
.operation-card p,
.operation-card strong,
.operation-card span {
  margin: 0;
}

.hero-strip p,
.panel-heading p,
.operation-card p {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.hero-strip h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 26px;
  line-height: 32px;
}

.hero-strip span {
  display: block;
  margin-top: 8px;
  color: #486581;
  font-size: 13px;
  font-weight: 700;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 10px;
}

.metric-grid,
.operation-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 14px;
}

.dashboard-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.35fr) minmax(320px, 0.65fr);
  gap: 14px;
}

.work-panel,
.operation-card {
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  background: #ffffff;
}

.work-panel {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.panel-heading {
  display: flex;
  align-items: start;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 18px;
  line-height: 24px;
}

.appointment-list,
.queue-list {
  display: grid;
  gap: 10px;
}

.appointment-row,
.queue-row {
  display: grid;
  align-items: center;
  gap: 12px;
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 12px;
  background: #f8fafc;
}

.appointment-row {
  grid-template-columns: 64px minmax(0, 1fr) auto;
}

.appointment-row time {
  color: #0e7c86;
  font-size: 15px;
  font-weight: 900;
}

.appointment-row strong,
.queue-row strong,
.operation-card strong {
  display: block;
  color: #102a43;
  font-weight: 900;
}

.appointment-row span,
.queue-row span,
.operation-card span {
  display: block;
  margin-top: 4px;
  color: #627d98;
  font-size: 12px;
  font-weight: 700;
}

.queue-row {
  grid-template-columns: minmax(0, 1fr) auto;
}

.queue-row > div:last-child {
  display: grid;
  justify-items: end;
  gap: 6px;
}

.queue-row b {
  color: #92400e;
  font-size: 13px;
}

.operation-card {
  min-height: 126px;
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  padding: 16px;
}

.operation-card strong {
  margin-top: 8px;
  font-size: 22px;
  line-height: 28px;
}

@media (max-width: 1180px) {
  .metric-grid,
  .operation-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .dashboard-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 720px) {
  .hero-strip {
    grid-template-columns: 1fr;
  }

  .hero-actions,
  .hero-actions :deep(.app-button) {
    width: 100%;
  }

  .metric-grid,
  .operation-grid {
    grid-template-columns: 1fr;
  }

  .appointment-row,
  .queue-row {
    grid-template-columns: 1fr;
    align-items: start;
  }

  .queue-row > div:last-child {
    justify-items: start;
  }
}
</style>
