export type WebsiteContactInfo = {
  phone: string | null;
  email: string | null;
  address: string | null;
  mapUrl: string | null;
};

export type WebsiteSeoMeta = {
  title: string;
  description: string;
  keywords: string[];
  ogImageUrl: string | null;
};

export type WebsiteHomepageModule = {
  moduleKey: string;
  label: string;
  order: number;
  isEnabled: boolean;
};

export type WebsiteNavigationItem = {
  itemKey: string;
  label: string;
  order: number;
  level: number;
  showInNav: boolean;
  showInFooter: boolean;
  isHidden: boolean;
};

export type WebsiteSettings = {
  tenantId: string;
  themeKey: string;
  logoUrl: string | null;
  faviconUrl: string | null;
  brandColors: Record<string, string>;
  contactInfo: WebsiteContactInfo;
  socialLinks: Record<string, string>;
  seoMeta: WebsiteSeoMeta;
  customDomain: string | null;
  homepageModules: WebsiteHomepageModule[];
  navigationItems: WebsiteNavigationItem[];
  updatedAt: string;
};

export type WebsiteSettingsUpdateRequest = {
  themeKey: string;
  logoUrl: string | null;
  faviconUrl: string | null;
  brandColors: Record<string, string>;
  contactInfo: WebsiteContactInfo;
  socialLinks: Record<string, string>;
  seoMeta: WebsiteSeoMeta;
  customDomain: string | null;
  homepageModules?: WebsiteHomepageModule[];
  navigationItems?: WebsiteNavigationItem[];
};

export type WebsiteLogoAssetResponse = {
  tenantId: string;
  storedFileName: string;
  logoUrl: string;
  contentType: string;
  sizeBytes: number;
  sha256: string;
};

export type WebsiteSlider = {
  id: string;
  tenantId: string;
  title: string;
  subtitle: string | null;
  imageUrl: string;
  ctaText: string | null;
  ctaUrl: string | null;
  order: number;
  isEnabled: boolean;
};

export type WebsiteSliderMutationRequest = {
  title: string;
  subtitle: string | null;
  imageUrl: string;
  ctaText: string | null;
  ctaUrl: string | null;
  order: number;
  isEnabled: boolean;
};

export type WebsiteSliderList = {
  items: WebsiteSlider[];
};

export type WebsitePageSection = {
  sectionKey: string;
  componentType: string;
  content: Record<string, string>;
};

export type WebsitePage = {
  tenantId: string;
  pageKey: string;
  sections: WebsitePageSection[];
  publishStatus: string;
  lastModifiedAt: string;
};

export type WebsitePageMutationRequest = {
  sections: WebsitePageSection[];
  publishStatus: string;
};

export type WebsitePageList = {
  items: WebsitePage[];
};

export type WebsitePublishResponse = {
  tenantId: string;
  status: string;
  version: string;
  publishedAt: string;
};

export type WebsitePublishHistoryItem = {
  version: string;
  status: string;
  publishedAt: string;
  publishedBy: string | null;
  canRestore: boolean;
};

export type WebsitePublishHistory = {
  items: WebsitePublishHistoryItem[];
};

export type WebsitePublishDiffRow = {
  key: string;
  label: string;
  before: string;
  after: string;
};

export type WebsitePublishDiff = {
  version: string;
  comparedToVersion: string;
  rows: WebsitePublishDiffRow[];
};

export type WebsitePublishRollbackRequest = {
  requestedBy: string;
  auditReason: string;
};

export type WebsitePublishRollbackResponse = {
  requestId: string;
  tenantId: string;
  sourceVersion: string;
  status: string;
  requestedBy: string;
  auditReason: string;
  createdAt: string;
};

export type WebsitePublishRollbackHistory = {
  items: WebsitePublishRollbackResponse[];
};

export type WebsitePublishRestoreRequest = {
  requestedBy: string;
  auditReason: string;
};

export type WebsitePublishRestoreResponse = {
  requestId: string;
  tenantId: string;
  sourceVersion: string;
  status: string;
  restoredSettings: boolean;
  restoredPages: number;
  restoredSliders: number;
  requestedBy: string;
  auditReason: string;
  restoredAt: string;
};

export type WebsitePublishHistoryExportRequest = {
  requestedBy: string;
  auditReason: string;
  format: string;
};

export type WebsitePublishHistoryExportResponse = {
  requestId: string;
  tenantId: string;
  status: string;
  format: string;
  itemCount: number;
  requestedBy: string;
  auditReason: string;
  createdAt: string;
};

export type WebsitePublishHistoryExportList = {
  items: WebsitePublishHistoryExportResponse[];
};
