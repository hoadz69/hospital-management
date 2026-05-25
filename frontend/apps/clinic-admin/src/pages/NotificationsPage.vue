<script setup lang="ts">
import { computed, ref } from "vue";
import {
  buildNotificationFilterCounts,
  buildNotificationFilters,
  filterNotificationItems,
  notificationsInboxItems,
  markNotificationItemsRead,
  type NotificationFilterValue,
  type NotificationInboxItem,
  type NotificationInboxTone
} from "../components/notificationsInboxModel";

type NotificationActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const activeFilter = ref<NotificationFilterValue>("unread");
const inboxItems = ref<NotificationInboxItem[]>(notificationsInboxItems.map((item) => ({ ...item })));
const notificationActionStatus = ref("");
const notificationActionDraft = ref<NotificationActionDraft | null>(null);
const notificationCounts = computed(() => buildNotificationFilterCounts(inboxItems.value));
const notificationFilters = computed(() => buildNotificationFilters(notificationCounts.value));
const unreadTotal = computed(() => notificationCounts.value.unread);
const visibleItems = computed(() => filterNotificationItems(inboxItems.value, activeFilter.value));

function notificationRowClass(item: NotificationInboxItem) {
  return {
    "notification-row": true,
    "notification-row--unread": item.unread
  };
}

function iconClass(tone: NotificationInboxTone) {
  return `notification-icon notification-icon--${tone}`;
}

function recordNotificationAction(title: string, detail: string) {
  notificationActionDraft.value = {
    title,
    detail,
    backendScope: "Notification list, read-state persistence, realtime sync va audit trail van la backend/provider slice sau."
  };
  notificationActionStatus.value = `${title}: ${detail}`;
}

function selectNotificationFilter(filter: NotificationFilterValue) {
  activeFilter.value = filter;
  const selected = notificationFilters.value.find((item) => item.value === filter);
  recordNotificationAction(
    "Notification filter draft",
    `${selected?.label ?? "Filter"}: da loc inbox local; notification-service list API chua duoc goi.`
  );
}

function recordMarkAllRead() {
  if (unreadTotal.value === 0) {
    recordNotificationAction(
      "Mark read draft",
      "Inbox hien khong con thong bao chua doc; notification-service mark-read API chua duoc goi."
    );
    return;
  }

  const previousUnreadTotal = unreadTotal.value;
  inboxItems.value = markNotificationItemsRead(inboxItems.value);
  recordNotificationAction(
    "Mark read draft",
    `Da danh dau ${previousUnreadTotal} thong bao la da doc trong inbox hien tai; notification-service mark-read API chua duoc goi.`
  );
}
</script>

<template>
  <section class="notifications-page">
    <header class="notifications-header">
      <h2>Inbox ({{ unreadTotal }} chưa đọc)</h2>

      <div class="filter-tabs" role="tablist" aria-label="Notification filters">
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
        Mark all read
      </button>
    </header>

    <p v-if="notificationActionStatus" class="notification-action-status" role="status" aria-live="polite">
      {{ notificationActionStatus }}
    </p>
    <section
      v-if="notificationActionDraft"
      class="notification-action-draft-card"
      aria-labelledby="notification-action-draft-title"
    >
      <p>Local notification draft</p>
      <h2 id="notification-action-draft-title">{{ notificationActionDraft.title }}</h2>
      <span>{{ notificationActionDraft.detail }}</span>
      <small>{{ notificationActionDraft.backendScope }}</small>
    </section>

    <section class="notification-list" aria-label="Notifications inbox">
      <p v-if="visibleItems.length === 0" class="notification-empty-state">
        Không có thông báo phù hợp bộ lọc hiện tại.
      </p>
      <article v-for="item in visibleItems" :key="item.id" :class="notificationRowClass(item)">
        <span v-if="item.unread" class="unread-dot" aria-label="Unread notification"></span>

        <span :class="iconClass(item.tone)" aria-hidden="true">{{ item.icon }}</span>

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
  gap: 12px;
}

