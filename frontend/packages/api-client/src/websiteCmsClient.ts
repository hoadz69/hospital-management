import type {
  WebsitePublishHistory,
  WebsitePublishHistoryItem,
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest,
  WebsiteSlider,
  WebsiteSliderList
} from "@clinic-saas/shared-types";
import type { HttpHeaderSource } from "./httpClient";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";

type WebsiteCmsClientMode = "auto" | "real" | "mock";

type WebsiteCmsClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  mode?: WebsiteCmsClientMode;
  headers?: HttpHeaderSource;
};

type BackendWebsiteSettings = Partial<Record<keyof WebsiteSettings, unknown>> & {
  updatedAtUtc?: unknown;
};

type BackendWebsiteSlider = Partial<Record<keyof WebsiteSlider, unknown>>;

type BackendWebsitePublishResponse = Partial<Record<keyof WebsitePublishResponse, unknown>> & {
  publishedAtUtc?: unknown;
};

type BackendWebsitePublishHistoryItem = Partial<Record<keyof WebsitePublishHistoryItem, unknown>> & {
  publishedAtUtc?: unknown;
};

type ItemsEnvelope<T> = {
  items?: T[];
};

export type WebsiteCmsClient = {
  getSettings(): Promise<WebsiteSettings>;
  updateSettings(payload: WebsiteSettingsUpdateRequest): Promise<WebsiteSettings>;
  listSliders(): Promise<WebsiteSlider[]>;
  publishWebsite(): Promise<WebsitePublishResponse>;
  getPublishHistory(): Promise<WebsitePublishHistory>;
};

export type {
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest,
  WebsiteSlider
} from "@clinic-saas/shared-types";

function resolveTenantId(source: ClinicTenantContext): string {
  const tenantId = typeof source === "function" ? source() : source;
  if (!tenantId || tenantId.trim() === "") {
    throw new Error("Website CMS client requires tenant context.");
  }

  return tenantId.trim();
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function toString(value: unknown, fallback: string) {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toNullableString(value: unknown) {
  return typeof value === "string" && value.trim() !== "" ? value : null;
}

function toNumber(value: unknown, fallback = 0) {
  if (typeof value === "number" && Number.isFinite(value)) {
    return value;
  }

  if (typeof value === "string") {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }

  return fallback;
}

function toBoolean(value: unknown, fallback = false) {
  return typeof value === "boolean" ? value : fallback;
}

function toStringRecord(value: unknown): Record<string, string> {
  if (!isRecord(value)) {
    return {};
  }

  return Object.fromEntries(
    Object.entries(value)
      .filter((entry): entry is [string, string] => typeof entry[1] === "string")
  );
}

function toStringList(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === "string") : [];
}

function unwrapItems<T>(payload: ItemsEnvelope<T> | T[]): T[] {
  if (Array.isArray(payload)) {
    return payload;
  }

  return Array.isArray(payload.items) ? payload.items : [];
}

function adaptSettings(raw: BackendWebsiteSettings): WebsiteSettings {
  const contactInfo = isRecord(raw.contactInfo) ? raw.contactInfo : {};
  const seoMeta = isRecord(raw.seoMeta) ? raw.seoMeta : {};

  return {
    tenantId: toString(raw.tenantId, ""),
    themeKey: toString(raw.themeKey, "default"),
    logoUrl: toNullableString(raw.logoUrl),
    faviconUrl: toNullableString(raw.faviconUrl),
    brandColors: toStringRecord(raw.brandColors),
    contactInfo: {
      phone: toNullableString(contactInfo.phone),
      email: toNullableString(contactInfo.email),
      address: toNullableString(contactInfo.address),
      mapUrl: toNullableString(contactInfo.mapUrl)
    },
    socialLinks: toStringRecord(raw.socialLinks),
    seoMeta: {
      title: toString(seoMeta.title, ""),
      description: toString(seoMeta.description, ""),
      keywords: toStringList(seoMeta.keywords)
    },
    customDomain: toNullableString(raw.customDomain),
    updatedAt: toString(raw.updatedAt, toString(raw.updatedAtUtc, ""))
  };
}

function adaptSlider(raw: BackendWebsiteSlider): WebsiteSlider {
  return {
    id: toString(raw.id, "unknown-slide"),
    tenantId: toString(raw.tenantId, ""),
    title: toString(raw.title, "Homepage slide"),
    subtitle: toNullableString(raw.subtitle),
    imageUrl: toString(raw.imageUrl, ""),
    ctaText: toNullableString(raw.ctaText),
    ctaUrl: toNullableString(raw.ctaUrl),
    order: toNumber(raw.order),
    isEnabled: toBoolean(raw.isEnabled)
  };
}

function adaptPublish(raw: BackendWebsitePublishResponse): WebsitePublishResponse {
  return {
    tenantId: toString(raw.tenantId, ""),
    status: toString(raw.status, "queued"),
    version: toString(raw.version, "draft"),
    publishedAt: toString(raw.publishedAt, toString(raw.publishedAtUtc, ""))
  };
}

function adaptPublishHistoryItem(raw: BackendWebsitePublishHistoryItem): WebsitePublishHistoryItem {
  return {
    version: toString(raw.version, "draft"),
    status: toString(raw.status, "published"),
    publishedAt: toString(raw.publishedAt, toString(raw.publishedAtUtc, "")),
    publishedBy: toNullableString(raw.publishedBy)
  };
}

export function createWebsiteCmsClient(options: WebsiteCmsClientOptions): WebsiteCmsClient {
  const tenantId = () => resolveTenantId(options.tenantId);
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId,
    headers: options.headers
  });

  return {
    async getSettings() {
      const raw = await http.request<BackendWebsiteSettings>(`/api/tenants/${tenantId()}/website/settings`);
      return adaptSettings(raw);
    },

    async updateSettings(payload) {
      const raw = await http.request<BackendWebsiteSettings>(`/api/tenants/${tenantId()}/website/settings`, {
        method: "PUT",
        body: payload
      });
      return adaptSettings(raw);
    },

    async listSliders() {
      const raw = await http.request<WebsiteSliderList | BackendWebsiteSlider[]>(
        `/api/tenants/${tenantId()}/website/sliders`
      );
      return unwrapItems(raw).filter(isRecord).map(adaptSlider);
    },

    async publishWebsite() {
      const raw = await http.request<BackendWebsitePublishResponse>(`/api/tenants/${tenantId()}/website/publish`, {
        method: "POST"
      });
      return adaptPublish(raw);
    },

    async getPublishHistory() {
      const raw = await http.request<ItemsEnvelope<BackendWebsitePublishHistoryItem>>(
        `/api/tenants/${tenantId()}/website/publish-history`
      );
      return {
        items: unwrapItems(raw).filter(isRecord).map(adaptPublishHistoryItem)
      };
    }
  };
}
