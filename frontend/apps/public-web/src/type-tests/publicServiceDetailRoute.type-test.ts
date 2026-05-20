import type { ClinicService } from "@clinic-saas/shared-types";
import {
  buildPublicServiceDetail,
  findPublicServiceBySlug,
  toPublicServiceSlug,
  type PublicServiceDetail
} from "../components/publicServiceDetailModel";
import { serviceDetailRoutePath } from "../router";

const detailPath: "/services/:slug" = serviceDetailRoutePath;

const service: ClinicService = {
  id: "svc-heart-screening",
  tenantId: "tenant-demo",
  name: "Kham tim mach tong quat",
  category: "specialist",
  description: "Danh gia tong quan suc khoe tim mach.",
  duration: 60,
  price: 750000,
  currency: "VND",
  status: "active",
  createdAt: "2026-05-20T00:00:00.000Z",
  updatedAt: "2026-05-20T00:00:00.000Z"
};

const slug: string = toPublicServiceSlug(service);
const found: ClinicService | null = findPublicServiceBySlug([service], slug);
const detail: PublicServiceDetail = buildPublicServiceDetail(service, []);

detailPath satisfies string;
slug satisfies string;
found satisfies ClinicService | null;
detail.sections[0].id satisfies string;
detail.pricingRows[0].priceLabel satisfies string;
