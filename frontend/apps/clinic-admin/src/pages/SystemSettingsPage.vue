<script setup lang="ts">
import { computed, ref } from "vue";
import {
  analyticsTrackerFields,
  buildSystemSettingsSections,
  clinicInfoFields,
  createAnalyticsTrackerDraft,
  createClinicInfoDraft,
  createHolidayCalendarDraft,
  createIntegrationProviderDraft,
  createPaymentProviderDraft,
  createSecurityPolicyDraft,
  createWorkingHoursDraft,
  getSystemSettingsSectionContent,
  holidayCalendarRows,
  integrationProviderRows,
  paymentProviderRows,
  securityPolicyRows,
  toggleAnalyticsTrackerFlag,
  toggleHolidayCalendarRow,
  toggleIntegrationProvider,
  togglePaymentProvider,
  toggleSecurityPolicyItem,
  toggleWorkingHoursRow,
  updateAnalyticsTrackerField,
  updateClinicInfoField,
  workingHoursRows,
  type AnalyticsTrackerField,
  type ClinicInfoField,
  type HolidayCalendarRow,
  type IntegrationProviderRow,
  type PaymentProviderRow,
  type SecurityPolicyRow,
  type WorkingHoursRow,
  type SystemSettingsSection
} from "../components/systemSettingsModel";

type SystemSettingsActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const sections = buildSystemSettingsSections();
const selectedSection = ref(sections.find((section) => section.active)?.value ?? sections[0]?.value ?? "clinic-info");
const settingsActionStatus = ref("");
const settingsActionDraft = ref<SystemSettingsActionDraft | null>(null);
const analyticsTrackerDraft = ref(createAnalyticsTrackerDraft(analyticsTrackerFields));
const clinicInfoDraft = ref(createClinicInfoDraft(clinicInfoFields));
const holidayCalendarDraft = ref(createHolidayCalendarDraft(holidayCalendarRows));
const integrationProviderDraft = ref(createIntegrationProviderDraft(integrationProviderRows));
const paymentProviderDraft = ref(createPaymentProviderDraft(paymentProviderRows));
const securityPolicyDraft = ref(createSecurityPolicyDraft(securityPolicyRows));
const workingHoursDraft = ref(createWorkingHoursDraft(workingHoursRows));
const selectedSectionContent = computed(() => getSystemSettingsSectionContent(selectedSection.value));

function sectionClass(section: SystemSettingsSection) {
  return {
    "settings-section-item": true,
    "settings-section-item--active": selectedSection.value === section.value
  };
}

function selectSection(section: SystemSettingsSection) {
  selectedSection.value = section.value;
  settingsActionDraft.value = {
    label: "Local settings section",
    title: section.label,
    detail: "Đã mở section local trong System Settings.",
    backendScope: "Tenant settings section API và persistence vẫn là backend slice sau."
  };
  settingsActionStatus.value =
    `UI-only: đang xem ${section.label}; tenant settings section API chưa wired trong slice này.`;
}

function updateClinicInfo(field: ClinicInfoField, value: string) {
  clinicInfoDraft.value = updateClinicInfoField(clinicInfoDraft.value, field.id, value);
  settingsActionDraft.value = {
    label: "Local clinic info draft",
    title: field.label,
    detail: `Giá trị hiện tại: ${value}.`,
    backendScope: "Tenant info persistence, audit trail và publish sync vẫn là backend slice sau."
  };
  settingsActionStatus.value =
    `${field.label} đã cập nhật trong UI hiện tại; tenant info persistence vẫn chờ tenant settings API.`;
}

