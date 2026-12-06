<script setup lang="ts">
import { CornerDownRight, GripVertical, Plus, Save } from "lucide-vue-next";
import type {
  WebsiteNavigationItem,
  WebsitePage,
  WebsitePageMutationRequest,
  WebsitePageSection,
  WebsiteSettings,
  WebsiteSettingsUpdateRequest
} from "@clinic-saas/shared-types";
import { computed, onMounted, ref } from "vue";
import {
  builderContentPages,
  builderNavigationRows,
  getBuilderNavigationVisibility,
  getBuilderNavigationVisibilityCounts,
  type BuilderNavigationRow,
  type BuilderNavigationVisibility,
  type BuilderNavigationVisibilityTarget
} from "../components/websiteBuilderContentModel";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

const navigationRows = ref<BuilderNavigationRow[]>(builderNavigationRows.map((row) => ({ ...row })));
const selectedPageId = ref(builderContentPages.find((page) => page.isSelected)?.id ?? builderContentPages[0]?.id ?? "home");
const autosaveStatus = ref("Đang tải nội dung các trang...");
const pages = ref<WebsitePage[]>([]);
const settings = ref<WebsiteSettings | null>(null);
const selectedPage = ref<WebsitePage | null>(null);
const isLoadingPages = ref(false);
const isSavingPage = ref(false);
const pageTitleDraft = ref("");
const pageSubtitleDraft = ref("");
const publishStatusDraft = ref("draft");

const cmsPageOptions = [
  ...builderContentPages.filter((page) => page.id !== "privacy"),
  { id: "pricing", label: "Bảng giá dịch vụ", isSelected: false }
];
const cmsPageKeySet = new Set(cmsPageOptions.map((page) => page.id));

const visibilityTargetLabel: Record<BuilderNavigationVisibilityTarget, string> = {
  nav: "Thanh menu",
  footer: "Chân trang",
  hidden: "Tạm ẩn"
};

const visiblePages = computed(() => {
  const persistedPages = pages.value.filter((page) => cmsPageKeySet.has(page.pageKey));
  const persistedRows = persistedPages.map((page) => ({
    id: page.pageKey,
    label: cmsPageOptions.find((option) => option.id === page.pageKey)?.label ?? page.pageKey,
    isSelected: page.pageKey === selectedPageId.value
  }));
  const missingRows = cmsPageOptions
    .filter((option) => !persistedPages.some((page) => page.pageKey === option.id))
    .map((option) => ({
      ...option,
      isSelected: option.id === selectedPageId.value
    }));

  return [...persistedRows, ...missingRows];
});

const selectedPageLabel = computed(
  () => visiblePages.value.find((page) => page.id === selectedPageId.value)?.label ?? selectedPageId.value
);

const nextDraftPage = computed(() => {
  return cmsPageOptions.find((option) => !pages.value.some((page) => page.pageKey === option.id)) ?? null;
});

const visibilityCounts = computed(() => getBuilderNavigationVisibilityCounts(navigationRows.value));

function visibilityState(visibility: BuilderNavigationVisibility, key: keyof BuilderNavigationVisibility) {
  return visibility[key] ? "active" : "inactive";
}

function updateNavigationVisibility(rowId: string, target: BuilderNavigationVisibilityTarget) {
  navigationRows.value = navigationRows.value.map((row) =>
    row.id === rowId
      ? {
          ...row,
          visibility: getBuilderNavigationVisibility(target)
        }
      : row
  );

  const row = navigationRows.value.find((item) => item.id === rowId);
  autosaveStatus.value = `Đã chuyển mục "${row?.label ?? rowId}" sang chế độ "${visibilityTargetLabel[target]}". Nhấn Lưu cấu trúc menu để áp dụng.`;
}

