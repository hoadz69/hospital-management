<script setup lang="ts">
import {
  ArrowDown,
  ArrowUp,
  BadgeDollarSign,
  BookOpen,
  Building2,
  CheckCircle2,
  ChevronDown,
  CornerDownRight,
  HelpCircle,
  Home,
  Lock,
  Phone,
  Plus,
  Save,
  Sparkles,
  Stethoscope,
  Trash2,
  UserRoundCheck,
  X
} from "lucide-vue-next";
import type {
  WebsiteNavigationItem,
  WebsitePage,
  WebsitePageMutationRequest,
  WebsitePageSection,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest
} from "@clinic-saas/shared-types";
import { computed, onMounted, ref, type Component } from "vue";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import {
  builderNavigationRows,
  getBuilderNavigationVisibilityCounts,
  sanitizeBuilderNavigationVisibility,
  toggleBuilderNavigationVisibility,
  type BuilderNavigationRow,
  type BuilderNavigationVisibility,
  type BuilderNavigationVisibilityTarget
} from "../components/websiteBuilderContentModel";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

const CANONICAL_PAGE_ORDER = [
  "home",
  "services",
  "doctors",
  "pricing",
  "about",
  "blog",
  "faq",
  "contact"
] as const;

const PAGE_METADATA: Record<string, { label: string; icon: Component }> = {
  home: { label: "Trang chủ", icon: Home },
  services: { label: "Dịch vụ", icon: Stethoscope },
  doctors: { label: "Đội ngũ bác sĩ", icon: UserRoundCheck },
  pricing: { label: "Bảng giá dịch vụ", icon: BadgeDollarSign },
  about: { label: "Giới thiệu", icon: Building2 },
  blog: { label: "Kiến thức sức khỏe", icon: BookOpen },
  faq: { label: "Câu hỏi thường gặp", icon: HelpCircle },
  contact: { label: "Liên hệ", icon: Phone }
};

const DEFAULT_SERVICES_CHILDREN: readonly BuilderNavigationRow[] = [
  {
    id: "service-general",
    label: "Khám tổng quát",
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  },
  {
    id: "service-cardiology",
    label: "Tim mạch",
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  }
];

const navigationRows = ref<BuilderNavigationRow[]>(normalizeNavigationRows(undefined));
const selectedPageId = ref<string>("home");
const actionFeedback = ref<{ tone: "success" | "info" | "error"; message: string } | null>(null);
const pages = ref<WebsitePage[]>([]);
const settings = ref<WebsiteSettings | null>(null);
const selectedPage = ref<WebsitePage | null>(null);
const isLoadingPages = ref(false);
const isSavingPage = ref(false);
const pageTitleDraft = ref("");
const pageSubtitleDraft = ref("");
const publishStatusDraft = ref("draft");

// Trạng thái thêm mục con inline theo mục cấp 1
const addingChildForParentId = ref<string | null>(null);
const newChildLabel = ref("");

const visiblePages = computed(() =>
  CANONICAL_PAGE_ORDER.map((id) => ({
    id,
    label: PAGE_METADATA[id]?.label ?? id,
    icon: PAGE_METADATA[id]?.icon ?? Home,
    isPersisted: pages.value.some((page) => page.pageKey === id),
    isSelected: id === selectedPageId.value
  }))
);

const selectedPageLabel = computed(
  () => PAGE_METADATA[selectedPageId.value]?.label ?? selectedPageId.value
);

const nextDraftPage = computed(
  () => visiblePages.value.find((option) => !option.isPersisted) ?? null
);

const visibilityCounts = computed(() => getBuilderNavigationVisibilityCounts(navigationRows.value));

function isLockedHomeRow(row: BuilderNavigationRow): boolean {
  return row.id === "home";
}

