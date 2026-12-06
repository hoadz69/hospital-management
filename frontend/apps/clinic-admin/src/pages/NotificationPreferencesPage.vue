<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import { ArrowLeft, BellRing, ChevronRight } from "lucide-vue-next";
import {
  createNotificationPreferenceDraft,
  createNotificationTestProbe,
  defaultDigestMode,
  isChannelEnabled,
  notificationDigestOptions,
  notificationPreferenceChannels,
  notificationPreferenceRows,
  quietHoursPreference,
  selectDigestMode,
  toggleNotificationChannel,
  toggleQuietHours,
  type DigestOption,
  type NotificationTestProbe,
  type PreferenceChannel,
  type PreferenceRow
} from "../components/notificationPreferencesModel";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import type {
  TenantNotificationDeliveryOutboxDetailResponse,
  TenantNotificationDeliveryOutboxItem,
  TenantNotificationDeliveryOutboxSummaryResponse,
  TenantNotificationTestProbeResponse
} from "@clinic-saas/shared-types";

const router = useRouter();

const preferenceDraft = ref(
  createNotificationPreferenceDraft(notificationPreferenceRows, quietHoursPreference, defaultDigestMode)
);
const preferenceStatus = ref("");
const preferenceSyncing = ref(false);
const testProbe = ref<NotificationTestProbe | null>(null);
const testProbeHistory = ref<TenantNotificationTestProbeResponse[]>([]);
const deliveryOutboxRows = ref<TenantNotificationDeliveryOutboxItem[]>([]);
const deliveryOutboxSummary = ref<TenantNotificationDeliveryOutboxSummaryResponse | null>(null);
const deliveryOutboxStatusFilter = ref("all");
const deliveryOutboxChannelFilter = ref<"all" | "in-app" | "email" | "sms" | "zalo-oa">("all");
const deliveryOutboxDigestFilter = ref<"all" | "realtime" | "hourly" | "daily-summary">("all");
const deliveryOutboxCreatedWindowFilter = ref<"all" | "last-30-days" | "days-31-90" | "older-than-90-days">("all");
const deliveryOutboxEventFilter = ref("all");
const deliveryOutboxQuietHoursFilter = ref<"all" | "enabled" | "disabled">("all");
const selectedDeliveryOutboxDetail = ref<TenantNotificationDeliveryOutboxDetailResponse | null>(null);
const loadingDeliveryOutboxDetailId = ref<string | null>(null);
const retryingDeliveryOutboxId = ref<string | null>(null);
const cancellingDeliveryOutboxId = ref<string | null>(null);

const deliveryOutboxStatusOptions = [
  { label: "Tất cả trạng thái", value: "all" },
  { label: "Đang chờ gửi", value: "queued-provider-free" },
  { label: "Đang xử lý", value: "claimed" },
  { label: "Gửi thất bại", value: "failed" },
  { label: "Đã gửi", value: "sent" },
  { label: "Đã hủy", value: "cancelled" }
];
const deliveryOutboxChannelOptions = [
  { label: "Tất cả kênh", value: "all" },
  { label: "Trong hệ thống", value: "in-app" },
  { label: "Email", value: "email" },
  { label: "Tin nhắn SMS", value: "sms" },
  { label: "Zalo OA", value: "zalo-oa" }
] as const;
const deliveryOutboxDigestOptions = [
  { label: "Tất cả chế độ", value: "all" },
  { label: "Ngay lập tức", value: "realtime" },
  { label: "Tổng hợp mỗi giờ", value: "hourly" },
  { label: "Báo cáo cuối ngày", value: "daily-summary" }
] as const;
const deliveryOutboxCreatedWindowOptions = [
  { label: "Mọi thời điểm", value: "all" },
  { label: "30 ngày gần nhất", value: "last-30-days" },
  { label: "Từ 31 - 90 ngày", value: "days-31-90" },
  { label: "Hơn 90 ngày trước", value: "older-than-90-days" }
] as const;
const deliveryOutboxEventOptions = [
  { label: "Tất cả sự kiện", value: "all" },
  { label: "Lịch hẹn mới", value: "booking-created" },
  { label: "Hủy lịch hẹn", value: "booking-cancelled" },
  { label: "Thanh toán thành công", value: "payment-received" },
  { label: "Khách vắng mặt", value: "no-show" },
  { label: "Đổi lịch khám", value: "reschedule" },
  { label: "Có kết quả xét nghiệm", value: "lab-result-ready" },
  { label: "Cảnh báo hệ thống", value: "system-alert" }
] as const;
const deliveryOutboxQuietHoursOptions = [
  { label: "Tất cả khung giờ", value: "all" },
  { label: "Trong giờ yên lặng", value: "enabled" },
  { label: "Ngoài giờ yên lặng", value: "disabled" }
] as const;

