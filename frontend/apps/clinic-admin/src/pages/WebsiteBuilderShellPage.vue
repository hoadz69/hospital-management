<script setup lang="ts">
import { computed, onMounted, ref, type Component } from "vue";
import { RouterLink, useRouter } from "vue-router";
import {
  ArrowLeft,
  Building2,
  ChevronRight,
  Clock,
  ExternalLink,
  Eye,
  EyeOff,
  FileText,
  GripVertical,
  HeartPulse,
  HelpCircle,
  Images,
  Layers,
  MapPin,
  Menu,
  MessageSquareQuote,
  Monitor,
  MoreVertical,
  PanelLeftClose,
  PanelLeftOpen,
  PanelRightClose,
  PanelRightOpen,
  Plus,
  Rocket,
  Save,
  Smartphone,
  Sparkles,
  Stethoscope,
  Tablet,
  UserRoundCheck,
  X
} from "lucide-vue-next";
import {
  mockTenant,
  type WebsiteHomepageModule,
  type WebsitePage,
  type WebsitePageSection,
  type WebsiteSettings
} from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { clinicAdminNavGroups, publicWebsitePreviewUrl } from "../components/clinicNavigation";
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
  type BuilderSectionId
} from "../components/websiteBuilderShellModel";
import { clinicApiContext } from "../services/clinicApiContext";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type EditableModule = {
  id: string;
  label: string;
  isVisible: boolean;
  componentType: string;
  content: Record<string, string>;
};

const router = useRouter();
const adminMenuOpen = ref(false);

const SECTION_ICON_MAP: Record<string, Component> = {
  hero: Sparkles,
  intro: Building2,
  slider: Images,
  specialties: Stethoscope,
  services: Stethoscope,
  doctors: UserRoundCheck,
  articles: FileText,
  testimonials: MessageSquareQuote,
  faq: HelpCircle,
  footer: MapPin
};

const BREAKPOINT_ICON_MAP: Record<BuilderBreakpointId, Component> = {
  desktop: Monitor,
  tablet: Tablet,
  mobile: Smartphone
};

const BREAKPOINT_LABEL_MAP: Record<BuilderBreakpointId, string> = {
  desktop: "Máy tính",
  tablet: "Máy tính bảng",
  mobile: "Điện thoại"
};

const INSPECTOR_TAB_LABEL_MAP: Record<BuilderInspectorTabId, string> = {
  brand: "Thương hiệu",
  content: "Nội dung",
  layout: "Bố cục",
  advanced: "Nâng cao"
};

const DEFAULT_SECTION_CONTENT: Record<string, Record<string, string>> = {
  hero: {
    title: "Phòng khám Đa khoa & Răng Hàm Mặt chuẩn y khoa",
    subtitle: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm · Đặt lịch nhanh chỉ 60 giây",
    ctaLabel: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    badgeText: "Sớm nhất hôm nay 14:30",
    imageAlt: "Bác sĩ tư vấn cho bệnh nhân tại phòng khám",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "2 cột trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#hero",
    analyticsEvent: "hero_cta_click",
    searchIndexing: "Cho phép"
  },
  intro: {
    title: "Chăm sóc sức khỏe chủ động, chuẩn y khoa",
    subtitle: "Đặt lịch nhanh, bác sĩ chuyên khoa tận tâm và hồ sơ sau khám minh bạch.",
    ctaLabel: "Đặt lịch ngay",
    ctaUrl: "/booking",
    badgeText: "Sớm nhất hôm nay 14:30",
    imageAlt: "Bác sĩ tư vấn cho bệnh nhân tại phòng khám",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "2 cột trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#intro",
    analyticsEvent: "intro_cta_click",
    searchIndexing: "Cho phép"
  },
  services: {
    title: "Dịch vụ chuyên khoa nổi bật",
    subtitle: "Quy trình chuẩn y khoa, minh bạch chi phí trước khi thực hiện.",
    ctaLabel: "Xem tất cả dịch vụ",
    ctaUrl: "/services",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "3 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#services",
    analyticsEvent: "services_view",
    searchIndexing: "Cho phép"
  },
  doctors: {
    title: "Đội ngũ bác sĩ phụ trách",
    subtitle: "Bác sĩ chuyên khoa giàu kinh nghiệm, lịch khám cập nhật theo thời gian thực.",
    ctaLabel: "Xem tất cả bác sĩ",
    ctaUrl: "/doctors",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "4 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#doctors",
    analyticsEvent: "doctors_view",
    searchIndexing: "Cho phép"
  },
  articles: {
    title: "Bài viết & kiến thức sức khỏe",
    subtitle: "Cập nhật hướng dẫn chăm sóc sức khỏe và phòng ngừa bệnh lý từ bác sĩ.",
    ctaLabel: "Đọc thêm bài viết",
    ctaUrl: "/blog",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "3 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#articles",
    analyticsEvent: "articles_view",
    searchIndexing: "Cho phép"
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
  clinicTitle: "Phòng khám Đa khoa An Tâm",
  seoDescription: "",
  primaryColor: "#0D9488",
  secondaryColor: "#14B8A6",
  logoUrl: ""
});
const publishVersionLabel = ref("Bản nháp");

const previewCanvasConfig: Record<BuilderBreakpointId, { label: string; width: number; minHeight: number }> = {
  mobile: { label: "Khung 390px", width: 390, minHeight: 760 },
  tablet: { label: "Khung 768px", width: 768, minHeight: 980 },
  desktop: { label: "Khung 840px", width: 840, minHeight: 1180 }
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
  dataSource.value === "api" ? "Nguồn: CMS trực tuyến" : "Dữ liệu mẫu cục bộ"
);
const sourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