function updateAnalyticsTracker(field: AnalyticsTrackerField, value: string) {
  analyticsTrackerDraft.value = updateAnalyticsTrackerField(analyticsTrackerDraft.value, field.id, value);
  settingsActionDraft.value = {
    label: "Local analytics draft",
    title: field.label,
    detail: `Tracking value hiện tại: ${value}.`,
    backendScope: "Website CMS analytics API, script injection và publish validation vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${field.label} đã cập nhật trong UI hiện tại; analytics settings API và script injection vẫn là scope sau.`;
}

function toggleAnalyticsFlag(field: AnalyticsTrackerField) {
  analyticsTrackerDraft.value = toggleAnalyticsTrackerFlag(analyticsTrackerDraft.value, field.id);
  const nextField = analyticsTrackerDraft.value.find((draftField) => draftField.id === field.id);
  settingsActionDraft.value = {
    label: "Local analytics flag",
    title: field.label,
    detail: nextField?.enabled ? "Flag enabled trong draft UI." : "Flag disabled trong draft UI.",
    backendScope: "Website CMS analytics API và script publish validation vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${field.label} đã ${nextField?.enabled ? "bật" : "tắt"} trong UI hiện tại; publish validation thật vẫn chờ Website CMS analytics API.`;
}

function toggleHoliday(row: HolidayCalendarRow) {
  holidayCalendarDraft.value = toggleHolidayCalendarRow(holidayCalendarDraft.value, row.id);
  const nextRow = holidayCalendarDraft.value.find((draftRow) => draftRow.id === row.id);
  settingsActionDraft.value = {
    label: "Local holiday calendar draft",
    title: row.label,
    detail: nextRow?.enabled ? "Ngày này enabled trong draft calendar." : "Ngày này disabled trong draft calendar.",
    backendScope: "Tenant holiday calendar API, staffing validation và audit persistence vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${row.label} đã ${nextRow?.enabled ? "bật" : "tắt"} trong UI hiện tại; tenant holiday calendar API vẫn là scope sau.`;
}

function toggleIntegration(row: IntegrationProviderRow) {
  integrationProviderDraft.value = toggleIntegrationProvider(integrationProviderDraft.value, row.id);
  const nextRow = integrationProviderDraft.value.find((draftRow) => draftRow.id === row.id);
  settingsActionDraft.value = {
    label: "Local integration provider draft",
    title: row.label,
    detail: nextRow?.enabled ? "Provider enabled trong draft UI." : "Provider disabled trong draft UI.",
    backendScope: "Notification provider API, credential vault và delivery probe vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${row.label} đã ${nextRow?.enabled ? "bật" : "tắt"} trong UI hiện tại; notification provider API và credential vault vẫn là scope sau.`;
}

function togglePayment(row: PaymentProviderRow) {
  paymentProviderDraft.value = togglePaymentProvider(paymentProviderDraft.value, row.id);
  const nextRow = paymentProviderDraft.value.find((draftRow) => draftRow.id === row.id);
  settingsActionDraft.value = {
    label: "Local payment provider draft",
    title: row.label,
    detail: nextRow?.enabled ? "Provider enabled trong draft UI." : "Provider disabled trong draft UI.",
    backendScope: "Billing provider API, webhook secret, refund và reconciliation persistence vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${row.label} đã ${nextRow?.enabled ? "bật" : "tắt"} trong UI hiện tại; billing provider API và webhook secret vẫn là scope sau.`;
}

function toggleSecurityPolicy(row: SecurityPolicyRow) {
  securityPolicyDraft.value = toggleSecurityPolicyItem(securityPolicyDraft.value, row.id);
  const nextRow = securityPolicyDraft.value.find((draftRow) => draftRow.id === row.id);
  settingsActionDraft.value = {
    label: "Local security policy draft",
    title: row.label,
    detail: nextRow?.enabled ? "Policy enabled trong draft UI." : "Policy disabled trong draft UI.",
    backendScope: "Identity/OIDC security API, enrollment và token revoke vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${row.label} đã ${nextRow?.enabled ? "bật" : "tắt"} trong UI hiện tại; Identity/OIDC security API vẫn là scope sau.`;
}

function toggleWorkingHours(row: WorkingHoursRow) {
  workingHoursDraft.value = toggleWorkingHoursRow(workingHoursDraft.value, row.id);
  const nextRow = workingHoursDraft.value.find((draftRow) => draftRow.id === row.id);
  settingsActionDraft.value = {
    label: "Local working-hours draft",
    title: row.label,
    detail: nextRow?.enabled ? "Khung giờ enabled trong draft UI." : "Khung giờ disabled trong draft UI.",
    backendScope: "Tenant working-hours API, schedule conflict validation và audit persistence vẫn là scope sau."
  };
  settingsActionStatus.value =
    `${row.label} đã ${nextRow?.enabled ? "bật" : "tắt"} trong UI hiện tại; persistence vẫn chờ tenant working-hours API.`;
}
</script>

<template>
  <section class="system-settings-page">
    <aside class="settings-sections" aria-label="System settings sections">
      <template v-for="section in sections" :key="section.value">
        <RouterLink
          v-if="section.routePath"
          :to="section.routePath"
          :class="sectionClass(section)"
        >
          {{ section.label }}
        </RouterLink>
        <button
          v-else
          type="button"
          :class="sectionClass(section)"
          @click="selectSection(section)"
        >
          {{ section.label }}
        </button>
      </template>
    </aside>

    <div class="settings-content">
      <section
        v-if="selectedSectionContent.kind === 'clinic-info'"
        class="settings-card"
        aria-labelledby="clinic-info-title"
      >
        <div class="settings-card-heading">
          <h2 id="clinic-info-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <label v-for="field in clinicInfoDraft" :key="field.id" class="field-row">
          <span>{{ field.label }}<strong v-if="field.required"> *</strong></span>
          <input
            :value="field.value"
            @input="updateClinicInfo(field, ($event.target as HTMLInputElement).value)"
          />
        </label>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'working-hours'"
        class="settings-card settings-card--compact"
        aria-labelledby="working-hours-title"
      >
        <div class="settings-card-heading">
          <h2 id="working-hours-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <article v-for="row in workingHoursDraft" :key="row.id" class="working-hours-row">
          <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
            <span></span>
          </span>
          <strong>{{ row.label }}</strong>
          <span>{{ row.hours }}</span>
          <button type="button" @click="toggleWorkingHours(row)">
            {{ row.enabled ? "Tắt" : "Bật" }}
          </button>
        </article>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'holiday-calendar'"
        class="settings-card settings-card--compact"
        aria-labelledby="holiday-calendar-title"
      >
        <div class="settings-card-heading">
          <h2 id="holiday-calendar-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <article v-for="row in holidayCalendarDraft" :key="row.id" class="holiday-calendar-row">
          <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
            <span></span>
          </span>
          <strong>{{ row.label }}</strong>
          <span>{{ row.dateRange }}</span>
          <small>{{ row.staffing }}</small>
          <button type="button" @click="toggleHoliday(row)">
            {{ row.enabled ? "Tắt" : "Bật" }}
          </button>
        </article>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'analytics-tracker'"
        class="settings-card"
        aria-labelledby="analytics-tracker-title"
      >
        <div class="settings-card-heading">
          <h2 id="analytics-tracker-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <label v-for="field in analyticsTrackerDraft" :key="field.id" class="field-row">
          <span>{{ field.label }}</span>
          <input
            v-if="field.enabled === undefined"
            :value="field.value"
            @input="updateAnalyticsTracker(field, ($event.target as HTMLInputElement).value)"
          />
          <button
            v-else
            type="button"
            class="settings-toggle-button"
            :aria-pressed="field.enabled"
            @click="toggleAnalyticsFlag(field)"
          >
            {{ field.enabled ? "Bật" : "Tắt" }}
          </button>
          <small>{{ field.helper }}</small>
        </label>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'integrations'"
        class="settings-card settings-card--compact"
        aria-labelledby="integrations-title"
      >
        <div class="settings-card-heading">
          <h2 id="integrations-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <article v-for="row in integrationProviderDraft" :key="row.id" class="integration-provider-row">
          <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
            <span></span>
          </span>
          <strong>{{ row.label }}</strong>
          <span>{{ row.channel }}</span>
          <small>{{ row.helper }}</small>
          <button type="button" @click="toggleIntegration(row)">
            {{ row.enabled ? "Tắt" : "Bật" }}
          </button>
        </article>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'payment-provider'"
        class="settings-card settings-card--compact"
        aria-labelledby="payment-provider-title"
      >
        <div class="settings-card-heading">
          <h2 id="payment-provider-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <article v-for="row in paymentProviderDraft" :key="row.id" class="payment-provider-row">
          <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
            <span></span>
          </span>
          <strong>{{ row.label }}</strong>
          <span>{{ row.provider }}</span>
          <small>{{ row.helper }}</small>
          <button type="button" @click="togglePayment(row)">
            {{ row.enabled ? "Tắt" : "Bật" }}
          </button>
        </article>
      </section>

      <section
        v-else-if="selectedSectionContent.kind === 'security-2fa'"
        class="settings-card settings-card--compact"
        aria-labelledby="security-2fa-title"
      >
        <div class="settings-card-heading">
          <h2 id="security-2fa-title">{{ selectedSectionContent.title }}</h2>
          <p>{{ selectedSectionContent.helper }}</p>
        </div>

        <article v-for="row in securityPolicyDraft" :key="row.id" class="security-policy-row">
          <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
            <span></span>
          </span>
          <strong>{{ row.label }}</strong>
          <small>{{ row.description }}</small>
          <button type="button" @click="toggleSecurityPolicy(row)">
            {{ row.enabled ? "Tắt" : "Bật" }}
          </button>
        </article>
      </section>

      <section v-else class="settings-card settings-handoff-card" aria-labelledby="settings-handoff-title">
        <p>Local handoff</p>
        <h2 id="settings-handoff-title">{{ selectedSectionContent.title }}</h2>
        <span>{{ selectedSectionContent.helper }}</span>
        <strong>{{ selectedSectionContent.nextScope }}</strong>
      </section>

      <p v-if="settingsActionStatus" class="settings-action-status" role="status" aria-live="polite">
        {{ settingsActionStatus }}
      </p>

      <section v-if="settingsActionDraft" class="settings-local-action-card" aria-labelledby="settings-local-action-title">
        <p>{{ settingsActionDraft.label }}</p>
        <h2 id="settings-local-action-title">{{ settingsActionDraft.title }}</h2>
        <span>{{ settingsActionDraft.detail }}</span>
        <small>{{ settingsActionDraft.backendScope }}</small>
      </section>
    </div>
  </section>
</template>

<style scoped>
.system-settings-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 260px minmax(0, 1fr);
  align-items: start;
  gap: var(--space-4);
}

.settings-sections,
.settings-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.settings-sections {
  min-height: calc(100vh - 176px);
  display: grid;
  align-content: start;
  gap: 4px;
  padding: 16px;
}

.settings-section-item {
  min-width: 0;
  min-height: 36px;
  display: flex;
  align-items: center;
  border: 0;
  border-radius: 6px;
  padding: 0 10px;
  background: transparent;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  text-align: left;
  text-decoration: none;
  cursor: pointer;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.settings-section-item--active {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  color: var(--color-brand-primary);
  font-weight: 800;
}

.settings-section-item:focus-visible,
.holiday-calendar-row button:focus-visible,
.integration-provider-row button:focus-visible,
.payment-provider-row button:focus-visible,
.security-policy-row button:focus-visible,
.settings-toggle-button:focus-visible,
.working-hours-row button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

.settings-content {
  min-width: 0;
  display: grid;
  gap: var(--space-4);
}

.settings-card {
  display: grid;
  gap: 14px;
  padding: 20px 24px;
}

.settings-card--compact {
  gap: var(--space-2);
}

.settings-card-heading {
  display: grid;
  gap: 4px;
}

.settings-card-heading p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.settings-card h2 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
}

.settings-card--compact h2 {
  font-size: 14px;
  line-height: 20px;
}

.settings-handoff-card {
  gap: 8px;
}

.settings-handoff-card p,
.settings-handoff-card h2,
.settings-handoff-card span,
.settings-handoff-card strong {
  margin: 0;
}

.settings-handoff-card p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
}

.settings-handoff-card span {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.settings-handoff-card strong {
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 18px;
}

.field-row {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.field-row span {
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
  line-height: 16px;
}

.field-row input {
  min-width: 0;
  min-height: 38px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.field-row input:focus {
  outline: 0;
}

.field-row small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.settings-toggle-button {
  justify-self: start;
  min-height: 32px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  font-weight: 800;
  cursor: pointer;
}

.settings-toggle-button[aria-pressed="true"] {
  border-color: color-mix(in srgb, var(--color-status-success) 46%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-muted));
  color: var(--color-status-success);
}

.holiday-calendar-row,
.integration-provider-row,
.payment-provider-row,
.security-policy-row,
.working-hours-row {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 12px;
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
}

.holiday-calendar-row {
  grid-template-columns: auto minmax(0, 1fr) auto minmax(120px, auto) auto;
}

.integration-provider-row {
  grid-template-columns: auto minmax(160px, 0.7fr) auto minmax(0, 1.3fr) auto;
}

.payment-provider-row {
  grid-template-columns: auto minmax(150px, 0.7fr) auto minmax(0, 1.3fr) auto;
}

.security-policy-row {
  grid-template-columns: auto minmax(180px, 0.8fr) minmax(0, 1.2fr) auto;
}

.switch {
  width: 32px;
  height: 18px;
  display: flex;
  align-items: center;
  border-radius: var(--radius-pill);
  padding: 2px;
  background: var(--color-border-strong);
}

.switch span {
  width: 14px;
  height: 14px;
  border-radius: var(--radius-pill);
  background: var(--color-surface-elevated);
}

.switch--enabled {
  justify-content: flex-end;
  background: var(--color-status-success);
}

.holiday-calendar-row strong,
.integration-provider-row strong,
.payment-provider-row strong,
.security-policy-row strong,
.working-hours-row strong {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 16px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.holiday-calendar-row small,
.integration-provider-row small,
.payment-provider-row small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 16px;
  white-space: nowrap;
}

.security-policy-row small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 16px;
}

.holiday-calendar-row > span:not(.switch),
.integration-provider-row > span:not(.switch),
.payment-provider-row > span:not(.switch),
.working-hours-row > span:not(.switch) {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
  white-space: nowrap;
}

.holiday-calendar-row button,
.integration-provider-row button,
.payment-provider-row button,
.security-policy-row button,
.working-hours-row button {
  border: 0;
  padding: 0;
  background: transparent;
  color: var(--color-brand-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
  white-space: nowrap;
}

.settings-action-status {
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

.settings-local-action-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.settings-local-action-card p,
.settings-local-action-card h2,
.settings-local-action-card span,
.settings-local-action-card small {
  margin: 0;
}

.settings-local-action-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.settings-local-action-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  font-weight: 900;
  line-height: 20px;
}

.settings-local-action-card span,
.settings-local-action-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

@media (max-width: 980px) {
  .system-settings-page {
    grid-template-columns: minmax(0, 1fr);
  }

  .settings-sections {
    min-height: 0;
  }
}

@media (max-width: 640px) {
  .settings-sections,
  .settings-card {
    border-radius: 10px;
  }

  .settings-card {
    padding: 18px 16px;
  }

  .holiday-calendar-row,
  .integration-provider-row,
  .payment-provider-row,
  .security-policy-row,
  .working-hours-row {
    grid-template-columns: auto minmax(0, 1fr) auto;
  }

  .holiday-calendar-row small,
  .integration-provider-row small,
  .payment-provider-row small,
  .security-policy-row small {
    grid-column: 2 / -1;
  }

  .holiday-calendar-row button,
  .integration-provider-row button,
  .payment-provider-row button,
  .security-policy-row button,
  .working-hours-row button {
    grid-column: 2;
    justify-self: start;
  }
}
</style>