function normalizeNavigationRows(source: WebsiteNavigationItem[] | undefined): BuilderNavigationRow[] {
  const baseRows: BuilderNavigationRow[] =
    !source || source.length === 0
      ? builderNavigationRows.map((row) => ({
          ...row,
          visibility: sanitizeBuilderNavigationVisibility(row.visibility, row.id === "home")
        }))
      : [...source]
          .sort((left, right) => left.order - right.order)
          .map((item) => ({
            id: item.itemKey,
            label: item.label,
            level: item.level === 1 ? (1 as const) : (0 as const),
            visibility: sanitizeBuilderNavigationVisibility(
              {
                nav: item.showInNav,
                footer: item.showInFooter,
                hidden: item.isHidden
              },
              item.itemKey === "home"
            )
          }));

  // Đảm bảo Trang chủ luôn nằm ở vị trí #1 và không thể ẩn
  const homeIndex = baseRows.findIndex((row) => row.id === "home");
  let ordered: BuilderNavigationRow[];
  if (homeIndex >= 0) {
    const [homeRow] = baseRows.splice(homeIndex, 1);
    ordered = [
      {
        ...homeRow,
        level: 0,
        visibility: sanitizeBuilderNavigationVisibility(homeRow.visibility, true)
      },
      ...baseRows
    ];
  } else {
    ordered = [
      {
        id: "home",
        label: "Trang chủ",
        level: 0,
        visibility: { nav: true, footer: false, hidden: false }
      },
      ...baseRows
    ];
  }

  // Nếu mục Dịch vụ chưa có mục con cấp 2 từ API thì bổ sung sẵn 2 mục con tiêu chuẩn
  const servicesIdx = ordered.findIndex((row) => row.id === "services" && row.level === 0);
  if (servicesIdx >= 0) {
    const nextRow = ordered[servicesIdx + 1];
    if (!nextRow || nextRow.level !== 1) {
      ordered.splice(
        servicesIdx + 1,
        0,
        ...DEFAULT_SERVICES_CHILDREN.map((child) => ({
          ...child,
          visibility: { ...child.visibility }
        }))
      );
    }
  }

  return ordered;
}

function getParentBlockEndIndex(rows: BuilderNavigationRow[], parentIndex: number): number {
  let end = parentIndex;
  while (end + 1 < rows.length && rows[end + 1].level === 1) {
    end += 1;
  }
  return end;
}

function getParentIndexOfChild(rows: BuilderNavigationRow[], childIndex: number): number {
  for (let i = childIndex - 1; i >= 0; i -= 1) {
    if (rows[i].level === 0) {
      return i;
    }
  }
  return 0;
}

function canMoveRow(index: number, direction: "up" | "down"): boolean {
  const rows = navigationRows.value;
  const row = rows[index];
  if (!row || isLockedHomeRow(row)) {
    return false;
  }

  if (row.level === 1) {
    const parentIdx = getParentIndexOfChild(rows, index);
    const blockEnd = getParentBlockEndIndex(rows, parentIdx);
    return direction === "up" ? index > parentIdx + 1 : index < blockEnd;
  }

  // Cấp 0: không được vượt lên trên Trang chủ (index 0)
  if (direction === "up") {
    let prevParent = -1;
    for (let i = index - 1; i >= 0; i -= 1) {
      if (rows[i].level === 0) {
        prevParent = i;
        break;
      }
    }
    return prevParent > 0;
  }

  const blockEnd = getParentBlockEndIndex(rows, index);
  return blockEnd < rows.length - 1;
}

function moveNavigationRow(index: number, direction: "up" | "down") {
  if (!canMoveRow(index, direction)) {
    return;
  }

  const rows = [...navigationRows.value];
  const row = rows[index];

  if (row.level === 1) {
    const targetIndex = direction === "up" ? index - 1 : index + 1;
    [rows[index], rows[targetIndex]] = [rows[targetIndex], rows[index]];
    navigationRows.value = rows;
    return;
  }

  const blockEnd = getParentBlockEndIndex(rows, index);
  const blockLength = blockEnd - index + 1;
  const block = rows.splice(index, blockLength);

  if (direction === "up") {
    let prevParent = 1;
    for (let i = index - 1; i >= 1; i -= 1) {
      if (rows[i].level === 0) {
        prevParent = i;
        break;
      }
    }
    rows.splice(prevParent, 0, ...block);
  } else {
    const nextBlockEnd = getParentBlockEndIndex(rows, index);
    rows.splice(nextBlockEnd + 1, 0, ...block);
  }

  navigationRows.value = rows;
}

function visibilityState(visibility: BuilderNavigationVisibility, key: keyof BuilderNavigationVisibility) {
  return visibility[key] ? "active" : "inactive";
}

function handleToggleVisibility(rowId: string, target: BuilderNavigationVisibilityTarget) {
  navigationRows.value = navigationRows.value.map((row) =>
    row.id === rowId
      ? {
          ...row,
          visibility: toggleBuilderNavigationVisibility(row.visibility, target, isLockedHomeRow(row))
        }
      : row
  );
}

function openAddChildForm(parentId: string) {
  if (addingChildForParentId.value === parentId) {
    addingChildForParentId.value = null;
    newChildLabel.value = "";
    return;
  }
  addingChildForParentId.value = parentId;
  newChildLabel.value = "";
}

