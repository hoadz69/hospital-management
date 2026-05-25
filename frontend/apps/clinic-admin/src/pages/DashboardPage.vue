<script setup lang="ts">
import { ref } from "vue";
import { useRouter } from "vue-router";
import { StatePanel } from "@clinic-saas/ui";
import {
  dashboardKpis,
  dashboardQuickActions,
  dashboardTimelineSlots,
  getDashboardQuickActionRoute,
  type DashboardQuickAction,
  recentPatientRows
} from "../components/dashboardOverviewModel";

const router = useRouter();
const loading = ref(false);
const errorMessage = ref("");
const quickActionStatus = ref("");
const quickActionDraft = ref<{
  title: string;
  detail: string;
  backendScope: string;
} | null>(null);

async function openQuickAction(action: DashboardQuickAction) {
  const targetRoute = getDashboardQuickActionRoute(action);
  await router.push(targetRoute);
  quickActionStatus.value = `Da mo ${action.label}.`;
  quickActionDraft.value = {
    title: action.label,
    detail: `Da dieu huong toi ${targetRoute}; dashboard quick action chi tao intent local trong UI hien tai.`,
    backendScope:
      "Dashboard KPI/timeline read-model, quick-action audit va cross-module workflow tracking van la backend/API slice sau."
  };
}
</script>

<template>
  <section class="dashboard-overview-page">
    <StatePanel
      v-if="loading"
      title="Dang tai dashboard"
      description="Dashboard se hien thi KPI, timeline va benh nhan moi trong tenant hien tai."
      tone="loading"
      busy
    />

    <StatePanel
      v-else-if="errorMessage"
      title="Khong tai duoc dashboard"
      :description="errorMessage"
      tone="danger"
    />

    <template v-else>
      <section class="kpi-grid" aria-label="Dashboard KPI">
        <article v-for="kpi in dashboardKpis" :key="kpi.label" class="kpi-card" :class="`kpi-card--${kpi.tone}`">
          <p>{{ kpi.label }}</p>
          <strong>{{ kpi.value }}</strong>
          <span>{{ kpi.meta }}</span>
        </article>
      </section>

      <section class="dashboard-main-grid">
        <article class="timeline-card" aria-labelledby="today-appointments-title">
          <h2 id="today-appointments-title">Lich hen hom nay</h2>
          <div class="timeline-list">
            <div v-for="slot in dashboardTimelineSlots" :key="slot.time" class="timeline-row">
              <time>{{ slot.time }}</time>
              <div class="timeline-block" :class="`timeline-block--${slot.tone}`">
                <span>[{{ slot.summary }}]</span>
              </div>
            </div>
          </div>
        </article>

        <article class="recent-patients-card" aria-labelledby="recent-patients-title">
          <h2 id="recent-patients-title">Benh nhan moi gan day</h2>
          <div class="patient-list">
            <div v-for="patient in recentPatientRows" :key="patient.name" class="patient-row">
              <span class="patient-avatar" aria-hidden="true"></span>
              <div>
                <strong>{{ patient.name }}</strong>
                <span>Dang ky · {{ patient.registeredDate }}</span>
              </div>
            </div>
          </div>
        </article>
      </section>

      <section class="quick-actions-card" aria-labelledby="quick-actions-title">
        <h2 id="quick-actions-title">Quick actions shortcut</h2>
        <div class="quick-actions-grid">
          <button
            v-for="action in dashboardQuickActions"
            :key="action.label"
            type="button"
            @click="openQuickAction(action)"
          >
            {{ action.label }}
          </button>
        </div>
        <p v-if="quickActionStatus" class="quick-action-status" role="status" aria-live="polite">
          {{ quickActionStatus }}
        </p>
        <section v-if="quickActionDraft" class="quick-action-draft-card" aria-labelledby="quick-action-draft-title">
          <p>Local quick action draft</p>
          <h3 id="quick-action-draft-title">{{ quickActionDraft.title }}</h3>
          <span>{{ quickActionDraft.detail }}</span>
          <small>{{ quickActionDraft.backendScope }}</small>
        </section>
      </section>
    </template>
  </section>
