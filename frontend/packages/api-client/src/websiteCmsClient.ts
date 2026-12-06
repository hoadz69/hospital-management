import type {
  WebsitePublishHistory,
  WebsitePublishHistoryExportRequest,
  WebsitePublishHistoryExportList,
  WebsitePublishHistoryExportResponse,
  WebsitePublishHistoryItem,
  WebsitePublishDiff,
  WebsitePublishDiffRow,
  WebsitePublishRollbackHistory,
  WebsitePublishRollbackRequest,
  WebsitePublishRollbackResponse,
  WebsitePublishRestoreRequest,
  WebsitePublishRestoreResponse,
  WebsitePublishResponse,
  WebsiteHomepageModule,
  WebsiteNavigationItem,
  WebsiteLogoAssetResponse,
  WebsitePage,
  WebsitePageList,
  WebsitePageMutationRequest,
  WebsitePageSection,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest,
  WebsiteSlider,
  WebsiteSliderList,
  WebsiteSliderMutationRequest
} from "@clinic-saas/shared-types";
import { HttpError, resolveHttpHeaders, type HttpHeaderSource } from "./httpClient";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";

type WebsiteCmsClientMode = "auto" | "real" | "mock";

type WebsiteCmsClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  mode?: WebsiteCmsClientMode;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

type BackendWebsiteSettings = Partial<Record<keyof WebsiteSettings, unknown>> & {
  updatedAtUtc?: unknown;
};

type BackendWebsiteSlider = Partial<Record<keyof WebsiteSlider, unknown>>;

type BackendWebsitePage = Partial<Record<keyof WebsitePage, unknown>> & {
  lastModifiedAtUtc?: unknown;
};

type BackendWebsitePageSection = Partial<Record<keyof WebsitePageSection, unknown>>;

type BackendWebsitePublishResponse = Partial<Record<keyof WebsitePublishResponse, unknown>> & {
  publishedAtUtc?: unknown;
};

type BackendWebsitePublishHistoryItem = Partial<Record<keyof WebsitePublishHistoryItem, unknown>> & {
  publishedAtUtc?: unknown;
  CanRestore?: unknown;
};

type BackendWebsitePublishHistoryExportResponse = Partial<Record<keyof WebsitePublishHistoryExportResponse, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendWebsitePublishHistoryExportList = Partial<Record<keyof WebsitePublishHistoryExportList, unknown>>;

type BackendWebsitePublishDiff = Partial<Record<keyof WebsitePublishDiff, unknown>>;

type BackendWebsitePublishDiffRow = Partial<Record<keyof WebsitePublishDiffRow, unknown>>;

type BackendWebsitePublishRollbackResponse = Partial<Record<keyof WebsitePublishRollbackResponse, unknown>> & {
  createdAtUtc?: unknown;
};

type BackendWebsitePublishRollbackHistory = Partial<Record<keyof WebsitePublishRollbackHistory, unknown>>;

type BackendWebsitePublishRestoreResponse = Partial<Record<keyof WebsitePublishRestoreResponse, unknown>> & {
  restoredAtUtc?: unknown;
};

type BackendWebsiteLogoAssetResponse = Partial<Record<keyof WebsiteLogoAssetResponse, unknown>>;

type ItemsEnvelope<T> = {
  items?: T[];
};

