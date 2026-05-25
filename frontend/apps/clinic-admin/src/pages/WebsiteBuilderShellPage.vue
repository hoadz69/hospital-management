<script setup lang="ts">
import { computed, ref } from "vue";
import {
  builderBreakpoints,
  builderConflictBanner,
  builderInspectorTabs,
  builderSections,
  builderTopbarState,
  builderZoomLevels,
  createBuilderSectionVisibilityDraft,
  createBuilderShellLayoutState,
  getBuilderInspectorFields,
  getMovedBuilderSectionIds,
  getBuilderPreviewServices,
  getVisibleBuilderSectionIds,
  toggleBuilderSectionVisibility,
  toggleBuilderShellPanel,
  type BuilderBreakpointId,
  type BuilderInspectorTabId,
  type BuilderSection,
  type BuilderSectionId
} from "../components/websiteBuilderShellModel";

const activeBreakpoint = ref<BuilderBreakpointId>("desktop");
const activeTab = ref<BuilderInspectorTabId>("content");
const selectedSectionId = ref<BuilderSectionId>("hero");
const activeZoom = ref<(typeof builderZoomLevels)[number]>("75%");
const sectionOrder = ref<BuilderSectionId[]>(builderSections.map((section) => section.id));
const sectionDraft = ref<BuilderSection[]>(createBuilderSectionVisibilityDraft(builderSections));
const openSectionMenuId = ref<BuilderSectionId | null>(null);
const layoutState = ref(createBuilderShellLayoutState());
const conflictAuditMessage = ref("");
const builderActionStatus = ref("");

type BuilderActionDraft = {
  actionLabel: string;
  sectionLabel: string;
  tabLabel: string;
  breakpointLabel: string;
  statusMessage: string;
};

const builderActionDraft = ref<BuilderActionDraft | null>(null);

const previewCanvasConfig: Record<BuilderBreakpointId, { label: string; width: number; minHeight: number }> = {
  mobile: { label: "390 width", width: 390, minHeight: 760 },
  tablet: { label: "768 width", width: 768, minHeight: 980 },
  desktop: { label: "840 canvas", width: 840, minHeight: 1180 }
};

const zoomScale = computed(() => {
  if (activeZoom.value === "Fit") {
    return 1;
  }

  return Number.parseInt(activeZoom.value, 10) / 100;
});

const orderedBuilderSections = computed(() => {
  return sectionOrder.value
    .map((sectionId) => sectionDraft.value.find((section) => section.id === sectionId))
    .filter((section): section is BuilderSection => Boolean(section));
});
const selectedSection = computed<BuilderSection>(
  () => orderedBuilderSections.value.find((section) => section.id === selectedSectionId.value) ?? orderedBuilderSections.value[0]
);
const inspectorFields = computed(() => getBuilderInspectorFields(selectedSection.value.id, activeTab.value));
const previewServices = computed(() => getBuilderPreviewServices());
const visiblePreviewSectionIds = computed(() => getVisibleBuilderSectionIds(orderedBuilderSections.value));
const activePreviewCanvas = computed(() => previewCanvasConfig[activeBreakpoint.value]);
const previewViewportStyle = computed(() => ({
  width: activeZoom.value === "Fit" ? "min(100%, 840px)" : `${activePreviewCanvas.value.width * zoomScale.value}px`,
  minHeight: activeZoom.value === "Fit" ? `${activePreviewCanvas.value.minHeight}px` : `${activePreviewCanvas.value.minHeight * zoomScale.value}px`
}));
const previewPageStyle = computed(() => ({
  width: `${activePreviewCanvas.value.width}px`,
  minHeight: `${activePreviewCanvas.value.minHeight}px`,
  transform: `scale(${zoomScale.value})`
}));
const isSectionRailCollapsed = computed(() => layoutState.value.isSectionRailCollapsed);
const isPropertyPanelCollapsed = computed(() => layoutState.value.isPropertyPanelCollapsed);

function selectSection(sectionId: BuilderSectionId) {
  selectedSectionId.value = sectionId;
  activeTab.value = "content";
  builderActionStatus.value = `UI-only: chọn section ${sectionId}; chưa tải draft detail từ builder API.`;
}