function confirmAddChild(parentId: string) {
  const label = newChildLabel.value.trim();
  if (!label) {
    return;
  }

  const rows = [...navigationRows.value];
  const parentIndex = rows.findIndex((row) => row.id === parentId && row.level === 0);
  if (parentIndex < 0) {
    return;
  }

  const insertAt = getParentBlockEndIndex(rows, parentIndex) + 1;
  const slug = label
    .toLowerCase()
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-|-$/g, "");

  rows.splice(insertAt, 0, {
    id: `${parentId}-${slug || Date.now()}`,
    label,
    level: 1,
    visibility: { nav: true, footer: false, hidden: false }
  });

  navigationRows.value = rows;
  addingChildForParentId.value = null;
  newChildLabel.value = "";
  actionFeedback.value = {
    tone: "success",
    message: `Đã thêm mục con "${label}". Nhấn "Lưu cấu trúc menu" để đồng bộ lên Website.`
  };
}

function removeChildRow(rowId: string) {
  const target = navigationRows.value.find((row) => row.id === rowId);
  if (!target || target.level !== 1) {
    return;
  }
  navigationRows.value = navigationRows.value.filter((row) => row.id !== rowId);
  actionFeedback.value = {
    tone: "info",
    message: `Đã xóa mục con "${target.label}". Nhấn "Lưu cấu trúc menu" để áp dụng.`
  };
}

function isLastChildOfParent(index: number): boolean {
  const rows = navigationRows.value;
  const current = rows[index];
  if (!current || current.level !== 0) {
    return false;
  }
  return getParentBlockEndIndex(rows, index) === index;
}

function shouldRenderInlineAddFormAfter(index: number): boolean {
  if (!addingChildForParentId.value) {
    return false;
  }
  const rows = navigationRows.value;
  const parentIndex = rows.findIndex((r) => r.id === addingChildForParentId.value && r.level === 0);
  if (parentIndex < 0) {
    return false;
  }
  return getParentBlockEndIndex(rows, parentIndex) === index;
}

function toNavigationItems(): WebsiteNavigationItem[] {
  return navigationRows.value.map((row, index) => ({
    itemKey: row.id,
    label: row.label,
    order: index + 1,
    level: row.level,
    showInNav: row.visibility.nav,
    showInFooter: row.visibility.footer,
    isHidden: row.visibility.hidden
  }));
}

function buildSettingsPayload(): WebsiteSettingsUpdateRequest | null {
  if (!settings.value) {
    return null;
  }

  return {
    themeKey: settings.value.themeKey,
    logoUrl: settings.value.logoUrl,
    faviconUrl: settings.value.faviconUrl,
    brandColors: settings.value.brandColors,
    contactInfo: settings.value.contactInfo,
    socialLinks: settings.value.socialLinks,
    seoMeta: settings.value.seoMeta,
    customDomain: settings.value.customDomain,
    homepageModules: settings.value.homepageModules,
    navigationItems: toNavigationItems()
  };
}

function resolvePrimarySection(page: WebsitePage): WebsitePageSection {
  return (
    page.sections[0] ?? {
      sectionKey: "hero",
      componentType: "HeroPrimary",
      content: {}
    }
  );
}

function syncDraftFromPage(page: WebsitePage) {
  const section = resolvePrimarySection(page);
  pageTitleDraft.value = section.content.title ?? "";
  pageSubtitleDraft.value = section.content.subtitle ?? "";
  publishStatusDraft.value = page.publishStatus || "draft";
}

function buildPagePayload(): WebsitePageMutationRequest {
  const existingSections = selectedPage.value?.sections ?? [];
  const primarySection = resolvePrimarySection(
    selectedPage.value ?? {
      tenantId: "",
      pageKey: selectedPageId.value,
      sections: [],
      publishStatus: "draft",
      lastModifiedAt: ""
    }
  );
  const updatedPrimarySection: WebsitePageSection = {
    ...primarySection,
    content: {
      ...primarySection.content,
      title: pageTitleDraft.value.trim() || selectedPageLabel.value,
      subtitle: pageSubtitleDraft.value.trim()
    }
  };

  return {
    sections: existingSections.length > 0 ? [updatedPrimarySection, ...existingSections.slice(1)] : [updatedPrimarySection],
    publishStatus: publishStatusDraft.value.trim() || "draft"
  };
}

