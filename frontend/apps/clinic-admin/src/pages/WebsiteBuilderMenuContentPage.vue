<script setup lang="ts">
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
const autosaveStatus = ref("Đang tải page content từ Website CMS...");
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
  { id: "pricing", label: "Pricing", isSelected: false }
];
const cmsPageKeySet = new Set(cmsPageOptions.map((page) => page.id));
type WebsiteMenuActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const websiteMenuActionDraft = ref<WebsiteMenuActionDraft | null>(null);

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

  autosaveStatus.value = `Đã cập nhật visibility draft cho ${rowId}: ${target}. Bấm lưu navigation để ghi Website CMS settings.`;
  const row = navigationRows.value.find((item) => item.id === rowId);
  websiteMenuActionDraft.value = {
    label: "Navigation visibility draft",
    title: row?.label ?? rowId,
    detail: `${rowId}: visibility đã đổi sang ${target} trong navigation tree draft.`,
    backendScope: "Website CMS settings API lưu navigation visibility/order; nested menu sâu và publish diff/audit vẫn là scope sau."
  };
}

function normalizeNavigationRows(source: WebsiteNavigationItem[] | undefined): BuilderNavigationRow[] {
  if (!source || source.length === 0) {
    return builderNavigationRows.map((row) => ({ ...row }));
  }

  return source
    .map((item) => ({
      id: item.itemKey,
      label: item.label,
      level: item.level === 1 ? 1 as const : 0 as const,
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
  return page.sections[0] ?? {
    sectionKey: "hero",
    componentType: "HeroPrimary",
    content: {}
  };
}

function syncDraftFromPage(page: WebsitePage) {
  const section = resolvePrimarySection(page);
  pageTitleDraft.value = section.content.title ?? "";
  pageSubtitleDraft.value = section.content.subtitle ?? "";
  publishStatusDraft.value = page.publishStatus || "draft";
}

function buildPagePayload(): WebsitePageMutationRequest {
  const existingSections = selectedPage.value?.sections ?? [];
  const primarySection = resolvePrimarySection(selectedPage.value ?? {
    tenantId: "",
    pageKey: selectedPageId.value,
    sections: [],
    publishStatus: "draft",
    lastModifiedAt: ""
  });
  const updatedPrimarySection: WebsitePageSection = {
    ...primarySection,
    content: {
      ...primarySection.content,
      title: pageTitleDraft.value.trim() || selectedPageId.value,
      subtitle: pageSubtitleDraft.value.trim()
    }
  };

  return {
    sections: existingSections.length > 0
      ? [updatedPrimarySection, ...existingSections.slice(1)]
      : [updatedPrimarySection],
    publishStatus: publishStatusDraft.value.trim() || "draft"
  };
}

async function loadPage(pageId: string) {
  selectedPageId.value = pageId;
  isLoadingPages.value = true;
  autosaveStatus.value = `Đang tải page ${pageId} từ Website CMS...`;

  try {
    const page = await websiteSettingsClient.getPage(pageId);
    selectedPage.value = page;
    syncDraftFromPage(page);
    autosaveStatus.value = `Đã tải page ${page.pageKey} từ Website CMS.`;
  } catch (error) {
    selectedPage.value = null;
    pageTitleDraft.value = "";
    pageSubtitleDraft.value = "";
    autosaveStatus.value = error instanceof Error ? error.message : `Không tải được page ${pageId}.`;
  } finally {
    isLoadingPages.value = false;
  }
}

async function selectPage(pageId: string) {
  await loadPage(pageId);
}

async function loadPages() {
  isLoadingPages.value = true;
  autosaveStatus.value = "Đang tải danh sách page từ Website CMS...";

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
      autosaveStatus.value = error instanceof Error ? error.message : "Không tải được Website CMS pages.";
    }
  } finally {
    isLoadingPages.value = false;
  }
}

async function saveNavigationSettings() {
  const payload = buildSettingsPayload();
  if (!payload) {
    autosaveStatus.value = "Chưa tải được Website CMS settings; không thể lưu navigation.";
    return;
  }

  isSavingPage.value = true;
  autosaveStatus.value = "Đang lưu navigation visibility qua Website CMS settings...";

  try {
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(payload);
    settings.value = snapshot.settings;
    navigationRows.value = normalizeNavigationRows(snapshot.settings.navigationItems);
    autosaveStatus.value = "Đã lưu navigation visibility/order qua Website CMS settings.";
  } catch (error) {
    autosaveStatus.value = error instanceof Error ? error.message : "Không lưu được navigation settings.";
  } finally {
    isSavingPage.value = false;
  }
}

async function saveCurrentPage() {
  isSavingPage.value = true;
  autosaveStatus.value = `Đang lưu page ${selectedPageId.value} qua Website CMS...`;

  try {
    const page = await websiteSettingsClient.upsertPage(selectedPageId.value, buildPagePayload());
    selectedPage.value = page;
    syncDraftFromPage(page);
    pages.value = pages.value.some((item) => item.pageKey === page.pageKey)
      ? pages.value.map((item) => (item.pageKey === page.pageKey ? page : item))
      : [...pages.value, page];
    autosaveStatus.value = `Đã lưu page ${page.pageKey} qua Website CMS.`;
  } catch (error) {
    autosaveStatus.value = error instanceof Error ? error.message : `Không lưu được page ${selectedPageId.value}.`;
  } finally {
    isSavingPage.value = false;
  }
}

async function addDraftPage() {
  if (!nextDraftPage.value) {
    autosaveStatus.value = "Tất cả page Website CMS được hỗ trợ đã có draft.";
    return;
  }

  selectedPageId.value = nextDraftPage.value.id;
  selectedPage.value = null;
  pageTitleDraft.value = nextDraftPage.value.label;
  pageSubtitleDraft.value = `Nội dung draft cho page ${nextDraftPage.value.label}.`;
  publishStatusDraft.value = "draft";
  await saveCurrentPage();
}

onMounted(loadPages);
</script>

<template>
  <section class="menu-content-page" aria-labelledby="menu-content-title">
    <aside class="pages-panel" aria-labelledby="menu-content-title">
      <header>
        <h2 id="menu-content-title">Pages</h2>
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
          <span aria-hidden="true">≡</span>
          <strong>{{ page.label }}</strong>
        </button>
      </div>

      <button
        class="add-page-button"
        type="button"
        :disabled="isLoadingPages || isSavingPage || !nextDraftPage"
        @click="addDraftPage"
      >
        + Tạo draft page còn thiếu
      </button>
    </aside>

    <section class="navigation-panel" aria-labelledby="navigation-tree-title">
      <header>
        <div>
          <h2 id="navigation-tree-title">Navigation tree</h2>
          <p>Drag-drop, tối đa 2 level nested cho chuyên khoa con của Services.</p>
        </div>
        <div class="count-pills" aria-label="Visibility totals">
          <span>{{ visibilityCounts.nav }} nav</span>
          <span>{{ visibilityCounts.footer }} footer</span>
          <span>{{ visibilityCounts.hidden }} hidden</span>
        </div>
        <button type="button" :disabled="isLoadingPages || isSavingPage" @click="saveNavigationSettings">
          Lưu navigation
        </button>
      </header>
      <p class="autosave-status" role="status" aria-live="polite">{{ autosaveStatus }}</p>

      <section
        v-if="websiteMenuActionDraft"
        class="menu-action-draft-card"
        aria-labelledby="menu-action-draft-title"
      >
        <p>{{ websiteMenuActionDraft.label }}</p>
        <h2 id="menu-action-draft-title">{{ websiteMenuActionDraft.title }}</h2>
        <span>{{ websiteMenuActionDraft.detail }}</span>
        <small>{{ websiteMenuActionDraft.backendScope }}</small>
      </section>

      <section class="page-editor" aria-label="Website CMS page content">
        <label>
          <span>Tiêu đề section chính</span>
          <input v-model="pageTitleDraft" :disabled="isLoadingPages || isSavingPage" />
        </label>
        <label>
          <span>Phụ đề section chính</span>
          <textarea v-model="pageSubtitleDraft" :disabled="isLoadingPages || isSavingPage"></textarea>
        </label>
        <label>
          <span>Trạng thái publish</span>
          <select v-model="publishStatusDraft" :disabled="isLoadingPages || isSavingPage">
            <option value="draft">draft</option>
            <option value="published">published</option>
          </select>
        </label>
        <button type="button" :disabled="isLoadingPages || isSavingPage" @click="saveCurrentPage">Lưu page</button>
      </section>

      <div class="navigation-list">
        <article
          v-for="row in navigationRows"
          :key="row.id"
          class="navigation-row"
          :class="{ 'navigation-row--child': row.level === 1 }"
        >
          <span class="drag-handle" aria-hidden="true">≡</span>
          <span v-if="row.level === 1" class="nest-marker" aria-hidden="true">└</span>
          <strong>{{ row.label }}</strong>
          <div class="visibility-tags" :aria-label="`${row.label} visibility`">
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'nav')"
              :aria-pressed="row.visibility.nav"
              @click="updateNavigationVisibility(row.id, 'nav')"
            >
              nav
            </button>
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'footer')"
              :aria-pressed="row.visibility.footer"
              @click="updateNavigationVisibility(row.id, 'footer')"
            >
              footer
            </button>
            <button
              type="button"
              :data-state="visibilityState(row.visibility, 'hidden')"
              :aria-pressed="row.visibility.hidden"
              @click="updateNavigationVisibility(row.id, 'hidden')"
            >
              hidden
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
  grid-template-columns: minmax(220px, 280px) minmax(0, 1fr);
  gap: 16px;
}

