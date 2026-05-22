import type { WebsiteSettings, WebsiteSettingsUpdateRequest } from "@clinic-saas/shared-types";

export const brandColorKeys = ["primary", "secondary", "accent"] as const;

export type BrandColorKey = (typeof brandColorKeys)[number];

export type BrandColorDraft = Record<BrandColorKey, string>;

export function createBrandColorsSettingsPayload(
  settings: WebsiteSettings,
  brandColors: BrandColorDraft
): WebsiteSettingsUpdateRequest {
  return {
    themeKey: settings.themeKey,
    logoUrl: settings.logoUrl,
    faviconUrl: settings.faviconUrl,
    brandColors: {
      ...settings.brandColors,
      ...brandColors
    },
    contactInfo: settings.contactInfo,
    socialLinks: settings.socialLinks,
    seoMeta: settings.seoMeta,
    customDomain: settings.customDomain
  };
}
