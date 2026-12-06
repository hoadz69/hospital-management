<script setup lang="ts">
// Trang Toàn cảnh dự án (Platform Panorama) nhúng Dashboard Preview HTML trực quan vào Owner Admin.
import { AppButton, AppCard, KPITile, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, ref } from "vue";

type PanoramaQuickLink = {
  title: string;
  description: string;
  to: string;
  badge: string;
  icon: string;
  tone: "info" | "success" | "warning" | "neutral";
};

const overviewUrl = "/hospital_management_overview.html";
const viewMode = ref<"embedded" | "expanded">("embedded");
const iframeLoaded = ref(false);
const iframeKey = ref(0);

const platformKpis = [
  {
    label: "Frontend Apps",
    value: "3 Apps · 58 Trang",
    meta: "Public Web (23) · Clinic Admin (21) · Owner Admin (14)",
    tone: "info" as const,
    sparkline: [17, 21, 35, 52, 56, 58]
  },
  {
    label: "Microservices",
    value: "13 Services · 1,007/1,007 PASS",
    meta: "API Gateway + Realtime Redis + 11 Domain Services (.NET 9)",
    tone: "success" as const,
    sparkline: [655, 780, 845, 910, 991, 1007]
  },
  {
    label: "Thiết kế Figma",
    value: "95 Frames Figma V3",
    meta: "61/61 tracked slices (100%) · Blog Hi-Fi V3 đồng bộ",
    tone: "specialty" as const,
    sparkline: [24, 42, 58, 74, 88, 95]
  },
  {
    label: "Cơ sở dữ liệu",
    value: "42 SQL + 5 Mongo + Redis",
    meta: "9 PostgreSQL schemas (27+ tenants) + CMS + Backplane",
    tone: "warning" as const,
    sparkline: [18, 26, 33, 37, 40, 42]
  }
];

