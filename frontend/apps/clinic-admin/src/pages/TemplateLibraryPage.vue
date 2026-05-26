<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import TemplateApplyModesDialog from "../components/TemplateApplyModesDialog.vue";
import { templateApplyModes, type TemplateApplyMode } from "../components/templateApplyModesDialogModel";
import {
  templateLibraryClient,
  type TemplateLibraryApplyResult,
  type TemplateLibraryDiffResult,
  type TemplateLibrarySource,
  type TemplateLibraryTemplate
} from "../services/templateLibraryClient";

type TemplateTab = "templates" | "custom" | "mine";
type TemplateLibraryActionDraft = {
  title: string;
  detail: string;
  backendScope: string;
};

const specialties = ["Tất cả", "Nha khoa", "Mắt", "Da liễu", "Nhi", "Đa khoa"] as const;
const layoutStyles = ["Modern", "Classic", "Minimal"] as const;
const colorThemes = ["Blue", "Green", "Pink", "Purple"] as const;
const tabs: Array<{ id: TemplateTab; label: string }> = [
  { id: "templates", label: "Templates" },
  { id: "custom", label: "Custom" },
  { id: "mine", label: "My templates" }
];

const activeSpecialty = ref<(typeof specialties)[number]>("Tất cả");
const activeLayoutStyles = ref<Set<TemplateLibraryTemplate["layoutStyle"]>>(new Set());
const activeColorThemes = ref<Set<TemplateLibraryTemplate["colorTheme"]>>(new Set());
const activeTab = ref<TemplateTab>("templates");
const searchTerm = ref("");
const templates = ref<TemplateLibraryTemplate[]>([]);
const templateSource = ref<TemplateLibrarySource>("mock");
const templateLoading = ref(true);
const templateError = ref("");
const pendingApplyTemplate = ref<TemplateLibraryTemplate | null>(null);
const lastApplySelection = ref<{
  templateName: string;
  mode: TemplateApplyMode;
  source: TemplateLibrarySource;
  status: string;
} | null>(null);
const templateActionDraft = ref<TemplateLibraryActionDraft | null>(null);
const applyingTemplateKey = ref("");
const templateApplyError = ref("");
const templateDiffAreas = ref<string[]>([]);
const templateDiffSource = ref<TemplateLibrarySource>("mock");
const templatePreviewDetail = ref<TemplateLibraryTemplate | null>(null);

const templateSourceLabel = computed(() => (templateSource.value === "api" ? "API-backed" : "Mock fallback"));

const visibleTemplates = computed(() => {
  if (activeTab.value !== "templates") {
    return [];
  }

  const query = searchTerm.value.trim().toLocaleLowerCase("vi-VN");

  return templates.value.filter((template) => {
    const matchesSpecialty = activeSpecialty.value === "Tất cả" || template.specialty === activeSpecialty.value;
    const matchesLayout =
      activeLayoutStyles.value.size === 0 || activeLayoutStyles.value.has(template.layoutStyle);
    const matchesTheme = activeColorThemes.value.size === 0 || activeColorThemes.value.has(template.colorTheme);
    const matchesSearch =
      query.length === 0 ||
      template.name.toLocaleLowerCase("vi-VN").includes(query) ||
      template.specialty.toLocaleLowerCase("vi-VN").includes(query);

    return matchesSpecialty && matchesLayout && matchesTheme && matchesSearch;
  });
});

const lastApplyModeLabel = computed(() => {
  if (!lastApplySelection.value) {
    return "";
  }

  return templateApplyModes.find((mode) => mode.id === lastApplySelection.value?.mode)?.title ?? "Apply Style Only";
});

const lastApplySourceLabel = computed(() => {
  if (!lastApplySelection.value) {
    return "";
  }

  return lastApplySelection.value.source === "api" ? "API-backed" : "Mock fallback";
});

const templateThemeTokenPreview = computed(() => {
  const tokens = templatePreviewDetail.value?.themeTokens;
  if (!tokens) {
    return "";
  }

  return Object.entries(tokens)
    .slice(0, 3)
    .map(([key, value]) => `${key} ${value}`)
    .join(" · ");
});

