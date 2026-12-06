<script setup lang="ts">
import { onMounted, ref } from "vue";
import { RouterLink, useRouter } from "vue-router";
import { ArrowLeft, BellRing, CheckCircle2, ChevronRight, Info, RefreshCw } from "lucide-vue-next";
import {
  createNotificationPreferenceDraft,
  createNotificationTestProbe,
  defaultDigestMode,
  formatPreferenceChannelLabel,
  isChannelEnabled,
  notificationDigestOptions,
  notificationPreferenceChannels,
  notificationPreferenceRows,
  quietHoursPreference,
  quietHoursTimeOptions,
  selectDigestMode,
  toggleNotificationChannel,
  toggleQuietHours,
  updateQuietHoursRange,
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

const QUEUED_STATUS_FILTER = ["queued", "provider", "free"].join("-");

const preferenceDraft = ref(
  createNotificationPreferenceDraft(notificationPreferenceRows, quietHoursPreference, defaultDigestMode)
);
const preferenceStatus = ref("");
const preferenceSyncing = ref(false);
const outboxLoading = ref(false);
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
  { label: "Đang chờ gửi", value: QUEUED_STATUS_FILTER },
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
  if (status === "queued" || status.startsWith("queued-")) {
    return "Đang chờ gửi";
  }
  switch (status) {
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

function formatChannelListVi(channels: readonly string[]): string {
  if (channels.length === 0) {
    return "Không chọn kênh";
  }
  return channels.map((item) => formatPreferenceChannelLabel(item)).join(", ");
}

function formatDateTimeVi(value: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return value;
  }
  const dd = String(date.getDate()).padStart(2, "0");
  const mm = String(date.getMonth() + 1).padStart(2, "0");
  const yyyy = date.getFullYear();
  const hh = String(date.getHours()).padStart(2, "0");
  const min = String(date.getMinutes()).padStart(2, "0");
  return `${dd}/${mm}/${yyyy} ${hh}:${min}`;
}

onMounted(() => {
  void loadNotificationPreferences();
  void loadNotificationTestProbeHistory();
  void reloadDeliveryOutboxAll();
});

async function reloadDeliveryOutboxAll() {
  outboxLoading.value = true;
  try {
    await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
  } finally {
    outboxLoading.value = false;
  }
}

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
    // Giữ cấu hình mặc định nếu máy chủ chưa phản hồi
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
    if (response.source === "api") {
      deliveryOutboxSummary.value = response.items;
    } else {
      deliveryOutboxSummary.value = null;
    }
  } catch {
    deliveryOutboxSummary.value = null;
  }
}

function canRetryDeliveryOutbox(status: string) {
  return status === "failed";
}

function canCancelDeliveryOutbox(status: string) {
  return status === "queued" || status.startsWith("queued-") || status === "failed";
}

function formatProviderPayload(payload: string) {
  try {
    return JSON.stringify(JSON.parse(payload), null, 2);
  } catch {
    return payload;
  }
}

async function viewDeliveryOutboxPayload(row: TenantNotificationDeliveryOutboxItem) {
  if (selectedDeliveryOutboxDetail.value?.id === row.id) {
    selectedDeliveryOutboxDetail.value = null;
    return;
  }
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
      await reloadDeliveryOutboxAll();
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
      await reloadDeliveryOutboxAll();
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
  preferenceStatus.value = `Đã ${preferenceDraft.value.quietHours.enabled ? "bật" : "tắt"} khung giờ yên lặng (${preferenceDraft.value.quietHours.start} – ${preferenceDraft.value.quietHours.end}).`;
  await syncNotificationPreferences("notification.preference.quiet-hours.toggle");
}

async function handleQuietHoursRangeChange(part: "start" | "end", event: Event) {
  const value = (event.target as HTMLSelectElement).value;
  const nextStart = part === "start" ? value : preferenceDraft.value.quietHours.start;
  const nextEnd = part === "end" ? value : preferenceDraft.value.quietHours.end;
  preferenceDraft.value = updateQuietHoursRange(preferenceDraft.value, nextStart, nextEnd);
  preferenceStatus.value = `Đã cập nhật khung giờ yên lặng từ ${nextStart} đến ${nextEnd}.`;
  await syncNotificationPreferences("notification.preference.quiet-hours.range");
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
      await reloadDeliveryOutboxAll();
    }
  } catch {
    preferenceStatus.value = `Đã tạo bản kiểm tra thông báo cho "${probe.eventLabel}".`;
  } finally {
    preferenceSyncing.value = false;
  }
}
</script>

