<script setup lang="ts">
import type { WebsiteHomepageModule, WebsitePublishResponse, WebsiteSettings, WebsiteSlider } from "@clinic-saas/shared-types";
import { mockTenant } from "@clinic-saas/shared-types";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import { clinicApiContext } from "../services/clinicApiContext";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type PageState = "loading" | "ready" | "error";
type SaveState = "idle" | "saving" | "publishing" | "success" | "error";

type BrandField = {
  label: string;
  value: string;
  helper: string;
};

type WebsiteModule = {
  moduleKey: string;
  label: string;
  description: string;
  order: number;
  enabled: boolean;
};

type WebsiteSettingsActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

type PublishStep = {
  label: string;
  detail: string;
  status: string;
  tone: PillTone;
};

const pageState = ref<PageState>("loading");
const saveState = ref<SaveState>("idle");
const pageMessage = ref<string | undefined>();
const settings = ref<WebsiteSettings | null>(null);
const sliders = ref<WebsiteSlider[]>([]);
const publishResult = ref<WebsitePublishResponse | null>(null);
const websiteSettingsActionDraft = ref<WebsiteSettingsActionDraft | null>(null);

const defaultModules: WebsiteModule[] = [
  {
    moduleKey: "intro",
    label: "Giới thiệu phòng khám",
    description: "Thông tin chuyên khoa, giờ làm việc và đội ngũ chính.",
    order: 1,
    enabled: true
  },
  {
    moduleKey: "services",
    label: "Dịch vụ nổi bật",
    description: "Danh mục dịch vụ ưu tiên hiển thị trên trang chủ.",
    order: 2,
    enabled: true
  },
  {
    moduleKey: "doctors",
    label: "Bác sĩ phụ trách",
    description: "Danh sách bác sĩ và lịch làm việc công khai.",
    order: 3,
    enabled: true
  },
  {
    moduleKey: "articles",
    label: "Bài viết sức khỏe",
    description: "CMS nội dung tư vấn, tin tức và hướng dẫn sau khám.",
    order: 4,
    enabled: false
  }
];

const modules = ref<WebsiteModule[]>(defaultModules.map((module) => ({ ...module })));

const sourceLabel = computed(() =>
  clinicApiContext.mode === "mock" || settings.value?.tenantId === mockTenant.id ? "Mock fallback" : "API-backed"
);

const enabledModuleCount = computed(() => modules.value.filter((module) => module.enabled).length);

const brandFields = computed<BrandField[]>(() => [
  {
    label: "Tên hiển thị",
    value: settings.value?.seoMeta.title || mockTenant.clinicName,
    helper: "Dùng ở header, footer và metadata trang chủ."
  },
  {
    label: "Màu thương hiệu",
    value: settings.value?.brandColors.primary ?? "#0e7c86",
    helper: "Áp dụng cho CTA chính và điểm nhấn trên website."
  },
  {
    label: "Đường dây tiếp nhận",
    value: settings.value?.contactInfo.phone ?? "1900 6688",
    helper: "Hiển thị ở topbar và khối liên hệ nhanh."
  }
]);

const heroSlides = computed(() =>
  sliders.value.map((slide, index) => ({
    title: slide.title,
    subtitle: slide.subtitle ?? "Nội dung slide đang được Website CMS trả về.",
    badge: slide.isEnabled ? "Đang hiển thị" : "Bản nháp",
    tone: slide.isEnabled ? ("success" as const) : index % 2 === 0 ? ("neutral" as const) : ("warning" as const)
  }))
);

const publishSteps = computed<PublishStep[]>(() => [
  {
    label: "Domain",
    detail: settings.value?.customDomain ?? mockTenant.defaultDomainName,
    status: "Verified",
    tone: "success"
  },
  {
    label: "CMS",
    detail: settings.value?.updatedAt ? `Cập nhật ${formatTimestamp(settings.value.updatedAt)}` : "Đang chờ đồng bộ",
    status: sourceLabel.value,
    tone: sourceLabel.value === "API-backed" ? "success" : "info"
  },
  {
    label: "Publish",
    detail: publishResult.value
      ? `${publishResult.value.version} · ${formatTimestamp(publishResult.value.publishedAt)}`
      : "Chưa publish trong phiên hiện tại",
    status: publishResult.value?.status ?? "Draft",
    tone: publishResult.value ? "success" : "warning"
  }
]);

