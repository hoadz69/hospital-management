<script setup lang="ts">
// Trang Thư viện Mẫu giao diện (Global Template Library) nối GET /api/owner/templates.
import type { OwnerTemplateLibraryItem } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import { formatModuleCode } from "../services/labels";
import { ownerOperationsClient, type OwnerDataSource } from "../services/ownerOperationsClient";

type TemplateApplyMode = "Full" | "Style-only" | "Content-only";

const applyModes: { code: TemplateApplyMode; title: string; helper: string }[] = [
  {
    code: "Full",
    title: "Toàn phần",
    helper: "Áp dụng toàn bộ bảng màu, bố cục khối trang, tính năng mặc định và nội dung gợi ý theo chuyên khoa."
  },
  {
    code: "Style-only",
    title: "Chỉ giao diện",
    helper: "Chỉ cập nhật màu chủ đạo, kiểu chữ và khoảng cách; giữ nguyên toàn bộ nội dung hiện tại của phòng khám."
  },
  {
    code: "Content-only",
    title: "Chỉ khung nội dung",
    helper: "Nạp cấu trúc trang và nội dung gợi ý theo chuyên khoa; giữ nguyên bộ nhận diện thương hiệu của phòng khám."
  }
];

function applyModeLabel(code: TemplateApplyMode): string {
  if (code === "Full") return "Toàn phần";
  if (code === "Style-only") return "Chỉ giao diện";
  return "Chỉ khung nội dung";
}

const templates = ref<OwnerTemplateLibraryItem[]>([]);
const totalTemplatesCount = ref(0);
const totalActiveTenantsCount = ref(0);
const dataSource = ref<OwnerDataSource>("api");
const loading = ref(false);
const loadError = ref<string | null>(null);

const searchQuery = ref("");
const selectedApplyMode = ref<TemplateApplyMode>("Full");
const selectedTemplateKey = ref<string>("");
const applyNotice = ref<string | null>(null);

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Đang đồng bộ" : "Chế độ dữ liệu mẫu"
);
const dataSourceTone = computed(() => (dataSource.value === "api" ? "success" : "warning"));

const filteredTemplates = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  if (!keyword) {
    return templates.value;
  }
  return templates.value.filter((tpl) =>
    [tpl.name, tpl.specialty, tpl.templateKey, tpl.tagline].some((field) =>
      field.toLowerCase().includes(keyword)
    )
  );
});

const selectedTemplate = computed<OwnerTemplateLibraryItem | null>(() => {
  if (templates.value.length === 0) {
    return null;
  }
  return (
    templates.value.find((tpl) => tpl.templateKey === selectedTemplateKey.value) ?? templates.value[0]
  );
});

const totalTenantsUsingTemplates = computed(() =>
  dataSource.value === "api" && templates.value.length > 0
    ? totalActiveTenantsCount.value
    : templates.value.reduce((total, tpl) => total + tpl.activeTenantCount, 0)
);

const mostPopularTemplate = computed<OwnerTemplateLibraryItem | null>(() => {
  if (templates.value.length === 0) {
    return null;
  }
  return [...templates.value].sort((a, b) => b.activeTenantCount - a.activeTenantCount)[0];
});

async function loadTemplates() {
  loading.value = true;
  loadError.value = null;
  try {
    const result = await ownerOperationsClient.listTemplates();
    dataSource.value = result.source;
    templates.value = result.data.items;
    totalTemplatesCount.value = result.data.totalTemplates;
    totalActiveTenantsCount.value = result.data.totalActiveTenants;
    if (result.source === "mock" && result.errorMessage) {
      loadError.value = result.errorMessage;
    }
    if (
      result.data.items.length > 0 &&
      !result.data.items.some((item) => item.templateKey === selectedTemplateKey.value)
    ) {
      selectedTemplateKey.value = result.data.items[0].templateKey;
    }
  } catch (error) {
    dataSource.value = "mock";
    templates.value = [];
    totalTemplatesCount.value = 0;
    totalActiveTenantsCount.value = 0;
    loadError.value =
      error instanceof Error ? error.message : "Không thể tải thư viện mẫu giao diện từ API.";
  } finally {
    loading.value = false;
  }
}