function moveSection(sectionId: BuilderSectionId, direction: "up" | "down") {
  sectionOrder.value = getMovedBuilderSectionIds(sectionOrder.value, sectionId, direction);
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = null;
  builderActionStatus.value =
    `UI-only: di chuyển section ${sectionId} ${direction}; chưa lưu thứ tự vào builder draft API.`;
}

function toggleSectionVisibility(sectionId: BuilderSectionId) {
  const previousSection = sectionDraft.value.find((section) => section.id === sectionId);
  sectionDraft.value = toggleBuilderSectionVisibility(sectionDraft.value, sectionId);
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = null;
  builderActionStatus.value =
    `UI-only: ${previousSection?.isVisible ? "ẩn" : "hiện"} section ${sectionId} trong draft local; chưa lưu visibility vào builder API.`;
}

function toggleSectionMenu(sectionId: BuilderSectionId) {
  selectedSectionId.value = sectionId;
  openSectionMenuId.value = openSectionMenuId.value === sectionId ? null : sectionId;
}

function setBreakpoint(breakpointId: BuilderBreakpointId) {
  activeBreakpoint.value = breakpointId;
  builderActionStatus.value =
    `UI-only: đổi preview sang ${previewCanvasConfig[breakpointId].label}; chưa render iframe sandbox từ builder draft API.`;
}

function setZoom(zoom: (typeof builderZoomLevels)[number]) {
  activeZoom.value = zoom;
  builderActionStatus.value =
    `UI-only: zoom canvas ${zoom}; chỉ dùng transform preview local, chưa lưu cấu hình builder.`;
}

function setActiveTab(tabId: BuilderInspectorTabId) {
  activeTab.value = tabId;
  builderActionStatus.value =
    `UI-only: mở property tab ${tabId}; các field vẫn là draft local cho tới khi builder store/API sẵn sàng.`;
}

function toggleSectionRail() {
  layoutState.value = toggleBuilderShellPanel(layoutState.value, "sections");
  builderActionStatus.value =
    `UI-only: ${isSectionRailCollapsed.value ? "thu gọn" : "mở"} section rail bằng transition 180ms; chưa lưu workspace preference.`;
}

function togglePropertyPanel() {
  layoutState.value = toggleBuilderShellPanel(layoutState.value, "properties");
  builderActionStatus.value =
    `UI-only: ${isPropertyPanelCollapsed.value ? "thu gọn" : "mở"} property panel bằng transition 180ms; chưa lưu workspace preference.`;
}

function recordConflictAudit(action: "refresh" | "override") {
  const actionLabel = action === "refresh" ? "Refresh" : "Override";
  const intent =
    action === "refresh"
      ? "tải lại section mới nhất trước khi tiếp tục chỉnh sửa"
      : "giữ thay đổi local và yêu cầu audit actor khi backend hỗ trợ";

  conflictAuditMessage.value =
    `Audit local: ${actionLabel} ${builderConflictBanner.code} cho ${builderConflictBanner.sectionName} để ${intent}. Chưa gọi builder API.`;
}

function recordBuilderAction(actionLabel: string) {
  builderActionDraft.value = {
    actionLabel,
    sectionLabel: selectedSection.value.label,
    tabLabel: activeTab.value,
    breakpointLabel: activePreviewCanvas.value.label,
    statusMessage:
      `${actionLabel}: draft action local cho ${selectedSection.value.label}; chua goi builder draft/version API, publish worker hay audit persistence.`
  };
  builderActionStatus.value = builderActionDraft.value.statusMessage;
}
</script>

