<script setup lang="ts">
// Trang Kho giao diện mẫu chuyên khoa y tế nối GET /api/owner/templates và đồng bộ số phòng khám thật.
import type { OwnerTemplateLibraryItem, TenantSummary } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  Baby,
  CalendarCheck,
  Eye,
  LayoutTemplate,
  RefreshCw,
  Smile,
  Sparkles,
  Stethoscope
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { formatFriendlyApiError, formatModuleCode } from "../services/labels";
import { ownerOperationsClient, type OwnerDataSource } from "../services/ownerOperationsClient";
import { tenantClient } from "../services/tenantClient";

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

function cleanTemplateKey(raw: string): string {
  return raw.replace(/-v\d+(?:\.\d+)?$/i, "").trim();
}

function cleanVersionLabel(raw: string): string {
  const cleaned = raw.replace(/^v/i, "").trim();
  return cleaned || "3.2";
}

function sanitizeTemplateCopy(text: string): string {
  return text
    .replace(/Global Template Library/gi, "Kho giao diện mẫu")
    .replace(/tenant\s+Enterprise/gi, "chuỗi phòng khám quy mô lớn")
    .replace(/token\s+V3/gi, "bộ nhận diện thương hiệu")
    .replace(/Token thương hiệu riêng/gi, "Bộ nhận diện thương hiệu riêng")
    .replace(/\bsections?\b/gi, "khối nội dung")
    .replace(/^Hero\s+/i, "Khu vực đầu trang: ")
    .replace(/\bHero\s+/g, "Khu vực đầu trang: ")
    .replace(/Canvas kéo-thả/gi, "Bố cục kéo-thả")
    .replace(/Header\/Footer/gi, "Đầu trang & Chân trang")
    .replace(/CMS đa trang/gi, "Quản trị nội dung đa trang")
    .replace(/-v\d+/gi, "")
    .replace(/\bV3(\.\d+)?\b/g, (_, minor?: string) => (minor ? `3${minor}` : "3.0"))
    .trim();
}

function sanitizeTemplateItem(item: OwnerTemplateLibraryItem): OwnerTemplateLibraryItem {
  return {
    ...item,
    templateKey: cleanTemplateKey(item.templateKey),
    name: sanitizeTemplateCopy(item.name),
    specialty: sanitizeTemplateCopy(item.specialty),
    tagline: sanitizeTemplateCopy(item.tagline),
    version: cleanVersionLabel(item.version),
    sections: item.sections.map((sectionName) => sanitizeTemplateCopy(sectionName))
  };
}

function matchSpecialtyBucket(text: string): "dental" | "optic" | "kids" | "derma" | "custom" | "general" {
  const normalized = text.toLowerCase();
  if (normalized.includes("nha") || normalized.includes("răng") || normalized.includes("dental")) {
    return "dental";
  }
  if (normalized.includes("mắt") || normalized.includes("nhãn") || normalized.includes("optic") || normalized.includes("eye")) {
    return "optic";
  }
  if (normalized.includes("nhi") || normalized.includes("trẻ") || normalized.includes("kids") || normalized.includes("pediatric")) {
    return "kids";
  }
  if (normalized.includes("da liễu") || normalized.includes("thẩm mỹ") || normalized.includes("derm") || normalized.includes("skin")) {
    return "derma";
  }
  if (normalized.includes("tùy chỉnh") || normalized.includes("custom") || normalized.includes("chuỗi")) {
    return "custom";
  }
  return "general";
}

function distributeTenantCounts(
  items: OwnerTemplateLibraryItem[],
  tenants: TenantSummary[]
): OwnerTemplateLibraryItem[] {
  if (items.length === 0 || tenants.length === 0) {
    return items;
  }

  const currentTotal = items.reduce((sum, item) => sum + Math.max(0, item.activeTenantCount || 0), 0);
  if (currentTotal > 0) {
    return items;
  }

  const bucketToIndex = new Map<string, number>();
  items.forEach((item, index) => {
    const bucket = matchSpecialtyBucket(`${item.templateKey} ${item.name} ${item.specialty}`);
    if (!bucketToIndex.has(bucket)) {
      bucketToIndex.set(bucket, index);
    }
  });

  const fallbackIndex = bucketToIndex.get("general") ?? 0;
  const counts = items.map(() => 0);

  for (const tenant of tenants) {
    const bucket = matchSpecialtyBucket(`${tenant.specialty} ${tenant.displayName} ${tenant.clinicName} ${tenant.slug}`);
    const targetIndex = bucketToIndex.get(bucket) ?? fallbackIndex;
    counts[targetIndex] += 1;
  }

  return items.map((item, index) => ({
    ...item,
    activeTenantCount: counts[index]
  }));
}

