<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import {
  AlertCircle,
  ArrowRight,
  BellRing,
  CheckCircle2,
  FilePenLine,
  Save
} from "lucide-vue-next";
import type {
  AnalyticsTrackerSettings,
  ClinicInfoSettings,
  HolidayCalendarEntry,
  IntegrationToggle,
  PaymentProviderToggle,
  SecurityPolicyToggle,
  WorkingHoursDay
} from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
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
const showAuditReasonField = ref(false);
const auditReason = ref("");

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

function formatUpdatedByLabel(raw?: string | null): string {
  if (!raw) {
    return "Quản trị viên phòng khám";
  }
  const normalized = raw.trim().toLowerCase();
  if (normalized === "system" || normalized.startsWith("system.")) {
    return "Hệ thống khởi tạo";
  }
  if (normalized === "clinic-admin" || normalized === "admin") {
    return "Quản trị viên phòng khám";
  }
  return raw;
}

function formatDateTimeVi(value: string | number): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return String(value);
  }
  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  const hh = String(date.getHours()).padStart(2, "0");
  const min = String(date.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
}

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
      lastUpdatedMeta.value = `Cập nhật gần nhất: ${formatDateTimeVi(s.updatedAtUtc)} · ${formatUpdatedByLabel(s.updatedBy)}`;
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

  const finalReason = auditReason.value.trim() || "Cập nhật cài đặt vận hành phòng khám";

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
      auditReason: finalReason,
      updatedBy: "clinic-admin"
    });

    dataSource.value = saved.source;
    lastUpdatedMeta.value = `Cập nhật gần nhất: ${formatDateTimeVi(saved.items.updatedAtUtc || Date.now())} · ${formatUpdatedByLabel(saved.items.updatedBy || "clinic-admin")}`;
    settingsActionStatus.value = "Đã lưu thay đổi cài đặt hệ thống thành công.";
    auditReason.value = "";
    showAuditReasonField.value = false;
  } catch (error) {
    settingsActionError.value = error instanceof Error ? error.message : "Không lưu được cài đặt hệ thống.";
  } finally {
    saving.value = false;
  }
}
</script>

