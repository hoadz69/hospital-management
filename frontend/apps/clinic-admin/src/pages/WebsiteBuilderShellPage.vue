<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import {
  mockTenant,
  type WebsiteHomepageModule,
  type WebsitePage,
  type WebsitePageSection,
  type WebsiteSettings
} from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import {
  builderBreakpoints,
  builderInspectorTabs,
  builderSections,
  builderZoomLevels,
  createBuilderShellLayoutState,
  getBuilderPreviewServices,
  getMovedBuilderSectionIds,
  toggleBuilderShellPanel,
  type BuilderBreakpointId,
  type BuilderInspectorTabId,
  type BuilderSection,
  type BuilderSectionId
} from "../components/websiteBuilderShellModel";
import { clinicApiContext } from "../services/clinicApiContext";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type EditableModule = {
  id: string;
  icon: string;
  label: string;
  isVisible: boolean;
  componentType: string;
  content: Record<string, string>;
};

const SECTION_ICON_MAP: Record<string, string> = {
  hero: "🎯",
  intro: "🏥",
  slider: "🖼",
  specialties: "🩺",
  services: "📋",
  doctors: "👨‍⚕️",
  articles: "📰",
  testimonials: "💬",
  faq: "❓",
  footer: "📍"
};

const DEFAULT_SECTION_CONTENT: Record<string, Record<string, string>> = {
  hero: {
    title: "Phòng khám răng hàm mặt hiện đại tại Hà Đông",
    subtitle: "8 bác sĩ chuyên khoa · Đã phục vụ 2.400+ khách hàng",
    ctaLabel: "Đặt lịch ngay",
    ctaUrl: "/booking",
    badgeText: "Hôm nay 14:30",
    imageAlt: "Bác sĩ và bệnh nhân tại phòng khám",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px top · 48px sides",
    layoutColumns: "2 columns",
    stackOnMobile: "On",
    anchorUrl: "#hero",
    analyticsEvent: "hero_cta_click",
    searchIndexing: "Visible"
  },
  intro: {
    title: "Chăm sóc sức khỏe chủ động, chuẩn y khoa",
    subtitle: "Đặt lịch nhanh, bác sĩ chuyên khoa tận tâm và hồ sơ sau khám minh bạch.",
    ctaLabel: "Đặt lịch ngay",
    ctaUrl: "/booking",
    badgeText: "Sớm nhất hôm nay 14:30",
    imageAlt: "Bác sĩ tư vấn cho bệnh nhân tại phòng khám",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px top · 48px sides",
    layoutColumns: "2 columns",
    stackOnMobile: "On",
    anchorUrl: "#intro",
    analyticsEvent: "intro_cta_click",
    searchIndexing: "Visible"
  },
  services: {
    title: "Dịch vụ nha khoa & chuyên khoa nổi bật",
    subtitle: "Quy trình chuẩn y khoa, minh bạch chi phí trước khi thực hiện.",
    ctaLabel: "Xem tất cả dịch vụ",
    ctaUrl: "/services",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px top · 48px sides",
    layoutColumns: "3 cards on desktop",
    stackOnMobile: "On",
    anchorUrl: "#services",
    analyticsEvent: "services_view",
    searchIndexing: "Visible"
  },
  doctors: {
    title: "Đội ngũ bác sĩ phụ trách",
    subtitle: "Bác sĩ chuyên khoa giàu kinh nghiệm, lịch khám cập nhật theo thời gian thực.",
    ctaLabel: "Xem tất cả bác sĩ",
    ctaUrl: "/doctors",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px top · 48px sides",
    layoutColumns: "4 cards on desktop",
    stackOnMobile: "On",
    anchorUrl: "#doctors",
    analyticsEvent: "doctors_view",
    searchIndexing: "Visible"
  },
  articles: {
    title: "Bài viết & kiến thức sức khỏe",
    subtitle: "Cập nhật hướng dẫn chăm sóc sức khỏe và phòng ngừa bệnh lý từ bác sĩ.",
    ctaLabel: "Đọc thêm bài viết",
    ctaUrl: "/blog",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px top · 48px sides",
    layoutColumns: "3 cards on desktop",
    stackOnMobile: "On",
    anchorUrl: "#articles",
    analyticsEvent: "articles_view",
    searchIndexing: "Visible"
  }
};

const loading = ref(true);
const saving = ref(false);
const publishing = ref(false);
const conflictMessage = ref("");
const builderActionStatus = ref("");
const builderError = ref("");

const activeBreakpoint = ref<BuilderBreakpointId>("desktop");
const activeTab = ref<BuilderInspectorTabId>("content");
const selectedSectionId = ref<string>("hero");
const activeZoom = ref<(typeof builderZoomLevels)[number]>("75%");
const openSectionMenuId = ref<string | null>(null);
const draggingSectionId = ref<string | null>(null);
const layoutState = ref(createBuilderShellLayoutState());

const loadedSettings = ref<WebsiteSettings | null>(null);
const loadedHomePage = ref<WebsitePage | null>(null);
const modules = ref<EditableModule[]>([]);
const brandDraft = ref({
  clinicTitle: mockTenant.clinicName,
  seoDescription: "",
  primaryColor: "#0e7c86",
  secondaryColor: "#14b8a6",
  logoUrl: ""
});
const publishVersionLabel = ref("Bản nháp");