async function loadPage(pageId: string) {
  selectedPageId.value = pageId;
  isLoadingPages.value = true;
  const label = PAGE_METADATA[pageId]?.label ?? pageId;

  try {
    const page = await websiteSettingsClient.getPage(pageId);
    selectedPage.value = page;
    syncDraftFromPage(page);
  } catch (error) {
    selectedPage.value = null;
    pageTitleDraft.value = label;
    pageSubtitleDraft.value = "";
    actionFeedback.value = {
      tone: "error",
      message: error instanceof Error ? error.message : `Không thể tải nội dung trang "${label}".`
    };
  } finally {
    isLoadingPages.value = false;
  }
}

async function selectPage(pageId: string) {
  await loadPage(pageId);
}

async function loadPages() {
  isLoadingPages.value = true;

  try {
    const [snapshot, loadedPages] = await Promise.all([
      websiteSettingsClient.loadWebsiteSettings(),
      websiteSettingsClient.listPages()
    ]);
    settings.value = snapshot.settings;
    navigationRows.value = normalizeNavigationRows(snapshot.settings.navigationItems);
    pages.value = loadedPages;
    await loadPage("home");
  } catch (error) {
    pages.value = [];
    await loadPage("home");
    if (!selectedPage.value) {
      actionFeedback.value = {
        tone: "error",
        message: error instanceof Error ? error.message : "Không thể tải danh sách trang của Website."
      };
    }
  } finally {
    isLoadingPages.value = false;
  }
}

async function saveNavigationSettings() {
  const payload = buildSettingsPayload();
  if (!payload) {
    actionFeedback.value = {
      tone: "error",
      message: "Chưa tải được cấu hình Website. Vui lòng tải lại trang."
    };
    return;
  }

  isSavingPage.value = true;
  try {
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(payload);
    settings.value = snapshot.settings;
    navigationRows.value = normalizeNavigationRows(snapshot.settings.navigationItems);
    actionFeedback.value = {
      tone: "success",
      message: "Đã lưu cấu trúc menu điều hướng 2 tầng thành công."
    };
  } catch (error) {
    actionFeedback.value = {
      tone: "error",
      message: error instanceof Error ? error.message : "Không thể lưu cấu trúc menu."
    };
  } finally {
    isSavingPage.value = false;
  }
}

async function saveCurrentPage() {
  isSavingPage.value = true;
  try {
    const page = await websiteSettingsClient.upsertPage(selectedPageId.value, buildPagePayload());
    selectedPage.value = page;
    syncDraftFromPage(page);
    pages.value = pages.value.some((item) => item.pageKey === page.pageKey)
      ? pages.value.map((item) => (item.pageKey === page.pageKey ? page : item))
      : [...pages.value, page];
    actionFeedback.value = {
      tone: "success",
      message: `Đã lưu nội dung trang "${selectedPageLabel.value}" thành công.`
    };
  } catch (error) {
    actionFeedback.value = {
      tone: "error",
      message: error instanceof Error ? error.message : `Không thể lưu nội dung trang "${selectedPageLabel.value}".`
    };
  } finally {
    isSavingPage.value = false;
  }
}

async function addDraftPage() {
  if (!nextDraftPage.value) {
    actionFeedback.value = {
      tone: "info",
      message: "Tất cả các trang tiêu chuẩn của phòng khám đã được khởi tạo."
    };
    return;
  }

  selectedPageId.value = nextDraftPage.value.id;
  selectedPage.value = null;
  pageTitleDraft.value = nextDraftPage.value.label;
  pageSubtitleDraft.value = `Thông tin giới thiệu chính thức cho trang ${nextDraftPage.value.label}.`;
  publishStatusDraft.value = "draft";
  await saveCurrentPage();
}

onMounted(loadPages);
</script>

