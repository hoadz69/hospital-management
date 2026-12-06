<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import type {
  AnalyticsTrackerSettings,
  ClinicInfoSettings,
  HolidayCalendarEntry,
  IntegrationToggle,
  PaymentProviderToggle,
  SecurityPolicyToggle,
  WorkingHoursDay
} from "@clinic-saas/shared-types";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  buildSystemSettingsSections,
  getSystemSettingsSectionContent,
  type SystemSettingsSection
} from "../components/systemSettingsModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";

const sections = buildSystemSettingsSections();
const selectedSection = ref(sections.find((section) => section.active)?.value ?? sections[0]?.value ?? "clinic-info");

const loading = ref(true);
const saving = ref(false);
const errorMessage = ref("");
const dataSource = ref<ClinicOperationsSource>("mock");
const settingsActionStatus = ref("");
const settingsActionError = ref("");
const lastUpdatedMeta = ref("");
const auditReason = ref("Cập nhật cài đặt vận hành phòng khám");

const clinicInfo = ref<ClinicInfoSettings>({
  clinicName: "",
  taxCode: "",
  licenseNumber: "",
  address: "",
  hotline: "",
  contactEmail: ""
});
const workingHours = ref<WorkingHoursDay[]>([]);
const holidayCalendar = ref<HolidayCalendarEntry[]>([]);
const integrations = ref<IntegrationToggle[]>([]);
const paymentProviders = ref<PaymentProviderToggle[]>([]);
const analyticsTracker = ref<AnalyticsTrackerSettings>({
  gaMeasurementId: "",
  fbPixelId: "",
  consentBannerEnabled: true,
  anonymizeIp: true,
  publishValidationRequired: false
});
const securityPolicies = ref<SecurityPolicyToggle[]>([]);

const selectedSectionContent = computed(() => getSystemSettingsSectionContent(selectedSection.value));
const sourceLabel = computed(() =>
  dataSource.value === "api" ? "Nguồn: PostgreSQL API" : "Dữ liệu mẫu offline"
);
const sourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

function sectionClass(section: SystemSettingsSection) {
  return {
    "settings-section-item": true,
    "settings-section-item--active": selectedSection.value === section.value
  };
}

function selectSection(section: SystemSettingsSection) {
  selectedSection.value = section.value;
  settingsActionError.value = "";
}

async function loadSettings() {
  loading.value = true;
  errorMessage.value = "";
  try {
    const result = await clinicOperationsClient.getSystemSettings();
    const s = result.items;
    dataSource.value = result.source;
    clinicInfo.value = { ...s.clinicInfo };
    workingHours.value = s.workingHours.map((item) => ({ ...item }));
    holidayCalendar.value = s.holidayCalendar.map((item) => ({ ...item }));
    integrations.value = s.integrations.map((item) => ({ ...item }));
    paymentProviders.value = s.paymentProviders.map((item) => ({ ...item }));
    analyticsTracker.value = {
      gaMeasurementId: s.analyticsTracker.gaMeasurementId,
      fbPixelId: s.analyticsTracker.fbPixelId,
      consentBannerEnabled: s.analyticsTracker.consentBannerEnabled,
      anonymizeIp: s.analyticsTracker.anonymizeIp,
      publishValidationRequired: Boolean(s.analyticsTracker.publishValidationRequired)
    };
    securityPolicies.value = s.securityPolicies.map((item) => ({ ...item }));
    if (s.updatedAtUtc) {
      lastUpdatedMeta.value = `Cập nhật gần nhất: ${new Date(s.updatedAtUtc).toLocaleString("vi-VN")}${s.updatedBy ? ` · ${s.updatedBy}` : ""}`;
    }
  } catch (error) {
    errorMessage.value = error instanceof Error ? error.message : "Không tải được cài đặt hệ thống.";
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadSettings();
});

