import type {
  ClinicRealtimeConnectionState,
  ClinicRealtimeEnvelope,
  ClinicRealtimeEventName
} from "@clinic-saas/shared-types";

const SIGNALR_RECORD_SEPARATOR = "\u001e";
const DEFAULT_HUB_PATH = "/hubs/clinic-events";
const DEFAULT_RECONNECT_DELAYS_MS = [1000, 3000, 5000, 10000];
const WS_OPEN_STATE = 1;

const SUPPORTED_EVENT_NAMES = new Set<ClinicRealtimeEventName>([
  "appointment.updated",
  "notification.created",
  "dashboard.kpi_refreshed"
]);

export type ClinicRealtimeClientOptions = {
  /** Base URL của Realtime Gateway (chỉ đọc từ options/VITE_REALTIME_HUB_URL, không fallback về VITE_API_BASE_URL). */
  hubBaseUrl?: string;
  /** Đường dẫn SignalR Hub, mặc định "/hubs/clinic-events". */
  hubPath?: string;
  /** Hàm cung cấp JWT access token cho browser negotiate/WebSocket; trả về null nếu chưa đăng nhập. */
  accessTokenFactory: () => string | null | Promise<string | null>;
  /** Chuỗi thời gian trễ reconnect (ms); mặc định [1000, 3000, 5000, 10000]. */
  reconnectDelaysMs?: number[];
  /** Tùy chọn inject fetch để test hoặc tùy biến transport. */
  fetchImpl?: typeof fetch;
  /** Tùy chọn inject WebSocket factory để test hoặc tùy biến runtime. */
  webSocketFactory?: (url: string) => WebSocket;
};

export type ClinicRealtimeStateListener = (state: ClinicRealtimeConnectionState) => void;
export type ClinicRealtimeEventListener = (envelope: ClinicRealtimeEnvelope) => void;

export type ClinicRealtimeClient = {
  start(): Promise<void>;
  stop(): Promise<void>;
  getState(): ClinicRealtimeConnectionState;
  onStateChange(listener: ClinicRealtimeStateListener): () => void;
  onEvent(listener: ClinicRealtimeEventListener): () => void;
};

type SignalRFrame = {
  type?: number;
  target?: string;
  arguments?: unknown[];
  error?: string;
  allowReconnect?: boolean;
};

type NegotiateResponse = {
  connectionToken?: string;
  connectionId?: string;
  url?: string;
  accessToken?: string;
};

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isSupportedEventName(value: unknown): value is ClinicRealtimeEventName {
  return typeof value === "string" && SUPPORTED_EVENT_NAMES.has(value.trim() as ClinicRealtimeEventName);
}

function normalizeHubPath(hubPath: string | undefined): string {
  const trimmed = hubPath?.trim() ?? "";
  if (!trimmed) {
    return DEFAULT_HUB_PATH;
  }

  const withLeadingSlash = trimmed.startsWith("/") ? trimmed : `/${trimmed}`;
  return withLeadingSlash.replace(/\/+$/, "") || DEFAULT_HUB_PATH;
}

function normalizeBaseUrl(hubBaseUrl: string | undefined): string {
  const trimmed = hubBaseUrl?.trim() ?? "";
  return trimmed.replace(/\/+$/, "");
}

function resolveFallbackOrigin(): string | undefined {
  const origin = globalThis.location?.origin;
  if (typeof origin !== "string") {
    return undefined;
  }

  const trimmed = origin.trim();
  if (!trimmed || trimmed === "null") {
    return undefined;
  }

  try {
    const parsed = new URL(trimmed);
    return parsed.protocol === "http:" || parsed.protocol === "https:" ? parsed.origin : undefined;
  } catch {
    return undefined;
  }
}

function buildNegotiateUrl(baseUrl: string, hubPath: string, token: string): string | null {
  try {
    const fallbackOrigin = resolveFallbackOrigin();
    const rawTarget = `${baseUrl}${hubPath}/negotiate`;
    const url = fallbackOrigin ? new URL(rawTarget, fallbackOrigin) : new URL(rawTarget);
    url.searchParams.set("negotiateVersion", "1");
    url.searchParams.set("access_token", token);
    return url.toString();
  } catch {
    return null;
  }
}

function buildWebSocketUrl(
  baseUrl: string,
  hubPath: string,
  connectionTokenOrId: string,
  token: string,
  redirectUrl?: string
): string | null {
  try {
    const fallbackOrigin = resolveFallbackOrigin();
    const rawTarget = redirectUrl || `${baseUrl}${hubPath}`;
    const url = fallbackOrigin ? new URL(rawTarget, fallbackOrigin) : new URL(rawTarget);
    if (url.protocol === "https:") {
      url.protocol = "wss:";
    } else if (url.protocol === "http:") {
      url.protocol = "ws:";
    } else if (url.protocol !== "ws:" && url.protocol !== "wss:") {
      return null;
    }

    if (!redirectUrl) {
      url.searchParams.set("id", connectionTokenOrId);
    }
    url.searchParams.set("access_token", token);
    return url.toString();
  } catch {
    return null;
  }
}

