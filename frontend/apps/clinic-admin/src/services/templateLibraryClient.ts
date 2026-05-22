import {
  createClinicTemplateRegistryClient,
  type ClinicTemplateRegistryClient,
  type TemplateSummary
} from "@clinic-saas/api-client";
import { clinicApiContext, type ClinicApiMode } from "./clinicApiContext";

type TemplateLayoutStyle = "Modern" | "Classic" | "Minimal";
type TemplateColorTheme = "Blue" | "Green" | "Pink" | "Purple" | "Dark";

export type TemplateLibraryTemplate = {
  id: string;
  name: string;
  specialty: string;
  layoutStyle: TemplateLayoutStyle;
  colorTheme: TemplateColorTheme;
  previewTone: string;
  applied: boolean;
  supportedModes: string[];
};

export type TemplateLibrarySource = "api" | "mock";

export type TemplateLibraryResult = {
  items: TemplateLibraryTemplate[];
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

function createRealClient(options: TemplateLibraryClientOptions): ClinicTemplateRegistryClient | null {
  if (!hasConfiguredBaseUrl(options.baseUrl) || !options.tenantId.trim()) {
    return null;
  }

  return createClinicTemplateRegistryClient({
    baseUrl: options.baseUrl!,
    tenantId: options.tenantId,
    clinicRole: options.clinicRole
  });
}

export function createTemplateLibraryClient(options: TemplateLibraryClientOptions): TemplateLibraryClient {
  const fallbackEnabled = options.fallbackToMock !== false;

  if (options.mode === "mock" || (!hasConfiguredBaseUrl(options.baseUrl) && options.mode === "auto")) {
    return {
      listTemplates() {
        return Promise.resolve({
          items: cloneMockTemplates(),
          source: "mock"
        });
      }
    };
  }

  const realClient = createRealClient(options);

  return {
    async listTemplates() {
      if (!realClient) {
        return {
          items: cloneMockTemplates(),
          source: "mock"
        };
      }

      try {
        const templates = await realClient.listTemplates();
        return {
          items: templates.map(toTemplateDefinition),
          source: "api"
        };
      } catch (error) {
        if (!fallbackEnabled) {
          throw error;
        }

        return {
          items: cloneMockTemplates(),
          source: "mock"
        };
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