<template>
  <section class="builder-shell" aria-labelledby="builder-shell-title">
    <header class="builder-topbar">
      <button class="tenant-switcher" type="button" @click="recordBuilderAction('Tenant switcher')">
        <span aria-hidden="true">🏥</span>
        <strong>{{ builderTopbarState.clinicName }}</strong>
        <span aria-hidden="true">∨</span>
      </button>

      <div class="builder-topbar__center" aria-label="Preview controls">
        <div class="breakpoint-switcher" role="group" aria-label="Breakpoint preview">
          <button
            v-for="breakpoint in builderBreakpoints"
            :key="breakpoint.id"
            type="button"
            :class="{ 'is-active': activeBreakpoint === breakpoint.id }"
            @click="setBreakpoint(breakpoint.id)"
          >
            <span aria-hidden="true">{{ breakpoint.icon }}</span>
            {{ breakpoint.label }}
          </button>
        </div>
        <button class="icon-button" type="button" aria-label="Undo" @click="recordBuilderAction('Undo')">↶</button>
        <button class="icon-button icon-button--muted" type="button" aria-label="Redo" @click="recordBuilderAction('Redo')">↷</button>
      </div>

      <div class="builder-actions">
        <span class="draft-pill" role="status">
          <i aria-hidden="true"></i>
          {{ builderTopbarState.statusLabel }}
        </span>
        <button class="secondary-action" type="button" @click="recordBuilderAction('Preview')">👁 Preview</button>
        <button class="primary-action" type="button" @click="recordBuilderAction('Publish')">🚀 Publish</button>
      </div>
    </header>

    <section class="builder-conflict-banner" aria-label="Website Builder conflict 409">
      <span class="builder-conflict-banner__icon" aria-hidden="true">!</span>
      <div>
        <strong>
          {{ builderConflictBanner.editorName }} đang {{ builderConflictBanner.actionLabel }}
          {{ builderConflictBanner.sectionName }}
        </strong>
        <p>{{ builderConflictBanner.message }}</p>
        <p v-if="conflictAuditMessage" class="builder-conflict-banner__audit" role="status" aria-live="polite">
          {{ conflictAuditMessage }}
        </p>
      </div>
      <button type="button" @click="recordConflictAudit('refresh')">Refresh</button>
      <button type="button" class="builder-conflict-banner__override" @click="recordConflictAudit('override')">
        Override
      </button>
    </section>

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
          <button v-if="!isSectionRailCollapsed" type="button" @click="recordBuilderAction('Add section')">+ Thêm</button>
        </header>
        <div v-if="isSectionRailCollapsed" class="collapsed-panel-label" aria-hidden="true">Sections</div>
        <div v-else class="section-list">
          <article
            v-for="(section, index) in orderedBuilderSections"
            :key="section.id"
            class="section-row"
            :class="{ 'is-selected': selectedSectionId === section.id }"
          >
            <span class="drag-handle" aria-hidden="true">⋮⋮</span>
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
                  :disabled="index === orderedBuilderSections.length - 1"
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
              @click="setZoom(zoom)"
            >
              {{ zoom }}
            </button>
          </div>
        </div>

        <div class="preview-viewport" :class="{ 'is-fit': activeZoom === 'Fit' }" :style="previewViewportStyle">
          <article class="preview-page" :style="previewPageStyle" role="document" aria-label="Live preview">
            <header class="preview-page__nav">
              <strong>✚ Phòng Khám RHM Hà Đông</strong>
              <button type="button" @click="recordBuilderAction('Preview nav CTA')">Đặt lịch</button>
            </header>

            <section
              v-if="visiblePreviewSectionIds.includes('hero')"
              class="preview-hero"
              :class="{ 'is-selected': selectedSectionId === 'hero' }"
            >
              <span class="time-pill">🕐 Hôm nay 14:30</span>
              <h2>Phòng khám răng hàm mặt hiện đại tại Hà Đông</h2>
              <p>8 bác sĩ chuyên khoa · Đã phục vụ 2.400+ khách hàng</p>
              <button type="button" @click="recordBuilderAction('Preview hero CTA')">Đặt lịch ngay →</button>
            </section>
            <span
              v-if="selectedSectionId === 'hero' && visiblePreviewSectionIds.includes('hero')"
              class="selected-chip"
            >
              Hero section · selected
            </span>

            <section
              v-if="visiblePreviewSectionIds.includes('services')"
              class="preview-services"
              :class="{ 'is-selected': selectedSectionId === 'services' }"
            >
              <h2>Dịch vụ nha khoa</h2>
              <div>
                <article v-for="service in previewServices" :key="service.label">
                  <span aria-hidden="true">{{ service.icon }}</span>
                  <strong>{{ service.label }}</strong>
                </article>
              </div>
            </section>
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
              @click="setActiveTab(tab.id)"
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
          <p class="property-kicker">{{ selectedSection.label.toUpperCase() }} SECTION · {{ activeTab }}</p>

          <label v-for="field in inspectorFields" :key="field.label" class="property-field">
            <span>{{ field.label }}</span>
            <button
              v-if="field.fieldType === 'upload'"
              class="upload-field"
              type="button"
              @click="recordBuilderAction(`${field.label} upload`)"
            >
              <strong aria-hidden="true">⤴</strong>
              {{ field.value }}
            </button>
            <button
              v-else-if="field.fieldType === 'color'"
              class="color-field"
              type="button"
              :style="{ '--builder-swatch-color': field.value }"
              @click="recordBuilderAction(`${field.label} color`)"
            >
              <i aria-hidden="true"></i>
              <span>{{ field.tokenName }}</span>
            </button>
            <button
              v-else-if="field.fieldType === 'toggle'"
              class="toggle-field"
              type="button"
              @click="recordBuilderAction(`${field.label} toggle`)"
            >
              <span>{{ field.value }}</span>
              <i aria-hidden="true"></i>
            </button>
            <textarea v-else-if="field.fieldType === 'textarea'" :value="field.value" rows="2" readonly></textarea>
            <input v-else :value="field.value" readonly />
          </label>
        </div>
      </aside>
    </div>

    <footer class="builder-footer">
      <span role="status" aria-live="polite">
        <i aria-hidden="true"></i>
        {{ builderActionStatus || builderTopbarState.footerSavedLabel }}
      </span>
      <strong>⚠ {{ builderTopbarState.conflictLabel }}</strong>
    </footer>

    <section v-if="builderActionDraft" class="builder-action-draft-card" aria-labelledby="builder-action-draft-title">
      <p>Local builder action</p>
      <h2 id="builder-action-draft-title">{{ builderActionDraft.actionLabel }}</h2>
      <span>{{ builderActionDraft.sectionLabel }} · {{ builderActionDraft.tabLabel }} · {{ builderActionDraft.breakpointLabel }}</span>
      <small>{{ builderActionDraft.statusMessage }}</small>
    </section>
  </section>
