<script setup lang="ts">
import { computed } from "vue";
import {
  builderContentPages,
  builderNavigationRows,
  getBuilderNavigationVisibilityCounts,
  type BuilderNavigationVisibility
} from "../components/websiteBuilderContentModel";

const visibilityCounts = computed(() => getBuilderNavigationVisibilityCounts());

function visibilityState(visibility: BuilderNavigationVisibility, key: keyof BuilderNavigationVisibility) {
  return visibility[key] ? "active" : "inactive";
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
          :class="{ 'is-selected': page.isSelected }"
        >
          <span aria-hidden="true">≡</span>
          <strong>{{ page.label }}</strong>
        </button>
      </div>

      <button class="add-page-button" type="button">+ Thêm trang custom</button>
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

      <div class="navigation-list">
        <article
          v-for="row in builderNavigationRows"
          :key="row.id"
          class="navigation-row"
          :class="{ 'navigation-row--child': row.level === 1 }"
        >
          <span class="drag-handle" aria-hidden="true">≡</span>
          <span v-if="row.level === 1" class="nest-marker" aria-hidden="true">└</span>
          <strong>{{ row.label }}</strong>
          <div class="visibility-tags" :aria-label="`${row.label} visibility`">
            <span :data-state="visibilityState(row.visibility, 'nav')">nav</span>
            <span :data-state="visibilityState(row.visibility, 'footer')">footer</span>
            <span :data-state="visibilityState(row.visibility, 'hidden')">hidden</span>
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
.visibility-tags span {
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

.visibility-tags span[data-state="active"] {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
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
