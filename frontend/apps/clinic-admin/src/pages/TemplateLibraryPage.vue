<script setup lang="ts">
import {
  ArrowRight,
  CalendarCheck,
  Check,
  Eye,
  Monitor,
  RotateCcw,
  Search,
  ShieldCheck,
  SlidersHorizontal,
  Smartphone,
  Stethoscope,
  X
} from "lucide-vue-next";
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import TemplateApplyModesDialog from "../components/TemplateApplyModesDialog.vue";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import { templateApplyModes, type TemplateApplyMode } from "../components/templateApplyModesDialogModel";
import {
  normalizeTemplateSearchText,
  presentTemplateLibraryItem,
  templateFilterSpecialties,
  type TemplateFilterSpecialty,
  type TemplatePresentation
} from "../components/templateLibraryPresentation";
import {
  templateLibraryClient,
  type TemplateLibraryApplyResult,
  type TemplateLibraryDiffResult,
  type TemplateLibrarySource,
  type TemplateLibraryTemplate
} from "../services/templateLibraryClient";

type TemplateTab = "templates" | "custom" | "mine";
type PreviewViewport = "desktop" | "mobile";

type PresentedTemplateCard = {
  raw: TemplateLibraryTemplate;
  presentation: TemplatePresentation;
};

const specialties = templateFilterSpecialties;

const layoutStyles: Array<{ value: TemplateLibraryTemplate["layoutStyle"]; label: string }> = [
  { value: "Modern", label: "Hiện đại" },
  { value: "Classic", label: "Cổ điển" },
  { value: "Minimal", label: "Tối giản" }
];

const colorThemes: Array<{ value: TemplateLibraryTemplate["colorTheme"]; label: string; dot: string }> = [
  { value: "Blue", label: "Xanh dương", dot: "#0284C7" },
  { value: "Green", label: "Xanh ngọc y khoa", dot: "#0D9488" },
  { value: "Pink", label: "Hồng dịu", dot: "#DB2777" },
  { value: "Purple", label: "Tím nhã nhặn", dot: "#7C3AED" },
  { value: "Dark", label: "Tối sang trọng", dot: "#0F172A" }
];

const tabs: Array<{ id: TemplateTab; label: string }> = [
  { id: "templates", label: "Mẫu có sẵn" },
  { id: "custom", label: "Tùy chỉnh" },
  { id: "mine", label: "Mẫu của tôi" }
];

const activeSpecialty = ref<TemplateFilterSpecialty>("Tất cả");
const activeLayoutStyles = ref<Set<TemplateLibraryTemplate["layoutStyle"]>>(new Set());
const activeColorThemes = ref<Set<TemplateLibraryTemplate["colorTheme"]>>(new Set());
const activeTab = ref<TemplateTab>("templates");
const searchTerm = ref("");
const mobileFiltersOpen = ref(false);

const templates = ref<TemplateLibraryTemplate[]>([]);
const templateLoading = ref(true);
const templateError = ref("");

const previewTemplateCard = ref<PresentedTemplateCard | null>(null);
const previewViewport = ref<PreviewViewport>("desktop");

const pendingApplyTemplate = ref<PresentedTemplateCard | null>(null);
const lastApplySelection = ref<{
  templateName: string;
  mode: TemplateApplyMode;
} | null>(null);
const applyingTemplateKey = ref("");
const templateApplyError = ref("");
const templateDiffAreas = ref<string[]>([]);
const templateDiffSource = ref<TemplateLibrarySource>("mock");

const presentedTemplates = computed<PresentedTemplateCard[]>(() =>
  templates.value
    .map((raw) => ({
      raw,
      presentation: presentTemplateLibraryItem(raw)
    }))
    .sort((left, right) => {
      if (left.raw.applied !== right.raw.applied) {
        return left.raw.applied ? -1 : 1;
      }
      const leftEye = left.presentation.specialty === "Mắt" ? 0 : 1;
      const rightEye = right.presentation.specialty === "Mắt" ? 0 : 1;
      return leftEye - rightEye;
    })
);

const activeFilterCount = computed(() => {
  let count = 0;
  if (activeSpecialty.value !== "Tất cả") count += 1;
  count += activeLayoutStyles.value.size;
  count += activeColorThemes.value.size;
  return count;
});

const visibleTemplates = computed<PresentedTemplateCard[]>(() => {
  if (activeTab.value === "custom") {
    return [];
  }

  const baseList =
    activeTab.value === "mine"
      ? presentedTemplates.value.filter((item) => item.raw.applied)
      : presentedTemplates.value;

  const query = normalizeTemplateSearchText(searchTerm.value);

  return baseList.filter(({ raw, presentation }) => {
    const matchesSpecialty =
      activeSpecialty.value === "Tất cả" || presentation.specialty === activeSpecialty.value;
    const matchesLayout =
      activeLayoutStyles.value.size === 0 || activeLayoutStyles.value.has(raw.layoutStyle);
    const matchesTheme =
      activeColorThemes.value.size === 0 || activeColorThemes.value.has(raw.colorTheme);
    const matchesSearch =
      query.length === 0
      || normalizeTemplateSearchText(
        `${presentation.displayName} ${presentation.specialty} ${presentation.tagline} ${raw.name}`
      ).includes(query);

    return matchesSpecialty && matchesLayout && matchesTheme && matchesSearch;
  });
});

const lastApplyModeLabel = computed(() => {
  if (!lastApplySelection.value) {
    return "";
  }

  return (
    templateApplyModes.find((mode) => mode.id === lastApplySelection.value?.mode)?.title
    ?? "Chỉ đổi giao diện & màu sắc"
  );
});

const emptyTemplateMessage = computed(() => {
  if (activeTab.value === "custom") {
    return "Bạn chưa tạo giao diện tùy chỉnh nào. Hãy chọn một mẫu có sẵn rồi tinh chỉnh trong Thiết kế Website.";
  }

  if (activeTab.value === "mine") {
    return "Phòng khám chưa áp dụng mẫu giao diện nào. Chuyển sang tab Giao diện có sẵn để chọn mẫu phù hợp.";
  }

  return "Không tìm thấy giao diện mẫu phù hợp với bộ lọc hiện tại.";
});

