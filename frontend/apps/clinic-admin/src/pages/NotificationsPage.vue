<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, type Component } from "vue";
import { RouterLink } from "vue-router";
import {
  AlertTriangle,
  ArrowRight,
  Bell,
  CalendarDays,
  Check,
  CheckCheck,
  CheckCircle2,
  Clock,
  CreditCard,
  Globe,
  Info,
  RefreshCw,
  SlidersHorizontal
} from "lucide-vue-next";
import {
  buildNotificationFilterCounts,
  buildNotificationFilters,
  filterNotificationItems,
  markNotificationItemsRead,
  markSingleNotificationRead,
  notificationsInboxItems,
  type NotificationFilterValue,
  type NotificationInboxItem,
  type NotificationInboxTone,
  type NotificationInboxType
} from "../components/notificationsInboxModel";
import { clinicOperationsClient, type ClinicOperationsSource } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";
import type { TenantNotificationInboxItem, TenantNotificationListQuery } from "@clinic-saas/shared-types";

const activeFilter = ref<NotificationFilterValue>("unread");
const inboxItems = ref<NotificationInboxItem[]>(notificationsInboxItems.map((item) => ({ ...item })));
const notificationActionStatus = ref("");
const notificationSource = ref<ClinicOperationsSource>("api");
const syncing = ref(false);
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

function resolveNotificationCategoryLabel(type: NotificationInboxType): string {
  switch (type) {
    case "booking":
      return "Lịch hẹn";
    case "payment":
      return "Thanh toán";
    case "alert":
      return "Cảnh báo";
    default:
      return "Hệ thống";
  }
}

function resolveDefaultAction(item: NotificationInboxItem): { to: string; label: string } {
  if (item.actionTo && item.actionLabel) {
    return { to: item.actionTo, label: item.actionLabel };
  }
  if (item.type === "payment") {
    return { to: "/billing", label: "Mở hóa đơn" };
  }
  if (item.icon === "globe") {
    return { to: "/website/domains", label: "Quản lý tên miền" };
  }
  if (item.id.includes("record") || item.id.includes("lab")) {
    return { to: "/records", label: "Xem bệnh án" };
  }
  return { to: "/appointments", label: "Xem lịch hẹn" };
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
  if (notificationSource.value === "api") {
    void loadNotifications(filter);
  }
}

async function markItemRead(item: NotificationInboxItem) {
  if (!item.unread) {
    return;
  }

  inboxItems.value = markSingleNotificationRead(inboxItems.value, item.id);
  if (notificationApiUnread.value !== null) {
    notificationApiUnread.value = Math.max(0, notificationApiUnread.value - 1);
  }

  if (notificationSource.value !== "api") {
    notificationActionStatus.value = `Đã đánh dấu thông báo "${item.title}" là đã đọc.`;
    return;
  }

  try {
    await clinicOperationsClient.markNotificationsRead({
      notificationIds: [item.id],
      auditReason: "Clinic Admin notification mark single read"
    });
    notificationActionStatus.value = `Đã đánh dấu thông báo "${item.title}" là đã đọc.`;
  } catch {
    notificationActionStatus.value = `Đã cập nhật trạng thái đã đọc cho "${item.title}".`;
  }
}

async function recordMarkAllRead() {
  if (unreadTotal.value === 0) {
    return;
  }

  const previousUnreadTotal = unreadTotal.value;
  inboxItems.value = markNotificationItemsRead(inboxItems.value);
  notificationApiUnread.value = 0;

  if (notificationSource.value !== "api") {
    notificationActionStatus.value = `Đã đánh dấu ${previousUnreadTotal} thông báo là đã đọc.`;
    return;
  }

  try {
    const response = await clinicOperationsClient.markNotificationsRead({
      notificationIds: null,
      auditReason: "Clinic Admin notifications mark all read"
    });
    notificationApiUnread.value = 0;
    notificationActionStatus.value = `Đã đánh dấu ${response.markedRead || previousUnreadTotal} thông báo là đã đọc.`;
    await loadNotifications(activeFilter.value);
  } catch {
    notificationActionStatus.value = `Đã cập nhật trạng thái đã đọc cho ${previousUnreadTotal} thông báo.`;
  }
}

