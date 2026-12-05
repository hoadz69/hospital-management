<script setup lang="ts">
// Trang Cài đặt nền tảng (Owner Platform Settings) bám Figma V3 126:710, nối GET/PUT /api/owner/platform-settings.
import type {
  OwnerPlatformSettings,
  PlatformToggleIntegration
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import {
  createDefaultPlatformSettings,
  ownerOperationsClient,
  type OwnerDataSource
} from "../services/ownerOperationsClient";

const initialDefaults = createDefaultPlatformSettings();

const defaultSubdomainSuffix = ref(initialDefaults.defaultSubdomainSuffix);
const cnameTarget = ref(initialDefaults.cnameTarget);
const txtVerifyPrefix = ref(initialDefaults.txtVerifyPrefix);
const autoSslEnabled = ref(initialDefaults.autoSslEnabled);

const linearAuditDays = ref(initialDefaults.linearAuditDays);
const hipaaArchiveYears = ref(initialDefaults.hipaaArchiveYears);
const maskPiiPayload = ref(initialDefaults.maskPiiPayload);
const requireAuditReason = ref(initialDefaults.requireAuditReason);

const paymentProviders = ref<PlatformToggleIntegration[]>(
  initialDefaults.paymentProviders.map((item) => ({ ...item }))
);
const notificationWorkers = ref<PlatformToggleIntegration[]>(
  initialDefaults.notificationWorkers.map((item) => ({ ...item }))
);

const auditReason = ref("");
const updatedAtUtc = ref<string>(initialDefaults.updatedAtUtc);
const updatedBy = ref<string | null>(initialDefaults.updatedBy);
const lastAuditReason = ref<string | null>(initialDefaults.lastAuditReason);

const dataSource = ref<OwnerDataSource>("api");
const loading = ref(false);
const saving = ref(false);
const feedbackState = ref<{
  title: string;
  description: string;
  tone: "success" | "warning" | "danger" | "info";
} | null>(null);

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Nguồn: API" : "Dữ liệu mẫu offline"
);
const dataSourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

const updatedAtLabel = computed(() => {
  if (!updatedAtUtc.value) {
    return "Chưa đồng bộ";
  }
  const parsed = new Date(updatedAtUtc.value);
  if (Number.isNaN(parsed.getTime())) {
    return updatedAtUtc.value;
  }
  return new Intl.DateTimeFormat("vi-VN", {
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit"
  }).format(parsed);
});

function applySettingsSnapshot(settings: OwnerPlatformSettings) {
  defaultSubdomainSuffix.value = settings.defaultSubdomainSuffix;
  cnameTarget.value = settings.cnameTarget;
  txtVerifyPrefix.value = settings.txtVerifyPrefix;
  autoSslEnabled.value = settings.autoSslEnabled;
  linearAuditDays.value = settings.linearAuditDays;
  hipaaArchiveYears.value = settings.hipaaArchiveYears;
  maskPiiPayload.value = settings.maskPiiPayload;
  requireAuditReason.value = settings.requireAuditReason;
  paymentProviders.value = settings.paymentProviders.map((item) => ({ ...item }));
  notificationWorkers.value = settings.notificationWorkers.map((item) => ({ ...item }));
  updatedAtUtc.value = settings.updatedAtUtc;
  updatedBy.value = settings.updatedBy;
  lastAuditReason.value = settings.lastAuditReason;
}

function validateBeforeSave(): string | null {
  const trimmedReason = auditReason.value.trim();
  if (!trimmedReason) {
    return "Vui lòng nhập lý do kiểm toán (auditReason) trước khi lưu cấu hình nền tảng.";
  }
  if (trimmedReason.length > 500) {
    return "Lý do kiểm toán (auditReason) tối đa 500 ký tự.";
  }

  if (!defaultSubdomainSuffix.value.trim()) {
    return "Hậu tố subdomain mặc định không được để trống.";
  }
  if (!cnameTarget.value.trim()) {
    return "Đích CNAME chuẩn không được để trống.";
  }
  if (!txtVerifyPrefix.value.trim()) {
    return "Tiền tố TXT xác minh không được để trống.";
  }

  if (
    !Number.isInteger(linearAuditDays.value) ||
    linearAuditDays.value < 30 ||
    linearAuditDays.value > 365
  ) {
    return "Thời gian lưu trữ nóng tuyến tính (linearAuditDays) phải là số nguyên từ 30 đến 365 ngày.";
  }

  if (
    !Number.isInteger(hipaaArchiveYears.value) ||
    hipaaArchiveYears.value < 6 ||
    hipaaArchiveYears.value > 10
  ) {
    return "Thời gian lưu trữ lạnh HIPAA (hipaaArchiveYears) phải là số nguyên từ 6 đến 10 năm.";
  }

  return null;
}