export type WebsiteCmsClient = {
  getSettings(): Promise<WebsiteSettings>;
  updateSettings(payload: WebsiteSettingsUpdateRequest): Promise<WebsiteSettings>;
  getHomepageModules(): Promise<WebsiteHomepageModule[]>;
  saveHomepageModules(homepageModules: WebsiteHomepageModule[]): Promise<WebsiteSettings>;
  uploadLogo(file: File): Promise<WebsiteLogoAssetResponse>;
  listSliders(): Promise<WebsiteSlider[]>;
  createSlider(payload: WebsiteSliderMutationRequest): Promise<WebsiteSlider>;
  updateSlider(sliderId: string, payload: WebsiteSliderMutationRequest): Promise<WebsiteSlider>;
  deleteSlider(sliderId: string): Promise<WebsiteSlider>;
  listPages(): Promise<WebsitePage[]>;
  getPage(pageKey: string): Promise<WebsitePage>;
  getHomePage(): Promise<WebsitePage>;
  upsertPage(pageKey: string, payload: WebsitePageMutationRequest): Promise<WebsitePage>;
  saveHomePageSections(sections: WebsitePageSection[], publishStatus?: string): Promise<WebsitePage>;
  publishWebsite(): Promise<WebsitePublishResponse>;
  getPublishHistory(): Promise<WebsitePublishHistory>;
  recordPublishHistoryExport(payload: WebsitePublishHistoryExportRequest): Promise<WebsitePublishHistoryExportResponse>;
  listPublishHistoryExports(limit?: number): Promise<WebsitePublishHistoryExportList>;
  getPublishDiff(version: string): Promise<WebsitePublishDiff>;
  requestPublishRollback(version: string, payload: WebsitePublishRollbackRequest): Promise<WebsitePublishRollbackResponse>;
  listPublishRollbackRequests(limit?: number): Promise<WebsitePublishRollbackHistory>;
  restorePublishSnapshot(version: string, payload: WebsitePublishRestoreRequest): Promise<WebsitePublishRestoreResponse>;
};

