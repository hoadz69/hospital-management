import type {
  ActiveTemplateResponse,
  TemplateApplyApiMode,
  TemplateApplyRequest,
  TemplateApplyResponse,
  TemplateDiffResponse,
  TemplateDetail,
  TemplateList,
  TemplateSummary
} from "@clinic-saas/shared-types";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";
import type { HttpHeaderSource } from "./httpClient";

type BackendTemplateSummary = Partial<Record<keyof TemplateSummary, unknown>>;

type BackendTemplateDetail = Partial<Record<keyof TemplateDetail, unknown>>;

type BackendTemplateList = {
  items?: BackendTemplateSummary[];
};

type BackendTemplateApplyResponse = Partial<Record<keyof TemplateApplyResponse, unknown>>;

type BackendActiveTemplateResponse = Partial<Record<keyof ActiveTemplateResponse, unknown>>;

type BackendTemplateDiffResponse = Partial<Record<keyof TemplateDiffResponse, unknown>>;

export type ClinicTemplateRegistryClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  clinicRole?: string;
  headers?: HttpHeaderSource;
  refreshAccessToken?: () => Promise<string | null>;
};

export type ClinicTemplateRegistryClient = {
  listTemplates(): Promise<TemplateSummary[]>;
  getTemplate(templateKey: string): Promise<TemplateDetail>;
  getActiveTemplate(): Promise<ActiveTemplateResponse>;
  previewTemplateDiff(request: TemplateApplyRequest): Promise<TemplateDiffResponse>;
  applyTemplate(request: TemplateApplyRequest): Promise<TemplateApplyResponse>;
};

export type {
  ActiveTemplateResponse,
  TemplateApplyApiMode,
  TemplateApplyRequest,
  TemplateApplyResponse,
  TemplateDiffResponse,
  TemplateDetail,
  TemplateList,
  TemplateSummary
} from "@clinic-saas/shared-types";

function resolveTenantId(source: ClinicTenantContext): string {
  const tenantId = typeof source === "function" ? source() : source;
  if (!tenantId || tenantId.trim() === "") {
    throw new Error("Template registry client requires tenant context.");
  }

  return tenantId.trim();
}

function toString(value: unknown, fallback: string) {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toStringArray(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === "string") : [];
}

function toStringRecord(value: unknown): Record<string, string> {
  if (!value || typeof value !== "object" || Array.isArray(value)) {
    return {};
  }

  return Object.fromEntries(
    Object.entries(value).filter((entry): entry is [string, string] => typeof entry[1] === "string")
  );
}

function toNullableString(value: unknown): string | null {
  return typeof value === "string" && value.trim() !== "" ? value : null;
}

function adaptTemplateSummary(raw: BackendTemplateSummary): TemplateSummary {
  const templateKey = toString(raw.templateKey, "unknown-template");
  return {
    templateKey,
    name: toString(raw.name, templateKey),
    specialty: toString(raw.specialty, "Đa khoa"),
    previewImageUrl: toString(raw.previewImageUrl, ""),
    supportedModes: toStringArray(raw.supportedModes)
  };
}

function adaptTemplateDetail(raw: BackendTemplateDetail): TemplateDetail {
  const summary = adaptTemplateSummary(raw);
  return {
    ...summary,
    description: toString(raw.description, ""),
    defaultModules: toStringArray(raw.defaultModules),
    themeTokens: toStringRecord(raw.themeTokens)
  };
}

function adaptTemplateApplyResponse(
  raw: BackendTemplateApplyResponse,
  tenantId: string,
  request: TemplateApplyRequest
): TemplateApplyResponse {
  return {
    tenantId: toString(raw.tenantId, tenantId),
    templateKey: toString(raw.templateKey, request.templateKey),
    mode: toString(raw.mode, request.mode) as TemplateApplyApiMode,
    appliedAtUtc: toString(raw.appliedAtUtc, new Date().toISOString()),
    appliedBy: toNullableString(raw.appliedBy),
    status: toString(raw.status, "applied")
  };
}

function adaptActiveTemplateResponse(raw: BackendActiveTemplateResponse, tenantId: string): ActiveTemplateResponse {
  return {
    tenantId: toString(raw.tenantId, tenantId),
    templateKey: toString(raw.templateKey, "unknown-template"),
    mode: toString(raw.mode, "style-only") as TemplateApplyApiMode,
    appliedAtUtc: toString(raw.appliedAtUtc, new Date().toISOString())
  };
}

function adaptTemplateDiffResponse(
  raw: BackendTemplateDiffResponse,
  tenantId: string,
  request: TemplateApplyRequest
): TemplateDiffResponse {
  return {
    tenantId: toString(raw.tenantId, tenantId),
    templateKey: toString(raw.templateKey, request.templateKey),
    mode: toString(raw.mode, request.mode) as TemplateApplyApiMode,
    changedAreas: toStringArray(raw.changedAreas)
  };
}

export function createClinicTemplateRegistryClient(
  options: ClinicTemplateRegistryClientOptions
): ClinicTemplateRegistryClient {
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId: options.tenantId,
    refreshAccessToken: options.refreshAccessToken,
    headers: () => ({
      ...(typeof options.headers === "function" ? options.headers() : options.headers),
      "X-Clinic-Role": options.clinicRole
    })
  });

  return {
    async listTemplates() {
      const tenantId = resolveTenantId(options.tenantId);
      const payload = await http.request<BackendTemplateList>(`/api/tenants/${tenantId}/template/registry`);
      return (payload.items ?? []).map(adaptTemplateSummary);
    },
    async getTemplate(templateKey) {
      const tenantId = resolveTenantId(options.tenantId);
      const payload = await http.request<BackendTemplateDetail>(
        `/api/tenants/${tenantId}/template/registry/${encodeURIComponent(templateKey)}`
      );
      return adaptTemplateDetail(payload);
    },
    async getActiveTemplate() {
      const tenantId = resolveTenantId(options.tenantId);
      const payload = await http.request<BackendActiveTemplateResponse>(`/api/tenants/${tenantId}/template/active`);
      return adaptActiveTemplateResponse(payload, tenantId);
    },
    async previewTemplateDiff(request) {
      const tenantId = resolveTenantId(options.tenantId);
      const payload = await http.request<BackendTemplateDiffResponse>(
        `/api/tenants/${tenantId}/template/preview-diff`,
        {
          method: "POST",
          body: request
        }
      );

      return adaptTemplateDiffResponse(payload, tenantId, request);
    },
    async applyTemplate(request) {
      const tenantId = resolveTenantId(options.tenantId);
      const payload = await http.request<BackendTemplateApplyResponse>(`/api/tenants/${tenantId}/template/apply`, {
        method: "POST",
        body: request
      });

      return adaptTemplateApplyResponse(payload, tenantId, request);
    }
  };
}
