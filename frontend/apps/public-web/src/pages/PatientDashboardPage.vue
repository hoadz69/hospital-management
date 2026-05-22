<script setup lang="ts">
import { ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import PatientMobileShell from "../components/PatientMobileShell.vue";
import {
  patientDashboardHistoryRows,
  patientDashboardLabResults,
  patientDashboardNavItems,
  patientDashboardProfile,
  patientDashboardQuickActions,
  patientDashboardSections,
  patientDashboardUnavailableStatus,
  patientDashboardUpcomingAppointment
} from "../components/patientDashboardModel";
import { buildClinicAdminLogoutRedirect } from "../router";
import { logoutClinicAdminSession, readClinicAdminSession } from "../services/clinicAdminSession";

const dashboardStatus = ref("");
const router = useRouter();

function showPendingStatus(context: string) {
  dashboardStatus.value = `${context}: ${patientDashboardUnavailableStatus}`;
}

function logoutFromPatientPortal() {
  const session = readClinicAdminSession();
  logoutClinicAdminSession();
  void router.push(buildClinicAdminLogoutRedirect(session?.tenantId));
}
</script>

<template>
  <main class="patient-dashboard-page">
    <header class="patient-topbar">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu ClinicOS">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>

      <nav class="patient-nav" aria-label="Patient portal">
        <component
          :is="item.target ? RouterLink : 'button'"
          v-for="item in patientDashboardNavItems"
          :key="item.id"
          :to="item.target"
          :type="item.target ? undefined : 'button'"
          @click="item.target ? undefined : showPendingStatus(item.label)"
        >
          {{ item.label }}
        </component>
      </nav>

      <div class="patient-session-actions">
        <button class="session-logout" type="button" @click="logoutFromPatientPortal">Dang xuat</button>
        <button class="patient-avatar" type="button" @click="showPendingStatus('Ho so ca nhan')">ML</button>
      </div>
    </header>

    <PatientMobileShell active-tab="home" @pending="dashboardStatus = $event" />

    <section class="dashboard-shell" aria-labelledby="patient-dashboard-title">
      <div class="dashboard-hero">
        <div>
          <p>Patient Portal</p>
          <h1 id="patient-dashboard-title">Xin chao, Mai Lan</h1>
          <span>Quan ly lich hen, ket qua va trao doi voi phong kham trong mot noi.</span>
        </div>
        <RouterLink to="/booking">Dat lich</RouterLink>
      </div>

      <section class="upcoming-panel" aria-labelledby="upcoming-title">
        <div>
          <p>Lich hen sap toi</p>
          <h2 id="upcoming-title">{{ patientDashboardUpcomingAppointment.service }}</h2>
          <span>{{ patientDashboardUpcomingAppointment.doctor }} · {{ patientDashboardUpcomingAppointment.location }}</span>
        </div>
        <div class="appointment-time">
          <strong>{{ patientDashboardUpcomingAppointment.time }}</strong>
          <span>{{ patientDashboardUpcomingAppointment.date }}</span>
        </div>
      </section>

      <section class="quick-actions" aria-label="Tac vu nhanh">
        <component
          :is="action.target ? RouterLink : 'button'"
          v-for="action in patientDashboardQuickActions"
          :key="action.id"
          class="quick-action"
          :to="action.target"
          :type="action.target ? undefined : 'button'"
          @click="action.target ? undefined : showPendingStatus(action.label)"
        >
          <strong>{{ action.label }}</strong>
          <span>{{ action.helper }}</span>
        </component>
      </section>

      <section class="dashboard-grid">
        <article class="panel panel-wide" aria-labelledby="history-title">
          <div class="panel-heading">
            <div>
              <p>Ho so kham</p>
              <h2 id="history-title">Lich su kham</h2>
            </div>
            <button type="button" @click="showPendingStatus('Lich su kham')">Xem tat ca</button>
          </div>

          <div class="history-list">
            <div v-for="row in patientDashboardHistoryRows" :key="`${row.date}-${row.service}`" class="history-row">
              <span>{{ row.date }}</span>
              <strong>{{ row.service }}</strong>
              <span>{{ row.doctor }}</span>
              <span>{{ row.result }}</span>
              <mark>{{ row.status }}</mark>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="labs-title">
          <div class="panel-heading">
            <div>
              <p>Ket qua moi</p>
              <h2 id="labs-title">Ket qua XN</h2>
            </div>
          </div>

          <div class="lab-list">
            <div v-for="lab in patientDashboardLabResults" :key="lab.name" class="lab-row">
              <div>
                <strong>{{ lab.name }}</strong>
                <span>{{ lab.date }} · {{ lab.doctor }}</span>
              </div>
              <RouterLink :to="lab.target">{{ lab.status }}</RouterLink>
            </div>
          </div>
        </article>

        <article class="panel" aria-labelledby="prescription-title">
          <div class="panel-heading">
            <div>
              <p>Don hien tai</p>
              <h2 id="prescription-title">Don thuoc</h2>
            </div>
          </div>
          <div class="stacked-copy">
            <strong>{{ patientDashboardSections.prescription.medication }}</strong>
            <span>{{ patientDashboardSections.prescription.dosage }}</span>
            <small>{{ patientDashboardSections.prescription.refillDate }}</small>
          </div>
        </article>

        <article class="panel" aria-labelledby="message-title">
          <div class="panel-heading">
            <div>
              <p>Tin nhan moi</p>
              <h2 id="message-title">Tin nhan</h2>
            </div>
            <RouterLink :to="patientDashboardSections.message.target">Mo</RouterLink>
          </div>
          <div class="stacked-copy">
            <strong>{{ patientDashboardSections.message.doctor }}</strong>
            <span>{{ patientDashboardSections.message.preview }}</span>
            <small>{{ patientDashboardSections.message.time }}</small>
          </div>
        </article>

        <article class="panel" aria-labelledby="profile-title">
          <div class="panel-heading">
            <div>
              <p>Ho so ca nhan</p>
              <h2 id="profile-title">{{ patientDashboardProfile.name }}</h2>
            </div>
          </div>
          <dl class="profile-list">
            <div>
              <dt>So dien thoai</dt>
              <dd>{{ patientDashboardProfile.maskedPhone }}</dd>
            </div>
            <div>
              <dt>Bao hiem</dt>
              <dd>{{ patientDashboardProfile.insurance }}</dd>
            </div>
            <div>
              <dt>Canh bao</dt>
              <dd>{{ patientDashboardProfile.allergyWarning }}</dd>
            </div>
          </dl>
        </article>
      </section>

      <p v-if="dashboardStatus" class="dashboard-status" role="status" aria-live="polite">{{ dashboardStatus }}</p>
    </section>
  </main>
</template>

<style scoped>
.patient-dashboard-page {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: var(--font-family-sans);
}

.patient-topbar,
.dashboard-shell,
.dashboard-hero,
.upcoming-panel,
.quick-actions,
.dashboard-grid,
.panel,
.panel-heading,
.history-list,
.lab-list,
.stacked-copy,
.profile-list {
  display: grid;
}

.patient-topbar {
  position: sticky;
  top: 0;
  z-index: 10;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-5);
  border-bottom: 1px solid var(--color-border-subtle);
  background: color-mix(in srgb, var(--color-surface-elevated) 94%, transparent);
  padding: var(--space-4) clamp(20px, 5vw, 56px);
}