<template>
  <section class="menu-content-page" aria-labelledby="menu-content-title">
    <WebsiteSubpageHeader current-label="Menu & Nội dung Website" />

    <div
      v-if="actionFeedback"
      class="feedback-banner"
      :class="`feedback-banner--${actionFeedback.tone}`"
      role="status"
      aria-live="polite"
    >
      <CheckCircle2 v-if="actionFeedback.tone === 'success'" :size="16" aria-hidden="true" />
      <Sparkles v-else :size="16" aria-hidden="true" />
      <span>{{ actionFeedback.message }}</span>
      <button type="button" class="feedback-close" aria-label="Đóng thông báo" @click="actionFeedback = null">
        <X :size="14" />
      </button>
    </div>

    <!-- Cột trái: Danh sách trang (Trang chủ luôn ở #1, Mobile thành chip cuộn ngang) -->
    <aside class="pages-panel" aria-labelledby="menu-content-title">
      <header>
        <h2 id="menu-content-title">Danh sách trang</h2>
        <span class="page-count-badge">{{ visiblePages.length }} trang</span>
      </header>

      <div class="page-list" role="tablist" aria-label="Chọn trang để chỉnh sửa nội dung">
        <button
          v-for="(page, index) in visiblePages"
          :key="page.id"
          type="button"
          role="tab"
          class="page-row"
          :class="{ 'is-selected': selectedPageId === page.id }"
          :aria-selected="selectedPageId === page.id"
          @click="selectPage(page.id)"
        >
          <span class="page-icon-wrap" aria-hidden="true">
            <component :is="page.icon" :size="15" :stroke-width="2" />
          </span>
          <strong>{{ page.label }}</strong>
          <span v-if="index === 0" class="home-index-pill">#1</span>
        </button>
      </div>

      <button
        class="add-page-button"
        type="button"
        :disabled="isLoadingPages || isSavingPage || !nextDraftPage"
        @click="addDraftPage"
      >
        <Plus :size="14" aria-hidden="true" />
        <span>{{ nextDraftPage ? `Tạo trang ${nextDraftPage.label}` : "Đã đủ toàn bộ trang" }}</span>
      </button>
    </aside>

    <!-- Cột phải: Chỉnh sửa nội dung trang & Cây menu 2 tầng -->
    <section class="navigation-panel" aria-labelledby="navigation-tree-title">
      <!-- Khối 1: Nội dung mở đầu của trang đang chọn -->
      <section class="page-editor" aria-label="Chỉnh sửa nội dung trang đang chọn">
        <div class="page-editor-head">
          <div>
            <span class="editor-eyebrow">Nội dung mở đầu trang</span>
            <h3>{{ selectedPageLabel }}</h3>
          </div>
          <span class="status-chip" :data-published="publishStatusDraft === 'published'">
            {{ publishStatusDraft === "published" ? "Đã xuất bản" : "Bản nháp" }}
          </span>
        </div>

        <div class="editor-fields">
          <label>
            <span>Tiêu đề phần mở đầu</span>
            <input
              v-model="pageTitleDraft"
              placeholder="Nhập tiêu đề chính hiển thị ở đầu trang"
              :disabled="isLoadingPages || isSavingPage"
            />
          </label>
          <label>
            <span>Mô tả ngắn phần mở đầu</span>
            <textarea
              v-model="pageSubtitleDraft"
              rows="3"
              placeholder="Nhập mô tả ngắn gọn giúp bệnh nhân nắm rõ thông tin trang"
              :disabled="isLoadingPages || isSavingPage"
            ></textarea>
          </label>
        </div>

        <div class="page-editor-footer">
          <label class="status-select-label">
            <span>Trạng thái xuất bản</span>
            <div class="select-wrap">
              <select v-model="publishStatusDraft" :disabled="isLoadingPages || isSavingPage">
                <option value="draft">Bản nháp</option>
                <option value="published">Đã xuất bản</option>
              </select>
              <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
            </div>
          </label>

          <button type="button" class="save-page-btn" :disabled="isLoadingPages || isSavingPage" @click="saveCurrentPage">
            <Save :size="14" aria-hidden="true" />
            <span>{{ isSavingPage ? "Đang lưu..." : "Lưu nội dung trang" }}</span>
          </button>
        </div>
      </section>

      <!-- Khối 2: Cây menu điều hướng 2 tầng -->
      <section class="nav-tree-section" aria-labelledby="navigation-tree-title">
        <header class="nav-tree-header">
          <div class="nav-tree-header__copy">
            <h2 id="navigation-tree-title">Cây menu điều hướng 2 tầng</h2>
            <p>
              Thanh menu và Chân trang có thể bật đồng thời; chọn Tạm ẩn sẽ tự tắt cả hai vị trí hiển thị.
            </p>
            <div class="count-pills" aria-label="Tổng hợp vị trí hiển thị">
              <span class="count-pill count-pill--nav">{{ visibilityCounts.nav }} Thanh menu</span>
              <span class="count-pill count-pill--footer">{{ visibilityCounts.footer }} Chân trang</span>
              <span class="count-pill count-pill--hidden">{{ visibilityCounts.hidden }} Tạm ẩn</span>
            </div>
          </div>
          <div class="header-right">
            <button
              type="button"
              class="save-nav-btn"
              :disabled="isLoadingPages || isSavingPage"
              @click="saveNavigationSettings"
            >
              <Save :size="14" aria-hidden="true" />
              <span>Lưu cấu trúc menu</span>
            </button>
          </div>
        </header>

        <div class="navigation-list">
          <template v-for="(row, index) in navigationRows" :key="row.id">
            <article
              class="navigation-row"
              :class="{
                'navigation-row--child': row.level === 1,
                'navigation-row--home': isLockedHomeRow(row),
                'navigation-row--hidden': row.visibility.hidden
              }"
            >
              <div class="nav-row-left">
                <!-- Nút sắp xếp Lên / Xuống -->
                <div class="order-controls">
                  <span v-if="isLockedHomeRow(row)" class="home-lock-badge" title="Trang chủ luôn cố định ở vị trí đầu tiên">
                    <Lock :size="13" aria-hidden="true" />
                  </span>
                  <template v-else>
                    <button
                      type="button"
                      class="order-btn"
                      title="Di chuyển lên"
                      aria-label="Di chuyển lên"
                      :disabled="!canMoveRow(index, 'up')"
                      @click="moveNavigationRow(index, 'up')"
                    >
                      <ArrowUp :size="13" />
                    </button>
                    <button
                      type="button"
                      class="order-btn"
                      title="Di chuyển xuống"
                      aria-label="Di chuyển xuống"
                      :disabled="!canMoveRow(index, 'down')"
                      @click="moveNavigationRow(index, 'down')"
                    >
                      <ArrowDown :size="13" />
                    </button>
                  </template>
                </div>

                <span v-if="row.level === 1" class="child-branch-indicator" aria-hidden="true">
                  <CornerDownRight :size="14" />
                </span>

                <div class="nav-label-group">
                  <strong>{{ row.label }}</strong>
                  <span v-if="isLockedHomeRow(row)" class="default-home-badge">Mặc định</span>
                </div>
              </div>

              <div class="nav-row-right">
                <button
                  v-if="row.level === 0 && !isLockedHomeRow(row)"
                  type="button"
                  class="add-child-trigger"
                  :class="{ 'is-open': addingChildForParentId === row.id }"
                  @click="openAddChildForm(row.id)"
                >
                  <Plus :size="12" aria-hidden="true" />
                  <span>Mục con</span>
                </button>

                <div class="visibility-tags" :aria-label="`Vị trí hiển thị của ${row.label}`">
                  <button
                    type="button"
                    class="vis-btn vis-btn--nav"
                    :data-state="visibilityState(row.visibility, 'nav')"
                    :aria-pressed="row.visibility.nav"
                    :disabled="isLockedHomeRow(row)"
                    @click="handleToggleVisibility(row.id, 'nav')"
                  >
                    Thanh menu
                  </button>
                  <button
                    type="button"
                    class="vis-btn vis-btn--footer"
                    :data-state="visibilityState(row.visibility, 'footer')"
                    :aria-pressed="row.visibility.footer"
                    @click="handleToggleVisibility(row.id, 'footer')"
                  >
                    Chân trang
                  </button>
                  <button
                    type="button"
                    class="vis-btn vis-btn--hidden"
                    :data-state="visibilityState(row.visibility, 'hidden')"
                    :aria-pressed="row.visibility.hidden"
                    :disabled="isLockedHomeRow(row)"
                    @click="handleToggleVisibility(row.id, 'hidden')"
                  >
                    Tạm ẩn
                  </button>
                </div>

                <button
                  v-if="row.level === 1"
                  type="button"
                  class="remove-child-btn"
                  :title="`Xóa mục con ${row.label}`"
                  :aria-label="`Xóa mục con ${row.label}`"
                  @click="removeChildRow(row.id)"
                >
                  <Trash2 :size="14" />
                </button>
              </div>
            </article>

            <!-- Form thêm mục con inline ngay dưới nhóm cấp 1 tương ứng -->
            <form
              v-if="shouldRenderInlineAddFormAfter(index)"
              class="inline-child-form"
              :data-empty-group="isLastChildOfParent(index)"
              @submit.prevent="confirmAddChild(addingChildForParentId!)"
            >
              <CornerDownRight :size="15" class="child-branch-indicator" aria-hidden="true" />
              <input
                v-model="newChildLabel"
                type="text"
                placeholder="Nhập tên mục con cấp 2 (ví dụ: Nhi khoa, Da liễu)..."
                aria-label="Tên mục con cấp 2"
              />
              <div class="inline-child-actions">
                <button type="submit" class="inline-add-submit" :disabled="!newChildLabel.trim()">Thêm mục con</button>
                <button type="button" class="inline-add-cancel" @click="addingChildForParentId = null">Hủy</button>
              </div>
            </form>
          </template>
        </div>
      </section>
    </section>
  </section>
