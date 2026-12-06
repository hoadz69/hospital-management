import {
  createWebsiteCmsClient,
  type WebsiteCmsClient,
  type WebsitePage,
  type WebsitePageMutationRequest,
  type WebsitePublishDiff,
  type WebsitePublishHistoryExportList,
  type WebsitePublishHistoryExportRequest,
  type WebsitePublishHistoryExportResponse,
  type WebsitePublishRollbackHistory,
  type WebsitePublishRollbackRequest,
  type WebsitePublishRollbackResponse,
  type WebsitePublishRestoreRequest,
  type WebsitePublishRestoreResponse,
  type WebsitePublishHistory,
  type WebsiteSettingsUpdateRequest,
  type WebsiteSlider,
  type WebsiteSliderMutationRequest
} from "@clinic-saas/api-client";
import { buildClinicAuthHeaders, clinicApiContext, refreshClinicAccessToken, type ClinicApiMode } from "./clinicApiContext";
import {
  applyMockWebsiteSettingsUpdate,
  createMockWebsitePublishDiff,
  createMockWebsitePublishHistory,
  createMockWebsitePublishHistoryExport,
  createMockWebsitePublishHistoryExports,
  createMockWebsitePublishRollback,
  createMockWebsitePublishRollbackHistory,
  createMockWebsitePublishRestore,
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

export type WebsitePublishHistoryResult = WebsitePublishHistory & {
  source: "api" | "mock";
};

export type WebsitePublishDiffResult = WebsitePublishDiff & {
  source: "api" | "mock";
};

export type WebsitePublishHistoryExportListResult = WebsitePublishHistoryExportList & {
  source: "api" | "mock";
};

export type WebsitePublishRollbackHistoryResult = WebsitePublishRollbackHistory & {
  source: "api" | "mock";
};

export type ClinicWebsiteSettingsClient = {
  loadWebsiteSettings(): Promise<WebsiteSettingsSnapshot>;
  saveWebsiteSettings(payload: WebsiteSettingsUpdateRequest): Promise<WebsiteSettingsSnapshot>;
  uploadLogo(file: File): Promise<Awaited<ReturnType<WebsiteCmsClient["uploadLogo"]>>>;
  createSlider(payload: WebsiteSliderMutationRequest): Promise<WebsiteSlider>;
  updateSlider(sliderId: string, payload: WebsiteSliderMutationRequest): Promise<WebsiteSlider>;
  deleteSlider(sliderId: string): Promise<WebsiteSlider>;
  listPages(): Promise<WebsitePage[]>;
  getPage(pageKey: string): Promise<WebsitePage>;
  upsertPage(pageKey: string, payload: WebsitePageMutationRequest): Promise<WebsitePage>;
  publishWebsite(): Promise<Awaited<ReturnType<WebsiteCmsClient["publishWebsite"]>>>;
  getPublishHistory(): Promise<WebsitePublishHistoryResult>;
  recordPublishHistoryExport(
    payload: WebsitePublishHistoryExportRequest
  ): Promise<WebsitePublishHistoryExportResponse & { source: "api" | "mock" }>;
  listPublishHistoryExports(limit?: number): Promise<WebsitePublishHistoryExportListResult>;
  getPublishDiff(version: string): Promise<WebsitePublishDiffResult>;
  requestPublishRollback(
    version: string,
    payload: WebsitePublishRollbackRequest
  ): Promise<WebsitePublishRollbackResponse & { source: "api" | "mock" }>;
  listPublishRollbackRequests(limit?: number): Promise<WebsitePublishRollbackHistoryResult>;
  restorePublishSnapshot(
    version: string,
    payload: WebsitePublishRestoreRequest
  ): Promise<WebsitePublishRestoreResponse & { source: "api" | "mock" }>;
};

function hasConfiguredBaseUrl(value: string | undefined) {
  return typeof value === "string";
}

function createRealClient(options: ClinicWebsiteSettingsClientOptions): WebsiteCmsClient | null {
  if (!hasConfiguredBaseUrl(options.baseUrl) || !options.tenantId.trim()) {
    return null;
  }

  return createWebsiteCmsClient({
    baseUrl: options.baseUrl!,
    tenantId: options.tenantId,
    mode: "real",
    headers: () => buildClinicAuthHeaders(options.clinicRole),
    refreshAccessToken: () => refreshClinicAccessToken(options.baseUrl)
  });
}

function createMockSlider(
  tenantId: string,
  payload: WebsiteSliderMutationRequest,
  sliderId = `mock-slide-${Date.now()}`
): WebsiteSlider {
  return {
    id: sliderId,
    tenantId,
    ...payload
  };
}

function createMockPage(
  tenantId: string,
  pageKey: string,
  payload?: WebsitePageMutationRequest
): WebsitePage {
  return {
    tenantId,
    pageKey,
    sections: payload?.sections ?? [
      {
        sectionKey: "hero",
        componentType: "HeroPrimary",
        content: {
          title: pageKey === "home" ? "Chăm sóc sức khỏe chủ động" : `Trang ${pageKey}`,
          subtitle: "Nội dung mẫu từ Website CMS mock."
        }
      }
    ],
    publishStatus: payload?.publishStatus ?? "draft",
    lastModifiedAt: new Date().toISOString()
  };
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

  if (mode === "mock" || (!hasConfiguredBaseUrl(options.baseUrl) && mode === "auto")) {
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

      uploadLogo(file) {
        return Promise.resolve({
          tenantId: options.tenantId,
          storedFileName: file.name,
          logoUrl: `/assets/tenants/${options.tenantId}/logos/${file.name}`,
          contentType: file.type || "application/octet-stream",
          sizeBytes: file.size,
          sha256: "mock-logo-sha256"
        });
      },

      createSlider(payload) {
        return Promise.resolve(createMockSlider(options.tenantId, payload));
      },

      updateSlider(sliderId, payload) {
        return Promise.resolve(createMockSlider(options.tenantId, payload, sliderId));
      },

      deleteSlider(sliderId) {
        const fallbackSlider = mockSnapshot().sliders.find((slide) => slide.id === sliderId);
        return Promise.resolve({
          ...(fallbackSlider ?? createMockSlider(options.tenantId, {
            title: "Mock slide",
            subtitle: null,
            imageUrl: "",
            ctaText: null,
            ctaUrl: null,
            order: 1,
            isEnabled: true
          }, sliderId)),
          isEnabled: false
        });
      },

      listPages() {
        return Promise.resolve(["home", "services", "doctors", "about", "contact"].map((pageKey) =>
          createMockPage(options.tenantId, pageKey)
        ));
      },

      getPage(pageKey) {
        return Promise.resolve(createMockPage(options.tenantId, pageKey));
      },

      upsertPage(pageKey, payload) {
        return Promise.resolve(createMockPage(options.tenantId, pageKey, payload));
      },

      publishWebsite() {
        return Promise.resolve(createMockWebsitePublishResponse());
      },

      getPublishHistory() {
        return Promise.resolve({
          ...createMockWebsitePublishHistory(),
          source: "mock" as const
        });
      },

      recordPublishHistoryExport() {
        return Promise.resolve({
          ...createMockWebsitePublishHistoryExport(createMockWebsitePublishHistory().items.length),
          source: "mock" as const
        });
      },

      listPublishHistoryExports() {
        return Promise.resolve({
          ...createMockWebsitePublishHistoryExports(),
          source: "mock" as const
        });
      },

      getPublishDiff(version) {
        return Promise.resolve({
          ...createMockWebsitePublishDiff(version),
          source: "mock" as const
        });
      },

      requestPublishRollback(version) {
        return Promise.resolve({
          ...createMockWebsitePublishRollback(version),
          source: "mock" as const
        });
      },

      listPublishRollbackRequests() {
        return Promise.resolve({
          ...createMockWebsitePublishRollbackHistory(),
          source: "mock" as const
        });
      },

      restorePublishSnapshot(version) {
        return Promise.resolve({
          ...createMockWebsitePublishRestore(version),
          source: "mock" as const
        });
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

    uploadLogo(file) {
      if (!realClient) {
        throw new Error("Website CMS API baseUrl and tenant context are required before uploading logo assets.");
      }

      return realClient.uploadLogo(file);
    },

    createSlider(payload) {
      return withFallback(
        (client) => client.createSlider(payload),
        () => createMockSlider(options.tenantId, payload),
        realClient,
        fallbackEnabled
      );
    },

    updateSlider(sliderId, payload) {
      return withFallback(
        (client) => client.updateSlider(sliderId, payload),
        () => createMockSlider(options.tenantId, payload, sliderId),
        realClient,
        fallbackEnabled
      );
    },

    deleteSlider(sliderId) {
      return withFallback(
        (client) => client.deleteSlider(sliderId),
        () => {
          const fallbackSlider = mockSnapshot().sliders.find((slide) => slide.id === sliderId);
          return {
            ...(fallbackSlider ?? createMockSlider(options.tenantId, {
              title: "Mock slide",
              subtitle: null,
              imageUrl: "",
              ctaText: null,
              ctaUrl: null,
              order: 1,
              isEnabled: true
            }, sliderId)),
            isEnabled: false
          };
        },
        realClient,
        fallbackEnabled
      );
    },

    listPages() {
      return withFallback(
        (client) => client.listPages(),
        () => ["home", "services", "doctors", "about", "contact"].map((pageKey) =>
          createMockPage(options.tenantId, pageKey)
        ),
        realClient,
        fallbackEnabled
      );
    },

    getPage(pageKey) {
      return withFallback(
        (client) => client.getPage(pageKey),
        () => createMockPage(options.tenantId, pageKey),
        realClient,
        fallbackEnabled
      );
    },

    upsertPage(pageKey, payload) {
      return withFallback(
        (client) => client.upsertPage(pageKey, payload),
        () => createMockPage(options.tenantId, pageKey, payload),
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
    },

    async getPublishHistory() {
      if (!realClient) {
        return {
          ...createMockWebsitePublishHistory(),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.getPublishHistory()),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishHistory(),
          source: "mock" as const
        };
      }
    },

    async recordPublishHistoryExport(payload) {
      const fallback = () => ({
        ...createMockWebsitePublishHistoryExport(historyRowsFallbackCount()),
        source: "mock" as const
      });

      if (!realClient) {
        return fallback();
      }

      try {
        return {
          ...(await realClient.recordPublishHistoryExport(payload)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return fallback();
      }
    },

    async listPublishHistoryExports(limit = 5) {
      if (!realClient) {
        return {
          ...createMockWebsitePublishHistoryExports(),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.listPublishHistoryExports(limit)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishHistoryExports(),
          source: "mock" as const
        };
      }
    },

    async getPublishDiff(version) {
      if (!realClient) {
        return {
          ...createMockWebsitePublishDiff(version),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.getPublishDiff(version)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishDiff(version),
          source: "mock" as const
        };
      }
    },

    async requestPublishRollback(version, payload) {
      if (!realClient) {
        return {
          ...createMockWebsitePublishRollback(version),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.requestPublishRollback(version, payload)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishRollback(version),
          source: "mock" as const
        };
      }
    },

    async listPublishRollbackRequests(limit = 5) {
      if (!realClient) {
        return {
          ...createMockWebsitePublishRollbackHistory(),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.listPublishRollbackRequests(limit)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishRollbackHistory(),
          source: "mock" as const
        };
      }
    },

    async restorePublishSnapshot(version, payload) {
      if (!realClient) {
        return {
          ...createMockWebsitePublishRestore(version),
          source: "mock" as const
        };
      }

      try {
        return {
          ...(await realClient.restorePublishSnapshot(version, payload)),
          source: "api" as const
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          ...createMockWebsitePublishRestore(version),
          source: "mock" as const
        };
      }
    }
  };
}

function historyRowsFallbackCount() {
  return createMockWebsitePublishHistory().items.length;
}

export const websiteSettingsClient = createClinicWebsiteSettingsClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: clinicApiContext.tenantId,
  clinicRole: clinicApiContext.clinicRole,
  mode: clinicApiContext.mode,
  fallbackToMock: import.meta.env.VITE_WEBSITE_CMS_API_FALLBACK !== "false"
});