function setSpecialty(specialty: TemplateFilterSpecialty) {
  if (specialty !== "Tất cả" && activeSpecialty.value === specialty) {
    activeSpecialty.value = "Tất cả";
    return;
  }

  activeSpecialty.value = specialty;
}

function toggleLayoutStyle(style: TemplateLibraryTemplate["layoutStyle"]) {
  const next = new Set(activeLayoutStyles.value);
  if (next.has(style)) {
    next.delete(style);
  } else {
    next.add(style);
  }
  activeLayoutStyles.value = next;
}

function toggleColorTheme(theme: TemplateLibraryTemplate["colorTheme"]) {
  const next = new Set(activeColorThemes.value);
  if (next.has(theme)) {
    next.delete(theme);
  } else {
    next.add(theme);
  }
  activeColorThemes.value = next;
}

function resetAllFilters() {
  activeSpecialty.value = "Tất cả";
  activeLayoutStyles.value = new Set();
  activeColorThemes.value = new Set();
  searchTerm.value = "";
}

function setTemplateTab(tab: TemplateTab) {
  activeTab.value = tab;
}

function openPreviewModal(card: PresentedTemplateCard) {
  previewTemplateCard.value = card;
  previewViewport.value = "desktop";
}

function closePreviewModal() {
  previewTemplateCard.value = null;
}

function applyFromPreview() {
  const card = previewTemplateCard.value;
  if (!card) {
    return;
  }
  previewTemplateCard.value = null;
  previewApply(card);
}

function previewApply(card: PresentedTemplateCard) {
  pendingApplyTemplate.value = card;
  lastApplySelection.value = null;
  templateApplyError.value = "";
  templateDiffAreas.value = [];
  templateDiffSource.value = "mock";
  void loadTemplateDetail(card);
}

function closeApplyDialog() {
  pendingApplyTemplate.value = null;
}

function toApiApplyMode(mode: TemplateApplyMode): TemplateLibraryApplyResult["mode"] {
  return mode === "style" ? "style-only" : mode === "content" ? "content-only" : "full";
}

function markTemplateApplied(templateKey: string) {
  templates.value = templates.value.map((template) => ({
    ...template,
    applied: template.id === templateKey
  }));
}

async function loadTemplateDetail(card: PresentedTemplateCard) {
  let detail: TemplateLibraryTemplate;
  try {
    detail = await templateLibraryClient.getTemplateDetail(card.raw.id);
  } catch {
    return;
  }

  if (pendingApplyTemplate.value?.raw.id !== card.raw.id) {
    return;
  }

  const mergedRaw: TemplateLibraryTemplate = {
    ...card.raw,
    ...detail,
    id: card.raw.id,
    applied: card.raw.applied
  };
  pendingApplyTemplate.value = {
    raw: mergedRaw,
    presentation: presentTemplateLibraryItem(mergedRaw)
  };
}

async function loadTemplatePreviewDiff(card: PresentedTemplateCard, mode: TemplateApplyMode) {
  let result: TemplateLibraryDiffResult;
  try {
    result = await templateLibraryClient.previewTemplateDiff(card.raw.id, toApiApplyMode(mode));
  } catch {
    return;
  }

  if (pendingApplyTemplate.value?.raw.id !== card.raw.id) {
    return;
  }

  templateDiffAreas.value = result.changedAreas;
  templateDiffSource.value = result.source;
}

function handlePreviewModeChange(mode: TemplateApplyMode) {
  const card = pendingApplyTemplate.value;
  if (!card) {
    return;
  }

  void loadTemplatePreviewDiff(card, mode);
}

async function confirmApplyMode(mode: TemplateApplyMode) {
  const card = pendingApplyTemplate.value;
  if (!card) {
    return;
  }

  applyingTemplateKey.value = card.raw.id;
  templateApplyError.value = "";

  try {
    const result = await templateLibraryClient.applyTemplate(card.raw.id, toApiApplyMode(mode));
    markTemplateApplied(result.templateKey);
    lastApplySelection.value = {
      templateName: card.presentation.displayName,
      mode
    };
    pendingApplyTemplate.value = null;
  } catch (error) {
    templateApplyError.value = error instanceof Error ? error.message : "Không thể áp dụng giao diện mẫu.";
  } finally {
    applyingTemplateKey.value = "";
  }
}

async function loadTemplateRegistry() {
  templateLoading.value = true;
  templateError.value = "";

  try {
    const result = await templateLibraryClient.listTemplates();
    templates.value = result.items;
  } catch (error) {
    templates.value = [];
    templateError.value = error instanceof Error ? error.message : "Không thể tải danh sách giao diện mẫu.";
  } finally {
    templateLoading.value = false;
  }
}

function handleGlobalKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && previewTemplateCard.value) {
    closePreviewModal();
  }
}

watch(previewTemplateCard, (current) => {
  if (typeof document === "undefined") {
    return;
  }
  document.body.style.overflow = current ? "hidden" : "";
});

