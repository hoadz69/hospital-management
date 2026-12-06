import {
  createClinicTemplateRegistryClient,
  type ActiveTemplateResponse,
  type ClinicTemplateRegistryClient,
  type TemplateApplyApiMode,
  type TemplateApplyResponse,
  type TemplateDiffResponse,
  type TemplateDetail,
  type TemplateSummary
} from "@clinic-saas/api-client";
import {
  buildClinicAuthHeaders,
  clinicApiContext,
  refreshClinicAccessToken,
  type ClinicApiMode
} from "./clinicApiContext";
import { websiteSettingsClient } from "./websiteSettingsClient";

type TemplateLayoutStyle = "Modern" | "Classic" | "Minimal";
type TemplateColorTheme = "Blue" | "Green" | "Pink" | "Purple" | "Dark";

export type TemplateLibraryTemplate = {
  id: string;
  name: string;
  specialty: string;
  description?: string;
  layoutStyle: TemplateLayoutStyle;
  colorTheme: TemplateColorTheme;
  previewTone: string;
  applied: boolean;
  supportedModes: string[];
  defaultModules?: string[];
  themeTokens?: Record<string, string>;
};

export type TemplateLibrarySource = "api" | "mock";

export type TemplateLibraryResult = {
  items: TemplateLibraryTemplate[];
  source: TemplateLibrarySource;
  activeTemplate?: ActiveTemplateResponse | null;
};

export type TemplateLibraryApplyResult = {
  templateKey: string;
  mode: TemplateApplyApiMode;
  appliedAtUtc: string;
  status: string;
  source: TemplateLibrarySource;
};

export type TemplateLibraryDiffResult = {
  templateKey: string;
  mode: TemplateApplyApiMode;
  changedAreas: string[];
  source: TemplateLibrarySource;
};

export type TemplateLibraryClientOptions = {
  baseUrl?: string;
  tenantId: string;
  clinicRole?: string;
  mode: ClinicApiMode;
  fallbackToMock?: boolean;
};

export type TemplateLibraryClient = {
  listTemplates(): Promise<TemplateLibraryResult>;
  getTemplateDetail(templateKey: string): Promise<TemplateLibraryTemplate>;
  previewTemplateDiff(templateKey: string, mode: TemplateApplyApiMode): Promise<TemplateLibraryDiffResult>;
  applyTemplate(templateKey: string, mode: TemplateApplyApiMode): Promise<TemplateLibraryApplyResult>;
};

const mockTemplates: TemplateLibraryTemplate[] = [
  {
    id: "dental-care",
    name: "Dental Care",
    specialty: "Nha khoa",
    layoutStyle: "Modern",
    colorTheme: "Blue",
    previewTone: "blue",
    applied: false,
    supportedModes: ["full", "style-only"]
  },
  {
    id: "vision-plus",
    name: "Vision Plus",
    specialty: "Mắt",
    layoutStyle: "Modern",
    colorTheme: "Purple",
    previewTone: "purple",
    applied: false,
    supportedModes: ["full", "style-only"]
  },
  {
    id: "dermatology-studio",
    name: "Dermatology Studio",
    specialty: "Da liễu",
    layoutStyle: "Minimal",
    colorTheme: "Pink",
    previewTone: "peach",
    applied: true,
    supportedModes: ["style-only"]
  },
  {
    id: "pediatric-sunshine",
    name: "Pediatric Sunshine",
    specialty: "Nhi",
    layoutStyle: "Classic",
    colorTheme: "Green",
    previewTone: "teal",
    applied: false,
    supportedModes: ["full", "content-only"]
  },
  {
    id: "general-health-hub",
    name: "General Health Hub",
    specialty: "Đa khoa",
    layoutStyle: "Modern",
    colorTheme: "Blue",
    previewTone: "brand",
    applied: false,
    supportedModes: ["full", "style-only", "content-only"]
  },
  {
    id: "custom-premium",
    name: "Custom Premium",
    specialty: "Đa khoa",
    layoutStyle: "Minimal",
    colorTheme: "Dark",
    previewTone: "dark",
    applied: false,
    supportedModes: ["style-only"]
  }
];

function hasConfiguredBaseUrl(value: string | undefined) {
  return typeof value === "string";
}

function cloneMockTemplates(): TemplateLibraryTemplate[] {
  return mockTemplates.map((template) => ({ ...template, supportedModes: [...template.supportedModes] }));
}

function createMockApplyResult(templateKey: string, mode: TemplateApplyApiMode): TemplateLibraryApplyResult {
  return {
    templateKey,
    mode,
    appliedAtUtc: new Date().toISOString(),
    status: "applied-local",
    source: "mock"
  };
}

