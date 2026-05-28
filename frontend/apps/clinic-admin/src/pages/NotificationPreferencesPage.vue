<script setup lang="ts">
import { onMounted, ref } from "vue";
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
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import type {
  TenantNotificationDeliveryOutboxDetailResponse,
  TenantNotificationDeliveryOutboxItem,
  TenantNotificationDeliveryOutboxSummaryResponse,
  TenantNotificationTestProbeResponse
} from "@clinic-saas/shared-types";

type NotificationPreferenceActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const preferenceDraft = ref(
  createNotificationPreferenceDraft(notificationPreferenceRows, quietHoursPreference, defaultDigestMode)
);
const preferenceStatus = ref("");
const preferenceSource = ref<ClinicOperationsSource | "local">("local");
const preferenceSyncing = ref(false);
const testProbe = ref<NotificationTestProbe | null>(null);
const testProbeHistory = ref<TenantNotificationTestProbeResponse[]>([]);
const testProbeHistorySource = ref<ClinicOperationsSource | "local">("local");
const deliveryOutboxRows = ref<TenantNotificationDeliveryOutboxItem[]>([]);
const deliveryOutboxSummary = ref<TenantNotificationDeliveryOutboxSummaryResponse | null>(null);
const deliveryOutboxSource = ref<ClinicOperationsSource | "local">("local");
const deliveryOutboxStatusFilter = ref("all");
const deliveryOutboxChannelFilter = ref<"all" | "in-app" | "email" | "sms" | "zalo-oa">("all");
const deliveryOutboxDigestFilter = ref<"all" | "realtime" | "hourly" | "daily-summary">("all");
const deliveryOutboxCreatedWindowFilter = ref<"all" | "last-30-days" | "days-31-90" | "older-than-90-days">("all");
const deliveryOutboxEventFilter = ref("all");
const deliveryOutboxQuietHoursFilter = ref<"all" | "enabled" | "disabled">("all");
const deliveryOutboxSourceTypeFilter = ref<"all" | "test-probe">("all");
const deliveryOutboxSourceIdFilter = ref("");
const deliveryOutboxCorrelationFilter = ref("");
const deliveryOutboxActorFilter = ref("");
const deliveryOutboxLastErrorStateFilter = ref<"all" | "present" | "absent">("all");
const deliveryOutboxClaimStateFilter = ref<"all" | "claimed" | "unclaimed">("all");
const deliveryOutboxCompletionStateFilter = ref<"all" | "completed" | "open">("all");
const deliveryOutboxProviderReferenceStateFilter = ref<"all" | "present" | "absent">("all");
const deliveryOutboxRetryStateFilter = ref<"all" | "present" | "absent">("all");
const deliveryOutboxCancelStateFilter = ref<"all" | "present" | "absent">("all");
const selectedDeliveryOutboxDetail = ref<TenantNotificationDeliveryOutboxDetailResponse | null>(null);
const loadingDeliveryOutboxDetailId = ref<string | null>(null);
const retryingDeliveryOutboxId = ref<string | null>(null);
const cancellingDeliveryOutboxId = ref<string | null>(null);
const preferenceActionDraft = ref<NotificationPreferenceActionDraft | null>(null);
const deliveryOutboxStatusOptions = [
  { label: "All statuses", value: "all" },
  { label: "Queued", value: "queued-provider-free" },
  { label: "Claimed", value: "claimed" },
  { label: "Failed", value: "failed" },
  { label: "Sent", value: "sent" },
  { label: "Cancelled", value: "cancelled" }
];
const deliveryOutboxChannelOptions = [
  { label: "All channels", value: "all" },
  { label: "In-app", value: "in-app" },
  { label: "Email", value: "email" },
  { label: "SMS", value: "sms" },
  { label: "Zalo OA", value: "zalo-oa" }
] as const;
const deliveryOutboxDigestOptions = [
  { label: "All digests", value: "all" },
  { label: "Realtime", value: "realtime" },
  { label: "Hourly", value: "hourly" },
  { label: "Daily summary", value: "daily-summary" }
] as const;
const deliveryOutboxCreatedWindowOptions = [
  { label: "All queued dates", value: "all" },
  { label: "Last 30 days", value: "last-30-days" },
  { label: "31-90 days", value: "days-31-90" },
  { label: "Older than 90 days", value: "older-than-90-days" }
] as const;
const deliveryOutboxEventOptions = [
  { label: "All events", value: "all" },
  { label: "Booking mới", value: "booking-created" },
  { label: "Booking hủy", value: "booking-cancelled" },
  { label: "Payment received", value: "payment-received" },
  { label: "No-show", value: "no-show" },
  { label: "Reschedule", value: "reschedule" },
  { label: "Lab result ready", value: "lab-result-ready" },
  { label: "System alert", value: "system-alert" }
] as const;
const deliveryOutboxQuietHoursOptions = [
  { label: "All quiet-hour states", value: "all" },
  { label: "Quiet hours enabled", value: "enabled" },
  { label: "Quiet hours disabled", value: "disabled" }
] as const;
const deliveryOutboxSourceTypeOptions = [
  { label: "All sources", value: "all" },
  { label: "Test probe", value: "test-probe" }
] as const;
const deliveryOutboxLastErrorStateOptions = [
  { label: "All error states", value: "all" },
  { label: "Has error", value: "present" },
  { label: "No error", value: "absent" }
] as const;
const deliveryOutboxClaimStateOptions = [
  { label: "All claim states", value: "all" },
  { label: "Claimed", value: "claimed" },
  { label: "Unclaimed", value: "unclaimed" }
] as const;
const deliveryOutboxCompletionStateOptions = [
  { label: "All completion states", value: "all" },
  { label: "Completed", value: "completed" },
  { label: "Open", value: "open" }
] as const;
const deliveryOutboxProviderReferenceStateOptions = [
  { label: "All provider refs", value: "all" },
  { label: "Has provider ref", value: "present" },
  { label: "No provider ref", value: "absent" }
] as const;
const deliveryOutboxRetryStateOptions = [
  { label: "All retry states", value: "all" },
  { label: "Retried", value: "present" },
  { label: "Not retried", value: "absent" }
] as const;
const deliveryOutboxCancelStateOptions = [
  { label: "All cancel states", value: "all" },
  { label: "Cancelled by admin", value: "present" },
  { label: "Not cancelled", value: "absent" }
] as const;