onMounted(() => {
  void loadTemplateRegistry();
  window.addEventListener("keydown", handleGlobalKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", handleGlobalKeydown);
  if (typeof document !== "undefined") {
    document.body.style.overflow = "";
  }
});
</script>

<template>
  <section class="template-library-shell" aria-labelledby="template-library-title">
    <WebsiteSubpageHeader current-label="Kho giao diện mẫu" />

    <div class="template-library-page">
      <!-- Cột bộ lọc (Desktop hiển thị sẵn, Mobile thu gọn mặc định) -->
      <aside
        class="filter-rail"
        :class="{ 'filter-rail--mobile-open': mobileFiltersOpen }"
        aria-label="Bộ lọc giao diện mẫu"
      >
        <div class="filter-rail-head">
          <h2 id="template-library-title">Bộ lọc giao diện</h2>
          <button
            v-if="activeFilterCount > 0"
            type="button"
            class="filter-reset-link"
            @click="resetAllFilters"
          >
            <RotateCcw :size="12" aria-hidden="true" />
            <span>Đặt lại bộ lọc</span>
          </button>
        </div>

        <section class="filter-group" aria-labelledby="template-specialty-filter">
          <h3 id="template-specialty-filter">Chuyên khoa</h3>
          <button
            v-for="specialty in specialties"
            :key="specialty"
            class="check-row"
            :class="{ 'check-row--active': activeSpecialty === specialty }"
            type="button"
            :aria-pressed="activeSpecialty === specialty"
            @click="setSpecialty(specialty)"
          >
            <span class="check-box" aria-hidden="true">
              <Check v-if="activeSpecialty === specialty" :size="11" :stroke-width="2.6" />
            </span>
            <span>{{ specialty }}</span>
          </button>
        </section>

        <section class="filter-group" aria-labelledby="template-layout-filter">
          <h3 id="template-layout-filter">Phong cách bố cục</h3>
          <button
            v-for="style in layoutStyles"
            :key="style.value"
            class="check-row"
            :class="{ 'check-row--active': activeLayoutStyles.has(style.value) }"
            type="button"
            :aria-pressed="activeLayoutStyles.has(style.value)"
            @click="toggleLayoutStyle(style.value)"
          >
            <span class="check-box" aria-hidden="true">
              <Check v-if="activeLayoutStyles.has(style.value)" :size="11" :stroke-width="2.6" />
            </span>
            <span>{{ style.label }}</span>
          </button>
        </section>

        <section class="filter-group" aria-labelledby="template-theme-filter">
          <h3 id="template-theme-filter">Tông màu chủ đạo</h3>
          <button
            v-for="theme in colorThemes"
            :key="theme.value"
            class="check-row"
            :class="{ 'check-row--active': activeColorThemes.has(theme.value) }"
            type="button"
            :aria-pressed="activeColorThemes.has(theme.value)"
            @click="toggleColorTheme(theme.value)"
          >
            <span class="check-box" aria-hidden="true">
              <Check v-if="activeColorThemes.has(theme.value)" :size="11" :stroke-width="2.6" />
            </span>
            <span class="theme-dot" :style="{ background: theme.dot }" aria-hidden="true"></span>
            <span>{{ theme.label }}</span>
          </button>
        </section>

        <div class="mobile-filter-footer">
          <button type="button" class="mobile-filter-reset" @click="resetAllFilters">
            <RotateCcw :size="14" aria-hidden="true" />
            <span>Đặt lại bộ lọc</span>
          </button>
          <button type="button" class="mobile-filter-done" @click="mobileFiltersOpen = false">
            Xem {{ visibleTemplates.length }} mẫu
          </button>
        </div>
      </aside>

      <!-- Khu vực danh sách mẫu -->
      <div class="template-content">
        <header class="template-toolbar">
          <div class="template-tabs" role="tablist" aria-label="Nhóm giao diện mẫu">
            <button
              v-for="tab in tabs"
              :key="tab.id"
              :aria-selected="activeTab === tab.id"
              :class="{ 'template-tab--active': activeTab === tab.id }"
              type="button"
              role="tab"
              @click="setTemplateTab(tab.id)"
            >
              {{ tab.label }}
            </button>
          </div>

          <div class="toolbar-search-row">
            <label class="template-search">
              <Search :size="15" class="search-icon" aria-hidden="true" />
              <input
                v-model="searchTerm"
                type="search"
                placeholder="Tìm theo tên hoặc chuyên khoa..."
                autocomplete="off"
              />
              <button
                v-if="searchTerm.trim()"
                type="button"
                class="search-clear"
                aria-label="Xóa từ khóa tìm kiếm"
                @click="searchTerm = ''"
              >
                <X :size="13" aria-hidden="true" />
              </button>
            </label>

            <button
              type="button"
              class="mobile-filter-toggle"
              :class="{ 'is-active': mobileFiltersOpen || activeFilterCount > 0 }"
              :aria-expanded="mobileFiltersOpen"
              @click="mobileFiltersOpen = !mobileFiltersOpen"
            >
              <SlidersHorizontal :size="15" aria-hidden="true" />
              <span>Bộ lọc{{ activeFilterCount > 0 ? ` (${activeFilterCount})` : "" }}</span>
            </button>
          </div>
        </header>

        <p v-if="templateLoading" class="template-note" role="status" aria-live="polite">
          Đang tải kho giao diện mẫu...
        </p>
        <p v-else-if="templateError" class="template-note template-note--danger" role="alert">
          {{ templateError }}
        </p>
        <p v-else-if="templateApplyError" class="template-note template-note--danger" role="alert">
          {{ templateApplyError }}
        </p>
        <p v-else-if="lastApplySelection" class="template-note template-note--success" role="status" aria-live="polite">
          Đã áp dụng chế độ "{{ lastApplyModeLabel }}" cho mẫu "{{ lastApplySelection.templateName }}".
        </p>

        <div class="template-grid" aria-live="polite">
          <article
            v-for="card in visibleTemplates"
            :key="card.raw.id"
            class="template-card"
            :class="{ 'template-card--applied': card.raw.applied }"
          >
            <!-- Mini Browser Mockup Thumbnail (16:10) -->
            <div
              class="mini-browser"
              :class="{ 'mini-browser--dark': card.presentation.isDarkTheme }"
              :style="{
                '--tpl-primary': card.presentation.palette[0],
                '--tpl-accent': card.presentation.palette[1],
                '--tpl-soft': card.presentation.palette[2],
                '--tpl-tint': card.presentation.surfaceTint
              }"
            >
              <span class="thumb-specialty-badge">{{ card.presentation.specialty }}</span>
              <span v-if="card.raw.applied" class="thumb-applied-badge" aria-label="Giao diện đang áp dụng">
                <Check :size="12" :stroke-width="2.6" aria-hidden="true" />
                <span>Đang áp dụng</span>
              </span>

              <div class="mini-browser__chrome" aria-hidden="true">
                <span class="chrome-dots"><i></i><i></i><i></i></span>
                <span class="chrome-url">thucphamthuytrang.site</span>
              </div>

              <div class="mini-browser__canvas" aria-hidden="true">
                <div class="mini-nav">
                  <span class="mini-brand">
                    <span class="mini-brand-mark"></span>
                    <span class="mini-brand-line"></span>
                  </span>
                  <span class="mini-nav-links"><i></i><i></i><i></i></span>
                  <span class="mini-nav-cta">Đặt lịch</span>
                </div>

                <div class="mini-hero">
                  <div class="mini-hero-copy">
                    <span class="mini-hero-eyebrow">{{ card.presentation.specialty }}</span>
                    <strong>{{ card.presentation.displayName }}</strong>
                    <span class="mini-hero-sub">{{ card.presentation.tagline }}</span>
                    <span class="mini-hero-btn">Đặt lịch ngay</span>
                  </div>
                  <div class="mini-hero-visual">
                    <Stethoscope :size="20" :stroke-width="1.8" />
                  </div>
                </div>

                <div class="mini-services">
                  <div v-for="svc in card.presentation.sampleServices" :key="svc" class="mini-service-tile">
                    <span class="mini-service-dot"></span>
                    <span>{{ svc }}</span>
                  </div>
                </div>
              </div>
            </div>

            <!-- Nội dung thẻ -->
            <div class="template-card-body">
              <div class="card-title-row">
                <h3>{{ card.presentation.displayName }}</h3>
                <div class="palette-dots" :title="`Bảng màu: ${card.presentation.colorThemeLabel}`">
                  <span
                    v-for="color in card.presentation.palette"
                    :key="color"
                    :style="{ background: color }"
                  ></span>
                </div>
              </div>
              <p class="card-meta">
                {{ card.presentation.specialty }} · {{ card.presentation.layoutLabel }}
              </p>
              <p class="card-tagline">{{ card.presentation.tagline }}</p>
            </div>

            <!-- 2 nút thao tác rõ ràng -->
            <footer class="template-card-actions">
              <button type="button" class="preview-btn" @click="openPreviewModal(card)">
                <Eye :size="14" aria-hidden="true" />
                <span>Xem trước</span>
              </button>
              <button
                type="button"
                class="apply-btn"
                :disabled="applyingTemplateKey === card.raw.id"
                @click="previewApply(card)"
              >
                <span>{{ applyingTemplateKey === card.raw.id ? "Đang áp dụng..." : "Áp dụng mẫu" }}</span>
                <ArrowRight v-if="applyingTemplateKey !== card.raw.id" :size="14" aria-hidden="true" />
              </button>
            </footer>
          </article>

          <div v-if="!templateLoading && visibleTemplates.length === 0" class="empty-result" role="status" aria-live="polite">
            <p>{{ emptyTemplateMessage }}</p>
            <button
              v-if="activeTab === 'templates' && (activeFilterCount > 0 || searchTerm.trim())"
              type="button"
              class="empty-reset-btn"
              @click="resetAllFilters"
            >
              <RotateCcw :size="14" aria-hidden="true" />
              <span>Đặt lại bộ lọc</span>
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- Modal Xem trước giao diện mẫu -->
    <Teleport to="body">
      <div
        v-if="previewTemplateCard"
        class="preview-modal-backdrop"
        @click.self="closePreviewModal"
      >
        <section
          class="preview-modal"
          role="dialog"
          aria-modal="true"
          aria-labelledby="template-preview-modal-title"
        >
          <header class="preview-modal__head">
            <div class="preview-modal__info">
              <div class="preview-modal__badges">
                <span class="modal-specialty-chip">{{ previewTemplateCard.presentation.specialty }}</span>
                <span class="modal-layout-chip">{{ previewTemplateCard.presentation.layoutLabel }}</span>
                <span v-if="previewTemplateCard.raw.applied" class="modal-applied-chip">
                  <Check :size="12" :stroke-width="2.5" aria-hidden="true" />
                  Đang áp dụng
                </span>
              </div>
              <h2 id="template-preview-modal-title">{{ previewTemplateCard.presentation.displayName }}</h2>
            </div>

            <div class="preview-modal__controls">
              <div class="viewport-switcher" role="group" aria-label="Chọn khung hình xem trước">
                <button
                  type="button"
                  :class="{ 'is-active': previewViewport === 'desktop' }"
                  :aria-pressed="previewViewport === 'desktop'"
                  @click="previewViewport = 'desktop'"
                >
                  <Monitor :size="14" aria-hidden="true" />
                  <span>Máy tính</span>
                </button>
                <button
                  type="button"
                  :class="{ 'is-active': previewViewport === 'mobile' }"
                  :aria-pressed="previewViewport === 'mobile'"
                  @click="previewViewport = 'mobile'"
                >
                  <Smartphone :size="14" aria-hidden="true" />
                  <span>Điện thoại</span>
                </button>
              </div>

              <button
                type="button"
                class="modal-close-btn"
                aria-label="Đóng cửa sổ xem trước"
                @click="closePreviewModal"
              >
                <X :size="18" aria-hidden="true" />
              </button>
            </div>
          </header>

          <div class="preview-modal__stage">
            <div
              class="preview-stage-frame"
              :class="[
                previewViewport === 'mobile' ? 'is-mobile' : 'is-desktop',
                { 'is-dark': previewTemplateCard.presentation.isDarkTheme }
              ]"
              :style="{
                '--tpl-primary': previewTemplateCard.presentation.palette[0],
                '--tpl-accent': previewTemplateCard.presentation.palette[1],
                '--tpl-soft': previewTemplateCard.presentation.palette[2],
                '--tpl-tint': previewTemplateCard.presentation.surfaceTint
              }"
            >
              <div class="stage-chrome">
                <span class="chrome-dots"><i></i><i></i><i></i></span>
                <span class="stage-url">https://thucphamthuytrang.site</span>
              </div>

              <div class="stage-body">
                <div class="stage-nav">
                  <div class="stage-brand">
                    <span class="stage-brand-icon">
                      <Stethoscope :size="14" aria-hidden="true" />
                    </span>
                    <strong>Phòng Khám Chuyên Khoa Mắt Ánh Sáng</strong>
                  </div>
                  <div v-if="previewViewport === 'desktop'" class="stage-links">
                    <span>Trang chủ</span>
                    <span>Dịch vụ</span>
                    <span>Bác sĩ</span>
                    <span>Bảng giá</span>
                  </div>
                  <span class="stage-cta-pill">Đặt lịch khám</span>
                </div>

                <div class="stage-hero">
                  <div class="stage-hero-copy">
                    <span class="stage-eyebrow">CHUYÊN KHOA {{ previewTemplateCard.presentation.specialty.toUpperCase() }}</span>
                    <h3>{{ previewTemplateCard.presentation.heroTitle }}</h3>
                    <p>{{ previewTemplateCard.presentation.heroSubtitle }}</p>
                    <div class="stage-hero-actions">
                      <span class="stage-primary-btn">
                        <CalendarCheck :size="14" aria-hidden="true" />
                        Đặt lịch khám ngay
                      </span>
                      <span class="stage-trust-note">
                        <ShieldCheck :size="13" aria-hidden="true" />
                        Không cần đăng nhập
                      </span>
                    </div>
                  </div>
                  <div class="stage-hero-card">
                    <div class="stage-hero-card-icon">
                      <Stethoscope :size="24" :stroke-width="1.8" aria-hidden="true" />
                    </div>
                    <strong>Bác sĩ chuyên khoa giàu kinh nghiệm</strong>
                    <span>Đặt lịch 60 giây · Trả kết quả trực tuyến</span>
                  </div>
                </div>

                <div class="stage-services-block">
                  <div class="stage-section-head">
                    <h4>Dịch vụ nổi bật</h4>
                    <span>Bảng giá công khai</span>
                  </div>
                  <div class="stage-services-grid">
                    <article
                      v-for="(serviceName, idx) in previewTemplateCard.presentation.sampleServices"
                      :key="serviceName"
                      class="stage-service-card"
                    >
                      <span class="stage-service-badge">{{ previewTemplateCard.presentation.specialty }}</span>
                      <strong>{{ serviceName }}</strong>
                      <span class="stage-service-price">{{ idx === 0 ? "350.000 ₫" : idx === 1 ? "650.000 ₫" : "950.000 ₫" }}</span>
                    </article>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <footer class="preview-modal__footer">
            <div class="preview-palette-summary">
              <span>Bảng màu mẫu:</span>
              <div class="palette-chips">
                <span v-for="hex in previewTemplateCard.presentation.palette" :key="hex" class="palette-chip">
                  <i :style="{ background: hex }"></i>
                  <code>{{ hex }}</code>
                </span>
              </div>
            </div>

            <div class="preview-modal__actions">
              <button type="button" class="modal-cancel-btn" @click="closePreviewModal">Đóng</button>
              <button type="button" class="modal-apply-btn" @click="applyFromPreview">
                <span>Chọn &amp; Áp dụng mẫu này</span>
                <ArrowRight :size="15" aria-hidden="true" />
              </button>
            </div>
          </footer>
        </section>
      </div>
    </Teleport>

    <TemplateApplyModesDialog
      :open="pendingApplyTemplate !== null"
      :template-name="pendingApplyTemplate?.presentation.displayName ?? ''"
      :supported-modes="pendingApplyTemplate?.raw.supportedModes ?? []"
      :preview-areas="templateDiffAreas"
      :preview-source="templateDiffSource"
      :palette="pendingApplyTemplate?.presentation.palette"
      @close="closeApplyDialog"
      @confirm="confirmApplyMode"
      @mode-change="handlePreviewModeChange"
    />
  </section>
