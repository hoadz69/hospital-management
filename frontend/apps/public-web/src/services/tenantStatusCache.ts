import type { PublicTenantStatusResponse } from "@clinic-saas/shared-types";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type TenantStatusCacheEntry = {
  status: PublicTenantStatusResponse;
  source: "api" | "mock";
  fetchedAtMs: number;
};

const CACHE_TTL_MS = 30_000;
let cachedEntry: TenantStatusCacheEntry | null = null;

export async function getCachedPublicTenantStatus(forceRefresh = false): Promise<TenantStatusCacheEntry> {
  const now = Date.now();
  if (!forceRefresh && cachedEntry && now - cachedEntry.fetchedAtMs < CACHE_TTL_MS) {
    return cachedEntry;
  }

  const result = await publicWebsiteClient.getTenantStatus();
  cachedEntry = {
    status: result.data,
    source: result.source,
    fetchedAtMs: now
  };
  return cachedEntry;
}

export function getLastKnownTenantStatus(): PublicTenantStatusResponse | null {
  return cachedEntry?.status ?? null;
}

export function clearTenantStatusCache(): void {
  cachedEntry = null;
}