</template>

<style scoped>
.menu-content-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 276px minmax(0, 1fr);
  align-items: start;
  gap: 20px;
}

.feedback-banner {
  grid-column: 1 / -1;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 12px;
  padding: 11px 14px;
  font-size: 13px;
  font-weight: 600;
}

.feedback-banner--success {
  border: 1px solid #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.feedback-banner--info {
  border: 1px solid #bae6fd;
  background: #f0f9ff;
  color: #0369a1;
}

.feedback-banner--error {
  border: 1px solid #fecaca;
  background: #fef2f2;
  color: #dc2626;
}

.feedback-banner span {
  flex: 1 1 auto;
}

.feedback-close {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 7px;
  background: transparent;
  color: inherit;
  cursor: pointer;
}

.pages-panel,
.navigation-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  background: #ffffff;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
}

.pages-panel {
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 18px;
}

.pages-panel header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

h2,
h3,
p {
  margin: 0;
}

h2 {
  color: #0f172a;
  font-size: 15.5px;
  font-weight: 700;
}

h3 {
  color: #0f172a;
  font-size: 16px;
  font-weight: 700;
}

.page-count-badge {
  border-radius: 999px;
  padding: 2px 9px;
  background: #f1f5f9;
  color: #475569;
  font-size: 11.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.page-list {
  display: grid;
  gap: 5px;
}

.page-row {
  width: 100%;
  min-height: 40px;
  display: flex;
  align-items: center;
  gap: 9px;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 0 10px;
  background: transparent;
  color: #0f172a;
  text-align: left;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.page-row:hover {
  background: #f8fafc;
}

.page-icon-wrap {
  width: 26px;
  height: 26px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 7px;
  background: #f1f5f9;
  color: #475569;
}

.page-row.is-selected {
  border-color: #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.page-row.is-selected .page-icon-wrap {
  background: #0d9488;
  color: #ffffff;
}

.page-row strong {
  min-width: 0;
  flex: 1 1 auto;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 600;
}

.home-index-pill {
  border-radius: 999px;
  padding: 1px 7px;
  background: #ccfbf1;
  color: #0f766e;
  font-size: 10.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.add-page-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  border: 1px dashed #94a3b8;
  border-radius: 10px;
  padding: 0 12px;
  background: #f8fafc;
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.add-page-button:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

/* Cột phải */
.navigation-panel {
  display: grid;
  align-content: start;
  gap: 20px;
  padding: 22px 24px;
}

/* Khối nội dung trang */
.page-editor {
  display: grid;
  gap: 14px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 18px;
  background: #f8fafc;
}

.page-editor-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.editor-eyebrow {
  display: block;
  color: #0f766e;
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
  margin-bottom: 2px;
}

.status-chip {
  border-radius: 999px;
  padding: 4px 10px;
  background: #fffbeb;
  border: 1px solid #fde68a;
  color: #b45309;
  font-size: 11.5px;
  font-weight: 600;
}

.status-chip[data-published="true"] {
  background: #ecfdf5;
  border-color: #a7f3d0;
  color: #047857;
}

.editor-fields {
  display: grid;
  gap: 12px;
}

.page-editor label {
  display: grid;
  gap: 6px;
}

.page-editor label > span {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
}

.page-editor input,
.page-editor select,
.page-editor textarea {
  width: 100%;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 9px 12px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
}

.page-editor input:focus,
.page-editor select:focus,
.page-editor textarea:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.page-editor textarea {
  min-height: 74px;
  resize: vertical;
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
}

.select-wrap select {
  appearance: none;
  padding-right: 34px;
  cursor: pointer;
}

.select-chevron {
  position: absolute;
  right: 12px;
  pointer-events: none;
  color: #64748b;
}

.page-editor-footer {
  display: grid;
  grid-template-columns: minmax(0, 240px) auto;
  align-items: end;
  justify-content: space-between;
  gap: 12px;
}

.save-nav-btn,
.save-page-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 40px;
  border: 0;
  border-radius: 10px;
  padding: 0 16px;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.save-nav-btn:hover:not(:disabled),
.save-page-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #0f766e, #115e59);
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.5;
}

/* Cây menu 2 tầng */
.nav-tree-section {
  display: grid;
  gap: 14px;
}

.nav-tree-header {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: start;
  gap: 12px 16px;
}

.nav-tree-header__copy {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.nav-tree-header p {
  color: #64748b;
  font-size: 12.5px;
  line-height: 18px;
}

.header-right {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  justify-self: end;
}

.count-pills {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.count-pill {
  border-radius: 999px;
  padding: 4px 10px;
  font-size: 11.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.count-pill--nav {
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
}

.count-pill--footer {
  background: #f0f9ff;
  border: 1px solid #bae6fd;
  color: #0369a1;
}

.count-pill--hidden {
  background: #fffbeb;
  border: 1px solid #fde68a;
  color: #b45309;
}

.navigation-list {
  display: grid;
  gap: 8px;
}

.navigation-row {
  min-width: 0;
  min-height: 54px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 10px 14px;
  background: #ffffff;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.navigation-row--home {
  border-color: #99f6e4;
  background: #f0fdfa;
}

.navigation-row--child {
  margin-left: 26px;
  border-left: 3px solid #99f6e4;
  background: #f8fafc;
}

.navigation-row--hidden {
  opacity: 0.78;
}

.nav-row-left {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 9px;
}

.order-controls {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex: 0 0 auto;
}

.home-lock-badge {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border-radius: 7px;
  background: #ccfbf1;
  color: #0f766e;
}

.order-btn {
  width: 26px;
  height: 26px;
  display: grid;
  place-items: center;
  border: 1px solid #e2e8f0;
  border-radius: 7px;
  background: #ffffff;
  color: #475569;
  cursor: pointer;
}

.order-btn:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.child-branch-indicator {
  color: #0d9488;
  display: inline-flex;
  flex: 0 0 auto;
}

.nav-label-group {
  min-width: 0;
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.nav-label-group strong {
  color: #0f172a;
  font-size: 13.5px;
  font-weight: 700;
}

.default-home-badge {
  border-radius: 999px;
  padding: 2px 8px;
  background: #0d9488;
  color: #ffffff;
  font-size: 10.5px;
  font-weight: 700;
}

.nav-row-right {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  margin-left: auto;
}

.add-child-trigger {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px dashed #0d9488;
  border-radius: 8px;
  padding: 0 9px;
  background: #ffffff;
  color: #0f766e;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.add-child-trigger:hover,
.add-child-trigger.is-open {
  background: #f0fdfa;
}

.visibility-tags {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.vis-btn {
  min-height: 30px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 10px;
  background: #ffffff;
  color: #475569;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.vis-btn--nav[data-state="active"] {
  border-color: #0d9488;
  background: #0d9488;
  color: #ffffff;
}

.vis-btn--footer[data-state="active"] {
  border-color: #0d9488;
  background: #ccfbf1;
  color: #0f766e;
}

.vis-btn--hidden[data-state="active"] {
  border-color: #f59e0b;
  background: #fef3c7;
  color: #b45309;
}

.remove-child-btn {
  width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border: 1px solid #fecaca;
  border-radius: 8px;
  background: #ffffff;
  color: #dc2626;
  cursor: pointer;
}

.remove-child-btn:hover {
  background: #fef2f2;
}

/* Inline Add Child Form */
.inline-child-form {
  margin-left: 26px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  border: 1px dashed #0d9488;
  border-radius: 10px;
  padding: 10px 12px;
  background: #f0fdfa;
}

.inline-child-form input {
  flex: 1 1 200px;
  min-width: 0;
  min-height: 36px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 11px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
}

.inline-child-form input:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.inline-child-actions {
  display: flex;
  align-items: center;
  gap: 6px;
}

.inline-add-submit,
.inline-add-cancel {
  min-height: 36px;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.inline-add-submit {
  border: 0;
  background: #0d9488;
  color: #ffffff;
}

.inline-add-cancel {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #475569;
}

@media (max-width: 1024px) {
  .menu-content-page {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 768px) {
  .pages-panel {
    padding: 14px;
  }

  .page-list {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 8px;
    overflow: visible;
    padding-bottom: 0;
  }

  .page-row {
    width: 100%;
    min-width: 0;
    min-height: 44px;
    border-color: #e2e8f0;
    background: #f8fafc;
    padding: 0 10px;
  }

  .nav-tree-header {
    grid-template-columns: minmax(0, 1fr);
  }

  .header-right {
    width: 100%;
    justify-self: stretch;
  }

  .navigation-panel {
    padding: 16px;
  }

  .page-editor-footer {
    grid-template-columns: minmax(0, 1fr);
  }

  .save-page-btn,
  .save-nav-btn,
  .add-page-button {
    min-height: 44px;
    width: 100%;
  }

  .navigation-row {
    align-items: flex-start;
    flex-direction: column;
  }

  .nav-row-right {
    width: 100%;
    margin-left: 0;
  }

  .navigation-row--child,
  .inline-child-form {
    margin-left: 14px;
  }
}
</style>
