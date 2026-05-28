export type TenantNotificationType = "booking" | "payment" | "alert";

export type TenantNotificationTone = "success" | "payment" | "danger" | "warning" | "info";

export type TenantNotificationInboxItem = {
  id: string;
  tenantId: string;
  title: string;
  message: string;
  type: TenantNotificationType;
  tone: TenantNotificationTone;
  icon: string;
  isRead: boolean;
  createdAtUtc: string;
  readAtUtc: string | null;
  source: string;
};

export type TenantNotificationInboxResponse = {
  items: TenantNotificationInboxItem[];
  total: number;
  unread: number;
};

export type TenantNotificationListQuery = {
  type?: TenantNotificationType;
  unreadOnly?: boolean;
  limit?: number;
};

export type MarkTenantNotificationsReadRequest = {
  notificationIds?: string[] | null;
  auditReason: string;
};

export type MarkTenantNotificationsReadResponse = {
  markedRead: number;
  readAtUtc: string;
};

export type NotificationPreferenceChannelValue = "in-app" | "email" | "sms" | "zalo-oa";

export type NotificationDigestModeValue = "realtime" | "hourly" | "daily-summary";

export type TenantNotificationPreferenceItem = {
  eventId: string;
  eventLabel: string;
  eventDescription: string;
  enabledChannels: NotificationPreferenceChannelValue[];
};

export type TenantNotificationQuietHoursPreference = {
  enabled: boolean;
  start: string;
  end: string;
};

export type TenantNotificationPreferencesResponse = {
  items: TenantNotificationPreferenceItem[];
  quietHours: TenantNotificationQuietHoursPreference;
  digestMode: NotificationDigestModeValue;
  source: string;
};

export type UpdateTenantNotificationPreferenceItem = {
  eventId: string;
  enabledChannels: NotificationPreferenceChannelValue[];
};

export type UpdateTenantNotificationPreferencesRequest = {
  items: UpdateTenantNotificationPreferenceItem[];
  quietHours: TenantNotificationQuietHoursPreference;
  digestMode: NotificationDigestModeValue;
  auditReason: string;
};

export type UpdateTenantNotificationPreferencesResponse = {
  updated: number;
  updatedAtUtc: string;
};

export type RegisterTenantNotificationTestProbeRequest = {
  eventId: string;
  channels: NotificationPreferenceChannelValue[];
  digestMode: NotificationDigestModeValue;
  quietHoursEnabled: boolean;
  auditReason: string;
};

export type TenantNotificationTestProbeResponse = {
  id: string;
  tenantId: string;
  eventId: string;
  eventLabel: string;
  channels: NotificationPreferenceChannelValue[];
  digestMode: NotificationDigestModeValue;
  quietHoursEnabled: boolean;
  status: string;
  createdAtUtc: string;
  source: string;
};

export type TenantNotificationTestProbeListResponse = {
  items: TenantNotificationTestProbeResponse[];
  total: number;
};

export type TenantNotificationDeliveryOutboxItem = {
  id: string;
  tenantId: string;
  sourceType: string;
  sourceId: string;
  eventId: string;
  eventLabel: string;
  channel: NotificationPreferenceChannelValue;
  digestMode: NotificationDigestModeValue;
  quietHoursEnabled: boolean;
  status: string;
  createdAtUtc: string;
  source: string;
};

export type TenantNotificationDeliveryOutboxDetailResponse = TenantNotificationDeliveryOutboxItem & {
  providerPayloadJson: string;
};

export type RetryTenantNotificationDeliveryOutboxRequest = {
  requestedBy: string;
  reason: string;
};

export type CancelTenantNotificationDeliveryOutboxRequest = {
  requestedBy: string;
  reason: string;
};

export type TenantNotificationDeliveryOutboxListResponse = {
  items: TenantNotificationDeliveryOutboxItem[];
  total: number;
};

export type NotificationDeliveryOutboxCreatedWindowValue = "last-30-days" | "days-31-90" | "older-than-90-days";
export type NotificationDeliveryOutboxQuietHoursStateValue = "enabled" | "disabled";
export type NotificationDeliveryOutboxSourceTypeValue = "test-probe";
export type NotificationDeliveryOutboxLastErrorStateValue = "present" | "absent";
export type NotificationDeliveryOutboxClaimStateValue = "claimed" | "unclaimed";
export type NotificationDeliveryOutboxCompletionStateValue = "completed" | "open";
export type NotificationDeliveryOutboxProviderReferenceStateValue = "present" | "absent";
export type NotificationDeliveryOutboxRetryStateValue = "present" | "absent";
export type NotificationDeliveryOutboxCancelStateValue = "present" | "absent";

export type TenantNotificationDeliveryOutboxListQuery = {
  limit?: number;
  status?: string;
  channel?: NotificationPreferenceChannelValue;
  digestMode?: NotificationDigestModeValue;
  createdWindow?: NotificationDeliveryOutboxCreatedWindowValue;
  eventId?: string;
  quietHoursState?: NotificationDeliveryOutboxQuietHoursStateValue;
  sourceType?: NotificationDeliveryOutboxSourceTypeValue;
  sourceId?: string;
  deliveryCorrelationId?: string;
  deliveryActorId?: string;
  lastErrorState?: NotificationDeliveryOutboxLastErrorStateValue;
  claimState?: NotificationDeliveryOutboxClaimStateValue;
  completionState?: NotificationDeliveryOutboxCompletionStateValue;
  providerReferenceState?: NotificationDeliveryOutboxProviderReferenceStateValue;
  retryState?: NotificationDeliveryOutboxRetryStateValue;
  cancelState?: NotificationDeliveryOutboxCancelStateValue;
};

export type TenantNotificationDeliveryOutboxSummaryResponse = {
  tenantId: string;
  total: number;
  queuedProviderFree: number;
  claimed: number;
  failed: number;
  sent: number;
  cancelled: number;
  oldestQueuedAtUtc: string | null;
  lastFailedAtUtc: string | null;
  source: string;
};
