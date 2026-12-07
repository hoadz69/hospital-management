<script setup lang="ts">
// Trang Toàn cảnh dự án nhúng báo cáo trực quan kiêm Trung tâm Điều khiển hệ thống ngay trong Quản trị Nền tảng.
import { AppButton, AppCard, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  Activity,
  ArrowRight,
  Building2,
  CreditCard,
  ExternalLink,
  Globe,
  Layers,
  LayoutDashboard,
  Palette,
  Plus,
  RefreshCw,
  Settings,
  ShieldCheck
} from "lucide-vue-next";
import { type Component, computed, ref } from "vue";

type PanoramaQuickLink = {
  title: string;
  description: string;
  to: string;
  badge: string;
  icon: Component;
  tone: "info" | "success" | "warning" | "neutral";
};

const overviewUrl = `${import.meta.env.BASE_URL}hospital_management_overview.html`;
const viewMode = ref<"embedded" | "expanded">("embedded");
const iframeLoaded = ref(false);
const iframeKey = ref(0);

const platformKpis = [
  {
    label: "Toàn bộ nền tảng",
    value: "3 phân hệ · 58 trang",
    meta: "Đồng bộ trải nghiệm y tế đa phòng khám",
    tone: "primary" as const,
    sparkline: [17, 24, 35, 48, 54, 58]
  },
  {
    label: "Cổng Bệnh nhân",
    value: "23 trang (:5173)",
    meta: "Đặt lịch nhanh, sổ khám bệnh & tra cứu",
    tone: "success" as const,
    sparkline: [8, 12, 16, 19, 21, 23]
  },
  {
    label: "Quản trị Phòng khám",
    value: "21 trang (:5174)",
    meta: "Lịch hẹn, hồ sơ bệnh án EMR & Thiết kế Website",
    tone: "specialty" as const,
    sparkline: [7, 11, 14, 17, 19, 21]
  },
  {
    label: "Quản trị Nền tảng",
    value: "14 trang (:5175)",
    meta: "Điều phối đa phòng khám, gói cước & tên miền",
    tone: "info" as const,
    sparkline: [5, 8, 10, 12, 13, 14]
  }
];

const quickLinks: PanoramaQuickLink[] = [
  {
    title: "Tổng quan vận hành",
    description: "Theo dõi chỉ số đa phòng khám, tăng trưởng doanh thu định kỳ và cảnh báo ưu tiên.",
    to: "/dashboard",
    badge: "Điều hành",
    icon: LayoutDashboard,
    tone: "info"
  },
  {
    title: "Quản lý phòng khám",
    description: "Danh sách toàn bộ cơ sở y tế, trạng thái hoạt động và hồ sơ chi tiết từng phòng khám.",
    to: "/clinics",
    badge: "Phòng khám",
    icon: Building2,
    tone: "success"
  },
  {
    title: "Gói dịch vụ & tính năng",
    description: "Quản trị danh mục gói cước, bảng phân quyền tính năng và chuyển đổi gói hàng loạt.",
    to: "/plans",
    badge: "Gói dịch vụ",
    icon: Layers,
    tone: "info"
  },
  {
    title: "Tên miền & chứng chỉ SSL",
    description: "Theo dõi bản ghi CNAME/TXT, hàng đợi xác minh DNS và tiến trình cấp chứng chỉ SSL.",
    to: "/domains",
    badge: "Tên miền",
    icon: Globe,
    tone: "warning"
  },
  {
    title: "Kho giao diện mẫu",
    description: "Thư viện 6 mẫu giao diện chuyên khoa y tế với các chế độ áp dụng linh hoạt.",
    to: "/templates",
    badge: "6 Mẫu",
    icon: Palette,
    tone: "neutral"
  },
  {
    title: "Thanh toán & doanh thu",
    description: "Tổng hợp doanh thu định kỳ theo gói dịch vụ và theo dõi hóa đơn từng phòng khám.",
    to: "/billing",
    badge: "Doanh thu",
    icon: CreditCard,
    tone: "success"
  },
  {
    title: "Giám sát hệ thống",
    description: "Theo dõi sức khỏe nền tảng, tình trạng vận hành theo thời gian thực và độ ổn định SLA.",
    to: "/monitoring",
    badge: "Giám sát",
    icon: Activity,
    tone: "info"
  },
  {
    title: "Nhật ký bảo mật",
    description: "Kiểm toán thao tác quản trị đa phòng khám, truy cập dữ liệu nhạy cảm và lịch sử thay đổi.",
    to: "/audit-logs",
    badge: "Bảo mật",
    icon: ShieldCheck,
    tone: "warning"
  },
  {
    title: "Cài đặt nền tảng",
    description: "Cấu hình tên miền phụ mặc định, chính sách lưu trữ nhật ký và kết nối thanh toán, thông báo.",
    to: "/settings",
    badge: "Hệ thống",
    icon: Settings,
    tone: "neutral"
  }
];