</template>

<style scoped>
.builder-shell {
  min-width: 0;
  min-height: 100vh;
  display: grid;
  grid-template-rows: 56px auto minmax(0, 1fr) 32px auto;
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
  border: 0;
  border-radius: 8px;
  padding: 8px 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
}

.tenant-switcher strong {
  max-width: 240px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
  line-height: 16px;
}

.tenant-switcher span:last-child {
  color: var(--color-text-muted);
  font-weight: 800;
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

.icon-button {
  width: 36px;
  height: 36px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 900;
}

.icon-button--muted {
  color: var(--color-text-muted);
}

.builder-actions {
  gap: 12px;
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
  padding: 0 16px;
  font-size: 13px;
  font-weight: 800;
  white-space: nowrap;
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

.builder-conflict-banner {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 12px;
  border-bottom: 1px solid color-mix(in srgb, var(--color-status-warning) 35%, var(--color-border-subtle));
  padding: 10px 16px;
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
}

.builder-conflict-banner__icon {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-status-warning) 20%, var(--color-surface-elevated));
  color: var(--color-status-warning);
  font-size: 13px;
  font-weight: 900;
}

.builder-conflict-banner div {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.builder-conflict-banner strong,
.builder-conflict-banner p {
  margin: 0;
}

.builder-conflict-banner strong {
  color: var(--color-status-warning);
  font-size: 13px;
  line-height: 18px;
}

.builder-conflict-banner p {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 17px;
}

.builder-conflict-banner__audit {
  color: var(--color-text-primary);
  font-weight: 700;
}

.builder-conflict-banner button {
  min-height: 32px;
  border: 1px solid var(--color-status-warning);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-status-warning);
  font-size: 12px;
  font-weight: 800;
  white-space: nowrap;
}

.builder-conflict-banner button.builder-conflict-banner__override {
  border-color: transparent;
  background: var(--color-status-warning);
  color: var(--color-on-brand);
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
  min-height: 72px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 8px;
}