async function loadWebsiteSettings() {
  pageState.value = "loading";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.loadWebsiteSettings();
    settings.value = snapshot.settings;
    modules.value = normalizeHomepageModules(snapshot.settings.homepageModules);
    sliders.value = snapshot.sliders;
    pageState.value = "ready";
  } catch (error) {
    pageState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không tải được Website CMS settings.";
  }
}

function toggleModule(target: WebsiteModule) {
  target.enabled = !target.enabled;
  saveState.value = "idle";
  websiteSettingsActionDraft.value = {
    label: "Homepage module draft",
    title: target.label,
    detail: `${target.enabled ? "Bật" : "Tắt"} module "${target.label}" trong cấu hình draft; bấm Lưu nháp để ghi qua Website CMS settings API.`,
    backendScope: "Website CMS settings API lưu module order/visibility; preview diff và publish audit chi tiết vẫn là scope sau."
  };
  pageMessage.value =
    `${target.label}: thay đổi module đã ghi vào draft; Lưu nháp sẽ persist qua Website CMS settings API.`;
}

function buildSettingsPayload() {
  return {
    themeKey: settings.value?.themeKey ?? "clinic-growth",
    logoUrl: settings.value?.logoUrl ?? null,
    faviconUrl: settings.value?.faviconUrl ?? null,
    brandColors: settings.value?.brandColors ?? {
      primary: "#0e7c86",
      accent: "#f59e0b"
    },
    contactInfo: settings.value?.contactInfo ?? {
      phone: "1900 6688",
      email: mockTenant.contactEmail,
      address: null,
      mapUrl: null
    },
    socialLinks: settings.value?.socialLinks ?? {},
    seoMeta: settings.value?.seoMeta ?? {
      title: mockTenant.clinicName,
      description: `Website chính thức của ${mockTenant.clinicName}.`,
      keywords: [mockTenant.specialty],
      ogImageUrl: null
    },
    customDomain: settings.value?.customDomain ?? mockTenant.defaultDomainName,
    homepageModules: modules.value.map(toHomepageModulePayload),
    navigationItems: settings.value?.navigationItems ?? []
  };
}

async function saveDraft() {
  saveState.value = "saving";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(buildSettingsPayload());
    settings.value = snapshot.settings;
    modules.value = normalizeHomepageModules(snapshot.settings.homepageModules);
    sliders.value = snapshot.sliders;
    saveState.value = "success";
  } catch (error) {
    saveState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không lưu được Website CMS settings.";
  }
}

async function publishWebsite() {
  saveState.value = "publishing";
  pageMessage.value = undefined;

  try {
    publishResult.value = await websiteSettingsClient.publishWebsite();
    saveState.value = "success";
  } catch (error) {
    saveState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không publish được website.";
  }
}

function normalizeHomepageModules(source: WebsiteHomepageModule[] | undefined): WebsiteModule[] {
  const defaultsByKey = new Map(defaultModules.map((module) => [module.moduleKey, module]));
  const persistedModules = source && source.length > 0
    ? source
    : defaultModules.map(toHomepageModulePayload);

  return persistedModules
    .map((module, index) => {
      const fallback = defaultsByKey.get(module.moduleKey);
      return {
        moduleKey: module.moduleKey,
        label: module.label || fallback?.label || module.moduleKey,
        description: fallback?.description ?? "Module trang chủ được Website CMS cấu hình.",
        order: Number.isFinite(module.order) ? module.order : index + 1,
        enabled: module.isEnabled
      };
    })
    .sort((left, right) => left.order - right.order);
}

function toHomepageModulePayload(module: WebsiteModule): WebsiteHomepageModule {
  return {
    moduleKey: module.moduleKey,
    label: module.label,
    order: module.order,
    isEnabled: module.enabled
  };
}

function formatTimestamp(value: string) {
  const timestamp = new Date(value).getTime();
  if (Number.isNaN(timestamp)) {
    return "vừa cập nhật";
  }

  return new Intl.DateTimeFormat("vi-VN", {
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit"
  }).format(timestamp);
}

onMounted(loadWebsiteSettings);
</script>

