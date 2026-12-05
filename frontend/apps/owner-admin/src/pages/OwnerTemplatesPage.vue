<script setup lang="ts">
// Trang Thư viện Mẫu giao diện (Global Template Library) cho phép quản trị 6 mẫu chuyên khoa và chế độ apply.
import type { TenantModuleCode } from "@clinic-saas/shared-types";
import { AppButton, AppCard, EmptyState, KPITile, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, ref } from "vue";
import { formatModuleCode } from "../services/labels";

type TemplateApplyMode = "Full" | "Style-only" | "Content-only";

type ClinicTemplateItem = {
  id: string;
  code: string;
  name: string;
  specialty: string;
  tagline: string;
  primaryColor: string;
  accentColor: string;
  surfaceTint: string;
  defaultModules: TenantModuleCode[];
  activeTenantCount: number;
  version: string;
  featured?: boolean;
  supportedModes: TemplateApplyMode[];
  sections: string[];
};

const templateLibrary: ClinicTemplateItem[] = [
  {
    id: "tpl-dental",
    code: "dental-smile-v3",
    name: "Nha khoa",
    specialty: "Răng Hàm Mặt & Thẩm mỹ",
    tagline: "Tối ưu cho bảng giá bọc sứ, niềng răng, thư viện trước-sau và đặt lịch nha sĩ nhanh.",
    primaryColor: "#1E5BD6",
    accentColor: "#14B8A6",
    surfaceTint: "#EFF6FF",
    defaultModules: ["website", "booking", "catalog", "payments", "notifications"],
    activeTenantCount: 68,
    version: "V3.2",
    featured: true,
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Hero đặt lịch nhanh", "Bảng giá dịch vụ nha khoa", "Đội ngũ bác sĩ", "Thư viện ca lâm sàng"]
  },
  {
    id: "tpl-ophthalmology",
    code: "optic-care-v3",
    name: "Nhãn khoa",
    specialty: "Khám mắt & Phẫu thuật khúc xạ",
    tagline: "Bố cục tương phản cao dễ đọc, nhấn mạnh quy trình đo khúc xạ, Lasik và lịch tái khám.",
    primaryColor: "#0284C7",
    accentColor: "#0EA5E9",
    surfaceTint: "#F0F9FF",
    defaultModules: ["website", "booking", "catalog", "reports", "notifications"],
    activeTenantCount: 41,
    version: "V3.2",
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Hero tầm soát thị lực", "Gói khám khúc xạ", "Thiết bị chẩn đoán", "Hỏi đáp phẫu thuật"]
  },
  {
    id: "tpl-pediatrics",
    code: "happy-kids-v3",
    name: "Nhi khoa",
    specialty: "Chăm sóc trẻ em & Tiêm chủng",
    tagline: "Tông màu thân thiện gia đình, nổi bật lịch tiêm vắc-xin, khám hô hấp và khung giờ bác sĩ nhi.",
    primaryColor: "#0D9488",
    accentColor: "#F59E0B",
    surfaceTint: "#F0FDFA",
    defaultModules: ["website", "booking", "catalog", "notifications"],
    activeTenantCount: 52,
    version: "V3.1",
    featured: true,
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Hero lịch tiêm chủng", "Gói khám định kỳ bé", "Bác sĩ nhi tận tâm", "Cẩm nang phụ huynh"]
  },
  {
    id: "tpl-general",
    code: "medicore-general-v3",
    name: "Đa khoa",
    specialty: "Phòng khám Đa khoa tiêu chuẩn",
    tagline: "Cấu trúc đa chuyên khoa linh hoạt, hỗ trợ tìm bác sĩ theo khoa, gói khám sức khỏe doanh nghiệp.",
    primaryColor: "#1D4ED8",
    accentColor: "#10B981",
    surfaceTint: "#F8FAFC",
    defaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
    activeTenantCount: 57,
    version: "V3.2",
    featured: true,
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Hero tìm chuyên khoa", "Danh mục 8 chuyên khoa", "Gói khám tổng quát", "Hướng dẫn bảo hiểm"]
  },
  {
    id: "tpl-dermatology",
    code: "derma-glow-v3",
    name: "Da liễu",
    specialty: "Da liễu điều trị & Thẩm mỹ nội khoa",
    tagline: "Thiết kế tinh giản hiện đại cho liệu trình trị mụn, laser, chăm sóc da chuẩn y khoa.",
    primaryColor: "#7C3AED",
    accentColor: "#EC4899",
    surfaceTint: "#F5F3FF",
    defaultModules: ["website", "booking", "catalog", "payments"],
    activeTenantCount: 23,
    version: "V3.1",
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Hero phác đồ da liễu", "Liệu trình chuyên sâu", "Công nghệ Laser", "Đánh giá khách hàng"]
  },
  {
    id: "tpl-custom",
    code: "custom-canvas-v3",
    name: "Tùy chỉnh",
    specialty: "Khung trắng mở rộng cho chuỗi phòng khám",
    tagline: "Cho phép đội ngũ thiết kế hoặc tenant Enterprise tự lắp ghép section theo token V3 riêng.",
    primaryColor: "#0F172A",
    accentColor: "#1E5BD6",
    surfaceTint: "#F1F5F9",
    defaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
    activeTenantCount: 7,
    version: "V3.2",
    supportedModes: ["Full", "Style-only", "Content-only"],
    sections: ["Canvas kéo-thả tự do", "Token thương hiệu riêng", "Header/Footer tùy biến", "CMS đa trang"]
  }
];

