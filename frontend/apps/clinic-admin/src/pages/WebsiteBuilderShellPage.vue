<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, type Component } from "vue";
import { RouterLink, useRouter } from "vue-router";
import {
  Activity,
  AlertTriangle,
  ArrowLeft,
  ArrowRight,
  Baby,
  BarChart3,
  BookOpen,
  Building2,
  CalendarCheck,
  ChevronDown,
  ChevronRight,
  Clock,
  ExternalLink,
  Eye,
  EyeOff,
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
  Phone,
  Plus,
  Rocket,
  Save,
  Smartphone,
  Sparkles,
  Star,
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
import WebsiteBuilderPublishDialog from "../components/WebsiteBuilderPublishDialog.vue";
import {
  builderBreakpoints,
  builderZoomLevels,
  createBuilderShellLayoutState,
  getMovedBuilderSectionIds,
  toggleBuilderShellPanel,
  type BuilderBreakpointId,
  type BuilderInspectorTabId,
  type BuilderSectionId
} from "../components/websiteBuilderShellModel";
import {
  buildMedicalLogoCrestDataUri,
  isDisplayableImageUrl
} from "../components/websiteMedicalAssets";
import { clinicApiContext } from "../services/clinicApiContext";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type EditableModule = {
  id: string;
  label: string;
  isVisible: boolean;
  componentType: string;
  content: Record<string, string>;
};

type MobileBuilderPane = "sections" | "preview" | "properties";

const router = useRouter();
const adminMenuOpen = ref(false);
const publishDialogOpen = ref(false);
const logoLoadFailed = ref(false);
const isCompactViewport = ref(false);
const mobileBuilderPane = ref<MobileBuilderPane>("preview");

const ORDERED_INSPECTOR_TABS: readonly { id: BuilderInspectorTabId; label: string }[] = [
  { id: "content", label: "Nội dung" },
  { id: "brand", label: "Thương hiệu" },
  { id: "layout", label: "Bố cục" },
  { id: "advanced", label: "Nâng cao" }
] as const;

const CANONICAL_BUILDER_SECTIONS: readonly {
  id: string;
  aliases: readonly string[];
  label: string;
  componentType: string;
  defaultVisible: boolean;
}[] = [
  {
    id: "hero",
    aliases: ["hero", "intro", "hero-primary", "banner"],
    label: "Trang đầu & Giới thiệu",
    componentType: "HeroPrimary",
    defaultVisible: true
  },
  {
    id: "services",
    aliases: ["services", "specialties", "featured-services"],
    label: "Dịch vụ nổi bật",
    componentType: "ServicesGrid",
    defaultVisible: true
  },
  {
    id: "doctors",
    aliases: ["doctors", "doctor-team", "staff"],
    label: "Đội ngũ bác sĩ",
    componentType: "DoctorsShowcase",
    defaultVisible: true
  },
  {
    id: "stats",
    aliases: ["stats", "highlights", "metrics", "clinic-stats"],
    label: "Chỉ số nổi bật",
    componentType: "StatsStrip",
    defaultVisible: true
  },
  {
    id: "testimonials",
    aliases: ["testimonials", "reviews", "patient-reviews"],
    label: "Cảm nhận bệnh nhân",
    componentType: "PatientReviews",
    defaultVisible: true
  },
  {
    id: "booking-banner",
    aliases: [
      "booking-banner",
      "quick-booking",
      "quick_booking",
      "booking_banner",
      "booking",
      "booking-cta",
      "cta",
      "cta-banner",
      "appointment"
    ],
    label: "Đặt lịch nhanh",
    componentType: "QuickBookingBanner",
    defaultVisible: true
  },
  {
    id: "faq",
    aliases: ["faq", "faqs", "questions"],
    label: "Câu hỏi thường gặp",
    componentType: "FaqAccordion",
    defaultVisible: true
  },
  {
    id: "articles",
    aliases: ["articles", "blog", "health-articles", "news"],
    label: "Kiến thức sức khỏe",
    componentType: "ArticlesGrid",
    defaultVisible: true
  },
  {
    id: "footer",
    aliases: ["footer", "contact", "contact-map", "clinic-contact"],
    label: "Liên hệ & Chỉ đường",
    componentType: "ClinicContactFooter",
    defaultVisible: true
  }
];

const SECTION_ICON_MAP: Record<string, Component> = {
  hero: Sparkles,
  intro: Sparkles,
  slider: Images,
  specialties: Stethoscope,
  services: Stethoscope,
  doctors: UserRoundCheck,
  stats: BarChart3,
  highlights: BarChart3,
  metrics: BarChart3,
  testimonials: MessageSquareQuote,
  reviews: MessageSquareQuote,
  "booking-banner": CalendarCheck,
  "quick-booking": CalendarCheck,
  booking: CalendarCheck,
  articles: BookOpen,
  blog: BookOpen,
  faq: HelpCircle,
  footer: MapPin,
  contact: MapPin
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
  content: "Nội dung",
  brand: "Thương hiệu",
  layout: "Bố cục",
  advanced: "Nâng cao"
};

const PREVIEW_SERVICES = [
  { name: "Khám tổng quát chuyên sâu", price: "350.000 ₫", duration: "30 phút", icon: Stethoscope },
  { name: "Tầm soát Tim mạch & ECG", price: "480.000 ₫", duration: "45 phút", icon: HeartPulse },
  { name: "Khám Nhi khoa & Dinh dưỡng", price: "300.000 ₫", duration: "25 phút", icon: Baby }
] as const;

const PREVIEW_DOCTORS = [
  { initials: "MA", degree: "BS.CKII", name: "Nguyễn Minh Anh", specialty: "Nội tổng quát · 14 năm KN" },
  { initials: "QH", degree: "ThS.BS", name: "Trần Quốc Hưng", specialty: "Tim mạch · 11 năm KN" },
  { initials: "TL", degree: "BS.CKI", name: "Lê Thảo Linh", specialty: "Nhi khoa · 9 năm KN" }
] as const;

const PREVIEW_STATS = [
  { value: "15+", label: "Năm hoạt động y khoa" },
  { value: "28", label: "Bác sĩ chuyên khoa" },
  { value: "98%", label: "Bệnh nhân hài lòng" }
] as const;

const PREVIEW_REVIEWS = [
  {
    quote: "Đặt lịch trước nên đến nơi được vào khám ngay, bác sĩ giải thích kết quả xét nghiệm rất cặn kẽ.",
    author: "Chị Nguyễn Thu Hà",
    visit: "Khám tổng quát · Tháng 11/2026"
  },
  {
    quote: "Phòng khám sạch sẽ, bảng giá niêm yết minh bạch và xem lại đơn thuốc ngay trên sổ khám điện tử.",
    author: "Anh Phạm Gia Bảo",
    visit: "Khám Tim mạch · Tháng 11/2026"
  }
] as const;

const PREVIEW_FAQS = [
  "Đặt lịch khám trực tuyến có cần tạo tài khoản trước không?",
  "Phòng khám có hỗ trợ thanh toán bảo hiểm y tế hoặc bảo lãnh viện phí không?",
  "Sau khi khám bao lâu thì tôi xem được kết quả xét nghiệm trực tuyến?"
] as const;

const PREVIEW_ARTICLES = [
  { tag: "Phòng ngừa", title: "5 chỉ số cần theo dõi khi khám sức khỏe định kỳ hằng năm", readTime: "4 phút đọc" },
  { tag: "Tim mạch", title: "Hướng dẫn đo huyết áp tại nhà đúng chuẩn bác sĩ khuyên dùng", readTime: "5 phút đọc" }
] as const;

const DEFAULT_SECTION_CONTENT: Record<string, Record<string, string>> = {
  hero: {
    title: "Chăm sóc sức khỏe chuẩn y khoa cho cả gia đình",
    subtitle: "Đội ngũ bác sĩ chuyên khoa tận tâm, minh bạch chi phí và đặt lịch khám nhanh chỉ trong 60 giây.",
    ctaLabel: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    badgeText: "Sớm nhất hôm nay 14:30",
    imageAlt: "Bác sĩ tư vấn cho bệnh nhân tại phòng khám",
    layoutMaxWidth: "1180px",
    layoutPadding: "56px trên · 48px hai bên",
    layoutColumns: "2 cột trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#hero",
    analyticsEvent: "hero_booking_click",
    searchIndexing: "Cho phép"
  },
  services: {
    title: "Dịch vụ chuyên khoa nổi bật",
    subtitle: "Quy trình thăm khám chuẩn y khoa, công khai bảng giá trước khi thực hiện.",
    ctaLabel: "Xem tất cả dịch vụ",
    ctaUrl: "/services",
    layoutMaxWidth: "1180px",
    layoutPadding: "48px trên · 40px hai bên",
    layoutColumns: "3 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#services",
    analyticsEvent: "services_view",
    searchIndexing: "Cho phép"
  },
  doctors: {
    title: "Đội ngũ bác sĩ phụ trách",
    subtitle: "Bác sĩ chuyên khoa nhiều năm kinh nghiệm, cập nhật lịch trống theo thời gian thực.",
    ctaLabel: "Xem tất cả bác sĩ",
    ctaUrl: "/doctors",
    layoutMaxWidth: "1180px",
    layoutPadding: "48px trên · 40px hai bên",
    layoutColumns: "3 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#doctors",
    analyticsEvent: "doctors_view",
    searchIndexing: "Cho phép"
  },
  stats: {
    title: "Chỉ số tin cậy tại phòng khám",
    subtitle: "Đồng hành chăm sóc sức khỏe bền vững cùng hàng nghìn gia đình mỗi năm.",
    ctaLabel: "Tìm hiểu thêm",
    ctaUrl: "/about",
    layoutMaxWidth: "1180px",
    layoutPadding: "36px trên · 40px hai bên",
    layoutColumns: "3 chỉ số ngang",
    stackOnMobile: "Bật",
    anchorUrl: "#stats",
    analyticsEvent: "stats_view",
    searchIndexing: "Cho phép"
  },
  testimonials: {
    title: "Cảm nhận từ bệnh nhân đã thăm khám",
    subtitle: "Đánh giá thực tế từ khách hàng sử dụng dịch vụ tại Phòng Khám Chuyên Khoa Mắt Ánh Sáng.",
    ctaLabel: "Xem thêm đánh giá",
    ctaUrl: "/about",
    layoutMaxWidth: "1180px",
    layoutPadding: "44px trên · 40px hai bên",
    layoutColumns: "2 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#testimonials",
    analyticsEvent: "reviews_view",
    searchIndexing: "Cho phép"
  },
  "booking-banner": {
    title: "Đặt lịch khám nhanh — Không cần đăng ký tài khoản",
    subtitle: "Chọn chuyên khoa, bác sĩ và khung giờ phù hợp để nhận mã xác nhận lịch hẹn tức thì.",
    ctaLabel: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    layoutMaxWidth: "1180px",
    layoutPadding: "40px trên · 40px hai bên",
    layoutColumns: "1 khối nổi bật",
    stackOnMobile: "Bật",
    anchorUrl: "#quick-booking",
    analyticsEvent: "quick_booking_click",
    searchIndexing: "Cho phép"
  },
  faq: {
    title: "Câu hỏi thường gặp",
    subtitle: "Giải đáp nhanh về quy trình đặt lịch, bảo hiểm và tra cứu hồ sơ khám bệnh.",
    ctaLabel: "Xem tất cả câu hỏi",
    ctaUrl: "/faq",
    layoutMaxWidth: "1180px",
    layoutPadding: "44px trên · 40px hai bên",
    layoutColumns: "1 cột mở rộng",
    stackOnMobile: "Bật",
    anchorUrl: "#faq",
    analyticsEvent: "faq_view",
    searchIndexing: "Cho phép"
  },
  articles: {
    title: "Kiến thức sức khỏe từ bác sĩ",
    subtitle: "Hướng dẫn phòng ngừa bệnh lý và chăm sóc sức khỏe chủ động dễ áp dụng mỗi ngày.",
    ctaLabel: "Đọc thêm bài viết",
    ctaUrl: "/blog",
    layoutMaxWidth: "1180px",
    layoutPadding: "44px trên · 40px hai bên",
    layoutColumns: "2 thẻ trên máy tính",
    stackOnMobile: "Bật",
    anchorUrl: "#articles",
    analyticsEvent: "articles_view",
    searchIndexing: "Cho phép"
  },
  footer: {
    title: "Liên hệ & Chỉ đường đến phòng khám",
    subtitle: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh · Mở cửa 07:30 – 20:00 (Thứ 2 – Chủ nhật)",
    ctaLabel: "Gọi tổng đài 1900 8668",
    ctaUrl: "/contact",
    layoutMaxWidth: "1180px",
    layoutPadding: "40px trên · 40px hai bên",
    layoutColumns: "2 cột thông tin",
    stackOnMobile: "Bật",
    anchorUrl: "#contact",
    analyticsEvent: "contact_view",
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
  clinicTitle: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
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
const sourceLabel = computed(() => {
  if (isCompactViewport.value) {
    return dataSource.value === "api" ? "Trực tuyến" : "Cục bộ";
  }
  return dataSource.value === "api" ? "Đồng bộ trực tuyến" : "Chế độ xem cục bộ";
});
const sourceTone = computed(() => (dataSource.value === "api" ? "success" : "info"));

const zoomScale = computed(() => {
  if (isCompactViewport.value || activeZoom.value === "Fit") {
    return 1;
  }
  return Number.parseInt(activeZoom.value, 10) / 100;
});

const selectedModule = computed<EditableModule>(
  () =>
    modules.value.find((item) => item.id === selectedSectionId.value) ??
    modules.value[0] ?? {
      id: "hero",
      label: "Trang đầu & Giới thiệu",
      isVisible: true,
      componentType: "HeroPrimary",
      content: { ...DEFAULT_SECTION_CONTENT.hero }
    }
);

const previewLogoSrc = computed(() => {
  if (!logoLoadFailed.value && isDisplayableImageUrl(brandDraft.value.logoUrl)) {
    return brandDraft.value.logoUrl.trim();
  }
  return buildMedicalLogoCrestDataUri(
    "heart",
    brandDraft.value.primaryColor || "#0D9488",
    "light",
    brandDraft.value.clinicTitle || "Phòng Khám Chuyên Khoa Mắt Ánh Sáng"
  );
});

const activePreviewCanvas = computed(() => previewCanvasConfig[activeBreakpoint.value]);
const isMobilePreviewLayout = computed(() => isCompactViewport.value || activeBreakpoint.value === "mobile");

const previewViewportStyle = computed(() => {
  if (isCompactViewport.value) {
    return {
      width: "100%",
      maxWidth: "100%",
      minHeight: "auto"
    };
  }
  return {
    width: activeZoom.value === "Fit" ? "min(100%, 840px)" : `${activePreviewCanvas.value.width * zoomScale.value}px`,
    minHeight:
      activeZoom.value === "Fit"
        ? `${activePreviewCanvas.value.minHeight}px`
        : `${activePreviewCanvas.value.minHeight * zoomScale.value}px`
  };
});

const previewPageStyle = computed(() => {
  const vars = {
    "--builder-preview-primary": brandDraft.value.primaryColor || "#0D9488",
    "--builder-preview-accent": brandDraft.value.secondaryColor || "#14B8A6"
  };

  if (isCompactViewport.value) {
    return {
      width: "100%",
      maxWidth: "100%",
      minWidth: "0",
      transform: "none",
      ...vars
    };
  }

  return {
    width: activeZoom.value === "Fit" ? "100%" : `${activePreviewCanvas.value.width}px`,
    minHeight: `${activePreviewCanvas.value.minHeight}px`,
    transform: activeZoom.value === "Fit" ? "none" : `scale(${zoomScale.value})`,
    ...vars
  };
});

const isSectionRailCollapsed = computed(() => !isCompactViewport.value && layoutState.value.isSectionRailCollapsed);
const isPropertyPanelCollapsed = computed(() => !isCompactViewport.value && layoutState.value.isPropertyPanelCollapsed);

function normalizeSectionLabel(label: string): string {
  return label
    .trim()
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/đ/g, "d")
    .replace(/\s+/g, " ");
}

function resolveCanonicalSpec(sectionId: string, label?: string) {
  const loweredKey = sectionId.trim().toLowerCase();
  const byKey = CANONICAL_BUILDER_SECTIONS.find(
    (sec) => sec.id === loweredKey || sec.aliases.includes(loweredKey)
  );
  if (byKey) {
    return byKey;
  }
  if (label) {
    const normalized = normalizeSectionLabel(label);
    return CANONICAL_BUILDER_SECTIONS.find((sec) => normalizeSectionLabel(sec.label) === normalized);
  }
  return undefined;
}

function getSectionIcon(sectionId: string, label?: string): Component {
  const canonical = resolveCanonicalSpec(sectionId, label)?.id ?? sectionId;
  return SECTION_ICON_MAP[canonical] ?? SECTION_ICON_MAP[sectionId] ?? Layers;
}

function resolveCanonicalKey(sectionId: string, label?: string): string {
  return resolveCanonicalSpec(sectionId, label)?.id ?? sectionId;
}

function goBackToClinicAdmin() {
  void router.push("/dashboard");
}

function defaultContentFor(moduleKey: string, label: string): Record<string, string> {
  const canonical = resolveCanonicalKey(moduleKey);
  const preset = DEFAULT_SECTION_CONTENT[canonical];
  if (preset) {
    return { ...preset };
  }
  return {
    title: label,
    subtitle: `Nội dung tùy chỉnh cho khối ${label}.`,
    ctaLabel: "Tìm hiểu thêm",
    ctaUrl: "/booking",
    layoutMaxWidth: "1180px",
    layoutPadding: "44px trên · 40px hai bên",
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
  logoLoadFailed.value = false;

  brandDraft.value = {
    clinicTitle: settings.seoMeta.title || "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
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
    sectionByKey.set(resolveCanonicalKey(sec.sectionKey), sec);
  }

  const rawModules = [...settings.homepageModules].sort((a, b) => a.order - b.order);
  const hydrated: EditableModule[] = [];
  const seenCanonical = new Set<string>();
  const seenNormalizedLabels = new Set<string>();

  for (const mod of rawModules) {
    const canonicalSpec = resolveCanonicalSpec(mod.moduleKey, mod.label);
    const canonical = canonicalSpec?.id ?? mod.moduleKey;
    const cleanLabel = canonicalSpec ? canonicalSpec.label : mod.label;
    const normalizedLabel = normalizeSectionLabel(cleanLabel);

    if ((canonicalSpec && seenCanonical.has(canonical)) || seenNormalizedLabels.has(normalizedLabel)) {
      continue;
    }
    if (canonicalSpec) {
      seenCanonical.add(canonical);
    }
    seenNormalizedLabels.add(normalizedLabel);

    const existingSection = sectionByKey.get(mod.moduleKey) ?? sectionByKey.get(canonical);
    const defaults = defaultContentFor(canonical, cleanLabel);

    hydrated.push({
      id: mod.moduleKey,
      label: cleanLabel,
      isVisible: mod.isEnabled,
      componentType: existingSection?.componentType ?? canonicalSpec?.componentType ?? "ContentSection",
      content: {
        ...defaults,
        ...(existingSection?.content ?? {})
      }
    });
  }

  for (const canonicalSpec of CANONICAL_BUILDER_SECTIONS) {
    const normalizedLabel = normalizeSectionLabel(canonicalSpec.label);
    if (seenCanonical.has(canonicalSpec.id) || seenNormalizedLabels.has(normalizedLabel)) {
      continue;
    }
    seenCanonical.add(canonicalSpec.id);
    seenNormalizedLabels.add(normalizedLabel);
    const existingSection = sectionByKey.get(canonicalSpec.id);
    const defaults = defaultContentFor(canonicalSpec.id, canonicalSpec.label);
    hydrated.push({
      id: canonicalSpec.id,
      label: canonicalSpec.label,
      isVisible: canonicalSpec.defaultVisible,
      componentType: existingSection?.componentType ?? canonicalSpec.componentType,
      content: {
        ...defaults,
        ...(existingSection?.content ?? {})
      }
    });
  }

  modules.value = hydrated;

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

let compactMediaQuery: MediaQueryList | null = null;

function syncViewportMode(matches: boolean) {
  isCompactViewport.value = matches;
  if (matches) {
    activeBreakpoint.value = "mobile";
    activeZoom.value = "Fit";
  }
}

function handleViewportMediaChange(event: MediaQueryListEvent) {
  syncViewportMode(event.matches);
}

function handleGlobalKeydown(event: KeyboardEvent) {
  if (event.key === "Escape") {
    if (adminMenuOpen.value) {
      adminMenuOpen.value = false;
    }
    if (openSectionMenuId.value) {
      openSectionMenuId.value = null;
    }
  }
}

onMounted(() => {
  if (typeof window !== "undefined" && typeof window.matchMedia === "function") {
    compactMediaQuery = window.matchMedia("(max-width: 899px)");
    syncViewportMode(compactMediaQuery.matches);
    compactMediaQuery.addEventListener("change", handleViewportMediaChange);
  }
  window.addEventListener("keydown", handleGlobalKeydown);
  void loadBuilder();
});

onUnmounted(() => {
  if (compactMediaQuery) {
    compactMediaQuery.removeEventListener("change", handleViewportMediaChange);
  }
  window.removeEventListener("keydown", handleGlobalKeydown);
});

function selectSection(sectionId: string, openPropertiesOnMobile = false) {
  selectedSectionId.value = sectionId;
  activeTab.value = "content";
  if (isCompactViewport.value && openPropertiesOnMobile) {
    mobileBuilderPane.value = "properties";
  }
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
  if (isCompactViewport.value) {
    mobileBuilderPane.value = "properties";
  }
  builderActionStatus.value = `Đã thêm "${label}". Chỉnh nội dung ở bảng thuộc tính rồi bấm Lưu nháp hoặc Xuất bản.`;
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
      title: brandDraft.value.clinicTitle.trim() || "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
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
    builderActionStatus.value = `Đã lưu bản nháp lúc ${new Date().toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}.`;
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

function openPublishDialog() {
  publishDialogOpen.value = true;
}

function closePublishDialog() {
  publishDialogOpen.value = false;
}

async function confirmPublish() {
  publishDialogOpen.value = false;
  builderError.value = "";
  conflictMessage.value = "";
  publishing.value = true;
  try {
    await persistDraft("published");
    const published = await websiteSettingsClient.publishWebsite();
    publishVersionLabel.value = `Đang hiển thị · ${published.version}`;
    builderActionStatus.value = `Đã xuất bản phiên bản ${published.version} lên Website công khai lúc ${new Date(published.publishedAt || Date.now()).toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" })}.`;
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
    // Vẫn mở tab xem trước để kiểm tra giao diện thực tế
  }
  window.open(publicWebsitePreviewUrl, "_blank", "noopener,noreferrer");
  builderActionStatus.value = `Đã mở Website thực tế tại ${publicWebsitePreviewUrl}.`;
}
</script>

<template>
  <section class="builder-shell" aria-labelledby="builder-shell-title">
    <!-- Thanh điều hướng quản trị cố định chống kẹt màn hình -->
    <nav class="builder-admin-bar" aria-label="Điều hướng Quản trị Phòng khám">
      <div class="builder-admin-bar__row">
        <div class="builder-admin-bar__left">
          <button class="admin-back-btn" type="button" @click="goBackToClinicAdmin">
            <ArrowLeft :size="15" :stroke-width="2.2" aria-hidden="true" />
            <span class="label-full">Quay lại Quản trị Phòng khám</span>
            <span class="label-short">Quản trị</span>
          </button>

          <span class="bar-divider" aria-hidden="true"></span>

          <ol class="builder-breadcrumb builder-breadcrumb--desktop" aria-label="Đường dẫn trang">
            <li>
              <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
            </li>
            <li aria-hidden="true" class="crumb-sep">
              <ChevronRight :size="13" />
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
            <Menu :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Menu Quản trị</span>
          </button>

          <a
            class="admin-external-btn"
            :href="publicWebsitePreviewUrl"
            target="_blank"
            rel="noopener noreferrer"
          >
            <ExternalLink :size="14" :stroke-width="2" aria-hidden="true" />
            <span class="label-full">Xem Website thực tế</span>
            <span class="label-short">Xem Website</span>
          </a>
        </div>
      </div>

      <!-- Breadcrumb gọn luôn hiển thị trên Mobile 390px -->
      <ol class="builder-breadcrumb builder-breadcrumb--mobile" aria-label="Đường dẫn trang">
        <li>
          <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
        </li>
        <li aria-hidden="true" class="crumb-sep">
          <ChevronRight :size="12" />
        </li>
        <li aria-current="page">Thiết kế Website</li>
      </ol>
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
        <span class="tenant-title-group">
          <Building2 :size="15" class="tenant-icon" aria-hidden="true" />
          <strong>{{ brandDraft.clinicTitle }}</strong>
        </span>
        <span class="tenant-status-pills">
          <StatusPill :label="sourceLabel" :tone="sourceTone" />
          <span v-if="isCompactViewport" class="draft-pill draft-pill--compact" role="status">
            <i aria-hidden="true"></i>
            {{ publishVersionLabel }}
          </span>
        </span>
      </div>

      <div v-if="!isCompactViewport" class="builder-topbar__center" aria-label="Chế độ xem theo thiết bị">
        <div class="breakpoint-switcher" role="group" aria-label="Chọn kích thước màn hình xem trước">
          <button
            v-for="breakpoint in builderBreakpoints"
            :key="breakpoint.id"
            type="button"
            :class="{ 'is-active': activeBreakpoint === breakpoint.id }"
            @click="activeBreakpoint = breakpoint.id"
          >
            <component :is="BREAKPOINT_ICON_MAP[breakpoint.id]" :size="14" aria-hidden="true" />
            <span>{{ BREAKPOINT_LABEL_MAP[breakpoint.id] }}</span>
          </button>
        </div>
      </div>

      <div class="builder-actions">
        <span v-if="!isCompactViewport" class="draft-pill" role="status">
          <i aria-hidden="true"></i>
          {{ publishVersionLabel }}
        </span>
        <button class="secondary-action" type="button" :disabled="saving || publishing" @click="handleSaveDraft">
          <Save :size="14" aria-hidden="true" />
          <span>{{ saving ? "Đang lưu..." : "Lưu nháp" }}</span>
        </button>
        <button class="secondary-action secondary-action--preview" type="button" @click="handlePreview">
          <Eye :size="14" aria-hidden="true" />
          <span>Xem trước</span>
        </button>
        <button class="primary-action" type="button" :disabled="saving || publishing" @click="openPublishDialog">
          <Rocket :size="14" aria-hidden="true" />
          <span>{{ publishing ? "Đang xuất bản..." : "Xuất bản" }}</span>
        </button>
      </div>
    </header>

    <!-- Thanh chuyển vùng làm việc gọn trên Mobile / Tablet (< 900px) -->
    <div v-if="isCompactViewport" class="mobile-pane-tabs" role="tablist" aria-label="Vùng làm việc Thiết kế Website">
      <button
        type="button"
        role="tab"
        :aria-selected="mobileBuilderPane === 'sections'"
        :class="{ 'is-active': mobileBuilderPane === 'sections' }"
        @click="mobileBuilderPane = 'sections'"
      >
        Các khối ({{ modules.length }})
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="mobileBuilderPane === 'preview'"
        :class="{ 'is-active': mobileBuilderPane === 'preview' }"
        @click="mobileBuilderPane = 'preview'"
      >
        Xem trước
      </button>
      <button
        type="button"
        role="tab"
        :aria-selected="mobileBuilderPane === 'properties'"
        :class="{ 'is-active': mobileBuilderPane === 'properties' }"
        @click="mobileBuilderPane = 'properties'"
      >
        Thuộc tính
      </button>
    </div>

    <section v-if="conflictMessage" class="builder-conflict-banner" aria-label="Cảnh báo xung đột phiên bản">
      <span class="builder-conflict-banner__icon" aria-hidden="true">
        <AlertTriangle :size="16" />
      </span>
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
        'is-property-panel-collapsed': isPropertyPanelCollapsed,
        'is-compact-viewport': isCompactViewport
      }"
    >
      <!-- Cột trái: Danh sách khối nội dung (312px desktop) -->
      <aside
        v-show="!isCompactViewport || mobileBuilderPane === 'sections'"
        class="section-rail"
        :aria-label="isSectionRailCollapsed ? 'Danh sách khối nội dung đang thu gọn' : 'Danh sách khối nội dung'"
      >
        <header>
          <h2 id="builder-shell-title" :class="{ 'is-visually-hidden': isSectionRailCollapsed }">
            Khối nội dung
          </h2>
          <div class="section-rail__head-actions">
            <button v-if="!isSectionRailCollapsed" class="add-section-btn" type="button" @click="addCustomSection">
              <Plus :size="14" aria-hidden="true" />
              <span>Thêm khối</span>
            </button>
            <button
              v-if="!isCompactViewport"
              class="panel-collapse-button"
              type="button"
              :aria-label="isSectionRailCollapsed ? 'Mở rộng danh sách khối' : 'Thu gọn danh sách khối'"
              :aria-expanded="!isSectionRailCollapsed"
              @click="toggleSectionRail"
            >
              <PanelLeftOpen v-if="isSectionRailCollapsed" :size="16" />
              <PanelLeftClose v-else :size="16" />
            </button>
          </div>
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
              <GripVertical :size="13" />
            </span>
            <component :is="getSectionIcon(section.id, section.label)" :size="15" class="section-icon" aria-hidden="true" />
            <button class="section-select-button" type="button" @click="selectSection(section.id, true)">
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

      <!-- Cột giữa: Live Preview chuẩn Medical Teal -->
      <main
        v-show="!isCompactViewport || mobileBuilderPane === 'preview'"
        class="canvas-stage"
        aria-label="Khung xem trước trực tiếp"
      >
        <div class="canvas-stage__toolbar">
          <span v-if="isCompactViewport" class="canvas-compact-label">
            Xem trước bản Điện thoại · Vừa khung
          </span>
          <template v-else>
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
          </template>
        </div>

        <div
          class="preview-viewport"
          :class="{ 'is-fit': activeZoom === 'Fit' || isCompactViewport }"
          :style="previewViewportStyle"
        >
          <article
            class="preview-page"
            :class="{ 'preview-page--mobile': isMobilePreviewLayout }"
            :style="previewPageStyle"
            role="document"
            aria-label="Bản xem trước trang chủ"
          >
            <!-- Thanh điều hướng Website công khai -->
            <header class="preview-page__nav">
              <div class="preview-brand-wrap">
                <img
                  :src="previewLogoSrc"
                  :alt="brandDraft.clinicTitle"
                  class="preview-brand-logo"
                  @error="logoLoadFailed = true"
                />
              </div>

              <div v-if="!isMobilePreviewLayout" class="preview-nav-links" aria-hidden="true">
                <span>Dịch vụ</span>
                <span>Bác sĩ</span>
                <span>Bảng giá</span>
                <span>Liên hệ</span>
              </div>

              <button type="button" class="preview-nav-cta" @click="selectSection(modules[0]?.id ?? 'hero')">
                Đặt lịch khám
              </button>
            </header>

            <p v-if="loading" class="preview-loading">Đang đồng bộ cấu trúc trang chủ từ hệ thống...</p>

            <template v-else v-for="mod in modules" :key="mod.id">
              <!-- 1. Hero / Trang đầu & Giới thiệu -->
              <section
                v-if="mod.isVisible && (resolveCanonicalKey(mod.id, mod.label) === 'hero')"
                class="preview-section preview-hero"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>

                <span class="time-pill">
                  <Clock :size="12" aria-hidden="true" />
                  <span>{{ mod.content.badgeText || "Sớm nhất hôm nay 14:30" }}</span>
                </span>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
                <div class="preview-hero__actions">
                  <button type="button" class="preview-primary-btn">
                    <span>{{ mod.content.ctaLabel || "Đặt lịch khám ngay" }}</span>
                    <ArrowRight :size="14" aria-hidden="true" />
                  </button>
                  <div class="preview-trust-card">
                    <span class="trust-stars" aria-hidden="true">
                      <Star :size="13" fill="#F59E0B" color="#F59E0B" />
                    </span>
                    <strong>4.9</strong>
                    <span>· 12.500+ bệnh nhân</span>
                  </div>
                </div>
              </section>

              <!-- 2. Dịch vụ nổi bật -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'services'"
                class="preview-section preview-services"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-section-head">
                  <h2>{{ mod.content.title || mod.label }}</h2>
                  <p class="preview-sub">{{ mod.content.subtitle }}</p>
                </div>
                <div class="preview-service-grid">
                  <article v-for="service in PREVIEW_SERVICES" :key="service.name" class="preview-service-card">
                    <span class="preview-service-icon" aria-hidden="true">
                      <component :is="service.icon" :size="17" />
                    </span>
                    <div class="preview-service-meta">
                      <strong>{{ service.name }}</strong>
                      <div class="preview-service-price-row">
                        <span class="preview-price">{{ service.price }}</span>
                        <small>{{ service.duration }}</small>
                      </div>
                    </div>
                  </article>
                </div>
              </section>

              <!-- 3. Đội ngũ bác sĩ -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'doctors'"
                class="preview-section preview-doctors"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-section-head">
                  <h2>{{ mod.content.title || mod.label }}</h2>
                  <p class="preview-sub">{{ mod.content.subtitle }}</p>
                </div>
                <div class="preview-doctor-grid">
                  <article v-for="doc in PREVIEW_DOCTORS" :key="doc.name" class="preview-doctor-card">
                    <span class="preview-doctor-avatar" aria-hidden="true">{{ doc.initials }}</span>
                    <div class="preview-doctor-copy">
                      <span class="doctor-degree-badge">{{ doc.degree }}</span>
                      <strong>{{ doc.name }}</strong>
                      <small>{{ doc.specialty }}</small>
                    </div>
                  </article>
                </div>
              </section>

              <!-- 4. Chỉ số nổi bật -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'stats'"
                class="preview-section preview-stats"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-stats-grid">
                  <article v-for="stat in PREVIEW_STATS" :key="stat.label" class="preview-stat-tile">
                    <strong>{{ stat.value }}</strong>
                    <span>{{ stat.label }}</span>
                  </article>
                </div>
              </section>

              <!-- 5. Cảm nhận bệnh nhân -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'testimonials'"
                class="preview-section preview-reviews"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-section-head">
                  <h2>{{ mod.content.title || mod.label }}</h2>
                  <p class="preview-sub">{{ mod.content.subtitle }}</p>
                </div>
                <div class="preview-review-grid">
                  <article v-for="review in PREVIEW_REVIEWS" :key="review.author" class="preview-review-card">
                    <div class="review-stars" aria-label="Đánh giá 5 trên 5 sao">
                      <Star v-for="n in 5" :key="n" :size="12" fill="#F59E0B" color="#F59E0B" aria-hidden="true" />
                    </div>
                    <p>“{{ review.quote }}”</p>
                    <footer>
                      <strong>{{ review.author }}</strong>
                      <small>{{ review.visit }}</small>
                    </footer>
                  </article>
                </div>
              </section>

              <!-- 6. Đặt lịch nhanh -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'booking-banner'"
                class="preview-section preview-booking-banner"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill selected-section-pill--light">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="booking-banner-box">
                  <div class="booking-banner-copy">
                    <h2>{{ mod.content.title || mod.label }}</h2>
                    <p>{{ mod.content.subtitle }}</p>
                  </div>
                  <button type="button" class="booking-banner-btn">
                    <span>{{ mod.content.ctaLabel || "Đặt lịch khám ngay" }}</span>
                    <ArrowRight :size="14" aria-hidden="true" />
                  </button>
                </div>
              </section>

              <!-- 7. Câu hỏi thường gặp -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'faq'"
                class="preview-section preview-faq"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-section-head">
                  <h2>{{ mod.content.title || mod.label }}</h2>
                </div>
                <div class="preview-faq-list">
                  <div v-for="question in PREVIEW_FAQS" :key="question" class="preview-faq-row">
                    <span>{{ question }}</span>
                    <ChevronDown :size="15" aria-hidden="true" />
                  </div>
                </div>
              </section>

              <!-- 8. Kiến thức sức khỏe -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'articles'"
                class="preview-section preview-articles"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-section-head">
                  <h2>{{ mod.content.title || mod.label }}</h2>
                  <p class="preview-sub">{{ mod.content.subtitle }}</p>
                </div>
                <div class="preview-article-grid">
                  <article v-for="art in PREVIEW_ARTICLES" :key="art.title" class="preview-article-card">
                    <span class="article-tag">{{ art.tag }}</span>
                    <strong>{{ art.title }}</strong>
                    <small>{{ art.readTime }}</small>
                  </article>
                </div>
              </section>

              <!-- 9. Liên hệ & Chỉ đường -->
              <section
                v-else-if="mod.isVisible && resolveCanonicalKey(mod.id, mod.label) === 'footer'"
                class="preview-section preview-contact"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill selected-section-pill--light">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <div class="preview-contact-grid">
                  <div class="contact-info-block">
                    <h2>{{ mod.content.title || mod.label }}</h2>
                    <p class="contact-line">
                      <MapPin :size="14" aria-hidden="true" />
                      <span>{{ loadedSettings?.contactInfo.address || "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh" }}</span>
                    </p>
                    <p class="contact-line">
                      <Clock :size="14" aria-hidden="true" />
                      <span>07:30 – 20:00 (Thứ 2 – Chủ nhật)</span>
                    </p>
                  </div>
                  <div class="contact-hotline-card">
                    <span>Tổng đài hỗ trợ & Đặt lịch</span>
                    <strong class="hotline-number">
                      <Phone :size="15" aria-hidden="true" />
                      {{ loadedSettings?.contactInfo.phone || "1900 8668" }}
                    </strong>
                  </div>
                </div>
              </section>

              <!-- Khối nội dung tùy chỉnh thêm mới -->
              <section
                v-else-if="mod.isVisible"
                class="preview-section preview-generic"
                :class="{ 'is-selected': selectedSectionId === mod.id }"
                @click="selectSection(mod.id)"
              >
                <span v-if="selectedSectionId === mod.id" class="selected-section-pill">
                  <span>Đang chọn: {{ mod.label }}</span>
                  <button
                    v-if="isCompactViewport"
                    type="button"
                    class="pill-edit-btn"
                    @click.stop="mobileBuilderPane = 'properties'"
                  >
                    Chỉnh sửa
                  </button>
                </span>
                <small>{{ mod.label }}</small>
                <h2>{{ mod.content.title || mod.label }}</h2>
                <p>{{ mod.content.subtitle }}</p>
              </section>
            </template>
          </article>
        </div>
      </main>

      <!-- Cột phải: Bảng Thuộc tính (368px desktop) -->
      <aside
        v-show="!isCompactViewport || mobileBuilderPane === 'properties'"
        class="property-panel"
        :aria-label="isPropertyPanelCollapsed ? 'Bảng thuộc tính đang thu gọn' : 'Thuộc tính khối nội dung'"
      >
        <div class="property-panel__header">
          <div v-if="!isPropertyPanelCollapsed" class="property-tabs" role="tablist" aria-label="Nhóm thuộc tính">
            <button
              v-for="tab in ORDERED_INSPECTOR_TABS"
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
            v-if="!isCompactViewport"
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

          <template v-if="activeTab === 'content'">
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
              <span>Nhãn nút hành động chính</span>
              <input v-model="selectedModule.content.ctaLabel" type="text" />
            </label>
            <label class="property-field">
              <span>Đường dẫn nút hành động</span>
              <input v-model="selectedModule.content.ctaUrl" type="text" />
            </label>
            <label v-if="resolveCanonicalKey(selectedModule.id) === 'hero'" class="property-field">
              <span>Nhãn nổi bật</span>
              <input v-model="selectedModule.content.badgeText" type="text" />
            </label>
            <label v-if="resolveCanonicalKey(selectedModule.id) === 'hero'" class="property-field">
              <span>Mô tả hình ảnh (hỗ trợ tiếp cận)</span>
              <input v-model="selectedModule.content.imageAlt" type="text" />
            </label>
          </template>

          <template v-else-if="activeTab === 'brand'">
            <label class="property-field">
              <span>Tên phòng khám (Tiêu đề trang)</span>
              <input v-model="brandDraft.clinicTitle" type="text" />
            </label>
            <label class="property-field">
              <span>Mô tả tìm kiếm (SEO)</span>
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
              <input
                v-model="brandDraft.logoUrl"
                type="text"
                placeholder="https://thucphamthuytrang.site/logo.svg"
                @input="logoLoadFailed = false"
              />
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
        <Activity :size="13" class="footer-status-icon" aria-hidden="true" />
        {{ builderActionStatus || 'Chọn khối để chỉnh nội dung ở bảng Thuộc tính, sau đó bấm "Lưu nháp" hoặc "Xuất bản".' }}
      </span>
      <strong>{{ modules.filter((m) => m.isVisible).length }}/{{ modules.length }} khối đang hiển thị</strong>
    </footer>

    <WebsiteBuilderPublishDialog
      :open="publishDialogOpen"
      @close="closePublishDialog"
      @confirm="confirmPublish"
    />
  </section>
</template>

<style scoped>
.builder-shell {
  min-width: 0;
  width: 100%;
  max-width: 100%;
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-primary, #0f172a);
  overflow-x: clip;
}

/* Thanh điều hướng quản trị cố định chống kẹt màn hình */
.builder-admin-bar {
  position: sticky;
  top: 0;
  z-index: 45;
  display: grid;
  gap: 6px;
  padding: 8px 16px;
  background: #0f172a;
  color: #f8fafc;
  border-bottom: 1px solid rgba(148, 163, 184, 0.2);
}

.builder-admin-bar__row {
  min-width: 0;
  min-height: 36px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.builder-admin-bar__left,
.builder-admin-bar__right {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
}

.admin-back-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid rgba(45, 212, 191, 0.45);
  border-radius: 9px;
  padding: 0 12px;
  background: #0d9488;
  color: #ffffff;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.admin-back-btn:hover {
  background: #0f766e;
}

.label-short {
  display: none;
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

.builder-breadcrumb--mobile {
  display: none;
  padding-top: 4px;
  border-top: 1px solid rgba(148, 163, 184, 0.16);
  font-size: 12px;
}

.builder-breadcrumb a {
  color: #94a3b8;
  font-weight: 500;
  text-decoration: none;
}

.builder-breadcrumb a:hover {
  color: #ffffff;
}

.crumb-sep {
  display: inline-flex;
  color: #64748b;
}

.builder-breadcrumb li[aria-current="page"] {
  color: #ffffff;
  font-weight: 600;
  white-space: nowrap;
}

.admin-drawer-btn,
.admin-external-btn {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid rgba(148, 163, 184, 0.28);
  border-radius: 9px;
  padding: 0 12px;
  background: rgba(255, 255, 255, 0.08);
  color: #f8fafc;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  text-decoration: none;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.admin-drawer-btn:hover,
.admin-external-btn:hover {
  background: rgba(255, 255, 255, 0.16);
}

.admin-external-btn {
  border-color: rgba(45, 212, 191, 0.35);
  color: #5eead4;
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
  width: min(296px, 86vw);
  display: flex;
  flex-direction: column;
  background: #0f172a;
  color: #f8fafc;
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
  background: #0d9488;
  color: #ffffff;
}

.drawer-close-btn {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.08);
  color: #e2e8f0;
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
  color: #94a3b8;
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
  color: #cbd5e1;
  font-size: 13px;
  font-weight: 500;
  text-decoration: none;
}

.drawer-link:hover {
  background: rgba(255, 255, 255, 0.08);
  color: #ffffff;
}

.drawer-link.router-link-active {
  background: #0d9488;
  color: #ffffff;
  font-weight: 600;
}

/* Thanh công cụ Builder */
.builder-topbar {
  min-width: 0;
  min-height: 58px;
  display: grid;
  grid-template-columns: minmax(210px, auto) minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  border-bottom: 1px solid #e2e8f0;
  padding: 8px 16px;
  background: #ffffff;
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
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 6px 10px;
  background: #f8fafc;
  color: #0f172a;
}

.tenant-title-group {
  min-width: 0;
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.tenant-status-pills {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  flex-shrink: 0;
}

.tenant-icon {
  color: #0d9488;
  flex: 0 0 auto;
}

.tenant-switcher strong {
  max-width: 240px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 700;
}

.builder-topbar__center {
  justify-content: center;
}

.breakpoint-switcher,
.zoom-switcher {
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 3px;
  background: #f1f5f9;
}

.breakpoint-switcher button,
.zoom-switcher button {
  min-height: 30px;
  border: 0;
  border-radius: 7px;
  padding: 0 11px;
  background: transparent;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.breakpoint-switcher button {
  display: inline-flex;
  align-items: center;
  gap: 6px;
}

.breakpoint-switcher button.is-active,
.zoom-switcher button.is-active {
  background: #ffffff;
  color: #0f766e;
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
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
}

.draft-pill i {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  background: #0d9488;
}

.secondary-action,
.primary-action {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 9px;
  padding: 0 13px;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.secondary-action {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.secondary-action:hover:not(:disabled) {
  background: #f0fdfa;
  border-color: #0d9488;
  color: #0f766e;
}

.primary-action {
  border: 0;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  box-shadow: 0 2px 8px rgba(13, 148, 136, 0.28);
}

.primary-action:hover:not(:disabled) {
  background: linear-gradient(135deg, #0f766e, #115e59);
}

.secondary-action:disabled,
.primary-action:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

/* Segmented Tabs trên Mobile / Tablet (< 900px) */
.mobile-pane-tabs {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
  padding: 8px 12px;
  background: #ffffff;
  border-bottom: 1px solid #e2e8f0;
}

.mobile-pane-tabs button {
  min-height: 44px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 0 8px;
  background: #f8fafc;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mobile-pane-tabs button.is-active {
  border-color: #0d9488;
  background: #0d9488;
  color: #ffffff;
  font-weight: 700;
}

.builder-conflict-banner {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  border-bottom: 1px solid #fde68a;
  padding: 10px 16px;
  background: #fffbeb;
}

.builder-conflict-banner__icon {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: #f59e0b;
  color: #ffffff;
}

.builder-conflict-banner button {
  min-height: 34px;
  border: 1px solid #d97706;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #b45309;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.builder-error-banner {
  margin: 0;
  padding: 10px 16px;
  background: #fef2f2;
  color: #dc2626;
  font-size: 12.5px;
  font-weight: 600;
  border-bottom: 1px solid #fecaca;
}

/* Bố cục 3 cột chuẩn 1440px: 312px + flexible canvas + 368px */
.builder-body {
  flex: 1 1 auto;
  min-width: 0;
  min-height: 0;
  display: grid;
  grid-template-columns: 312px minmax(0, 1fr) 368px;
  overflow: hidden;
  transition: grid-template-columns 180ms ease;
}

.builder-body.is-section-rail-collapsed {
  grid-template-columns: 48px minmax(0, 1fr) 368px;
}

.builder-body.is-property-panel-collapsed {
  grid-template-columns: 312px minmax(0, 1fr) 48px;
}

.builder-body.is-section-rail-collapsed.is-property-panel-collapsed {
  grid-template-columns: 48px minmax(0, 1fr) 48px;
}

.builder-body.is-compact-viewport {
  grid-template-columns: minmax(0, 1fr);
  overflow: visible;
}

.section-rail,
.property-panel {
  min-width: 0;
  min-height: 0;
  overflow-y: auto;
  overflow-x: hidden;
  background: #ffffff;
}

.section-rail {
  border-right: 1px solid #e2e8f0;
  padding: 12px;
}

.section-rail header {
  min-height: 40px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-bottom: 10px;
  border-bottom: 1px solid #f1f5f9;
  margin-bottom: 10px;
}

.section-rail__head-actions {
  display: flex;
  align-items: center;
  gap: 6px;
}

.section-rail h2,
.preview-page h2,
.property-kicker {
  margin: 0;
}

.section-rail h2 {
  font-size: 14px;
  font-weight: 700;
  color: #0f172a;
}

.add-section-btn {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px solid #99f6e4;
  border-radius: 8px;
  padding: 0 10px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.add-section-btn:hover {
  background: #ccfbf1;
}

.panel-collapse-button {
  width: 30px;
  min-width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border: 1px solid #e2e8f0;
  border-radius: 7px;
  background: #f8fafc;
  color: #475569;
  cursor: pointer;
}

.collapsed-panel-label {
  writing-mode: vertical-rl;
  transform: rotate(180deg);
  margin: 14px auto 0;
  color: #64748b;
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
  grid-template-columns: 14px 16px minmax(0, 1fr) 28px 28px;
  align-items: center;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 7px 8px;
  background: #ffffff;
  color: #0f172a;
  cursor: grab;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.section-row:hover {
  border-color: #99f6e4;
  background: #f8fafc;
}

.section-row.is-hidden-section {
  opacity: 0.58;
}

.section-select-button {
  width: 100%;
  min-width: 0;
  border: 0;
  padding: 0;
  background: transparent;
  color: inherit;
  text-align: left;
  cursor: pointer;
}

.section-row.is-selected {
  border-color: #0d9488;
  background: #f0fdfa;
}

.section-icon {
  color: #0d9488;
}

.section-row strong {
  display: block;
  font-size: 13px;
  font-weight: 600;
  line-height: 18px;
  white-space: nowrap;
}

.drag-handle,
.visibility-toggle-button,
.section-kebab__trigger {
  color: #64748b;
}

.visibility-toggle-button,
.section-kebab__trigger {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 7px;
  padding: 0;
  background: transparent;
  cursor: pointer;
}

.visibility-toggle-button:hover,
.section-kebab__trigger:hover {
  background: rgba(15, 23, 42, 0.06);
  color: #0f172a;
}

.section-kebab {
  position: relative;
  display: grid;
  place-items: center;
}

.section-kebab__menu {
  position: absolute;
  z-index: 15;
  top: 30px;
  right: 0;
  width: 150px;
  display: grid;
  gap: 4px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 6px;
  background: #ffffff;
  box-shadow: 0 12px 28px rgba(15, 23, 42, 0.14);
}

.section-kebab__menu button {
  min-height: 32px;
  border: 0;
  border-radius: 7px;
  padding: 0 10px;
  background: transparent;
  color: #0f172a;
  font-size: 12px;
  font-weight: 600;
  text-align: left;
  cursor: pointer;
}

.section-kebab__menu button:hover:not(:disabled) {
  background: #f1f5f9;
}

.section-kebab__menu button:disabled {
  opacity: 0.45;
  cursor: not-allowed;
}

/* Cột giữa: Canvas Live Preview */
.canvas-stage {
  min-width: 0;
  min-height: 0;
  display: flex;
  flex-direction: column;
  align-items: stretch;
  gap: 14px;
  overflow: auto;
  padding: 18px 20px 28px;
  background: #f1f5f9;
}

.canvas-stage__toolbar {
  width: min(840px, 100%);
  margin-inline: auto;
  justify-content: space-between;
  gap: 12px;
}

.canvas-stage__toolbar span {
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
}

.canvas-compact-label {
  display: inline-flex;
  align-items: center;
  padding: 4px 10px;
  border-radius: 999px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  color: #0f766e !important;
  font-size: 12px !important;
}

.zoom-switcher {
  background: #ffffff;
}

.zoom-switcher button {
  min-height: 26px;
  padding: 0 10px;
  font-size: 11.5px;
}

.preview-viewport {
  margin-inline: auto;
  flex: 0 0 auto;
  max-width: none;
  overflow: visible;
}

.preview-page {
  position: relative;
  overflow: hidden;
  border-radius: 14px;
  border: 1px solid #e2e8f0;
  background: #ffffff;
  box-shadow: 0 14px 36px rgba(15, 23, 42, 0.08);
  transform-origin: top left;
}

.preview-loading {
  padding: 40px;
  text-align: center;
  color: #64748b;
  font-size: 13px;
}

.preview-page__nav {
  min-height: 60px;
  justify-content: space-between;
  gap: 12px;
  border-bottom: 1px solid #e2e8f0;
  padding: 8px 24px;
  background: #ffffff;
}

.preview-brand-wrap {
  min-width: 0;
  display: flex;
  align-items: center;
}

.preview-brand-logo {
  height: 38px;
  max-width: 230px;
  object-fit: contain;
  display: block;
}

.preview-nav-links {
  display: inline-flex;
  align-items: center;
  gap: 16px;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
}

.preview-nav-cta {
  border: 0;
  border-radius: 999px;
  padding: 8px 15px;
  background: var(--builder-preview-primary, #0d9488);
  color: #ffffff;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
}

.preview-section {
  position: relative;
  cursor: pointer;
  border: 2px solid transparent;
  transition: border-color 140ms ease;
}

.preview-section:hover {
  border-color: rgba(13, 148, 136, 0.35);
}

.preview-section.is-selected {
  border-color: var(--builder-preview-primary, #0d9488);
}

.selected-section-pill {
  position: absolute;
  top: 10px;
  right: 12px;
  z-index: 4;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  border-radius: 999px;
  padding: 4px 10px;
  background: #0d9488;
  color: #ffffff;
  font-size: 11px;
  font-weight: 600;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.28);
}

.selected-section-pill--light {
  background: #ffffff;
  color: #0f766e;
}

.pill-edit-btn {
  border: 0;
  border-radius: 999px;
  padding: 2px 8px;
  background: rgba(255, 255, 255, 0.22);
  color: inherit;
  font-size: 11px;
  font-weight: 700;
  cursor: pointer;
}

.selected-section-pill--light .pill-edit-btn {
  background: #ccfbf1;
  color: #0f766e;
}

/* Preview Hero */
.preview-hero {
  display: grid;
  justify-items: start;
  gap: 14px;
  padding: 42px 36px 36px;
  background: linear-gradient(135deg, #f0fdfa 0%, #eff8ff 100%);
}

.time-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border-radius: 999px;
  padding: 5px 12px;
  background: #ccfbf1;
  color: #0f766e;
  font-size: 11.5px;
  font-weight: 700;
}

.preview-hero h2 {
  max-width: 600px;
  color: #0f172a;
  font-size: 28px;
  font-weight: 800;
  line-height: 36px;
}

.preview-hero p,
.preview-sub,
.preview-generic p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 21px;
}

.preview-hero__actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 12px;
  margin-top: 4px;
}

.preview-primary-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 0;
  border-radius: 999px;
  padding: 11px 20px;
  background: var(--builder-preview-primary, #0d9488);
  color: #ffffff;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.preview-trust-card {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 1px solid #e2e8f0;
  border-radius: 999px;
  padding: 7px 12px;
  background: #ffffff;
  color: #334155;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.trust-stars {
  display: inline-flex;
  align-items: center;
}

.preview-trust-card strong {
  color: #0f172a;
  font-weight: 700;
}

/* Common section spacing */
.preview-services,
.preview-doctors,
.preview-reviews,
.preview-faq,
.preview-articles,
.preview-generic {
  display: grid;
  gap: 14px;
  padding: 28px 36px;
}

.preview-section-head {
  display: grid;
  gap: 4px;
}

.preview-section-head h2,
.preview-generic h2 {
  color: #0f172a;
  font-size: 19px;
  font-weight: 700;
  line-height: 26px;
}

/* Preview Services */
.preview-service-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-service-card {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #ffffff;
}

.preview-service-icon {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: #f0fdfa;
  color: var(--builder-preview-primary, #0d9488);
}

.preview-service-meta {
  display: grid;
  gap: 6px;
}

.preview-service-meta strong {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
}

.preview-service-price-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
}

.preview-price {
  color: #0f766e;
  font-size: 13px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.preview-service-price-row small {
  color: #64748b;
  font-size: 11px;
}

/* Preview Doctors */
.preview-doctors {
  background: #f8fafc;
}

.preview-doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-doctor-card {
  display: flex;
  align-items: center;
  gap: 11px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 12px;
  background: #ffffff;
}

.preview-doctor-avatar {
  width: 42px;
  height: 42px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: linear-gradient(135deg, var(--builder-preview-primary, #0d9488), #0f766e);
  color: #ffffff;
  font-size: 13px;
  font-weight: 700;
}

.preview-doctor-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.doctor-degree-badge {
  width: fit-content;
  border-radius: 999px;
  padding: 1px 7px;
  background: #ccfbf1;
  color: #0f766e;
  font-size: 10px;
  font-weight: 700;
}

.preview-doctor-copy strong {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 700;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.preview-doctor-copy small {
  color: #64748b;
  font-size: 11px;
}

/* Preview Stats */
.preview-stats {
  display: grid;
  gap: 10px;
  padding: 24px 36px;
  background: #f0fdfa;
}

.preview-stats-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-stat-tile {
  display: grid;
  gap: 4px;
  border: 1px solid #99f6e4;
  border-radius: 12px;
  padding: 14px 16px;
  background: #ffffff;
  text-align: center;
}

.preview-stat-tile strong {
  color: var(--builder-preview-primary, #0d9488);
  font-size: 24px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
  line-height: 30px;
}

.preview-stat-tile span {
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

/* Preview Reviews */
.preview-review-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.preview-review-card {
  display: grid;
  gap: 8px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.review-stars {
  display: inline-flex;
  gap: 3px;
}

.preview-review-card p {
  margin: 0;
  color: #334155;
  font-size: 12.5px;
  line-height: 19px;
}

.preview-review-card footer {
  display: grid;
  gap: 1px;
}

.preview-review-card footer strong {
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
}

.preview-review-card footer small {
  color: #64748b;
  font-size: 11px;
}

/* Preview Booking Banner */
.preview-booking-banner {
  display: grid;
  gap: 10px;
  padding: 20px 36px;
}

.booking-banner-box {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border-radius: 16px;
  padding: 24px 26px;
  background: linear-gradient(135deg, var(--builder-preview-primary, #0d9488) 0%, #0f766e 100%);
  color: #ffffff;
}

.booking-banner-copy {
  min-width: 0;
  flex: 1 1 280px;
  display: grid;
  gap: 6px;
}

.booking-banner-copy h2 {
  color: #ffffff;
  font-size: 18px;
  font-weight: 700;
  line-height: 25px;
}

.booking-banner-copy p {
  margin: 0;
  color: #ccfbf1;
  font-size: 13px;
  line-height: 20px;
}

.booking-banner-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 0;
  border-radius: 999px;
  padding: 10px 18px;
  background: #ffffff;
  color: #0f766e;
  font-size: 13px;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
}

/* Preview FAQ */
.preview-faq-list {
  display: grid;
  gap: 8px;
}

.preview-faq-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 11px 14px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.preview-faq-row svg {
  color: #64748b;
  flex: 0 0 auto;
}

/* Preview Articles */
.preview-articles {
  background: #f8fafc;
}

.preview-article-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.preview-article-card {
  display: grid;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #ffffff;
}

.article-tag {
  width: fit-content;
  border-radius: 999px;
  padding: 2px 9px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 11px;
  font-weight: 600;
}

.preview-article-card strong {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  line-height: 19px;
}

.preview-article-card small {
  color: #64748b;
  font-size: 11px;
}

/* Preview Contact Footer */
.preview-contact {
  display: grid;
  gap: 10px;
  padding: 26px 36px;
  background: #0f172a;
  color: #f8fafc;
}

.preview-contact-grid {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.contact-info-block {
  display: grid;
  gap: 8px;
}

.contact-info-block h2 {
  color: #ffffff;
  font-size: 16px;
  font-weight: 700;
}

.contact-line {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #cbd5e1;
  font-size: 12.5px;
}

.contact-line svg {
  color: #5eead4;
  flex: 0 0 auto;
}

.contact-hotline-card {
  display: grid;
  gap: 4px;
  border: 1px solid rgba(94, 234, 212, 0.35);
  border-radius: 12px;
  padding: 12px 16px;
  background: rgba(13, 148, 136, 0.16);
}

.contact-hotline-card span {
  color: #99f6e4;
  font-size: 11px;
  font-weight: 600;
}

.hotline-number {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #ffffff;
  font-size: 18px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.preview-generic small {
  color: var(--builder-preview-primary, #0d9488);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

/* Responsive layout inside preview when Mobile breakpoint is active */
.preview-page--mobile .selected-section-pill {
  position: static;
  top: auto;
  right: auto;
  justify-self: start;
  width: fit-content;
  margin-bottom: 8px;
}

.preview-page--mobile .preview-page__nav {
  padding: 8px 14px;
}

.preview-page--mobile .preview-brand-logo {
  height: 32px;
  max-width: 215px;
}

.preview-page--mobile .preview-hero {
  padding: 28px 16px 24px;
}

.preview-page--mobile .preview-hero h2 {
  font-size: 21px;
  line-height: 28px;
}

.preview-page--mobile .preview-services,
.preview-page--mobile .preview-doctors,
.preview-page--mobile .preview-stats,
.preview-page--mobile .preview-reviews,
.preview-page--mobile .preview-booking-banner,
.preview-page--mobile .preview-faq,
.preview-page--mobile .preview-articles,
.preview-page--mobile .preview-contact,
.preview-page--mobile .preview-generic {
  padding: 20px 16px;
}

.preview-page--mobile .preview-service-grid,
.preview-page--mobile .preview-doctor-grid,
.preview-page--mobile .preview-stats-grid,
.preview-page--mobile .preview-review-grid,
.preview-page--mobile .preview-article-grid {
  grid-template-columns: minmax(0, 1fr);
}

/* Cột phải: Bảng Thuộc tính (368px desktop) */
.property-panel {
  border-left: 1px solid #e2e8f0;
}

.property-panel__header {
  min-height: 40px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  padding-right: 8px;
  border-bottom: 1px solid #e2e8f0;
}

.property-tabs {
  display: flex;
  width: 100%;
  min-width: 0;
}

.property-tabs button {
  flex: 1 1 auto;
  min-height: 40px;
  height: 40px;
  border: 0;
  border-bottom: 2px solid transparent;
  padding: 0 10px;
  background: transparent;
  color: #64748b;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: color 140ms ease, border-color 140ms ease;
}

.property-tabs button:hover {
  color: #0f172a;
}

.property-tabs button.is-active {
  border-color: #0d9488;
  color: #0f766e;
  font-weight: 700;
}

.property-content {
  display: grid;
  gap: 14px;
  padding: 16px;
}

.property-kicker {
  color: #0f766e;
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
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.property-field input,
.property-field textarea,
.toggle-field {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
}

.property-field input:focus,
.property-field textarea:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.18);
}

.property-field input {
  min-height: 40px;
  padding: 0 12px;
}

.property-field textarea {
  padding: 9px 12px;
  line-height: 20px;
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
  height: 40px;
  cursor: pointer;
}

.toggle-field {
  min-height: 40px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
  cursor: pointer;
}

.toggle-field i {
  width: 36px;
  height: 20px;
  border-radius: 999px;
  background: #cbd5e1;
  position: relative;
  transition: background-color 150ms ease;
}

.toggle-field i::after {
  content: "";
  position: absolute;
  top: 2px;
  left: 2px;
  width: 16px;
  height: 16px;
  border-radius: 999px;
  background: #ffffff;
  transition: transform 150ms ease;
}

.toggle-field i.is-on {
  background: #0d9488;
}

.toggle-field i.is-on::after {
  transform: translateX(16px);
}

.builder-footer {
  min-height: 38px;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 8px 16px;
  border-top: 1px solid #e2e8f0;
  padding: 8px 16px;
  background: #ffffff;
}

.builder-footer span {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  color: #475569;
  font-size: 12px;
  font-weight: 500;
}

.footer-status-icon {
  color: #0d9488;
  flex: 0 0 auto;
}

.builder-footer strong {
  color: #0f766e;
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

@media (max-width: 1280px) {
  .builder-body:not(.is-compact-viewport) {
    grid-template-columns: 288px minmax(0, 1fr) 336px;
  }
}

@media (max-width: 1120px) {
  .builder-topbar {
    grid-template-columns: minmax(0, 1fr);
    padding: 10px 14px;
  }

  .builder-topbar__center {
    justify-content: flex-start;
  }
}

@media (max-width: 899px) {
  .section-rail,
  .property-panel {
    border-right: 0;
    border-left: 0;
    overflow: visible;
  }

  .canvas-stage {
    padding: 12px;
    overflow: visible;
  }

  .selected-section-pill {
    position: static;
    top: auto;
    right: auto;
    justify-self: start;
    width: fit-content;
    margin-bottom: 8px;
  }

  .preview-viewport,
  .preview-page {
    width: 100% !important;
    max-width: 100% !important;
    min-width: 0 !important;
    transform: none !important;
  }
}

@media (max-width: 640px) {
  .builder-admin-bar {
    padding: 8px 12px;
  }

  .builder-admin-bar__row {
    gap: 6px;
  }

  .builder-admin-bar__left,
  .builder-admin-bar__right {
    gap: 6px;
  }

  .label-full,
  .bar-divider,
  .builder-breadcrumb--desktop {
    display: none;
  }

  .label-short {
    display: inline;
  }

  .builder-breadcrumb--mobile {
    display: flex;
  }

  .admin-back-btn,
  .admin-drawer-btn,
  .admin-external-btn {
    min-height: 38px;
    padding: 0 10px;
    font-size: 12px;
  }

  .builder-topbar {
    padding: 10px 12px;
    gap: 8px;
  }

  .tenant-switcher {
    width: 100%;
    flex-direction: column;
    align-items: flex-start;
    gap: 6px;
    padding: 8px 10px;
  }

  .tenant-title-group {
    width: 100%;
  }

  .tenant-switcher strong {
    max-width: none;
    font-size: 13px;
  }

  .tenant-status-pills {
    width: 100%;
    flex-wrap: wrap;
    gap: 6px;
  }

  .draft-pill--compact {
    padding: 3px 9px;
    font-size: 11.5px;
  }

  .builder-actions {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
  }

  .secondary-action--preview {
    display: none;
  }

  .secondary-action,
  .primary-action {
    min-height: 44px;
  }

  .property-tabs button {
    padding: 0 6px;
    font-size: 12px;
  }
}
</style>