async function saveSettings() {
  settingsActionError.value = "";
  settingsActionStatus.value = "";

  if (!clinicInfo.value.clinicName.trim() || !clinicInfo.value.address.trim()) {
    settingsActionError.value = "Vui lòng nhập đầy đủ Tên phòng khám và Địa chỉ chính.";
    return;
  }

  if (!auditReason.value.trim()) {
    settingsActionError.value = "Vui lòng nhập lý do cập nhật (auditReason) trước khi lưu.";
    return;
  }

  saving.value = true;
  try {
    const saved = await clinicOperationsClient.updateSystemSettings({
      clinicInfo: {
        clinicName: clinicInfo.value.clinicName.trim(),
        taxCode: clinicInfo.value.taxCode.trim(),
        licenseNumber: clinicInfo.value.licenseNumber.trim(),
        address: clinicInfo.value.address.trim(),
        hotline: clinicInfo.value.hotline.trim(),
        contactEmail: clinicInfo.value.contactEmail.trim()
      },
      workingHours: workingHours.value.map((row) => ({
        ...row,
        hours: row.hours.trim()
      })),
      holidayCalendar: holidayCalendar.value.map((row) => ({
        ...row,
        dateRange: row.dateRange.trim(),
        staffing: row.staffing.trim()
      })),
      integrations: integrations.value.map((row) => ({ ...row })),
      paymentProviders: paymentProviders.value.map((row) => ({ ...row })),
      analyticsTracker: {
        gaMeasurementId: analyticsTracker.value.gaMeasurementId.trim(),
        fbPixelId: analyticsTracker.value.fbPixelId.trim(),
        consentBannerEnabled: analyticsTracker.value.consentBannerEnabled,
        anonymizeIp: analyticsTracker.value.anonymizeIp,
        publishValidationRequired: Boolean(analyticsTracker.value.publishValidationRequired)
      },
      securityPolicies: securityPolicies.value.map((row) => ({ ...row })),
      auditReason: auditReason.value.trim(),
      updatedBy: "clinic-admin"
    });

    dataSource.value = saved.source;
    lastUpdatedMeta.value = `Đã lưu lúc ${new Date(saved.items.updatedAtUtc || Date.now()).toLocaleString("vi-VN")}`;
    settingsActionStatus.value =
      saved.source === "api"
        ? "Đã lưu thay đổi cài đặt hệ thống vào PostgreSQL và ghi audit log."
        : "Đã lưu thay đổi trong dữ liệu mẫu offline (API đang ngắt kết nối).";
  } catch (error) {
    settingsActionError.value = error instanceof Error ? error.message : "Không lưu được cài đặt hệ thống.";
  } finally {
    saving.value = false;
  }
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
      <header class="settings-topbar">
        <div class="settings-topbar-meta">
          <StatusPill :label="sourceLabel" :tone="sourceTone" />
          <span v-if="lastUpdatedMeta">{{ lastUpdatedMeta }}</span>
        </div>
        <div class="settings-topbar-actions">
          <input
            v-model="auditReason"
            type="text"
            class="audit-reason-input"
            aria-label="Lý do cập nhật"
            placeholder="Lý do cập nhật (audit)..."
          />
          <AppButton :label="saving ? 'Đang lưu...' : 'Lưu thay đổi'" :disabled="loading || saving" @click="saveSettings" />
        </div>
      </header>

      <p v-if="settingsActionError" class="settings-action-status settings-action-status--error" role="alert">
        {{ settingsActionError }}
      </p>
      <p v-else-if="settingsActionStatus" class="settings-action-status settings-action-status--success" role="status" aria-live="polite">
        {{ settingsActionStatus }}
      </p>

      <StatePanel
        v-if="loading"
        title="Đang tải cài đặt hệ thống"
        description="Đang đọc cấu hình phòng khám từ Tenant Service."
        tone="loading"
        busy
      />

      <StatePanel
        v-else-if="errorMessage"
        title="Không tải được cài đặt hệ thống"
        :description="errorMessage"
        tone="danger"
      />

      <template v-else>
        <section
          v-if="selectedSectionContent.kind === 'clinic-info'"
          class="settings-card"
          aria-labelledby="clinic-info-title"
        >
          <div class="settings-card-heading">
            <h2 id="clinic-info-title">{{ selectedSectionContent.title }}</h2>
            <p>Thông tin định danh phòng khám lưu trực tiếp trong Tenant System Settings.</p>
          </div>

          <label class="field-row">
            <span>Tên phòng khám <strong>*</strong></span>
            <input v-model="clinicInfo.clinicName" type="text" />
          </label>
          <label class="field-row">
            <span>Mã số doanh nghiệp</span>
            <input v-model="clinicInfo.taxCode" type="text" />
          </label>
          <label class="field-row">
            <span>Giấy phép hoạt động</span>
            <input v-model="clinicInfo.licenseNumber" type="text" />
          </label>
          <label class="field-row">
            <span>Địa chỉ chính <strong>*</strong></span>
            <input v-model="clinicInfo.address" type="text" />
          </label>
          <label class="field-row">
            <span>Hotline</span>
            <input v-model="clinicInfo.hotline" type="text" />
          </label>
          <label class="field-row">
            <span>Email liên hệ</span>
            <input v-model="clinicInfo.contactEmail" type="email" />
          </label>
        </section>

        <section
          v-else-if="selectedSectionContent.kind === 'working-hours'"
          class="settings-card settings-card--compact"
          aria-labelledby="working-hours-title"
        >
          <div class="settings-card-heading">
            <h2 id="working-hours-title">{{ selectedSectionContent.title }}</h2>
            <p>Cấu hình khung giờ tiếp nhận bệnh nhân theo ngày trong tuần.</p>
          </div>

          <article v-for="row in workingHours" :key="row.id" class="working-hours-row">
            <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
              <span></span>
            </span>
            <strong>{{ row.label }}</strong>
            <input v-model="row.hours" type="text" class="inline-row-input" :aria-label="`Giờ làm việc ${row.label}`" />
            <button type="button" @click="row.enabled = !row.enabled">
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
            <p>Lịch nghỉ lễ và phân công trực phòng khám.</p>
          </div>

          <article v-for="row in holidayCalendar" :key="row.id" class="holiday-calendar-row">
            <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
              <span></span>
            </span>
            <strong>{{ row.label }}</strong>
            <input v-model="row.dateRange" type="text" class="inline-row-input" :aria-label="`Khoảng ngày ${row.label}`" />
            <input v-model="row.staffing" type="text" class="inline-row-input" :aria-label="`Nhân sự trực ${row.label}`" />
            <button type="button" @click="row.enabled = !row.enabled">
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
            <p>Quản lý mã đo lường công khai (chỉ lưu ID công khai, không lưu secret).</p>
          </div>

          <label class="field-row">
            <span>Google Analytics Measurement ID</span>
            <input v-model="analyticsTracker.gaMeasurementId" type="text" placeholder="G-XXXXXXXXXX" />
          </label>
          <label class="field-row">
            <span>Facebook Pixel ID</span>
            <input v-model="analyticsTracker.fbPixelId" type="text" placeholder="Tùy chọn" />
          </label>
          <div class="field-row">
            <span>Hiển thị Consent Banner</span>
            <button
              type="button"
              class="settings-toggle-button"
              :aria-pressed="analyticsTracker.consentBannerEnabled"
              @click="analyticsTracker.consentBannerEnabled = !analyticsTracker.consentBannerEnabled"
            >
              {{ analyticsTracker.consentBannerEnabled ? "Bật" : "Tắt" }}
            </button>
          </div>
          <div class="field-row">
            <span>Ẩn danh địa chỉ IP (Anonymize IP)</span>
            <button
              type="button"
              class="settings-toggle-button"
              :aria-pressed="analyticsTracker.anonymizeIp"
              @click="analyticsTracker.anonymizeIp = !analyticsTracker.anonymizeIp"
            >
              {{ analyticsTracker.anonymizeIp ? "Bật" : "Tắt" }}
            </button>
          </div>
          <div class="field-row">
            <span>Publish validation</span>
            <button
              type="button"
              class="settings-toggle-button"
              :aria-pressed="Boolean(analyticsTracker.publishValidationRequired)"
              @click="analyticsTracker.publishValidationRequired = !analyticsTracker.publishValidationRequired"
            >
              {{ analyticsTracker.publishValidationRequired ? "Bật" : "Tắt" }}
            </button>
          </div>
        </section>

        <section
          v-else-if="selectedSectionContent.kind === 'integrations'"
          class="settings-card settings-card--compact"
          aria-labelledby="integrations-title"
        >
          <div class="settings-card-heading">
            <h2 id="integrations-title">{{ selectedSectionContent.title }}</h2>
            <p>Bật/tắt kênh tích hợp gửi thông báo. Secret/API token luôn quản lý bảo mật ở server vault, không lưu trên UI.</p>
          </div>

          <article v-for="row in integrations" :key="row.id" class="integration-provider-row">
            <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
              <span></span>
            </span>
            <strong>{{ row.label }}</strong>
            <span>{{ row.channel }}</span>
            <small>{{ row.helper }}</small>
            <button type="button" @click="row.enabled = !row.enabled">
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
            <p>Bật/tắt phương thức thanh toán hiển thị cho phòng khám (không lưu merchant key hay webhook secret).</p>
          </div>

          <article v-for="row in paymentProviders" :key="row.id" class="payment-provider-row">
            <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
              <span></span>
            </span>
            <strong>{{ row.label }}</strong>
            <span>{{ row.provider }}</span>
            <small>{{ row.helper }}</small>
            <button type="button" @click="row.enabled = !row.enabled">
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
            <p>Chính sách bảo mật phiên đăng nhập và 2FA của phòng khám.</p>
          </div>

          <article v-for="row in securityPolicies" :key="row.id" class="security-policy-row">
            <span class="switch" :class="{ 'switch--enabled': row.enabled }" aria-hidden="true">
              <span></span>
            </span>
            <strong>{{ row.label }}</strong>
            <small>{{ row.description }}</small>
            <button type="button" @click="row.enabled = !row.enabled">
              {{ row.enabled ? "Tắt" : "Bật" }}
            </button>
          </article>
        </section>

        <section v-else class="settings-card settings-handoff-card" aria-labelledby="settings-handoff-title">
          <p>Handoff route</p>
          <h2 id="settings-handoff-title">{{ selectedSectionContent.title }}</h2>
          <span>{{ selectedSectionContent.helper }}</span>
          <strong>{{ selectedSectionContent.nextScope }}</strong>
        </section>
      </template>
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
.settings-card,
.settings-topbar {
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

.settings-content {
  min-width: 0;
  display: grid;
  gap: var(--space-4);
}

.settings-topbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: 14px 18px;
}

.settings-topbar-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.settings-topbar-meta span {
  color: var(--color-text-muted);
  font-size: 11px;
}

.settings-topbar-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: var(--space-2);
}