const applyModes: { code: TemplateApplyMode; title: string; helper: string }[] = [
  {
    code: "Full",
    title: "Full (Toàn phần)",
    helper: "Áp dụng toàn bộ bảng màu, bố cục section, module mặc định và nội dung khung chuyên khoa."
  },
  {
    code: "Style-only",
    title: "Style-only (Chỉ giao diện)",
    helper: "Chỉ cập nhật màu chủ đạo, typography và khoảng cách V3; giữ nguyên toàn bộ nội dung hiện tại."
  },
  {
    code: "Content-only",
    title: "Content-only (Chỉ khung nội dung)",
    helper: "Nạp cấu trúc trang và văn bản gợi ý theo chuyên khoa; giữ nguyên bộ nhận diện màu của phòng khám."
  }
];

const searchQuery = ref("");
const selectedApplyMode = ref<TemplateApplyMode>("Full");
const selectedTemplateId = ref<string>(templateLibrary[0].id);
const applyNotice = ref<string | null>(null);

const filteredTemplates = computed(() => {
  const keyword = searchQuery.value.trim().toLowerCase();
  if (!keyword) {
    return templateLibrary;
  }
  return templateLibrary.filter((tpl) =>
    [tpl.name, tpl.specialty, tpl.code, tpl.tagline].some((field) => field.toLowerCase().includes(keyword))
  );
});

const selectedTemplate = computed(
  () => templateLibrary.find((tpl) => tpl.id === selectedTemplateId.value) ?? templateLibrary[0]
);

const totalTenantsUsingTemplates = computed(() =>
  templateLibrary.reduce((total, tpl) => total + tpl.activeTenantCount, 0)
);

const mostPopularTemplate = computed(() =>
  [...templateLibrary].sort((a, b) => b.activeTenantCount - a.activeTenantCount)[0]
);

function previewApplyTemplate(template: ClinicTemplateItem) {
  selectedTemplateId.value = template.id;
  applyNotice.value = `Đã chọn mẫu "${template.name}" (${template.code}) ở chế độ ${selectedApplyMode.value}. Sẵn sàng áp dụng khi tạo phòng khám mới hoặc cập nhật tenant trong Website Builder.`;
}
</script>