.brand-mark,
.dashboard-hero a,
.quick-action,
.panel-heading a,
.lab-row a {
  text-decoration: none;
}

.brand-mark {
  display: inline-flex;
  align-items: center;
  gap: var(--space-3);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
}

.brand-mark span {
  width: 36px;
  height: 36px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
}

.patient-nav {
  display: flex;
  min-width: 0;
  justify-content: center;
  gap: var(--space-2);
  overflow-x: auto;
}

.patient-nav button,
.session-logout,
.patient-avatar,
.panel-heading a,
.panel-heading button,
.lab-row a,
.lab-row button,
.quick-action {
  font: inherit;
  cursor: pointer;
}

.patient-nav button {
  min-height: 40px;
  border: 0;
  border-radius: var(--radius-pill);
  background: transparent;
  color: var(--color-text-secondary);
  padding: 0 var(--space-3);
  font-weight: 850;
  white-space: nowrap;
}

.patient-avatar {
  width: 44px;
  height: 44px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-weight: 950;
}

.patient-session-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
}

.session-logout {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  padding: 0 var(--space-3);
  font-weight: 850;
  white-space: nowrap;
}

.dashboard-shell {
  width: min(1180px, calc(100% - 40px));
  margin: 0 auto;
  gap: var(--space-6);
  padding: clamp(28px, 5vw, 56px) 0;
}

.dashboard-hero {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: end;
  gap: var(--space-5);
}

