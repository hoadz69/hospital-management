<script setup lang="ts">
// Trang Cài đặt nền tảng (Owner Platform Settings) bám Figma V3 126:710, nối GET/PUT /api/owner/platform-settings.
import type {
  OwnerPlatformSettings,
  PlatformToggleIntegration
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, StatePanel, StatusPill } from "@clinic-saas/ui";
import { RefreshCw, RotateCcw, Save } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { formatActorLabel, formatFriendlyApiError } from "../services/labels";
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
  dataSource.value === "api" ? "Đã đồng bộ cấu hình" : "Chế độ dữ liệu mẫu"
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
    return "Vui lòng nhập lý do cập nhật cấu hình trước khi lưu.";
  }
  if (trimmedReason.length > 500) {
    return "Lý do cập nhật cấu hình tối đa 500 ký tự.";
  }

  if (!defaultSubdomainSuffix.value.trim()) {
    return "Hậu tố tên miền phụ mặc định không được để trống.";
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
    return "Thời gian lưu trữ tra cứu nhanh phải là số nguyên từ 30 đến 365 ngày.";
  }

  if (
    !Number.isInteger(hipaaArchiveYears.value) ||
    hipaaArchiveYears.value < 6 ||
    hipaaArchiveYears.value > 10
  ) {
    return "Thời gian lưu trữ dài hạn phải là số nguyên từ 6 đến 10 năm.";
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
        title: "Đang dùng cấu hình mặc định tạm thời",
        description: formatFriendlyApiError(
          result.errorMessage,
          "Chưa thể đồng bộ cấu hình hệ thống mới nhất. Đang hiển thị bộ cấu hình mặc định."
        ),
        tone: "warning"
      };
    }
  } catch (error) {
    dataSource.value = "mock";
    feedbackState.value = {
      title: "Chưa tải được cấu hình nền tảng",
      description: formatFriendlyApiError(
        error,
        "Không thể kết nối tới dịch vụ cấu hình nền tảng. Vui lòng thử lại sau."
      ),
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
        title: "Đã lưu cài đặt nền tảng thành công",
        description: `Cấu hình (*.${result.data.defaultSubdomainSuffix}, lưu trữ ${result.data.linearAuditDays} ngày tra cứu nhanh / ${result.data.hipaaArchiveYears} năm lưu trữ dài hạn) đã được cập nhật và ghi nhận vào nhật ký bảo mật.`,
        tone: "success"
      };
    } else {
      feedbackState.value = {
        title: "Chưa lưu được lên hệ thống",
        description: formatFriendlyApiError(
          result.errorMessage,
          "Chưa thể đồng bộ thay đổi cấu hình lên hệ thống. Thay đổi hiện chỉ được giữ tạm trên trình duyệt."
        ),
        tone: "warning"
      };
    }
  } catch (error) {
    feedbackState.value = {
      title: "Không thể lưu cài đặt nền tảng",
      description: formatFriendlyApiError(
        error,
        "Đã xảy ra sự cố khi lưu cấu hình nền tảng. Vui lòng thử lại sau."
      ),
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
      "Các trường đã trở về cấu hình mặc định chuẩn. Nhập lý do thay đổi và nhấn 'Lưu cài đặt nền tảng' để áp dụng toàn hệ thống.",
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
        <p class="eyebrow">Quản trị Nền tảng · Cấu hình hệ thống</p>
        <h2>Cài đặt nền tảng ClinicOS</h2>
        <p class="heading-copy">
          Quản trị cấu hình tên miền phụ mặc định, chính sách lưu trữ nhật ký kiểm toán 90 ngày tra cứu nhanh / 6 năm dài hạn và công tắc kết nối thanh toán, thông báo an toàn.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton
          :label="loading ? 'Đang tải...' : 'Tải lại'"
          variant="secondary"
          :disabled="loading || saving"
          @click="loadPlatformSettings"
        >
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
        <AppButton
          label="Khôi phục mặc định"
          variant="secondary"
          :disabled="saving"
          @click="resetDefaults"
        >
          <template #icon>
            <RotateCcw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
        <AppButton
          :label="saving ? 'Đang lưu...' : 'Lưu cài đặt nền tảng'"
          :disabled="loading || saving"
          @click="savePlatformSettings"
        >
          <template #icon>
            <Save :size="15" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </section>

    <StatePanel
      title="Chế độ bảo vệ an toàn tích hợp ngoài"
      description="Mọi cổng thanh toán và dịch vụ gửi SMS, Email, Zalo ZNS đều chạy qua lớp kiểm soát an toàn. Không có khóa bí mật hay thông tin kết nối nhạy cảm nào được lưu trên trình duyệt."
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
          <span>Lý do thay đổi cấu hình *</span>
          <input
            v-model="auditReason"
            type="text"
            maxlength="500"
            class="text-input"
            placeholder="Ví dụ: Điều chỉnh chính sách lưu trữ nhật ký và bật dịch vụ nhắc lịch"
            aria-label="Lý do thay đổi cấu hình"
          />
          <small>Bắt buộc ghi nhận vào nhật ký bảo mật mỗi lần cập nhật cài đặt nền tảng.</small>
        </label>

        <div class="audit-meta-summary">
          <div>
            <span>Cập nhật gần nhất</span>
            <strong>{{ updatedAtLabel }}</strong>
          </div>
          <div>
            <span>Người thực hiện</span>
            <strong>{{ formatActorLabel(updatedBy) }}</strong>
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
            <h3>Tên miền phụ &amp; Định tuyến mặc định</h3>
            <p>Áp dụng tự động khi khởi tạo phòng khám mới trên nền tảng.</p>
          </div>
          <StatusPill label="Tự động hóa DNS" tone="info" />
        </div>

        <div class="form-grid">
          <label class="field">
            <span>Hậu tố tên miền phụ mặc định</span>
            <input v-model="defaultSubdomainSuffix" type="text" class="text-input" />
            <small>Ví dụ: <code>ten-phong-kham.{{ defaultSubdomainSuffix }}</code></small>
          </label>

          <label class="field">
            <span>Đích CNAME chuẩn</span>
            <input v-model="cnameTarget" type="text" class="text-input" />
            <small>Mọi tên miền riêng của phòng khám sẽ trỏ về máy chủ cổng này.</small>
          </label>

          <label class="field">
            <span>Tiền tố TXT xác minh</span>
            <input v-model="txtVerifyPrefix" type="text" class="text-input" />
            <small>Bản ghi mẫu: <code>{{ txtVerifyPrefix }}.tenmien.vn</code></small>
          </label>

          <label class="toggle-row">
            <div>
              <strong>Tự động cấp chứng chỉ SSL</strong>
              <small>Tự động khởi chạy xác thực và cấp chứng chỉ ngay sau khi bản ghi DNS hợp lệ.</small>
            </div>
            <input v-model="autoSslEnabled" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>

      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Chính sách lưu trữ Nhật ký &amp; Tuân thủ</h3>
            <p>Phân tầng lưu trữ tra cứu nhanh cho vận hành và lưu trữ dài hạn cho hồ sơ y tế.</p>
          </div>
          <StatusPill :label="`${linearAuditDays} ngày · ${hipaaArchiveYears} năm`" tone="success" />
        </div>

        <div class="form-grid">
          <label class="field">
            <span>Lưu trữ tra cứu nhanh (ngày)</span>
            <input v-model.number="linearAuditDays" type="number" min="30" max="365" class="text-input" />
            <small>Hợp lệ: từ 30 đến 365 ngày truy vấn nhanh trên bảng nhật ký bảo mật.</small>
          </label>

          <label class="field">
            <span>Lưu trữ dài hạn tuân thủ y tế (năm)</span>
            <input v-model.number="hipaaArchiveYears" type="number" min="6" max="10" class="text-input" />
            <small>Hợp lệ: từ 6 đến 10 năm mã hóa chống sửa cho sự kiện hồ sơ bệnh nhân &amp; hoàn tiền.</small>
          </label>

          <label class="toggle-row">
            <div>
              <strong>Tự động ẩn danh dữ liệu cá nhân trong nhật ký</strong>
              <small>Tự động che email, CCCD, số thẻ và mã phiên trước khi hiển thị cho quản trị viên.</small>
            </div>
            <input v-model="maskPiiPayload" type="checkbox" class="toggle-checkbox" />
          </label>

          <label class="toggle-row">
            <div>
              <strong>Bắt buộc nhập lý do kiểm toán</strong>
              <small>Áp dụng cho đổi gói hàng loạt, tạm ngưng phòng khám và yêu cầu hoàn tiền.</small>
            </div>
            <input v-model="requireAuditReason" type="checkbox" class="toggle-checkbox" />
          </label>
        </div>
      </AppCard>

      <AppCard class="setting-card">
        <div class="card-head">
          <div>
            <h3>Cổng thanh toán tích hợp</h3>
            <p>Điều khiển bật/tắt các kênh thanh toán ở chế độ kiểm soát an toàn.</p>
          </div>
          <StatusPill label="Chế độ an toàn" tone="warning" />
        </div>

        <div class="integration-list">
          <label v-for="provider in paymentProviders" :key="provider.id" class="integration-row">
            <div class="integration-info">
              <div class="integration-title">
                <strong>{{ provider.name }}</strong>
                <StatusPill :label="provider.enabled ? 'Đang bật' : 'Đang tắt'" :tone="provider.enabled ? 'success' : 'neutral'" />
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
            <h3>Dịch vụ gửi thông báo tự động</h3>
            <p>Quản lý hàng đợi nhắc lịch khám, hóa đơn và thông báo thời gian thực.</p>
          </div>
          <StatusPill label="Chế độ an toàn" tone="warning" />
        </div>

        <div class="integration-list">
          <label v-for="worker in notificationWorkers" :key="worker.id" class="integration-row">
            <div class="integration-info">
              <div class="integration-title">
                <strong>{{ worker.name }}</strong>
                <StatusPill :label="worker.enabled ? 'Đang bật' : 'Đang tắt'" :tone="worker.enabled ? 'success' : 'neutral'" />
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
  width: 100%;
  min-width: 0;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.text-input:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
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