function previewApplyTemplate(template: OwnerTemplateLibraryItem) {
  selectedTemplateKey.value = template.templateKey;
  applyNotice.value = `Đã chọn mẫu "${template.name}" ở chế độ ${applyModeLabel(selectedApplyMode.value)}. Sẵn sàng áp dụng khi khởi tạo phòng khám mới hoặc cập nhật tại Thiết kế Website.`;
}

onMounted(() => {
  void loadTemplates();
});
</script>

<template>
  <div class="templates-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng · Kho giao diện mẫu</p>
        <h2>Kho giao diện mẫu chuyên khoa y tế</h2>
        <p class="heading-copy">
          Quản lý 6 mẫu giao diện chuyên khoa chuẩn thiết kế y khoa và lựa chọn chế độ áp dụng an toàn cho từng phòng khám.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill :label="dataSourceLabel" :tone="dataSourceTone" />
        <AppButton
          :label="loading ? 'Đang tải...' : 'Làm mới'"
          variant="secondary"
          :disabled="loading"
          @click="loadTemplates"
        />
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="Dùng mẫu tạo phòng khám" />
        </RouterLink>
      </div>
    </section>

    <StatePanel
      v-if="loadError"
      title="Không thể kết nối API thư viện mẫu"
      :description="loadError"
      tone="warning"
    />

    <section class="kpi-grid" aria-label="Thống kê thư viện mẫu">
      <KPITile
        label="Tổng mẫu giao diện"
        :value="totalTemplatesCount || templates.length"
        meta="5 chuyên khoa + 1 tùy chỉnh"
        tone="info"
      />
      <KPITile
        label="Phòng khám đang dùng"
        :value="totalTenantsUsingTemplates"
        meta="Phủ toàn bộ phòng khám đang hoạt động"
        tone="success"
      />
      <KPITile
        label="Mẫu phổ biến nhất"
        :value="mostPopularTemplate ? mostPopularTemplate.name : '—'"
        :meta="mostPopularTemplate ? `${mostPopularTemplate.activeTenantCount} phòng khám sử dụng` : 'Chưa có dữ liệu'"
        tone="specialty"
      />
      <KPITile label="Chế độ áp dụng" :value="applyModeLabel(selectedApplyMode)" meta="Toàn phần · Giao diện · Nội dung" tone="warning" />
    </section>

    <AppCard>
      <div class="controls-row">
        <input
          v-model="searchQuery"
          type="search"
          class="search-input"
          placeholder="Tìm mẫu theo tên chuyên khoa hoặc mã mẫu..."
          aria-label="Tìm mẫu giao diện"
        />
        <div class="mode-pills" role="radiogroup" aria-label="Chế độ áp dụng mẫu">
          <button
            v-for="mode in applyModes"
            :key="mode.code"
            type="button"
            class="mode-pill"
            :class="{ active: selectedApplyMode === mode.code }"
            @click="selectedApplyMode = mode.code"
          >
            {{ mode.title }}
          </button>
        </div>
      </div>

      <p class="mode-helper">
        {{ applyModes.find((mode) => mode.code === selectedApplyMode)?.helper }}
      </p>

      <StatePanel
        v-if="applyNotice"
        class="notice-panel"
        title="Đã cập nhật cấu hình xem trước mẫu"
        :description="applyNotice"
        tone="success"
      />
    </AppCard>

    <EmptyState
      v-if="!loading && filteredTemplates.length === 0"
      :label="templates.length === 0 ? 'Chưa có mẫu giao diện nào từ hệ thống.' : 'Không tìm thấy mẫu giao diện phù hợp.'"
      :helper="templates.length === 0 ? 'API chưa trả về template nào trong thư viện hiện tại.' : 'Thử xóa từ khóa tìm kiếm để xem đủ danh sách mẫu giao diện chuyên khoa.'"
    >
      <template v-if="searchQuery.trim() !== ''" #action>
        <AppButton label="Xóa từ khóa tìm kiếm" variant="secondary" @click="searchQuery = ''" />
      </template>
    </EmptyState>

    <section v-else-if="filteredTemplates.length > 0" class="template-grid" aria-label="Danh sách 6 mẫu giao diện">
      <AppCard
        v-for="template in filteredTemplates"
        :key="template.templateKey"
        class="template-card"
        :class="{ 'template-card--selected': selectedTemplate?.templateKey === template.templateKey }"
        :padded="false"
      >
        <div class="template-preview" :style="{ background: template.surfaceTint }">
          <div class="preview-bar">
            <span class="dot" :style="{ background: template.primaryColor }"></span>
            <span class="dot" :style="{ background: template.accentColor }"></span>
            <span class="preview-code">{{ template.templateKey }}</span>
          </div>
          <div class="preview-hero">
            <div class="preview-hero-badge" :style="{ background: template.primaryColor }">
              {{ template.name }}
            </div>
            <div class="preview-lines">
              <span class="line line--lg" :style="{ background: template.primaryColor }"></span>
              <span class="line line--sm" :style="{ background: template.accentColor }"></span>
            </div>
          </div>
          <div class="swatch-strip">
            <span class="swatch">
              <i :style="{ background: template.primaryColor }"></i>
              {{ template.primaryColor }}
            </span>
            <span class="swatch">
              <i :style="{ background: template.accentColor }"></i>
              {{ template.accentColor }}
            </span>
          </div>
        </div>

        <div class="template-body">
          <div class="template-head">
            <div>
              <h3>{{ template.name }}</h3>
              <p class="specialty">{{ template.specialty }}</p>
            </div>
            <PlanBadge
              :label="`${template.activeTenantCount} phòng khám`"
              :tone="template.featured ? 'primary' : 'neutral'"
            />
          </div>

          <p class="tagline">{{ template.tagline }}</p>

          <div class="modules-block">
            <span class="block-label">Tính năng mặc định ({{ template.defaultModules.length }})</span>
            <div class="chips">
              <StatusPill
                v-for="moduleCode in template.defaultModules"
                :key="moduleCode"
                :label="formatModuleCode(moduleCode)"
                tone="info"
              />
            </div>
          </div>

          <div class="template-footer">
            <span class="version-label">Phiên bản {{ template.version }}</span>
            <AppButton
              :label="selectedTemplate?.templateKey === template.templateKey ? 'Đang chọn xem trước' : `Chọn (${applyModeLabel(selectedApplyMode)})`"
              :variant="selectedTemplate?.templateKey === template.templateKey ? 'primary' : 'secondary'"
              @click="previewApplyTemplate(template)"
            />
          </div>
        </div>
      </AppCard>
    </section>

    <AppCard v-if="selectedTemplate" class="detail-panel">
      <div class="detail-head">
        <div>
          <p class="eyebrow">Cấu trúc mẫu đang chọn</p>
          <h3>{{ selectedTemplate.name }} · Chế độ {{ applyModeLabel(selectedApplyMode) }}</h3>
        </div>
        <StatusPill :label="`${selectedTemplate.activeTenantCount} phòng khám đang chạy`" tone="success" />
      </div>

      <div class="sections-grid">
        <article v-for="(sectionName, index) in selectedTemplate.sections" :key="sectionName" class="section-tile">
          <span class="section-index">0{{ index + 1 }}</span>
          <strong>{{ sectionName }}</strong>
          <small>Tương thích chế độ {{ applyModeLabel(selectedApplyMode) }}</small>
        </article>
      </div>
    </AppCard>
  </div>