const emptyTemplateMessage = computed(() => {
  if (activeTab.value === "custom") {
    return "Custom templates chưa có dữ liệu lưu; chờ Website CMS template builder contract.";
  }

  if (activeTab.value === "mine") {
    return "My templates chưa có dữ liệu lưu; chờ Website CMS saved-template contract.";
  }

  return "Không có template khớp bộ lọc hiện tại.";
});

function setSpecialty(specialty: (typeof specialties)[number]) {
  activeSpecialty.value = specialty;
  templateActionDraft.value = {
    title: "Specialty filter draft",
    detail: `${specialty}: registry hien tai dang loc tai client voi ${visibleTemplates.value.length} ket qua.`,
    backendScope:
      "Template registry query, saved-template view va filter analytics van la backend/Website CMS provider slice sau."
  };
}

function toggleLayoutStyle(style: TemplateLibraryTemplate["layoutStyle"]) {
  const next = new Set(activeLayoutStyles.value);
  const enabled = !next.has(style);
  if (next.has(style)) {
    next.delete(style);
  } else {
    next.add(style);
  }
  activeLayoutStyles.value = next;
  templateActionDraft.value = {
    title: "Layout filter draft",
    detail: `${style}: da ${enabled ? "bat" : "tat"} layout style trong UI local.`,
    backendScope:
      "Template registry server-side facet, saved filter preference va audit query van la backend/Website CMS slice sau."
  };
}

function toggleColorTheme(theme: TemplateLibraryTemplate["colorTheme"]) {
  const next = new Set(activeColorThemes.value);
  const enabled = !next.has(theme);
  if (next.has(theme)) {
    next.delete(theme);
  } else {
    next.add(theme);
  }
  activeColorThemes.value = next;
  templateActionDraft.value = {
    title: "Color theme filter draft",
    detail: `${theme}: da ${enabled ? "bat" : "tat"} color theme trong UI local.`,
    backendScope:
      "Template registry theme facet, personalization persistence va analytics van la backend/Website CMS slice sau."
  };
}

function setTemplateTab(tab: TemplateTab) {
  activeTab.value = tab;
  templateActionDraft.value = {
    title: "Template library tab draft",
    detail:
      tab === "templates"
        ? "Dang xem global template registry hien co."
        : `${tabs.find((item) => item.id === tab)?.label ?? tab}: tab da chon local, chua co saved-template data source.`,
    backendScope:
      "Custom/My templates read-model, saved-template contract va builder draft linkage van la Website CMS/API slice sau."
  };
}