<template>
  <section class="system-settings-page">
    <!-- Thanh danh mục cài đặt (Sidebar trái trên Desktop, Chip cuộn ngang 1 hàng trên Mobile <= 980px) -->
    <aside class="settings-nav-column" aria-label="Danh mục cài đặt hệ thống">
      <div class="settings-sections-scroll">
        <div class="settings-sections">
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
        </div>
      </div>

      <!-- Thẻ lối tắt nổi bật Cài đặt kênh thông báo (Desktop) -->
      <RouterLink to="/settings/notifications" class="shortcut-card shortcut-card--sidebar">
        <span class="shortcut-icon" aria-hidden="true">
          <BellRing :size="18" />
        </span>
        <div class="shortcut-copy">
          <strong>Cài đặt kênh thông báo</strong>
          <span>Ma trận Trong hệ thống, Email, SMS, Zalo OA & khung giờ yên lặng</span>
        </div>
        <ArrowRight :size="16" class="shortcut-arrow" aria-hidden="true" />
      </RouterLink>
    </aside>

    <!-- Vùng nội dung chính -->
    <div class="settings-content">
      <p v-if="settingsActionError" class="settings-banner settings-banner--error" role="alert">
        <AlertCircle :size="16" aria-hidden="true" />
        <span>{{ settingsActionError }}</span>
      </p>
      <p
        v-else-if="settingsActionStatus"
        class="settings-banner settings-banner--success"
        role="status"
        aria-live="polite"
      >
        <CheckCircle2 :size="16" aria-hidden="true" />
        <span>{{ settingsActionStatus }}</span>
      </p>

      <StatePanel
        v-if="loading"
        title="Đang tải cài đặt hệ thống..."
        description="Đang đồng bộ cấu hình vận hành của phòng khám."
        tone="loading"
        busy
      />

      <StatePanel
        v-else-if="errorMessage"
        title="Không tải được cài đặt hệ thống"
        :description="errorMessage"
        tone="danger"
      />

      <section v-else class="settings-main-card" aria-labelledby="active-settings-title">
        <!-- 1 Header duy nhất (KHÔNG lặp tiêu đề & KHÔNG lặp nút Lưu) -->
        <header class="card-unified-header">
          <div class="card-header-copy">
            <h2 id="active-settings-title">{{ selectedSectionContent.title }}</h2>
            <p class="card-header-desc">{{ selectedSectionContent.helper }}</p>
            <span v-if="lastUpdatedMeta" class="card-updated-meta">{{ lastUpdatedMeta }}</span>
          </div>
        </header>

        <!-- BODY THEO MỤC ĐANG CHỌN -->
        <div class="card-section-body">
          <!-- 1. THÔNG TIN PHÒNG KHÁM (Form 2 cột thoáng) -->
          <div v-if="selectedSectionContent.kind === 'clinic-info'" class="clinic-info-grid">
            <label class="field-row field-row--full">
              <span>Tên phòng khám <em class="req">*</em></span>
              <input v-model="clinicInfo.clinicName" type="text" placeholder="Phòng Khám Chuyên Khoa Mắt Ánh Sáng" />
            </label>
            <label class="field-row">
              <span>Mã số doanh nghiệp</span>
              <input v-model="clinicInfo.taxCode" type="text" placeholder="0314123456" />
            </label>
            <label class="field-row">
              <span>Giấy phép hoạt động</span>
              <input v-model="clinicInfo.licenseNumber" type="text" placeholder="Số giấy phép Sở Y tế" />
            </label>
            <label class="field-row field-row--full">
              <span>Địa chỉ chính <em class="req">*</em></span>
              <input v-model="clinicInfo.address" type="text" placeholder="268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh" />
            </label>
            <label class="field-row">
              <span>Hotline</span>
              <input v-model="clinicInfo.hotline" type="text" placeholder="1900 8668" />
            </label>
            <label class="field-row">
              <span>Email liên hệ</span>
              <input v-model="clinicInfo.contactEmail" type="email" placeholder="lienhe@thucphamthuytrang.site" />
            </label>
          </div>

          <!-- 2. GIỜ LÀM VIỆC -->
          <div v-else-if="selectedSectionContent.kind === 'working-hours'" class="toggle-list">
            <article v-for="row in workingHours" :key="row.id" class="toggle-item-row toggle-item-row--hours">
              <div class="toggle-item-lead">
                <button
                  type="button"
                  role="switch"
                  class="switch-control"
                  :class="{ 'switch-control--enabled': row.enabled }"
                  :aria-checked="row.enabled"
                  :aria-label="`Bật hoặc tắt lịch làm việc ${row.label}`"
                  @click="row.enabled = !row.enabled"
                >
                  <span class="switch-thumb"></span>
                </button>
                <strong>{{ row.label }}</strong>
              </div>

              <input
                v-model="row.hours"
                type="text"
                class="inline-row-input"
                :aria-label="`Giờ làm việc ${row.label}`"
              />

              <span class="state-badge" :class="row.enabled ? 'state-badge--on' : 'state-badge--off'">
                {{ row.enabled ? "Đang bật" : "Đang tắt" }}
              </span>
            </article>
          </div>

          <!-- 3. LỊCH NGHỈ LỄ -->
          <div v-else-if="selectedSectionContent.kind === 'holiday-calendar'" class="toggle-list">
            <article v-for="row in holidayCalendar" :key="row.id" class="toggle-item-row toggle-item-row--holiday">
              <div class="toggle-item-lead">
                <button
                  type="button"
                  role="switch"
                  class="switch-control"
                  :class="{ 'switch-control--enabled': row.enabled }"
                  :aria-checked="row.enabled"
                  :aria-label="`Bật hoặc tắt lịch nghỉ ${row.label}`"
                  @click="row.enabled = !row.enabled"
                >
                  <span class="switch-thumb"></span>
                </button>
                <strong>{{ row.label }}</strong>
              </div>

              <input
                v-model="row.dateRange"
                type="text"
                class="inline-row-input"
                :aria-label="`Khoảng ngày ${row.label}`"
              />
              <input
                v-model="row.staffing"
                type="text"
                class="inline-row-input"
                :aria-label="`Nhân sự trực ${row.label}`"
              />

              <span class="state-badge" :class="row.enabled ? 'state-badge--on' : 'state-badge--off'">
                {{ row.enabled ? "Đang bật" : "Đang tắt" }}
              </span>
            </article>
          </div>

          <!-- 4. MÃ ĐO LƯỜNG THỐNG KÊ -->
          <div v-else-if="selectedSectionContent.kind === 'analytics-tracker'" class="analytics-stack">
            <div class="clinic-info-grid">
              <label class="field-row">
                <span>Mã đo lường Google Analytics (GA4)</span>
                <input v-model="analyticsTracker.gaMeasurementId" type="text" placeholder="G-XXXXXXXXXX" />
              </label>
              <label class="field-row">
                <span>Mã theo dõi Facebook Pixel</span>
                <input v-model="analyticsTracker.fbPixelId" type="text" placeholder="Tùy chọn" />
              </label>
            </div>

            <div class="toggle-list">
              <article class="toggle-item-row toggle-item-row--policy">
                <div class="toggle-policy-copy">
                  <strong>Hiển thị thông báo đồng ý cookie</strong>
                  <small>Chỉ kích hoạt mã đo lường truy cập sau khi người dùng xác nhận đồng ý cookie.</small>
                </div>
                <div class="toggle-right-controls">
                  <span
                    class="state-badge"
                    :class="analyticsTracker.consentBannerEnabled ? 'state-badge--on' : 'state-badge--off'"
                  >
                    {{ analyticsTracker.consentBannerEnabled ? "Đang bật" : "Đang tắt" }}
                  </span>
                  <button
                    type="button"
                    role="switch"
                    class="switch-control"
                    :class="{ 'switch-control--enabled': analyticsTracker.consentBannerEnabled }"
                    :aria-checked="analyticsTracker.consentBannerEnabled"
                    aria-label="Hiển thị thông báo đồng ý cookie"
                    @click="analyticsTracker.consentBannerEnabled = !analyticsTracker.consentBannerEnabled"
                  >
                    <span class="switch-thumb"></span>
                  </button>
                </div>
              </article>

              <article class="toggle-item-row toggle-item-row--policy">
                <div class="toggle-policy-copy">
                  <strong>Ẩn danh địa chỉ IP truy cập</strong>
                  <small>Tự động che phần cuối địa chỉ IP để tăng cường bảo vệ quyền riêng tư bệnh nhân.</small>
                </div>
                <div class="toggle-right-controls">
                  <span
                    class="state-badge"
                    :class="analyticsTracker.anonymizeIp ? 'state-badge--on' : 'state-badge--off'"
                  >
                    {{ analyticsTracker.anonymizeIp ? "Đang bật" : "Đang tắt" }}
                  </span>
                  <button
                    type="button"
                    role="switch"
                    class="switch-control"
                    :class="{ 'switch-control--enabled': analyticsTracker.anonymizeIp }"
                    :aria-checked="analyticsTracker.anonymizeIp"
                    aria-label="Ẩn danh địa chỉ IP truy cập"
                    @click="analyticsTracker.anonymizeIp = !analyticsTracker.anonymizeIp"
                  >
                    <span class="switch-thumb"></span>
                  </button>
                </div>
              </article>

              <article class="toggle-item-row toggle-item-row--policy">
                <div class="toggle-policy-copy">
                  <strong>Kiểm duyệt trước khi xuất bản</strong>
                  <small>Nhắc rà soát cấu hình theo dõi trước khi xuất bản phiên bản mới của Website phòng khám.</small>
                </div>
                <div class="toggle-right-controls">
                  <span
                    class="state-badge"
                    :class="analyticsTracker.publishValidationRequired ? 'state-badge--on' : 'state-badge--off'"
                  >
                    {{ analyticsTracker.publishValidationRequired ? "Đang bật" : "Đang tắt" }}
                  </span>
                  <button
                    type="button"
                    role="switch"
                    class="switch-control"
                    :class="{ 'switch-control--enabled': Boolean(analyticsTracker.publishValidationRequired) }"
                    :aria-checked="Boolean(analyticsTracker.publishValidationRequired)"
                    aria-label="Kiểm duyệt trước khi xuất bản"
                    @click="analyticsTracker.publishValidationRequired = !analyticsTracker.publishValidationRequired"
                  >
                    <span class="switch-thumb"></span>
                  </button>
                </div>
              </article>
            </div>
          </div>

          <!-- 5. TÍCH HỢP GỬI TIN -->
          <div v-else-if="selectedSectionContent.kind === 'integrations'" class="toggle-list">
            <article v-for="row in integrations" :key="row.id" class="toggle-item-row toggle-item-row--policy">
              <div class="toggle-policy-copy">
                <div class="toggle-title-line">
                  <strong>{{ row.label }}</strong>
                  <span class="channel-chip">{{ row.channel }}</span>
                </div>
                <small>{{ row.helper }}</small>
              </div>
              <div class="toggle-right-controls">
                <span class="state-badge" :class="row.enabled ? 'state-badge--on' : 'state-badge--off'">
                  {{ row.enabled ? "Đang bật" : "Đang tắt" }}
                </span>
                <button
                  type="button"
                  role="switch"
                  class="switch-control"
                  :class="{ 'switch-control--enabled': row.enabled }"
                  :aria-checked="row.enabled"
                  :aria-label="`Bật hoặc tắt tích hợp ${row.label}`"
                  @click="row.enabled = !row.enabled"
                >
                  <span class="switch-thumb"></span>
                </button>
              </div>
            </article>

            <!-- Lối tắt tới Cài đặt kênh thông báo ngay cuối tab Tích hợp -->
            <RouterLink to="/settings/notifications" class="shortcut-card shortcut-card--inline">
              <span class="shortcut-icon" aria-hidden="true">
                <BellRing :size="18" />
              </span>
              <div class="shortcut-copy">
                <strong>Cài đặt kênh thông báo chi tiết</strong>
                <span>Tùy chỉnh ma trận nhận thông báo theo từng sự kiện khám bệnh & khung giờ yên lặng</span>
              </div>
              <ArrowRight :size="16" class="shortcut-arrow" aria-hidden="true" />
            </RouterLink>
          </div>

          <!-- 6. CỔNG THANH TOÁN -->
          <div v-else-if="selectedSectionContent.kind === 'payment-provider'" class="toggle-list">
            <article v-for="row in paymentProviders" :key="row.id" class="toggle-item-row toggle-item-row--policy">
              <div class="toggle-policy-copy">
                <div class="toggle-title-line">
                  <strong>{{ row.label }}</strong>
                  <span class="channel-chip">{{ row.provider }}</span>
                </div>
                <small>{{ row.helper }}</small>
              </div>
              <div class="toggle-right-controls">
                <span class="state-badge" :class="row.enabled ? 'state-badge--on' : 'state-badge--off'">
                  {{ row.enabled ? "Đang bật" : "Đang tắt" }}
                </span>
                <button
                  type="button"
                  role="switch"
                  class="switch-control"
                  :class="{ 'switch-control--enabled': row.enabled }"
                  :aria-checked="row.enabled"
                  :aria-label="`Bật hoặc tắt phương thức ${row.label}`"
                  @click="row.enabled = !row.enabled"
                >
                  <span class="switch-thumb"></span>
                </button>
              </div>
            </article>
          </div>

          <!-- 7. BẢO MẬT & 2FA -->
          <div v-else-if="selectedSectionContent.kind === 'security-2fa'" class="toggle-list">
            <article v-for="row in securityPolicies" :key="row.id" class="toggle-item-row toggle-item-row--policy">
              <div class="toggle-policy-copy">
                <strong>{{ row.label }}</strong>
                <small>{{ row.description }}</small>
              </div>
              <div class="toggle-right-controls">
                <span class="state-badge" :class="row.enabled ? 'state-badge--on' : 'state-badge--off'">
                  {{ row.enabled ? "Đang bật" : "Đang tắt" }}
                </span>
                <button
                  type="button"
                  role="switch"
                  class="switch-control"
                  :class="{ 'switch-control--enabled': row.enabled }"
                  :aria-checked="row.enabled"
                  :aria-label="row.label"
                  @click="row.enabled = !row.enabled"
                >
                  <span class="switch-thumb"></span>
                </button>
              </div>
            </article>
          </div>

          <!-- FALLBACK HANDOFF -->
          <div v-else class="handoff-box">
            <p>{{ selectedSectionContent.helper }}</p>
            <strong>{{ selectedSectionContent.nextScope }}</strong>
          </div>
        </div>

        <!-- CHÂN CARD: Nút tùy chọn "+ Thêm ghi chú thay đổi" + Nút Lưu thay đổi -->
        <footer class="card-footer-bar">
          <div class="audit-note-area">
            <button
              v-if="!showAuditReasonField"
              type="button"
              class="btn-add-note"
              @click="showAuditReasonField = true"
            >
              <FilePenLine :size="14" aria-hidden="true" />
              <span>+ Thêm ghi chú thay đổi</span>
            </button>

            <label v-else class="audit-note-field">
              <span>Ghi chú lý do cập nhật (tùy chọn)</span>
              <input
                v-model="auditReason"
                type="text"
                placeholder="Ví dụ: Cập nhật hotline và giờ làm việc dịp cuối năm..."
              />
            </label>
          </div>

          <button
            type="button"
            class="btn-save-primary"
            :disabled="loading || saving"
            @click="saveSettings"
          >
            <Save :size="15" aria-hidden="true" />
            <span>{{ saving ? "Đang lưu..." : "Lưu thay đổi" }}</span>
          </button>
        </footer>
      </section>

      <!-- Thẻ lối tắt Cài đặt kênh thông báo hiển thị riêng cho Mobile (<= 980px) -->
      <RouterLink to="/settings/notifications" class="shortcut-card shortcut-card--mobile">
        <span class="shortcut-icon" aria-hidden="true">
          <BellRing :size="18" />
        </span>
        <div class="shortcut-copy">
          <strong>Cài đặt kênh thông báo</strong>
          <span>Ma trận Trong hệ thống, Email, SMS, Zalo OA & khung giờ yên lặng</span>
        </div>
        <ArrowRight :size="16" class="shortcut-arrow" aria-hidden="true" />
      </RouterLink>
    </div>
  </section>