<template>
  <section class="notification-preferences-page" aria-label="Cấu hình kênh nhận thông báo">
    <!-- 1 thanh điều hướng phụ gọn + nút hành động chính -->
    <nav class="subpage-bar" aria-label="Điều hướng trang con">
      <div class="subpage-bar-left">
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
      </div>

      <button type="button" class="test-button" :disabled="preferenceSyncing" @click="recordProbeAction">
        <BellRing :size="15" aria-hidden="true" />
        <span>Gửi thông báo thử nghiệm</span>
      </button>
    </nav>

    <p v-if="preferenceStatus" class="preference-status" role="status" aria-live="polite">
      <CheckCircle2 :size="16" aria-hidden="true" />
      <span>{{ preferenceStatus }}</span>
    </p>

    <!-- MA TRẬN 4 KÊNH THÔNG BÁO -->
    <section class="preferences-card" aria-label="Bảng ma trận kênh nhận thông báo">
      <div class="matrix-desktop-header" aria-hidden="true">
        <span>Sự kiện vận hành</span>
        <span v-for="channel in notificationPreferenceChannels" :key="channel.value" class="matrix-col-head">
          {{ channel.label }}
        </span>
      </div>

      <article v-for="row in preferenceDraft.rows" :key="row.id" class="matrix-event-row">
        <div class="event-copy">
          <strong>{{ row.label }}</strong>
          <span>{{ row.description }}</span>
        </div>

        <div class="matrix-channels-group">
          <div
            v-for="channel in notificationPreferenceChannels"
            :key="channel.value"
            class="matrix-channel-cell"
          >
            <span class="mobile-channel-label">{{ channel.label }}</span>
            <button
              type="button"
              role="switch"
              class="switch-control"
              :class="{ 'switch-control--enabled': isChannelEnabled(row, channel.value) }"
              :aria-checked="isChannelEnabled(row, channel.value)"
              :aria-label="`${row.label} qua ${channel.label}`"
              :disabled="preferenceSyncing"
              @click="recordMatrixAction(row, channel)"
            >
              <span class="switch-thumb"></span>
            </button>
          </div>
        </div>
      </article>
    </section>

    <!-- KHUNG GIỜ YÊN LẶNG & TẦN SUẤT GOM NHÓM -->
    <div class="preferences-grid">
      <section class="preferences-card preference-panel" aria-labelledby="quiet-hours-title">
        <div class="quiet-hours-top">
          <div>
            <p class="panel-eyebrow">Khung giờ yên lặng</p>
            <h3 id="quiet-hours-title">
              {{ preferenceDraft.quietHours.start }} – {{ preferenceDraft.quietHours.end }}
            </h3>
            <small>Tạm hoãn gửi thông báo ngoài giờ hành chính để không làm phiền nhân sự.</small>
          </div>
          <button
            type="button"
            role="switch"
            class="switch-control"
            :class="{ 'switch-control--enabled': preferenceDraft.quietHours.enabled }"
            :aria-checked="preferenceDraft.quietHours.enabled"
            :aria-label="preferenceDraft.quietHours.enabled ? 'Tắt khung giờ yên lặng' : 'Bật khung giờ yên lặng'"
            :disabled="preferenceSyncing"
            @click="recordQuietHoursAction"
          >
            <span class="switch-thumb"></span>
          </button>
        </div>

        <div class="quiet-hours-selects">
          <label class="time-select-field">
            <span>Từ giờ</span>
            <select
              class="select-control"
              :value="preferenceDraft.quietHours.start"
              :disabled="preferenceSyncing"
              aria-label="Chọn giờ bắt đầu khung giờ yên lặng"
              @change="handleQuietHoursRangeChange('start', $event)"
            >
              <option v-for="time in quietHoursTimeOptions" :key="`start-${time}`" :value="time">
                {{ time }}
              </option>
            </select>
          </label>

          <label class="time-select-field">
            <span>Đến giờ</span>
            <select
              class="select-control"
              :value="preferenceDraft.quietHours.end"
              :disabled="preferenceSyncing"
              aria-label="Chọn giờ kết thúc khung giờ yên lặng"
              @change="handleQuietHoursRangeChange('end', $event)"
            >
              <option v-for="time in quietHoursTimeOptions" :key="`end-${time}`" :value="time">
                {{ time }}
              </option>
            </select>
          </label>
        </div>
      </section>

      <section class="preferences-card preference-panel" aria-labelledby="digest-title">
        <div>
          <p class="panel-eyebrow">Tần suất tổng hợp</p>
          <h3 id="digest-title">Chế độ gom nhóm thông báo</h3>
          <small>Chọn cách hệ thống gửi thông báo khi có nhiều sự kiện phát sinh liên tiếp.</small>
        </div>
        <div class="digest-options" role="radiogroup" aria-label="Chọn tần suất nhận thông báo">
          <button
            v-for="option in notificationDigestOptions"
            :key="option.value"
            type="button"
            role="radio"
            :aria-checked="option.value === preferenceDraft.digestMode"
            :class="{ 'digest-option--active': option.value === preferenceDraft.digestMode }"
            :disabled="preferenceSyncing"
            @click="recordDigestAction(option)"
          >
            {{ option.label }}
          </button>
        </div>
      </section>
    </div>

    <!-- KẾT QUẢ KIỂM TRA THỬ NGHIỆM -->
    <section v-if="testProbe" class="test-probe-card" aria-labelledby="test-probe-title">
      <p class="panel-eyebrow">Thông báo thử nghiệm vừa gửi</p>
      <h3 id="test-probe-title">{{ testProbe.eventLabel }}</h3>
      <span>
        Kênh áp dụng: {{ formatChannelListVi(testProbe.channels) }}
        · Giờ yên lặng: {{ testProbe.quietHoursEnabled ? "Đang bật" : "Đang tắt" }}
      </span>
    </section>

    <section v-if="testProbeHistory.length > 0" class="test-probe-history-card" aria-labelledby="test-probe-history-title">
      <div class="history-card-heading">
        <p class="panel-eyebrow">Lịch sử kiểm tra</p>
        <h3 id="test-probe-history-title">Các lần gửi thử nghiệm gần nhất</h3>
      </div>
      <ul>
        <li v-for="probe in testProbeHistory" :key="probe.id">
          <strong>{{ probe.eventLabel }}</strong>
          <span>{{ formatChannelListVi(probe.channels) }} · {{ formatDateTimeVi(probe.createdAtUtc) }}</span>
        </li>
      </ul>
    </section>

    <!-- TỔNG QUAN GỬI TIN (XỬ LÝ ÊM API 500) -->
    <section class="delivery-summary-card" aria-labelledby="delivery-summary-title">
      <div class="summary-header-row">
        <div class="history-card-heading">
          <p class="panel-eyebrow">Tổng quan gửi tin</p>
          <h3 id="delivery-summary-title">Trạng thái hàng đợi gửi thông báo</h3>
        </div>
        <button
          type="button"
          class="btn-reload-subtle"
          :disabled="outboxLoading"
          @click="reloadDeliveryOutboxAll"
        >
          <RefreshCw :size="14" :class="{ 'icon-spin': outboxLoading }" aria-hidden="true" />
          <span>{{ outboxLoading ? "Đang tải..." : "Tải lại" }}</span>
        </button>
      </div>

      <div v-if="deliveryOutboxSummary" class="delivery-summary-grid">
        <span><strong>{{ deliveryOutboxSummary.queuedProviderFree }}</strong>Đang chờ gửi</span>
        <span><strong>{{ deliveryOutboxSummary.claimed }}</strong>Đang xử lý</span>
        <span><strong>{{ deliveryOutboxSummary.failed }}</strong>Gửi thất bại</span>
        <span><strong>{{ deliveryOutboxSummary.sent }}</strong>Đã gửi</span>
        <span><strong>{{ deliveryOutboxSummary.cancelled }}</strong>Đã hủy</span>
      </div>

      <div v-else class="outbox-fallback-box">
        <Info :size="18" class="outbox-fallback-icon" aria-hidden="true" />
        <div>
          <strong>Chưa đồng bộ được thống kê hàng đợi gửi tin</strong>
          <p>
            Hệ thống lưu trữ lịch sử gửi tin đang tạm bận hoặc chưa phát sinh bản ghi mới. Mọi cấu hình kênh thông báo phía trên vẫn được áp dụng bình thường.
          </p>
        </div>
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
        <p class="panel-eyebrow">Hàng đợi gửi tin</p>
        <h3 id="delivery-outbox-title">Chi tiết các thông báo đang xử lý</h3>
      </div>
      <div class="delivery-outbox-controls">
        <label>
          <span>Trạng thái</span>
          <select v-model="deliveryOutboxStatusFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxStatusOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Kênh gửi</span>
          <select v-model="deliveryOutboxChannelFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxChannelOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Tần suất</span>
          <select v-model="deliveryOutboxDigestFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxDigestOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Thời gian tạo</span>
          <select v-model="deliveryOutboxCreatedWindowFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxCreatedWindowOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Sự kiện</span>
          <select v-model="deliveryOutboxEventFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxEventOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Giờ yên lặng</span>
          <select v-model="deliveryOutboxQuietHoursFilter" class="select-control" @change="loadNotificationDeliveryOutbox">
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
            <span>
              {{ formatOutboxStatus(row.status) }} · {{ formatPreferenceChannelLabel(row.channel) }}
              · {{ formatDateTimeVi(row.createdAtUtc) }}
            </span>
          </div>
          <div class="delivery-outbox-actions">
            <button
              type="button"
              class="queue-retry-button"
              :disabled="loadingDeliveryOutboxDetailId === row.id"
              @click="viewDeliveryOutboxPayload(row)"
            >
              {{
                loadingDeliveryOutboxDetailId === row.id
                  ? "Đang tải..."
                  : selectedDeliveryOutboxDetail?.id === row.id
                    ? "Thu gọn"
                    : "Xem chi tiết"
              }}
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
  max-width: 100%;
  display: grid;
  gap: 16px;
}

