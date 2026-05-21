import type {
  WebsiteCmsClient,
  WebsiteLogoAssetResponse,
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
  const logo: WebsiteLogoAssetResponse = await apiClient.uploadLogo(
    new File([new Uint8Array([137, 80, 78, 71])], "logo.png", { type: "image/png" })
  );
  const saved: WebsiteSettings = await apiClient.updateSettings({
    themeKey: settings.themeKey,
    logoUrl: logo.logoUrl,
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
  logo.storedFileName satisfies string;
  logo.sha256 satisfies string;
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
  const uploaded = await client.uploadLogo(
    new File([new Uint8Array([137, 80, 78, 71])], "logo.png", { type: "image/png" })
  );
  snapshot.settings.themeKey satisfies string;
  snapshot.sliders[0]?.title satisfies string | undefined;
  uploaded.logoUrl satisfies string;
}

void assertWebsiteCmsContract;
void assertClinicAppClient;