<template>
  <section class="website-page">
    <StatePanel
      v-if="pageState === 'loading'"
      title="Đang tải Website CMS"
      description="Clinic Admin đang đọc settings và slider từ Website CMS client."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được Website CMS"
      :description="pageMessage ?? 'Kiểm tra tenant context hoặc API gateway rồi thử lại.'"
      tone="danger"
    >
      <template #action>
        <AppButton label="Tải lại" variant="secondary" @click="loadWebsiteSettings" />
      </template>
    </StatePanel>

    <StatePanel
      v-if="saveState === 'saving'"
      title="Đang lưu bản nháp website"
      description="Thay đổi đang được gửi tới Website CMS contract."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="saveState === 'publishing'"
      title="Đang publish website"
      description="Website CMS đang tạo phiên bản publish mới cho tenant hiện tại."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="saveState === 'success'"
      title="Website CMS đã ghi nhận"
      description="Settings hoặc publish action đã được xử lý qua client hiện tại."
      tone="success"
    />
    <StatePanel
      v-else-if="saveState === 'error'"
      title="Không xử lý được website"
      :description="pageMessage ?? 'Website CMS client trả lỗi trong lúc xử lý action.'"
      tone="danger"
    >
      <template #action>
        <AppButton label="Thử lưu lại" variant="secondary" @click="saveDraft" />
      </template>
    </StatePanel>

    <section class="settings-hero" aria-labelledby="website-settings-title">
      <div>
        <p>Website tenant</p>
        <h2 id="website-settings-title">{{ settings?.customDomain ?? mockTenant.defaultDomainName }}</h2>
        <span>{{ enabledModuleCount }}/{{ modules.length }} module trang chủ đang bật</span>
      </div>
      <div class="hero-actions">
        <StatusPill :label="sourceLabel" :tone="sourceLabel === 'API-backed' ? 'success' : 'info'" />
        <AppButton label="Lưu bản nháp" :loading="saveState === 'saving'" @click="saveDraft" />
        <AppButton
          label="Xuất bản"
          variant="secondary"
          :loading="saveState === 'publishing'"
          @click="publishWebsite"
        />
      </div>
    </section>

    <div class="settings-grid">
      <section class="settings-panel brand-panel" aria-labelledby="brand-title">
        <div class="panel-heading">
          <div>
            <p>Brand</p>
            <h2 id="brand-title">Nhận diện thương hiệu</h2>
          </div>
          <StatusPill :label="settings?.themeKey ?? 'clinic-growth'" tone="neutral" />
        </div>

        <div class="brand-list">
          <article v-for="field in brandFields" :key="field.label" class="brand-row">
            <span>{{ field.label }}</span>
            <strong>{{ field.value }}</strong>
            <p>{{ field.helper }}</p>
          </article>
        </div>
      </section>

      <section class="settings-panel publish-panel" aria-labelledby="publish-title">
        <div class="panel-heading">
          <div>
            <p>Publish</p>
            <h2 id="publish-title">Domain và xuất bản</h2>
          </div>
          <StatusPill label="Tenant scoped" tone="info" />
        </div>

        <div class="publish-list">
          <article v-for="step in publishSteps" :key="step.label" class="publish-row">
            <div>
              <strong>{{ step.label }}</strong>
              <span>{{ step.detail }}</span>
            </div>
            <StatusPill :label="step.status" :tone="step.tone" />
          </article>
        </div>
      </section>
    </div>

    <section class="settings-panel slides-panel" aria-labelledby="slides-title">
      <div class="panel-heading">
        <div>
          <p>Homepage</p>
          <h2 id="slides-title">Hero slider</h2>
        </div>
        <StatusPill :label="`${heroSlides.length} slides`" tone="success" />
      </div>

      <div class="slide-grid">
        <article v-for="slide in heroSlides" :key="slide.title" class="slide-card">
          <StatusPill :label="slide.badge" :tone="slide.tone" />
          <h3>{{ slide.title }}</h3>
          <p>{{ slide.subtitle }}</p>
        </article>
      </div>
    </section>

    <section
      v-if="websiteSettingsActionDraft"
      class="website-settings-action-card"
      aria-labelledby="website-settings-action-title"
    >
      <p>{{ websiteSettingsActionDraft.label }}</p>
      <h2 id="website-settings-action-title">{{ websiteSettingsActionDraft.title }}</h2>
      <span>{{ websiteSettingsActionDraft.detail }}</span>
      <small>{{ websiteSettingsActionDraft.backendScope }}</small>
    </section>

    <section class="settings-panel modules-panel" aria-labelledby="modules-title">
      <div class="panel-heading">
        <div>
          <p>Template</p>
          <h2 id="modules-title">Module trang chủ</h2>
        </div>
        <StatusPill :label="`${enabledModuleCount} active`" tone="success" />
      </div>

      <div class="module-list">
        <article v-for="module in modules" :key="module.moduleKey" class="module-row">
          <div>
            <strong>{{ module.label }}</strong>
            <span>{{ module.description }}</span>
          </div>
          <button
            class="module-toggle"
            type="button"
            :aria-pressed="module.enabled"
            :data-enabled="module.enabled"
            @click="toggleModule(module)"
          >
            {{ module.enabled ? "Bật" : "Tắt" }}
          </button>
        </article>
      </div>
    </section>
  </section>