export type {
  WebsiteHomepageModule,
  WebsiteNavigationItem,
  WebsiteLogoAssetResponse,
  WebsitePublishDiff,
  WebsitePublishDiffRow,
  WebsitePublishHistoryExportList,
  WebsitePublishHistoryExportRequest,
  WebsitePublishHistoryExportResponse,
  WebsitePublishRollbackHistory,
  WebsitePublishRollbackRequest,
  WebsitePublishRollbackResponse,
  WebsitePublishRestoreRequest,
  WebsitePublishRestoreResponse,
  WebsitePage,
  WebsitePageMutationRequest,
  WebsitePageSection,
  WebsitePublishHistory,
  WebsitePublishHistoryItem,
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest,
  WebsiteSlider,
  WebsiteSliderMutationRequest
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

function toHomepageModules(value: unknown): WebsiteHomepageModule[] {
  if (!Array.isArray(value)) {
    return [];
  }

  return value
    .filter(isRecord)
    .map((module, index) => ({
      moduleKey: toString(module.moduleKey, toString(module.ModuleKey, `module-${index + 1}`)),
      label: toString(module.label, toString(module.Label, `Module ${index + 1}`)),
      order: toNumber(module.order, toNumber(module.Order, index + 1)),
      isEnabled: toBoolean(module.isEnabled, toBoolean(module.IsEnabled, true))
    }))
    .sort((left, right) => left.order - right.order);
}

function toNavigationItems(value: unknown): WebsiteNavigationItem[] {
  if (!Array.isArray(value)) {
    return [];
  }

  return value
    .filter(isRecord)
    .map((item, index) => ({
      itemKey: toString(item.itemKey, toString(item.ItemKey, `item-${index + 1}`)),
      label: toString(item.label, toString(item.Label, `Item ${index + 1}`)),
      order: toNumber(item.order, toNumber(item.Order, index + 1)),
      level: toNumber(item.level, toNumber(item.Level)),
      showInNav: toBoolean(item.showInNav, toBoolean(item.ShowInNav)),
      showInFooter: toBoolean(item.showInFooter, toBoolean(item.ShowInFooter)),
      isHidden: toBoolean(item.isHidden, toBoolean(item.IsHidden))
    }))
    .sort((left, right) => left.order - right.order);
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
      keywords: toStringList(seoMeta.keywords),
      ogImageUrl: toNullableString(seoMeta.ogImageUrl)
    },
    customDomain: toNullableString(raw.customDomain),
    homepageModules: toHomepageModules(raw.homepageModules),
    navigationItems: toNavigationItems(raw.navigationItems),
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

function adaptPageSection(raw: BackendWebsitePageSection): WebsitePageSection {
  return {
    sectionKey: toString(raw.sectionKey, ""),
    componentType: toString(raw.componentType, "TextBlock"),
    content: toStringRecord(raw.content)
  };
}

function adaptPage(raw: BackendWebsitePage): WebsitePage {
  const sections = Array.isArray(raw.sections) ? raw.sections.filter(isRecord).map(adaptPageSection) : [];
  return {
    tenantId: toString(raw.tenantId, ""),
    pageKey: toString(raw.pageKey, ""),
    sections,
    publishStatus: toString(raw.publishStatus, "draft"),
    lastModifiedAt: toString(raw.lastModifiedAt, toString(raw.lastModifiedAtUtc, ""))
  };
}

function adaptLogoAsset(raw: BackendWebsiteLogoAssetResponse): WebsiteLogoAssetResponse {
  return {
    tenantId: toString(raw.tenantId, ""),
    storedFileName: toString(raw.storedFileName, ""),
    logoUrl: toString(raw.logoUrl, ""),
    contentType: toString(raw.contentType, ""),
    sizeBytes: toNumber(raw.sizeBytes),
    sha256: toString(raw.sha256, "")
  };
}

function adaptPublishHistoryItem(raw: BackendWebsitePublishHistoryItem): WebsitePublishHistoryItem {
  return {
    version: toString(raw.version, "draft"),
    status: toString(raw.status, "published"),
    publishedAt: toString(raw.publishedAt, toString(raw.publishedAtUtc, "")),
    publishedBy: toNullableString(raw.publishedBy),
    canRestore: toBoolean(raw.canRestore, toBoolean(raw.CanRestore))
  };
}

function adaptPublishHistoryExport(raw: BackendWebsitePublishHistoryExportResponse): WebsitePublishHistoryExportResponse {
  return {
    requestId: toString(raw.requestId, ""),
    tenantId: toString(raw.tenantId, ""),
    status: toString(raw.status, "recorded"),
    format: toString(raw.format, "csv"),
    itemCount: toNumber(raw.itemCount),
    requestedBy: toString(raw.requestedBy, ""),
    auditReason: toString(raw.auditReason, ""),
    createdAt: toString(raw.createdAt, toString(raw.createdAtUtc, ""))
  };
}

function adaptPublishHistoryExportList(raw: BackendWebsitePublishHistoryExportList): WebsitePublishHistoryExportList {
  const items = Array.isArray(raw.items) ? raw.items.filter(isRecord).map(adaptPublishHistoryExport) : [];
  return { items };
}

function adaptPublishDiffRow(raw: BackendWebsitePublishDiffRow): WebsitePublishDiffRow {
  return {
    key: toString(raw.key, "metadata"),
    label: toString(raw.label, "Publish metadata"),
    before: toString(raw.before, ""),
    after: toString(raw.after, "")
  };
}

function adaptPublishDiff(raw: BackendWebsitePublishDiff): WebsitePublishDiff {
  const rows = Array.isArray(raw.rows) ? raw.rows.filter(isRecord).map(adaptPublishDiffRow) : [];
  return {
    version: toString(raw.version, "draft"),
    comparedToVersion: toString(raw.comparedToVersion, "no-previous-version"),
    rows
  };
}

function adaptPublishRollback(raw: BackendWebsitePublishRollbackResponse): WebsitePublishRollbackResponse {
  return {
    requestId: toString(raw.requestId, ""),
    tenantId: toString(raw.tenantId, ""),
    sourceVersion: toString(raw.sourceVersion, ""),
    status: toString(raw.status, "queued"),
    requestedBy: toString(raw.requestedBy, ""),
    auditReason: toString(raw.auditReason, ""),
    createdAt: toString(raw.createdAt, toString(raw.createdAtUtc, ""))
  };
}

function adaptPublishRollbackHistory(raw: BackendWebsitePublishRollbackHistory): WebsitePublishRollbackHistory {
  const items = Array.isArray(raw.items) ? raw.items.filter(isRecord).map(adaptPublishRollback) : [];
  return { items };
}

function adaptPublishRestore(raw: BackendWebsitePublishRestoreResponse): WebsitePublishRestoreResponse {
  return {
    requestId: toString(raw.requestId, ""),
    tenantId: toString(raw.tenantId, ""),
    sourceVersion: toString(raw.sourceVersion, ""),
    status: toString(raw.status, "queued"),
    restoredSettings: toBoolean(raw.restoredSettings),
    restoredPages: toNumber(raw.restoredPages),
    restoredSliders: toNumber(raw.restoredSliders),
    requestedBy: toString(raw.requestedBy, ""),
    auditReason: toString(raw.auditReason, ""),
    restoredAt: toString(raw.restoredAt, toString(raw.restoredAtUtc, ""))
  };
}

export function createWebsiteCmsClient(options: WebsiteCmsClientOptions): WebsiteCmsClient {
  const tenantId = () => resolveTenantId(options.tenantId);
  const baseUrl = options.baseUrl.replace(/\/$/, "");
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId,
    headers: options.headers,
    refreshAccessToken: options.refreshAccessToken
  });

  async function uploadLogo(file: File): Promise<WebsiteLogoAssetResponse> {
    const formData = new FormData();
    formData.append("file", file, file.name);

    const response = await fetch(`${baseUrl}/api/tenants/${tenantId()}/website/assets/logos`, {
      method: "POST",
      headers: {
        ...resolveHttpHeaders(options.headers),
        "X-Tenant-Id": tenantId()
      },
      body: formData
    });
    const text = await response.text();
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
        isRecord(payload) && "message" in payload
          ? String(payload.message)
          : `Request failed with status ${response.status}`;

      throw new HttpError(response.status, message, payload);
    }

    if (parseFailed) {
      const trimmedText = text.trim();
      const message = trimmedText.length > 0 ? trimmedText.slice(0, 200) : "Empty response body";
      throw new HttpError(response.status, message, payload);
    }

    return adaptLogoAsset(isRecord(payload) ? payload : {});
  }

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

    async getHomepageModules() {
      const raw = await http.request<BackendWebsiteSettings>(`/api/tenants/${tenantId()}/website/settings`);
      return adaptSettings(raw).homepageModules;
    },

    async saveHomepageModules(homepageModules) {
      const currentRaw = await http.request<BackendWebsiteSettings>(`/api/tenants/${tenantId()}/website/settings`);
      const current = adaptSettings(currentRaw);
      const raw = await http.request<BackendWebsiteSettings>(`/api/tenants/${tenantId()}/website/settings`, {
        method: "PUT",
        body: {
          themeKey: current.themeKey,
          logoUrl: current.logoUrl,
          faviconUrl: current.faviconUrl,
          brandColors: current.brandColors,
          contactInfo: current.contactInfo,
          socialLinks: current.socialLinks,
          seoMeta: current.seoMeta,
          customDomain: current.customDomain,
          homepageModules,
          navigationItems: current.navigationItems
        } satisfies WebsiteSettingsUpdateRequest
      });
      return adaptSettings(raw);
    },

    uploadLogo,

    async listSliders() {
      const raw = await http.request<WebsiteSliderList | BackendWebsiteSlider[]>(
        `/api/tenants/${tenantId()}/website/sliders`
      );
      return unwrapItems(raw).filter(isRecord).map(adaptSlider);
    },

    async createSlider(payload) {
      const raw = await http.request<BackendWebsiteSlider>(`/api/tenants/${tenantId()}/website/sliders`, {
        method: "POST",
        body: payload
      });
      return adaptSlider(raw);
    },

    async updateSlider(sliderId, payload) {
      const raw = await http.request<BackendWebsiteSlider>(
        `/api/tenants/${tenantId()}/website/sliders/${encodeURIComponent(sliderId)}`,
        {
          method: "PUT",
          body: payload
        }
      );
      return adaptSlider(raw);
    },

    async deleteSlider(sliderId) {
      const raw = await http.request<BackendWebsiteSlider>(
        `/api/tenants/${tenantId()}/website/sliders/${encodeURIComponent(sliderId)}`,
        {
          method: "DELETE"
        }
      );
      return adaptSlider(raw);
    },

    async listPages() {
      const raw = await http.request<WebsitePageList | BackendWebsitePage[]>(
        `/api/tenants/${tenantId()}/website/pages`
      );
      return unwrapItems(raw).filter(isRecord).map(adaptPage);
    },

    async getPage(pageKey) {
      const raw = await http.request<BackendWebsitePage>(
        `/api/tenants/${tenantId()}/website/pages/${encodeURIComponent(pageKey)}`
      );
      return adaptPage(raw);
    },

    async getHomePage() {
      const raw = await http.request<BackendWebsitePage>(
        `/api/tenants/${tenantId()}/website/pages/home`
      );
      return adaptPage(raw);
    },

    async upsertPage(pageKey, payload) {
      const raw = await http.request<BackendWebsitePage>(
        `/api/tenants/${tenantId()}/website/pages/${encodeURIComponent(pageKey)}`,
        {
          method: "PUT",
          body: payload
        }
      );
      return adaptPage(raw);
    },

    async saveHomePageSections(sections, publishStatus = "draft") {
      const raw = await http.request<BackendWebsitePage>(
        `/api/tenants/${tenantId()}/website/pages/home`,
        {
          method: "PUT",
          body: {
            sections,
            publishStatus
          } satisfies WebsitePageMutationRequest
        }
      );
      return adaptPage(raw);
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
    },

    async recordPublishHistoryExport(payload) {
      const raw = await http.request<BackendWebsitePublishHistoryExportResponse>(
        `/api/tenants/${tenantId()}/website/publish-history/export-requests`,
        {
          method: "POST",
          body: payload
        }
      );
      return adaptPublishHistoryExport(raw);
    },

    async listPublishHistoryExports(limit = 5) {
      const raw = await http.request<BackendWebsitePublishHistoryExportList>(
        `/api/tenants/${tenantId()}/website/publish-history/export-requests?limit=${encodeURIComponent(String(limit))}`
      );
      return adaptPublishHistoryExportList(raw);
    },

    async getPublishDiff(version) {
      const raw = await http.request<BackendWebsitePublishDiff>(
        `/api/tenants/${tenantId()}/website/publish-history/${encodeURIComponent(version)}/diff`
      );
      return adaptPublishDiff(raw);
    },

    async requestPublishRollback(version, payload) {
      const raw = await http.request<BackendWebsitePublishRollbackResponse>(
        `/api/tenants/${tenantId()}/website/publish-history/${encodeURIComponent(version)}/rollback-requests`,
        {
          method: "POST",
          body: payload
        }
      );
      return adaptPublishRollback(raw);
    },

    async listPublishRollbackRequests(limit = 5) {
      const raw = await http.request<BackendWebsitePublishRollbackHistory>(
        `/api/tenants/${tenantId()}/website/publish-history/rollback-requests?limit=${encodeURIComponent(String(limit))}`
      );
      return adaptPublishRollbackHistory(raw);
    },

    async restorePublishSnapshot(version, payload) {
      const raw = await http.request<BackendWebsitePublishRestoreResponse>(
        `/api/tenants/${tenantId()}/website/publish-history/${encodeURIComponent(version)}/restore`,
        {
          method: "POST",
          body: payload
        }
      );
      return adaptPublishRestore(raw);
    }
  };
}
