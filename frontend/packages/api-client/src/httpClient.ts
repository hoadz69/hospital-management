export type HttpHeaderValue = string | undefined | null;

export type HttpHeaders = Record<string, HttpHeaderValue>;

export type HttpHeaderSource = HttpHeaders | (() => HttpHeaders);

export type HttpClientOptions = {
  baseUrl: string;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

export type HttpRequestOptions = {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  headers?: HttpHeaderSource;
};

export class HttpError extends Error {
  readonly status: number;
  readonly payload: unknown;

  constructor(status: number, message: string, payload: unknown) {
    super(message);
    this.name = "HttpError";
    this.status = status;
    this.payload = payload;
  }
}

export type HttpClient = {
  request<T>(path: string, requestOptions?: HttpRequestOptions): Promise<T>;
};

export function resolveHttpHeaders(source: HttpHeaderSource | undefined): Record<string, string> {
  const headers = typeof source === "function" ? source() : source;
  if (!headers) {
    return {};
  }

  return Object.fromEntries(
    Object.entries(headers).filter((entry): entry is [string, string] => {
      const [, value] = entry;
      return typeof value === "string" && value.trim() !== "";
    })
  );
}

export function createHttpClient(options: HttpClientOptions) {
  const baseUrl = options.baseUrl.replace(/\/$/, "");
  let pendingRefresh: Promise<string | null> | null = null;

  async function tryRefreshToken(): Promise<string | null> {
    if (!options.refreshAccessToken) {
      return null;
    }

    if (!pendingRefresh) {
      pendingRefresh = options.refreshAccessToken().finally(() => {
        pendingRefresh = null;
      });
    }

    try {
      const token = await pendingRefresh;
      return token && token.trim() !== "" ? token.trim() : null;
    } catch {
      return null;
    }
  }

  async function executeFetch(path: string, requestOptions: HttpRequestOptions, overrideBearerToken?: string) {
    const headers: Record<string, string> = {
      "Content-Type": "application/json",
      ...resolveHttpHeaders(options.headers),
      ...resolveHttpHeaders(requestOptions.headers)
    };

    if (overrideBearerToken) {
      headers.Authorization = `Bearer ${overrideBearerToken}`;
    }

    return fetch(`${baseUrl}${path}`, {
      method: requestOptions.method ?? "GET",
      headers,
      body: requestOptions.body === undefined ? undefined : JSON.stringify(requestOptions.body)
    });
  }

  async function request<T>(path: string, requestOptions: HttpRequestOptions = {}): Promise<T> {
    let response = await executeFetch(path, requestOptions);

    if (response.status === 401 && options.refreshAccessToken) {
      const refreshedToken = await tryRefreshToken();
      if (refreshedToken) {
        response = await executeFetch(path, requestOptions, refreshedToken);
      }
    }

    const text = await response.text();

    // Wrap JSON.parse trong try/catch để tránh SyntaxError không được catch khi
    // backend hoặc reverse proxy trả non-JSON (ví dụ HTML 502 từ nginx, plain text
    // "Bad Gateway"). Trong tình huống đó FE phải nhận được HttpError có status
    // và raw text payload thay vì crash uncaught.
    let payload: unknown = undefined;
    let parseFailed = false;
    if (text) {
      try {
        payload = JSON.parse(text);
      } catch {
        parseFailed = true;
        payload = text;
      }
    }

    if (!response.ok) {
      const message =
        typeof payload === "object" && payload && "message" in payload
          ? String((payload as { message: unknown }).message)
          : `Request failed with status ${response.status}`;

      throw new HttpError(response.status, message, payload);
    }

    if (parseFailed) {
      // Response 2xx nhưng body không phải JSON: vẫn coi là lỗi giao tiếp,
      // surface qua HttpError để upstream (tenantClient) xử lý đồng nhất với 4xx/5xx
      // thay vì để JSON.parse SyntaxError lan ra UI.
      // Message dùng 200 ký tự đầu của raw text để debugger thấy ngay nội dung
      // proxy/gateway trả (ví dụ snippet HTML 502 từ nginx) thay vì thông báo chung.
      const trimmedText = text.trim();
      const message =
        trimmedText.length > 0
          ? trimmedText.slice(0, 200)
          : "Empty response body";
      throw new HttpError(response.status, message, payload);
    }

    return payload as T;
  }

  return { request } satisfies HttpClient;
}