</template>

<style scoped>
.template-library-shell {
  min-width: 0;
  display: grid;
  gap: 18px;
}

.template-library-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 244px minmax(0, 1fr);
  align-items: start;
  gap: 20px;
}

.filter-rail {
  min-width: 0;
  position: sticky;
  top: 20px;
  display: grid;
  gap: 18px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 16px;
  padding: 18px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
}

.filter-rail-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.filter-rail h2,
.filter-group h3,
.template-card h3,
.template-card p,
.template-note,
.empty-result p {
  margin: 0;
}

.filter-rail h2 {
  color: #0f172a;
  font-size: 14.5px;
  font-weight: 700;
}

.filter-reset-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 0;
  background: transparent;
  padding: 2px 4px;
  color: #0f766e;
  font: inherit;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
}

.filter-reset-link:hover {
  text-decoration: underline;
}

.filter-group {
  display: grid;
  gap: 6px;
}

.filter-group h3 {
  color: #64748b;
  font-size: 11.5px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
  margin-bottom: 2px;
}

.check-row {
  width: 100%;
  min-height: 32px;
  display: flex;
  align-items: center;
  gap: 9px;
  border: 0;
  border-radius: 8px;
  padding: 4px 6px;
  background: transparent;
  color: #334155;
  text-align: left;
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition: background-color 130ms ease, color 130ms ease;
}