</template>

<style scoped>
.website-page {
  display: grid;
  gap: 18px;
}

.settings-hero,
.settings-panel,
.website-settings-action-card {
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  background: #ffffff;
}

.settings-hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  padding: 20px;
}

.settings-hero p,
.settings-hero h2,
.settings-hero span,
.panel-heading p,
.panel-heading h2,
.brand-row span,
.brand-row strong,
.brand-row p,
.publish-row strong,
.publish-row span,
.slide-card h3,
.slide-card p,
.module-row strong,
.module-row span {
  margin: 0;
}

.settings-hero p,
.panel-heading p {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.settings-hero h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 26px;
  line-height: 32px;
  overflow-wrap: anywhere;
}

.settings-hero span {
  display: block;
  margin-top: 8px;
  color: #486581;
  font-size: 13px;
  font-weight: 700;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  align-items: center;
  gap: 10px;
}

.settings-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(320px, 0.75fr);
  gap: 14px;
}

.settings-panel {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.website-settings-action-card {
  display: grid;
  gap: 6px;
  border-style: dashed;
  padding: 14px 16px;
  background: color-mix(in srgb, #0e7c86 6%, #ffffff);
}

.website-settings-action-card p,
.website-settings-action-card h2,
.website-settings-action-card span,
.website-settings-action-card small {
  margin: 0;
}

.website-settings-action-card p {
  color: #0e7c86;
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.website-settings-action-card h2 {
  color: #102a43;
  font-size: 15px;
  line-height: 20px;
}

.website-settings-action-card span,
.website-settings-action-card small {
  color: #627d98;
  font-size: 12px;
  line-height: 18px;
}

.panel-heading {
  display: flex;
  align-items: start;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 18px;
  line-height: 24px;
}

.brand-list,
.publish-list,
.module-list {
  display: grid;
  gap: 10px;
}

.brand-row,
.publish-row,
.module-row {
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 12px;
  background: #f8fafc;
}

.brand-row {
  display: grid;
  gap: 5px;
}

.brand-row span {
  color: #627d98;
  font-size: 12px;
  font-weight: 800;
}

.brand-row strong,
.publish-row strong,
.module-row strong {
  color: #102a43;
  font-size: 14px;
  font-weight: 900;
  overflow-wrap: anywhere;
}

.brand-row p,
.publish-row span,
.module-row span,
.slide-card p {
  color: #627d98;
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.publish-row,
.module-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
}

.publish-row span,
.module-row span {
  display: block;
  margin-top: 4px;
}

.slide-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.slide-card {
  min-height: 154px;
  display: grid;
  align-content: start;
  gap: 12px;
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 14px;
  background: #f8fafc;
}

.slide-card h3 {
  color: #102a43;
  font-size: 17px;
  line-height: 22px;
}

.module-toggle {
  min-width: 64px;
  min-height: 36px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #486581;
  font-size: 12px;
  font-weight: 900;
}

.module-toggle[data-enabled="true"] {
  border-color: #047857;
  background: #ecfdf5;
  color: #047857;
}

@media (max-width: 1080px) {
  .settings-grid,
  .slide-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 720px) {
  .settings-hero {
    grid-template-columns: 1fr;
  }

  .hero-actions,
  .hero-actions :deep(.app-button) {
    width: 100%;
  }

  .publish-row,
  .module-row {
    grid-template-columns: 1fr;
    justify-items: start;
  }
}
</style>
