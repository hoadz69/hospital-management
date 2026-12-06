<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, type Component } from "vue";
import { AlertTriangle, Bell, CalendarDays, CheckCheck, CheckCircle2, Clock, CreditCard, Globe } from "lucide-vue-next";
import {
  buildNotificationFilterCounts,
  buildNotificationFilters,
  filterNotificationItems,
  notificationsInboxItems,
  markNotificationItemsRead,
  type NotificationFilterValue,
  type NotificationInboxItem,
  type NotificationInboxType,
  type NotificationInboxTone
} from "../components/notificationsInboxModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";
import type { TenantNotificationInboxItem, TenantNotificationListQuery } from "@clinic-saas/shared-types";

const activeFilter = ref<NotificationFilterValue>("unread");
const inboxItems = ref<NotificationInboxItem[]>(notificationsInboxItems.map((item) => ({ ...item })));
const notificationActionStatus = ref("");
const notificationSource = ref<ClinicOperationsSource>("mock");
const notificationApiUnread = ref<number | null>(null);
const notificationCounts = computed(() => buildNotificationFilterCounts(inboxItems.value));
const notificationFilters = computed(() => buildNotificationFilters(notificationCounts.value));
const unreadTotal = computed(() => notificationApiUnread.value ?? notificationCounts.value.unread);
const visibleItems = computed(() => filterNotificationItems(inboxItems.value, activeFilter.value));

let unsubscribeNotificationRealtime: (() => void) | null = null;

function resolveNotificationIcon(item: NotificationInboxItem): Component {
  if (item.icon === "check" || item.tone === "success") return CheckCircle2;
  if (item.icon === "card" || item.type === "payment") return CreditCard;
  if (item.icon === "alert" || item.tone === "danger") return AlertTriangle;
  if (item.icon === "clock" || item.tone === "warning") return Clock;
  if (item.icon === "globe") return Globe;
  if (item.type === "booking") return CalendarDays;
  return Bell;
}

onMounted(() => {
  void loadNotifications();
  unsubscribeNotificationRealtime = clinicRealtimeService.subscribe("notification.created", () => {
    notificationActionStatus.value = "Có thông báo mới theo thời gian thực; đã làm mới danh sách.";
    void loadNotifications(activeFilter.value);
  });
});

onUnmounted(() => {
  unsubscribeNotificationRealtime?.();
  unsubscribeNotificationRealtime = null;
});

function notificationRowClass(item: NotificationInboxItem) {
  return {
    "notification-row": true,
    "notification-row--unread": item.unread
  };
}

function iconClass(tone: NotificationInboxTone) {
  return `notification-icon notification-icon--${tone}`;
}

function selectNotificationFilter(filter: NotificationFilterValue) {
  activeFilter.value = filter;
  void loadNotifications(filter);
}

async function recordMarkAllRead() {
  if (unreadTotal.value === 0) {
    return;
  }

  const previousUnreadTotal = unreadTotal.value;
  inboxItems.value = markNotificationItemsRead(inboxItems.value);
  if (notificationSource.value !== "api") {
    notificationActionStatus.value = `Đã đánh dấu ${previousUnreadTotal} thông báo là đã đọc.`;
    return;
  }

  try {
    const response = await clinicOperationsClient.markNotificationsRead({
      notificationIds: null,
      auditReason: "Clinic Admin notifications mark all read"
    });
    notificationApiUnread.value = Math.max(0, unreadTotal.value - response.markedRead);
    notificationActionStatus.value = `Đã đánh dấu ${response.markedRead} thông báo là đã đọc.`;
    await loadNotifications(activeFilter.value);
  } catch {
    notificationActionStatus.value = `Đã cập nhật trạng thái đã đọc cho ${previousUnreadTotal} thông báo.`;
  }
}

async function loadNotifications(filter: NotificationFilterValue = activeFilter.value) {
  const result = await clinicOperationsClient.listNotifications(createNotificationQuery(filter));
  if (result.source !== "api") {
    notificationSource.value = "mock";
    notificationApiUnread.value = null;
    return;
  }

  notificationSource.value = "api";
  notificationApiUnread.value = result.unread ?? result.items.filter((item) => !item.isRead).length;
  inboxItems.value = result.items.map(toNotificationInboxItem);
  clinicRealtimeService.resetUnreadDelta();
}

function createNotificationQuery(filter: NotificationFilterValue): TenantNotificationListQuery {
  if (filter === "unread") {
    return { unreadOnly: true, limit: 50 };
  }
  if (filter === "booking" || filter === "payment" || filter === "alert") {
    return { type: filter, limit: 50 };
  }
  return { limit: 50 };
}

function toNotificationInboxItem(item: TenantNotificationInboxItem): NotificationInboxItem {
  return {
    id: item.id,
    title: item.title,
    message: item.message,
    timeAgo: formatNotificationTimeAgo(item.createdAtUtc),
    type: item.type as NotificationInboxType,
    unread: !item.isRead,
    icon: item.icon,
    tone: item.tone as NotificationInboxTone
  };
}

