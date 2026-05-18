import { createWebsiteCmsClient, type WebsiteCmsClient, type WebsiteSettingsUpdateRequest } from "@clinic-saas/api-client";
import { clinicApiContext, type ClinicApiMode } from "./clinicApiContext";
import {
  applyMockWebsiteSettingsUpdate,
  createMockWebsitePublishResponse,
  createMockWebsiteSettingsSnapshot,
  type WebsiteSettingsSnapshot
} from "./websiteSettingsMock";

export type ClinicWebsiteSettingsClientOptions = {
  baseUrl?: string;
  tenantId: string;
  clinicRole?: string;
  mode: ClinicApiMode;
  fallbackToMock?: boolean;
};

export type ClinicWebsiteSettingsClient = {
  loadWebsiteSettings(): Promise<WebsiteSettingsSnapshot>;
  saveWebsiteSettings(payload: WebsiteSettingsUpdateRequest): Promise<WebsiteSettingsSnapshot>;
  publishWebsite(): Promise<Awaited<ReturnType<WebsiteCmsClient["publishWebsite"]>>>;
};

function hasBaseUrl(value: string | undefined) {
  return typeof value === "string" && value.trim() !== "";
}

function createRealClient(options: ClinicWebsiteSettingsClientOptions): WebsiteCmsClient | null {
  if (!hasBaseUrl(options.baseUrl) || !options.tenantId.trim()) {
    return null;
  }

  return createWebsiteCmsClient({
    baseUrl: options.baseUrl!,
    tenantId: options.tenantId,
    mode: "real",
    headers: {
      "X-Clinic-Role": options.clinicRole
    }
  });
}

async function withFallback<T>(
  action: (client: WebsiteCmsClient) => Promise<T>,
  fallback: () => T | Promise<T>,
  client: WebsiteCmsClient | null,
  fallbackEnabled: boolean
): Promise<T> {
  if (!client) {
    return fallback();
  }

  try {
    return await action(client);
  } catch (error) {
    if (!fallbackEnabled) {
      throw error;
    }

    return fallback();
  }
}

export function createClinicWebsiteSettingsClient(
  options: ClinicWebsiteSettingsClientOptions
): ClinicWebsiteSettingsClient {
  const mode = options.mode;
  const fallbackEnabled = options.fallbackToMock !== false;
  const mockSnapshot = () => createMockWebsiteSettingsSnapshot();

  if (mode === "mock" || (!hasBaseUrl(options.baseUrl) && mode === "auto")) {
    return {
      loadWebsiteSettings() {
        return Promise.resolve(mockSnapshot());
      },

      saveWebsiteSettings(payload) {
        return Promise.resolve({
          ...mockSnapshot(),
          settings: applyMockWebsiteSettingsUpdate(payload)
        });
      },

      publishWebsite() {
        return Promise.resolve(createMockWebsitePublishResponse());
      }
    };
  }

  const realClient = createRealClient(options);

  return {
    async loadWebsiteSettings() {
      return withFallback(
        async (client) => ({
          settings: await client.getSettings(),
          sliders: await client.listSliders()
        }),
        mockSnapshot,
        realClient,
        fallbackEnabled
      );
    },

    async saveWebsiteSettings(payload) {
      return withFallback(
        async (client) => ({
          settings: await client.updateSettings(payload),
          sliders: await client.listSliders()
        }),
        () => ({
          ...mockSnapshot(),
          settings: applyMockWebsiteSettingsUpdate(payload)
        }),
        realClient,
        fallbackEnabled
      );
    },

    async publishWebsite() {
      return withFallback(
        (client) => client.publishWebsite(),
        createMockWebsitePublishResponse,
        realClient,
        fallbackEnabled
      );
    }
  };
}

export const websiteSettingsClient = createClinicWebsiteSettingsClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: clinicApiContext.tenantId,
  clinicRole: clinicApiContext.clinicRole,
  mode: clinicApiContext.mode,
  fallbackToMock: import.meta.env.VITE_WEBSITE_CMS_API_FALLBACK !== "false"
});
