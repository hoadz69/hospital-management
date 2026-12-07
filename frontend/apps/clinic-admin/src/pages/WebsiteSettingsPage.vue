<script setup lang="ts">
import type { WebsiteHomepageModule, WebsitePublishResponse, WebsiteSettings, WebsiteSlider } from "@clinic-saas/shared-types";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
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

const defaultModules: WebsiteModule[] = [
  {
    moduleKey: "intro",
    label: "Giới thiệu phòng khám",
    description: "Thông tin chuyên khoa, giờ làm việc và đội ngũ nòng cốt.",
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
    description: "Danh sách bác sĩ chuyên khoa và lịch khám công khai.",
    order: 3,
    enabled: true
  },
  {
    moduleKey: "articles",
    label: "Bài viết sức khỏe",
    description: "Nội dung tư vấn, tin tức y khoa và hướng dẫn chăm sóc sau khám.",
    order: 4,
    enabled: false
  }
];

const modules = ref<WebsiteModule[]>(defaultModules.map((module) => ({ ...module })));

const enabledModuleCount = computed(() => modules.value.filter((module) => module.enabled).length);

const brandFields = computed<BrandField[]>(() => [
  {
    label: "Tên hiển thị",
    value: settings.value?.seoMeta.title || "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
    helper: "Hiển thị tại thanh tiêu đề, chân trang và thông tin SEO trang chủ."
  },
  {
    label: "Màu thương hiệu",
    value: settings.value?.brandColors.primary ?? "#0D9488",
    helper: "Áp dụng cho nút đặt lịch chính và các điểm nhấn trên Website."
  },
  {
    label: "Tổng đài tiếp nhận",
    value: settings.value?.contactInfo.phone ?? "1900 8668",
    helper: "Hiển thị trên thanh liên hệ nhanh và chân trang."
  }
]);

const heroSlides = computed(() =>
  sliders.value.map((slide, index) => ({
    title: slide.title,
    subtitle: slide.subtitle ?? "Thông điệp giới thiệu phòng khám trên trang chủ.",
    badge: slide.isEnabled ? "Đang hiển thị" : "Đang ẩn",
    tone: slide.isEnabled ? ("success" as const) : index % 2 === 0 ? ("neutral" as const) : ("warning" as const)
  }))
);