const zoomScale = computed(() => {
  if (activeZoom.value === "Fit") {
    return 1;
  }
  return Number.parseInt(activeZoom.value, 10) / 100;
});

const selectedModule = computed<EditableModule>(
  () =>
    modules.value.find((item) => item.id === selectedSectionId.value) ??
    modules.value[0] ?? {
      id: "hero",
      label: "Khối giới thiệu đầu trang",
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
  "--builder-preview-primary": brandDraft.value.primaryColor || "var(--color-brand-primary, #0D9488)",
  "--builder-preview-accent": brandDraft.value.secondaryColor || "var(--color-brand-accent, #14B8A6)"
}));

const isSectionRailCollapsed = computed(() => layoutState.value.isSectionRailCollapsed);
const isPropertyPanelCollapsed = computed(() => layoutState.value.isPropertyPanelCollapsed);

function getSectionIcon(sectionId: string): Component {
  return SECTION_ICON_MAP[sectionId] ?? Layers;
}

function goBackToClinicAdmin() {
  void router.push("/dashboard");
}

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
    layoutPadding: "48px trên · 48px hai bên",
    layoutColumns: "3 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: `#${moduleKey}`,
    analyticsEvent: `${moduleKey}_view`,
    searchIndexing: "Cho phép"
  };
}