.builder-body.is-section-rail-collapsed .section-rail {
  padding: 12px 8px;
}

.builder-body.is-section-rail-collapsed .section-rail header {
  min-height: 40px;
  justify-content: center;
  padding-bottom: 0;
}

.section-rail h2,
.preview-page h2,
.property-kicker {
  margin: 0;
}

.section-rail h2 {
  font-size: 14px;
  line-height: 18px;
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
}

.panel-collapse-button:hover,
.panel-collapse-button:focus-visible {
  color: var(--color-text-primary);
}

.collapsed-panel-label {
  writing-mode: vertical-rl;
  transform: rotate(180deg);
  margin: 12px auto 0;
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 900;
  letter-spacing: 0;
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
  text-align: left;
}

.section-select-button {
  min-width: 0;
  border: 0;
  padding: 0;
  background: transparent;
  color: var(--color-text-primary);
  text-align: left;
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

.visibility-toggle-button {
  width: 24px;
  height: 24px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  padding: 0;
  background: transparent;
}

.visibility-toggle-button:hover,
.visibility-toggle-button:focus-visible {
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
}

.section-kebab {
  position: relative;
  min-width: 0;
  display: grid;
  place-items: center;
}

.section-kebab__trigger {
  width: 24px;
  height: 24px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 6px;
  background: transparent;
  color: var(--color-text-muted);
  font-size: 14px;
  font-weight: 900;
}

.section-kebab__trigger:hover,
.section-kebab__trigger:focus-visible {
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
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
}

.section-kebab__menu button:hover,
.section-kebab__menu button:focus-visible {
  background: var(--color-surface-muted);
}

.section-kebab__menu button:disabled {
  cursor: not-allowed;
  opacity: 0.45;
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
  transition: width 120ms ease, min-height 120ms ease;
}

.preview-viewport.is-fit {
  display: grid;
  justify-items: center;
}

.preview-page {
  min-height: 1180px;
  position: relative;
  overflow: hidden;
  border-radius: 8px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-3);
  transform-origin: top center;
  transition: transform 120ms ease;
}

.preview-page__nav {
  min-height: 48px;
  justify-content: space-between;
  gap: 16px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 24px;
}

.preview-page__nav strong {
  font-size: 14px;
}

.preview-page__nav button {
  border: 0;
  border-radius: 8px;
  padding: 6px 14px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
}

.preview-hero {
  display: grid;
  justify-items: start;
  gap: 12px;
  border: 2px dashed transparent;
  padding: 56px 48px;
  background: var(--color-surface-page);
}

.preview-hero.is-selected,
.preview-services.is-selected {
  border-color: var(--color-brand-primary);
}

.time-pill {
  border-radius: var(--radius-pill);
  padding: 4px 8px;
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-accent);
  font-size: 10px;
  font-weight: 800;
}

.preview-hero h2 {
  max-width: 620px;
  color: var(--color-text-primary);
  font-size: 36px;
  line-height: 44px;
}

.preview-hero p {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 20px;
}

.preview-hero button {
  border: 0;
  border-radius: 12px;
  padding: 12px 20px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 14px;
  font-weight: 800;
}

.selected-chip {
  position: absolute;
  top: 300px;
  left: 0;
  border-radius: 0 6px 6px 0;
  padding: 6px 10px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
}

.preview-services {
  display: grid;
  gap: 12px;
  border: 2px solid transparent;
  padding: 32px 48px;
}

.preview-services h2 {
  font-size: 22px;
  line-height: 28px;
}

