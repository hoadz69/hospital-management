import type { WebsiteSettings, WebsiteSettingsUpdateRequest } from "@clinic-saas/shared-types";
import {
  brandColorKeys,
  createBrandColorsSettingsPayload,
  createBrandMediaSettingsPayload,
  createBrandRefreshStatusMessage,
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
    keywords: ["clinic"],
    ogImageUrl: "/assets/old-og.jpg"
  },
  customDomain: "clinic.example.test",
  homepageModules: [
    {
      moduleKey: "intro",
      label: "Giới thiệu phòng khám",
      order: 1,
      isEnabled: true
    }
  ],
  navigationItems: [
    {
      itemKey: "home",
      label: "Home",
      order: 1,
      level: 0,
      showInNav: true,
      showInFooter: false,
      isHidden: false
    }
  ],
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

const mediaPayload: WebsiteSettingsUpdateRequest = createBrandMediaSettingsPayload(settings, {
  faviconUrl: "/assets/new-favicon.png",
  ogImageUrl: "/assets/new-og.jpg"
});

mediaPayload.logoUrl satisfies string | null;
mediaPayload.faviconUrl satisfies string | null;
mediaPayload.seoMeta.ogImageUrl satisfies string | null;

const refreshStatus: string = createBrandRefreshStatusMessage("Brand & Logo", settings.updatedAt);
refreshStatus satisfies string;