function formatNotificationTimeAgo(value: string) {
  const timestamp = Date.parse(value);
  if (!Number.isFinite(timestamp)) {
    return "Vừa cập nhật";
  }

  const minutes = Math.max(0, Math.floor((Date.now() - timestamp) / 60000));
  if (minutes < 60) {
    return `${Math.max(1, minutes)} phút trước`;
  }
  const hours = Math.floor(minutes / 60);
  if (hours < 24) {
    return `${hours} giờ trước`;
  }
  return `${Math.floor(hours / 24)} ngày trước`;
}
</script>

<template>
  <section class="notifications-page">
    <header class="notifications-header">
      <h2>Hộp thư thông báo ({{ unreadTotal }} chưa đọc)</h2>

      <div class="filter-tabs" role="tablist" aria-label="Bộ lọc thông báo">
        <button
          v-for="filter in notificationFilters"
          :key="filter.value"
          type="button"
          :class="{ active: activeFilter === filter.value }"
          @click="selectNotificationFilter(filter.value)"
        >
          {{ filter.label }}
        </button>
      </div>

      <span class="header-spacer" aria-hidden="true"></span>

      <button class="mark-read-button" type="button" :disabled="unreadTotal === 0" @click="recordMarkAllRead">
        <CheckCheck :size="15" aria-hidden="true" />
        <span>Đánh dấu đã đọc tất cả</span>
      </button>
    </header>

    <p v-if="notificationActionStatus" class="notification-action-status" role="status" aria-live="polite">
      {{ notificationActionStatus }}
    </p>

    <section class="notification-list" aria-label="Danh sách thông báo">
      <p v-if="visibleItems.length === 0" class="notification-empty-state">
        Không có thông báo nào phù hợp với bộ lọc hiện tại.
      </p>
      <article v-for="item in visibleItems" :key="item.id" :class="notificationRowClass(item)">
        <span v-if="item.unread" class="unread-dot" aria-label="Chưa đọc"></span>
        <span v-else class="unread-dot unread-dot--read" aria-hidden="true"></span>

        <span :class="iconClass(item.tone)" aria-hidden="true">
          <component :is="resolveNotificationIcon(item)" :size="17" :stroke-width="2" />
        </span>

        <div class="notification-copy">
          <h3>{{ item.title }}</h3>
          <p>{{ item.message }}</p>
        </div>

        <time>{{ item.timeAgo }}</time>
      </article>
    </section>
  </section>
</template>

<style scoped>
.notifications-page {
  display: grid;
  gap: 14px;
}

.notifications-header {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
}

.notifications-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
  font-weight: 800;
  white-space: nowrap;
}

.filter-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 4px;
  background: #FFFFFF;
}

.filter-tabs button {
  border: 0;
  border-radius: 7px;
  padding: 6px 12px;
  color: #475569;
  background: transparent;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.filter-tabs button.active {
  color: #FFFFFF;
  background: #0D9488;
  font-weight: 700;
}

.header-spacer {
  flex: 1 1 auto;
}

.mark-read-button {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.mark-read-button:hover:not(:disabled) {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.mark-read-button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.notification-action-status {
  margin: 0;
  border: 1px solid #99F6E4;
  border-radius: 10px;
  padding: 10px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.notification-list {
  overflow: hidden;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  background: #FFFFFF;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.notification-row {
  display: grid;
  grid-template-columns: 8px auto minmax(0, 1fr) auto;
  align-items: start;
  gap: 12px;
  border-top: 1px solid #F1F5F9;
  padding: 16px 20px;
}

.notification-row:first-child {
  border-top: 0;
}

.notification-row--unread {
  background: #F0FDFA;
}

.unread-dot {
  width: 8px;
  height: 8px;
  margin-top: 14px;
  border-radius: 999px;
  background: #0D9488;
}

.unread-dot--read {
  visibility: hidden;
}

.notification-icon {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  color: #FFFFFF;
}

.notification-icon--success,
.notification-icon--payment { background: #0D9488; }
.notification-icon--danger { background: #DC2626; }
.notification-icon--warning { background: #D97706; }
.notification-icon--info { background: #0284C7; }

.notification-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.notification-copy h3 {
  margin: 0;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 700;
}

.notification-copy p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 19px;
}

.notification-row time {
  color: #64748B;
  font-size: 12px;
  white-space: nowrap;
}

.notification-empty-state {
  margin: 0;
  padding: 28px;
  color: #64748B;
  font-size: 13px;
  text-align: center;
}

@media (max-width: 640px) {
  .notification-row {
    grid-template-columns: auto minmax(0, 1fr);
    padding: 14px;
  }

  .unread-dot {
    display: none;
  }

  .notification-row time {
    grid-column: 2;
  }
}
</style>