.preview-services div {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.preview-services article {
  min-width: 0;
  min-height: 100px;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 14px;
}

.preview-services article span {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: color-mix(in srgb, var(--color-status-specialty) 12%, var(--color-surface-elevated));
}

.preview-services article strong {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 13px;
}

.property-panel {
  border-left: 1px solid var(--color-border-subtle);
}

.property-panel__header {
  min-width: 0;
  min-height: 48px;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  border-bottom: 1px solid var(--color-border-subtle);
}

.builder-body.is-property-panel-collapsed .property-panel__header {
  grid-template-columns: 1fr;
  justify-items: center;
  border-bottom: 0;
}

.property-tabs {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.property-tabs button {
  min-height: 48px;
  border: 0;
  border-bottom: 2px solid transparent;
  background: transparent;
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 700;
}

.property-tabs button.is-active {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary);
}

.property-content {
  display: grid;
  gap: 16px;
  padding: 20px 16px;
}

.property-kicker {
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 900;
  line-height: 16px;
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
.upload-field,
.toggle-field,
.color-field {
  width: 100%;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 12px;
}

.property-field input {
  min-height: 36px;
  padding: 0 12px;
}

.property-field textarea {
  min-height: 54px;
  resize: none;
  padding: 9px 12px;
  line-height: 18px;
}

.upload-field {
  min-height: 88px;
  display: grid;
  place-items: center;
  gap: 6px;
  border-style: dashed;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-weight: 800;
}

.upload-field strong {
  color: var(--color-text-muted);
  font-size: 24px;
}

.color-field {
  min-height: 40px;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 0 12px;
  text-align: left;
}

.color-field i {
  width: 22px;
  height: 22px;
  flex: 0 0 auto;
  border: 1px solid var(--color-border-strong);
  border-radius: 6px;
  background: var(--builder-swatch-color);
}

.color-field span {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.toggle-field {
  min-height: 36px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 0 12px;
}

.toggle-field i {
  width: 36px;
  height: 20px;
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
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
  border-radius: var(--radius-pill);
  padding: 4px 10px;
  background: color-mix(in srgb, var(--color-status-warning) 14%, var(--color-surface-elevated));
  color: var(--color-status-warning);
  font-size: 11px;
}

.builder-action-draft-card {
  display: grid;
  gap: 8px;
  border-top: 1px solid var(--color-border-subtle);
  padding: 12px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.builder-action-draft-card p,
.builder-action-draft-card h2,
.builder-action-draft-card span,
.builder-action-draft-card small {
  margin: 0;
}

.builder-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.builder-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.builder-action-draft-card span,
.builder-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

@media (max-width: 1180px) {
  .builder-shell {
    grid-template-rows: auto auto minmax(0, 1fr) auto auto;
  }

  .builder-topbar {
    grid-template-columns: 1fr;
    padding: 12px 16px;
  }

  .builder-topbar__center,
  .builder-actions {
    justify-content: flex-start;
    overflow-x: auto;
  }

  .builder-conflict-banner {
    grid-template-columns: auto minmax(0, 1fr);
  }

  .builder-conflict-banner button {
    width: 100%;
  }

  .builder-body {
    grid-template-columns: minmax(0, 1fr);
    overflow: auto;
  }

  .section-rail,
  .property-panel {
    overflow: visible;
  }

  .section-list {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .canvas-stage {
    overflow: visible;
  }

  .property-panel {
    border-left: 0;
    border-top: 1px solid var(--color-border-subtle);
  }
}

@media (max-width: 640px) {
  .builder-topbar,
  .canvas-stage,
  .section-rail {
    padding-inline: 12px;
  }

  .tenant-switcher strong {
    max-width: 260px;
  }

  .breakpoint-switcher,
  .zoom-switcher {
    width: 100%;
    justify-content: space-between;
  }

  .breakpoint-switcher button,
  .zoom-switcher button,
  .secondary-action,
  .primary-action {
    flex: 1 1 auto;
  }

  .section-list,
  .preview-services div {
    grid-template-columns: 1fr;
  }

  .canvas-stage__toolbar {
    display: grid;
  }

  .preview-viewport,
  .preview-page {
    min-height: 760px;
  }

  .preview-hero,
  .preview-services {
    padding: 28px 20px;
  }

  .preview-hero h2 {
    font-size: 24px;
    line-height: 30px;
  }

  .selected-chip {
    position: static;
    display: inline-flex;
    margin-left: 20px;
    transform: translateY(-50%);
  }

  .builder-footer {
    display: grid;
    padding: 8px 12px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .builder-shell * {
    scroll-behavior: auto;
  }

  .builder-body {
    transition: none;
  }

  .preview-viewport,
  .preview-page {
    transition: none;
  }
}
</style>