const isExpanded = computed(() => viewMode.value === "expanded");

function toggleViewMode(mode: "embedded" | "expanded") {
  viewMode.value = mode;
}

function reloadIframe() {
  iframeLoaded.value = false;
  iframeKey.value += 1;
}

function handleIframeLoad() {
  iframeLoaded.value = true;
}
</script>

<template>
  <div class="panorama-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Toàn cảnh nền tảng y tế</p>
        <h2>Toàn cảnh sản phẩm &amp; Trung tâm Điều khiển</h2>
        <p class="heading-copy">
          Báo cáo trực quan 3 phân hệ sản phẩm (Bệnh nhân, Phòng khám, Nền tảng), Trung tâm Điều khiển hệ thống và lối tắt điều hướng nhanh.
        </p>
      </div>
      <div class="heading-actions">
        <div class="mode-switch" role="group" aria-label="Chế độ xem báo cáo">
          <button
            type="button"
            class="mode-btn"
            :class="{ active: !isExpanded }"
            @click="toggleViewMode('embedded')"
          >
            Xem vừa khung
          </button>
          <button
            type="button"
            class="mode-btn"
            :class="{ active: isExpanded }"
            @click="toggleViewMode('expanded')"
          >
            Mở rộng khung
          </button>
        </div>
        <AppButton label="Tải lại báo cáo" variant="secondary" @click="reloadIframe">
          <template #icon>
            <RefreshCw :size="15" :stroke-width="2" />
          </template>
        </AppButton>
        <a :href="overviewUrl" target="_blank" rel="noopener noreferrer">
          <AppButton label="Mở tab toàn màn hình">
            <template #icon>
              <ExternalLink :size="15" :stroke-width="2" />
            </template>
          </AppButton>
        </a>
      </div>
    </section>

    <section class="kpi-grid" aria-label="Chỉ số tổng quan nền tảng">
      <KPITile
        v-for="kpi in platformKpis"
        :key="kpi.label"
        :label="kpi.label"
        :value="kpi.value"
        :meta="kpi.meta"
        :tone="kpi.tone"
        :sparkline="kpi.sparkline"
      />
    </section>

    <AppCard class="preview-card" :padded="false">
      <header class="preview-header">
        <div>
          <h3>Báo cáo toàn cảnh &amp; điều khiển trực tiếp</h3>
          <p>
            Hiển thị trực quan toàn bộ hệ sinh thái ClinicOS, tự động co giãn theo kích thước màn hình.
          </p>
        </div>
        <div class="preview-badges">
          <StatusPill :label="iframeLoaded ? 'Đã nạp báo cáo' : 'Đang nạp báo cáo'" :tone="iframeLoaded ? 'success' : 'info'" />
          <a class="inline-open-link" :href="overviewUrl" target="_blank" rel="noopener noreferrer">
            <span>Mở toàn màn hình</span>
            <ExternalLink :size="13" :stroke-width="2.1" aria-hidden="true" />
          </a>
        </div>
      </header>

      <div v-if="!iframeLoaded" class="loading-banner">
        <StatePanel
          title="Đang nạp báo cáo toàn cảnh hệ thống"
          description="Bạn có thể bấm Tải lại báo cáo hoặc mở trực tiếp ở tab toàn màn hình nếu cần không gian rộng hơn."
          tone="loading"
          busy
        />
      </div>

      <div class="iframe-shell" :class="{ 'iframe-shell--expanded': isExpanded }">
        <iframe
          :key="iframeKey"
          :src="overviewUrl"
          title="Báo cáo toàn cảnh Clinic SaaS"
          class="overview-iframe"
          @load="handleIframeLoad"
        />
      </div>
    </AppCard>

    <section class="quick-links-section" aria-label="Điều hướng nhanh các phân hệ quản trị nền tảng">
      <div class="section-header">
        <div>
          <h3>Điều hướng nhanh các chức năng Quản trị Nền tảng</h3>
          <p>Truy cập trực tiếp toàn bộ 9 phân hệ vận hành và trình khởi tạo phòng khám mới.</p>
        </div>
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="Tạo phòng khám mới" variant="secondary">
            <template #icon>
              <Plus :size="16" :stroke-width="2.1" />
            </template>
          </AppButton>
        </RouterLink>
      </div>

      <div class="quick-links-grid">
        <RouterLink v-for="link in quickLinks" :key="link.to" :to="link.to" class="quick-link-card">
          <div class="quick-link-top">
            <span class="quick-link-icon" aria-hidden="true">
              <component :is="link.icon" :size="18" :stroke-width="1.9" />
            </span>
            <StatusPill :label="link.badge" :tone="link.tone" />
          </div>
          <strong>{{ link.title }}</strong>
          <p>{{ link.description }}</p>
          <span class="quick-link-cta">
            <span>Mở phân hệ</span>
            <ArrowRight :size="14" :stroke-width="2.1" aria-hidden="true" />
          </span>
        </RouterLink>
      </div>
    </section>
  </div>