</template>

<style scoped>
.system-settings-page {
  min-width: 0;
  max-width: 100%;
  display: grid;
  grid-template-columns: 268px minmax(0, 1fr);
  align-items: start;
  gap: 18px;
}

.settings-nav-column {
  min-width: 0;
  display: grid;
  gap: 12px;
}

.settings-sections-scroll {
  min-width: 0;
}

.settings-sections {
  display: grid;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 12px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.settings-section-item {
  min-width: 0;
  min-height: 38px;
  display: flex;
  align-items: center;
  border: 0;
  border-radius: 10px;
  padding: 0 12px;
  background: transparent;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  text-align: left;
  text-decoration: none;
  cursor: pointer;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  transition: background-color 140ms ease, color 140ms ease;
}

.settings-section-item:hover:not(.settings-section-item--active) {
  background: #F8FAFC;
  color: #0F172A;
}

.settings-section-item--active {
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.shortcut-card {
  display: flex;
  align-items: center;
  gap: 12px;
  border: 1px solid #99F6E4;
  border-radius: 14px;
  padding: 13px 14px;
  background: #F0FDFA;
  color: #0F172A;
  text-decoration: none;
  transition: border-color 140ms ease, background-color 140ms ease, transform 140ms ease;
}

.shortcut-card:hover {
  border-color: #0D9488;
  background: #E6FBF7;
}

.shortcut-icon {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: #0D9488;
  color: #FFFFFF;
}

.shortcut-copy {
  min-width: 0;
  flex: 1 1 auto;
  display: grid;
  gap: 2px;
}

.shortcut-copy strong {
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
}

.shortcut-copy span {
  color: #475569;
  font-size: 11.5px;
  line-height: 16px;
}

.shortcut-arrow {
  flex: 0 0 auto;
  color: #0D9488;
}

.shortcut-card--inline {
  margin-top: 6px;
}

.shortcut-card--mobile {
  display: none;
}

.settings-content {
  min-width: 0;
  display: grid;
  gap: 14px;
}

.settings-banner {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border-radius: 12px;
  padding: 11px 14px;
  font-size: 13px;
  font-weight: 600;
  line-height: 19px;
}

.settings-banner--success {
  border: 1px solid #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.settings-banner--error {
  border: 1px solid #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

.settings-main-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.card-unified-header {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  padding: 20px 24px;
  border-bottom: 1px solid #E2E8F0;
}

.card-header-copy {
  min-width: 0;
  flex: 1 1 280px;
  display: grid;
  gap: 4px;
}

.card-header-copy h2 {
  margin: 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 700;
  line-height: 24px;
}

.card-header-desc {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 19px;
}

.card-updated-meta {
  color: #64748B;
  font-size: 12px;
  font-weight: 500;
  margin-top: 2px;
}

.btn-save-primary {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.24);
  transition: filter 140ms ease;
}

.btn-save-primary:hover:not(:disabled) {
  filter: brightness(1.05);
}

.btn-save-primary:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.card-section-body {
  padding: 22px 24px;
}

/* Form 2 cột */
.clinic-info-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.analytics-stack {
  display: grid;
  gap: 18px;
}

.field-row {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.field-row--full {
  grid-column: 1 / -1;
}

.field-row span,
.audit-note-field span {
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
  line-height: 18px;
}

.req {
  color: #DC2626;
  font-style: normal;
}

.field-row input,
.inline-row-input,
.audit-note-field input {
  width: 100%;
  min-width: 0;
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.field-row input:focus,
.inline-row-input:focus,
.audit-note-field input:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.inline-row-input {
  min-height: 36px;
  font-size: 13px;
}

/* Danh sách toggle tương tác */
.toggle-list {
  display: grid;
  gap: 10px;
}

.toggle-item-row {
  min-width: 0;
  display: grid;
  align-items: center;
  gap: 12px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 13px 16px;
  background: #F8FAFC;
}

.toggle-item-row--hours {
  grid-template-columns: minmax(170px, 0.9fr) minmax(160px, 1.2fr) auto;
}

.toggle-item-row--holiday {
  grid-template-columns: minmax(160px, 0.85fr) minmax(120px, 0.75fr) minmax(140px, 1fr) auto;
}

.toggle-item-row--policy {
  grid-template-columns: minmax(0, 1fr) auto;
}

.toggle-item-lead {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.toggle-item-lead strong,
.toggle-policy-copy strong {
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
  line-height: 19px;
}

.toggle-policy-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.toggle-title-line {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.channel-chip {
  border-radius: 999px;
  padding: 2px 8px;
  background: #E2E8F0;
  color: #334155;
  font-size: 11px;
  font-weight: 700;
}

.toggle-policy-copy small {
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.toggle-right-controls {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  flex: 0 0 auto;
}

.state-badge {
  border-radius: 999px;
  padding: 3px 10px;
  font-size: 11.5px;
  font-weight: 700;
  white-space: nowrap;
}

.state-badge--on {
  background: #CCFBF1;
  color: #0F766E;
}

.state-badge--off {
  background: #E2E8F0;
  color: #475569;
}

.switch-control {
  width: 44px;
  height: 24px;
  flex: 0 0 auto;
  display: inline-flex;
  align-items: center;
  border: 0;
  border-radius: 999px;
  padding: 3px;
  background: #CBD5E1;
  cursor: pointer;
  transition: background-color 160ms ease;
}

.switch-control:focus-visible {
  outline: none;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.25);
}

.switch-thumb {
  width: 18px;
  height: 18px;
  border-radius: 999px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.2);
  transform: translateX(0);
  transition: transform 160ms ease;
}

.switch-control--enabled {
  background: #0D9488;
}

.switch-control--enabled .switch-thumb {
  transform: translateX(20px);
}

.handoff-box {
  display: grid;
  gap: 8px;
}

.handoff-box p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
}

.handoff-box strong {
  display: block;
  border-radius: 10px;
  padding: 12px 14px;
  background: #F8FAFC;
  color: #0F172A;
  font-size: 13px;
}

/* Chân card */
.card-footer-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 14px;
  padding: 16px 24px;
  border-top: 1px solid #E2E8F0;
  background: #F8FAFC;
}

.audit-note-area {
  flex: 1 1 320px;
  min-width: 0;
}

.btn-add-note {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px dashed #CBD5E1;
  border-radius: 10px;
  padding: 0 13px;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, color 140ms ease, background-color 140ms ease;
}

.btn-add-note:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.audit-note-field {
  display: grid;
  gap: 6px;
}

@media (max-width: 980px) {
  .system-settings-page {
    grid-template-columns: minmax(0, 1fr);
    gap: 14px;
  }

  .settings-sections-scroll {
    width: 100%;
    max-width: 100%;
    overflow-x: auto;
    scrollbar-width: none;
    -webkit-mask-image: linear-gradient(to right, #000 90%, transparent 100%);
    mask-image: linear-gradient(to right, #000 90%, transparent 100%);
  }

  .settings-sections-scroll::-webkit-scrollbar {
    display: none;
  }

  .settings-sections {
    display: inline-flex;
    flex-wrap: nowrap;
    width: max-content;
    gap: 6px;
    border: 0;
    border-radius: 0;
    padding: 2px 24px 2px 0;
    background: transparent;
    box-shadow: none;
  }

  .settings-section-item {
    min-height: 38px;
    border-radius: 999px;
    padding: 0 14px;
    border: 1px solid #E2E8F0;
    background: #FFFFFF;
  }

  .settings-section-item--active {
    border-color: #0D9488;
    background: #0D9488;
    color: #FFFFFF;
  }

  .shortcut-card--sidebar {
    display: none;
  }

  .shortcut-card--mobile {
    display: flex;
  }
}

@media (max-width: 720px) {
  .clinic-info-grid,
  .toggle-item-row--hours,
  .toggle-item-row--holiday {
    grid-template-columns: minmax(0, 1fr);
  }

  .card-unified-header,
  .card-section-body,
  .card-footer-bar {
    padding: 16px;
  }

  .btn-save-primary {
    width: 100%;
    min-height: 44px;
  }

  .toggle-item-row--policy {
    grid-template-columns: minmax(0, 1fr);
  }

  .toggle-right-controls {
    justify-content: space-between;
    padding-top: 8px;
    border-top: 1px solid #E2E8F0;
  }
}
</style>