const previewCanvasConfig: Record<BuilderBreakpointId, { label: string; width: number; minHeight: number }> = {
  mobile: { label: "390 width", width: 390, minHeight: 760 },
  tablet: { label: "768 width", width: 768, minHeight: 980 },
  desktop: { label: "840 canvas", width: 840, minHeight: 1180 }
};

const dataSource = computed<"api" | "mock">(() =>
  clinicApiContext.mode !== "mock" &&
  loadedSettings.value !== null &&
  loadedSettings.value.tenantId !== "" &&
  loadedSettings.value.tenantId !== mockTenant.id
    ? "api"
    : "mock"
);
const sourceLabel = computed(() =>
  dataSource.value === "api" ? "Nguồn: MongoDB CMS" : "Dữ liệu mẫu offline"
);
const sourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

const zoomScale = computed(() => {
  if (activeZoom.value === "Fit") {
    return 1;
  }
  return Number.parseInt(activeZoom.value, 10) / 100;
});

const selectedModule = computed<EditableModule>(
  () => modules.value.find((item) => item.id === selectedSectionId.value) ?? modules.value[0] ?? {
    id: "hero",
    icon: "🎯",
    label: "Hero",
    isVisible: true,
    componentType: "HeroPrimary",
    content: { ...DEFAULT_SECTION_CONTENT.hero }
  }
);

const previewServices = computed(() => getBuilderPreviewServices());
const activePreviewCanvas = computed(() => previewCanvasConfig[activeBreakpoint.value]);
const previewViewportStyle = computed(() => ({
  width: activeZoom.value === "Fit" ? "min(100%, 840px)" : `${activePreviewCanvas.value.width * zoomScale.value}px`,
  minHeight:
    activeZoom.value === "Fit"
      ? `${activePreviewCanvas.value.minHeight}px`
      : `${activePreviewCanvas.value.minHeight * zoomScale.value}px`
}));
const previewPageStyle = computed(() => ({
  width: `${activePreviewCanvas.value.width}px`,
  minHeight: `${activePreviewCanvas.value.minHeight}px`,
  transform: `scale(${zoomScale.value})`,
  "--builder-preview-primary": brandDraft.value.primaryColor || "var(--color-brand-primary)",
  "--builder-preview-accent": brandDraft.value.secondaryColor || "var(--color-brand-accent)"
}));

const isSectionRailCollapsed = computed(() => layoutState.value.isSectionRailCollapsed);
const isPropertyPanelCollapsed = computed(() => layoutState.value.isPropertyPanelCollapsed);

function defaultContentFor(moduleKey: string, label: string): Record<string, string> {
  const preset = DEFAULT_SECTION_CONTENT[moduleKey];
  if (preset) {
    return { ...preset };
  }
  return {
    title: label,
    subtitle: `Nội dung tùy chỉnh cho khối ${label}.`,
    ctaLabel: "Tìm hiểu thêm",
    ctaUrl: "/booking",
    layoutMaxWidth: "1180px",
    layoutPadding: "48px top · 48px sides",
    layoutColumns: "3 cards on desktop",
    stackOnMobile: "On",
    anchorUrl: `#${moduleKey}`,
    analyticsEvent: `${moduleKey}_view`,
    searchIndexing: "Visible"
  };
}

function hydrateBuilderState(settings: WebsiteSettings, homePage: WebsitePage) {
  loadedSettings.value = settings;
  loadedHomePage.value = homePage;

  brandDraft.value = {
    clinicTitle: settings.seoMeta.title || mockTenant.clinicName,
    seoDescription: settings.seoMeta.description || "",
    primaryColor: settings.brandColors.primary?.startsWith("#") ? settings.brandColors.primary : "#0e7c86",
    secondaryColor:
      settings.brandColors.secondary?.startsWith("#")
        ? settings.brandColors.secondary
        : settings.brandColors.accent?.startsWith("#")
          ? settings.brandColors.accent
          : "#14b8a6",
    logoUrl: settings.logoUrl ?? ""
  };

  publishVersionLabel.value =
    homePage.publishStatus === "published" ? "Đã xuất bản" : "Bản nháp";

  const sectionByKey = new Map<string, WebsitePageSection>();
  for (const sec of homePage.sections) {
    sectionByKey.set(sec.sectionKey, sec);
  }

  const baseModules: WebsiteHomepageModule[] =
    settings.homepageModules.length > 0
      ? [...settings.homepageModules].sort((a, b) => a.order - b.order)
      : builderSections.map((sec, idx) => ({
          moduleKey: sec.id,
          label: sec.label,
          order: idx + 1,
          isEnabled: sec.isVisible
        }));

  // Đảm bảo section trong homePage cũng hiện diện để người dùng sửa được nội dung hero/intro
  const mergedKeys = new Set(baseModules.map((m) => m.moduleKey));
  const extraPageModules: WebsiteHomepageModule[] = homePage.sections
    .filter((sec) => !mergedKeys.has(sec.sectionKey))
    .map((sec, idx) => ({
      moduleKey: sec.sectionKey,
      label: sec.sectionKey === "hero" ? "Hero Banner" : sec.sectionKey,
      order: idx === 0 && sec.sectionKey === "hero" ? 0 : baseModules.length + idx + 1,
      isEnabled: true
    }));

  const combined = [...extraPageModules, ...baseModules].sort((a, b) => a.order - b.order);

  modules.value = combined.map((mod) => {
    const existingSection = sectionByKey.get(mod.moduleKey);
    const defaults = defaultContentFor(mod.moduleKey, mod.label);
    return {
      id: mod.moduleKey,
      icon: SECTION_ICON_MAP[mod.moduleKey] ?? "🧩",
      label: mod.label,
      isVisible: mod.isEnabled,
      componentType:
        existingSection?.componentType ??
        (mod.moduleKey === "hero" || mod.moduleKey === "intro" ? "HeroPrimary" : "ContentSection"),
      content: {
        ...defaults,
        ...(existingSection?.content ?? {})
      }
    };
  });

  if (modules.value.length > 0 && !modules.value.some((m) => m.id === selectedSectionId.value)) {
    selectedSectionId.value = modules.value[0].id;
  }
}