.notifications-header {
  min-width: 0;
  display: flex;
  min-height: 52px;
  align-items: center;
  gap: 12px;
}

.notifications-header h2 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
  white-space: nowrap;
}

.filter-tabs {
  min-width: 0;
  display: flex;
  width: max-content;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.filter-tabs button {
  border: 0;
  border-radius: 6px;
  padding: 6px 12px;
  color: var(--color-text-secondary);
  background: transparent;
  font: inherit;
  font-size: 11px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.filter-tabs button.active {
  color: var(--color-on-brand);
  background: var(--color-brand-primary);
}

.header-spacer {
  flex: 1 1 auto;
  min-width: 0;
}

.mark-read-button {
  min-height: 30px;
  border: 0;
  border-radius: 6px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
  white-space: nowrap;
}

.mark-read-button:disabled {
  cursor: not-allowed;
  opacity: 0.58;
}

.mark-read-button:focus-visible,
.filter-tabs button:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 36%, transparent);
  outline-offset: 3px;
}

.notification-action-status {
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

.notification-action-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-warning) 28%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-warning) 7%, var(--color-surface-elevated));
}

.notification-action-draft-card p,
.notification-action-draft-card h2,
.notification-action-draft-card span,
.notification-action-draft-card small {
  margin: 0;
}

.notification-action-draft-card p {
  color: var(--color-status-warning);
  font-size: 11px;
  font-weight: 900;
  letter-spacing: 0;
  line-height: 15px;
  text-transform: uppercase;
}

.notification-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.notification-action-draft-card span,
.notification-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.notification-list {
  min-width: 0;
  overflow: hidden;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.notification-row {
  min-width: 0;
  display: grid;
  grid-template-columns: 8px auto minmax(0, 1fr) auto;
  align-items: start;
  gap: 12px;
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px 18px;
  background: var(--color-surface-elevated);
}

.notification-row:first-child {
  border-top: 0;
}

.notification-row--unread {
  background: color-mix(in srgb, var(--color-surface-muted) 72%, var(--color-surface-elevated));
}

.unread-dot {
  width: 8px;
  height: 8px;
  margin-top: 4px;
  border-radius: var(--radius-pill);
  background: var(--color-brand-primary);
}

.notification-row:not(.notification-row--unread) .unread-dot {
  visibility: hidden;
}

.notification-icon {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--notification-icon-color, var(--color-brand-primary));
  color: var(--color-on-brand);
  font-size: 12px;
  font-weight: 900;
  line-height: 1;
  text-align: center;
}

.notification-icon--success {
  --notification-icon-color: var(--color-status-success);
}

.notification-icon--payment {
  --notification-icon-color: var(--color-status-success);
}

.notification-icon--danger {
  --notification-icon-color: var(--color-status-danger);
}

.notification-icon--warning {
  --notification-icon-color: var(--color-status-warning);
}

.notification-icon--info {
  --notification-icon-color: var(--color-brand-primary);
}

.notification-copy {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.notification-copy h3,
.notification-copy p {
  margin: 0;
}

.notification-copy h3 {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 900;
  line-height: 18px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.notification-copy p {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.notification-row time {
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 15px;
  white-space: nowrap;
}

.notification-empty-state {
  margin: 0;
  padding: 18px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  text-align: center;
}

@media (max-width: 900px) {
  .notifications-header {
    align-items: flex-start;
    flex-direction: column;
  }

  .filter-tabs {
    width: 100%;
    overflow-x: auto;
  }

  .filter-tabs button {
    flex: 1 0 auto;
  }

  .header-spacer {
    display: none;
  }
}

@media (max-width: 640px) {
  .notification-list {
    border-radius: 10px;
  }

  .notification-row {
    grid-template-columns: auto minmax(0, 1fr);
    gap: 10px;
    padding: 14px;
  }

  .unread-dot {
    position: absolute;
  }

  .notification-row {
    position: relative;
  }

  .notification-icon {
    width: 34px;
    height: 34px;
  }

  .notification-copy h3 {
    white-space: normal;
  }

  .notification-row time {
    grid-column: 2;
  }

}
</style>
