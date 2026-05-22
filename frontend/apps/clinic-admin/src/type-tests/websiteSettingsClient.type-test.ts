import type {
  WebsiteCmsClient,
  WebsiteLogoAssetResponse,
  WebsitePage,
  WebsitePageMutationRequest,
  WebsitePublishHistory,
  WebsitePublishResponse,
  WebsiteSettings,
  WebsiteSlider,
  WebsiteSliderMutationRequest
} from "@clinic-saas/api-client";
import { createWebsiteCmsClient } from "@clinic-saas/api-client";
import {
  confirmBrandPublish,
  type BrandPublishConfirmation
} from "../components/brandLogoPublishModel";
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
  const pages: WebsitePage[] = await apiClient.listPages();
  const homePage: WebsitePage = await apiClient.getPage("home");
  const pagePayload: WebsitePageMutationRequest = {
    sections: [
      {
        sectionKey: "hero",
        componentType: "HeroPrimary",
        content: {
          title: "Phong kham demo",
          subtitle: "Dat lich nhanh trong ngay"
        }
      }
    ],
    publishStatus: "draft"
  };
  const savedPage: WebsitePage = await apiClient.upsertPage("home", pagePayload);
  const sliderPayload: WebsiteSliderMutationRequest = {
    title: "Dat lich trong ngay",
    subtitle: "Uu tien slot trong ngay cho khach hang moi.",
    imageUrl: "/assets/tenants/demo/sliders/same-day.webp",
    ctaText: "Dat lich ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  };
  const createdSlider: WebsiteSlider = await apiClient.createSlider(sliderPayload);
  const updatedSlider: WebsiteSlider = await apiClient.updateSlider(createdSlider.id, {
    ...sliderPayload,
    title: "Dat lich uu tien"
  });
  const disabledSlider: WebsiteSlider = await apiClient.deleteSlider(updatedSlider.id);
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
  const publishHistory: WebsitePublishHistory = await apiClient.getPublishHistory();

  settings.tenantId satisfies string;
  sliders[0]?.isEnabled satisfies boolean | undefined;
  pages[0]?.pageKey satisfies string | undefined;
  homePage.sections[0]?.componentType satisfies string | undefined;
  savedPage.publishStatus satisfies string;
  disabledSlider.isEnabled satisfies boolean;
  logo.storedFileName satisfies string;
  logo.sha256 satisfies string;
  saved.updatedAt satisfies string;
  publish.status satisfies string;
  publishHistory.items[0]?.version satisfies string | undefined;
}

async function assertClinicAppClient() {
  const client = createClinicWebsiteSettingsClient({
    baseUrl: "http://127.0.0.1:5005",
    tenantId,
    mode: "mock",
    fallbackToMock: true
  });

  const snapshot = await client.loadWebsiteSettings();
  const pages = await client.listPages();
  const homePage = await client.getPage("home");
  const savedPage = await client.upsertPage("home", {
    sections: [
      {
        sectionKey: "hero",
        componentType: "HeroPrimary",
        content: {
          title: "Phong kham demo"
        }
      }
    ],
    publishStatus: "draft"
  });
  const createdSlider = await client.createSlider({
    title: "Dat lich trong ngay",
    subtitle: null,
    imageUrl: "/assets/tenants/demo/sliders/same-day.webp",
    ctaText: "Dat lich",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  });
  const updatedSlider = await client.updateSlider(createdSlider.id, {
    title: "Dat lich uu tien",
    subtitle: createdSlider.subtitle,
    imageUrl: createdSlider.imageUrl,
    ctaText: createdSlider.ctaText,
    ctaUrl: createdSlider.ctaUrl,
    order: createdSlider.order,
    isEnabled: createdSlider.isEnabled
  });
  const disabledSlider = await client.deleteSlider(updatedSlider.id);
  const uploaded = await client.uploadLogo(
    new File([new Uint8Array([137, 80, 78, 71])], "logo.png", { type: "image/png" })
  );
  const publishHistory = await client.getPublishHistory();
  const publishConfirmation: BrandPublishConfirmation = await confirmBrandPublish(client);
  snapshot.settings.themeKey satisfies string;
  snapshot.sliders[0]?.title satisfies string | undefined;
  pages[0]?.pageKey satisfies string | undefined;
  homePage.pageKey satisfies string;
  savedPage.sections[0]?.sectionKey satisfies string | undefined;
  disabledSlider.id satisfies string;
  uploaded.logoUrl satisfies string;
  publishConfirmation.response.version satisfies string;
  publishConfirmation.statusMessage satisfies string;
  publishHistory.items[0]?.publishedAt satisfies string | undefined;
  publishHistory.source satisfies "api" | "mock";
}

void assertWebsiteCmsContract;
void assertClinicAppClient;