function adaptEnvelope(raw: Record<string, unknown>, fallbackEventName?: ClinicRealtimeEventName): ClinicRealtimeEnvelope | null {
  const rawEventName = raw.eventName ?? raw.EventName ?? fallbackEventName;
  if (!isSupportedEventName(rawEventName)) {
    return null;
  }

  const eventName = rawEventName.trim() as ClinicRealtimeEventName;
  const rawEventId = raw.eventId ?? raw.EventId;
  const rawTenantId = raw.tenantId ?? raw.TenantId;
  const rawOccurredAt = raw.occurredAtUtc ?? raw.OccurredAtUtc;
  const rawCorrelationId = raw.correlationId ?? raw.CorrelationId;
  const payload = "payload" in raw ? raw.payload : "Payload" in raw ? raw.Payload : raw;

  return {
    eventId: typeof rawEventId === "string" && rawEventId.trim() ? rawEventId : `evt-${Date.now()}`,
    tenantId: typeof rawTenantId === "string" ? rawTenantId : "",
    eventName,
    occurredAtUtc:
      typeof rawOccurredAt === "string" && rawOccurredAt.trim()
        ? rawOccurredAt
        : new Date().toISOString(),
    correlationId: typeof rawCorrelationId === "string" && rawCorrelationId.trim() ? rawCorrelationId : null,
    payload: payload ?? null
  };
}

function parseInvocationEnvelope(frame: SignalRFrame): ClinicRealtimeEnvelope | null {
  const args = Array.isArray(frame.arguments) ? frame.arguments : [];
  const firstArg = args[0];

  if (isRecord(firstArg)) {
    const fallbackEvent = isSupportedEventName(frame.target)
      ? (frame.target.trim() as ClinicRealtimeEventName)
      : undefined;
    const adapted = adaptEnvelope(firstArg, fallbackEvent);
    if (adapted) {
      return adapted;
    }
  }

  if (isSupportedEventName(frame.target)) {
    return {
      eventId: `evt-${Date.now()}`,
      tenantId: "",
      eventName: frame.target.trim() as ClinicRealtimeEventName,
      occurredAtUtc: new Date().toISOString(),
      correlationId: null,
      payload: firstArg ?? null
    };
  }

  return null;
}