onMounted(() => {
  void loadNotificationPreferences();
  void loadNotificationTestProbeHistory();
  void loadNotificationDeliveryOutbox();
  void loadNotificationDeliveryOutboxSummary();
});

async function loadNotificationPreferences() {
  try {
    const response = await clinicOperationsClient.listNotificationPreferences(notificationPreferenceRows.length);
    preferenceSource.value = response.source;

    if (response.source !== "api" || response.items.items.length === 0) {
      return;
    }

    const apiRows = new Map(response.items.items.map((item) => [item.eventId, item]));
    preferenceDraft.value = {
      rows: preferenceDraft.value.rows.map((row) => {
        const apiRow = apiRows.get(row.id);
        return apiRow
          ? {
              ...row,
              enabledChannels: apiRow.enabledChannels
            }
          : row;
      }),
      quietHours: response.items.quietHours,
      digestMode: response.items.digestMode
    };
    preferenceStatus.value = "Notification preferences loaded from API-backed read-model.";
  } catch {
    preferenceSource.value = "local";
    preferenceStatus.value = "Notification preferences are using local fallback because API load failed.";
  }
}

async function loadNotificationTestProbeHistory() {
  try {
    const response = await clinicOperationsClient.listNotificationTestProbes(5);
    testProbeHistory.value = response.items;
    testProbeHistorySource.value = response.source;
  } catch {
    testProbeHistory.value = [];
    testProbeHistorySource.value = "local";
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
      quietHoursState: deliveryOutboxQuietHoursFilter.value === "all" ? undefined : deliveryOutboxQuietHoursFilter.value,
      sourceType: deliveryOutboxSourceTypeFilter.value === "all" ? undefined : deliveryOutboxSourceTypeFilter.value,
      sourceId: deliveryOutboxSourceIdFilter.value.trim() || undefined,
      deliveryCorrelationId: deliveryOutboxCorrelationFilter.value.trim() || undefined,
      deliveryActorId: deliveryOutboxActorFilter.value.trim() || undefined,
      lastErrorState: deliveryOutboxLastErrorStateFilter.value === "all" ? undefined : deliveryOutboxLastErrorStateFilter.value,
      claimState: deliveryOutboxClaimStateFilter.value === "all" ? undefined : deliveryOutboxClaimStateFilter.value,
      completionState: deliveryOutboxCompletionStateFilter.value === "all" ? undefined : deliveryOutboxCompletionStateFilter.value,
      providerReferenceState:
        deliveryOutboxProviderReferenceStateFilter.value === "all"
          ? undefined
          : deliveryOutboxProviderReferenceStateFilter.value,
      retryState: deliveryOutboxRetryStateFilter.value === "all" ? undefined : deliveryOutboxRetryStateFilter.value,
      cancelState: deliveryOutboxCancelStateFilter.value === "all" ? undefined : deliveryOutboxCancelStateFilter.value
    });
    deliveryOutboxRows.value = response.items;
    deliveryOutboxSource.value = response.source;
    if (selectedDeliveryOutboxDetail.value && !response.items.some((row) => row.id === selectedDeliveryOutboxDetail.value?.id)) {
      selectedDeliveryOutboxDetail.value = null;
    }
  } catch {
    deliveryOutboxRows.value = [];
    deliveryOutboxSource.value = "local";
    selectedDeliveryOutboxDetail.value = null;
  }
}