</template>

<style scoped>
.dashboard-overview-page {
  display: grid;
  gap: 16px;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.kpi-card,
.timeline-card,
.recent-patients-card,
.quick-actions-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.kpi-card {
  min-width: 0;
  display: grid;
  gap: 4px;
  padding: 16px;
}

.kpi-card p,
.kpi-card strong,
.kpi-card span,
.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2,
.patient-row strong,
.patient-row span {
  margin: 0;
}

.kpi-card p {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
}

.kpi-card strong {
  color: var(--kpi-color, var(--color-brand-primary));
  font-size: 28px;
  line-height: 36px;
}

.kpi-card span {
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 15px;
}

.kpi-card--primary {
  --kpi-color: var(--color-brand-primary);
}

.kpi-card--warning {
  --kpi-color: var(--color-status-warning);
}

.kpi-card--success {
  --kpi-color: var(--color-status-success);
}

.kpi-card--danger {
  --kpi-color: var(--color-status-danger);
}

.kpi-card--accent {
  --kpi-color: var(--color-brand-accent);
}

.kpi-card--specialty {
  --kpi-color: var(--color-status-specialty);
}

.dashboard-main-grid {
  display: grid;
  grid-template-columns: minmax(420px, 1fr) minmax(320px, 1fr);
  gap: 16px;
}

.timeline-card,
.recent-patients-card,
.quick-actions-card {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 18px;
}

.timeline-card h2,
.recent-patients-card h2,
.quick-actions-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.timeline-list {
  display: grid;
  gap: 4px;
}

.timeline-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 40px minmax(0, 1fr);
  gap: 12px;
  align-items: start;
}

.timeline-row time {
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 700;
  line-height: 14px;
}

.timeline-block {
  min-height: 40px;
  min-width: 0;
  display: flex;
  align-items: flex-start;
  border: 1px dashed var(--color-border-strong);
  border-radius: 4px;
  padding: 8px;
  background: var(--color-surface-muted);
  overflow: hidden;
}

.timeline-block span {
  min-width: 0;
  color: var(--color-text-secondary);
  font-size: 10px;
  line-height: 14px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.timeline-block--checkedIn {
  background: color-mix(in srgb, var(--color-brand-accent) 12%, var(--color-surface-elevated));
}

.timeline-block--noShow {
  background: color-mix(in srgb, var(--color-brand-secondary) 26%, var(--color-surface-elevated));
}

.timeline-block--pending {
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
}

.timeline-block--confirmed {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.patient-list {
  display: grid;
  gap: 8px;
}

.patient-row {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 6px 0;
}

.patient-avatar {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  border-radius: 999px;
  background: var(--color-brand-secondary);
}

.patient-row div {
  min-width: 0;
  display: grid;
  gap: 1px;
}

.patient-row strong {
  color: var(--color-text-primary);
  font-size: 11px;
  line-height: 15px;
}

.patient-row span {
  color: var(--color-text-muted);
  font-size: 10px;
  line-height: 14px;
}

.quick-actions-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 12px;
}

.quick-actions-grid button {
  min-height: 36px;
  min-width: 0;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 0 14px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 700;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.quick-actions-grid button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 2px;
}

.quick-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.quick-action-draft-card {
  min-width: 0;
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.quick-action-draft-card p,
.quick-action-draft-card h3,
.quick-action-draft-card span,
.quick-action-draft-card small {
  margin: 0;
}

.quick-action-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 800;
  letter-spacing: 0;
  text-transform: uppercase;
}

.quick-action-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.quick-action-draft-card span,
.quick-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

@media (max-width: 1280px) {
  .kpi-grid,
  .quick-actions-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}

@media (max-width: 900px) {
  .dashboard-main-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .kpi-grid,
  .quick-actions-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .timeline-card,
  .recent-patients-card,
  .quick-actions-card {
    border-radius: 10px;
    padding: 14px;
  }

  .timeline-row {
    grid-template-columns: 36px minmax(0, 1fr);
    gap: 8px;
  }
}
</style>