async function loadBuilder() {
  loading.value = true;
  builderError.value = "";
  try {
    const [snapshot, homePage] = await Promise.all([
      websiteSettingsClient.loadWebsiteSettings(),
      websiteSettingsClient.getPage("home")
    ]);
    hydrateBuilderState(snapshot.settings, homePage);
  } catch (error) {
    builderError.value = error instanceof Error ? error.message : "Không tải được Website Builder từ CMS.";
  } finally {
    loading.value = false;
  }
}

onMounted(() => {
  void loadBuilder();
});

function selectSection(sectionId: string) {
  selectedSectionId.value = sectionId;
  activeTab.value = "content";
}

function moveSection(sectionId: string, direction: "up" | "down") {
  const ids = modules.value.map((m) => m.id) as BuilderSectionId[];
  const nextIds = getMovedBuilderSectionIds(ids, sectionId as BuilderSectionId, direction);
  modules.value = nextIds
    .map((id) => modules.value.find((m) => m.id === id))
    .filter((item): item is EditableModule => Boolean(item));
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = null;
  builderActionStatus.value = `Đã di chuyển khối ${sectionId} (${direction}). Bấm 'Lưu nháp' hoặc 'Publish' để đồng bộ MongoDB.`;
}

function handleDragStart(sectionId: string) {
  draggingSectionId.value = sectionId;
}

function handleDrop(targetSectionId: string) {
  const sourceId = draggingSectionId.value;
  draggingSectionId.value = null;
  if (!sourceId || sourceId === targetSectionId) {
    return;
  }

  const list = [...modules.value];
  const fromIndex = list.findIndex((m) => m.id === sourceId);
  const toIndex = list.findIndex((m) => m.id === targetSectionId);
  if (fromIndex < 0 || toIndex < 0) {
    return;
  }

  const [moved] = list.splice(fromIndex, 1);
  list.splice(toIndex, 0, moved);
  modules.value = list;
  builderActionStatus.value = `Đã sắp xếp lại vị trí khối '${moved.label}'. Bấm 'Lưu nháp' hoặc 'Publish' để lưu.`;
}

function toggleSectionVisibility(sectionId: string) {
  const target = modules.value.find((m) => m.id === sectionId);
  if (!target) {
    return;
  }
  target.isVisible = !target.isVisible;
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = null;
  builderActionStatus.value = `Khối '${target.label}' đã ${target.isVisible ? "bật hiển thị" : "ẩn"} trong draft.`;
}

function addCustomSection() {
  const index = modules.value.length + 1;
  const newKey = `section-${index}`;
  const label = `Khối nội dung ${index}`;
  modules.value.push({
    id: newKey,
    icon: "🧩",
    label,
    isVisible: true,
    componentType: "TextBlock",
    content: defaultContentFor(newKey, label)
  });
  selectedSectionId.value = newKey;
  activeTab.value = "content";
  builderActionStatus.value = `Đã thêm '${label}'. Chỉnh nội dung ở Inspector và bấm Lưu/Publish.`;
}

function toggleSectionMenu(sectionId: string) {
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = openSectionMenuId.value === sectionId ? null : sectionId;
}

function toggleSectionFieldFlag(key: "stackOnMobile" | "searchIndexing") {
  const mod = selectedModule.value;
  if (key === "stackOnMobile") {
    mod.content.stackOnMobile = mod.content.stackOnMobile === "Off" ? "On" : "Off";
  } else {
    mod.content.searchIndexing = mod.content.searchIndexing === "Hidden" ? "Visible" : "Hidden";
  }
}

function toggleSectionRail() {
  layoutState.value = toggleBuilderShellPanel(layoutState.value, "sections");
}

function togglePropertyPanel() {
  layoutState.value = toggleBuilderShellPanel(layoutState.value, "properties");
}

function buildHomepageModulesPayload(): WebsiteHomepageModule[] {
  return modules.value.map((mod, index) => ({
    moduleKey: mod.id,
    label: mod.label,
    order: index + 1,
    isEnabled: mod.isVisible
  }));
}

function buildHomeSectionsPayload(): WebsitePageSection[] {
  return modules.value.map((mod) => ({
    sectionKey: mod.id,
    componentType: mod.componentType,
    content: Object.fromEntries(
      Object.entries(mod.content).map(([key, value]) => [key, String(value ?? "")])
    )
  }));
}