function createMockDiffResult(templateKey: string, mode: TemplateApplyApiMode): TemplateLibraryDiffResult {
  return {
    templateKey,
    mode,
    changedAreas:
      mode === "content-only"
        ? ["homepage-content", "sample-services", "sample-doctors"]
        : mode === "style-only"
          ? ["theme-colors", "typography", "spacing"]
          : ["homepage-layout", "theme-colors", "sample-content"],
    source: "mock"
  };
}

function inferLayoutStyle(template: TemplateSummary): TemplateLayoutStyle {
  const key = `${template.templateKey} ${template.name}`.toLocaleLowerCase("vi-VN");
  if (key.includes("classic") || key.includes("pediatric")) {
    return "Classic";
  }

  if (key.includes("minimal") || key.includes("dermatology")) {
    return "Minimal";
  }

  return "Modern";
}

function inferColorTheme(template: TemplateSummary): TemplateColorTheme {
  const key = `${template.templateKey} ${template.name} ${template.specialty}`.toLocaleLowerCase("vi-VN");
  if (key.includes("dermatology") || key.includes("da liễu")) {
    return "Pink";
  }

  if (key.includes("vision") || key.includes("mắt")) {
    return "Purple";
  }

  if (key.includes("pediatric") || key.includes("nhi")) {
    return "Green";
  }

  return "Blue";
}

function toPreviewTone(theme: TemplateColorTheme) {
  return theme === "Purple"
    ? "purple"
    : theme === "Pink"
      ? "peach"
      : theme === "Green"
        ? "teal"
        : theme === "Dark"
          ? "dark"
          : "brand";
}

function toTemplateDefinition(template: TemplateSummary): TemplateLibraryTemplate {
  const colorTheme = inferColorTheme(template);
  return {
    id: template.templateKey,
    name: template.name,
    specialty: template.specialty,
    layoutStyle: inferLayoutStyle(template),
    colorTheme,
    previewTone: toPreviewTone(colorTheme),
    applied: false,
    supportedModes: template.supportedModes
  };
}

function toTemplateDetailDefinition(template: TemplateDetail): TemplateLibraryTemplate {
  return {
    ...toTemplateDefinition(template),
    description: template.description,
    defaultModules: template.defaultModules,
    themeTokens: template.themeTokens
  };
}

function activeTemplateStorageKey(tenantId: string): string {
  return `clinicos:activeTemplate:${tenantId.trim() || "default"}`;
}

function readStoredActiveTemplateKey(tenantId: string): string {
  try {
    if (typeof window === "undefined" || !window.localStorage) {
      return "";
    }
    return window.localStorage.getItem(activeTemplateStorageKey(tenantId))?.trim() ?? "";
  } catch {
    return "";
  }
}

function writeStoredActiveTemplateKey(tenantId: string, templateKey: string): void {
  try {
    if (typeof window === "undefined" || !window.localStorage || !templateKey.trim()) {
      return;
    }
    window.localStorage.setItem(activeTemplateStorageKey(tenantId), templateKey.trim());
  } catch {
    // Bỏ qua nếu trình duyệt chặn localStorage
  }
}

async function resolveActiveTemplateWithout404(
  tenantId: string,
  templates: TemplateLibraryTemplate[]
): Promise<ActiveTemplateResponse | null> {
  const storedKey = readStoredActiveTemplateKey(tenantId);
  let candidateKey = storedKey;

  if (!candidateKey) {
    try {
      const snapshot = await websiteSettingsClient.loadWebsiteSettings();
      candidateKey = snapshot.settings.themeKey?.trim() ?? "";
    } catch {
      candidateKey = "";
    }
  }

  if (!candidateKey) {
    return null;
  }

  const matched = templates.find(
    (item) => item.id.toLowerCase() === candidateKey.toLowerCase()
  );

  if (!matched) {
    return null;
  }

  return {
    tenantId,
    templateKey: matched.id,
    mode: "style-only",
    appliedAtUtc: new Date().toISOString()
  };
}

function applyActiveTemplateState(
  templates: TemplateLibraryTemplate[],
  activeTemplate: ActiveTemplateResponse | null
): TemplateLibraryTemplate[] {
  if (!activeTemplate?.templateKey) {
    return templates;
  }

  return templates.map((template) => ({
    ...template,
    applied: template.id === activeTemplate.templateKey
  }));
}

function toApplyResult(response: TemplateApplyResponse): TemplateLibraryApplyResult {
  return {
    templateKey: response.templateKey,
    mode: response.mode,
    appliedAtUtc: response.appliedAtUtc,
    status: response.status,
    source: "api"
  };
}

function toDiffResult(response: TemplateDiffResponse): TemplateLibraryDiffResult {
  return {
    templateKey: response.templateKey,
    mode: response.mode,
    changedAreas: response.changedAreas,
    source: "api"
  };
}

