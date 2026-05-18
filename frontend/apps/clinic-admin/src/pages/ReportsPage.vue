<script setup lang="ts">
import { ref, computed } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import { StatusPill, StatePanel, MetricCard } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type MetricTone = "primary" | "success" | "warning" | "danger" | "neutral";

const loading = ref(false);
const errorMessage = ref("");
const reportPeriod = ref("week");

type ReportMetric = {
  label: string;
  value: string;
  meta: string;
  tone: MetricTone;
};

type RevenueRow = {
  service: string;
  count: number;
  revenue: number;
  percentage: number;
};

type StaffPerformance = {
  name: string;
  role: string;
  appointments: number;
  completionRate: number;
  tone: PillTone;
};

const metrics = computed<ReportMetric[]>(() => {
  if (reportPeriod.value === "week") {
    return [
      { label: "Tong luot kham", value: "168", meta: "+12% so tuan truoc", tone: "primary" },
      { label: "Doanh thu", value: "58.200.000d", meta: "+8% so tuan truoc", tone: "success" },
      { label: "Benh nhan moi", value: "23", meta: "+5 so tuan truoc", tone: "primary" },
      { label: "Ty le huy", value: "4.2%", meta: "-1.1% so tuan truoc", tone: "warning" }
    ];
  }
  return [
    { label: "Tong luot kham", value: "712", meta: "+15% so thang truoc", tone: "primary" },
    { label: "Doanh thu", value: "245.800.000d", meta: "+11% so thang truoc", tone: "success" },
    { label: "Benh nhan moi", value: "89", meta: "+18 so thang truoc", tone: "primary" },
    { label: "Ty le huy", value: "5.1%", meta: "-0.8% so thang truoc", tone: "warning" }
  ];
});

const revenueByService: RevenueRow[] = [
  { service: "Kham tong quat", count: 85, revenue: 29750000, percentage: 42 },
  { service: "Nha khoa - Lay cao rang", count: 34, revenue: 8500000, percentage: 12 },
  { service: "Tu van dinh duong", count: 28, revenue: 5600000, percentage: 8 },
  { service: "Vat ly tri lieu", count: 15, revenue: 6750000, percentage: 10 },
  { service: "Xet nghiem mau", count: 42, revenue: 7560000, percentage: 11 }
];

const staffPerformance: StaffPerformance[] = [
  { name: "BS. Nguyen Thanh Lan", role: "Bac si", appointments: 62, completionRate: 96, tone: "success" },
  { name: "BS. Tran Quoc Huy", role: "Bac si", appointments: 48, completionRate: 92, tone: "success" },
  { name: "CN. Le Thi Mai", role: "Chuyen vien", appointments: 28, completionRate: 100, tone: "success" },
  { name: "DD. Pham Hoang Nam", role: "Dieu duong", appointments: 30, completionRate: 88, tone: "warning" }
];

function formatCurrency(value: number): string {
  return new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(value);
}
</script>

<template>
  <div class="reports-page">
    <StatePanel v-if="loading" title="Dang tai bao cao..." tone="info" />
    <StatePanel v-else-if="errorMessage" :title="errorMessage" tone="danger" />

    <template v-else>
      <div class="toolbar">
        <select v-model="reportPeriod" class="period-select" aria-label="Chon ky bao cao">
          <option value="week">Tuan nay</option>
          <option value="month">Thang nay</option>
        </select>
        <StatusPill :label="mockTenant.clinicName" tone="info" />
      </div>

      <div class="metrics-grid">
        <MetricCard
          v-for="m in metrics"
          :key="m.label"
          :label="m.label"
          :value="m.value"
          :meta="m.meta"
          :tone="m.tone"
        />
      </div>

      <section class="report-section">
        <h2 class="section-title">Doanh thu theo dich vu</h2>
        <div class="table-wrapper">
          <table class="report-table" aria-label="Doanh thu theo dich vu">
            <thead>
              <tr>
                <th>Dich vu</th>
                <th>Luot kham</th>
                <th>Doanh thu</th>
                <th>Ty trong</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in revenueByService" :key="row.service">
                <td>{{ row.service }}</td>
                <td>{{ row.count }}</td>
                <td>{{ formatCurrency(row.revenue) }}</td>
                <td>
                  <div class="bar-cell">
                    <div class="bar" :style="{ width: row.percentage + '%' }"></div>
                    <span>{{ row.percentage }}%</span>
                  </div>
                </td>
              </tr>
            </tbody>
          </table>
        </div>
      </section>

      <section class="report-section">
        <h2 class="section-title">Hieu suat nhan su</h2>
        <div class="staff-grid">
          <article v-for="s in staffPerformance" :key="s.name" class="staff-perf-card">
            <div class="perf-header">
              <strong>{{ s.name }}</strong>
              <StatusPill :label="s.role" tone="neutral" />
            </div>
            <div class="perf-stats">
              <span>{{ s.appointments }} luot kham</span>
              <span class="completion" :class="{ 'completion--high': s.completionRate >= 95 }">
                {{ s.completionRate }}% hoan tat
              </span>
            </div>
          </article>
        </div>
      </section>
    </template>
  </div>
</template>

<style scoped>
.reports-page {
  display: grid;
  gap: 24px;
}

.toolbar {
  display: flex;
  align-items: center;
  gap: 12px;
}

.period-select {
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 13px;
  color: #102a43;
  background: #ffffff;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
  gap: 14px;
}

.report-section {
  display: grid;
  gap: 14px;
}

.section-title {
  margin: 0;
  font-size: 16px;
  font-weight: 800;
  color: #102a43;
}

.table-wrapper {
  overflow-x: auto;
}

.report-table {
  width: 100%;
  border-collapse: collapse;
  font-size: 13px;
}

.report-table th,
.report-table td {
  text-align: left;
  padding: 10px 12px;
  border-bottom: 1px solid #f0f4f8;
}

.report-table th {
  font-weight: 800;
  color: #486581;
  font-size: 12px;
  text-transform: uppercase;
}

.report-table td {
  color: #102a43;
}

.bar-cell {
  display: flex;
  align-items: center;
  gap: 8px;
}

.bar {
  height: 8px;
  border-radius: 4px;
  background: #0e7c86;
}

.bar-cell span {
  font-size: 12px;
  font-weight: 700;
  color: #627d98;
}

.staff-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  gap: 12px;
}

.staff-perf-card {
  display: grid;
  gap: 8px;
  border: 1px solid #d9e2ec;
  border-radius: 10px;
  padding: 16px;
  background: #ffffff;
}

.perf-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.perf-header strong {
  font-size: 14px;
  color: #102a43;
}

.perf-stats {
  display: flex;
  gap: 16px;
  font-size: 12px;
  color: #627d98;
  font-weight: 700;
}

.completion--high {
  color: #27ab83;
}

@media (max-width: 640px) {
  .metrics-grid {
    grid-template-columns: repeat(2, 1fr);
  }

  .staff-grid {
    grid-template-columns: 1fr;
  }
}
</style>