function previewApply(template: TemplateLibraryTemplate) {
  pendingApplyTemplate.value = template;
  lastApplySelection.value = null;
  templateApplyError.value = "";
  templateDiffAreas.value = [];
  templateDiffSource.value = "mock";
  templatePreviewDetail.value = null;
  templateActionDraft.value = {
    title: "Template apply preview draft",
    detail: `${template.name}: da mo apply-mode dialog local, chua goi mutation.`,
    backendScope:
      "Template apply mutation/runtime smoke can safe active-template cleanup/revert path truoc khi danh dau API-backed Done."
  };
  void loadTemplateDetail(template);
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

async function loadTemplateDetail(template: TemplateLibraryTemplate) {
  let detail: TemplateLibraryTemplate;
  try {
    detail = await templateLibraryClient.getTemplateDetail(template.id);
  } catch {
    return;
  }

  if (pendingApplyTemplate.value?.id !== template.id) {
    return;
  }

  const mergedDetail = {
    ...template,
    ...detail,
    id: template.id,
    applied: template.applied
  };
  pendingApplyTemplate.value = mergedDetail;
  templatePreviewDetail.value = mergedDetail;
  templateActionDraft.value = {
    title: "Template detail preview",
    detail: mergedDetail.description
      ? `${mergedDetail.name}: ${mergedDetail.description}`
      : `${mergedDetail.name}: detail API/mock da san sang cho apply preview.`,
    backendScope:
      mergedDetail.defaultModules && mergedDetail.defaultModules.length > 0
        ? `Modules: ${mergedDetail.defaultModules.slice(0, 4).join(", ")}.`
        : "Template detail contract khong tra module mac dinh cho preview nay."
  };
}

async function loadTemplatePreviewDiff(template: TemplateLibraryTemplate, mode: TemplateApplyMode) {
  let result: TemplateLibraryDiffResult;
  try {
    result = await templateLibraryClient.previewTemplateDiff(template.id, toApiApplyMode(mode));
  } catch {
    return;
  }

  if (pendingApplyTemplate.value?.id !== template.id) {
    return;
  }

  templateDiffAreas.value = result.changedAreas;
  templateDiffSource.value = result.source;
}

function handlePreviewModeChange(mode: TemplateApplyMode) {
  const template = pendingApplyTemplate.value;
  if (!template) {
    return;
  }

  void loadTemplatePreviewDiff(template, mode);
}

async function confirmApplyMode(mode: TemplateApplyMode) {
  const template = pendingApplyTemplate.value;
  if (!template) {
    return;
  }

  applyingTemplateKey.value = template.id;
  templateApplyError.value = "";

  try {
    const result = await templateLibraryClient.applyTemplate(template.id, toApiApplyMode(mode));
    markTemplateApplied(result.templateKey);
    templateSource.value = result.source;
    lastApplySelection.value = {
      templateName: template.name,
      mode,
      source: result.source,
      status: result.status
    };
    templateActionDraft.value = {
      title: result.source === "api" ? "Template apply persisted" : "Template apply fallback",
      detail: `${template.name}: ${result.mode} · ${result.status}.`,
      backendScope:
        result.source === "api"
          ? "Template Service active-template da nhan apply request qua Gateway."
          : "Khong co runtime API kha dung, UI chi cap nhat trang thai local."
    };
    pendingApplyTemplate.value = null;
  } catch (error) {
    templateApplyError.value = error instanceof Error ? error.message : "Không áp dụng được template.";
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
    templateSource.value = result.source;
  } catch (error) {
    templates.value = [];
    templateSource.value = "mock";
    templateError.value = error instanceof Error ? error.message : "Không tải được template registry.";
  } finally {
    templateLoading.value = false;
  }
}

onMounted(loadTemplateRegistry);
</script>

<template>
  <section class="template-library-page" aria-labelledby="template-library-title">
    <aside class="filter-rail" aria-label="Bộ lọc template">
      <h2 id="template-library-title">Bộ lọc</h2>

      <section class="filter-group" aria-labelledby="template-specialty-filter">
        <h3 id="template-specialty-filter">Specialty</h3>
        <button
          v-for="specialty in specialties"
          :key="specialty"
          class="check-row"
          :class="{ 'check-row--active': activeSpecialty === specialty }"
          type="button"
          :aria-pressed="activeSpecialty === specialty"
          @click="setSpecialty(specialty)"
        >
          <span class="check-box" aria-hidden="true">{{ activeSpecialty === specialty ? "✓" : "" }}</span>
          <span>{{ specialty }}</span>
        </button>
      </section>

      <section class="filter-group" aria-labelledby="template-layout-filter">
        <h3 id="template-layout-filter">Layout style</h3>
        <button
          v-for="style in layoutStyles"
          :key="style"
          class="check-row"
          :class="{ 'check-row--active': activeLayoutStyles.has(style) }"
          type="button"
          :aria-pressed="activeLayoutStyles.has(style)"
          @click="toggleLayoutStyle(style)"
        >
          <span class="check-box" aria-hidden="true">{{ activeLayoutStyles.has(style) ? "✓" : "" }}</span>
          <span>{{ style }}</span>
        </button>
      </section>

      <section class="filter-group" aria-labelledby="template-theme-filter">
        <h3 id="template-theme-filter">Color theme</h3>
        <button
          v-for="theme in colorThemes"
          :key="theme"
          class="check-row"
          :class="{ 'check-row--active': activeColorThemes.has(theme) }"
          type="button"
          :aria-pressed="activeColorThemes.has(theme)"
          @click="toggleColorTheme(theme)"
        >
          <span class="check-box" aria-hidden="true">{{ activeColorThemes.has(theme) ? "✓" : "" }}</span>
          <span>{{ theme }}</span>
        </button>
      </section>
    </aside>

    <div class="template-content">
      <header class="template-toolbar">
        <div class="template-tabs" role="tablist" aria-label="Template library views">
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

        <label class="template-search">
          <span aria-hidden="true">⌕</span>
          <input v-model="searchTerm" type="search" placeholder="Tìm template..." />
        </label>
      </header>

      <p v-if="activeTab !== 'templates'" class="template-note" role="status" aria-live="polite">
        {{ activeTab === "custom" ? "Custom templates sẽ được nối với builder sau." : "My templates chưa có dữ liệu lưu." }}
      </p>
      <p v-else-if="templateLoading" class="template-note" role="status" aria-live="polite">
        Đang tải template registry từ Gateway...
      </p>
      <p v-else-if="templateError" class="template-note template-note--danger" role="alert">
        {{ templateError }}
      </p>
      <p v-else-if="templateApplyError" class="template-note template-note--danger" role="alert">
        {{ templateApplyError }}
      </p>
      <p v-else-if="lastApplySelection" class="template-note" role="status" aria-live="polite">
        Đã áp dụng {{ lastApplyModeLabel }} cho {{ lastApplySelection.templateName }} qua {{ lastApplySourceLabel }}.
      </p>
      <p v-else class="template-note" role="status" aria-live="polite">
        {{ templateSourceLabel }} template registry.
      </p>

      <section
        v-if="templateActionDraft"
        class="template-action-draft-card"
        aria-labelledby="template-action-draft-title"
      >
        <p>Local template draft</p>
        <h2 id="template-action-draft-title">{{ templateActionDraft.title }}</h2>
        <span>{{ templateActionDraft.detail }}</span>
        <span v-if="templateThemeTokenPreview">
          Theme tokens: {{ templateThemeTokenPreview }}
        </span>
        <small>{{ templateActionDraft.backendScope }}</small>
      </section>

      <div class="template-grid" aria-live="polite">
        <article
          v-for="template in visibleTemplates"
          :key="template.id"
          class="template-card"
          :class="{ 'template-card--applied': template.applied }"
        >
          <div class="template-thumb" :data-tone="template.previewTone" aria-hidden="true">
            <strong>{{ template.name }}</strong>
            <span class="thumb-grid">
              <span></span>
              <span></span>
              <span></span>
            </span>
          </div>

          <footer class="template-card-footer">
            <div>
              <h3>{{ template.name }}</h3>
              <p>{{ template.specialty }}</p>
            </div>

            <span v-if="template.applied" class="applied-badge" aria-label="Template đang áp dụng">
              ✓ Đang áp dụng
            </span>
            <button
              v-else
              type="button"
              :disabled="applyingTemplateKey === template.id"
              @click="previewApply(template)"
            >
              {{ applyingTemplateKey === template.id ? "Applying..." : "Apply →" }}
            </button>
          </footer>
        </article>

        <p v-if="visibleTemplates.length === 0" class="empty-result" role="status" aria-live="polite">
          {{ emptyTemplateMessage }}
        </p>
      </div>
    </div>

    <TemplateApplyModesDialog
      :open="pendingApplyTemplate !== null"
      :template-name="pendingApplyTemplate?.name ?? ''"
      :supported-modes="pendingApplyTemplate?.supportedModes ?? []"
      :preview-areas="templateDiffAreas"
      :preview-source="templateDiffSource"
      @close="closeApplyDialog"
      @confirm="confirmApplyMode"
      @mode-change="handlePreviewModeChange"
    />
  </section>
</template>

<style scoped>
.template-library-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 220px minmax(0, 1fr);
  align-items: start;
  gap: 24px;
}