function createRealClient(options: TemplateLibraryClientOptions): ClinicTemplateRegistryClient | null {
  if (!hasConfiguredBaseUrl(options.baseUrl) || !options.tenantId.trim()) {
    return null;
  }

  return createClinicTemplateRegistryClient({
    baseUrl: options.baseUrl!,
    tenantId: options.tenantId,
    clinicRole: options.clinicRole,
    headers: () => buildClinicAuthHeaders(options.clinicRole),
    refreshAccessToken: () => refreshClinicAccessToken(options.baseUrl)
  });
}

export function createTemplateLibraryClient(options: TemplateLibraryClientOptions): TemplateLibraryClient {
  const fallbackEnabled = options.fallbackToMock !== false;

  if (options.mode === "mock" || (!hasConfiguredBaseUrl(options.baseUrl) && options.mode === "auto")) {
    return {
      listTemplates() {
        const storedKey = readStoredActiveTemplateKey(options.tenantId);
        const mockList = cloneMockTemplates();
        const activeTemplate: ActiveTemplateResponse | null = storedKey
          ? {
              tenantId: options.tenantId,
              templateKey: storedKey,
              mode: "style-only",
              appliedAtUtc: new Date().toISOString()
            }
          : null;
        return Promise.resolve({
          items: applyActiveTemplateState(mockList, activeTemplate),
          source: "mock",
          activeTemplate
        });
      },
      applyTemplate(templateKey, mode) {
        writeStoredActiveTemplateKey(options.tenantId, templateKey);
        return Promise.resolve(createMockApplyResult(templateKey, mode));
      },
      previewTemplateDiff(templateKey, mode) {
        return Promise.resolve(createMockDiffResult(templateKey, mode));
      },
      getTemplateDetail(templateKey) {
        return Promise.resolve(cloneMockTemplates().find((template) => template.id === templateKey) ?? cloneMockTemplates()[0]!);
      }
    };
  }

  const realClient = createRealClient(options);

  return {
    async listTemplates() {
      if (!realClient) {
        return {
          items: cloneMockTemplates(),
          source: "mock",
          activeTemplate: null
        };
      }

      try {
        const templates = await realClient.listTemplates();
        const mappedTemplates = templates.map(toTemplateDefinition);
        const activeTemplate = await resolveActiveTemplateWithout404(options.tenantId, mappedTemplates);
        const items = applyActiveTemplateState(mappedTemplates, activeTemplate);

        return {
          items,
          source: "api",
          activeTemplate
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        const storedKey = readStoredActiveTemplateKey(options.tenantId);
        const fallbackActive: ActiveTemplateResponse | null = storedKey
          ? {
              tenantId: options.tenantId,
              templateKey: storedKey,
              mode: "style-only",
              appliedAtUtc: new Date().toISOString()
            }
          : null;

        return {
          items: applyActiveTemplateState(cloneMockTemplates(), fallbackActive),
          source: "mock",
          activeTemplate: fallbackActive
        };
      }
    },
    async applyTemplate(templateKey, mode) {
      if (!realClient) {
        writeStoredActiveTemplateKey(options.tenantId, templateKey);
        return createMockApplyResult(templateKey, mode);
      }

      try {
        const response = await realClient.applyTemplate({
          templateKey,
          mode,
          requestedBy: "clinic-admin-ui"
        });
        writeStoredActiveTemplateKey(options.tenantId, response.templateKey || templateKey);
        return toApplyResult(response);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        writeStoredActiveTemplateKey(options.tenantId, templateKey);
        return createMockApplyResult(templateKey, mode);
      }
    },
    async getTemplateDetail(templateKey) {
      if (!realClient) {
        return cloneMockTemplates().find((template) => template.id === templateKey) ?? cloneMockTemplates()[0]!;
      }

      try {
        const detail = await realClient.getTemplate(templateKey);
        return toTemplateDetailDefinition(detail);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return cloneMockTemplates().find((template) => template.id === templateKey) ?? cloneMockTemplates()[0]!;
      }
    },
    async previewTemplateDiff(templateKey, mode) {
      if (!realClient) {
        return createMockDiffResult(templateKey, mode);
      }

      try {
        const response = await realClient.previewTemplateDiff({
          templateKey,
          mode,
          requestedBy: "clinic-admin-ui"
        });
        return toDiffResult(response);
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return createMockDiffResult(templateKey, mode);
      }
    }
  };
}

export const templateLibraryClient = createTemplateLibraryClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: clinicApiContext.tenantId,
  clinicRole: clinicApiContext.clinicRole,
  mode: clinicApiContext.mode,
  fallbackToMock: import.meta.env.VITE_TEMPLATE_REGISTRY_API_FALLBACK !== "false"
});
