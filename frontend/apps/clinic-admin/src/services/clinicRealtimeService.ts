import { readonly, ref, type DeepReadonly, type Ref } from "vue";
import { createClinicRealtimeClient, type ClinicRealtimeClient } from "@clinic-saas/api-client";
import type {
  ClinicRealtimeConnectionState,
  ClinicRealtimeEnvelope,
  ClinicRealtimeEventName
} from "@clinic-saas/shared-types";

export const CLINIC_ADMIN_SESSION_STORAGE_KEY = "clinic-saas.public-web.clinic-admin-session";
export const CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY = "clinic-saas.clinic-admin.access_token";

type StoredClinicAdminSession = {
  role?: unknown;
  accessToken?: unknown;
  expiresAtUtc?: unknown;
};

type JwtPayloadClaims = {
  role?: unknown;
  roles?: unknown;
  exp?: unknown;
};

export type ClinicRealtimeEventHandler<TPayload = unknown> = (
  envelope: ClinicRealtimeEnvelope<TPayload>
) => void;

export type ClinicRealtimeService = {
  connectionState: DeepReadonly<Ref<ClinicRealtimeConnectionState>>;
  lastEvent: DeepReadonly<Ref<ClinicRealtimeEnvelope | null>>;
  liveUnreadDelta: DeepReadonly<Ref<number>>;
  start(): Promise<void>;
  stop(): Promise<void>;
  subscribe<TPayload = unknown>(
    eventName: ClinicRealtimeEventName,
    handler: ClinicRealtimeEventHandler<TPayload>
  ): () => void;
  resetUnreadDelta(): void;
};

export type ClinicRealtimeServiceOptions = {
  hubBaseUrl?: string;
  accessTokenFactory?: () => string | null | Promise<string | null>;
  client?: ClinicRealtimeClient;
};

function decodeJwtPayload(token: string): JwtPayloadClaims | null {
  const parts = token.split(".");
  if (parts.length !== 3 || !parts[1]) {
    return null;
  }

  try {
    const base64 = parts[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), "=");
    const binary = typeof atob === "function" ? atob(padded) : "";
    if (!binary) {
      return null;
    }

    const bytes = Uint8Array.from(binary, (char) => char.charCodeAt(0));
    const json = new TextDecoder().decode(bytes);
    const parsed = JSON.parse(json) as unknown;
    return typeof parsed === "object" && parsed !== null ? (parsed as JwtPayloadClaims) : null;
  } catch {
    return null;
  }
}

function isAllowedClinicJwt(token: string): boolean {
  const claims = decodeJwtPayload(token);
  if (!claims) {
    // Token không phải JWT chuẩn (ví dụ opaque token từ VITE_CLINIC_ACCESS_TOKEN) — không tự suy diễn.
    return true;
  }

  if (typeof claims.exp === "number" && claims.exp * 1000 <= Date.now()) {
    return false;
  }

  if (typeof claims.role === "string" && claims.role.trim() === "public.tenant") {
    return false;
  }

  if (
    Array.isArray(claims.roles) &&
    claims.roles.some((role) => typeof role === "string" && role.trim() === "public.tenant") &&
    !claims.roles.some(
      (role) =>
        typeof role === "string" &&
        (role.trim() === "clinic.admin" || role.trim() === "owner.super_admin")
    )
  ) {
    return false;
  }

  return true;
}

export function readClinicRealtimeAccessToken(explicitEnvToken?: string): string | null {
  const envToken = explicitEnvToken?.trim() ?? "";
  if (envToken) {
    return isAllowedClinicJwt(envToken) ? envToken : null;
  }

  if (typeof window === "undefined" || !window.sessionStorage) {
    return null;
  }

  try {
    const rawSession = window.sessionStorage.getItem(CLINIC_ADMIN_SESSION_STORAGE_KEY);
    if (rawSession) {
      const parsed = JSON.parse(rawSession) as StoredClinicAdminSession;
      const role = typeof parsed.role === "string" ? parsed.role.trim() : "";
      const accessToken = typeof parsed.accessToken === "string" ? parsed.accessToken.trim() : "";
      const expiresAtUtc = typeof parsed.expiresAtUtc === "string" ? Date.parse(parsed.expiresAtUtc) : NaN;
      const notExpired = Number.isNaN(expiresAtUtc) || expiresAtUtc > Date.now();

      if (
        accessToken &&
        role !== "" &&
        role !== "public.tenant" &&
        (role === "clinic.admin" || role === "owner.super_admin") &&
        notExpired &&
        isAllowedClinicJwt(accessToken)
      ) {
        return accessToken;
      }
    }
  } catch {
    // Bỏ qua session storage lỗi định dạng; trả về null để giữ trạng thái offline an toàn.
  }

  try {
    const rawToken = window.sessionStorage.getItem(CLINIC_ADMIN_ACCESS_TOKEN_STORAGE_KEY)?.trim() ?? "";
    if (rawToken && isAllowedClinicJwt(rawToken)) {
      return rawToken;
    }
  } catch {
    // Bỏ qua lỗi đọc sessionStorage.
  }

  return null;
}

export function createClinicRealtimeService(
  options: ClinicRealtimeServiceOptions = {}
): ClinicRealtimeService {
  const client =
    options.client ??
    createClinicRealtimeClient({
      hubBaseUrl: options.hubBaseUrl,
      accessTokenFactory:
        options.accessTokenFactory ??
        (() => readClinicRealtimeAccessToken(import.meta.env.VITE_CLINIC_ACCESS_TOKEN))
    });

  const connectionState = ref<ClinicRealtimeConnectionState>(client.getState());
  const lastEvent = ref<ClinicRealtimeEnvelope | null>(null);
  const liveUnreadDelta = ref(0);
  const subscribers = new Map<ClinicRealtimeEventName, Set<ClinicRealtimeEventHandler<unknown>>>();

  client.onStateChange((nextState) => {
    connectionState.value = nextState;
  });

  client.onEvent((envelope) => {
    lastEvent.value = envelope;
    if (envelope.eventName === "notification.created") {
      liveUnreadDelta.value += 1;
    }

    const listeners = subscribers.get(envelope.eventName);
    if (!listeners) {
      return;
    }

    for (const handler of Array.from(listeners)) {
      try {
        handler(envelope);
      } catch {
        // Giữ nguyên vòng đời realtime nếu một page subscriber gặp lỗi xử lý.
      }
    }
  });

  return {
    connectionState: readonly(connectionState),
    lastEvent: readonly(lastEvent),
    liveUnreadDelta: readonly(liveUnreadDelta),

    async start() {
      await client.start();
    },

    async stop() {
      await client.stop();
    },

    subscribe<TPayload = unknown>(
      eventName: ClinicRealtimeEventName,
      handler: ClinicRealtimeEventHandler<TPayload>
    ) {
      let bucket = subscribers.get(eventName);
      if (!bucket) {
        bucket = new Set();
        subscribers.set(eventName, bucket);
      }

      const wrappedHandler = handler as ClinicRealtimeEventHandler<unknown>;
      bucket.add(wrappedHandler);

      return () => {
        bucket?.delete(wrappedHandler);
        if (bucket && bucket.size === 0) {
          subscribers.delete(eventName);
        }
      };
    },

    resetUnreadDelta() {
      liveUnreadDelta.value = 0;
    }
  };
}

export const clinicRealtimeService: ClinicRealtimeService = createClinicRealtimeService({
  hubBaseUrl: import.meta.env.VITE_REALTIME_HUB_URL,
  accessTokenFactory: () => readClinicRealtimeAccessToken(import.meta.env.VITE_CLINIC_ACCESS_TOKEN)
});
