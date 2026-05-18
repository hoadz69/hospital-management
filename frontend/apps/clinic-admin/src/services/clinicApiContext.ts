import { mockTenant } from "@clinic-saas/shared-types";

const DEFAULT_CLINIC_ROLE = "clinic.admin";

export type ClinicApiMode = "auto" | "real" | "mock";

export type ClinicApiContextInput = {
  envTenantId?: string;
  envClinicRole?: string;
  envMode?: string;
};

export type ClinicApiContext = {
  tenantId: string;
  clinicRole: string;
  mode: ClinicApiMode;
};

function resolveMode(value: string | undefined): ClinicApiMode {
  if (value === "real" || value === "mock" || value === "auto") {
    return value;
  }

  return "auto";
}

export function resolveClinicApiContext(input: ClinicApiContextInput = {}): ClinicApiContext {
  const mode = resolveMode(input.envMode);
  const tenantId = input.envTenantId?.trim() || (mode === "mock" ? mockTenant.id : "");

  return {
    tenantId,
    clinicRole: input.envClinicRole?.trim() || DEFAULT_CLINIC_ROLE,
    mode
  };
}

export const clinicApiContext = resolveClinicApiContext({
  envTenantId: import.meta.env.VITE_CLINIC_TENANT_ID,
  envClinicRole: import.meta.env.VITE_CLINIC_API_ROLE,
  envMode: import.meta.env.VITE_WEBSITE_CMS_API_MODE
});