async function loadNotificationDeliveryOutboxSummary() {
  try {
    const response = await clinicOperationsClient.getNotificationDeliveryOutboxSummary();
    deliveryOutboxSummary.value = response.items;
    deliveryOutboxSource.value = response.source;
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
  preferenceStatus.value = `${row.eventLabel}: đang tải provider payload cho ${row.channel}.`;

  try {
    const response = await clinicOperationsClient.getNotificationDeliveryOutbox(row.id);
    selectedDeliveryOutboxDetail.value = response.items;
    deliveryOutboxSource.value = response.source;
    preferenceStatus.value =
      response.source === "api"
        ? `${response.items.eventLabel}: đã tải provider payload từ Notification Service.`
        : `${row.eventLabel}: provider payload đang dùng local fallback.`;
  } catch {
    preferenceStatus.value = `${row.eventLabel}: không tải được provider payload.`;
  } finally {
    loadingDeliveryOutboxDetailId.value = null;
  }
}

async function retryDeliveryOutbox(row: TenantNotificationDeliveryOutboxItem) {
  retryingDeliveryOutboxId.value = row.id;
  preferenceStatus.value = `${row.eventLabel}: đang gửi retry provider queue cho ${row.channel}.`;

  try {
    const response = await clinicOperationsClient.retryNotificationDeliveryOutbox(row.id, {
      requestedBy: "clinic-admin",
      reason: `notification.delivery-outbox.retry.${row.channel}`
    });
    deliveryOutboxSource.value = response.source;
    deliveryOutboxRows.value = [
      response.items,
      ...deliveryOutboxRows.value.filter((item) => item.id !== response.items.id)
    ].slice(0, 5);
    preferenceStatus.value =
      response.source === "api"
        ? `${response.items.eventLabel}: provider queue đã được đưa về queued-provider-free.`
        : `${row.eventLabel}: retry giữ ở local fallback vì API runtime chưa khả dụng.`;
    if (response.source === "api") {
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceStatus.value = `${row.eventLabel}: không retry được provider queue.`;
  } finally {
    retryingDeliveryOutboxId.value = null;
  }
}

async function cancelDeliveryOutbox(row: TenantNotificationDeliveryOutboxItem) {
  cancellingDeliveryOutboxId.value = row.id;
  preferenceStatus.value = `${row.eventLabel}: đang hủy provider queue cho ${row.channel}.`;

  try {
    const response = await clinicOperationsClient.cancelNotificationDeliveryOutbox(row.id, {
      requestedBy: "clinic-admin",
      reason: `notification.delivery-outbox.cancel.${row.channel}`
    });
    deliveryOutboxSource.value = response.source;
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

    preferenceStatus.value =
      response.source === "api"
        ? `${response.items.eventLabel}: provider queue đã hủy trước khi worker claim.`
        : `${row.eventLabel}: cancel giữ ở local fallback vì API runtime chưa khả dụng.`;
    if (response.source === "api") {
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceStatus.value = `${row.eventLabel}: không hủy được provider queue.`;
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

    preferenceStatus.value =
      preferenceSource.value === "api"
        ? "Notification preferences saved through Notification Service API."
        : "Notification preferences kept in local fallback; API runtime is not available.";
  } catch {
    preferenceSource.value = "local";
    preferenceStatus.value = "Notification preferences stayed local because API save failed.";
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
  preferenceActionDraft.value = {
    label: "Local channel preference",
    title: row.label,
    detail: `${channel.label}: ${enabled ? "enabled" : "disabled"} trong draft UI hiện tại.`,
    backendScope: "Notification preference API, audit trail và provider sync vẫn là backend slice sau."
  };
  preferenceStatus.value =
    `${row.label} qua ${channel.label} đã ${enabled ? "bật" : "tắt"} trong UI hiện tại; persistence vẫn chờ notification-service preference API.`;
  await syncNotificationPreferences(`notification.preference.channel.${row.id}.${channel.value}`);
}

async function recordQuietHoursAction() {
  preferenceDraft.value = toggleQuietHours(preferenceDraft.value);
  testProbe.value = null;
  preferenceActionDraft.value = {
    label: "Local quiet-hours preference",
    title: `${preferenceDraft.value.quietHours.start} - ${preferenceDraft.value.quietHours.end}`,
    detail: preferenceDraft.value.quietHours.enabled ? "Quiet hours enabled trong draft UI." : "Quiet hours disabled trong draft UI.",
    backendScope: "Notification preference API và delivery suppressor vẫn là backend/provider slice sau."
  };
  preferenceStatus.value =
    `Quiet hours ${preferenceDraft.value.quietHours.start} - ${preferenceDraft.value.quietHours.end} đã ${
      preferenceDraft.value.quietHours.enabled ? "bật" : "tắt"
    } trong UI hiện tại; persistence vẫn chờ notification-service preference API.`;
  await syncNotificationPreferences("notification.preference.quiet-hours.toggle");
}

async function recordDigestAction(option: DigestOption) {
  preferenceDraft.value = selectDigestMode(preferenceDraft.value, option.value);
  testProbe.value = null;
  preferenceActionDraft.value = {
    label: "Local digest preference",
    title: option.label,
    detail: `Digest cadence ${option.value} đang được chọn trong draft UI.`,
    backendScope: "Notification digest scheduler và preference persistence vẫn là backend slice sau."
  };
  preferenceStatus.value =
    `Digest mode ${option.label} đã chọn trong UI hiện tại; persistence vẫn chờ notification-service preference API.`;
  await syncNotificationPreferences(`notification.preference.digest.${option.value}`);
}

async function recordProbeAction() {
  const probe = createNotificationTestProbe(preferenceDraft.value, preferenceDraft.value.rows[0]?.id ?? "booking-created");
  testProbe.value = probe;
  preferenceActionDraft.value = {
    label: "Notification test probe",
    title: probe.eventLabel,
    detail: `${probe.channels.length} channel selected; digest ${probe.digestMode}; quiet hours ${
      probe.quietHoursEnabled ? "on" : "off"
    }.`,
    backendScope: "Notification Service ghi probe/audit provider-free; Email, SMS và Zalo OA provider chưa được gọi trong slice này."
  };

  preferenceSyncing.value = true;
  try {
    const response = await clinicOperationsClient.registerNotificationTestProbe({
      eventId: probe.eventId,
      channels: probe.channels,
      digestMode: probe.digestMode,
      quietHoursEnabled: probe.quietHoursEnabled,
      auditReason: `notification.preference.test.${probe.eventId}`
    });
    preferenceSource.value = response.source;
    preferenceStatus.value =
      response.source === "api"
        ? `${response.items.eventLabel}: test probe đã ghi qua Notification Service API; provider delivery chưa chạy.`
        : `${probe.eventLabel}: dựng test notification local qua ${probe.channels.length} channel; API runtime chưa khả dụng.`;
    if (response.source === "api") {
      testProbeHistory.value = [response.items, ...testProbeHistory.value.filter((item) => item.id !== response.items.id)].slice(0, 5);
      testProbeHistorySource.value = "api";
      await Promise.all([loadNotificationDeliveryOutbox(), loadNotificationDeliveryOutboxSummary()]);
    }
  } catch {
    preferenceSource.value = "local";
    preferenceStatus.value =
      `${probe.eventLabel}: dựng test notification local qua ${probe.channels.length} channel; API test probe failed.`;
  } finally {
    preferenceSyncing.value = false;
  }
}
</script>

<template>
  <section class="notification-preferences-page" aria-labelledby="notification-preferences-title">
    <header class="preferences-header">
      <div>
        <p>System settings</p>
        <h2 id="notification-preferences-title">Cài đặt thông báo</h2>
      </div>
      <button type="button" class="test-button" :disabled="preferenceSyncing" @click="recordProbeAction">Test notification</button>
    </header>

    <section class="preferences-card" aria-label="Channel matrix table">
      <div class="matrix matrix--header">
        <span>Sự kiện</span>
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
          :aria-label="`${row.label} ${channel.label}`"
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
          <p>Quiet hours</p>
          <h3 id="quiet-hours-title">
            {{ preferenceDraft.quietHours.start }} - {{ preferenceDraft.quietHours.end }}
          </h3>
        </div>
        <button
          type="button"
          class="quiet-toggle"
          :class="{ 'quiet-toggle--enabled': preferenceDraft.quietHours.enabled }"
          :aria-pressed="preferenceDraft.quietHours.enabled"
          :disabled="preferenceSyncing"
          @click="recordQuietHoursAction"
        >
          <span></span>
        </button>
      </section>

      <section class="preferences-card preference-panel preference-panel--stack" aria-labelledby="digest-title">
        <div>
          <p>Digest mode</p>
          <h3 id="digest-title">Cadence nhận thông báo</h3>
        </div>
        <div class="digest-options" role="group" aria-label="Digest mode">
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

    <section v-if="preferenceActionDraft" class="preference-action-draft-card" aria-labelledby="preference-action-draft-title">
      <p>{{ preferenceActionDraft.label }}</p>
      <h3 id="preference-action-draft-title">{{ preferenceActionDraft.title }}</h3>
      <span>{{ preferenceActionDraft.detail }}</span>
      <small>{{ preferenceActionDraft.backendScope }}</small>
    </section>

    <section v-if="testProbe" class="test-probe-card" aria-labelledby="test-probe-title">
      <p>Local test notification</p>
      <h3 id="test-probe-title">{{ testProbe.eventLabel }}</h3>
      <span>
        Channels: {{ testProbe.channels.length > 0 ? testProbe.channels.join(", ") : "none" }}
        · Digest: {{ testProbe.digestMode }}
        · Quiet hours: {{ testProbe.quietHoursEnabled ? "on" : "off" }}
      </span>
    </section>

    <section v-if="testProbeHistory.length > 0" class="test-probe-history-card" aria-labelledby="test-probe-history-title">
      <div class="history-card-heading">
        <p>{{ testProbeHistorySource === "api" ? "API test probe history" : "Local test probe history" }}</p>
        <h3 id="test-probe-history-title">Probe gần nhất</h3>
      </div>
      <ul>
        <li v-for="probe in testProbeHistory" :key="probe.id">
          <strong>{{ probe.eventLabel }}</strong>
          <span>{{ probe.status }} · {{ probe.channels.join(", ") || "none" }} · {{ probe.createdAtUtc }}</span>
        </li>
      </ul>
    </section>

    <section v-if="deliveryOutboxSummary" class="delivery-summary-card" aria-labelledby="delivery-summary-title">
      <div class="history-card-heading">
        <p>{{ deliveryOutboxSource === "api" ? "API delivery summary" : "Local delivery summary" }}</p>
        <h3 id="delivery-summary-title">Tổng quan provider queue</h3>
      </div>
      <div class="delivery-summary-grid">
        <span><strong>{{ deliveryOutboxSummary.queuedProviderFree }}</strong>Queued</span>
        <span><strong>{{ deliveryOutboxSummary.claimed }}</strong>Claimed</span>
        <span><strong>{{ deliveryOutboxSummary.failed }}</strong>Failed</span>
        <span><strong>{{ deliveryOutboxSummary.sent }}</strong>Sent</span>
        <span><strong>{{ deliveryOutboxSummary.cancelled }}</strong>Cancelled</span>
      </div>
      <small>
        Total {{ deliveryOutboxSummary.total }}
        <template v-if="deliveryOutboxSummary.oldestQueuedAtUtc"> · Oldest queued {{ deliveryOutboxSummary.oldestQueuedAtUtc }}</template>
        <template v-if="deliveryOutboxSummary.lastFailedAtUtc"> · Last failed {{ deliveryOutboxSummary.lastFailedAtUtc }}</template>
      </small>
    </section>

    <section
      v-if="
        deliveryOutboxRows.length > 0 ||
        deliveryOutboxStatusFilter !== 'all' ||
        deliveryOutboxChannelFilter !== 'all' ||
        deliveryOutboxDigestFilter !== 'all' ||
        deliveryOutboxCreatedWindowFilter !== 'all' ||
        deliveryOutboxEventFilter !== 'all' ||
        deliveryOutboxQuietHoursFilter !== 'all' ||
        deliveryOutboxSourceTypeFilter !== 'all' ||
        deliveryOutboxSourceIdFilter.trim() !== '' ||
        deliveryOutboxCorrelationFilter.trim() !== '' ||
        deliveryOutboxActorFilter.trim() !== '' ||
        deliveryOutboxLastErrorStateFilter !== 'all' ||
        deliveryOutboxClaimStateFilter !== 'all' ||
        deliveryOutboxCompletionStateFilter !== 'all' ||
        deliveryOutboxProviderReferenceStateFilter !== 'all' ||
        deliveryOutboxRetryStateFilter !== 'all' ||
        deliveryOutboxCancelStateFilter !== 'all'
      "
      class="test-probe-history-card"
      aria-labelledby="delivery-outbox-title"
    >
      <div class="history-card-heading">
        <p>{{ deliveryOutboxSource === "api" ? "API delivery outbox" : "Local delivery outbox" }}</p>
        <h3 id="delivery-outbox-title">Provider queue gần nhất</h3>
      </div>
      <div class="delivery-outbox-controls">
        <label>
          <span>Status</span>
          <select v-model="deliveryOutboxStatusFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxStatusOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Channel</span>
          <select v-model="deliveryOutboxChannelFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxChannelOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Digest</span>
          <select v-model="deliveryOutboxDigestFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxDigestOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Queued date</span>
          <select v-model="deliveryOutboxCreatedWindowFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxCreatedWindowOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Event</span>
          <select v-model="deliveryOutboxEventFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxEventOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Quiet hours</span>
          <select v-model="deliveryOutboxQuietHoursFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxQuietHoursOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Source</span>
          <select v-model="deliveryOutboxSourceTypeFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxSourceTypeOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Source ID</span>
          <input
            v-model.trim="deliveryOutboxSourceIdFilter"
            type="search"
            placeholder="Probe UUID"
            @change="loadNotificationDeliveryOutbox"
            @keyup.enter="loadNotificationDeliveryOutbox"
          />
        </label>
        <label>
          <span>Correlation</span>
          <input
            v-model.trim="deliveryOutboxCorrelationFilter"
            type="search"
            placeholder="Correlation ID"
            maxlength="128"
            @change="loadNotificationDeliveryOutbox"
            @keyup.enter="loadNotificationDeliveryOutbox"
          />
        </label>
        <label>
          <span>Actor ID</span>
          <input
            v-model.trim="deliveryOutboxActorFilter"
            type="search"
            placeholder="Actor ID"
            maxlength="128"
            @change="loadNotificationDeliveryOutbox"
            @keyup.enter="loadNotificationDeliveryOutbox"
          />
        </label>
        <label>
          <span>Delivery error</span>
          <select v-model="deliveryOutboxLastErrorStateFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxLastErrorStateOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Claim state</span>
          <select v-model="deliveryOutboxClaimStateFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxClaimStateOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Completion</span>
          <select v-model="deliveryOutboxCompletionStateFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxCompletionStateOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Provider ref</span>
          <select v-model="deliveryOutboxProviderReferenceStateFilter" @change="loadNotificationDeliveryOutbox">
            <option
              v-for="option in deliveryOutboxProviderReferenceStateOptions"
              :key="option.value"
              :value="option.value"
            >
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Retry</span>
          <select v-model="deliveryOutboxRetryStateFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxRetryStateOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
        <label>
          <span>Cancel</span>
          <select v-model="deliveryOutboxCancelStateFilter" @change="loadNotificationDeliveryOutbox">
            <option v-for="option in deliveryOutboxCancelStateOptions" :key="option.value" :value="option.value">
              {{ option.label }}
            </option>
          </select>
        </label>
      </div>
      <p v-if="deliveryOutboxRows.length === 0" class="delivery-outbox-empty">
        Không có provider queue row theo bộ lọc đang chọn.
      </p>
      <ul v-if="deliveryOutboxRows.length > 0" class="delivery-outbox-list">
        <li v-for="row in deliveryOutboxRows" :key="row.id">
          <div>
            <strong>{{ row.eventLabel }}</strong>
            <span>{{ row.status }} · {{ row.channel }} · {{ row.digestMode }} · {{ row.createdAtUtc }}</span>
          </div>
          <div class="delivery-outbox-actions">
            <button
              type="button"
              class="queue-retry-button"
              :disabled="loadingDeliveryOutboxDetailId === row.id"
              @click="viewDeliveryOutboxPayload(row)"
            >
              {{ loadingDeliveryOutboxDetailId === row.id ? "Loading" : "Xem payload" }}
            </button>
            <button
              v-if="canRetryDeliveryOutbox(row.status)"
              type="button"
              class="queue-retry-button"
              :disabled="retryingDeliveryOutboxId === row.id"
              @click="retryDeliveryOutbox(row)"
            >
              Retry
            </button>
            <button
              v-if="canCancelDeliveryOutbox(row.status)"
              type="button"
              class="queue-cancel-button"
              :disabled="cancellingDeliveryOutboxId === row.id"
              @click="cancelDeliveryOutbox(row)"
            >
              {{ cancellingDeliveryOutboxId === row.id ? "Cancelling" : "Cancel queue" }}
            </button>
          </div>
          <pre
            v-if="selectedDeliveryOutboxDetail?.id === row.id"
            class="delivery-outbox-payload"
          >{{ formatProviderPayload(selectedDeliveryOutboxDetail.providerPayloadJson) }}</pre>
        </li>
      </ul>
    </section>
  </section>
</template>

<style scoped>
.notification-preferences-page {
  min-width: 0;
  display: grid;
  gap: var(--space-4);
}

.preferences-header,
.preferences-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.preferences-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  padding: 20px 24px;
}

.preferences-header p,
.preference-panel p,
.event-copy span {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.preferences-header h2,
.preference-panel h3 {
  margin: 0;
  color: var(--color-text-primary);
  font-weight: 900;
}

.preferences-header h2 {
  font-size: 22px;
  line-height: 30px;
}

.test-button {
  min-height: 40px;
  border: 0;
  border-radius: 8px;
  padding: 0 16px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font: inherit;
  font-size: 13px;
  font-weight: 900;
  cursor: pointer;
  white-space: nowrap;
}

.preferences-card {
  display: grid;
  overflow: hidden;
}

.matrix {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(260px, 1fr) repeat(4, minmax(96px, 120px));
  align-items: center;
  gap: 12px;
  padding: 14px 18px;
}

.matrix--header {
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 900;
  line-height: 16px;
  text-transform: uppercase;
}

.matrix--row + .matrix--row {
  border-top: 1px solid var(--color-border-subtle);
}

.event-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.event-copy strong {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.matrix-toggle,
.quiet-toggle {
  border: 0;
  border-radius: var(--radius-pill);
  padding: 3px;
  background: var(--color-border-strong);
  cursor: pointer;
}

.matrix-toggle {
  width: 44px;
  height: 24px;
  justify-self: start;
}

.matrix-toggle span,
.quiet-toggle span {
  display: block;
  border-radius: var(--radius-pill);
  background: var(--color-surface-elevated);
}

.matrix-toggle span {
  width: 18px;
  height: 18px;
}

.matrix-toggle--enabled,
.quiet-toggle--enabled {
  background: var(--color-status-success);
}

.matrix-toggle--enabled span,
.quiet-toggle--enabled span {
  margin-left: auto;
}

.preferences-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 0.72fr) minmax(0, 1fr);
  gap: var(--space-4);
}

.preference-panel {
  align-items: center;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: var(--space-4);
  padding: 18px 20px;
}

.preference-panel--stack {
  align-items: start;
  grid-template-columns: minmax(0, 1fr);
}

.preference-panel h3 {
  font-size: 16px;
  line-height: 22px;
}

.quiet-toggle {
  width: 52px;
  height: 30px;
}

.quiet-toggle span {
  width: 24px;
  height: 24px;
}

.digest-options {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.digest-options button {
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 800;
  cursor: pointer;
}

.digest-options .digest-option--active {
  border-color: color-mix(in srgb, var(--color-brand-primary) 32%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  color: var(--color-brand-primary);
}

.test-button:disabled,
.matrix-toggle:disabled,
.quiet-toggle:disabled,
.digest-options button:disabled {
  cursor: wait;
  opacity: 0.62;
}

.test-button:focus-visible,
.matrix-toggle:focus-visible,
.quiet-toggle:focus-visible,
.digest-options button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

.preference-status {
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

.preference-action-draft-card,
.test-probe-card,
.test-probe-history-card,
.delivery-summary-card {
  display: grid;
  gap: 6px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.preference-action-draft-card {
  border-color: color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.preference-action-draft-card p,
.preference-action-draft-card h3,
.preference-action-draft-card span,
.preference-action-draft-card small,
.test-probe-card p,
.test-probe-card h3,
.test-probe-card span,
.test-probe-history-card p,
.test-probe-history-card h3,
.test-probe-history-card ul,
.delivery-summary-card p,
.delivery-summary-card h3,
.delivery-summary-card small {
  margin: 0;
}

.preference-action-draft-card p,
.preference-action-draft-card span,
.preference-action-draft-card small,
.test-probe-card p,
.test-probe-card span,
.test-probe-history-card p,
.test-probe-history-card span,
.delivery-summary-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.preference-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.preference-action-draft-card h3,
.test-probe-card h3,
.test-probe-history-card h3,
.delivery-summary-card h3 {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 900;
  line-height: 20px;
}

.test-probe-history-card {
  gap: 12px;
}

.delivery-summary-card {
  gap: 12px;
}

.delivery-summary-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 8px;
}

.delivery-summary-grid span {
  min-width: 0;
  display: grid;
  gap: 2px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
  line-height: 15px;
}

.delivery-summary-grid strong {
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 900;
  line-height: 24px;
}

.history-card-heading {
  display: grid;
  gap: 2px;
}

.delivery-outbox-controls {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 8px;
}

.delivery-outbox-controls label {
  min-width: 180px;
  display: grid;
  gap: 4px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.delivery-outbox-controls select {
  min-height: 34px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
  font-weight: 800;
  line-height: 18px;
}

.delivery-outbox-empty {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 800;
  line-height: 18px;
}

.test-probe-history-card ul {
  display: grid;
  gap: 8px;
  padding: 0;
  list-style: none;
}

.test-probe-history-card li {
  display: grid;
  gap: 2px;
}

.delivery-outbox-list li {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: 10px;
}

.delivery-outbox-list li > div {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.delivery-outbox-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 8px;
}

.test-probe-history-card strong {
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
}

.queue-retry-button {
  min-height: 30px;
  border: 1px solid color-mix(in srgb, var(--color-status-warning) 42%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 0 10px;
  background: color-mix(in srgb, var(--color-status-warning) 10%, var(--color-surface-elevated));
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 900;
  cursor: pointer;
}

.queue-cancel-button {
  min-height: 30px;
  border: 1px solid color-mix(in srgb, var(--color-status-danger) 38%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 0 10px;
  background: color-mix(in srgb, var(--color-status-danger) 8%, var(--color-surface-elevated));
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 900;
  cursor: pointer;
}

.queue-retry-button:disabled {
  cursor: wait;
  opacity: 0.62;
}

.queue-cancel-button:disabled {
  cursor: wait;
  opacity: 0.62;
}

.delivery-outbox-payload {
  grid-column: 1 / -1;
  max-height: 220px;
  overflow: auto;
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: ui-monospace, SFMono-Regular, Consolas, "Liberation Mono", monospace;
  font-size: 11px;
  line-height: 16px;
  white-space: pre-wrap;
  overflow-wrap: anywhere;
}

@media (max-width: 980px) {
  .preferences-header,
  .preferences-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .preferences-header {
    display: grid;
  }

  .matrix {
    grid-template-columns: minmax(180px, 1fr) repeat(4, minmax(68px, 1fr));
    gap: 8px;
    padding: 12px;
  }

  .delivery-summary-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 640px) {
  .preferences-header,
  .preferences-card {
    border-radius: 10px;
  }

  .preferences-header {
    padding: 18px 16px;
  }

  .preferences-header h2 {
    font-size: 20px;
    line-height: 28px;
  }

  .preferences-card {
    overflow-x: auto;
  }

  .matrix {
    min-width: 620px;
  }

  .preference-panel {
    padding: 16px;
  }
}
</style>