.pages-panel,
.navigation-panel {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
}

.pages-panel {
  display: grid;
  align-content: start;
  gap: 8px;
  padding: 16px;
}

.pages-panel header,
.navigation-panel header,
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
  justify-content: space-between;
  gap: 16px;
}

h2,
p {
  margin: 0;
}

h2 {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 16px;
}

p,
.pages-panel header span {
  color: var(--color-text-muted);
  font-size: 12px;
  line-height: 18px;
}

.autosave-status {
  color: var(--color-text-secondary);
  font-weight: 700;
}

.menu-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 12px;
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.menu-action-draft-card p,
.menu-action-draft-card h2,
.menu-action-draft-card span,
.menu-action-draft-card small {
  margin: 0;
}

.menu-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.menu-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.menu-action-draft-card span,
.menu-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.page-list,
.navigation-list {
  display: grid;
  gap: 6px;
}

.page-row {
  width: 100%;
  min-height: 34px;
  gap: 8px;
  border: 0;
  border-radius: 6px;
  padding: 0 10px;
  background: transparent;
  color: var(--color-text-primary);
  text-align: left;
}

.page-row span,
.drag-handle,
.nest-marker {
  color: var(--color-text-muted);
  font-size: 12px;
}

.page-row strong,
.navigation-row strong {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 12px;
  line-height: 15px;
}

