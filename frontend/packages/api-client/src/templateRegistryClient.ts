import type { TemplateList, TemplateSummary } from "@clinic-saas/shared-types";
import { createClinicHttpClient, type ClinicTenantContext } from "./clinic";
import type { HttpHeaderSource } from "./httpClient";

type BackendTemplateSummary = Partial<Record<keyof TemplateSummary, unknown>>;

type BackendTemplateList = {
  items?: BackendTemplateSummary[];
};

export type ClinicTemplateRegistryClientOptions = {
  baseUrl: string;
  tenantId: ClinicTenantContext;
  clinicRole?: string;
  headers?: HttpHeaderSource;
};

export type ClinicTemplateRegistryClient = {
  listTemplates(): Promise<TemplateSummary[]>;
};

export type { TemplateList, TemplateSummary } from "@clinic-saas/shared-types";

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

export function createClinicTemplateRegistryClient(
  options: ClinicTemplateRegistryClientOptions
): ClinicTemplateRegistryClient {
  const http = createClinicHttpClient({
    baseUrl: options.baseUrl,
    tenantId: options.tenantId,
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
    }
  };
}