async function persistDraft(publishStatus: "draft" | "published") {
  const base = loadedSettings.value;
  const settingsResult = await websiteSettingsClient.saveWebsiteSettings({
    themeKey: base?.themeKey || "dental",
    logoUrl: brandDraft.value.logoUrl.trim() || base?.logoUrl || null,
    faviconUrl: base?.faviconUrl ?? null,
    brandColors: {
      ...(base?.brandColors ?? {}),
      primary: brandDraft.value.primaryColor.trim() || "#0e7c86",
      secondary: brandDraft.value.secondaryColor.trim() || "#14b8a6",
      accent: brandDraft.value.secondaryColor.trim() || "#14b8a6"
    },
    contactInfo: base?.contactInfo ?? { phone: null, email: null, address: null, mapUrl: null },
    socialLinks: base?.socialLinks ?? {},
    seoMeta: {
      title: brandDraft.value.clinicTitle.trim() || mockTenant.clinicName,
      description: brandDraft.value.seoDescription.trim() || base?.seoMeta.description || "",
      keywords: base?.seoMeta.keywords ?? ["clinic", "booking"],
      ogImageUrl: base?.seoMeta.ogImageUrl ?? null
    },
    customDomain: base?.customDomain ?? null,
    homepageModules: buildHomepageModulesPayload(),
    navigationItems: base?.navigationItems ?? []
  });

  const savedPage = await websiteSettingsClient.upsertPage("home", {
    sections: buildHomeSectionsPayload(),
    publishStatus
  });

  loadedSettings.value = settingsResult.settings;
  loadedHomePage.value = savedPage;
  publishVersionLabel.value = publishStatus === "published" ? "Đã xuất bản" : "Bản nháp";
}

async function handleSaveDraft() {
  builderError.value = "";
  conflictMessage.value = "";
  saving.value = true;
  try {
    const currentStatus = loadedHomePage.value?.publishStatus === "published" ? "published" : "draft";
    await persistDraft(currentStatus);
    builderActionStatus.value = `Đã lưu thay đổi vào MongoDB (${new Date().toLocaleTimeString("vi-VN")}).`;
  } catch (error) {
    const msg = error instanceof Error ? error.message : "Không lưu được Website Builder.";
    if (msg.includes("409")) {
      conflictMessage.value = msg;
    } else {
      builderError.value = msg;
    }
  } finally {
    saving.value = false;
  }
}

async function handlePublish() {
  builderError.value = "";
  conflictMessage.value = "";
  publishing.value = true;
  try {
    await persistDraft("published");
    const published = await websiteSettingsClient.publishWebsite();
    publishVersionLabel.value = `Live · ${published.version}`;
    builderActionStatus.value = `Đã xuất bản phiên bản ${published.version} lên Website công khai lúc ${new Date(published.publishedAt || Date.now()).toLocaleTimeString("vi-VN")}.`;
  } catch (error) {
    builderError.value = error instanceof Error ? error.message : "Không xuất bản được website.";
  } finally {
    publishing.value = false;
  }
}

async function handlePreview() {
  builderError.value = "";
  try {
    await persistDraft(loadedHomePage.value?.publishStatus === "published" ? "published" : "draft");
  } catch {
    // Vẫn mở tab Preview ngay cả khi server offline để kiểm tra local
  }
  const previewUrl = import.meta.env.VITE_PUBLIC_WEB_URL ?? "http://localhost:5173";
  window.open(previewUrl, "_blank", "noopener,noreferrer");
  builderActionStatus.value = `Đã mở trang Public Website Preview tại ${previewUrl}.`;
}
</script>