function hydrateBuilderState(settings: WebsiteSettings, homePage: WebsitePage) {
  loadedSettings.value = settings;
  loadedHomePage.value = homePage;

  brandDraft.value = {
    clinicTitle: settings.seoMeta.title || "Phòng khám Đa khoa An Tâm",
    seoDescription: settings.seoMeta.description || "",
    primaryColor: settings.brandColors.primary?.startsWith("#") ? settings.brandColors.primary : "#0D9488",
    secondaryColor:
      settings.brandColors.secondary?.startsWith("#")
        ? settings.brandColors.secondary
        : settings.brandColors.accent?.startsWith("#")
          ? settings.brandColors.accent
          : "#14B8A6",
    logoUrl: settings.logoUrl ?? ""
  };

  publishVersionLabel.value = homePage.publishStatus === "published" ? "Đã xuất bản" : "Bản nháp";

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

  const mergedKeys = new Set(baseModules.map((m) => m.moduleKey));
  const extraPageModules: WebsiteHomepageModule[] = homePage.sections
    .filter((sec) => !mergedKeys.has(sec.sectionKey))
    .map((sec, idx) => ({
      moduleKey: sec.sectionKey,
      label: sec.sectionKey === "hero" ? "Banner đầu trang" : sec.sectionKey,
      order: idx === 0 && sec.sectionKey === "hero" ? 0 : baseModules.length + idx + 1,
      isEnabled: true
    }));

  const combined = [...extraPageModules, ...baseModules].sort((a, b) => a.order - b.order);

  modules.value = combined.map((mod) => {
    const existingSection = sectionByKey.get(mod.moduleKey);
    const defaults = defaultContentFor(mod.moduleKey, mod.label);
    return {
      id: mod.moduleKey,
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
    builderError.value = error instanceof Error ? error.message : "Không tải được dữ liệu Thiết kế Website.";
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
  builderActionStatus.value = `Đã di chuyển khối ${direction === "up" ? "lên trên" : "xuống dưới"}. Bấm "Lưu nháp" hoặc "Xuất bản" để lưu.`;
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
  builderActionStatus.value = `Đã sắp xếp lại vị trí khối "${moved.label}". Bấm "Lưu nháp" hoặc "Xuất bản" để lưu.`;
}

function toggleSectionVisibility(sectionId: string) {
  const target = modules.value.find((m) => m.id === sectionId);
  if (!target) {
    return;
  }
  target.isVisible = !target.isVisible;
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = null;
  builderActionStatus.value = `Khối "${target.label}" đã ${target.isVisible ? "bật hiển thị" : "tạm ẩn"} trong bản nháp.`;
}

function addCustomSection() {
  const index = modules.value.length + 1;
  const newKey = `section-${index}`;
  const label = `Khối nội dung ${index}`;
  modules.value.push({
    id: newKey,
    label,
    isVisible: true,
    componentType: "TextBlock",
    content: defaultContentFor(newKey, label)
  });
  selectedSectionId.value = newKey;
  activeTab.value = "content";
  builderActionStatus.value = `Đã thêm "${label}". Chỉnh nội dung ở bảng thuộc tính bên phải rồi bấm Lưu nháp hoặc Xuất bản.`;
}

function toggleSectionMenu(sectionId: string) {
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = openSectionMenuId.value === sectionId ? null : sectionId;
}

function toggleSectionFieldFlag(key: "stackOnMobile" | "searchIndexing") {
  const mod = selectedModule.value;
  if (key === "stackOnMobile") {
    const isOff = mod.content.stackOnMobile === "Tắt" || mod.content.stackOnMobile === "Off";
    mod.content.stackOnMobile = isOff ? "Bật" : "Tắt";
  } else {
    const isHidden = mod.content.searchIndexing === "Ẩn" || mod.content.searchIndexing === "Hidden";
    mod.content.searchIndexing = isHidden ? "Cho phép" : "Ẩn";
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
      primary: brandDraft.value.primaryColor.trim() || "#0D9488",
      secondary: brandDraft.value.secondaryColor.trim() || "#14B8A6",
      accent: brandDraft.value.secondaryColor.trim() || "#14B8A6"
    },
    contactInfo: base?.contactInfo ?? { phone: null, email: null, address: null, mapUrl: null },
    socialLinks: base?.socialLinks ?? {},
    seoMeta: {
      title: brandDraft.value.clinicTitle.trim() || "Phòng khám Đa khoa MediCare",
      description: brandDraft.value.seoDescription.trim() || base?.seoMeta.description || "",
      keywords: base?.seoMeta.keywords ?? ["phòng khám", "đặt lịch khám"],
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
    builderActionStatus.value = `Đã lưu bản nháp lúc ${new Date().toLocaleTimeString("vi-VN")}.`;
  } catch (error) {
    const msg = error instanceof Error ? error.message : "Không lưu được Thiết kế Website.";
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
    publishVersionLabel.value = `Đang hiển thị · ${published.version}`;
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
    // Vẫn mở tab xem trước để kiểm tra giao diện cục bộ
  }
  window.open(publicWebsitePreviewUrl, "_blank", "noopener,noreferrer");
  builderActionStatus.value = `Đã mở Website thực tế tại ${publicWebsitePreviewUrl}.`;
}
</script>

<template>
  <section class="builder-shell" aria-labelledby="builder-shell-title">
    <!-- Thanh điều hướng quản trị cố định chống kẹt màn hình -->
    <nav class="builder-admin-bar" aria-label="Điều hướng Quản trị Phòng khám">
      <div class="builder-admin-bar__left">
        <button class="admin-back-btn" type="button" @click="goBackToClinicAdmin">
          <ArrowLeft :size="16" :stroke-width="2.2" aria-hidden="true" />
          <span>Quay lại Quản trị Phòng khám</span>
        </button>

        <span class="bar-divider" aria-hidden="true"></span>

        <ol class="builder-breadcrumb" aria-label="Đường dẫn trang">
          <li>
            <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
          </li>
          <li aria-hidden="true" class="crumb-sep">
            <ChevronRight :size="14" />
          </li>
          <li aria-current="page">Thiết kế Website</li>
        </ol>
      </div>

      <div class="builder-admin-bar__right">
        <button
          class="admin-drawer-btn"
          type="button"
          :aria-expanded="adminMenuOpen"
          aria-controls="builder-admin-drawer"
          @click="adminMenuOpen = !adminMenuOpen"
        >
          <Menu :size="16" :stroke-width="2" aria-hidden="true" />
          <span>Menu Quản trị</span>
        </button>

        <a
          class="admin-external-btn"
          :href="publicWebsitePreviewUrl"
          target="_blank"
          rel="noopener noreferrer"
        >
          <ExternalLink :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Xem Website thực tế</span>
        </a>
      </div>
    </nav>

    <!-- Ngăn kéo Menu Quản trị cho phép chuyển nhanh sang bất kỳ mục nào của Clinic Admin -->
    <div v-if="adminMenuOpen" class="drawer-backdrop" aria-hidden="true" @click="adminMenuOpen = false"></div>
    <aside
      id="builder-admin-drawer"
      class="admin-drawer"
      :class="{ 'is-open': adminMenuOpen }"
      aria-label="Danh mục Quản trị Phòng khám"
    >
      <div class="admin-drawer__head">
        <div class="drawer-brand">
          <span class="drawer-brand__mark" aria-hidden="true">
            <HeartPulse :size="16" :stroke-width="2.2" />
          </span>
          <strong>Quản trị Phòng khám</strong>
        </div>
        <button class="drawer-close-btn" type="button" aria-label="Đóng Menu Quản trị" @click="adminMenuOpen = false">
          <X :size="18" />
        </button>
      </div>

      <div class="admin-drawer__nav">
        <div v-for="group in clinicAdminNavGroups" :key="group.id" class="drawer-group">
          <p v-if="group.title" class="drawer-group__title">{{ group.title }}</p>
          <RouterLink
            v-for="item in group.items"
            :key="item.to"
            class="drawer-link"
            :to="item.to"
            @click="adminMenuOpen = false"
          >
            <component :is="item.icon" :size="16" :stroke-width="1.9" aria-hidden="true" />
            <span>{{ item.label }}</span>
          </RouterLink>
        </div>
      </div>
    </aside>

    <!-- Thanh công cụ Thiết kế Website -->
    <header class="builder-topbar">
      <div class="tenant-switcher">
        <Building2 :size="16" class="tenant-icon" aria-hidden="true" />
        <strong>{{ brandDraft.clinicTitle }}</strong>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>

      <div class="builder-topbar__center" aria-label="Chế độ xem theo thiết bị">
        <div class="breakpoint-switcher" role="group" aria-label="Chọn kích thước màn hình xem trước">
          <button
            v-for="breakpoint in builderBreakpoints"
            :key="breakpoint.id"
            type="button"
            :class="{ 'is-active': activeBreakpoint === breakpoint.id }"
            @click="activeBreakpoint = breakpoint.id"
          >
            <component :is="BREAKPOINT_ICON_MAP[breakpoint.id]" :size="15" aria-hidden="true" />
            <span>{{ BREAKPOINT_LABEL_MAP[breakpoint.id] }}</span>
          </button>
        </div>
      </div>

      <div class="builder-actions">
        <span class="draft-pill" role="status">
          <i aria-hidden="true"></i>
          {{ publishVersionLabel }}
        </span>
        <button class="secondary-action" type="button" :disabled="saving || publishing" @click="handleSaveDraft">
          <Save :size="14" aria-hidden="true" />
          <span>{{ saving ? "Đang lưu..." : "Lưu nháp" }}</span>
        </button>
        <button class="secondary-action" type="button" @click="handlePreview">
          <Eye :size="14" aria-hidden="true" />
          <span>Xem trước</span>
        </button>
        <button class="primary-action" type="button" :disabled="saving || publishing" @click="handlePublish">
          <Rocket :size="14" aria-hidden="true" />
          <span>{{ publishing ? "Đang xuất bản..." : "Xuất bản" }}</span>
        </button>
      </div>
    </header>

    <section v-if="conflictMessage" class="builder-conflict-banner" aria-label="Cảnh báo xung đột phiên bản">
      <span class="builder-conflict-banner__icon" aria-hidden="true">!</span>
      <div>
        <strong>Phát hiện xung đột phiên bản (409)</strong>
        <p>{{ conflictMessage }}</p>
      </div>
      <button type="button" @click="loadBuilder">Tải lại dữ liệu</button>
    </section>

    <p v-if="builderError" class="builder-error-banner" role="alert">{{ builderError }}</p>

    <div
      class="builder-body"
      :class="{
        'is-section-rail-collapsed': isSectionRailCollapsed,
        'is-property-panel-collapsed': isPropertyPanelCollapsed
      }"
    >
      <aside class="section-rail" :aria-label="isSectionRailCollapsed ? 'Danh sách khối nội dung đang thu gọn' : 'Danh sách khối nội dung'">
        <header>
          <h2 id="builder-shell-title" :class="{ 'is-visually-hidden': isSectionRailCollapsed }">Khối nội dung</h2>
          <button
            class="panel-collapse-button"
            type="button"
            :aria-label="isSectionRailCollapsed ? 'Mở rộng danh sách khối' : 'Thu gọn danh sách khối'"
            :aria-expanded="!isSectionRailCollapsed"
            @click="toggleSectionRail"
          >
            <PanelLeftOpen v-if="isSectionRailCollapsed" :size="16" />
            <PanelLeftClose v-else :size="16" />
          </button>
          <button v-if="!isSectionRailCollapsed" class="add-section-btn" type="button" @click="addCustomSection">
            <Plus :size="14" aria-hidden="true" />
            <span>Thêm khối</span>
          </button>
        </header>
        <div v-if="isSectionRailCollapsed" class="collapsed-panel-label" aria-hidden="true">Khối nội dung</div>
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
            <span class="drag-handle" aria-hidden="true" title="Kéo để sắp xếp thứ tự">
              <GripVertical :size="14" />
            </span>
            <component :is="getSectionIcon(section.id)" :size="15" class="section-icon" aria-hidden="true" />
            <button class="section-select-button" type="button" @click="selectSection(section.id)">
              <strong>{{ section.label }}</strong>
            </button>
            <button
              class="visibility-toggle-button"
              type="button"
              :aria-label="`${section.isVisible ? 'Ẩn' : 'Hiển thị'} khối ${section.label}`"
              :aria-pressed="section.isVisible"
              :title="section.isVisible ? 'Đang hiển thị (bấm để ẩn)' : 'Đang ẩn (bấm để hiển thị)'"
              @click="toggleSectionVisibility(section.id)"
            >
              <Eye v-if="section.isVisible" :size="14" />
              <EyeOff v-else :size="14" />
            </button>
            <div class="section-kebab">
              <button
                class="section-kebab__trigger"
                type="button"
                :aria-label="`Tùy chọn cho khối ${section.label}`"
                :aria-expanded="openSectionMenuId === section.id"
                @click="toggleSectionMenu(section.id)"
              >
                <MoreVertical :size="14" />
              </button>
              <div v-if="openSectionMenuId === section.id" class="section-kebab__menu" role="menu">
                <button
                  type="button"
                  role="menuitem"
                  :disabled="index === 0"
                  @click="moveSection(section.id, 'up')"
                >
                  Di chuyển lên
                </button>
                <button
                  type="button"
                  role="menuitem"
                  :disabled="index === modules.length - 1"
                  @click="moveSection(section.id, 'down')"
                >
                  Di chuyển xuống
                </button>
              </div>
            </div>
          </article>
        </div>
      </aside>

      <main class="canvas-stage" aria-label="Khung xem trước trực tiếp">
        <div class="canvas-stage__toolbar">
          <span>{{ BREAKPOINT_LABEL_MAP[activeBreakpoint] }} · {{ activePreviewCanvas.label }}</span>
          <div class="zoom-switcher" role="group" aria-label="Tỷ lệ thu phóng">
            <button
              v-for="zoom in builderZoomLevels"
              :key="zoom"
              type="button"
              :class="{ 'is-active': activeZoom === zoom }"
              @click="activeZoom = zoom"
            >
              {{ zoom === "Fit" ? "Vừa khung" : zoom }}
            </button>
          </div>
        </div>

        <div class="preview-viewport" :class="{ 'is-fit': activeZoom === 'Fit' }" :style="previewViewportStyle">
          <article class="preview-page" :style="previewPageStyle" role="document" aria-label="Bản xem trước trang chủ">
            <header class="preview-page__nav">
              <strong class="preview-brand-name">
                <HeartPulse :size="16" aria-hidden="true" />
                <span>{{ brandDraft.clinicTitle }}</span>
              </strong>
              <button type="button" @click="selectSection('hero')">Đặt lịch khám</button>
            </header>

            <p v-if="loading" class="preview-loading">Đang đồng bộ cấu trúc trang chủ từ hệ thống...</p>

            <template v-else v-for="mod in modules" :key="mod.id">
              <section
                v-if="mod.isVisible && (mod.id === 'hero' || mod.id === 'intro')"
                class="preview-hero"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span class="time-pill">
                  <Clock :size="12" aria-hidden="true" />
                  <span>{{ mod.content.badgeText || "Sớm nhất hôm nay 14:30" }}</span>
                </span>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
                <button type="button">{{ mod.content.ctaLabel || "Đặt lịch khám ngay" }} →</button>
              </section>

              <section
                v-else-if="mod.isVisible && (mod.id === 'services' || mod.id === 'specialties')"
                class="preview-services"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p class="preview-sub">{{ mod.content.subtitle }}</p>
                <div class="preview-service-grid">
                  <article v-for="service in previewServices" :key="service.label">
                    <span class="preview-service-icon" aria-hidden="true">
                      <Stethoscope :size="16" />
                    </span>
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
                <small>{{ mod.label }}</small>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
              </section>
            </template>
          </article>
        </div>
      </main>

      <aside class="property-panel" :aria-label="isPropertyPanelCollapsed ? 'Bảng thuộc tính đang thu gọn' : 'Thuộc tính khối nội dung'">
        <div class="property-panel__header">
          <div v-if="!isPropertyPanelCollapsed" class="property-tabs" role="tablist" aria-label="Nhóm thuộc tính">
            <button
              v-for="tab in builderInspectorTabs"
              :key="tab.id"
              type="button"
              role="tab"
              :aria-selected="activeTab === tab.id"
              :class="{ 'is-active': activeTab === tab.id }"
              @click="activeTab = tab.id"
            >
              {{ INSPECTOR_TAB_LABEL_MAP[tab.id] }}
            </button>
          </div>
          <button
            class="panel-collapse-button"
            type="button"
            :aria-label="isPropertyPanelCollapsed ? 'Mở rộng bảng thuộc tính' : 'Thu gọn bảng thuộc tính'"
            :aria-expanded="!isPropertyPanelCollapsed"
            @click="togglePropertyPanel"
          >
            <PanelRightOpen v-if="isPropertyPanelCollapsed" :size="16" />
            <PanelRightClose v-else :size="16" />
          </button>
        </div>

        <div v-if="isPropertyPanelCollapsed" class="collapsed-panel-label" aria-hidden="true">Thuộc tính</div>
        <div v-else class="property-content">
          <p class="property-kicker">{{ selectedModule.label }} · {{ INSPECTOR_TAB_LABEL_MAP[activeTab] }}</p>

          <template v-if="activeTab === 'brand'">
            <label class="property-field">
              <span>Tên phòng khám (Tiêu đề trang)</span>
              <input v-model="brandDraft.clinicTitle" type="text" />
            </label>
            <label class="property-field">
              <span>Mô tả SEO</span>
              <textarea v-model="brandDraft.seoDescription" rows="2" placeholder="Mô tả ngắn hiển thị trên công cụ tìm kiếm..." />
            </label>
            <label class="property-field">
              <span>Màu thương hiệu chính</span>
              <div class="color-edit-row">
                <input v-model="brandDraft.primaryColor" type="color" class="color-picker" />
                <input v-model="brandDraft.primaryColor" type="text" />
              </div>
            </label>
            <label class="property-field">
              <span>Màu nhấn phụ</span>
              <div class="color-edit-row">
                <input v-model="brandDraft.secondaryColor" type="color" class="color-picker" />
                <input v-model="brandDraft.secondaryColor" type="text" />
              </div>
            </label>
            <label class="property-field">
              <span>Đường dẫn Logo</span>
              <input v-model="brandDraft.logoUrl" type="text" placeholder="/assets/logo.svg" />
            </label>
          </template>

          <template v-else-if="activeTab === 'content'">
            <label class="property-field">
              <span>Tên khối hiển thị</span>
              <input v-model="selectedModule.label" type="text" />
            </label>
            <label class="property-field">
              <span>Tiêu đề chính</span>
              <textarea v-model="selectedModule.content.title" rows="2" />
            </label>
            <label class="property-field">
              <span>Mô tả phụ</span>
              <textarea v-model="selectedModule.content.subtitle" rows="3" />
            </label>
            <label class="property-field">
              <span>Nhãn nút hành động (CTA)</span>
              <input v-model="selectedModule.content.ctaLabel" type="text" />
            </label>
            <label class="property-field">
              <span>Đường dẫn nút hành động</span>
              <input v-model="selectedModule.content.ctaUrl" type="text" />
            </label>
            <label v-if="selectedModule.id === 'hero' || selectedModule.id === 'intro'" class="property-field">
              <span>Nhãn nổi bật</span>
              <input v-model="selectedModule.content.badgeText" type="text" />
            </label>
            <label v-if="selectedModule.id === 'hero' || selectedModule.id === 'intro'" class="property-field">
              <span>Mô tả hình ảnh (hỗ trợ tiếp cận)</span>
              <input v-model="selectedModule.content.imageAlt" type="text" />
            </label>
          </template>

          <template v-else-if="activeTab === 'layout'">
            <label class="property-field">
              <span>Chiều rộng nội dung tối đa</span>
              <input v-model="selectedModule.content.layoutMaxWidth" type="text" />
            </label>
            <label class="property-field">
              <span>Khoảng đệm khối</span>
              <input v-model="selectedModule.content.layoutPadding" type="text" />
            </label>
            <label class="property-field">
              <span>Bố cục cột</span>
              <input v-model="selectedModule.content.layoutColumns" type="text" />
            </label>
            <div class="property-field">
              <span>Xếp dọc trên điện thoại</span>
              <button
                type="button"
                class="toggle-field"
                @click="toggleSectionFieldFlag('stackOnMobile')"
              >
                <span>{{ selectedModule.content.stackOnMobile === "Off" || selectedModule.content.stackOnMobile === "Tắt" ? "Tắt" : "Bật" }}</span>
                <i :class="{ 'is-on': selectedModule.content.stackOnMobile !== 'Off' && selectedModule.content.stackOnMobile !== 'Tắt' }" aria-hidden="true"></i>
              </button>
            </div>
          </template>

          <template v-else>
            <label class="property-field">
              <span>Đường dẫn neo (#anchor)</span>
              <input v-model="selectedModule.content.anchorUrl" type="text" />
            </label>
            <label class="property-field">
              <span>Sự kiện thống kê</span>
              <input v-model="selectedModule.content.analyticsEvent" type="text" />
            </label>
            <label class="property-field">
              <span>Ghi chú cấu hình nâng cao</span>
              <textarea v-model="selectedModule.content.customNote" rows="2" placeholder="Ghi chú nội bộ cho đội vận hành..." />
            </label>
            <div class="property-field">
              <span>Cho phép công cụ tìm kiếm lập chỉ mục</span>
              <button
                type="button"
                class="toggle-field"
                @click="toggleSectionFieldFlag('searchIndexing')"
              >
                <span>{{ selectedModule.content.searchIndexing === "Hidden" || selectedModule.content.searchIndexing === "Ẩn" ? "Ẩn" : "Cho phép" }}</span>
                <i :class="{ 'is-on': selectedModule.content.searchIndexing !== 'Hidden' && selectedModule.content.searchIndexing !== 'Ẩn' }" aria-hidden="true"></i>
              </button>
            </div>
          </template>
        </div>
      </aside>
    </div>

    <footer class="builder-footer">
      <span role="status" aria-live="polite">
        <i aria-hidden="true"></i>
        {{ builderActionStatus || 'Chỉnh sửa nội dung từng khối ở bảng thuộc tính bên phải, sau đó bấm "Lưu nháp" hoặc "Xuất bản".' }}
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
  grid-template-rows: auto auto auto minmax(0, 1fr) 36px;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
}

/* Thanh điều hướng quản trị cố định chống mất menu */
.builder-admin-bar {
  position: sticky;
  top: 0;
  z-index: 45;
  min-height: 52px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 8px 16px;
  background: #0F172A;
  color: #F8FAFC;
  border-bottom: 1px solid rgba(148, 163, 184, 0.2);
}

.builder-admin-bar__left,
.builder-admin-bar__right {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
}

.admin-back-btn {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid rgba(45, 212, 191, 0.45);
  border-radius: 9px;
  padding: 0 12px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 12.5px;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.admin-back-btn:hover {
  background: #0F766E;
}

.bar-divider {
  width: 1px;
  height: 20px;
  background: rgba(148, 163, 184, 0.28);
}

.builder-breadcrumb {
  margin: 0;
  padding: 0;
  list-style: none;
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  min-width: 0;
}

.builder-breadcrumb a {
  color: #94A3B8;
  font-weight: 500;
}

.builder-breadcrumb a:hover {
  color: #FFFFFF;
}

.crumb-sep {
  display: inline-flex;
  color: #64748B;
}

.builder-breadcrumb li[aria-current="page"] {
  color: #FFFFFF;
  font-weight: 700;
  white-space: nowrap;
}

.admin-drawer-btn,
.admin-external-btn {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid rgba(148, 163, 184, 0.28);
  border-radius: 9px;
  padding: 0 12px;
  background: rgba(255, 255, 255, 0.08);
  color: #F8FAFC;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.admin-drawer-btn:hover,
.admin-external-btn:hover {
  background: rgba(255, 255, 255, 0.16);
}

.admin-external-btn {
  border-color: rgba(45, 212, 191, 0.35);
  color: #5EEAD4;
}

/* Ngăn kéo Menu Quản trị */
.drawer-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  background: rgba(15, 23, 42, 0.56);
  backdrop-filter: blur(2px);
}

.admin-drawer {
  position: fixed;
  inset: 0 auto 0 0;
  z-index: 70;
  width: min(290px, 86vw);
  display: flex;
  flex-direction: column;
  background: #0F172A;
  color: #F8FAFC;
  box-shadow: 0 20px 50px rgba(15, 23, 42, 0.45);
  transform: translateX(-100%);
  transition: transform 200ms cubic-bezier(0.2, 0, 0, 1);
  overflow-y: auto;
}

.admin-drawer.is-open {
  transform: translateX(0);
}

.admin-drawer__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px;
  border-bottom: 1px solid rgba(148, 163, 184, 0.18);
}

.drawer-brand {
  display: flex;
  align-items: center;
  gap: 10px;
}

.drawer-brand__mark {
  width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #0D9488;
  color: #FFFFFF;
}

.drawer-close-btn {
  width: 32px;
  height: 32px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.08);
  color: #E2E8F0;
  cursor: pointer;
}

.admin-drawer__nav {
  display: grid;
  gap: 14px;
  padding: 14px;
}

.drawer-group {
  display: grid;
  gap: 3px;
}

.drawer-group__title {
  margin: 0 0 4px;
  padding: 0 10px;
  color: #64748B;
  font-size: 10.5px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.drawer-link {
  min-height: 36px;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 8px;
  padding: 0 10px;
  color: #CBD5E1;
  font-size: 13px;
  font-weight: 500;
}

.drawer-link:hover {
  background: rgba(255, 255, 255, 0.08);
  color: #FFFFFF;
}

.drawer-link.router-link-active {
  background: #0D9488;
  color: #FFFFFF;
  font-weight: 700;
}

/* Thanh công cụ Builder */
.builder-topbar {
  min-width: 0;
  min-height: 58px;
  display: grid;
  grid-template-columns: minmax(220px, auto) minmax(0, 1fr) auto;
  align-items: center;
  gap: 14px;
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  padding: 8px 16px;
  background: var(--color-surface-elevated, #FFFFFF);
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
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 10px;
  padding: 6px 10px;
  background: #F8FAFC;
  color: var(--color-text-primary, #0F172A);
}

.tenant-icon {
  color: #0D9488;
  flex: 0 0 auto;
}

.tenant-switcher strong {
  max-width: 210px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 700;
}

.builder-topbar__center {
  justify-content: center;
  gap: 12px;
}

.breakpoint-switcher,
.zoom-switcher {
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 10px;
  padding: 3px;
  background: #F1F5F9;
}

.breakpoint-switcher button,
.zoom-switcher button {
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 12px;
  background: transparent;
  color: var(--color-text-secondary, #475569);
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
  background: #FFFFFF;
  color: #0F766E;
  font-weight: 700;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.08);
}

.builder-actions {
  gap: 8px;
  flex-wrap: wrap;
}

.draft-pill {
  gap: 6px;
  border-radius: 999px;
  padding: 5px 11px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.draft-pill i,
.builder-footer i {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  background: #0D9488;
}

.secondary-action,
.primary-action {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border-radius: 9px;
  padding: 0 14px;
  font-size: 12.5px;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease;
}

.secondary-action {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.secondary-action:hover:not(:disabled) {
  background: #F8FAFC;
  border-color: #94A3B8;
}

.primary-action {
  border: 0;
  background: #0D9488;
  color: #FFFFFF;
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.25);
}

.primary-action:hover:not(:disabled) {
  background: #0F766E;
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
  border-bottom: 1px solid #FDE68A;
  padding: 10px 16px;
  background: #FFFBEB;
}

.builder-conflict-banner__icon {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #F59E0B;
  color: #FFFFFF;
  font-weight: 800;
}

.builder-conflict-banner button {
  min-height: 32px;
  border: 1px solid #D97706;
  border-radius: 8px;
  padding: 0 12px;
  background: #FFFFFF;
  color: #B45309;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.builder-error-banner {
  margin: 0;
  padding: 10px 16px;
  background: #FEF2F2;
  color: #DC2626;
  font-size: 12.5px;
  font-weight: 600;
  border-bottom: 1px solid #FECACA;
}

.builder-body {
  min-width: 0;
  min-height: 0;
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr) 330px;
  overflow: hidden;
  transition: grid-template-columns 180ms ease;
}

.builder-body.is-section-rail-collapsed {
  grid-template-columns: 48px minmax(0, 1fr) 330px;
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
  background: #FFFFFF;
}

.section-rail {
  border-right: 1px solid #E2E8F0;
  padding: 14px;
}

.section-rail header {
  min-height: 44px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-bottom: 10px;
  border-bottom: 1px solid #F1F5F9;
  margin-bottom: 10px;
}

.section-rail h2,
.preview-page h2,
.property-kicker {
  margin: 0;
}

.section-rail h2 {
  font-size: 14px;
  font-weight: 700;
}

.add-section-btn {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px solid #99F6E4;
  border-radius: 8px;
  padding: 0 10px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.panel-collapse-button {
  width: 30px;
  min-width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border: 1px solid #E2E8F0;
  border-radius: 7px;
  background: #F8FAFC;
  color: #475569;
  cursor: pointer;
}

.collapsed-panel-label {
  writing-mode: vertical-rl;
  transform: rotate(180deg);
  margin: 14px auto 0;
  color: #64748B;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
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
  gap: 6px;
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
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 8px 10px;
  background: #FFFFFF;
  color: #0F172A;
  cursor: grab;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.section-row:hover {
  border-color: #CBD5E1;
  background: #F8FAFC;
}

.section-row.is-hidden-section {
  opacity: 0.55;
}

.section-select-button {
  width: 100%;
  min-width: 0;
  overflow: hidden;
  border: 0;
  padding: 0;
  background: transparent;
  color: inherit;
  text-align: left;
  cursor: pointer;
}

.section-row.is-selected {
  border-color: #0D9488;
  background: #F0FDFA;
}

.section-icon {
  color: #0D9488;
}

.section-row strong {
  display: block;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 600;
}

.drag-handle,
.visibility-toggle-button,
.section-kebab__trigger {
  color: #64748B;
}

.visibility-toggle-button,
.section-kebab__trigger {
  width: 26px;
  height: 26px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  padding: 0;
  background: transparent;
  cursor: pointer;
}

.visibility-toggle-button:hover,
.section-kebab__trigger:hover {
  background: rgba(15, 23, 42, 0.06);
  color: #0F172A;
}

.section-kebab {
  position: relative;
  display: grid;
  place-items: center;
}

.section-kebab__menu {
  position: absolute;
  z-index: 10;
  top: 28px;
  right: 0;
  width: 146px;
  display: grid;
  gap: 4px;
  border: 1px solid #E2E8F0;
  border-radius: 10px;
  padding: 6px;
  background: #FFFFFF;
  box-shadow: 0 10px 24px rgba(15, 23, 42, 0.12);
}

.section-kebab__menu button {
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 10px;
  background: transparent;
  color: #0F172A;
  font-size: 12px;
  font-weight: 600;
  text-align: left;
  cursor: pointer;
}

.section-kebab__menu button:hover:not(:disabled) {
  background: #F1F5F9;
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
  padding: 20px 24px;
  background: #F1F5F9;
}

.canvas-stage__toolbar {
  width: min(840px, 100%);
  justify-content: space-between;
  gap: 16px;
}

.canvas-stage__toolbar span {
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
}

.zoom-switcher {
  background: #FFFFFF;
}

.zoom-switcher button {
  min-height: 26px;
  padding: 0 10px;
  font-size: 11.5px;
}

.preview-viewport {
  max-width: 100%;
  overflow: visible;
}

.preview-page {
  min-height: 1180px;
  position: relative;
  overflow: hidden;
  border-radius: 12px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 14px 36px rgba(15, 23, 42, 0.08);
  transform-origin: top center;
}

.preview-loading {
  padding: 40px;
  text-align: center;
  color: #64748B;
  font-size: 13px;
}

.preview-page__nav {
  min-height: 56px;
  justify-content: space-between;
  gap: 16px;
  border-bottom: 1px solid #E2E8F0;
  padding: 0 28px;
}

.preview-brand-name {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: #0F172A;
  font-size: 14px;
}

.preview-brand-name svg {
  color: var(--builder-preview-primary, #0D9488);
}

.preview-page__nav button {
  border: 0;
  border-radius: 999px;
  padding: 8px 16px;
  background: var(--builder-preview-primary, #0D9488);
  color: #FFFFFF;
  font-size: 12px;
  font-weight: 700;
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
  gap: 14px;
  padding: 48px;
  background: linear-gradient(135deg, #F0FDFA 0%, #F8FAFC 100%);
}

.preview-hero.is-selected,
.preview-services.is-selected,
.preview-generic.is-selected {
  border-color: var(--builder-preview-primary, #0D9488);
}

.time-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border-radius: 999px;
  padding: 5px 12px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11px;
  font-weight: 700;
}

.preview-hero h2 {
  max-width: 620px;
  color: #0F172A;
  font-size: 30px;
  line-height: 38px;
}

.preview-hero p,
.preview-sub,
.preview-generic p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 22px;
}

.preview-hero button {
  border: 0;
  border-radius: 999px;
  padding: 11px 22px;
  background: var(--builder-preview-primary, #0D9488);
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
}

.preview-services,
.preview-generic {
  display: grid;
  gap: 12px;
  padding: 32px 48px;
}

.preview-generic small {
  color: var(--builder-preview-primary, #0D9488);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.preview-service-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-service-grid article {
  min-height: 82px;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #FFFFFF;
}

.preview-service-icon {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 9px;
  background: #F0FDFA;
  color: #0D9488;
  flex: 0 0 auto;
}

.property-panel {
  border-left: 1px solid #E2E8F0;
}

.property-panel__header {
  min-height: 48px;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  padding-right: 8px;
  border-bottom: 1px solid #E2E8F0;
}

.property-tabs {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.property-tabs button {
  min-height: 48px;
  border: 0;
  border-bottom: 2px solid transparent;
  padding: 0 4px;
  background: transparent;
  color: #64748B;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
}

.property-tabs button.is-active {
  border-color: #0D9488;
  color: #0F766E;
  font-weight: 700;
}

.property-content {
  display: grid;
  gap: 14px;
  padding: 16px;
}

.property-kicker {
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.property-field {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.property-field > span,
.toggle-field span {
  color: #0F172A;
  font-size: 12px;
  font-weight: 600;
}

.property-field input,
.property-field textarea,
.toggle-field {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #CBD5E1;
  border-radius: 9px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13px;
}

.property-field input {
  min-height: 38px;
  padding: 0 12px;
}

.property-field textarea {
  padding: 9px 12px;
  line-height: 19px;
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
  height: 38px;
  cursor: pointer;
}

.toggle-field {
  min-height: 38px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
  cursor: pointer;
}

.toggle-field i {
  width: 34px;
  height: 19px;
  border-radius: 999px;
  background: #CBD5E1;
}

.toggle-field i.is-on {
  background: #0D9488;
}

.builder-footer {
  justify-content: space-between;
  gap: 16px;
  border-top: 1px solid #E2E8F0;
  padding: 0 16px;
  background: #FFFFFF;
}

.builder-footer span {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.builder-footer strong {
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

@media (max-width: 1180px) {
  .builder-admin-bar {
    flex-wrap: wrap;
  }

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
    border-top: 1px solid #E2E8F0;
  }
}

@media (max-width: 640px) {
  .builder-breadcrumb,
  .bar-divider {
    display: none;
  }
}
</style>