function goBackToSettings() {
  void router.push("/settings");
}

function formatOutboxStatus(status: string): string {
  switch (status) {
    case "queued-provider-free":
      return "Đang chờ gửi";
    case "claimed":
      return "Đang xử lý";
    case "failed":
      return "Gửi thất bại";
    case "sent":
      return "Đã gửi";
    case "cancelled":
      return "Đã hủy";
    default:
      return status;
  }
}

onMounted(() => {
  void loadNotificationPreferences();
  void loadNotificationTestProbeHistory();
  void loadNotificationDeliveryOutbox();
  void loadNotificationDeliveryOutboxSummary();
});

async function loadNotificationPreferences() {
  try {
    const response = await clinicOperationsClient.listNotificationPreferences(notificationPreferenceRows.length);
    if (response.source !== "api" || response.items.items.length === 0) {
      return;
    }

    const apiRows = new Map(response.items.items.map((item) => [item.eventId, item]));
    preferenceDraft.value = {
      rows: preferenceDraft.value.rows.map((row) => {
        const apiRow = apiRows.get(row.id);
        return apiRow ? { ...row, enabledChannels: apiRow.enabledChannels } : row;
      }),
      quietHours: response.items.quietHours,
      digestMode: response.items.digestMode
    };
  } catch {
    // Giữ cấu hình mặc định nếu chưa tải được từ máy chủ
  }
}

async function loadNotificationTestProbeHistory() {
  try {
    const response = await clinicOperationsClient.listNotificationTestProbes(5);
    testProbeHistory.value = response.items;
  } catch {
    testProbeHistory.value = [];
  }
}

async function loadNotificationDeliveryOutbox() {
  try {
    const response = await clinicOperationsClient.listNotificationDeliveryOutbox({
      limit: 5,
      status: deliveryOutboxStatusFilter.value === "all" ? undefined : deliveryOutboxStatusFilter.value,
      channel: deliveryOutboxChannelFilter.value === "all" ? undefined : deliveryOutboxChannelFilter.value,
      digestMode: deliveryOutboxDigestFilter.value === "all" ? undefined : deliveryOutboxDigestFilter.value,
      createdWindow: deliveryOutboxCreatedWindowFilter.value === "all" ? undefined : deliveryOutboxCreatedWindowFilter.value,
      eventId: deliveryOutboxEventFilter.value === "all" ? undefined : deliveryOutboxEventFilter.value,
      quietHoursState: deliveryOutboxQuietHoursFilter.value === "all" ? undefined : deliveryOutboxQuietHoursFilter.value
    });
    deliveryOutboxRows.value = response.items;
    if (selectedDeliveryOutboxDetail.value && !response.items.some((row) => row.id === selectedDeliveryOutboxDetail.value?.id)) {
      selectedDeliveryOutboxDetail.value = null;
    }
  } catch {
    deliveryOutboxRows.value = [];
    selectedDeliveryOutboxDetail.value = null;
  }
}

async function loadNotificationDeliveryOutboxSummary() {
  try {
    const response = await clinicOperationsClient.getNotificationDeliveryOutboxSummary();
    deliveryOutboxSummary.value = response.items;
  } catch {
    deliveryOutboxSummary.value = null;
  }
}

function canRetryDeliveryOutbox(status: string) {
  return status === "failed";
}

function canCancelDeliveryOutbox(status: string) {
  return status === "queued-provider-free" || status === "failed";
}

