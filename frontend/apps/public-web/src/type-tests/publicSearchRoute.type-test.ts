import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import SearchPage from "../pages/SearchPage.vue";
import {
  buildPublicSearchResults,
  filterPublicSearchResults,
  publicSearchTabs,
  type PublicSearchResultCard
} from "../components/publicSearchResultsModel";
import { router, searchRoutePath } from "../router";

const searchPath: "/search" = searchRoutePath;
const routeExists = router.getRoutes().some((route) => route.path === searchPath);

const service = {
  id: "svc-search",
  tenantId: "tenant-test",
  name: "Kham tong quat",
  category: "general",
  description: "Kham suc khoe co ban",
  duration: 30,
  price: 350000,
  currency: "VND",
  status: "active",
  createdAt: "2026-05-20T00:00:00.000Z",
  updatedAt: "2026-05-20T00:00:00.000Z"
} satisfies ClinicService;

const doctor = {
  id: "staff-search",
  tenantId: "tenant-test",
  fullName: "BS Nguyen Van A",
  role: "doctor",
  specialization: "Noi tong quat",
  phone: "0901000000",
  email: "doctor@example.test",
  avatarUrl: null,
  status: "active",
  schedule: [],
  assignedServices: [service.id],
  createdAt: "2026-05-20T00:00:00.000Z",
  updatedAt: "2026-05-20T00:00:00.000Z"
} satisfies StaffMember;

const results: PublicSearchResultCard[] = buildPublicSearchResults([service], [doctor]);
const filtered = filterPublicSearchResults(results, {
  query: "kham",
  tab: "Tất cả",
  specialties: ["Nội tổng quát"]
});
const tabs: readonly string[] = publicSearchTabs;

void SearchPage;
void routeExists;
void filtered;
void tabs;