function normalizeNavigationRows(source: WebsiteNavigationItem[] | undefined): BuilderNavigationRow[] {
  if (!source || source.length === 0) {
    return builderNavigationRows.map((row) => ({ ...row }));
  }

  return source
    .map((item) => ({
      id: item.itemKey,
      label: item.label,
      level: item.level === 1 ? (1 as const) : (0 as const),
      visibility: {
        nav: item.showInNav,
        footer: item.showInFooter,
        hidden: item.isHidden
      }
    }))
    .sort((left, right) => {
      const leftOrder = source.find((item) => item.itemKey === left.id)?.order ?? 0;
      const rightOrder = source.find((item) => item.itemKey === right.id)?.order ?? 0;
      return leftOrder - rightOrder;
    });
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
  const label = cmsPageOptions.find((option) => option.id === pageId)?.label ?? pageId;
  autosaveStatus.value = `Đang tải nội dung trang "${label}"...`;

  try {
    const page = await websiteSettingsClient.getPage(pageId);
    selectedPage.value = page;
    syncDraftFromPage(page);
    autosaveStatus.value = `Đã tải nội dung trang "${label}".`;
  } catch (error) {
    selectedPage.value = null;
    pageTitleDraft.value = "";
    pageSubtitleDraft.value = "";
    autosaveStatus.value = error instanceof Error ? error.message : `Không thể tải nội dung trang "${label}".`;
  } finally {
    isLoadingPages.value = false;
  }
}

async function selectPage(pageId: string) {
  await loadPage(pageId);
}

async function loadPages() {
  isLoadingPages.value = true;
  autosaveStatus.value = "Đang tải danh sách trang và cấu trúc menu...";

  try {
    const [snapshot, cmsPages] = await Promise.all([
      websiteSettingsClient.loadWebsiteSettings(),
      websiteSettingsClient.listPages()
    ]);
    settings.value = snapshot.settings;
    navigationRows.value = normalizeNavigationRows(snapshot.settings.navigationItems);
    pages.value = cmsPages;
    const firstPage = pages.value[0]?.pageKey ?? selectedPageId.value;
    await loadPage(firstPage);
  } catch (error) {
    pages.value = [];
    await loadPage(selectedPageId.value);
    if (!selectedPage.value) {
      autosaveStatus.value = error instanceof Error ? error.message : "Không thể tải danh sách trang của Website.";
    }
  } finally {
    isLoadingPages.value = false;
  }
}

async function saveNavigationSettings() {
  const payload = buildSettingsPayload();
  if (!payload) {
    autosaveStatus.value = "Chưa tải được cấu hình Website; vui lòng tải lại trang.";
    return;
  }

  isSavingPage.value = true;
  autosaveStatus.value = "Đang lưu cấu trúc menu điều hướng...";

  try {
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(payload);
    settings.value = snapshot.settings;
    navigationRows.value = normalizeNavigationRows(snapshot.settings.navigationItems);
    autosaveStatus.value = "Đã lưu cấu trúc menu điều hướng thành công.";
  } catch (error) {
    autosaveStatus.value = error instanceof Error ? error.message : "Không thể lưu cấu trúc menu.";
  } finally {
    isSavingPage.value = false;
  }
}

async function saveCurrentPage() {
  isSavingPage.value = true;
  autosaveStatus.value = `Đang lưu nội dung trang "${selectedPageLabel.value}"...`;

  try {
    const page = await websiteSettingsClient.upsertPage(selectedPageId.value, buildPagePayload());
    selectedPage.value = page;
    syncDraftFromPage(page);
    pages.value = pages.value.some((item) => item.pageKey === page.pageKey)
      ? pages.value.map((item) => (item.pageKey === page.pageKey ? page : item))
      : [...pages.value, page];
    autosaveStatus.value = `Đã lưu nội dung trang "${selectedPageLabel.value}" thành công.`;
  } catch (error) {
    autosaveStatus.value = error instanceof Error ? error.message : `Không thể lưu nội dung trang "${selectedPageLabel.value}".`;
  } finally {
    isSavingPage.value = false;
  }
}

async function addDraftPage() {
  if (!nextDraftPage.value) {
    autosaveStatus.value = "Tất cả các trang tiêu chuẩn của phòng khám đã được khởi tạo.";
    return;
  }

  selectedPageId.value = nextDraftPage.value.id;
  selectedPage.value = null;
  pageTitleDraft.value = nextDraftPage.value.label;
  pageSubtitleDraft.value = `Nội dung giới thiệu cho trang ${nextDraftPage.value.label}.`;
  publishStatusDraft.value = "draft";
  await saveCurrentPage();
}