export function createClinicRealtimeClient(options: ClinicRealtimeClientOptions): ClinicRealtimeClient {
  const normalizedBaseUrl = normalizeBaseUrl(options.hubBaseUrl);
  const normalizedHubPath = normalizeHubPath(options.hubPath);
  const reconnectDelays =
    options.reconnectDelaysMs && options.reconnectDelaysMs.length > 0
      ? options.reconnectDelaysMs.map((delay) => Math.max(250, delay))
      : DEFAULT_RECONNECT_DELAYS_MS;

  const stateListeners = new Set<ClinicRealtimeStateListener>();
  const eventListeners = new Set<ClinicRealtimeEventListener>();

  let state: ClinicRealtimeConnectionState = "idle";
  let activeSocket: WebSocket | null = null;
  let reconnectTimer: ReturnType<typeof setTimeout> | null = null;
  let negotiateAbortController: AbortController | null = null;
  let reconnectAttempt = 0;
  let stopped = true;
  let generation = 0;
  let startInFlight: Promise<void> | null = null;

  function setState(nextState: ClinicRealtimeConnectionState) {
    if (state === nextState) {
      return;
    }

    state = nextState;
    for (const listener of Array.from(stateListeners)) {
      try {
        listener(nextState);
      } catch {
        // Không để listener lỗi làm hỏng vòng đời kết nối realtime.
      }
    }
  }

  function emitEnvelope(envelope: ClinicRealtimeEnvelope) {
    for (const listener of Array.from(eventListeners)) {
      try {
        listener(envelope);
      } catch {
        // Không để subscriber lỗi làm gián đoạn các subscriber khác.
      }
    }
  }

  function clearReconnectTimer() {
    if (reconnectTimer !== null) {
      clearTimeout(reconnectTimer);
      reconnectTimer = null;
    }
  }

  function abortNegotiate() {
    if (negotiateAbortController) {
      try {
        negotiateAbortController.abort();
      } catch {
        // Bỏ qua lỗi abort trên môi trường không hỗ trợ đầy đủ AbortController.
      }
      negotiateAbortController = null;
    }
  }

  function closeSocket(socket: WebSocket | null) {
    if (!socket) {
      return;
    }

    socket.onopen = null;
    socket.onmessage = null;
    socket.onerror = null;
    socket.onclose = null;

    try {
      if (socket.readyState === 0 || socket.readyState === WS_OPEN_STATE) {
        socket.close(1000, "Client stopped");
      }
    } catch {
      // Bỏ qua lỗi close trên socket đã đóng hoặc mock socket.
    }
  }

  function resolveFetch(): typeof fetch | null {
    if (options.fetchImpl) {
      return options.fetchImpl;
    }

    return typeof globalThis.fetch === "function" ? globalThis.fetch.bind(globalThis) : null;
  }

  function createSocket(url: string): WebSocket | null {
    if (options.webSocketFactory) {
      return options.webSocketFactory(url);
    }

    if (typeof globalThis.WebSocket === "function") {
      return new globalThis.WebSocket(url);
    }

    return null;
  }

  function scheduleReconnect(runGeneration: number) {
    if (stopped || runGeneration !== generation) {
      return;
    }

    clearReconnectTimer();
    const delayIndex = Math.min(reconnectAttempt, reconnectDelays.length - 1);
    const delayMs = reconnectDelays[delayIndex] ?? 1000;
    reconnectAttempt += 1;

    reconnectTimer = setTimeout(() => {
      reconnectTimer = null;
      if (stopped || runGeneration !== generation) {
        return;
      }

      setState("reconnecting");
      void connectAttempt(runGeneration);
    }, delayMs);
  }

  async function resolveAccessToken(): Promise<string | null> {
    try {
      const token = await options.accessTokenFactory();
      if (typeof token !== "string" || token.trim() === "") {
        return null;
      }

      return token.trim();
    } catch {
      return null;
    }
  }

  async function connectAttempt(runGeneration: number): Promise<void> {
    if (stopped || runGeneration !== generation) {
      return;
    }

    if (!normalizedBaseUrl && !resolveFallbackOrigin()) {
      setState("offline");
      return;
    }

    const fetchFn = resolveFetch();
    if (!fetchFn) {
      setState("offline");
      return;
    }

    if (!options.webSocketFactory && typeof globalThis.WebSocket !== "function") {
      setState("offline");
      return;
    }

    const token = await resolveAccessToken();
    if (stopped || runGeneration !== generation) {
      return;
    }

    if (!token) {
      setState("offline");
      return;
    }

    const negotiateUrl = buildNegotiateUrl(normalizedBaseUrl, normalizedHubPath, token);
    if (!negotiateUrl) {
      setState("offline");
      return;
    }

    if (state !== "reconnecting") {
      setState("connecting");
    }

    let negotiatePayload: NegotiateResponse;
    const abortController = typeof AbortController === "function" ? new AbortController() : null;
    negotiateAbortController = abortController;
    try {
      const response = await fetchFn(negotiateUrl, {
        method: "POST",
        headers: {
          Accept: "application/json",
          Authorization: `Bearer ${token}`
        },
        signal: abortController?.signal
      });

      if (stopped || runGeneration !== generation) {
        return;
      }

      if (!response.ok) {
        setState("degraded");
        scheduleReconnect(runGeneration);
        return;
      }

      negotiatePayload = (await response.json()) as NegotiateResponse;
    } catch {
      if (stopped || runGeneration !== generation) {
        return;
      }

      setState("degraded");
      scheduleReconnect(runGeneration);
      return;
    } finally {
      if (negotiateAbortController === abortController) {
        negotiateAbortController = null;
      }
    }

    if (stopped || runGeneration !== generation) {
      return;
    }

    const connectionTokenOrId =
      typeof negotiatePayload.connectionToken === "string" && negotiatePayload.connectionToken.trim() !== ""
        ? negotiatePayload.connectionToken.trim()
        : typeof negotiatePayload.connectionId === "string" && negotiatePayload.connectionId.trim() !== ""
          ? negotiatePayload.connectionId.trim()
          : "";

    if (!connectionTokenOrId && !negotiatePayload.url) {
      setState("degraded");
      scheduleReconnect(runGeneration);
      return;
    }

    const effectiveToken =
      typeof negotiatePayload.accessToken === "string" && negotiatePayload.accessToken.trim() !== ""
        ? negotiatePayload.accessToken.trim()
        : token;

    const wsUrl = buildWebSocketUrl(
      normalizedBaseUrl,
      normalizedHubPath,
      connectionTokenOrId,
      effectiveToken,
      negotiatePayload.url
    );

    if (!wsUrl) {
      setState("offline");
      return;
    }

    let socket: WebSocket | null = null;
    try {
      socket = createSocket(wsUrl);
    } catch {
      socket = null;
    }

    if (!socket) {
      setState("offline");
      return;
    }

    closeSocket(activeSocket);
    activeSocket = socket;

    let handshakeCompleted = false;
    let frameBuffer = "";
    let closedHandled = false;

    const handleDisconnect = (nextState: ClinicRealtimeConnectionState, allowReconnect = true) => {
      if (closedHandled) {
        return;
      }

      closedHandled = true;
      if (activeSocket === socket) {
        activeSocket = null;
      }
      closeSocket(socket);

      if (stopped || runGeneration !== generation) {
        return;
      }

      setState(nextState);
      if (allowReconnect) {
        scheduleReconnect(runGeneration);
      }
    };

    socket.onopen = () => {
      if (stopped || runGeneration !== generation || activeSocket !== socket) {
        closeSocket(socket);
        return;
      }

      try {
        socket.send(`${JSON.stringify({ protocol: "json", version: 1 })}${SIGNALR_RECORD_SEPARATOR}`);
      } catch {
        handleDisconnect("degraded", true);
      }
    };

    socket.onmessage = (event: MessageEvent) => {
      if (stopped || runGeneration !== generation || activeSocket !== socket) {
        return;
      }

      if (typeof event.data !== "string") {
        return;
      }

      frameBuffer += event.data;
      const parts = frameBuffer.split(SIGNALR_RECORD_SEPARATOR);
      frameBuffer = parts.pop() ?? "";

      for (const rawPart of parts) {
        if (!rawPart.trim()) {
          continue;
        }

        let frame: SignalRFrame;
        try {
          frame = JSON.parse(rawPart) as SignalRFrame;
        } catch {
          continue;
        }

        if (!handshakeCompleted) {
          if (typeof frame.error === "string" && frame.error.trim() !== "") {
            handleDisconnect("degraded", true);
            return;
          }

          handshakeCompleted = true;
          reconnectAttempt = 0;
          setState("connected");
          continue;
        }

        if (frame.type === 6) {
          try {
            if (socket.readyState === WS_OPEN_STATE) {
              socket.send(`{"type":6}${SIGNALR_RECORD_SEPARATOR}`);
            }
          } catch {
            // Bỏ qua lỗi gửi ping nếu socket đang đóng.
          }
          continue;
        }

        if (frame.type === 1) {
          const envelope = parseInvocationEnvelope(frame);
          if (envelope) {
            emitEnvelope(envelope);
          }
          continue;
        }

        if (frame.type === 7) {
          const allowReconnect = frame.allowReconnect !== false;
          handleDisconnect(allowReconnect ? "degraded" : "offline", allowReconnect);
          return;
        }
      }
    };

    socket.onerror = () => {
      handleDisconnect("degraded", true);
    };

    socket.onclose = () => {
      handleDisconnect("degraded", true);
    };
  }

  return {
    async start() {
      if (!stopped && (state === "connected" || state === "connecting" || state === "reconnecting")) {
        return;
      }

      if (!stopped && startInFlight) {
        return startInFlight;
      }

      stopped = false;
      reconnectAttempt = 0;
      clearReconnectTimer();
      abortNegotiate();
      const attemptGeneration = ++generation;

      const currentAttempt = connectAttempt(attemptGeneration).finally(() => {
        if (startInFlight === currentAttempt) {
          startInFlight = null;
        }
      });
      startInFlight = currentAttempt;

      return currentAttempt;
    },

    async stop() {
      stopped = true;
      generation += 1;
      startInFlight = null;
      clearReconnectTimer();
      abortNegotiate();

      const socketToClose = activeSocket;
      activeSocket = null;
      closeSocket(socketToClose);

      setState("offline");
    },

    getState() {
      return state;
    },

    onStateChange(listener) {
      stateListeners.add(listener);
      return () => {
        stateListeners.delete(listener);
      };
    },

    onEvent(listener) {
      eventListeners.add(listener);
      return () => {
        eventListeners.delete(listener);
      };
    }
  };
}

/**
 * @internal Chỉ dùng cho unit/type-test; tuyệt đối không tự động phát hành trong production runtime.
 */
export function createPlaceholderClinicJwt(claims: {
  tenantId: string;
  role: "clinic.admin" | "owner.super_admin";
  userId?: string;
  expiresInSeconds?: number;
}): string {
  const encodeBase64Url = (value: string): string => {
    const bytes = new TextEncoder().encode(value);
    let binary = "";
    for (const byte of bytes) {
      binary += String.fromCharCode(byte);
    }

    return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/g, "");
  };

  const nowSeconds = Math.floor(Date.now() / 1000);
  const header = encodeBase64Url(JSON.stringify({ alg: "none", typ: "JWT" }));
  const payload = encodeBase64Url(
    JSON.stringify({
      sub: claims.userId ?? "test-clinic-user",
      tenant_id: claims.tenantId,
      role: claims.role,
      iat: nowSeconds,
      exp: nowSeconds + (claims.expiresInSeconds ?? 3600)
    })
  );

  return `${header}.${payload}.test`;
}
