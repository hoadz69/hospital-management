export type ClinicRealtimeEventName =
  | "appointment.updated"
  | "notification.created"
  | "dashboard.kpi_refreshed";

export type ClinicRealtimeConnectionState =
  | "idle"
  | "connecting"
  | "connected"
  | "reconnecting"
  | "degraded"
  | "offline";

export type ClinicRealtimeEnvelope<TPayload = unknown> = {
  eventId: string;
  tenantId: string;
  eventName: ClinicRealtimeEventName;
  occurredAtUtc: string;
  correlationId: string | null;
  payload: TPayload;
};
