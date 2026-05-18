import type {
  WebsiteCmsClient,
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSlider
} from "@clinic-saas/api-client";
import { createWebsiteCmsClient } from "@clinic-saas/api-client";
import { createClinicWebsiteSettingsClient } from "../services/websiteSettingsClient";

const tenantId = "11111111-1111-1111-1111-111111111111";

const apiClient: WebsiteCmsClient = createWebsiteCmsClient({
  baseUrl: "http://127.0.0.1:5005",
  tenantId,
  mode: "real"
});

async function assertWebsiteCmsContract() {
  const settings: WebsiteSettings = await apiClient.getSettings();
  const sliders: WebsiteSlider[] = await apiClient.listSliders();
  const saved: WebsiteSettings = await apiClient.updateSettings({
    themeKey: settings.themeKey,
    logoUrl: settings.logoUrl,
    faviconUrl: settings.faviconUrl,
    brandColors: settings.brandColors,
    contactInfo: settings.contactInfo,
    socialLinks: settings.socialLinks,
    seoMeta: settings.seoMeta,
    customDomain: settings.customDomain
  });
  const publish: WebsitePublishResponse = await apiClient.publishWebsite();

  settings.tenantId satisfies string;
  sliders[0]?.isEnabled satisfies boolean | undefined;
  saved.updatedAt satisfies string;
  publish.status satisfies string;
}

async function assertClinicAppClient() {
  const client = createClinicWebsiteSettingsClient({
    baseUrl: "http://127.0.0.1:5005",
    tenantId,
    mode: "mock",
    fallbackToMock: true
  });

  const snapshot = await client.loadWebsiteSettings();
  snapshot.settings.themeKey satisfies string;
  snapshot.sliders[0]?.title satisfies string | undefined;
}

void assertWebsiteCmsContract;
void assertClinicAppClient;
