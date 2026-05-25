import type { WebsiteSettings, WebsiteSettingsUpdateRequest } from "@clinic-saas/shared-types";

export const brandColorKeys = ["primary", "secondary", "accent"] as const;

export type BrandColorKey = (typeof brandColorKeys)[number];

export type BrandColorDraft = Record<BrandColorKey, string>;

export type BrandMediaDraft = {
  faviconUrl: string | null;
  ogImageUrl: string | null;
};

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
    customDomain: settings.customDomain,
    homepageModules: settings.homepageModules,
    navigationItems: settings.navigationItems
  };
}

export function createBrandMediaSettingsPayload(
  settings: WebsiteSettings,
  media: BrandMediaDraft
): WebsiteSettingsUpdateRequest {
  return {
    themeKey: settings.themeKey,
    logoUrl: settings.logoUrl,
    faviconUrl: media.faviconUrl,
    brandColors: settings.brandColors,
    contactInfo: settings.contactInfo,
    socialLinks: settings.socialLinks,
    seoMeta: {
      ...settings.seoMeta,
      ogImageUrl: media.ogImageUrl
    },
    customDomain: settings.customDomain,
    homepageModules: settings.homepageModules,
    navigationItems: settings.navigationItems
  };
}

export function createBrandRefreshStatusMessage(sectionName: string, updatedAt: string): string {
  return `Đã refresh ${sectionName} từ Website CMS settings cập nhật ${updatedAt || "vừa xong"}.`;
}
