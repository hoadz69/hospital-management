import type { TenantSummary } from "@clinic-saas/shared-types";
import {
  buildOwnerTenantListCsv,
  buildOwnerTenantListExportFileName
} from "../components/tenantListExportModel";

const tenants: TenantSummary[] = [
  {
    id: "tenant-alpha",
    slug: "alpha-care",
    displayName: "Alpha Care",
    clinicName: "Alpha Care Clinic",
    status: "Active",
    planCode: "growth",
    planDisplayName: "Growth",
    specialty: "General clinic",
    defaultDomainName: "alpha.example.test",
    domainStatus: "verified",
    moduleCodes: ["website", "booking"],
    createdAt: "2026-05-01T09:00:00.000Z",
    contactEmail: "owner@alpha.example"
  },
  {
    id: "tenant-beta",
    slug: "beta-dental",
    displayName: "Beta, Dental",
    clinicName: 'Beta "Dental" Clinic',
    status: "Draft",
    planCode: "starter",
    planDisplayName: "Starter",
    specialty: "Dental",
    defaultDomainName: "",
    domainStatus: "pending",
    moduleCodes: ["catalog", "reports"],
    createdAt: "2026-05-02T10:30:00.000Z",
    contactEmail: "owner@beta.example"
  }
];

const csv = buildOwnerTenantListCsv(tenants);
const filename = buildOwnerTenantListExportFileName(new Date("2026-05-22T04:00:00.000Z"));

csv satisfies string;
filename satisfies string;

function assert(condition: unknown, message: string): asserts condition {
  if (!condition) {
    throw new Error(message);
  }
}

assert(filename === "owner-tenants-2026-05-22.csv", "Filename must use a stable owner tenant export prefix.");
assert(csv.startsWith("Slug,Display name,Clinic name,Status,Plan,Domain,Domain status,Modules,Contact email,Created at"), "CSV header should describe exported tenant columns.");
assert(csv.includes("alpha-care,Alpha Care,Alpha Care Clinic,Active,Growth,alpha.example.test,verified,website|booking,owner@alpha.example,2026-05-01T09:00:00.000Z"), "CSV should include the first tenant row.");
assert(csv.includes('beta-dental,"Beta, Dental","Beta ""Dental"" Clinic",Draft,Starter,,pending,catalog|reports,owner@beta.example,2026-05-02T10:30:00.000Z'), "CSV should escape comma and quote characters.");