onMounted(loadPages);
</script>

<template>
  <section class="menu-content-page" aria-labelledby="menu-content-title">
    <aside class="pages-panel" aria-labelledby="menu-content-title">
      <header>
        <h2 id="menu-content-title">Danh sách trang</h2>
        <span>{{ visiblePages.length }} trang</span>
      </header>

      <div class="page-list">
        <button
          v-for="page in visiblePages"
          :key="page.id"
          type="button"
          class="page-row"
          :class="{ 'is-selected': selectedPageId === page.id }"
          @click="selectPage(page.id)"
        >
          <GripVertical :size="14" class="row-grip" aria-hidden="true" />
          <strong>{{ page.label }}</strong>
        </button>
      </div>

      <button
        class="add-page-button"
        type="button"
        :disabled="isLoadingPages || isSavingPage || !nextDraftPage"
        @click="addDraftPage"
      >
        <Plus :size="14" aria-hidden="true" />
        <span>Tạo trang còn thiếu</span>
      </button>
    </aside>

    <section class="navigation-panel" aria-labelledby="navigation-tree-title">
      <header>
        <div>
          <h2 id="navigation-tree-title">Cây menu điều hướng & nội dung trang</h2>
          <p>Hỗ trợ menu phân cấp tối đa 2 tầng cho các chuyên khoa con trong mục Dịch vụ.</p>
        </div>
        <div class="header-right">
          <div class="count-pills" aria-label="Tổng hợp vị trí hiển thị">
            <span>{{ visibilityCounts.nav }} Thanh menu</span>
            <span>{{ visibilityCounts.footer }} Chân trang</span>
            <span>{{ visibilityCounts.hidden }} Tạm ẩn</span>
          </div>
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

      <p class="autosave-status" role="status" aria-live="polite">{{ autosaveStatus }}</p>

      <section class="page-editor" aria-label="Chỉnh sửa nội dung trang đang chọn">
        <div class="page-editor-head">
          <h3>Nội dung trang: {{ selectedPageLabel }}</h3>
        </div>
        <label>
          <span>Tiêu đề phần mở đầu</span>
          <input
            v-model="pageTitleDraft"
            placeholder="Nhập tiêu đề chính của trang"
            :disabled="isLoadingPages || isSavingPage"
          />
        </label>
        <label>
          <span>Mô tả ngắn phần mở đầu</span>
          <textarea
            v-model="pageSubtitleDraft"
            placeholder="Nhập mô tả giới thiệu ngắn gọn"
            :disabled="isLoadingPages || isSavingPage"
          ></textarea>
        </label>
        <div class="page-editor-footer">
          <label>
            <span>Trạng thái xuất bản</span>
            <select v-model="publishStatusDraft" :disabled="isLoadingPages || isSavingPage">
              <option value="draft">Bản nháp</option>
              <option value="published">Đã xuất bản</option>
            </select>
          </label>
          <button type="button" class="save-page-btn" :disabled="isLoadingPages || isSavingPage" @click="saveCurrentPage">
            <Save :size="14" aria-hidden="true" />
            <span>Lưu nội dung trang</span>
          </button>
        </div>
      </section>

      <div class="navigation-list">
        <article
          v-for="row in navigationRows"
          :key="row.id"
          class="navigation-row"
          :class="{ 'navigation-row--child': row.level === 1 }"
        >
          <GripVertical :size="15" class="drag-handle" aria-hidden="true" />
          <CornerDownRight v-if="row.level === 1" :size="14" class="nest-marker" aria-hidden="true" />
          <strong>{{ row.label }}</strong>
          <div class="visibility-tags" :aria-label="`Vị trí hiển thị của ${row.label}`">
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'nav')"
              :aria-pressed="row.visibility.nav"
              @click="updateNavigationVisibility(row.id, 'nav')"
            >
              Thanh menu
            </button>
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'footer')"
              :aria-pressed="row.visibility.footer"
              @click="updateNavigationVisibility(row.id, 'footer')"
            >
              Chân trang
            </button>
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'hidden')"
              :aria-pressed="row.visibility.hidden"
              @click="updateNavigationVisibility(row.id, 'hidden')"
            >
              Tạm ẩn
            </button>
          </div>
        </article>
      </div>
    </section>
  </section>
