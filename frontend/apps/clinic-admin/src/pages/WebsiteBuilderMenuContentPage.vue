<script setup lang="ts">
import { computed, ref } from "vue";
import {
  builderContentPages,
  builderNavigationRows,
  getBuilderNavigationVisibility,
  getBuilderNavigationVisibilityCounts,
  type BuilderNavigationRow,
  type BuilderNavigationVisibility,
  type BuilderNavigationVisibilityTarget
} from "../components/websiteBuilderContentModel";

const navigationRows = ref<BuilderNavigationRow[]>(builderNavigationRows.map((row) => ({ ...row })));
const selectedPageId = ref(builderContentPages.find((page) => page.isSelected)?.id ?? builderContentPages[0]?.id ?? "");
const autosaveStatus = ref("Đã lưu lúc 14:32 (autosave 800ms debounce)");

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

  autosaveStatus.value = `Autosave local: ${rowId} chuyển sang ${target}. Chưa gọi Website CMS nav API.`;
}

function selectPage(pageId: string) {
  selectedPageId.value = pageId;
  autosaveStatus.value = `UI-only: đang xem page ${pageId}; chưa tải/sửa content từ Website CMS page API.`;
}

function recordAddCustomPage() {
  autosaveStatus.value =
    "UI-only: Thêm trang custom chờ Website CMS page/nav create API; chưa tạo page hoặc lưu navigation.";
}
</script>

<template>
  <section class="menu-content-page" aria-labelledby="menu-content-title">
    <aside class="pages-panel" aria-labelledby="menu-content-title">
      <header>
        <h2 id="menu-content-title">Pages</h2>
        <span>{{ builderContentPages.length }} trang</span>
      </header>

      <div class="page-list">
        <button
          v-for="page in builderContentPages"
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

      <button class="add-page-button" type="button" @click="recordAddCustomPage">+ Thêm trang custom</button>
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
      </header>
      <p class="autosave-status" role="status" aria-live="polite">{{ autosaveStatus }}</p>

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
