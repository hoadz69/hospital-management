/**
 * Hằng số đường dẫn nội bộ của phân hệ Quản trị Phòng khám.
 * Tách riêng khỏi router/index.ts để tránh phụ thuộc vòng (circular import TDZ)
 * khi layout/component/page đọc đường dẫn điều hướng.
 */
export const billingRouteSegment = "billing" as const;
export const billingRoutePath = `/${billingRouteSegment}` as const;
export const recordsRoutePath = "/records" as const;
export const notificationsRoutePath = "/notifications" as const;
export const settingsRoutePath = "/settings" as const;
export const notificationPreferencesRoutePath = "/settings/notifications" as const;
export const patientEditRoutePath = "/patients/:patientId/edit" as const;
export const doctorCreateRoutePath = "/staff/new" as const;
export const doctorEditRoutePath = "/staff/:staffId/edit" as const;
export const websiteRootRoutePath = "/website" as const;
export const websiteBuilderShellRoutePath = "/website/builder" as const;
export const menuContentBuilderRoutePath = "/website/menu-content" as const;
export const publishHistoryRoutePath = "/website/publish-history" as const;
export const brandLogoRoutePath = "/website/brand-logo" as const;
export const sliderEditorRoutePath = "/website/sliders" as const;
export const templateLibraryRoutePath = "/website/templates" as const;
export const domainSettingsRoutePath = "/website/domains" as const;

export const websiteBuilderRoutePaths = {
  builder: websiteBuilderShellRoutePath,
  menuContent: menuContentBuilderRoutePath,
  publishHistory: publishHistoryRoutePath,
  brandLogo: brandLogoRoutePath,
  sliders: sliderEditorRoutePath,
  templates: templateLibraryRoutePath,
  domains: domainSettingsRoutePath
} as const;
