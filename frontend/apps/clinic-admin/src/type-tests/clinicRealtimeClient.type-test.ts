import {
  createClinicRealtimeClient,
  createPlaceholderClinicJwt,
  type ClinicRealtimeClient,
  type ClinicRealtimeClientOptions
} from "@clinic-saas/api-client";
import type {
  ClinicRealtimeConnectionState,
  ClinicRealtimeEnvelope,
  ClinicRealtimeEventName
} from "@clinic-saas/shared-types";
import {
  clinicRealtimeService,
  createClinicRealtimeService,
  type ClinicRealtimeService
} from "../services/clinicRealtimeService";

type AppointmentUpdatedPayload = {
  appointmentId: string;
  status: "confirmed" | "cancelled";
};

type NotificationCreatedPayload = {
  notificationId: string;
  title: string;
};

const eventNames: ClinicRealtimeEventName[] = [
  "appointment.updated",
  "notification.created",
  "dashboard.kpi_refreshed"
];

const connectionStates: ClinicRealtimeConnectionState[] = [
  "idle",
  "connecting",
  "connected",
  "reconnecting",
  "degraded",
  "offline"
];

function assertRealtimeClientContracts() {
  const testJwt = createPlaceholderClinicJwt({
    tenantId: "11111111-1111-1111-1111-111111111111",
    role: "clinic.admin",
    userId: "clinic-admin-type-test"
  });
  testJwt satisfies string;

  const options: ClinicRealtimeClientOptions = {
    hubBaseUrl: "http://127.0.0.1:5035",
    hubPath: "/hubs/clinic-events",
    accessTokenFactory: () => testJwt,
    reconnectDelaysMs: [1000, 3000, 5000]
  };

  const client: ClinicRealtimeClient = createClinicRealtimeClient(options);
  const currentState: ClinicRealtimeConnectionState = client.getState();
  currentState satisfies ClinicRealtimeConnectionState;

  const unsubscribeState = client.onStateChange((state) => {
    state satisfies ClinicRealtimeConnectionState;
  });

  const unsubscribeEvent = client.onEvent((envelope) => {
    envelope satisfies ClinicRealtimeEnvelope;
    envelope.eventName satisfies ClinicRealtimeEventName;
    envelope.correlationId satisfies string | null;

    if (envelope.eventName === "appointment.updated") {
      const typedEnvelope = envelope as ClinicRealtimeEnvelope<AppointmentUpdatedPayload>;
      typedEnvelope.payload.appointmentId satisfies string;
    } else if (envelope.eventName === "notification.created") {
      const typedEnvelope = envelope as ClinicRealtimeEnvelope<NotificationCreatedPayload>;
      typedEnvelope.payload.title satisfies string;
    }
  });

  void client.start();
  void client.stop();
  unsubscribeState();
  unsubscribeEvent();
}

function assertClinicRealtimeServiceContracts() {
  const sharedService: ClinicRealtimeService = clinicRealtimeService;
  const isolatedService: ClinicRealtimeService = createClinicRealtimeService({
    hubBaseUrl: "",
    accessTokenFactory: () => null
  });

  sharedService.connectionState.value satisfies ClinicRealtimeConnectionState;
  sharedService.liveUnreadDelta.value satisfies number;
  isolatedService.lastEvent.value satisfies Readonly<ClinicRealtimeEnvelope> | null;

  const unsubscribeNotification = sharedService.subscribe<NotificationCreatedPayload>(
    "notification.created",
    (envelope) => {
      envelope.eventId satisfies string;
      envelope.tenantId satisfies string;
      envelope.payload.notificationId satisfies string;
    }
  );

  const unsubscribeAppointment = isolatedService.subscribe<AppointmentUpdatedPayload>(
    "appointment.updated",
    (envelope) => {
      envelope.payload.status satisfies "confirmed" | "cancelled";
    }
  );

  sharedService.resetUnreadDelta();
  unsubscribeNotification();
  unsubscribeAppointment();
}

void eventNames;
void connectionStates;
void assertRealtimeClientContracts;
void assertClinicRealtimeServiceContracts;