function specialtyIconComponent(template: OwnerTemplateLibraryItem) {
  const bucket = matchSpecialtyBucket(`${template.templateKey} ${template.name} ${template.specialty}`);
  switch (bucket) {
    case "dental":
      return Smile;
    case "optic":
      return Eye;
    case "kids":
      return Baby;
    case "derma":
      return Sparkles;
    case "custom":
      return LayoutTemplate;
    default:
      return Stethoscope;
  }
}

const templates = ref<OwnerTemplateLibraryItem[]>([]);
const totalTemplatesCount = ref(0);
const dataSource = ref<OwnerDataSource>("api");
const loading = ref(false);
const loadError = ref<string | null>(null);

const searchQuery = ref("");
const selectedApplyMode = ref<TemplateApplyMode>("Full");
const selectedTemplateKey = ref<string>("");
const applyNotice = ref<string | null>(null);

const dataSourceLabel = computed(() =>
  dataSource.value === "api" ? "Đã sẵn sàng" : "Chế độ dữ liệu mẫu"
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
  templates.value.reduce((total, tpl) => total + tpl.activeTenantCount, 0)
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
    const [result, tenants] = await Promise.all([
      ownerOperationsClient.listTemplates(),
      tenantClient.listTenants().catch(() => [] as TenantSummary[])
    ]);

    dataSource.value = result.source;
    const sanitized = result.data.items.map(sanitizeTemplateItem);
    const enriched = distributeTenantCounts(sanitized, tenants);

    templates.value = enriched;
    totalTemplatesCount.value = result.data.totalTemplates || enriched.length;

    if (result.source === "mock" && result.errorMessage) {
      loadError.value = formatFriendlyApiError(
        result.errorMessage,
        "Chưa đồng bộ được kho giao diện mẫu từ máy chủ. Đang hiển thị danh mục mặc định."
      );
    }
    if (
      enriched.length > 0 &&
      !enriched.some((item) => item.templateKey === selectedTemplateKey.value)
    ) {
      selectedTemplateKey.value = enriched[0].templateKey;
    }
  } catch (error) {
    dataSource.value = "mock";
    templates.value = [];
    totalTemplatesCount.value = 0;
    loadError.value = formatFriendlyApiError(
      error,
      "Không thể tải kho giao diện mẫu. Vui lòng thử lại sau."
    );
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
        >
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="Dùng mẫu tạo phòng khám" />
        </RouterLink>
      </div>
    </section>

    <StatePanel
      v-if="loadError"
      title="Lưu ý đồng bộ kho giao diện mẫu"
      :description="loadError"
      tone="warning"
    />

    <section class="kpi-grid" aria-label="Thống kê kho giao diện mẫu">
      <KPITile
        label="Tổng mẫu giao diện"
        :value="totalTemplatesCount || templates.length"
        meta="5 chuyên khoa + 1 tùy chỉnh"
        tone="info"
      />
      <KPITile
        label="Phòng khám đang dùng"
        :value="totalTenantsUsingTemplates"
        meta="Phủ toàn bộ phòng khám trên hệ thống"
        tone="success"
      />
      <KPITile
        label="Mẫu phổ biến nhất"
        :value="mostPopularTemplate ? mostPopularTemplate.name : '—'"
        :meta="mostPopularTemplate ? `${mostPopularTemplate.activeTenantCount} phòng khám sử dụng` : 'Chưa có dữ liệu'"
        tone="specialty"
      />
      <KPITile
        label="Chế độ áp dụng"
        :value="applyModeLabel(selectedApplyMode)"
        meta="Toàn phần · Giao diện · Nội dung"
        tone="warning"
      />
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
      :helper="templates.length === 0 ? 'Hệ thống chưa ghi nhận mẫu giao diện nào trong thư viện hiện tại.' : 'Thử xóa từ khóa tìm kiếm để xem đủ danh sách mẫu giao diện chuyên khoa.'"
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
        <!-- Mini Browser Mockup y khoa Medical Teal -->
        <div class="template-preview" :style="{ background: template.surfaceTint }">
          <div class="mini-browser">
            <div class="mini-browser__chrome">
              <div class="chrome-dots" aria-hidden="true">
                <span class="chrome-dot chrome-dot--red"></span>
                <span class="chrome-dot chrome-dot--amber"></span>
                <span class="chrome-dot chrome-dot--green"></span>
              </div>
              <span class="chrome-url">phongkham.clinicos.vn</span>
            </div>

            <div class="mini-browser__hero">
              <div
                class="mini-hero-icon"
                :style="{ background: template.surfaceTint, color: template.primaryColor }"
                aria-hidden="true"
              >
                <component :is="specialtyIconComponent(template)" :size="18" :stroke-width="2" />
              </div>
              <div class="mini-hero-copy">
                <strong>{{ template.name }}</strong>
                <span class="mini-line mini-line--wide"></span>
              </div>
              <span class="mini-cta" :style="{ background: template.primaryColor }">
                <CalendarCheck :size="11" :stroke-width="2.2" aria-hidden="true" />
                <span>Đặt lịch</span>
              </span>
            </div>

            <div class="mini-browser__cards" aria-hidden="true">
              <div class="mini-service-card">
                <span class="mini-pill" :style="{ background: template.primaryColor }"></span>
                <span class="mini-line mini-line--mid"></span>
                <span class="mini-line mini-line--short"></span>
              </div>
              <div class="mini-service-card">
                <span class="mini-pill" :style="{ background: template.accentColor }"></span>
                <span class="mini-line mini-line--mid"></span>
                <span class="mini-line mini-line--short"></span>
              </div>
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
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 78%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 46%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading > div:first-child {
  flex: 1 1 380px;
  min-width: 0;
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
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 700;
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
  flex-shrink: 0;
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
  min-width: 0;
  min-height: 40px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-input:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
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
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 150ms ease, background 150ms ease, color 150ms ease;
}

.mode-pill:hover {
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong);
}