.page-row.is-selected {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.add-page-button {
  min-height: 34px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 6px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 800;
}

.navigation-panel {
  display: grid;
  align-content: start;
  gap: 10px;
  padding: 16px;
}

.page-editor {
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 12px;
  background: var(--color-surface-muted);
}

.page-editor label {
  display: grid;
  gap: 4px;
}

.page-editor label span {
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 800;
  line-height: 14px;
}

.page-editor input,
.page-editor select,
.page-editor textarea {
  width: 100%;
  border: 1px solid var(--color-border-subtle);
  border-radius: 7px;
  padding: 9px 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.page-editor textarea {
  min-height: 74px;
  resize: vertical;
}

.page-editor button {
  min-height: 34px;
  border: 0;
  border-radius: 7px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 12px;
  font-weight: 800;
}

.add-page-button:disabled,
.page-editor button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.count-pills,
.visibility-tags {
  gap: 4px;
  flex-wrap: wrap;
}

.count-pills span,
.visibility-tags button {
  border: 1px solid var(--color-border-subtle);
  border-radius: 5px;
  padding: 4px 7px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 10px;
  font-weight: 800;
  line-height: 11px;
}

.navigation-row {
  min-height: 66px;
  gap: 8px;
  border: 1px solid var(--color-border-strong);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
}

.navigation-row--child {
  padding-left: 36px;
}

.visibility-tags {
  margin-left: auto;
}

.visibility-tags button[data-state="active"] {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.visibility-tags button:focus-visible {
  outline: 2px solid var(--color-brand-primary);
  outline-offset: 2px;
}

@media (max-width: 900px) {
  .menu-content-page {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 560px) {
  .navigation-panel header,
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