const publishSteps = computed<PublishStep[]>(() => [
  {
    label: "Tên miền",
    detail: settings.value?.customDomain ?? "thucphamthuytrang.site",
    status: "Đã xác minh",
    tone: "success"
  },
  {
    label: "Đồng bộ nội dung",
    detail: settings.value?.updatedAt ? `Cập nhật lúc ${formatTimestamp(settings.value.updatedAt)}` : "Sẵn sàng đồng bộ",
    status: "Đang hoạt động",
    tone: "success"
  },
  {
    label: "Xuất bản",
    detail: publishResult.value
      ? `${publishResult.value.version} · ${formatTimestamp(publishResult.value.publishedAt)}`
      : "Chưa xuất bản thay đổi trong phiên này",
    status: publishResult.value ? "Đã xuất bản" : "Bản nháp",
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
    pageMessage.value = error instanceof Error ? error.message : "Không thể tải cài đặt Website phòng khám.";
  }
}

function toggleModule(target: WebsiteModule) {
  target.enabled = !target.enabled;
  saveState.value = "idle";
  pageMessage.value = `Đã ${target.enabled ? "bật" : "tắt"} khối "${target.label}". Nhấn Lưu bản nháp để áp dụng.`;
}

function buildSettingsPayload() {
  return {
    themeKey: settings.value?.themeKey ?? "clinic-growth",
    logoUrl: settings.value?.logoUrl ?? null,
    faviconUrl: settings.value?.faviconUrl ?? null,
    brandColors: settings.value?.brandColors ?? {
      primary: "#0D9488",
      accent: "#14B8A6"
    },
    contactInfo: settings.value?.contactInfo ?? {
      phone: "1900 8668",
      email: "lienhe@thucphamthuytrang.site",
      address: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
      mapUrl: null
    },
    socialLinks: settings.value?.socialLinks ?? {},
    seoMeta: settings.value?.seoMeta ?? {
      title: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
      description: "Website chính thức của Phòng Khám Chuyên Khoa Mắt Ánh Sáng.",
      keywords: ["nhãn khoa", "khám mắt", "ortho-k", "phẫu thuật phaco"],
      ogImageUrl: null
    },
    customDomain: settings.value?.customDomain ?? "thucphamthuytrang.site",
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
    pageMessage.value = error instanceof Error ? error.message : "Không thể lưu bản nháp cài đặt Website.";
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
    pageMessage.value = error instanceof Error ? error.message : "Không thể xuất bản Website phòng khám.";
  }
}

function normalizeHomepageModules(source: WebsiteHomepageModule[] | undefined): WebsiteModule[] {
  const defaultsByKey = new Map(defaultModules.map((module) => [module.moduleKey, module]));
  const persistedModules = source && source.length > 0 ? source : defaultModules.map(toHomepageModulePayload);

  return persistedModules
    .map((module, index) => {
      const fallback = defaultsByKey.get(module.moduleKey);
      return {
        moduleKey: module.moduleKey,
        label: module.label || fallback?.label || module.moduleKey,
        description: fallback?.description ?? "Khối nội dung hiển thị trên trang chủ phòng khám.",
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
      title="Đang tải cài đặt Website"
      description="Hệ thống đang đọc cấu hình thương hiệu, biểu ngữ và các khối trang chủ."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được cài đặt Website"
      :description="pageMessage ?? 'Vui lòng kiểm tra kết nối và thử lại.'"
      tone="danger"
    >
      <template #action>
        <AppButton label="Tải lại" variant="secondary" @click="loadWebsiteSettings" />
      </template>
    </StatePanel>

    <template v-else>
      <StatePanel
        v-if="saveState === 'saving'"
        title="Đang lưu bản nháp Website"
        description="Hệ thống đang ghi nhận cấu hình trang chủ mới."
        tone="loading"
        busy
      />
      <StatePanel
        v-else-if="saveState === 'publishing'"
        title="Đang xuất bản Website"
        description="Hệ thống đang tạo phiên bản xuất bản mới cho Website phòng khám."
        tone="loading"
        busy
      />
      <StatePanel
        v-else-if="saveState === 'success'"
        title="Đã cập nhật cài đặt Website"
        description="Thay đổi của phòng khám đã được lưu thành công."
        tone="success"
      />
      <StatePanel
        v-else-if="saveState === 'error'"
        title="Không thể xử lý yêu cầu"
        :description="pageMessage ?? 'Đã xảy ra lỗi khi lưu hoặc xuất bản Website.'"
        tone="danger"
      >
        <template #action>
          <AppButton label="Thử lưu lại" variant="secondary" @click="saveDraft" />
        </template>
      </StatePanel>

      <section class="settings-hero" aria-labelledby="website-settings-title">
        <div>
          <p>Website phòng khám</p>
          <h2 id="website-settings-title">{{ settings?.customDomain ?? "thucphamthuytrang.site" }}</h2>
          <span>{{ enabledModuleCount }}/{{ modules.length }} khối nội dung trang chủ đang hiển thị</span>
        </div>
        <div class="hero-actions">
          <AppButton label="Lưu bản nháp" :loading="saveState === 'saving'" @click="saveDraft" />
          <AppButton
            label="Xuất bản Website"
            variant="secondary"
            :loading="saveState === 'publishing'"
            @click="publishWebsite"
          />
        </div>
      </section>

      <p v-if="pageMessage && saveState === 'idle'" class="inline-notice" role="status">{{ pageMessage }}</p>

      <div class="settings-grid">
        <section class="settings-panel brand-panel" aria-labelledby="brand-title">
          <div class="panel-heading">
            <div>
              <p>Thương hiệu</p>
              <h2 id="brand-title">Nhận diện thương hiệu</h2>
            </div>
            <StatusPill label="Đang áp dụng" tone="success" />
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
              <p>Xuất bản</p>
              <h2 id="publish-title">Tên miền và trạng thái xuất bản</h2>
            </div>
            <StatusPill label="Theo phòng khám" tone="info" />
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
            <p>Trang chủ</p>
            <h2 id="slides-title">Biểu ngữ trình chiếu (Slider)</h2>
          </div>
          <StatusPill :label="`${heroSlides.length} biểu ngữ`" tone="success" />
        </div>

        <div class="slide-grid">
          <article v-for="slide in heroSlides" :key="slide.title" class="slide-card">
            <StatusPill :label="slide.badge" :tone="slide.tone" />
            <h3>{{ slide.title }}</h3>
            <p>{{ slide.subtitle }}</p>
          </article>
        </div>
      </section>

      <section class="settings-panel modules-panel" aria-labelledby="modules-title">
        <div class="panel-heading">
          <div>
            <p>Bố cục trang chủ</p>
            <h2 id="modules-title">Các khối nội dung trang chủ</h2>
          </div>
          <StatusPill :label="`${enabledModuleCount} đang bật`" tone="success" />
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
              {{ module.enabled ? "Đang bật" : "Đang tắt" }}
            </button>
          </article>
        </div>
      </section>
    </template>
  </section>
</template>

<style scoped>
.website-page {
  min-width: 0;
  display: grid;
  gap: 18px;
}

.settings-hero,
.settings-panel {
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.settings-hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  padding: 22px 24px;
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
  color: var(--color-brand-primary, #0d9488);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.settings-hero h2 {
  margin-top: 4px;
  color: #0f172a;
  font-size: 24px;
  font-weight: 800;
  line-height: 30px;
  overflow-wrap: anywhere;
}

.settings-hero span {
  display: block;
  margin-top: 6px;
  color: #475569;
  font-size: 13px;
  font-weight: 600;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  align-items: center;
  gap: 10px;
}

.inline-notice {
  margin: 0;
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.settings-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(320px, 0.85fr);
  gap: 16px;
}

.settings-panel {
  display: grid;
  gap: 14px;
  padding: 20px 22px;
}

.panel-heading {
  display: flex;
  align-items: start;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading h2 {
  margin-top: 4px;
  color: #0f172a;
  font-size: 17px;
  font-weight: 800;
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
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 12px 14px;
  background: #f8fafc;
}

.brand-row {
  display: grid;
  gap: 4px;
}

.brand-row span {
  color: #64748b;
  font-size: 12px;
  font-weight: 700;
}

.brand-row strong,
.publish-row strong,
.module-row strong {
  color: #0f172a;
  font-size: 14px;
  font-weight: 800;
  overflow-wrap: anywhere;
}

.brand-row p,
.publish-row span,
.module-row span,
.slide-card p {
  color: #64748b;
  font-size: 12px;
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
  min-height: 144px;
  display: grid;
  align-content: start;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 14px;
  background: #f8fafc;
}

.slide-card h3 {
  color: #0f172a;
  font-size: 15px;
  font-weight: 800;
  line-height: 22px;
}

.module-toggle {
  min-width: 84px;
  min-height: 36px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #475569;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.module-toggle[data-enabled="true"] {
  border-color: var(--color-brand-primary, #0d9488);
  background: #f0fdfa;
  color: #0f766e;
}

@media (max-width: 1080px) {
  .settings-grid,
  .slide-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 720px) {
  .settings-hero {
    grid-template-columns: minmax(0, 1fr);
  }

  .hero-actions,
  .hero-actions :deep(.app-button) {
    width: 100%;
  }

  .publish-row,
  .module-row {
    grid-template-columns: minmax(0, 1fr);
    justify-items: start;
  }
}
</style>