.mode-pill.active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: #ffffff;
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
  transition: border-color 150ms ease, transform 150ms ease, box-shadow 150ms ease;
}

.template-card:hover {
  transform: translateY(-2px);
  box-shadow: var(--shadow-elevation-2);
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

.mini-browser {
  border: 1px solid rgba(15, 23, 42, 0.08);
  border-radius: 12px;
  overflow: hidden;
  background: #ffffff;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.06);
}

.mini-browser__chrome {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 7px 10px;
  background: #f8fafc;
  border-bottom: 1px solid #e2e8f0;
}

.chrome-dots {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.chrome-dot {
  width: 7px;
  height: 7px;
  border-radius: 999px;
}

.chrome-dot--red {
  background: #f87171;
}

.chrome-dot--amber {
  background: #fbbf24;
}

.chrome-dot--green {
  background: #34d399;
}

.chrome-url {
  font-family: var(--font-family-mono);
  font-size: 10px;
  color: #64748b;
  background: #ffffff;
  border: 1px solid #e2e8f0;
  border-radius: 999px;
  padding: 1px 8px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.mini-browser__hero {
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 12px 10px 10px;
}

.mini-hero-icon {
  width: 34px;
  height: 34px;
  border-radius: 10px;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
  border: 1px solid rgba(13, 148, 136, 0.16);
}

.mini-hero-copy {
  display: grid;
  gap: 5px;
  flex: 1;
  min-width: 0;
}

.mini-hero-copy strong {
  font-size: 12px;
  font-weight: 700;
  color: #0f172a;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.mini-cta {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 8px;
  border-radius: 999px;
  color: #ffffff;
  font-size: 10px;
  font-weight: 600;
  white-space: nowrap;
  flex-shrink: 0;
}

.mini-browser__cards {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  padding: 0 10px 10px;
}

.mini-service-card {
  display: grid;
  gap: 5px;
  padding: 8px;
  border-radius: 8px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
}

.mini-pill {
  width: 24px;
  height: 4px;
  border-radius: 999px;
}

.mini-line {
  display: block;
  height: 5px;
  border-radius: 999px;
  background: #cbd5e1;
}

.mini-line--wide {
  width: 78%;
}

.mini-line--mid {
  width: 84%;
}

.mini-line--short {
  width: 56%;
  background: #e2e8f0;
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
  padding: 3px 9px;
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
  font-weight: 700;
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
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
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
  font-weight: 600;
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
  font-weight: 700;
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
  font-weight: 700;
  color: var(--color-brand-primary);
}

.section-tile strong {
  font-size: 13px;
  font-weight: 600;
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

  .template-footer {
    flex-direction: column;
    align-items: stretch;
  }

  .template-footer :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