async function loadPlatformSettings() {
  loading.value = true;
  try {
    const result = await ownerOperationsClient.getPlatformSettings();
    dataSource.value = result.source;
    applySettingsSnapshot(result.data);
    if (result.source === "mock" && result.errorMessage) {
      feedbackState.value = {
        title: "Chế độ offline · chưa kết nối API cấu hình",
        description: result.errorMessage,
        tone: "warning"
      };
    }
  } catch (error) {
    dataSource.value = "mock";
    feedbackState.value = {
      title: "Chế độ offline · chưa tải được cấu hình từ server",
      description:
        error instanceof Error ? error.message : "Không thể kết nối GET /api/owner/platform-settings.",
      tone: "warning"
    };
  } finally {
    loading.value = false;
  }
}

async function savePlatformSettings() {
  const validationError = validateBeforeSave();
  if (validationError) {
    feedbackState.value = {
      title: "Dữ liệu cấu hình chưa hợp lệ",
      description: validationError,
      tone: "danger"
    };
    return;
  }

  saving.value = true;
  try {
    const result = await ownerOperationsClient.updatePlatformSettings({
      defaultSubdomainSuffix: defaultSubdomainSuffix.value.trim().toLowerCase(),
      cnameTarget: cnameTarget.value.trim().toLowerCase(),
      txtVerifyPrefix: txtVerifyPrefix.value.trim().toLowerCase(),
      autoSslEnabled: autoSslEnabled.value,
      linearAuditDays: linearAuditDays.value,
      hipaaArchiveYears: hipaaArchiveYears.value,
      maskPiiPayload: maskPiiPayload.value,
      requireAuditReason: requireAuditReason.value,
      paymentProviders: paymentProviders.value.map((item) => ({ ...item })),
      notificationWorkers: notificationWorkers.value.map((item) => ({ ...item })),
      auditReason: auditReason.value.trim()
    });

    dataSource.value = result.source;
    applySettingsSnapshot(result.data);

    if (result.source === "api") {
      auditReason.value = "";
      feedbackState.value = {
        title: "Đã lưu cài đặt nền tảng lên server",
        description: `Cấu hình (*.${result.data.defaultSubdomainSuffix}, ${result.data.linearAuditDays} ngày Linear / ${result.data.hipaaArchiveYears} năm HIPAA) đã được lưu và ghi nhận vào nhật ký kiểm toán platform.`,
        tone: "success"
      };
    } else {
      feedbackState.value = {
        title: "Chế độ offline · chưa lưu lên server",
        description: result.errorMessage
          ? `Không thể gọi PUT /api/owner/platform-settings (${result.errorMessage}). Thay đổi hiện chỉ giữ tạm trên trình duyệt.`
          : "Đang chạy ở chế độ dữ liệu mẫu offline. Thay đổi chỉ giữ tạm trên trình duyệt, chưa lưu lên server.",
        tone: "warning"
      };
    }
  } catch (error) {
    feedbackState.value = {
      title: "Chế độ offline · chưa lưu lên server",
      description:
        error instanceof Error
          ? error.message
          : "Lỗi khi gửi PUT /api/owner/platform-settings.",
      tone: "warning"
    };
  } finally {
    saving.value = false;
  }
}

function resetDefaults() {
  const defaults = createDefaultPlatformSettings();
  applySettingsSnapshot(defaults);
  feedbackState.value = {
    title: "Đã khôi phục giá trị mặc định trên biểu mẫu",
    description:
      "Các trường đã trở về cấu hình mặc định chuẩn. Nhập lý do kiểm toán và nhấn 'Lưu cài đặt nền tảng' để áp dụng lên server.",
    tone: "info"
  };
}

onMounted(() => {
  void loadPlatformSettings();
});
</script>

