import { createTenantClient, type TenantClientMode } from "@clinic-saas/api-client";
import type { TenantDetail, TenantSummary } from "@clinic-saas/shared-types";
import { buildOwnerAuthHeaders, ownerApiContext, refreshOwnerAccessToken } from "./ownerApiContext";

function getMode(value: string | undefined): TenantClientMode {
  if (value === "real" || value === "mock" || value === "auto") {
    return value;
  }

  return "auto";
}

export const tenantClient = createTenantClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  mode: getMode(import.meta.env.VITE_TENANT_API_MODE),
  fallbackToMock: import.meta.env.VITE_TENANT_API_FALLBACK !== "false",
  ownerRole: ownerApiContext.ownerRole,
  headers: () => buildOwnerAuthHeaders(),
  refreshAccessToken: () => refreshOwnerAccessToken(import.meta.env.VITE_API_BASE_URL)
});

const DETAIL_CACHE_TTL_MS = 60_000;
const tenantDetailCache = new Map<string, { detail: TenantDetail; cachedAt: number }>();

/**
 * Lưu bộ nhớ đệm ngắn hạn cho hồ sơ chi tiết phòng khám để đồng bộ nhanh giữa bảng và ngăn chi tiết.
 */
export function cacheTenantDetail(detail: TenantDetail): void {
  tenantDetailCache.set(detail.id, { detail, cachedAt: Date.now() });
}

/**
 * Lấy hồ sơ chi tiết từ bộ nhớ đệm nếu còn hiệu lực.
 */
export function getCachedTenantDetail(tenantId: string): TenantDetail | undefined {
  const entry = tenantDetailCache.get(tenantId);
  if (!entry) {
    return undefined;
  }

  if (Date.now() - entry.cachedAt > DETAIL_CACHE_TTL_MS) {
    tenantDetailCache.delete(tenantId);
    return undefined;
  }

  return entry.detail;
}

/**
 * Hợp nhất dữ liệu chi tiết thật (tên miền, trạng thái tên miền, tính năng, chuyên khoa) vào dòng tóm tắt tương ứng.
 */
export function mergeTenantDetailIntoSummary(summary: TenantSummary, detail: TenantDetail): TenantSummary {
  return {
    ...summary,
    displayName: detail.displayName || summary.displayName,
    clinicName: detail.clinicName || summary.clinicName,
    status: detail.status,
    planCode: detail.planCode,
    planDisplayName: detail.planDisplayName || summary.planDisplayName,
    specialty: detail.specialty || summary.specialty,
    defaultDomainName: detail.defaultDomainName || summary.defaultDomainName,
    domainStatus: detail.domainStatus !== "unknown" ? detail.domainStatus : summary.domainStatus,
    moduleCodes: [...detail.moduleCodes],
    contactEmail: detail.contactEmail || summary.contactEmail
  };
}

/**
 * Cập nhật đồng bộ 1 phần tử trong danh sách phòng khám theo hồ sơ chi tiết mới nhất.
 */
export function mergeTenantDetailIntoList(list: TenantSummary[], detail: TenantDetail): TenantSummary[] {
  cacheTenantDetail(detail);
  return list.map((item) => (item.id === detail.id ? mergeTenantDetailIntoSummary(item, detail) : item));
}

function needsHydration(summary: TenantSummary): boolean {
  return !summary.defaultDomainName || summary.domainStatus === "unknown" || summary.moduleCodes.length === 0;
}

/**
 * Bổ sung dữ liệu thật (tên miền, trạng thái DNS/SSL, danh sách tính năng) cho danh sách phòng khám
 * khi endpoint tóm tắt `GET /api/tenants` chưa trả các trường chi tiết.
 * Thực hiện theo từng đợt nhỏ (concurrency = 6) và dùng bộ nhớ đệm 60 giây để mượt và tiết kiệm băng thông.
 */
export async function hydrateTenantSummaries(
  summaries: TenantSummary[],
  onProgress?: (nextList: TenantSummary[]) => void
): Promise<TenantSummary[]> {
  let current = summaries.map((item) => {
    const cached = getCachedTenantDetail(item.id);
    return cached ? mergeTenantDetailIntoSummary(item, cached) : item;
  });

  if (onProgress) {
    onProgress(current);
  }

  const pendingIds = current.filter(needsHydration).map((item) => item.id);
  if (pendingIds.length === 0) {
    return current;
  }

  const batchSize = 6;
  for (let index = 0; index < pendingIds.length; index += batchSize) {
    const batch = pendingIds.slice(index, index + batchSize);
    const results = await Promise.allSettled(batch.map((id) => tenantClient.getTenant(id)));

    const resolvedMap = new Map<string, TenantDetail>();
    for (const result of results) {
      if (result.status === "fulfilled") {
        cacheTenantDetail(result.value);
        resolvedMap.set(result.value.id, result.value);
      }
    }

    if (resolvedMap.size > 0) {
      current = current.map((item) => {
        const detail = resolvedMap.get(item.id);
        return detail ? mergeTenantDetailIntoSummary(item, detail) : item;
      });

      if (onProgress) {
        onProgress(current);
      }
    }
  }

  return current;
}
