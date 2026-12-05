<script setup lang="ts">
// Trang Cài đặt nền tảng (Owner Platform Settings) bám Figma V3 126:710.
import { AppButton, AppCard, StatePanel, StatusPill } from "@clinic-saas/ui";
import { ref } from "vue";

type ToggleIntegrationItem = {
  id: string;
  name: string;
  channel: string;
  enabled: boolean;
  modeNote: string;
};

const defaultSubdomainSuffix = ref("clinicos.vn");
const cnameTarget = ref("edge.clinicos.vn");
const txtVerifyPrefix = ref("_clinicos");
const autoSslEnabled = ref(true);

const linearAuditDays = ref(90);
const hipaaArchiveYears = ref(6);
const maskPiiPayload = ref(true);
const requireAuditReason = ref(true);

// Danh sách provider thanh toán hoạt động ở chế độ provider-free an toàn (không chứa secret trên FE).
const paymentProviders = ref<ToggleIntegrationItem[]>([
  {
    id: "pay-vnpay",
    name: "VNPay QR / Gateway",
    channel: "Thanh toán nội địa VN",
    enabled: false,
    modeNote: "Chế độ provider-free an toàn (Mock/Outbox) · Chưa nạp secret thật"
  },
  {
    id: "pay-momo",
    name: "Ví MoMo Business",
    channel: "Ví điện tử",
    enabled: false,
    modeNote: "Chế độ provider-free an toàn (Mock/Outbox) · Chưa nạp secret thật"
  },
  {
    id: "pay-vietqr",
    name: "VietQR Napas 24/7",
    channel: "Chuyển khoản đối soát",
    enabled: true,
    modeNote: "Bật mô phỏng đối soát nội bộ provider-free an toàn"
  },
  {
    id: "pay-stripe",
    name: "Stripe Billing (Global)",
    channel: "Thẻ quốc tế SaaS",
    enabled: false,
    modeNote: "Chế độ provider-free an toàn · Chỉ chạy sandbox khi gắn khóa hạ tầng"
  }
]);

// Danh sách worker thông báo chạy ở chế độ provider-free an toàn.
const notificationWorkers = ref<ToggleIntegrationItem[]>([
  {
    id: "notif-email",
    name: "Email Worker (SMTP / SendGrid)",
    channel: "Hóa đơn & xác nhận lịch khám",
    enabled: true,
    modeNote: "Provider-free an toàn · Ghi log outbox, không gửi email thật ra ngoài"
  },
  {
    id: "notif-sms",
    name: "SMS Brandname Worker",
    channel: "OTP & nhắc lịch khám",
    enabled: false,
    modeNote: "Provider-free an toàn · Tắt gửi nhà mạng cho tới khi cấu hình môi trường prod"
  },
  {
    id: "notif-zns",
    name: "Zalo OA ZNS Worker",
    channel: "Chăm sóc khách hàng phòng khám",
    enabled: false,
    modeNote: "Provider-free an toàn · Chờ token OA từ từng tenant"
  },
  {
    id: "notif-realtime",
    name: "SignalR Realtime Worker",
    channel: "Đẩy thông báo nội bộ qua realtime-gateway",
    enabled: true,
    modeNote: "Hoạt động nội bộ qua Redis backplane, không phụ thuộc bên thứ ba"
  }
]);

const saveFeedback = ref<string | null>(null);

function savePlatformSettings() {
  // Chưa có endpoint backend lưu cấu hình nền tảng: thông báo trung thực chỉ giữ trạng thái tạm trên giao diện.
  saveFeedback.value = `Cấu hình (*.${defaultSubdomainSuffix.value}, Audit ${linearAuditDays.value} ngày Linear / ${hipaaArchiveYears.value} năm HIPAA) chỉ áp dụng tạm trên trình duyệt, chưa lưu lên server (chưa có API /api/owner/platform-settings).`;
}

function resetDefaults() {
  defaultSubdomainSuffix.value = "clinicos.vn";
  cnameTarget.value = "edge.clinicos.vn";
  txtVerifyPrefix.value = "_clinicos";
  autoSslEnabled.value = true;
  linearAuditDays.value = 90;
  hipaaArchiveYears.value = 6;
  maskPiiPayload.value = true;
  requireAuditReason.value = true;
  saveFeedback.value =
    "Đã đặt lại giá trị mặc định trên giao diện xem trước, chưa lưu lên server (chưa có API /api/owner/platform-settings).";
}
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
        <StatusPill label="Bản xem trước · dữ liệu mẫu, chưa nối API owner" tone="warning" />
        <AppButton label="Khôi phục mặc định" variant="secondary" @click="resetDefaults" />
        <AppButton label="Áp dụng tạm (chưa nối API)" @click="savePlatformSettings" />
      </div>
    </section>

    <StatePanel
      title="Đang vận hành ở chế độ Provider-Free an toàn"
      description="Mọi cổng thanh toán và worker gửi SMS/Email/ZNS bên thứ ba đều chạy qua lớp outbox/mock an toàn. Không có secret, API key hay thông tin kết nối thật nào được lưu trên trình duyệt."
      tone="info"
    />

    <StatePanel
      v-if="saveFeedback"
      title="Chưa lưu lên server (chưa có API /api/owner/platform-settings)"
      :description="saveFeedback"
      tone="warning"
    />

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
          <StatusPill label="90d Linear · 6y HIPAA" tone="success" />
        </div>

        <div class="form-grid">
          <label class="field">
            <span>Lưu trữ nóng tuyến tính (Linear - ngày)</span>
            <input v-model.number="linearAuditDays" type="number" min="30" max="365" class="text-input" />
            <small>Khuyến nghị: 90 ngày truy vấn nhanh trên bảng audit cross-tenant.</small>
          </label>

          <label class="field">
            <span>Lưu trữ lạnh tuân thủ HIPAA (năm)</span>
            <input v-model.number="hipaaArchiveYears" type="number" min="6" max="10" class="text-input" />
            <small>Tối thiểu 6 năm WORM mã hóa cho sự kiện truy cập hồ sơ bệnh nhân & hoàn tiền.</small>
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
  .settings-grid {
    grid-template-columns: 1fr;
  }
}
</style>