</template>

<style scoped>
.templates-page {
  display: grid;
  gap: var(--space-5);
  min-width: 0;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-status-specialty));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-status-specialty) 9%, transparent), transparent 44%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading h2,
.page-heading p,
.template-head h3,
.template-head p,
.tagline,
.mode-helper,
.detail-head h3,
.detail-head p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  line-height: 32px;
}

.heading-copy {
  margin-top: var(--space-2);
  max-width: 720px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.heading-actions {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.controls-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.search-input {
  flex: 1 1 280px;
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
}

.mode-pills {
  display: flex;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.mode-pill {
  min-height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  padding: 0 var(--space-3);
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.mode-pill.active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.mode-helper {
  margin-top: var(--space-3);
  color: var(--color-text-secondary);
  font-size: 12px;
}

.notice-panel {
  margin-top: var(--space-4);
}

.template-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.template-card {
  overflow: hidden;
  display: flex;
  flex-direction: column;
  transition:
    border-color var(--motion-duration-xs) var(--motion-ease-standard),
    box-shadow var(--motion-duration-xs) var(--motion-ease-standard);
}

.template-card--selected {
  border-color: var(--color-brand-primary);
  box-shadow: var(--shadow-elevation-2);
}

.template-preview {
  padding: var(--space-4);
  border-bottom: 1px solid var(--color-border-subtle);
  display: grid;
  gap: var(--space-3);
}

.preview-bar {
  display: flex;
  align-items: center;
  gap: 6px;
}

.dot {
  width: 10px;
  height: 10px;
  border-radius: 999px;
}

.preview-code {
  margin-left: auto;
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-secondary);
}

.preview-hero {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  padding: var(--space-3);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  border: 1px solid var(--color-border-subtle);
}

.preview-hero-badge {
  padding: 6px 10px;
  border-radius: 8px;
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 800;
  white-space: nowrap;
}

.preview-lines {
  display: grid;
  gap: 6px;
  flex: 1;
}

.line {
  height: 6px;
  border-radius: var(--radius-pill);
  opacity: 0.78;
}

.line--lg {
  width: 82%;
}

.line--sm {
  width: 54%;
}

.swatch-strip {
  display: flex;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.swatch {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 3px 8px;
  border-radius: var(--radius-pill);
  background: var(--color-surface-elevated);
  border: 1px solid var(--color-border-subtle);
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-secondary);
}

.swatch i {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  display: inline-block;
}

.template-body {
  padding: var(--space-4);
  display: flex;
  flex-direction: column;
  gap: var(--space-3);
  flex: 1;
}

.template-head {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-2);
}

.template-head h3 {
  font-size: 17px;
  color: var(--color-text-primary);
}

.specialty {
  margin-top: 2px;
  font-size: 12px;
  color: var(--color-text-secondary);
}

.tagline {
  font-size: 13px;
  line-height: 19px;
  color: var(--color-text-secondary);
}

.modules-block {
  display: grid;
  gap: var(--space-2);
}

.block-label {
  font-size: 11px;
  font-weight: 800;
  text-transform: uppercase;
  color: var(--color-text-muted);
}

.chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.template-footer {
  margin-top: auto;
  padding-top: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.version-label {
  font-size: 12px;
  font-weight: 700;
  color: var(--color-text-muted);
}

.detail-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
  margin-bottom: var(--space-4);
}

.detail-head h3 {
  margin-top: var(--space-1);
  font-size: 18px;
  color: var(--color-text-primary);
}

.sections-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.section-tile {
  display: grid;
  gap: 4px;
  padding: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-page);
}

.section-index {
  font-family: var(--font-family-mono);
  font-size: 11px;
  font-weight: 800;
  color: var(--color-brand-primary);
}

.section-tile strong {
  font-size: 13px;
  color: var(--color-text-primary);
}

.section-tile small {
  font-size: 11px;
  color: var(--color-text-secondary);
}

a {
  text-decoration: none;
}

@media (max-width: 1180px) {
  .kpi-grid,
  .sections-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .template-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 720px) {
  .kpi-grid,
  .template-grid,
  .sections-grid {
    grid-template-columns: 1fr;
  }
}
</style>