.filter-rail {
  min-width: 0;
  display: grid;
  gap: 16px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: 20px;
  background: var(--color-surface-elevated);
}

.filter-rail h2,
.filter-group h3,
.check-row span,
.template-card h3,
.template-card p,
.template-note,
.empty-result {
  margin: 0;
}

.template-note--danger {
  border-color: var(--color-status-danger);
  color: var(--color-status-danger);
}

.filter-rail h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.filter-group {
  display: grid;
  gap: 6px;
}

.filter-group h3 {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
  font-weight: 700;
  letter-spacing: 0;
}

.check-row {
  width: 100%;
  min-height: 24px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 0;
  padding: 2px 0;
  background: transparent;
  color: var(--color-text-primary);
  text-align: left;
  font-size: 12px;
  line-height: 15px;
}

.check-box {
  width: 14px;
  height: 14px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
  color: var(--color-on-brand);
  font-size: 9px;
  font-weight: 800;
  line-height: 1;
}

.check-row--active .check-box {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
}

.template-content {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.template-toolbar {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(220px, 280px);
  align-items: center;
  justify-content: space-between;
  gap: 16px;
}

.template-tabs {
  display: flex;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  padding: 4px;
  background: var(--color-surface-elevated);
}

.template-tabs button {
  min-height: 32px;
  border: 0;
  border-radius: 8px;
  padding: 0 16px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

.template-tabs .template-tab--active {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.template-search {
  min-width: 0;
  min-height: 36px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
}

.template-search span {
  color: var(--color-text-muted);
  font-size: 13px;
}

.template-search input {
  min-width: 0;
  border: 0;
  outline: 0;
  background: transparent;
  color: var(--color-text-primary);
  font-size: 12px;
}

.template-search input::placeholder {
  color: var(--color-text-muted);
}

.template-note,
.empty-result,
.template-action-draft-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.template-action-draft-card {
  display: grid;
  gap: 6px;
  border-color: color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.template-action-draft-card p,
.template-action-draft-card h2,
.template-action-draft-card span,
.template-action-draft-card small {
  margin: 0;
}

.template-action-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 800;
  letter-spacing: 0;
  text-transform: uppercase;
}

.template-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.template-action-draft-card span,
.template-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.template-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.template-card {
  min-width: 0;
  display: grid;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 14px;
  background: var(--color-surface-elevated);
}

.template-card--applied {
  border: 2px solid var(--color-status-success);
  padding: 13px;
}

.template-thumb {
  min-height: 220px;
  display: grid;
  align-content: start;
  gap: 8px;
  border-radius: 8px;
  padding: 16px;
  overflow: hidden;
}

.template-thumb[data-tone="blue"] {
  background: var(--color-status-info);
}

.template-thumb[data-tone="purple"] {
  background: var(--color-status-specialty);
}

.template-thumb[data-tone="peach"] {
  background: var(--color-brand-secondary);
}

.template-thumb[data-tone="teal"] {
  background: var(--color-brand-accent);
}

.template-thumb[data-tone="brand"] {
  background: var(--color-brand-primary);
}

.template-thumb[data-tone="dark"] {
  background: var(--color-admin-sidebar);
}

.template-thumb strong {
  justify-self: start;
  border-radius: 4px;
  padding: 4px 6px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 9px;
  line-height: 11px;
}

.thumb-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 4px;
}

.thumb-grid span {
  height: 30px;
  border-radius: 2px;
  background: var(--color-surface-elevated);
}

.template-card-footer {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
}

.template-card-footer div {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.template-card h3 {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.template-card p {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
}

.template-card button,
.applied-badge {
  min-height: 28px;
  display: inline-flex;
  align-items: center;
  border: 0;
  border-radius: 6px;
  padding: 0 12px;
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.template-card button {
  background: var(--color-brand-primary);
}

.applied-badge {
  background: var(--color-status-success);
  font-size: 10px;
}

.empty-result {
  grid-column: 1 / -1;
}

@media (max-width: 1180px) {
  .template-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 860px) {
  .template-library-page {
    grid-template-columns: 1fr;
  }

  .template-toolbar {
    grid-template-columns: 1fr;
    justify-content: stretch;
  }

  .template-tabs {
    width: 100%;
    overflow-x: auto;
  }

  .template-tabs button {
    flex: 1 0 auto;
  }
}

@media (max-width: 640px) {
  .filter-rail,
  .template-card {
    padding: 16px;
  }

  .template-grid {
    grid-template-columns: 1fr;
  }

  .template-thumb {
    min-height: 180px;
  }

  .template-card-footer {
    grid-template-columns: 1fr;
  }

  .template-card button,
  .applied-badge {
    justify-content: center;
    width: 100%;
  }
}
</style>
