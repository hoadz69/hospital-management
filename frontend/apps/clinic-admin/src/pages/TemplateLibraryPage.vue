<script setup lang="ts">
import { ArrowRight, Check, Search } from "lucide-vue-next";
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

const specialties = ["Tất cả", "Nha khoa", "Mắt", "Da liễu", "Nhi", "Đa khoa"] as const;
const layoutStyles: Array<{ value: TemplateLibraryTemplate["layoutStyle"]; label: string }> = [
  { value: "Modern", label: "Hiện đại" },
  { value: "Classic", label: "Cổ điển" },
  { value: "Minimal", label: "Tối giản" }
];
const colorThemes: Array<{ value: TemplateLibraryTemplate["colorTheme"]; label: string }> = [
  { value: "Blue", label: "Xanh dương" },
  { value: "Green", label: "Xanh ngọc y khoa" },
  { value: "Pink", label: "Hồng dịu" },
  { value: "Purple", label: "Tím nhã nhặn" }
];
const tabs: Array<{ id: TemplateTab; label: string }> = [
  { id: "templates", label: "Giao diện có sẵn" },
  { id: "custom", label: "Tùy chỉnh" },
  { id: "mine", label: "Mẫu của tôi" }
];

const activeSpecialty = ref<(typeof specialties)[number]>("Tất cả");
const activeLayoutStyles = ref<Set<TemplateLibraryTemplate["layoutStyle"]>>(new Set());
const activeColorThemes = ref<Set<TemplateLibraryTemplate["colorTheme"]>>(new Set());
const activeTab = ref<TemplateTab>("templates");
const searchTerm = ref("");
const templates = ref<TemplateLibraryTemplate[]>([]);
const templateLoading = ref(true);
const templateError = ref("");
const pendingApplyTemplate = ref<TemplateLibraryTemplate | null>(null);
const lastApplySelection = ref<{
  templateName: string;
  mode: TemplateApplyMode;
} | null>(null);
const applyingTemplateKey = ref("");
const templateApplyError = ref("");
const templateDiffAreas = ref<string[]>([]);
const templateDiffSource = ref<TemplateLibrarySource>("mock");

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

  return templateApplyModes.find((mode) => mode.id === lastApplySelection.value?.mode)?.title ?? "Chỉ áp dụng giao diện";
});

const emptyTemplateMessage = computed(() => {
  if (activeTab.value === "custom") {
    return "Bạn chưa tạo giao diện tùy chỉnh nào. Hãy chọn một mẫu có sẵn rồi chỉnh sửa trong Thiết kế Website.";
  }

  if (activeTab.value === "mine") {
    return "Danh sách mẫu đã lưu của phòng khám đang trống.";
  }

  return "Không tìm thấy giao diện mẫu phù hợp với bộ lọc hiện tại.";
});