const quickLinks: PanoramaQuickLink[] = [
  {
    title: "Tổng quan vận hành",
    description: "Theo dõi KPI cross-tenant, tăng trưởng MRR và cảnh báo ưu tiên.",
    to: "/dashboard",
    badge: "Cockpit",
    icon: "▥",
    tone: "info"
  },
  {
    title: "Quản lý phòng khám",
    description: "Danh sách phòng khám, vòng đời tenant và hồ sơ chi tiết từng cơ sở.",
    to: "/clinics",
    badge: "Tenants",
    icon: "▣",
    tone: "success"
  },
  {
    title: "Gói & module",
    description: "Quản trị plan catalog, ma trận quyền module và đổi gói hàng loạt.",
    to: "/plans",
    badge: "Catalog",
    icon: "▦",
    tone: "info"
  },
  {
    title: "Tên miền & SSL",
    description: "Hàng đợi DNS retry, bản ghi CNAME/TXT và tiến trình cấp chứng chỉ SSL.",
    to: "/domains",
    badge: "125:2 · 125:122",
    icon: "◎",
    tone: "warning"
  },
  {
    title: "Mẫu giao diện",
    description: "Thư viện 6 mẫu giao diện chuyên khoa với chế độ áp dụng Full/Style/Content.",
    to: "/templates",
    badge: "6 Mẫu",
    icon: "◫",
    tone: "neutral"
  },
  {
    title: "Thanh toán nền tảng",
    description: "Tổng hợp MRR theo gói, trạng thái hóa đơn và điều hướng billing từng tenant.",
    to: "/billing",
    badge: "126:612",
    icon: "▤",
    tone: "success"
  },
  {
    title: "Báo cáo & Giám sát",
    description: "Theo dõi sức khỏe 13 Microservices .NET 9, hạ tầng DB và SLA 99.95%.",
    to: "/monitoring",
    badge: "126:458",
    icon: "▧",
    tone: "info"
  },
  {
    title: "Nhật ký bảo mật",
    description: "Kiểm toán hành động cross-tenant, truy cập PII và kiểm tra payload JSON.",
    to: "/audit-logs",
    badge: "126:300",
    icon: "☷",
    tone: "warning"
  },
  {
    title: "Cài đặt nền tảng",
    description: "Subdomain mặc định, chính sách audit 90 ngày/6 năm và chế độ provider-free.",
    to: "/settings",
    badge: "126:710",
    icon: "⚙",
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
        <p class="eyebrow">Clinic SaaS · Platform Panorama</p>
        <h2>Toàn cảnh kiến trúc & tiến độ nền tảng</h2>
        <p class="heading-copy">
          Báo cáo trực quan kiêm Trung tâm Điều khiển (:5199) và Live Showcase 4 Tab tích hợp ngay trong Owner Admin, kết nối giữa tổng quan Waves 1–5 và các phân hệ điều hành thực tế.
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
            Xem nhúng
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
        <AppButton label="Tải lại khung" variant="secondary" @click="reloadIframe" />
        <a :href="overviewUrl" target="_blank" rel="noopener noreferrer">
          <AppButton label="Mở tab toàn màn hình ↗" />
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
          <h3>Dashboard Preview trực quan</h3>
          <p>
            Nguồn nhúng: <code>{{ overviewUrl }}</code> · Tự động co giãn theo màn hình Owner Admin.
          </p>
        </div>
        <div class="preview-badges">
          <StatusPill :label="iframeLoaded ? 'Đã nạp báo cáo' : 'Đang nạp iframe'" :tone="iframeLoaded ? 'success' : 'info'" />
          <a class="inline-open-link" :href="overviewUrl" target="_blank" rel="noopener noreferrer">
            Mở toàn màn hình ↗
          </a>
        </div>
      </header>

      <div v-if="!iframeLoaded" class="loading-banner">
        <StatePanel
          title="Đang nạp báo cáo toàn cảnh Clinic SaaS"
          description="Nếu tệp báo cáo tĩnh đang được Team Lead đồng bộ, bạn có thể bấm Tải lại khung hoặc mở trực tiếp bằng tab toàn màn hình."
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

    <section class="quick-links-section" aria-label="Điều hướng nhanh module Owner Admin">
      <div class="section-header">
        <div>
          <h3>Điều hướng nhanh các module Owner Admin</h3>
          <p>Truy cập trực tiếp toàn bộ 9 phân hệ quản trị nền tảng và wizard khởi tạo phòng khám.</p>
        </div>
        <RouterLink to="/owner/tenants/onboard">
          <AppButton label="+ Tạo phòng khám mới" variant="secondary" />
        </RouterLink>
      </div>

      <div class="quick-links-grid">
        <RouterLink v-for="link in quickLinks" :key="link.to" :to="link.to" class="quick-link-card">
          <div class="quick-link-top">
            <span class="quick-link-icon" aria-hidden="true">{{ link.icon }}</span>
            <StatusPill :label="link.badge" :tone="link.tone" />
          </div>
          <strong>{{ link.title }}</strong>
          <p>{{ link.description }}</p>
          <span class="quick-link-cta">Mở phân hệ →</span>
        </RouterLink>
      </div>
    </section>
  </div>
</template>

<style scoped>
.panorama-page {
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
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 75%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-brand-primary) 11%, transparent), transparent 46%),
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
  min-height: 34px;
  border: 0;
  border-radius: 8px;
  padding: 0 var(--space-3);
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.mode-btn.active {
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.preview-card {
  overflow: hidden;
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
  color: var(--color-text-primary);
}

.preview-header p {
  margin-top: var(--space-1);
  font-size: 12px;
  color: var(--color-text-secondary);
}

.preview-header code {
  font-family: var(--font-family-mono);
  font-size: 12px;
  padding: 2px 6px;
  border-radius: 6px;
  background: var(--color-surface-muted);
  color: var(--color-brand-primary);
}

.preview-badges {
  display: flex;
  align-items: center;
  gap: var(--space-3);
}

.inline-open-link {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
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
  border-color: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-border-subtle));
  box-shadow: var(--shadow-elevation-2);
}

.quick-link-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
}

.quick-link-icon {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  color: var(--color-brand-primary);
  font-size: 16px;
}

.quick-link-card strong {
  font-size: 15px;
  color: var(--color-text-primary);
}

.quick-link-card p {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.quick-link-cta {
  margin-top: var(--space-1);
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 800;
}

a {
  text-decoration: none;
}

@media (max-width: 1180px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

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