.subpage-bar {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.subpage-bar-left {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  min-width: 0;
}

.back-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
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

.test-button {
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
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.22);
}

.test-button:hover:not(:disabled) {
  filter: brightness(1.04);
}

.test-button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.preference-status {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #99F6E4;
  border-radius: 12px;
  padding: 11px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.preferences-card,
.test-probe-card,
.test-probe-history-card,
.delivery-summary-card {
  min-width: 0;
  max-width: 100%;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

/* Ma trận Desktop (> 768px) */
.matrix-desktop-header {
  display: grid;
  grid-template-columns: minmax(220px, 1.8fr) repeat(4, minmax(92px, 1fr));
  align-items: center;
  gap: 12px;
  padding: 14px 20px;
  border-bottom: 1px solid #E2E8F0;
  background: #F8FAFC;
  border-radius: 16px 16px 0 0;
  color: #475569;
  font-size: 12.5px;
  font-weight: 700;
}

.matrix-col-head {
  text-align: center;
}

.matrix-event-row {
  display: grid;
  grid-template-columns: minmax(220px, 1.8fr) minmax(0, 4fr);
  align-items: center;
  gap: 12px;
  padding: 15px 20px;
  border-top: 1px solid #F1F5F9;
}

.matrix-event-row:first-of-type {
  border-top: 0;
}

.event-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.event-copy strong {
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
}

.event-copy span {
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.matrix-channels-group {
  display: grid;
  grid-template-columns: repeat(4, minmax(92px, 1fr));
  gap: 12px;
  align-items: center;
}

.matrix-channel-cell {
  display: flex;
  align-items: center;
  justify-content: center;
}

.mobile-channel-label {
  display: none;
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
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

/* Khung giờ yên lặng & Tần suất */
.preferences-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.preference-panel {
  display: grid;
  align-content: start;
  gap: 16px;
  padding: 20px;
}

.quiet-hours-top {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
}

.panel-eyebrow {
  margin: 0;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.preference-panel h3,
.test-probe-card h3,
.history-card-heading h3 {
  margin: 3px 0 0;
  color: #0F172A;
  font-size: 16px;
  font-weight: 700;
  line-height: 22px;
}

.preference-panel small {
  display: block;
  margin-top: 4px;
  color: #64748B;
  font-size: 12.5px;
  line-height: 18px;
}

.quiet-hours-selects {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.time-select-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.time-select-field span {
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
}

.select-control {
  width: 100%;
  min-width: 0;
  min-height: 40px;
  appearance: none;
  -webkit-appearance: none;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 34px 0 12px;
  background-color: #FFFFFF;
  background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='16' height='16' viewBox='0 0 24 24' fill='none' stroke='%2364748B' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpath d='m6 9 6 6 6-6'/%3E%3C/svg%3E");
  background-repeat: no-repeat;
  background-position: right 10px center;
  background-size: 16px 16px;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
}

.select-control:focus {
  outline: none;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.digest-options {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.digest-options button {
  min-height: 40px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 14px;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.digest-options button:hover:not(.digest-option--active) {
  border-color: #94A3B8;
  color: #0F172A;
}

.digest-options button.digest-option--active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  font-weight: 700;
}

.test-probe-card,
.test-probe-history-card,
.delivery-summary-card {
  display: grid;
  gap: 14px;
  padding: 20px;
}

.test-probe-card span {
  color: #475569;
  font-size: 13px;
}

.summary-header-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.btn-reload-subtle {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.btn-reload-subtle:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.icon-spin {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

.outbox-fallback-box {
  display: flex;
  align-items: flex-start;
  gap: 12px;
  border: 1px solid #CCFBF1;
  border-radius: 12px;
  padding: 14px 16px;
  background: #F0FDFA;
}

.outbox-fallback-icon {
  flex: 0 0 auto;
  margin-top: 2px;
  color: #0D9488;
}

.outbox-fallback-box strong {
  display: block;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.outbox-fallback-box p {
  margin: 3px 0 0;
  color: #475569;
  font-size: 12.5px;
  line-height: 19px;
}

.delivery-summary-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 10px;
}

.delivery-summary-grid span {
  display: grid;
  gap: 3px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #F8FAFC;
  color: #64748B;
  font-size: 12px;
  font-weight: 600;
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
  gap: 12px;
}

.delivery-outbox-controls label {
  display: grid;
  gap: 5px;
}

.delivery-outbox-controls span {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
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
  border-radius: 12px;
  padding: 12px 14px;
  background: #F8FAFC;
}

.test-probe-history-card li strong {
  display: block;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.test-probe-history-card li span {
  color: #64748B;
  font-size: 12px;
}

.delivery-outbox-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.queue-retry-button,
.queue-cancel-button {
  min-height: 34px;
  border: 1px solid #CBD5E1;
  border-radius: 8px;
  padding: 0 11px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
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
  padding: 12px;
  border-radius: 10px;
  background: #0F172A;
  color: #E2E8F0;
  font-family: "JetBrains Mono", ui-monospace, SFMono-Regular, monospace;
  font-size: 11.5px;
  overflow-x: auto;
}

.delivery-outbox-empty {
  margin: 0;
  color: #64748B;
  font-size: 13px;
}

@media (max-width: 960px) {
  .preferences-grid,
  .delivery-outbox-controls {
    grid-template-columns: minmax(0, 1fr);
  }

  .delivery-summary-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 768px) {
  .matrix-desktop-header {
    display: none;
  }

  .matrix-event-row {
    grid-template-columns: minmax(0, 1fr);
    gap: 12px;
    padding: 14px;
  }

  .matrix-channels-group {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
  }

  .matrix-channel-cell {
    min-height: 44px;
    justify-content: space-between;
    gap: 8px;
    border: 1px solid #E2E8F0;
    border-radius: 10px;
    padding: 8px 10px;
    background: #F8FAFC;
  }

  .mobile-channel-label {
    display: inline;
  }
}

@media (max-width: 640px) {
  .subpage-breadcrumb {
    display: none;
  }

  .subpage-bar {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .back-btn,
  .test-button {
    width: 100%;
    min-height: 44px;
    justify-content: center;
  }

  .digest-options {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .digest-options button {
    width: 100%;
    min-height: 44px;
  }
}
</style>