.check-row:hover {
  background: #f8fafc;
}

.check-row--active {
  color: #0f766e;
  font-weight: 600;
}

.check-box {
  width: 17px;
  height: 17px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border: 1.5px solid #cbd5e1;
  border-radius: 5px;
  background: #ffffff;
  color: #ffffff;
}

.check-row--active .check-box {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
}

.theme-dot {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  flex-shrink: 0;
}

.mobile-filter-footer {
  display: none;
}

/* Nội dung chính */
.template-content {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.template-toolbar {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.template-tabs {
  display: flex;
  flex-wrap: wrap;
  gap: 4px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 4px;
  background: #ffffff;
}

.template-tabs button {
  min-height: 36px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, color 140ms ease;
}

.template-tabs button:hover:not(.template-tab--active) {
  background: #f1f5f9;
  color: #0f172a;
}

.template-tabs .template-tab--active {
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-weight: 700;
}

.toolbar-search-row {
  display: flex;
  align-items: center;
  gap: 8px;
  flex: 1 1 280px;
  max-width: 400px;
  min-width: 0;
}

.template-search {
  min-width: 0;
  flex: 1;
  min-height: 42px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 10px 0 12px;
  background: #ffffff;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.template-search:focus-within {
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.18);
}

.search-icon {
  color: #64748b;
  flex-shrink: 0;
}

.template-search input {
  min-width: 0;
  width: 100%;
  border: 0;
  outline: 0;
  background: transparent;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
}

.template-search input::placeholder {
  color: #94a3b8;
}

.search-clear {
  width: 24px;
  height: 24px;
  border: 0;
  border-radius: 999px;
  background: #f1f5f9;
  color: #475569;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  cursor: pointer;
}

.mobile-filter-toggle {
  display: none;
}

.template-note {
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 12px 14px;
  background: #ffffff;
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

.template-note--success {
  border-color: #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
  font-weight: 600;
}

.template-note--danger {
  border-color: #fecaca;
  background: #fef2f2;
  color: #dc2626;
  font-weight: 600;
}

/* Lưới thẻ giao diện */
.template-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(340px, 1fr));
  gap: 18px;
}