<template>
  <div class="settings-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Owner Admin · Figma V3 126:710</p>
        <h2>Cài đặt nền tảng Clinic SaaS</h2>
        <p class="heading-copy">
          Quản trị cấu hình subdomain mặc định, chính sách lưu trữ nhật ký kiểm toán 90 ngày Linear / 6 năm HIPAA và công tắc vận hành provider-free an toàn.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton
          :label="loading ? 'Đang tải...' : 'Tải lại'"
          variant="secondary"
          :disabled="loading || saving"
          @click="loadPlatformSettings"
        />
        <AppButton
          label="Khôi phục mặc định"
          variant="secondary"
          :disabled="saving"
          @click="resetDefaults"
        />
        <AppButton
          :label="saving ? 'Đang lưu...' : 'Lưu cài đặt nền tảng'"
          :disabled="loading || saving"
          @click="savePlatformSettings"
        />
      </div>
    </section>

    <StatePanel
      title="Đang vận hành ở chế độ Provider-Free an toàn"
      description="Mọi cổng thanh toán và worker gửi SMS/Email/ZNS bên thứ ba đều chạy qua lớp outbox/mock an toàn. Không có secret, API key hay thông tin kết nối thật nào được lưu trên trình duyệt."
      tone="info"
    />

    <StatePanel
      v-if="feedbackState"
      :title="feedbackState.title"
      :description="feedbackState.description"
      :tone="feedbackState.tone"
    />

    <AppCard class="audit-save-bar">
      <div class="audit-save-grid">
        <label class="field">
          <span>Lý do kiểm toán (auditReason) *</span>
          <input
            v-model="auditReason"
            type="text"
            maxlength="500"
            class="text-input"
            placeholder="Ví dụ: Điều chỉnh chính sách lưu trữ audit và bật worker nhắc lịch"
            aria-label="Lý do kiểm toán"
          />
          <small>Bắt buộc ghi nhận vào platform audit log mỗi lần cập nhật cài đặt nền tảng.</small>
        </label>

        <div class="audit-meta-summary">
          <div>
            <span>Cập nhật gần nhất</span>
            <strong>{{ updatedAtLabel }}</strong>
          </div>
          <div>
            <span>Người thực hiện</span>
            <strong>{{ updatedBy ?? "Mặc định hệ thống" }}</strong>
          </div>
          <div>
            <span>Lý do gần nhất</span>
            <strong>{{ lastAuditReason ?? "Chưa có thay đổi" }}</strong>
          </div>
        </div>
      </div>
    </AppCard>

    <div class="settings-grid">
      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Subdomain & Tên miền mặc định</h3>
            <p>Áp dụng khi Owner khởi tạo phòng khám mới qua Onboarding Wizard.</p>
          </div>
          <StatusPill label="DNS Automation" tone="info" />
        </div>

        <div class="form-grid">
          <label class="field">
            <span>Hậu tố subdomain mặc định</span>
            <input v-model="defaultSubdomainSuffix" type="text" class="text-input" />
            <small>Ví dụ: <code>ten-phong-kham.{{ defaultSubdomainSuffix }}</code></small>
          </label>

          <label class="field">
            <span>Đích CNAME chuẩn</span>
            <input v-model="cnameTarget" type="text" class="text-input" />
            <small>Mọi custom domain trỏ về edge gateway này.</small>
          </label>

          <label class="field">
            <span>Tiền tố TXT xác minh</span>
            <input v-model="txtVerifyPrefix" type="text" class="text-input" />
            <small>Bản ghi mẫu: <code>{{ txtVerifyPrefix }}.domain.com</code></small>
          </label>

          <label class="toggle-row">
            <div>
              <strong>Tự động cấp chứng chỉ SSL Let's Encrypt</strong>
              <small>Tự động khởi chạy ACME challenge ngay sau khi DNS đạt trạng thái verified.</small>
            </div>
            <input v-model="autoSslEnabled" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>

      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Chính sách lưu trữ Audit & Tuân thủ</h3>
            <p>Phân tầng lưu trữ nóng cho vận hành và lưu trữ lạnh cho dữ liệu y tế PII.</p>
          </div>
          <StatusPill :label="`${linearAuditDays}d Linear · ${hipaaArchiveYears}y HIPAA`" tone="success" />
        </div>

        <div class="form-grid">
          <label class="field">
            <span>Lưu trữ nóng tuyến tính (Linear - ngày)</span>
            <input v-model.number="linearAuditDays" type="number" min="30" max="365" class="text-input" />
            <small>Hợp lệ: 30 đến 365 ngày truy vấn nhanh trên bảng audit cross-tenant.</small>
          </label>

          <label class="field">
            <span>Lưu trữ lạnh tuân thủ HIPAA (năm)</span>
            <input v-model.number="hipaaArchiveYears" type="number" min="6" max="10" class="text-input" />
            <small>Hợp lệ: 6 đến 10 năm WORM mã hóa cho sự kiện truy cập hồ sơ bệnh nhân & hoàn tiền.</small>
          </label>

          <label class="toggle-row">
            <div>
              <strong>Che dữ liệu PII mặc định trong JSON Payload</strong>
              <small>Tự động ẩn email, CCCD, số thẻ và token trước khi hiển thị cho quản trị viên.</small>
            </div>
            <input v-model="maskPiiPayload" type="checkbox" class="toggle-checkbox" />
          </label>

          <label class="toggle-row">
            <div>
              <strong>Bắt buộc nhập lý do kiểm toán (auditReason)</strong>
              <small>Áp dụng cho đổi gói hàng loạt, tạm ngưng tenant và yêu cầu hoàn tiền.</small>
            </div>
            <input v-model="requireAuditReason" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>

      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Provider thanh toán (Payment Gateways)</h3>
            <p>Điều khiển công tắc outbox ở chế độ provider-free an toàn.</p>
          </div>
          <StatusPill label="Provider-free mode" tone="warning" />
        </div>

        <div class="integration-list">
          <label v-for="provider in paymentProviders" :key="provider.id" class="integration-row">
            <div class="integration-info">
              <div class="integration-title">
                <strong>{{ provider.name }}</strong>
                <StatusPill :label="provider.enabled ? 'Đang bật (An toàn)' : 'Đang tắt'" :tone="provider.enabled ? 'success' : 'neutral'" />
              </div>
              <small>{{ provider.channel }} · {{ provider.modeNote }}</small>
            </div>
            <input v-model="provider.enabled" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>

      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Worker thông báo (Notification Workers)</h3>
            <p>Quản lý hàng đợi nhắc lịch, hóa đơn và thông báo realtime.</p>
          </div>
          <StatusPill label="Provider-free mode" tone="warning" />
        </div>

        <div class="integration-list">
          <label v-for="worker in notificationWorkers" :key="worker.id" class="integration-row">
            <div class="integration-info">
              <div class="integration-title">
                <strong>{{ worker.name }}</strong>
                <StatusPill :label="worker.enabled ? 'Đang chạy' : 'Tạm tắt'" :tone="worker.enabled ? 'success' : 'neutral'" />
              </div>
              <small>{{ worker.channel }} · {{ worker.modeNote }}</small>
            </div>
            <input v-model="worker.enabled" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>
    </div>
  </div>