function formatProviderPayload(payload: string) {
  try {
    return JSON.stringify(JSON.parse(payload), null, 2);
  } catch {
    return payload;
  }
}

async function viewDeliveryOutboxPayload(row: TenantNotificationDeliveryOutboxItem) {
  loadingDeliveryOutboxDetailId.value = row.id;
  try {
    const response = await clinicOperationsClient.getNotificationDeliveryOutbox(row.id);
    selectedDeliveryOutboxDetail.value = response.items;
  } catch {
    preferenceStatus.value = `Không tải được nội dung chi tiết cho "${row.eventLabel}".`;
  } finally {
    loadingDeliveryOutboxDetailId.value = null;
  }
}

async function retryDeliveryOutbox(row: TenantNotificationDeliveryOutboxItem) {
  retryingDeliveryOutboxId.value = row.id;
  try {
    const response = await clinicOperationsClient.retryNotificationDeliveryOutbox(row.id, {
      requestedBy: "clinic-admin",
      reason: `notification.delivery-outbox.retry.${row.channel}`
    });
    deliveryOutboxRows.value = [
      response.items,
      ...deliveryOutboxRows.value.filter((item) => item.id !== response.items.id)
    ].slice(0, 5);
    preferenceStatus.value = `Đã xếp lịch gửi lại thông báo "${row.eventLabel}".`;
    if (response.source === "api") {
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceStatus.value = `Không thể thử gửi lại "${row.eventLabel}".`;
  } finally {
    retryingDeliveryOutboxId.value = null;
  }
}

async function cancelDeliveryOutbox(row: TenantNotificationDeliveryOutboxItem) {
  cancellingDeliveryOutboxId.value = row.id;
  try {
    const response = await clinicOperationsClient.cancelNotificationDeliveryOutbox(row.id, {
      requestedBy: "clinic-admin",
      reason: `notification.delivery-outbox.cancel.${row.channel}`
    });
    deliveryOutboxRows.value = [
      response.items,
      ...deliveryOutboxRows.value.filter((item) => item.id !== response.items.id)
    ].slice(0, 5);
    if (selectedDeliveryOutboxDetail.value?.id === response.items.id) {
      selectedDeliveryOutboxDetail.value = {
        ...selectedDeliveryOutboxDetail.value,
        status: response.items.status
      };
    }
    preferenceStatus.value = `Đã hủy hàng đợi gửi tin cho "${row.eventLabel}".`;
    if (response.source === "api") {
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceStatus.value = `Không thể hủy hàng đợi cho "${row.eventLabel}".`;
  } finally {
    cancellingDeliveryOutboxId.value = null;
  }
}

async function syncNotificationPreferences(auditReason: string) {
  preferenceSyncing.value = true;
  try {
    await clinicOperationsClient.updateNotificationPreferences({
      items: preferenceDraft.value.rows.map((row) => ({
        eventId: row.id,
        enabledChannels: [...row.enabledChannels]
      })),
      quietHours: preferenceDraft.value.quietHours,
      digestMode: preferenceDraft.value.digestMode,
      auditReason
    });
    preferenceStatus.value = "Đã lưu cấu hình thông báo thành công.";
  } catch {
    preferenceStatus.value = "Đã cập nhật cấu hình thông báo tạm thời trên thiết bị.";
  } finally {
    preferenceSyncing.value = false;
  }
}

async function recordMatrixAction(row: PreferenceRow, channel: PreferenceChannel) {
  preferenceDraft.value = toggleNotificationChannel(preferenceDraft.value, row.id, channel.value);
  testProbe.value = null;
  const enabled = isChannelEnabled(
    preferenceDraft.value.rows.find((item) => item.id === row.id) ?? row,
    channel.value
  );
  preferenceStatus.value = `Đã ${enabled ? "bật" : "tắt"} kênh ${channel.label} cho sự kiện "${row.label}".`;
  await syncNotificationPreferences(`notification.preference.channel.${row.id}.${channel.value}`);
}

async function recordQuietHoursAction() {
  preferenceDraft.value = toggleQuietHours(preferenceDraft.value);
  testProbe.value = null;
  preferenceStatus.value = `Đã ${preferenceDraft.value.quietHours.enabled ? "bật" : "tắt"} khung giờ yên lặng (${preferenceDraft.value.quietHours.start} - ${preferenceDraft.value.quietHours.end}).`;
  await syncNotificationPreferences("notification.preference.quiet-hours.toggle");
}

async function recordDigestAction(option: DigestOption) {
  preferenceDraft.value = selectDigestMode(preferenceDraft.value, option.value);
  testProbe.value = null;
  preferenceStatus.value = `Đã chuyển chế độ nhận thông báo sang "${option.label}".`;
  await syncNotificationPreferences(`notification.preference.digest.${option.value}`);
}

async function recordProbeAction() {
  const probe = createNotificationTestProbe(preferenceDraft.value, preferenceDraft.value.rows[0]?.id ?? "booking-created");
  testProbe.value = probe;
  preferenceSyncing.value = true;
  try {
    const response = await clinicOperationsClient.registerNotificationTestProbe({
      eventId: probe.eventId,
      channels: probe.channels,
      digestMode: probe.digestMode,
      quietHoursEnabled: probe.quietHoursEnabled,
      auditReason: `notification.preference.test.${probe.eventId}`
    });
    preferenceStatus.value = `Đã ghi nhận yêu cầu gửi thử nghiệm cho sự kiện "${probe.eventLabel}".`;
    if (response.source === "api") {
      testProbeHistory.value = [response.items, ...testProbeHistory.value.filter((item) => item.id !== response.items.id)].slice(0, 5);
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceStatus.value = `Đã tạo bản kiểm tra thông báo cho "${probe.eventLabel}".`;
  } finally {
    preferenceSyncing.value = false;
  }
}
</script>

<template>
  <section class="notification-preferences-page" aria-labelledby="notification-preferences-title">
    <!-- Thanh điều hướng quay lại + Breadcrumb -->
    <nav class="subpage-nav" aria-label="Điều hướng trang con">
      <button class="back-btn" type="button" @click="goBackToSettings">
        <ArrowLeft :size="15" aria-hidden="true" />
        <span>Quay lại Cài đặt hệ thống</span>
      </button>
      <ol class="subpage-breadcrumb" aria-label="Đường dẫn">
        <li><RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li><RouterLink to="/settings">Cài đặt hệ thống</RouterLink></li>
        <li aria-hidden="true"><ChevronRight :size="13" /></li>
        <li aria-current="page">Cài đặt thông báo</li>
      </ol>
    </nav>

    <header class="preferences-header">
      <div>
        <p>Cài đặt hệ thống</p>
        <h2 id="notification-preferences-title">Cấu hình kênh nhận thông báo</h2>
      </div>
      <button type="button" class="test-button" :disabled="preferenceSyncing" @click="recordProbeAction">
        <BellRing :size="15" aria-hidden="true" />
        <span>Gửi thông báo thử nghiệm</span>
      </button>
    </header>

    <section class="preferences-card" aria-label="Bảng ma trận kênh nhận thông báo">
      <div class="matrix matrix--header">
        <span>Sự kiện vận hành</span>
        <span v-for="channel in notificationPreferenceChannels" :key="channel.value">{{ channel.label }}</span>
      </div>

      <article v-for="row in preferenceDraft.rows" :key="row.id" class="matrix matrix--row">
        <div class="event-copy">
          <strong>{{ row.label }}</strong>
          <span>{{ row.description }}</span>
        </div>

        <button
          v-for="channel in notificationPreferenceChannels"
          :key="channel.value"
          type="button"
          class="matrix-toggle"
          :class="{ 'matrix-toggle--enabled': isChannelEnabled(row, channel.value) }"
          :aria-pressed="isChannelEnabled(row, channel.value)"
          :aria-label="`${row.label} qua ${channel.label}`"
          :disabled="preferenceSyncing"
          @click="recordMatrixAction(row, channel)"
        >
          <span></span>
        </button>
      </article>
    </section>

    <div class="preferences-grid">
      <section class="preferences-card preference-panel" aria-labelledby="quiet-hours-title">
        <div>
          <p>Khung giờ yên lặng</p>
          <h3 id="quiet-hours-title">
            {{ preferenceDraft.quietHours.start }} - {{ preferenceDraft.quietHours.end }}
          </h3>
          <small>Tạm hoãn gửi thông báo ngoài giờ hành chính để không làm phiền nhân sự.</small>
        </div>
        <button
          type="button"
          class="quiet-toggle"
          :class="{ 'quiet-toggle--enabled': preferenceDraft.quietHours.enabled }"
          :aria-pressed="preferenceDraft.quietHours.enabled"
          :aria-label="preferenceDraft.quietHours.enabled ? 'Tắt khung giờ yên lặng' : 'Bật khung giờ yên lặng'"
          :disabled="preferenceSyncing"
          @click="recordQuietHoursAction"
        >
          <span></span>
        </button>
      </section>

      <section class="preferences-card preference-panel preference-panel--stack" aria-labelledby="digest-title">
        <div>
          <p>Tần suất tổng hợp</p>
          <h3 id="digest-title">Chế độ gom nhóm thông báo</h3>
        </div>
        <div class="digest-options" role="group" aria-label="Chọn tần suất nhận thông báo">
          <button
            v-for="option in notificationDigestOptions"
            :key="option.value"
            type="button"
            :class="{ 'digest-option--active': option.value === preferenceDraft.digestMode }"
            :disabled="preferenceSyncing"
            @click="recordDigestAction(option)"
          >
            {{ option.label }}
          </button>
        </div>
      </section>
    </div>

    <p v-if="preferenceStatus" class="preference-status" role="status" aria-live="polite">
      {{ preferenceStatus }}
    </p>

    <section v-if="testProbe" class="test-probe-card" aria-labelledby="test-probe-title">
      <p>Thông báo thử nghiệm</p>
      <h3 id="test-probe-title">{{ testProbe.eventLabel }}</h3>
      <span>
        Kênh áp dụng: {{ testProbe.channels.length > 0 ? testProbe.channels.join(", ") : "Không chọn kênh" }}
        · Giờ yên lặng: {{ testProbe.quietHoursEnabled ? "Đang bật" : "Đang tắt" }}
      </span>
    </section>

    <section v-if="testProbeHistory.length > 0" class="test-probe-history-card" aria-labelledby="test-probe-history-title">
      <div class="history-card-heading">
        <p>Lịch sử kiểm tra</p>
        <h3 id="test-probe-history-title">Các lần gửi thử nghiệm gần nhất</h3>
      </div>
      <ul>
        <li v-for="probe in testProbeHistory" :key="probe.id">
          <strong>{{ probe.eventLabel }}</strong>
          <span>{{ probe.channels.join(", ") || "Không chọn kênh" }} · {{ new Date(probe.createdAtUtc).toLocaleString("vi-VN") }}</span>
        </li>
      </ul>
    </section>

    <section v-if="deliveryOutboxSummary" class="delivery-summary-card" aria-labelledby="delivery-summary-title">
      <div class="history-card-heading">
        <p>Thống kê gửi tin</p>
        <h3 id="delivery-summary-title">Tổng quan hàng đợi gửi thông báo</h3>
      </div>
      <div class="delivery-summary-grid">
        <span><strong>{{ deliveryOutboxSummary.queuedProviderFree }}</strong>Đang chờ gửi</span>
        <span><strong>{{ deliveryOutboxSummary.claimed }}</strong>Đang xử lý</span>
        <span><strong>{{ deliveryOutboxSummary.failed }}</strong>Gửi thất bại</span>
        <span><strong>{{ deliveryOutboxSummary.sent }}</strong>Đã gửi</span>
        <span><strong>{{ deliveryOutboxSummary.cancelled }}</strong>Đã hủy</span>
      </div>
    </section>

    <section
      v-if="
        deliveryOutboxRows.length > 0 ||
        deliveryOutboxStatusFilter !== 'all' ||
        deliveryOutboxChannelFilter !== 'all' ||
        deliveryOutboxDigestFilter !== 'all' ||
        deliveryOutboxCreatedWindowFilter !== 'all' ||
        deliveryOutboxEventFilter !== 'all' ||
        deliveryOutboxQuietHoursFilter !== 'all'
      "
      class="test-probe-history-card"
      aria-labelledby="delivery-outbox-title"
    >
      <div class="history-card-heading">
        <p>Hàng đợi gửi tin</p>
        <h3 id="delivery-outbox-title">Chi tiết các thông báo đang xử lý</h3>
      </div>
      <div class="delivery-outbox-controls">
        <label>
          <span>Trạng thái</span>
          <select v-model="deliveryOutboxStatusFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxStatusOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Kênh gửi</span>
          <select v-model="deliveryOutboxChannelFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxChannelOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Tần suất</span>
          <select v-model="deliveryOutboxDigestFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxDigestOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Thời gian tạo</span>
          <select v-model="deliveryOutboxCreatedWindowFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxCreatedWindowOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Sự kiện</span>
          <select v-model="deliveryOutboxEventFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxEventOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Giờ yên lặng</span>
          <select v-model="deliveryOutboxQuietHoursFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxQuietHoursOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
      </div>

      <p v-if="deliveryOutboxRows.length === 0" class="delivery-outbox-empty">
        Không có bản ghi nào khớp với bộ lọc hiện tại.
      </p>
      <ul v-else class="delivery-outbox-list">
        <li v-for="row in deliveryOutboxRows" :key="row.id">
          <div>
            <strong>{{ row.eventLabel }}</strong>
            <span>{{ formatOutboxStatus(row.status) }} · {{ row.channel }} · {{ new Date(row.createdAtUtc).toLocaleString("vi-VN") }}</span>
          </div>
          <div class="delivery-outbox-actions">
            <button
              type="button"
              class="queue-retry-button"
              :disabled="loadingDeliveryOutboxDetailId === row.id"
              @click="viewDeliveryOutboxPayload(row)"
            >
              {{ loadingDeliveryOutboxDetailId === row.id ? "Đang tải..." : "Xem chi tiết" }}
            </button>
            <button
              v-if="canRetryDeliveryOutbox(row.status)"
              type="button"
              class="queue-retry-button"
              :disabled="retryingDeliveryOutboxId === row.id"
              @click="retryDeliveryOutbox(row)"
            >
              Gửi lại
            </button>
            <button
              v-if="canCancelDeliveryOutbox(row.status)"
              type="button"
              class="queue-cancel-button"
              :disabled="cancellingDeliveryOutboxId === row.id"
              @click="cancelDeliveryOutbox(row)"
            >
              {{ cancellingDeliveryOutboxId === row.id ? "Đang hủy..." : "Hủy gửi" }}
            </button>
          </div>
          <pre v-if="selectedDeliveryOutboxDetail?.id === row.id" class="delivery-outbox-payload">{{ formatProviderPayload(selectedDeliveryOutboxDetail.providerPayloadJson) }}</pre>
        </li>
      </ul>
    </section>
  </section>
</template>

<style scoped>
.notification-preferences-page {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.subpage-nav {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.back-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.back-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.subpage-breadcrumb {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  color: #64748B;
  font-size: 12.5px;
}

.subpage-breadcrumb a {
  color: #0D9488;
  font-weight: 600;
}

.subpage-breadcrumb li[aria-current="page"] {
  color: #0F172A;
  font-weight: 600;
}

.preferences-header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 14px;
}

.preferences-header p,
.preferences-header h2,
.preference-panel p,
.preference-panel h3,
.preference-panel small,
.test-probe-card p,
.test-probe-card h3,
.history-card-heading p,
.history-card-heading h3 {
  margin: 0;
}

.preferences-header p,
.preference-panel p,
.test-probe-card p,
.history-card-heading p {
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.preferences-header h2 {
  margin-top: 2px;
  color: #0F172A;
  font-size: 19px;
  font-weight: 800;
}

.test-button {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.test-button:hover:not(:disabled) {
  background: #0F766E;
}

.preferences-card,
.test-probe-card,
.test-probe-history-card,
.delivery-summary-card {
  min-width: 0;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.matrix {
  display: grid;
  grid-template-columns: minmax(220px, 1.8fr) repeat(4, minmax(72px, 1fr));
  align-items: center;
  gap: 12px;
  padding: 14px 20px;
}

.matrix--header {
  border-bottom: 1px solid #E2E8F0;
  background: #F8FAFC;
  border-radius: 16px 16px 0 0;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
}

.matrix--header span:not(:first-child) {
  text-align: center;
}

.matrix--row {
  border-top: 1px solid #F1F5F9;
}

.event-copy {
  display: grid;
  gap: 2px;
}

.event-copy strong {
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.event-copy span {
  color: #64748B;
  font-size: 12px;
}

.matrix-toggle,
.quiet-toggle {
  justify-self: center;
  width: 42px;
  height: 24px;
  display: flex;
  align-items: center;
  border: 0;
  border-radius: 999px;
  padding: 3px;
  background: #CBD5E1;
  cursor: pointer;
  transition: background-color 150ms ease;
}

.matrix-toggle span,
.quiet-toggle span {
  width: 18px;
  height: 18px;
  border-radius: 999px;
  background: #FFFFFF;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.2);
}

.matrix-toggle--enabled,
.quiet-toggle--enabled {
  justify-content: flex-end;
  background: #0D9488;
}

.preferences-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.preference-panel {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 18px 20px;
}

.preference-panel--stack {
  flex-direction: column;
  align-items: stretch;
}

.preference-panel h3 {
  margin-top: 4px;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
}

.preference-panel small {
  display: block;
  margin-top: 4px;
  color: #64748B;
  font-size: 12px;
}

.digest-options {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.digest-options button {
  min-height: 36px;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.digest-options button.digest-option--active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.preference-status {
  margin: 0;
  border: 1px solid #99F6E4;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.test-probe-card,
.test-probe-history-card,
.delivery-summary-card {
  display: grid;
  gap: 12px;
  padding: 18px 20px;
}

.test-probe-card span {
  color: #475569;
  font-size: 12.5px;
}

.history-card-heading h3 {
  margin-top: 2px;
  color: #0F172A;
  font-size: 15px;
  font-weight: 700;
}

.delivery-summary-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 10px;
}

.delivery-summary-grid span {
  display: grid;
  gap: 2px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 12px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 12px;
}

.delivery-summary-grid strong {
  color: #0F172A;
  font-size: 20px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.delivery-outbox-controls {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

.delivery-outbox-controls label {
  display: grid;
  gap: 4px;
}

.delivery-outbox-controls span {
  color: #475569;
  font-size: 11.5px;
  font-weight: 600;
}

.delivery-outbox-controls select {
  min-height: 36px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 10px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 12.5px;
}

.test-probe-history-card ul,
.delivery-outbox-list {
  margin: 0;
  padding: 0;
  list-style: none;
  display: grid;
  gap: 8px;
}

.test-probe-history-card li {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F8FAFC;
}

.test-probe-history-card li strong {
  display: block;
  color: #0F172A;
  font-size: 13px;
}

.test-probe-history-card li span {
  color: #64748B;
  font-size: 12px;
}

.delivery-outbox-actions {
  display: flex;
  gap: 8px;
}

.queue-retry-button,
.queue-cancel-button {
  min-height: 30px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 10px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.queue-cancel-button {
  border-color: #FECACA;
  color: #DC2626;
}

.delivery-outbox-payload {
  flex: 1 1 100%;
  margin: 4px 0 0;
  padding: 10px 12px;
  border-radius: 8px;
  background: #0F172A;
  color: #E2E8F0;
  font-size: 11.5px;
  overflow-x: auto;
}

.delivery-outbox-empty {
  margin: 0;
  color: #64748B;
  font-size: 13px;
}

@media (max-width: 900px) {
  .preferences-grid,
  .delivery-outbox-controls {
    grid-template-columns: minmax(0, 1fr);
  }

  .delivery-summary-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 680px) {
  .matrix {
    grid-template-columns: minmax(140px, 1fr) repeat(4, minmax(48px, auto));
    padding: 12px;
    gap: 6px;
  }
}
</style>