</template>

<style scoped>
.menu-content-page {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(220px, 270px) minmax(0, 1fr);
  align-items: start;
  gap: 20px;
}

.pages-panel,
.navigation-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.pages-panel {
  display: grid;
  align-content: start;
  gap: 10px;
  padding: 18px;
}

.pages-panel header,
.navigation-panel header,
.header-right,
.page-row,
.navigation-row,
.count-pills,
.visibility-tags {
  min-width: 0;
  display: flex;
  align-items: center;
}

.pages-panel header,
.navigation-panel header {
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 12px;
}

.header-right {
  flex-wrap: wrap;
  gap: 10px;
}

h2,
h3,
p {
  margin: 0;
}

h2 {
  color: #0f172a;
  font-size: 15px;
  font-weight: 800;
}

h3 {
  color: #0f172a;
  font-size: 14px;
  font-weight: 800;
}

p,
.pages-panel header span {
  color: #64748b;
  font-size: 12px;
  line-height: 18px;
}

.autosave-status {
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.page-list,
.navigation-list {
  display: grid;
  gap: 6px;
}

.page-row {
  width: 100%;
  min-height: 38px;
  gap: 8px;
  border: 1px solid transparent;
  border-radius: 8px;
  padding: 0 10px;
  background: transparent;
  color: #0f172a;
  text-align: left;
  cursor: pointer;
}

.page-row:hover {
  background: #f8fafc;
}

.row-grip,
.drag-handle,
.nest-marker {
  color: #94a3b8;
  flex-shrink: 0;
}

.page-row strong,
.navigation-row strong {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  font-weight: 700;
}

.page-row.is-selected {
  border-color: #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.add-page-button {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 38px;
  border: 1px dashed #94a3b8;
  border-radius: 8px;
  background: #f8fafc;
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.add-page-button:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

.navigation-panel {
  display: grid;
  align-content: start;
  gap: 14px;
  padding: 20px 22px;
}

.save-nav-btn,
.save-page-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 38px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.save-nav-btn:hover:not(:disabled),
.save-page-btn:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.page-editor {
  display: grid;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 16px;
  background: #f8fafc;
}

.page-editor label {
  display: grid;
  gap: 6px;
}

.page-editor label span {
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
}

.page-editor input,
.page-editor select,
.page-editor textarea {
  width: 100%;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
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
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.page-editor textarea {
  min-height: 76px;
  resize: vertical;
}

.page-editor-footer {
  display: grid;
  grid-template-columns: minmax(0, 240px) auto;
  align-items: end;
  justify-content: space-between;
  gap: 12px;
}

.count-pills,
.visibility-tags {
  gap: 6px;
  flex-wrap: wrap;
}

.count-pills span {
  border: 1px solid #e2e8f0;
  border-radius: 999px;
  padding: 4px 10px;
  background: #f8fafc;
  color: #475569;
  font-size: 11px;
  font-weight: 700;
}

.visibility-tags button {
  border: 1px solid #cbd5e1;
  border-radius: 7px;
  padding: 5px 10px;
  background: #ffffff;
  color: #475569;
  font-size: 11px;
  font-weight: 700;
  cursor: pointer;
}

.navigation-row {
  min-height: 54px;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 10px 14px;
  background: #ffffff;
}

.navigation-row--child {
  padding-left: 36px;
  background: #f8fafc;
}

.visibility-tags {
  margin-left: auto;
}

.visibility-tags button[data-state="active"] {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

@media (max-width: 900px) {
  .menu-content-page {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 600px) {
  .page-editor-footer {
    grid-template-columns: minmax(0, 1fr);
  }

  .navigation-row {
    align-items: flex-start;
    flex-direction: column;
  }

  .visibility-tags {
    margin-left: 0;
  }

  .navigation-row--child {
    padding-left: 20px;
  }
}
</style>