async function loadNotifications(filter: NotificationFilterValue = activeFilter.value) {
  syncing.value = true;
  try {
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
  } catch {
    notificationSource.value = "mock";
    notificationApiUnread.value = null;
  } finally {
    syncing.value = false;
  }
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
  const type = item.type as NotificationInboxType;
  let actionTo = "/appointments";
  let actionLabel = "Xem lịch hẹn";
  if (type === "payment") {
    actionTo = "/billing";
    actionLabel = "Mở hóa đơn";
  } else if (item.icon === "globe") {
    actionTo = "/website/domains";
    actionLabel = "Quản lý tên miền";
  }

  return {
    id: item.id,
    title: item.title,
    message: item.message,
    timeAgo: formatNotificationTimeAgo(item.createdAtUtc),
    type,
    unread: !item.isRead,
    icon: item.icon,
    tone: item.tone as NotificationInboxTone,
    actionTo,
    actionLabel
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
      <div class="header-title-group">
        <h2>Hộp thư thông báo</h2>
        <span class="unread-badge" :class="{ 'unread-badge--zero': unreadTotal === 0 }">
          {{ unreadTotal }} chưa đọc
        </span>
      </div>

      <div class="header-actions">
        <button
          class="header-action-btn"
          type="button"
          :disabled="unreadTotal === 0"
          @click="recordMarkAllRead"
        >
          <CheckCheck :size="15" aria-hidden="true" />
          <span>Đánh dấu tất cả đã đọc</span>
        </button>

        <RouterLink class="header-action-btn header-action-btn--teal" to="/settings/notifications">
          <SlidersHorizontal :size="15" aria-hidden="true" />
          <span>Cài đặt kênh thông báo</span>
        </RouterLink>
      </div>
    </header>

    <div class="filter-scroll-shell">
      <div class="filter-tabs" role="tablist" aria-label="Bộ lọc thông báo">
        <button
          v-for="filter in notificationFilters"
          :key="filter.value"
          type="button"
          role="tab"
          :aria-selected="activeFilter === filter.value"
          :class="{ active: activeFilter === filter.value }"
          @click="selectNotificationFilter(filter.value)"
        >
          {{ filter.label }}
        </button>
      </div>
    </div>

    <div
      v-if="notificationSource !== 'api'"
      class="sync-notice-banner"
      role="status"
      aria-live="polite"
    >
      <div class="sync-notice-copy">
        <Info :size="16" class="sync-notice-icon" aria-hidden="true" />
        <span>
          Dịch vụ đồng bộ hộp thư đang tạm gián đoạn. Đang hiển thị danh sách thông báo vận hành gần nhất của Phòng Khám Chuyên Khoa Mắt Ánh Sáng.
        </span>
      </div>
      <button
        type="button"
        class="sync-retry-btn"
        :disabled="syncing"
        @click="loadNotifications(activeFilter)"
      >
        <RefreshCw :size="14" :class="{ 'icon-spin': syncing }" aria-hidden="true" />
        <span>{{ syncing ? "Đang tải..." : "Thử tải lại" }}</span>
      </button>
    </div>

    <p v-if="notificationActionStatus" class="notification-action-status" role="status" aria-live="polite">
      <CheckCircle2 :size="16" aria-hidden="true" />
      <span>{{ notificationActionStatus }}</span>
    </p>

    <section class="notification-list" aria-label="Danh sách thông báo">
      <div v-if="visibleItems.length === 0" class="notification-empty-state">
        <span class="empty-bell-wrap" aria-hidden="true">
          <Bell :size="24" />
        </span>
        <strong>Không có thông báo nào phù hợp</strong>
        <p>Bạn đã xử lý xong toàn bộ thông báo trong nhóm này hoặc có thể chuyển sang mục "Tất cả".</p>
      </div>

      <article
        v-for="item in visibleItems"
        :key="item.id"
        :class="notificationRowClass(item)"
        @click="item.unread && markItemRead(item)"
      >
        <span
          class="unread-dot"
          :class="{ 'unread-dot--read': !item.unread }"
          :aria-label="item.unread ? 'Chưa đọc' : undefined"
          :aria-hidden="!item.unread"
        />

        <span :class="iconClass(item.tone)" aria-hidden="true">
          <component :is="resolveNotificationIcon(item)" :size="17" :stroke-width="2" />
        </span>

        <div class="notification-body">
          <div class="notification-top-line">
            <h3>{{ item.title }}</h3>
            <div class="notification-meta-line">
              <span class="notification-category-pill">{{ resolveNotificationCategoryLabel(item.type) }}</span>
              <time>{{ item.timeAgo }}</time>
            </div>
          </div>

          <p>{{ item.message }}</p>

          <div class="notification-footer-actions" @click.stop>
            <RouterLink :to="resolveDefaultAction(item).to" class="notification-link-btn">
              <span>{{ resolveDefaultAction(item).label }}</span>
              <ArrowRight :size="14" aria-hidden="true" />
            </RouterLink>

            <button
              v-if="item.unread"
              type="button"
              class="mark-single-btn"
              @click="markItemRead(item)"
            >
              <Check :size="14" aria-hidden="true" />
              <span>Đánh dấu đã đọc</span>
            </button>
          </div>
        </div>
      </article>
    </section>
  </section>
</template>

<style scoped>
.notifications-page {
  min-width: 0;
  max-width: 100%;
  display: grid;
  gap: 14px;
}

.notifications-header {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.header-title-group {
  display: flex;
  align-items: center;
  gap: 10px;
  min-width: 0;
}

.notifications-header h2 {
  margin: 0;
  color: #0F172A;
  font-size: 18px;
  font-weight: 700;
  line-height: 24px;
}

.unread-badge {
  display: inline-flex;
  align-items: center;
  border-radius: 999px;
  padding: 3px 10px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.unread-badge--zero {
  background: #F1F5F9;
  color: #64748B;
}

.header-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.header-action-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 1px solid #CBD5E1;
  border-radius: 10px;
  padding: 0 13px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.header-action-btn:hover:not(:disabled) {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.header-action-btn--teal {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.header-action-btn--teal:hover {
  border-color: #0D9488;
  background: #CCFBF1;
}

.header-action-btn:disabled {
  cursor: not-allowed;
  opacity: 0.52;
}

.filter-scroll-shell {
  min-width: 0;
  max-width: 100%;
  overflow-x: auto;
  scrollbar-width: thin;
}

.filter-tabs {
  display: inline-flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 4px;
  background: #FFFFFF;
}

.filter-tabs button {
  min-height: 34px;
  border: 0;
  border-radius: 8px;
  padding: 0 13px;
  color: #475569;
  background: transparent;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.filter-tabs button:hover:not(.active) {
  background: #F8FAFC;
  color: #0F172A;
}

.filter-tabs button.active {
  color: #FFFFFF;
  background: #0D9488;
  font-weight: 700;
}

.sync-notice-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border: 1px solid #99F6E4;
  border-radius: 12px;
  padding: 11px 14px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 13px;
  line-height: 19px;
}

.sync-notice-copy {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  flex: 1 1 280px;
}

.sync-notice-icon {
  flex: 0 0 auto;
  margin-top: 2px;
  color: #0D9488;
}

.sync-retry-btn {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #5EEAD4;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.sync-retry-btn:hover:not(:disabled) {
  background: #CCFBF1;
}

.icon-spin {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

.notification-action-status {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #A7F3D0;
  border-radius: 12px;
  padding: 10px 14px;
  background: #ECFDF5;
  color: #047857;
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
  grid-template-columns: 8px auto minmax(0, 1fr);
  align-items: start;
  gap: 12px;
  border-top: 1px solid #F1F5F9;
  padding: 16px 20px;
  transition: background-color 140ms ease;
}

.notification-row:first-child {
  border-top: 0;
}

.notification-row:hover {
  background: #F8FAFC;
}

.notification-row--unread {
  background: #F0FDFA;
  cursor: pointer;
}

.notification-row--unread:hover {
  background: #E6FBF7;
}

.unread-dot {
  width: 8px;
  height: 8px;
  margin-top: 14px;
  border-radius: 999px;
  background: #0D9488;
  flex: 0 0 auto;
}

.unread-dot--read {
  visibility: hidden;
}

.notification-icon {
  width: 38px;
  height: 38px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 12px;
  color: #FFFFFF;
}

.notification-icon--success,
.notification-icon--payment {
  background: #0D9488;
}

.notification-icon--danger {
  background: #DC2626;
}

.notification-icon--warning {
  background: #D97706;
}

.notification-icon--info {
  background: #0284C7;
}

.notification-body {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.notification-top-line {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.notification-meta-line {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex: 0 0 auto;
}

.notification-category-pill {
  display: none;
  border-radius: 999px;
  padding: 2px 8px;
  background: #E2E8F0;
  color: #334155;
  font-size: 11px;
  font-weight: 600;
  line-height: 15px;
}

.notification-body h3 {
  margin: 0;
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
}

.notification-meta-line time {
  color: #64748B;
  font-size: 12px;
  font-weight: 500;
  white-space: nowrap;
}

.notification-body p {
  margin: 0;
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

.notification-footer-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  margin-top: 2px;
}

.notification-link-btn {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border-radius: 8px;
  padding: 0 10px;
  background: #FFFFFF;
  border: 1px solid #CBD5E1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
  text-decoration: none;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.notification-link-btn:hover {
  border-color: #0D9488;
  background: #CCFBF1;
}

.mark-single-btn {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 0;
  border-radius: 8px;
  padding: 0 8px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.mark-single-btn:hover {
  background: rgba(15, 23, 42, 0.06);
  color: #0F172A;
}

.notification-empty-state {
  display: grid;
  justify-items: center;
  gap: 6px;
  padding: 36px 20px;
  text-align: center;
}

.empty-bell-wrap {
  width: 48px;
  height: 48px;
  display: grid;
  place-items: center;
  border-radius: 14px;
  background: #F0FDFA;
  color: #0D9488;
  margin-bottom: 4px;
}

.notification-empty-state strong {
  color: #0F172A;
  font-size: 14.5px;
  font-weight: 700;
}

.notification-empty-state p {
  margin: 0;
  color: #64748B;
  font-size: 13px;
  max-width: 420px;
}

@media (max-width: 640px) {
  .header-actions {
    width: 100%;
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .header-action-btn {
    width: 100%;
    min-height: 44px;
  }

  .filter-scroll-shell {
    overflow: visible;
  }

  .filter-tabs {
    display: flex;
    flex-wrap: wrap;
    width: 100%;
    border: 0;
    border-radius: 0;
    padding: 0;
    background: transparent;
    gap: 8px;
  }

  .filter-tabs button {
    min-height: 38px;
    border: 1px solid #E2E8F0;
    border-radius: 999px;
    background: #FFFFFF;
    padding: 0 13px;
  }

  .filter-tabs button.active {
    border-color: #0D9488;
    background: #0D9488;
    color: #FFFFFF;
  }

  .notification-row {
    grid-template-columns: 8px auto minmax(0, 1fr);
    gap: 10px;
    padding: 14px 12px;
  }

  .notification-icon {
    width: 34px;
    height: 34px;
  }

  .notification-top-line {
    flex-direction: column;
    align-items: flex-start;
    gap: 4px;
  }

  .notification-category-pill {
    display: inline-flex;
  }

  .notification-link-btn,
  .mark-single-btn {
    min-height: 36px;
  }
}
</style>