<template>
  <section class="builder-shell" aria-labelledby="builder-shell-title">
    <header class="builder-topbar">
      <div class="tenant-switcher">
        <span aria-hidden="true">🏥</span>
        <strong>{{ brandDraft.clinicTitle }}</strong>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>

      <div class="builder-topbar__center" aria-label="Preview controls">
        <div class="breakpoint-switcher" role="group" aria-label="Breakpoint preview">
          <button
            v-for="breakpoint in builderBreakpoints"
            :key="breakpoint.id"
            type="button"
            :class="{ 'is-active': activeBreakpoint === breakpoint.id }"
            @click="activeBreakpoint = breakpoint.id"
          >
            <span aria-hidden="true">{{ breakpoint.icon }}</span>
            {{ breakpoint.label }}
          </button>
        </div>
      </div>

      <div class="builder-actions">
        <span class="draft-pill" role="status">
          <i aria-hidden="true"></i>
          {{ publishVersionLabel }}
        </span>
        <button class="secondary-action" type="button" :disabled="saving || publishing" @click="handleSaveDraft">
          {{ saving ? "Đang lưu..." : "💾 Lưu nháp" }}
        </button>
        <button class="secondary-action" type="button" @click="handlePreview">👁 Preview</button>
        <button class="primary-action" type="button" :disabled="saving || publishing" @click="handlePublish">
          {{ publishing ? "Đang xuất bản..." : "🚀 Publish" }}
        </button>
      </div>
    </header>

    <section v-if="conflictMessage" class="builder-conflict-banner" aria-label="Website Builder conflict 409">
      <span class="builder-conflict-banner__icon" aria-hidden="true">!</span>
      <div>
        <strong>Phát hiện xung đột phiên bản (409)</strong>
        <p>{{ conflictMessage }}</p>
      </div>
      <button type="button" @click="loadBuilder">Refresh</button>
    </section>

    <p v-if="builderError" class="builder-error-banner" role="alert">{{ builderError }}</p>

    <div
      class="builder-body"
      :class="{
        'is-section-rail-collapsed': isSectionRailCollapsed,
        'is-property-panel-collapsed': isPropertyPanelCollapsed
      }"
    >
      <aside class="section-rail" :aria-label="isSectionRailCollapsed ? 'Collapsed website sections' : 'Website sections'">
        <header>
          <h2 id="builder-shell-title" :class="{ 'is-visually-hidden': isSectionRailCollapsed }">Sections</h2>
          <button
            class="panel-collapse-button"
            type="button"
            :aria-label="isSectionRailCollapsed ? 'Expand sections panel' : 'Collapse sections panel'"
            :aria-expanded="!isSectionRailCollapsed"
            @click="toggleSectionRail"
          >
            {{ isSectionRailCollapsed ? "→" : "←" }}
          </button>
          <button v-if="!isSectionRailCollapsed" type="button" @click="addCustomSection">+ Thêm</button>
        </header>
        <div v-if="isSectionRailCollapsed" class="collapsed-panel-label" aria-hidden="true">Sections</div>
        <div v-else class="section-list">
          <article
            v-for="(section, index) in modules"
            :key="section.id"
            class="section-row"
            :class="{ 'is-selected': selectedSectionId === section.id, 'is-hidden-section': !section.isVisible }"
            draggable="true"
            @dragstart="handleDragStart(section.id)"
            @dragover.prevent
            @drop="handleDrop(section.id)"
          >
            <span class="drag-handle" aria-hidden="true" title="Kéo để sắp xếp">⋮⋮</span>
            <span aria-hidden="true">{{ section.icon }}</span>
            <button class="section-select-button" type="button" @click="selectSection(section.id)">
              <strong>{{ section.label }}</strong>
            </button>
            <button
              class="visibility-toggle-button"
              type="button"
              :aria-label="`${section.isVisible ? 'Hide' : 'Show'} ${section.label} section`"
              :aria-pressed="section.isVisible"
              @click="toggleSectionVisibility(section.id)"
            >
              <span aria-hidden="true">{{ section.isVisible ? "👁" : "—" }}</span>
            </button>
            <div class="section-kebab">
              <button
                class="section-kebab__trigger"
                type="button"
                :aria-label="`Section actions for ${section.label}`"
                :aria-expanded="openSectionMenuId === section.id"
                @click="toggleSectionMenu(section.id)"
              >
                ⋮
              </button>
              <div v-if="openSectionMenuId === section.id" class="section-kebab__menu" role="menu">
                <button
                  type="button"
                  role="menuitem"
                  :disabled="index === 0"
                  @click="moveSection(section.id, 'up')"
                >
                  Move up
                </button>
                <button
                  type="button"
                  role="menuitem"
                  :disabled="index === modules.length - 1"
                  @click="moveSection(section.id, 'down')"
                >
                  Move down
                </button>
              </div>
            </div>
          </article>
        </div>
      </aside>

      <main class="canvas-stage" aria-label="Live preview canvas">
        <div class="canvas-stage__toolbar">
          <span>{{ activeBreakpoint.charAt(0).toUpperCase() + activeBreakpoint.slice(1) }} · {{ activePreviewCanvas.label }}</span>
          <div class="zoom-switcher" role="group" aria-label="Canvas zoom">
            <button
              v-for="zoom in builderZoomLevels"
              :key="zoom"
              type="button"
              :class="{ 'is-active': activeZoom === zoom }"
              @click="activeZoom = zoom"
            >
              {{ zoom }}
            </button>
          </div>
        </div>

        <div class="preview-viewport" :class="{ 'is-fit': activeZoom === 'Fit' }" :style="previewViewportStyle">
          <article class="preview-page" :style="previewPageStyle" role="document" aria-label="Live preview">
            <header class="preview-page__nav">
              <strong>✚ {{ brandDraft.clinicTitle }}</strong>
              <button type="button" @click="selectSection('hero')">Đặt lịch</button>
            </header>

            <p v-if="loading" class="preview-loading">Đang đồng bộ cấu trúc trang chủ từ MongoDB...</p>

            <template v-else v-for="mod in modules" :key="mod.id">
              <section
                v-if="mod.isVisible && (mod.id === 'hero' || mod.id === 'intro')"
                class="preview-hero"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span class="time-pill">🕐 {{ mod.content.badgeText || "Hôm nay 14:30" }}</span>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
                <button type="button">{{ mod.content.ctaLabel || "Đặt lịch ngay" }} →</button>
              </section>

              <section
                v-else-if="mod.isVisible && (mod.id === 'services' || mod.id === 'specialties')"
                class="preview-services"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p class="preview-sub">{{ mod.content.subtitle }}</p>
                <div>
                  <article v-for="service in previewServices" :key="service.label">
                    <span aria-hidden="true">{{ service.icon }}</span>
                    <strong>{{ service.label }}</strong>
                  </article>
                </div>
              </section>

              <section
                v-else-if="mod.isVisible"
                class="preview-generic"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <small>{{ mod.icon }} {{ mod.label }}</small>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
              </section>
            </template>
          </article>
        </div>
      </main>

      <aside class="property-panel" :aria-label="isPropertyPanelCollapsed ? 'Collapsed section properties' : 'Section properties'">
        <div class="property-panel__header">
          <div v-if="!isPropertyPanelCollapsed" class="property-tabs" role="tablist" aria-label="Property tabs">
            <button
              v-for="tab in builderInspectorTabs"
              :key="tab.id"
              type="button"
              role="tab"
              :aria-selected="activeTab === tab.id"
              :class="{ 'is-active': activeTab === tab.id }"
              @click="activeTab = tab.id"
            >
              {{ tab.label }}
            </button>
          </div>
          <button
            class="panel-collapse-button"
            type="button"
            :aria-label="isPropertyPanelCollapsed ? 'Expand properties panel' : 'Collapse properties panel'"
            :aria-expanded="!isPropertyPanelCollapsed"
            @click="togglePropertyPanel"
          >
            {{ isPropertyPanelCollapsed ? "←" : "→" }}
          </button>
        </div>

        <div v-if="isPropertyPanelCollapsed" class="collapsed-panel-label" aria-hidden="true">Properties</div>
        <div v-else class="property-content">
          <p class="property-kicker">{{ selectedModule.label.toUpperCase() }} · {{ activeTab.toUpperCase() }}</p>

          <template v-if="activeTab === 'brand'">
            <label class="property-field">
              <span>Tên phòng khám (SEO Title)</span>
              <input v-model="brandDraft.clinicTitle" type="text" />
            </label>
            <label class="property-field">
              <span>Mô tả SEO</span>
              <textarea v-model="brandDraft.seoDescription" rows="2" />
            </label>
            <label class="property-field">
              <span>Primary color</span>
              <div class="color-edit-row">
                <input v-model="brandDraft.primaryColor" type="color" class="color-picker" />
                <input v-model="brandDraft.primaryColor" type="text" />
              </div>
            </label>
            <label class="property-field">
              <span>Secondary / Accent color</span>
              <div class="color-edit-row">
                <input v-model="brandDraft.secondaryColor" type="color" class="color-picker" />
                <input v-model="brandDraft.secondaryColor" type="text" />
              </div>
            </label>
            <label class="property-field">
              <span>Logo URL</span>
              <input v-model="brandDraft.logoUrl" type="text" placeholder="/assets/logo.svg" />
            </label>
          </template>

          <template v-else-if="activeTab === 'content'">
            <label class="property-field">
              <span>Tên khối (Sidebar label)</span>
              <input v-model="selectedModule.label" type="text" />
            </label>
            <label class="property-field">
              <span>Tiêu đề chính (Headline / Title)</span>
              <textarea v-model="selectedModule.content.title" rows="2" />
            </label>
            <label class="property-field">
              <span>Mô tả phụ (Subtitle)</span>
              <textarea v-model="selectedModule.content.subtitle" rows="3" />
            </label>
            <label class="property-field">
              <span>Nhãn nút CTA</span>
              <input v-model="selectedModule.content.ctaLabel" type="text" />
            </label>
            <label class="property-field">
              <span>Đường dẫn CTA URL</span>
              <input v-model="selectedModule.content.ctaUrl" type="url" />
            </label>
            <label v-if="selectedModule.id === 'hero' || selectedModule.id === 'intro'" class="property-field">
              <span>Badge nổi bật</span>
              <input v-model="selectedModule.content.badgeText" type="text" />
            </label>
            <label v-if="selectedModule.id === 'hero' || selectedModule.id === 'intro'" class="property-field">
              <span>Alt text hình ảnh (a11y)</span>
              <input v-model="selectedModule.content.imageAlt" type="text" />
            </label>
          </template>

          <template v-else-if="activeTab === 'layout'">
            <label class="property-field">
              <span>Max content width</span>
              <input v-model="selectedModule.content.layoutMaxWidth" type="text" />
            </label>
            <label class="property-field">
              <span>Section padding</span>
              <input v-model="selectedModule.content.layoutPadding" type="text" />
            </label>
            <label class="property-field">
              <span>Column layout</span>
              <input v-model="selectedModule.content.layoutColumns" type="text" />
            </label>
            <div class="property-field">
              <span>Stack on mobile</span>
              <button
                type="button"
                class="toggle-field"
                @click="toggleSectionFieldFlag('stackOnMobile')"
              >
                <span>{{ selectedModule.content.stackOnMobile || "On" }}</span>
                <i :class="{ 'is-on': selectedModule.content.stackOnMobile !== 'Off' }" aria-hidden="true"></i>
              </button>
            </div>
          </template>

          <template v-else>
            <label class="property-field">
              <span>Anchor URL</span>
              <input v-model="selectedModule.content.anchorUrl" type="text" />
            </label>
            <label class="property-field">
              <span>Analytics event</span>
              <input v-model="selectedModule.content.analyticsEvent" type="text" />
            </label>
            <label class="property-field">
              <span>Ghi chú cấu hình nâng cao</span>
              <textarea v-model="selectedModule.content.customNote" rows="2" placeholder="Ghi chú nội bộ..." />
            </label>
            <div class="property-field">
              <span>Search indexing</span>
              <button
                type="button"
                class="toggle-field"
                @click="toggleSectionFieldFlag('searchIndexing')"
              >
                <span>{{ selectedModule.content.searchIndexing || "Visible" }}</span>
                <i :class="{ 'is-on': selectedModule.content.searchIndexing !== 'Hidden' }" aria-hidden="true"></i>
              </button>
            </div>
          </template>
        </div>
      </aside>
    </div>

    <footer class="builder-footer">
      <span role="status" aria-live="polite">
        <i aria-hidden="true"></i>
        {{ builderActionStatus || "Chỉnh sửa section ở Inspector và bấm 'Lưu nháp' hoặc 'Publish' để đồng bộ Public Web." }}
      </span>
      <strong>{{ modules.filter((m) => m.isVisible).length }}/{{ modules.length }} khối đang hiển thị</strong>
    </footer>
  </section>
