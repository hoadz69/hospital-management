import type { WebsiteSettings, WebsiteSettingsUpdateRequest } from "@clinic-saas/shared-types";
import {
  brandColorKeys,
  createBrandColorsSettingsPayload,
  type BrandColorKey
} from "../components/brandLogoSettingsModel";

const settings: WebsiteSettings = {
  tenantId: "11111111-1111-1111-1111-111111111111",
  themeKey: "clinic-growth",
  logoUrl: "/assets/logo.png",
  faviconUrl: "/assets/favicon.png",
  brandColors: {
    primary: "#0f766e",
    secondary: "#0369a1",
    accent: "#f59e0b"
  },
  contactInfo: {
    phone: "1900 6688",
    email: "clinic@example.test",
    address: "Quan 1",
    mapUrl: null
  },
  socialLinks: {},
  seoMeta: {
    title: "Clinic",
    description: "Clinic demo",
    keywords: ["clinic"]
  },
  customDomain: "clinic.example.test",
  updatedAt: "2026-05-22T00:00:00.000Z"
};

const payload: WebsiteSettingsUpdateRequest = createBrandColorsSettingsPayload(settings, {
  primary: "#115e59",
  secondary: "#0ea5e9",
  accent: "#f97316"
});

brandColorKeys satisfies readonly BrandColorKey[];
payload.logoUrl satisfies string | null;
payload.brandColors.primary satisfies string;
payload.brandColors.secondary satisfies string;
payload.brandColors.accent satisfies string;
