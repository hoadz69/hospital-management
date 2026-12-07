import type { TenantSummary } from "@clinic-saas/shared-types";
import {
  formatDateVi,
  formatDomainStatus,
  formatModuleCode,
  formatPlanLabel,
  formatTenantStatus,
  resolveTenantDomain,
  resolveTenantModules
} from "../services/labels";

const tenantListExportHeader = [
  "Slug",
  "Display name",
  "Clinic name",
  "Status",
  "Plan",
  "Domain",
  "Domain status",
  "Modules",
  "Contact email",
  "Created at"
];

const localizedTenantListExportHeader = [
  "Mã định danh",
  "Tên hiển thị",
  "Tên pháp lý phòng khám",
  "Trạng thái",
  "Gói dịch vụ",
  "Tên miền",
  "Trạng thái tên miền",
  "Tính năng đang bật",
  "Email liên hệ",
  "Ngày tạo"
];

function escapeCsvCell(value: string) {
  if (/[",\r\n]/.test(value)) {
    return `"${value.replaceAll('"', '""')}"`;
  }

  return value;
}

function formatExportDate(value: Date) {
  return value.toISOString().slice(0, 10);
}

/**
 * Giữ nguyên hợp đồng xuất CSV chuẩn để đảm bảo tương thích với type-test hiện có.
 */
export function buildOwnerTenantListCsv(tenants: TenantSummary[]) {
  const rows = tenants.map((tenant) =>
    [
      tenant.slug,
      tenant.displayName,
      tenant.clinicName,
      tenant.status,
      tenant.planDisplayName,
      tenant.defaultDomainName,
      tenant.domainStatus,
      tenant.moduleCodes.join("|"),
      tenant.contactEmail,
      tenant.createdAt
    ]
      .map(escapeCsvCell)
      .join(",")
  );

  return [tenantListExportHeader.join(","), ...rows].join("\r\n");
}

/**
 * Xuất danh sách phòng khám dạng CSV tiếng Việt kèm UTF-8 BOM để mở đúng dấu trong Excel.
 */
export function buildLocalizedOwnerTenantListCsv(tenants: TenantSummary[]) {
  const rows = tenants.map((tenant) =>
    [
      tenant.slug,
      tenant.displayName,
      tenant.clinicName,
      formatTenantStatus(tenant.status),
      formatPlanLabel(tenant.planCode, tenant.planDisplayName),
      resolveTenantDomain(tenant),
      formatDomainStatus(tenant.domainStatus),
      resolveTenantModules(tenant).map(formatModuleCode).join(" | "),
      tenant.contactEmail,
      formatDateVi(tenant.createdAt)
    ]
      .map(escapeCsvCell)
      .join(",")
  );

  return `\uFEFF${[localizedTenantListExportHeader.join(","), ...rows].join("\r\n")}`;
}

export function buildOwnerTenantListExportFileName(now = new Date()) {
  return `owner-tenants-${formatExportDate(now)}.csv`;
}