<template>
  <div class="templates-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Owner Admin · Global Template Library</p>
        <h2>Thư viện Mẫu giao diện chuyên khoa</h2>
        <p class="heading-copy">
          Quản lý 6 mẫu giao diện chuẩn Design Tokens V3 cho hệ thống phòng khám đa chuyên khoa và kiểm soát chế độ áp dụng an toàn.
        </p>
      </div>
      <div class="heading-actions">
        <StatusPill label="Bản xem trước · dữ liệu mẫu, chưa nối API owner" tone="warning" />
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="Dùng mẫu tạo phòng khám" />
        </RouterLink>
      </div>
    </section>

    <section class="kpi-grid" aria-label="Thống kê thư viện mẫu">
      <KPITile label="Tổng mẫu V3" :value="templateLibrary.length" meta="5 chuyên khoa + 1 tùy chỉnh" tone="info" />
      <KPITile
        label="Tenant đang sử dụng"
        :value="totalTenantsUsingTemplates"
        meta="Phủ toàn bộ phòng khám đang hoạt động"
        tone="success"
      />
      <KPITile
        label="Mẫu phổ biến nhất"
        :value="mostPopularTemplate.name"
        :meta="`${mostPopularTemplate.activeTenantCount} phòng khám sử dụng`"
        tone="specialty"
      />
      <KPITile label="Chế độ áp dụng" :value="selectedApplyMode" meta="Full · Style-only · Content-only" tone="warning" />
    </section>

    <AppCard>
      <div class="controls-row">
        <input
          v-model="searchQuery"
          type="search"
          class="search-input"
          placeholder="Tìm mẫu theo tên chuyên khoa hoặc mã template..."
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
      v-if="filteredTemplates.length === 0"
      label="Không tìm thấy mẫu giao diện phù hợp."
      helper="Thử xóa từ khóa tìm kiếm để xem đủ 6 mẫu giao diện chuyên khoa."
    >
      <template #action>
        <AppButton label="Hiển thị cả 6 mẫu" variant="secondary" @click="searchQuery = ''" />
      </template>
    </EmptyState>

    <section v-else class="template-grid" aria-label="Danh sách 6 mẫu giao diện">
      <AppCard
        v-for="template in filteredTemplates"
        :key="template.id"
        class="template-card"
        :class="{ 'template-card--selected': selectedTemplate.id === template.id }"
        :padded="false"
      >
        <div class="template-preview" :style="{ background: template.surfaceTint }">
          <div class="preview-bar">
            <span class="dot" :style="{ background: template.primaryColor }"></span>
            <span class="dot" :style="{ background: template.accentColor }"></span>
            <span class="preview-code">{{ template.code }}</span>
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
              :label="`${template.activeTenantCount} tenants`"
              :tone="template.featured ? 'primary' : 'neutral'"
            />
          </div>

          <p class="tagline">{{ template.tagline }}</p>

          <div class="modules-block">
            <span class="block-label">Modules mặc định ({{ template.defaultModules.length }})</span>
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
              :label="selectedTemplate.id === template.id ? 'Đang chọn xem trước' : `Chọn (${selectedApplyMode})`"
              :variant="selectedTemplate.id === template.id ? 'primary' : 'secondary'"
              @click="previewApplyTemplate(template)"
            />
          </div>
        </div>
      </AppCard>
    </section>

    <AppCard class="detail-panel">
      <div class="detail-head">
        <div>
          <p class="eyebrow">Cấu trúc mẫu đang chọn</p>
          <h3>{{ selectedTemplate.name }} · Chế độ {{ selectedApplyMode }}</h3>
        </div>
        <StatusPill :label="`${selectedTemplate.activeTenantCount} phòng khám đang chạy`" tone="success" />
      </div>

      <div class="sections-grid">
        <article v-for="(sectionName, index) in selectedTemplate.sections" :key="sectionName" class="section-tile">
          <span class="section-index">0{{ index + 1 }}</span>
          <strong>{{ sectionName }}</strong>
          <small>Tương thích chế độ {{ selectedApplyMode }}</small>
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
