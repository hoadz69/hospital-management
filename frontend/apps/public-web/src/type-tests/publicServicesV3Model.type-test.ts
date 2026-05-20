import type { ClinicService } from "@clinic-saas/shared-types";
import {
  buildPublicServiceFilters,
  filterPublicServiceCards,
  formatPublicServicePrice,
  toPublicServiceCard,
  type PublicServiceCard
} from "../components/publicServicesV3Model";

const service = {
  id: "svc-test",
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

const card: PublicServiceCard = toPublicServiceCard(service, 0);
const filters = buildPublicServiceFilters([card]);
const filtered = filterPublicServiceCards([card], [card.categoryLabel]);
const price: string = formatPublicServicePrice(service.price, service.currency);

void filters;
void filtered;
void price;
