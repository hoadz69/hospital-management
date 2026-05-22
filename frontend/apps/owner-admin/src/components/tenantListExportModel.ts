import type { TenantSummary } from "@clinic-saas/shared-types";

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

function escapeCsvCell(value: string) {
  if (/[",\r\n]/.test(value)) {
    return `"${value.replaceAll('"', '""')}"`;
  }

  return value;
}

function formatExportDate(value: Date) {
  return value.toISOString().slice(0, 10);
}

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

export function buildOwnerTenantListExportFileName(now = new Date()) {
  return `owner-tenants-${formatExportDate(now)}.csv`;
}