</template>

<style scoped>
.builder-shell {
  min-width: 0;
  min-height: 100vh;
  display: grid;
  grid-template-rows: 56px auto minmax(0, 1fr) 32px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
}

.builder-topbar {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(220px, auto) minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 16px;
  background: var(--color-surface-elevated);
}

.tenant-switcher,
.breakpoint-switcher,
.builder-actions,
.builder-topbar__center,
.draft-pill,
.canvas-stage__toolbar,
.zoom-switcher,
.preview-page__nav,
.builder-footer {
  min-width: 0;
  display: flex;
  align-items: center;
}

.tenant-switcher {
  gap: 8px;
  border-radius: 8px;
  padding: 6px 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
}

.tenant-switcher strong {
  max-width: 220px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
}

.builder-topbar__center {
  justify-content: center;
  gap: 12px;
}

.breakpoint-switcher,
.zoom-switcher {
  border-radius: 8px;
  padding: 4px;
  background: var(--color-surface-muted);
}

.breakpoint-switcher button,
.zoom-switcher button {
  min-height: 28px;
  border: 0;
  border-radius: 6px;
  padding: 0 12px;
  background: transparent;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.breakpoint-switcher button {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.breakpoint-switcher button.is-active,
.zoom-switcher button.is-active {
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-button);
}

.builder-actions {
  gap: 8px;
}

.draft-pill {
  gap: 6px;
  border-radius: var(--radius-pill);
  padding: 5px 10px;
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-accent);
  font-size: 12px;
  font-weight: 800;
  white-space: nowrap;
}