.empty-result {
  grid-column: 1 / -1;
  border: 1px dashed #cbd5e1;
  border-radius: 16px;
  padding: 32px 20px;
  background: #ffffff;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
  color: #475569;
  font-size: 13.5px;
}

.empty-reset-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  border: 1px solid #99f6e4;
  border-radius: 10px;
  padding: 0 14px;
  background: #f0fdfa;
  color: #0f766e;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.template-card {
  min-width: 0;
  display: flex;
  flex-direction: column;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  padding: 14px;
  background: #ffffff;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
  transition: transform 160ms ease, box-shadow 160ms ease, border-color 160ms ease;
}

.template-card:hover {
  transform: translateY(-2px);
  border-color: #99f6e4;
  box-shadow: 0 10px 24px rgba(13, 148, 136, 0.09);
}

.template-card--applied {
  border: 2px solid var(--color-brand-primary, #0d9488);
  padding: 13px;
}

/* Mini Browser Mockup */
.mini-browser {
  position: relative;
  min-height: 214px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  overflow: hidden;
  display: flex;
  flex-direction: column;
  background: var(--tpl-tint, #f0fdfa);
}

.mini-browser--dark {
  background: #0f172a;
  border-color: #334155;
}

.thumb-specialty-badge,
.thumb-applied-badge {
  position: absolute;
  top: 28px;
  z-index: 2;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border-radius: 999px;
  padding: 2px 8px;
  font-size: 10px;
  font-weight: 700;
  box-shadow: 0 2px 6px rgba(15, 23, 42, 0.12);
}

.thumb-specialty-badge {
  left: 8px;
  background: rgba(255, 255, 255, 0.94);
  color: #0f172a;
}

.thumb-applied-badge {
  right: 8px;
  background: #059669;
  color: #ffffff;
}

.mini-browser__chrome {
  height: 22px;
  padding: 0 8px;
  display: flex;
  align-items: center;
  gap: 8px;
  background: #f1f5f9;
  border-bottom: 1px solid #e2e8f0;
  flex-shrink: 0;
}

.mini-browser--dark .mini-browser__chrome {
  background: #1e293b;
  border-bottom-color: #334155;
}

.chrome-dots {
  display: inline-flex;
  gap: 4px;
}

.chrome-dots i {
  width: 6px;
  height: 6px;
  border-radius: 999px;
  background: #cbd5e1;
}

.chrome-dots i:nth-child(1) { background: #fca5a5; }
.chrome-dots i:nth-child(2) { background: #fcd34d; }
.chrome-dots i:nth-child(3) { background: #6ee7b7; }

.chrome-url {
  flex: 1;
  min-width: 0;
  border-radius: 4px;
  padding: 1px 6px;
  background: #ffffff;
  color: #64748b;
  font-family: "JetBrains Mono", monospace;
  font-size: 9px;
  text-align: center;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mini-browser--dark .chrome-url {
  background: #0f172a;
  color: #94a3b8;
}

.mini-browser__canvas {
  flex: 1;
  padding: 28px 10px 10px;
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 7px;
}

.mini-nav {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 6px;
  padding: 4px 7px;
  border-radius: 6px;
  background: rgba(255, 255, 255, 0.92);
}

.mini-browser--dark .mini-nav {
  background: rgba(30, 41, 59, 0.92);
}

.mini-brand {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.mini-brand-mark {
  width: 10px;
  height: 10px;
  border-radius: 3px;
  background: var(--tpl-primary);
}

.mini-brand-line {
  width: 34px;
  height: 4px;
  border-radius: 999px;
  background: #94a3b8;
}

.mini-nav-links {
  display: inline-flex;
  gap: 4px;
}

.mini-nav-links i {
  width: 14px;
  height: 3px;
  border-radius: 999px;
  background: #cbd5e1;
}

.mini-nav-cta {
  padding: 2px 6px;
  border-radius: 999px;
  background: var(--tpl-primary);
  color: #ffffff;
  font-size: 8px;
  font-weight: 700;
}

.mini-hero {
  display: grid;
  grid-template-columns: minmax(0, 1.35fr) 54px;
  align-items: center;
  gap: 8px;
  padding: 6px 8px;
  border-radius: 8px;
  background: linear-gradient(135deg, var(--tpl-soft) 0%, #ffffff 100%);
  border: 1px solid rgba(15, 23, 42, 0.05);
}

.mini-browser--dark .mini-hero {
  background: linear-gradient(135deg, #1e293b 0%, #0f172a 100%);
  border-color: #334155;
}

.mini-hero-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.mini-hero-eyebrow {
  color: var(--tpl-primary);
  font-size: 7.5px;
  font-weight: 700;
  text-transform: uppercase;
}

.mini-browser--dark .mini-hero-eyebrow {
  color: #2dd4bf;
}

.mini-hero-copy strong {
  color: #0f172a;
  font-size: 10px;
  font-weight: 700;
  line-height: 1.25;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mini-browser--dark .mini-hero-copy strong {
  color: #f8fafc;
}

.mini-hero-sub {
  color: #475569;
  font-size: 8px;
  line-height: 1.25;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mini-browser--dark .mini-hero-sub {
  color: #94a3b8;
}

.mini-hero-btn {
  justify-self: start;
  margin-top: 2px;
  padding: 2px 7px;
  border-radius: 999px;
  background: var(--tpl-primary);
  color: #ffffff;
  font-size: 7.5px;
  font-weight: 700;
}

.mini-hero-visual {
  width: 50px;
  height: 50px;
  border-radius: 10px;
  background: var(--tpl-primary);
  color: #ffffff;
  display: grid;
  place-items: center;
  justify-self: end;
}

.mini-services {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
}

.mini-service-tile {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 5px;
  padding: 6px 7px;
  border-radius: 6px;
  background: rgba(255, 255, 255, 0.94);
  border: 1px solid rgba(15, 23, 42, 0.06);
}

.mini-browser--dark .mini-service-tile {
  background: #1e293b;
  border-color: #334155;
}

.mini-service-dot {
  width: 6px;
  height: 6px;
  border-radius: 999px;
  background: var(--tpl-accent);
  flex-shrink: 0;
}

.mini-service-tile span:last-child {
  font-size: 9px;
  line-height: 12px;
  font-weight: 600;
  color: #334155;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mini-browser--dark .mini-service-tile span:last-child {
  color: #cbd5e1;
}

/* Nội dung card */
.template-card-body {
  min-width: 0;
  display: grid;
  gap: 4px;
  flex: 1;
}

.card-title-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.template-card h3 {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  color: #0f172a;
  font-size: 15px;
  font-weight: 700;
}

.palette-dots {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex-shrink: 0;
}

.palette-dots span {
  width: 11px;
  height: 11px;
  border-radius: 999px;
  border: 1px solid rgba(15, 23, 42, 0.12);
}

.card-meta {
  color: #0f766e;
  font-size: 12px;
  font-weight: 600;
}

.card-tagline {
  color: #64748b;
  font-size: 12.5px;
  line-height: 18px;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.template-card-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  padding-top: 6px;
  border-top: 1px solid #f1f5f9;
}

.preview-btn,
.apply-btn {
  min-height: 38px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 10px;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  white-space: nowrap;
  cursor: pointer;
  transition: all 140ms ease;
}

.preview-btn {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.preview-btn:hover {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.apply-btn {
  border: 0;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.apply-btn:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.apply-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

/* Modal Xem trước */
.preview-modal-backdrop {
  position: fixed;
  inset: 0;
  z-index: 120;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 20px;
  background: rgba(15, 23, 42, 0.65);
  backdrop-filter: blur(3px);
}

.preview-modal {
  width: min(1040px, 100%);
  max-height: calc(100vh - 40px);
  display: flex;
  flex-direction: column;
  border-radius: 20px;
  background: #ffffff;
  box-shadow: 0 24px 60px rgba(15, 23, 42, 0.25);
  overflow: hidden;
}

.preview-modal__head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 16px 22px;
  border-bottom: 1px solid #e2e8f0;
}

.preview-modal__info {
  display: grid;
  gap: 4px;
}

.preview-modal__badges {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.modal-specialty-chip,
.modal-layout-chip,
.modal-applied-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 2px 9px;
  border-radius: 999px;
  font-size: 11px;
  font-weight: 700;
}

.modal-specialty-chip {
  background: #f0fdfa;
  color: #0f766e;
  border: 1px solid #99f6e4;
}

.modal-layout-chip {
  background: #f1f5f9;
  color: #475569;
}

.modal-applied-chip {
  background: #ecfdf5;
  color: #047857;
}

.preview-modal__head h2 {
  margin: 0;
  color: #0f172a;
  font-size: 18px;
  font-weight: 700;
}

.preview-modal__controls {
  display: flex;
  align-items: center;
  gap: 10px;
}

.viewport-switcher {
  display: inline-flex;
  gap: 4px;
  padding: 4px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  background: #f8fafc;
}

.viewport-switcher button {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 0;
  border-radius: 7px;
  padding: 0 12px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.viewport-switcher button.is-active {
  background: #0d9488;
  color: #ffffff;
}

.modal-close-btn {
  width: 38px;
  height: 38px;
  display: grid;
  place-items: center;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  color: #475569;
  cursor: pointer;
}

.modal-close-btn:hover {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.preview-modal__stage {
  flex: 1;
  overflow: auto;
  padding: 20px;
  background: #f1f5f9;
  display: flex;
  justify-content: center;
}

.preview-stage-frame {
  width: 100%;
  border: 1px solid #cbd5e1;
  border-radius: 14px;
  background: #ffffff;
  overflow: hidden;
  box-shadow: 0 12px 30px rgba(15, 23, 42, 0.1);
  transition: width 200ms ease;
}

.preview-stage-frame.is-mobile {
  width: min(375px, 100%);
  border-width: 6px;
  border-color: #1e293b;
  border-radius: 26px;
}

.preview-stage-frame.is-dark {
  background: #0f172a;
  color: #f8fafc;
}

.stage-chrome {
  height: 34px;
  padding: 0 12px;
  display: flex;
  align-items: center;
  gap: 10px;
  background: #f8fafc;
  border-bottom: 1px solid #e2e8f0;
}

.preview-stage-frame.is-dark .stage-chrome {
  background: #1e293b;
  border-bottom-color: #334155;
}

.stage-url {
  flex: 1;
  border-radius: 6px;
  padding: 3px 10px;
  background: #ffffff;
  color: #64748b;
  font-family: "JetBrains Mono", monospace;
  font-size: 11px;
  text-align: center;
}

.preview-stage-frame.is-dark .stage-url {
  background: #0f172a;
  color: #94a3b8;
}

.stage-body {
  padding: 18px;
  display: grid;
  gap: 18px;
  background: var(--tpl-tint);
}

.preview-stage-frame.is-dark .stage-body {
  background: #0f172a;
}

.stage-nav {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 10px 14px;
  border-radius: 12px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
}

.preview-stage-frame.is-dark .stage-nav {
  background: #1e293b;
  border-color: #334155;
}

.stage-brand {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 13px;
}

.stage-brand-icon {
  width: 26px;
  height: 26px;
  border-radius: 8px;
  background: var(--tpl-primary);
  color: #ffffff;
  display: grid;
  place-items: center;
}

.stage-links {
  display: inline-flex;
  gap: 16px;
  color: #475569;
  font-size: 12.5px;
  font-weight: 600;
}

.preview-stage-frame.is-dark .stage-links {
  color: #cbd5e1;
}

.stage-cta-pill {
  padding: 6px 12px;
  border-radius: 999px;
  background: var(--tpl-primary);
  color: #ffffff;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.stage-hero {
  display: grid;
  grid-template-columns: minmax(0, 1.35fr) minmax(210px, 0.85fr);
  gap: 18px;
  align-items: center;
  padding: 20px;
  border-radius: 16px;
  background: linear-gradient(135deg, var(--tpl-soft) 0%, #ffffff 100%);
  border: 1px solid rgba(15, 23, 42, 0.06);
}

.preview-stage-frame.is-mobile .stage-hero {
  grid-template-columns: 1fr;
  padding: 16px;
}

.preview-stage-frame.is-dark .stage-hero {
  background: linear-gradient(135deg, #1e293b 0%, #0f172a 100%);
  border-color: #334155;
}

.stage-hero-copy {
  display: grid;
  gap: 8px;
}

.stage-eyebrow {
  color: var(--tpl-primary);
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.preview-stage-frame.is-dark .stage-eyebrow {
  color: #2dd4bf;
}

.stage-hero-copy h3 {
  margin: 0;
  font-size: 20px;
  line-height: 1.3;
  font-weight: 800;
  color: #0f172a;
}

.preview-stage-frame.is-dark .stage-hero-copy h3 {
  color: #f8fafc;
}

.stage-hero-copy p {
  margin: 0;
  font-size: 13px;
  line-height: 1.55;
  color: #475569;
}

.preview-stage-frame.is-dark .stage-hero-copy p {
  color: #cbd5e1;
}

.stage-hero-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  margin-top: 4px;
}

.stage-primary-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 9px 14px;
  border-radius: 999px;
  background: var(--tpl-primary);
  color: #ffffff;
  font-size: 12.5px;
  font-weight: 700;
}

.stage-trust-note {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: #0f766e;
  font-size: 12px;
  font-weight: 600;
}

.preview-stage-frame.is-dark .stage-trust-note {
  color: #5eead4;
}

.stage-hero-card {
  padding: 16px;
  border-radius: 14px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  display: grid;
  gap: 6px;
}

.preview-stage-frame.is-dark .stage-hero-card {
  background: #1e293b;
  border-color: #334155;
}

.stage-hero-card-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: var(--tpl-primary);
  color: #ffffff;
  display: grid;
  place-items: center;
}

.stage-hero-card strong {
  font-size: 13.5px;
  color: #0f172a;
}

.preview-stage-frame.is-dark .stage-hero-card strong {
  color: #f8fafc;
}

.stage-hero-card span {
  font-size: 12px;
  color: #64748b;
}

.stage-services-block {
  display: grid;
  gap: 10px;
}

.stage-section-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.stage-section-head h4 {
  margin: 0;
  font-size: 14px;
  font-weight: 700;
}

.stage-section-head span {
  font-size: 12px;
  color: #64748b;
}

.stage-services-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 10px;
}

.preview-stage-frame.is-mobile .stage-services-grid {
  grid-template-columns: 1fr;
}

.stage-service-card {
  padding: 12px;
  border-radius: 12px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  display: grid;
  gap: 6px;
}

.preview-stage-frame.is-dark .stage-service-card {
  background: #1e293b;
  border-color: #334155;
}

.stage-service-badge {
  justify-self: start;
  padding: 2px 8px;
  border-radius: 999px;
  background: var(--tpl-soft);
  color: var(--tpl-primary);
  font-size: 10.5px;
  font-weight: 700;
}

.stage-service-card strong {
  font-size: 13px;
}

.stage-service-price {
  color: var(--tpl-primary);
  font-size: 13px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.preview-stage-frame.is-dark .stage-service-price {
  color: #2dd4bf;
}

.preview-modal__footer {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 14px 22px;
  border-top: 1px solid #e2e8f0;
  background: #ffffff;
}

.preview-palette-summary {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  font-size: 12.5px;
  color: #475569;
  font-weight: 600;
}

.palette-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.palette-chip {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 3px 8px;
  border-radius: 999px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
}

.palette-chip i {
  width: 10px;
  height: 10px;
  border-radius: 999px;
}

.palette-chip code {
  font-family: "JetBrains Mono", monospace;
  font-size: 11px;
  color: #334155;
}

.preview-modal__actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.modal-cancel-btn,
.modal-apply-btn {
  min-height: 42px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border-radius: 10px;
  padding: 0 18px;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.modal-cancel-btn {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.modal-apply-btn {
  border: 0;
  background: #0d9488;
  color: #ffffff;
}

.modal-apply-btn:hover {
  background: #0f766e;
}

@media (max-width: 820px) {
  .template-library-page {
    grid-template-columns: minmax(0, 1fr);
    gap: 14px;
  }

  .template-grid {
    grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
  }

  .filter-rail {
    display: none;
    position: static;
    order: 0;
  }

  .filter-rail.filter-rail--mobile-open {
    display: grid;
  }

  .mobile-filter-footer {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
    padding-top: 8px;
    border-top: 1px solid #f1f5f9;
  }

  .mobile-filter-reset,
  .mobile-filter-done {
    min-height: 44px;
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    border-radius: 10px;
    font: inherit;
    font-size: 13px;
    font-weight: 700;
    cursor: pointer;
  }

  .mobile-filter-reset {
    border: 1px solid #cbd5e1;
    background: #ffffff;
    color: #0f172a;
  }

  .mobile-filter-done {
    border: 0;
    background: #0d9488;
    color: #ffffff;
  }

  .toolbar-search-row {
    width: 100%;
    max-width: none;
  }

  .template-search {
    min-height: 44px;
  }

  .mobile-filter-toggle {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    min-height: 44px;
    padding: 0 13px;
    border: 1px solid #cbd5e1;
    border-radius: 10px;
    background: #ffffff;
    color: #0f172a;
    font: inherit;
    font-size: 13px;
    font-weight: 600;
    white-space: nowrap;
    flex-shrink: 0;
    cursor: pointer;
  }

  .mobile-filter-toggle.is-active {
    border-color: #0d9488;
    background: #f0fdfa;
    color: #0f766e;
  }

  .template-tabs {
    width: 100%;
    display: grid;
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }

  .template-tabs button {
    min-height: 40px;
    padding: 0 6px;
    font-size: 12px;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .preview-btn,
  .apply-btn {
    min-height: 44px;
  }
}

@media (max-width: 600px) {
  .template-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .preview-modal-backdrop {
    padding: 10px;
  }

  .preview-modal__head,
  .preview-modal__footer {
    padding: 14px;
  }

  .preview-modal__actions {
    width: 100%;
    display: grid;
    grid-template-columns: 1fr;
  }
}
</style>