</template>

<style scoped>
.panorama-page {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: var(--space-5);
  min-width: 0;
  max-width: 100%;
}

.page-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 75%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.1), rgba(240, 253, 250, 0.5) 48%, transparent),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2,
.preview-header h3,
.preview-header p,
.section-header h3,
.section-header p,
.quick-link-card p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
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
  gap: var(--space-2);
  flex-wrap: wrap;
}

.mode-switch {
  display: inline-flex;
  padding: 3px;
  border-radius: var(--radius-input);
  background: var(--color-surface-muted);
  border: 1px solid var(--color-border-subtle);
}

.mode-btn {
  min-height: 36px;
  border: 0;
  border-radius: 8px;
  padding: 0 var(--space-3);
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: background 150ms ease, color 150ms ease;
}

.mode-btn.active {
  background: var(--color-brand-primary);
  color: #ffffff;
  box-shadow: var(--shadow-elevation-1);
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.kpi-grid :deep(.kpi-tile__value) {
  font-size: clamp(19px, 1.45vw, 22px);
  line-height: 28px;
  white-space: nowrap;
}

.preview-card {
  overflow: hidden;
  min-width: 0;
  max-width: 100%;
}

.preview-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
  padding: var(--space-4) var(--space-5);
  border-bottom: 1px solid var(--color-border-subtle);
  background: var(--color-surface-page);
}

.preview-header h3 {
  font-size: 16px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.preview-header p {
  margin-top: var(--space-1);
  font-size: 12px;
  color: var(--color-text-secondary);
}

.preview-badges {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.inline-open-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-decoration: none;
}

.inline-open-link:hover {
  text-decoration: underline;
}

.loading-banner {
  padding: var(--space-4) var(--space-5) 0;
}

.iframe-shell {
  width: 100%;
  background: var(--color-surface-page);
  padding: var(--space-3);
}

.overview-iframe {
  display: block;
  width: 100%;
  height: 760px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
}

.iframe-shell--expanded .overview-iframe {
  height: 1120px;
}

.quick-links-section {
  display: grid;
  gap: var(--space-4);
}

.section-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
  flex-wrap: wrap;
}

.section-header h3 {
  font-size: 18px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.section-header p {
  margin-top: var(--space-1);
  font-size: 13px;
  color: var(--color-text-secondary);
}

.quick-links-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
}

.quick-link-card {
  display: grid;
  gap: var(--space-2);
  padding: var(--space-4);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
  color: var(--color-text-primary);
  text-decoration: none;
  transition:
    transform var(--motion-duration-xs) var(--motion-ease-standard),
    border-color var(--motion-duration-xs) var(--motion-ease-standard),
    box-shadow var(--motion-duration-xs) var(--motion-ease-standard);
}

.quick-link-card:hover {
  transform: translateY(-2px);
  border-color: var(--color-brand-primary);
  box-shadow: var(--shadow-elevation-2);
}

.quick-link-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.quick-link-icon {
  width: 38px;
  height: 38px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.quick-link-card strong {
  font-size: 15px;
  font-weight: 700;
  color: var(--color-text-primary);
}

.quick-link-card p {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.quick-link-cta {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  margin-top: var(--space-1);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
}

a {
  text-decoration: none;
}

@media (max-width: 1180px) {
  .kpi-grid,
  .quick-links-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 720px) {
  .kpi-grid,
  .quick-links-grid {
    grid-template-columns: 1fr;
  }

  .overview-iframe {
    height: 540px;
  }

  .iframe-shell--expanded .overview-iframe {
    height: 760px;
  }
}
</style>