.draft-pill i,
.builder-footer i {
  width: 8px;
  height: 8px;
  border-radius: var(--radius-pill);
  background: var(--color-brand-accent);
}

.secondary-action,
.primary-action {
  min-height: 34px;
  border-radius: 8px;
  padding: 0 14px;
  font-size: 12px;
  font-weight: 800;
  white-space: nowrap;
  cursor: pointer;
}

.secondary-action {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.primary-action {
  border: 0;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
}

.secondary-action:disabled,
.primary-action:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.builder-conflict-banner {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  border-bottom: 1px solid color-mix(in srgb, var(--color-status-warning) 35%, var(--color-border-subtle));
  padding: 10px 16px;
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
}

.builder-error-banner {
  margin: 0;
  padding: 8px 16px;
  background: color-mix(in srgb, var(--color-status-danger) 10%, var(--color-surface-elevated));
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 700;
}

.builder-body {
  min-width: 0;
  min-height: 0;
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr) 320px;
  overflow: hidden;
  transition: grid-template-columns 180ms ease;
}

.builder-body.is-section-rail-collapsed {
  grid-template-columns: 48px minmax(0, 1fr) 320px;
}

.builder-body.is-property-panel-collapsed {
  grid-template-columns: 280px minmax(0, 1fr) 48px;
}

.builder-body.is-section-rail-collapsed.is-property-panel-collapsed {
  grid-template-columns: 48px minmax(0, 1fr) 48px;
}

.section-rail,
.property-panel {
  min-width: 0;
  min-height: 0;
  overflow: auto;
  background: var(--color-surface-elevated);
}

.section-rail {
  border-right: 1px solid var(--color-border-subtle);
  padding: 16px;
}

.section-rail header {
  min-height: 52px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 8px;
}

.section-rail h2,
.preview-page h2,
.property-kicker {
  margin: 0;
}

.section-rail h2 {
  font-size: 14px;
}

.section-rail header button {
  min-height: 26px;
  border: 0;
  border-radius: 6px;
  padding: 0 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 800;
  cursor: pointer;
}

.panel-collapse-button {
  width: 28px;
  min-width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 900;
  cursor: pointer;
}

.collapsed-panel-label {
  writing-mode: vertical-rl;
  transform: rotate(180deg);
  margin: 12px auto 0;
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 900;
}

.is-visually-hidden {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0 0 0 0);
  white-space: nowrap;
}

.section-list {
  display: grid;
  gap: 8px;
}

.section-row {
  position: relative;
  min-width: 0;
  width: 100%;
  min-height: 44px;
  display: grid;
  grid-template-columns: auto auto minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 8px;
  border: 1px solid transparent;
  border-radius: 8px;
  padding: 8px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  cursor: grab;
}

.section-row.is-hidden-section {
  opacity: 0.55;
}

.section-select-button {
  min-width: 0;
  border: 0;
  padding: 0;
  background: transparent;
  color: var(--color-text-primary);
  text-align: left;
  cursor: pointer;
}

.section-row.is-selected {
  border-color: color-mix(in srgb, var(--color-brand-primary) 30%, var(--color-border-subtle));
  background: var(--color-surface-muted);
}

.section-row strong {
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
}

.drag-handle,
.visibility-toggle-button {
  color: var(--color-text-muted);
  font-weight: 900;
}

.visibility-toggle-button,
.section-kebab__trigger {
  width: 24px;
  height: 24px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  padding: 0;
  background: transparent;
  cursor: pointer;
}