function setSpecialty(specialty: (typeof specialties)[number]) {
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

function setTemplateTab(tab: TemplateTab) {
  activeTab.value = tab;
}

function previewApply(template: TemplateLibraryTemplate) {
  pendingApplyTemplate.value = template;
  lastApplySelection.value = null;
  templateApplyError.value = "";
  templateDiffAreas.value = [];
  templateDiffSource.value = "mock";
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

  pendingApplyTemplate.value = {
    ...template,
    ...detail,
    id: template.id,
    applied: template.applied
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
    lastApplySelection.value = {
      templateName: template.name,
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

onMounted(loadTemplateRegistry);
</script>

<template>
  <section class="template-library-page" aria-labelledby="template-library-title">
    <aside class="filter-rail" aria-label="Bộ lọc giao diện mẫu">
      <h2 id="template-library-title">Bộ lọc giao diện</h2>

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
            <Check v-if="activeSpecialty === specialty" :size="11" />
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
            <Check v-if="activeLayoutStyles.has(style.value)" :size="11" />
          </span>
          <span>{{ style.label }}</span>
        </button>
      </section>

      <section class="filter-group" aria-labelledby="template-theme-filter">
        <h3 id="template-theme-filter">Tông màu</h3>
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
            <Check v-if="activeColorThemes.has(theme.value)" :size="11" />
          </span>
          <span>{{ theme.label }}</span>
        </button>
      </section>
    </aside>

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

        <label class="template-search">
          <Search :size="15" class="search-icon" aria-hidden="true" />
          <input v-model="searchTerm" type="search" placeholder="Tìm giao diện theo tên hoặc chuyên khoa..." />
        </label>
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

            <span v-if="template.applied" class="applied-badge" aria-label="Giao diện đang áp dụng">
              <Check :size="13" aria-hidden="true" />
              <span>Đang áp dụng</span>
            </span>
            <button
              v-else
              type="button"
              class="apply-btn"
              :disabled="applyingTemplateKey === template.id"
              @click="previewApply(template)"
            >
              <span>{{ applyingTemplateKey === template.id ? "Đang áp dụng..." : "Áp dụng" }}</span>
              <ArrowRight v-if="applyingTemplateKey !== template.id" :size="13" aria-hidden="true" />
            </button>
          </footer>
        </article>

        <p v-if="!templateLoading && visibleTemplates.length === 0" class="empty-result" role="status" aria-live="polite">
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
  grid-template-columns: 230px minmax(0, 1fr);
  align-items: start;
  gap: 20px;
}

.filter-rail {
  min-width: 0;
  display: grid;
  gap: 18px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  padding: 20px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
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

.filter-rail h2 {
  color: #0f172a;
  font-size: 15px;
  font-weight: 800;
}

.filter-group {
  display: grid;
  gap: 8px;
}

.filter-group h3 {
  color: #475569;
  font-size: 12px;
  font-weight: 700;
}

.check-row {
  width: 100%;
  min-height: 28px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 0;
  padding: 2px 0;
  background: transparent;
  color: #0f172a;
  text-align: left;
  font-size: 13px;
  cursor: pointer;
}

.check-box {
  width: 16px;
  height: 16px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border: 1px solid #cbd5e1;
  border-radius: 5px;
  background: #ffffff;
  color: #ffffff;
}

.check-row--active .check-box {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
}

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
  border-radius: 10px;
  padding: 4px;
  background: #ffffff;
}

.template-tabs button {
  min-height: 34px;
  border: 0;
  border-radius: 8px;
  padding: 0 14px;
  background: transparent;
  color: #475569;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.template-tabs .template-tab--active {
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.template-search {
  min-width: 240px;
  flex: 0 1 320px;
  min-height: 40px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: 8px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 12px;
  background: #ffffff;
}

.template-search:focus-within {
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.search-icon {
  color: #64748b;
}

.template-search input {
  min-width: 0;
  border: 0;
  outline: 0;
  background: transparent;
  color: #0f172a;
  font-size: 13px;
}

.template-note,
.empty-result {
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 12px 14px;
  background: #ffffff;
  color: #475569;
  font-size: 13px;
  line-height: 20px;
}

.template-note--success {
  border-color: #ccfbf1;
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

.template-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.empty-result {
  grid-column: 1 / -1;
}

.template-card {
  min-width: 0;
  display: grid;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 14px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
}

.template-card--applied {
  border: 2px solid var(--color-brand-primary, #0d9488);
  padding: 13px;
}

.template-thumb {
  min-height: 190px;
  display: grid;
  align-content: start;
  gap: 10px;
  border-radius: 10px;
  padding: 16px;
  overflow: hidden;
}

.template-thumb[data-tone="blue"] {
  background: linear-gradient(135deg, #0284c7, #38bdf8);
}

.template-thumb[data-tone="purple"] {
  background: linear-gradient(135deg, #7c3aed, #a78bfa);
}

.template-thumb[data-tone="peach"] {
  background: linear-gradient(135deg, #ea580c, #fb923c);
}

.template-thumb[data-tone="teal"] {
  background: linear-gradient(135deg, #0f766e, #14b8a6);
}

.template-thumb[data-tone="brand"] {
  background: linear-gradient(135deg, #0d9488, #2dd4bf);
}

.template-thumb[data-tone="dark"] {
  background: linear-gradient(135deg, #0f172a, #334155);
}

.template-thumb strong {
  justify-self: start;
  border-radius: 6px;
  padding: 4px 8px;
  background: rgba(255, 255, 255, 0.94);
  color: #0f172a;
  font-size: 11px;
  font-weight: 700;
}

.thumb-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
}

.thumb-grid span {
  height: 36px;
  border-radius: 4px;
  background: rgba(255, 255, 255, 0.85);
}

.template-card-footer {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 10px;
}

.template-card-footer div {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.template-card h3 {
  overflow: hidden;
  color: #0f172a;
  font-size: 14px;
  font-weight: 800;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.template-card p {
  color: #64748b;
  font-size: 12px;
}

.apply-btn,
.applied-badge {
  min-height: 32px;
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 0;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
}

.apply-btn {
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  cursor: pointer;
}

.apply-btn:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.apply-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.applied-badge {
  background: #ecfdf5;
  color: #047857;
}

@media (max-width: 1120px) {
  .template-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 820px) {
  .template-library-page {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 560px) {
  .template-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