.audit-reason-input {
  min-width: 220px;
  min-height: 34px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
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

.field-row input,
.inline-row-input {
  min-width: 0;
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.inline-row-input {
  min-height: 30px;
  font-size: 12px;
  background: var(--color-surface-elevated);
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
  grid-template-columns: auto minmax(140px, 0.8fr) minmax(140px, 1fr) auto;
  align-items: center;
  gap: 12px;
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
}

.holiday-calendar-row {
  grid-template-columns: auto minmax(120px, 0.7fr) minmax(110px, 0.7fr) minmax(130px, 1fr) auto;
}

.integration-provider-row,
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

.holiday-calendar-row > span:not(.switch),
.integration-provider-row > span:not(.switch),
.payment-provider-row > span:not(.switch),
.integration-provider-row small,
.payment-provider-row small,
.security-policy-row small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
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

.settings-action-status--success {
  border-color: color-mix(in srgb, var(--color-status-success) 38%, var(--color-border-subtle));
  color: var(--color-status-success);
}

.settings-action-status--error {
  border-color: color-mix(in srgb, var(--color-status-danger) 40%, var(--color-border-subtle));
  color: var(--color-status-danger);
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

.settings-handoff-card strong {
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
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
  .holiday-calendar-row,
  .integration-provider-row,
  .payment-provider-row,
  .security-policy-row,
  .working-hours-row {
    grid-template-columns: auto minmax(0, 1fr) auto;
  }
}
</style>