.section-kebab {
  position: relative;
  display: grid;
  place-items: center;
}

.section-kebab__menu {
  position: absolute;
  z-index: 3;
  top: 28px;
  right: 0;
  width: 128px;
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 6px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-2);
}

.section-kebab__menu button {
  min-height: 28px;
  border: 0;
  border-radius: 6px;
  padding: 0 8px;
  background: transparent;
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 700;
  text-align: left;
  cursor: pointer;
}

.section-kebab__menu button:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

.canvas-stage {
  min-width: 0;
  min-height: 0;
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
  gap: 16px;
  justify-items: center;
  overflow: auto;
  padding: 24px;
  background: var(--color-surface-muted);
}

.canvas-stage__toolbar {
  width: min(840px, 100%);
  justify-content: space-between;
  gap: 16px;
}

.canvas-stage__toolbar span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.zoom-switcher {
  background: var(--color-surface-elevated);
}

.zoom-switcher button {
  min-height: 24px;
  padding: 0 10px;
  font-size: 11px;
}

.preview-viewport {
  max-width: 100%;
  overflow: visible;
}

.preview-page {
  min-height: 1180px;
  position: relative;
  overflow: hidden;
  border-radius: 8px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-3);
  transform-origin: top center;
}

.preview-loading {
  padding: 40px;
  text-align: center;
  color: var(--color-text-muted);
  font-size: 13px;
}

.preview-page__nav {
  min-height: 48px;
  justify-content: space-between;
  gap: 16px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 24px;
}

.preview-page__nav button {
  border: 0;
  border-radius: 8px;
  padding: 6px 14px;
  background: var(--builder-preview-primary, var(--color-brand-primary));
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
}

.preview-hero,
.preview-services,
.preview-generic {
  cursor: pointer;
  border: 2px dashed transparent;
}

.preview-hero {
  display: grid;
  justify-items: start;
  gap: 12px;
  padding: 48px;
  background: var(--color-surface-page);
}

.preview-hero.is-selected,
.preview-services.is-selected,
.preview-generic.is-selected {
  border-color: var(--builder-preview-primary, var(--color-brand-primary));
}

.time-pill {
  border-radius: var(--radius-pill);
  padding: 4px 10px;
  background: color-mix(in srgb, var(--builder-preview-accent, var(--color-brand-accent)) 14%, var(--color-surface-elevated));
  color: var(--builder-preview-accent, var(--color-brand-accent));
  font-size: 10px;
  font-weight: 800;
}

.preview-hero h2 {
  max-width: 620px;
  color: var(--color-text-primary);
  font-size: 32px;
  line-height: 40px;
}

.preview-hero p,
.preview-sub,
.preview-generic p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 20px;
}

.preview-hero button {
  border: 0;
  border-radius: 12px;
  padding: 10px 18px;
  background: var(--builder-preview-primary, var(--color-brand-primary));
  color: var(--color-on-brand);
  font-size: 13px;
  font-weight: 800;
}

.preview-services,
.preview-generic {
  display: grid;
  gap: 10px;
  padding: 28px 48px;
}

.preview-generic small {
  color: var(--builder-preview-primary, var(--color-brand-primary));
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
}

.preview-services div {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-services article {
  min-height: 86px;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 12px;
}

.property-panel {
  border-left: 1px solid var(--color-border-subtle);
}

.property-panel__header {
  min-height: 48px;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  border-bottom: 1px solid var(--color-border-subtle);
}

.property-tabs {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.property-tabs button {
  min-height: 48px;
  border: 0;
  border-bottom: 2px solid transparent;
  background: transparent;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.property-tabs button.is-active {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary);
}

.property-content {
  display: grid;
  gap: 14px;
  padding: 18px 16px;
}

.property-kicker {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 900;
}

.property-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.property-field > span,
.toggle-field span {
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 800;
}

.property-field input,
.property-field textarea,
.toggle-field {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.property-field input {
  min-height: 36px;
  padding: 0 10px;
}

.property-field textarea {
  padding: 8px 10px;
  line-height: 18px;
  resize: vertical;
}

.color-edit-row {
  display: grid;
  grid-template-columns: 44px minmax(0, 1fr);
  gap: 8px;
  align-items: center;
}

.color-picker {
  padding: 2px !important;
  height: 36px;
  cursor: pointer;
}

.toggle-field {
  min-height: 36px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
  cursor: pointer;
}

.toggle-field i {
  width: 32px;
  height: 18px;
  border-radius: var(--radius-pill);
  background: var(--color-border-strong);
}

.toggle-field i.is-on {
  background: var(--color-status-success);
}

.builder-footer {
  justify-content: space-between;
  gap: 16px;
  border-top: 1px solid var(--color-border-subtle);
  padding: 0 16px;
  background: var(--color-surface-page);
}

.builder-footer span {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 800;
}

.builder-footer strong {
  color: var(--color-text-secondary);
  font-size: 11px;
}

@media (max-width: 1180px) {
  .builder-topbar {
    grid-template-columns: 1fr;
    padding: 12px 16px;
  }

  .builder-body {
    grid-template-columns: minmax(0, 1fr);
    overflow: auto;
  }

  .property-panel {
    border-left: 0;
    border-top: 1px solid var(--color-border-subtle);
  }
}
</style>
