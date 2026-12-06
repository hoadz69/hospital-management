import { HttpError } from "@clinic-saas/api-client";
import { publicWebsiteClient, resolvePublicTenantId } from "./publicWebsiteClient";

export async function resolveAuthTenantId(queryTenantId?: unknown): Promise<string> {
  if (typeof queryTenantId === "string" && queryTenantId.trim() !== "") {
    return queryTenantId.trim();
  }

  const fromEnv = (import.meta.env.VITE_PUBLIC_TENANT_ID ?? import.meta.env.VITE_CLINIC_TENANT_ID ?? "").trim();
  if (fromEnv) {
    return fromEnv;
  }

  const resolved = await resolvePublicTenantId({
    baseUrl: import.meta.env.VITE_API_BASE_URL ?? "",
    tenantDomain:
      import.meta.env.VITE_PUBLIC_TENANT_DOMAIN
      ?? (typeof window === "undefined" ? "" : window.location.host),
    mode: "auto",
    fallbackToMock: true
  });

  if (resolved) {
    return resolved;
  }

  const status = await publicWebsiteClient.getTenantStatus();
  return status.data.tenantId;
}

export function extractApiErrorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpError) {
    const payload = error.payload;
    if (payload && typeof payload === "object") {
      const record = payload as Record<string, unknown>;
      if (typeof record.detail === "string" && record.detail.trim() !== "") {
        return record.detail.trim();
      }
      if (typeof record.message === "string" && record.message.trim() !== "") {
        return record.message.trim();
      }
      if (typeof record.error === "string" && record.error.trim() !== "") {
        return record.error.trim();
      }
      if (record.errors && typeof record.errors === "object") {
        const firstEntry = Object.values(record.errors as Record<string, unknown>).find(
          (val) => Array.isArray(val) && val.length > 0 && typeof val[0] === "string"
        ) as string[] | undefined;
        if (firstEntry?.[0]) {
          return firstEntry[0];
        }
      }
      if (typeof record.title === "string" && record.title.trim() !== "") {
        return record.title.trim();
      }
    }
    return error.message || fallback;
  }

  if (error instanceof Error && error.message.trim() !== "") {
    return error.message;
  }

  return fallback;
}