.dashboard-hero p,
.dashboard-hero h1,
.dashboard-hero span,
.upcoming-panel p,
.upcoming-panel h2,
.upcoming-panel span,
.panel-heading p,
.panel-heading h2,
.stacked-copy strong,
.stacked-copy span,
.stacked-copy small,
.dashboard-status,
.profile-list,
.profile-list dd {
  margin: 0;
}

.dashboard-hero p,
.upcoming-panel p,
.panel-heading p {
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 900;
  text-transform: uppercase;
}

.dashboard-hero h1 {
  margin: var(--space-2) 0;
  font-size: clamp(32px, 5vw, 48px);
  line-height: 1.05;
}

.dashboard-hero span,
.upcoming-panel span,
.stacked-copy span,
.stacked-copy small,
.profile-list dt,
.profile-list dd,
.history-row span,
.lab-row span,
.dashboard-status {
  color: var(--color-text-secondary);
}

.dashboard-hero a {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 48px;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
  padding: 0 var(--space-5);
  font-weight: 900;
}

.upcoming-panel,
.panel,
.quick-action {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
}

.upcoming-panel {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-5);
  padding: clamp(20px, 4vw, 32px);
}

.upcoming-panel h2,
.panel-heading h2 {
  font-size: 22px;
  line-height: 30px;
}

.appointment-time {
  display: grid;
  justify-items: end;
  gap: var(--space-1);
}

.appointment-time strong {
  color: var(--color-brand-primary);
  font-size: 32px;
  line-height: 36px;
}

.quick-actions {
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-4);
}

.quick-action {
  min-height: 112px;
  gap: var(--space-2);
  color: var(--color-text-primary);
  padding: var(--space-5);
}

.quick-action strong {
  font-size: 18px;
}

.quick-action span {
  color: var(--color-text-secondary);
  line-height: 22px;
}

.dashboard-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-5);
}

.panel {
  gap: var(--space-4);
  padding: clamp(18px, 3vw, 24px);
}

.panel-wide {
  grid-column: 1 / -1;
}

.panel-heading {
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: var(--space-4);
}

.panel-heading a,
.panel-heading button,
.lab-row a,
.lab-row button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
  padding: 0 var(--space-3);
  font-weight: 850;
}

.history-list,
.lab-list,
.stacked-copy,
.profile-list {
  gap: var(--space-3);
}

.history-row {
  display: grid;
  grid-template-columns: 120px minmax(160px, 1fr) minmax(140px, 1fr) minmax(120px, 1fr) auto;
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.history-row strong,
.lab-row strong,
.stacked-copy strong {
  color: var(--color-text-primary);
}

.history-row mark {
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  padding: var(--space-1) var(--space-3);
  font-weight: 900;
}

.lab-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.lab-row div {
  display: grid;
  gap: var(--space-1);
}

.profile-list div {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.dashboard-status {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  padding: var(--space-3) var(--space-4);
}

.patient-nav button:hover,
.quick-action:hover,
.session-logout:hover,
.patient-avatar:hover,
.panel-heading a:hover,
.panel-heading button:hover,
.lab-row a:hover,
.lab-row button:hover {
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.brand-mark:focus-visible,
.dashboard-hero a:focus-visible,
.quick-action:focus-visible,
.patient-nav button:focus-visible,
.session-logout:focus-visible,
.patient-avatar:focus-visible,
.panel-heading a:focus-visible,
.panel-heading button:focus-visible,
.lab-row a:focus-visible,
.lab-row button:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 32%, transparent);
  outline-offset: 3px;
}

@media (max-width: 900px) {
  .patient-topbar,
  .dashboard-hero,
  .upcoming-panel,
  .dashboard-grid {
    grid-template-columns: 1fr;
  }

  .patient-topbar {
    justify-items: start;
  }

  .patient-nav {
    width: 100%;
    justify-content: flex-start;
  }

  .patient-session-actions {
    width: 100%;
    justify-content: space-between;
  }

  .appointment-time {
    justify-items: start;
  }

  .quick-actions {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .history-row {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 560px) {
  .dashboard-shell {
    width: min(100% - 28px, 1180px);
  }

  .patient-topbar {
    padding: var(--space-3) 14px;
  }

  .quick-actions {
    grid-template-columns: 1fr;
  }

  .panel-heading,
  .lab-row,
  .profile-list div {
    align-items: start;
    grid-template-columns: 1fr;
  }

  .lab-row,
  .profile-list div {
    flex-direction: column;
  }
}
</style>