</template>

<style scoped>
.settings-page {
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
.card-head h3,
.card-head p {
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
  gap: var(--space-2);
  flex-wrap: wrap;
}

.audit-save-grid {
  display: grid;
  grid-template-columns: minmax(280px, 1.3fr) minmax(280px, 1fr);
  gap: var(--space-4);
  align-items: center;
}

.audit-meta-summary {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-2);
}

.audit-meta-summary div {
  padding: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
}

.audit-meta-summary span,
.audit-meta-summary strong {
  display: block;
}

.audit-meta-summary span {
  font-size: 11px;
  color: var(--color-text-muted);
}

.audit-meta-summary strong {
  margin-top: 4px;
  font-size: 12px;
  color: var(--color-text-primary);
  word-break: break-word;
}

.settings-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: var(--space-4);
}

.setting-card {
  display: grid;
  align-content: start;
  gap: var(--space-4);
}

.card-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-3);
}

.card-head h3 {
  font-size: 17px;
  color: var(--color-text-primary);
}

.card-head p {
  margin-top: 4px;
  font-size: 12px;
  color: var(--color-text-secondary);
}

.form-grid,
.integration-list {
  display: grid;
  gap: var(--space-3);
}

.field {
  display: grid;
  gap: 6px;
}

.field span {
  font-size: 12px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.field small {
  font-size: 11px;
  color: var(--color-text-secondary);
}

.field code {
  font-family: var(--font-family-mono);
  color: var(--color-brand-primary);
}

.text-input {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.toggle-row,
.integration-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  padding: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
  cursor: pointer;
}

.toggle-row strong,
.toggle-row small,
.integration-info small {
  display: block;
}

.toggle-row strong,
.integration-title strong {
  font-size: 13px;
  color: var(--color-text-primary);
}

.toggle-row small,
.integration-info small {
  margin-top: 3px;
  font-size: 11px;
  line-height: 16px;
  color: var(--color-text-secondary);
}

.integration-info {
  min-width: 0;
}

.integration-title {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.toggle-checkbox {
  width: 18px;
  height: 18px;
  accent-color: var(--color-brand-primary);
  flex-shrink: 0;
  cursor: pointer;
}

@media (max-width: 1080px) {
  .settings-grid,
  .audit-save-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .audit-meta-summary {
    grid-template-columns: 1fr;
  }
}
</style>
