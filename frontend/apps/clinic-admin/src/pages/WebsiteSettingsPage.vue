<script setup lang="ts">
import { computed, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import { AppButton, StatePanel, StatusPill } from "@clinic-saas/ui";

type PillTone = "info" | "success" | "warning" | "danger" | "neutral";
type SaveState = "idle" | "saving" | "success" | "error";

type BrandField = {
  label: string;
  value: string;
  helper: string;
};

type HeroSlide = {
  title: string;
  subtitle: string;
  badge: string;
  tone: PillTone;
};

type WebsiteModule = {
  label: string;
  description: string;
  enabled: boolean;
};

type PublishStep = {
  label: string;
  detail: string;
  status: string;
  tone: PillTone;
};

const saveState = ref<SaveState>("idle");

const brandFields: BrandField[] = [
  {
    label: "Tên hiển thị",
    value: mockTenant.clinicName,
    helper: "Dùng ở header, footer và metadata trang chủ."
  },
  {
    label: "Màu thương hiệu",
    value: "#0e7c86",
    helper: "Áp dụng cho CTA chính và điểm nhấn trên website."
  },
  {
    label: "Đường dây tiếp nhận",
    value: "1900 6688",
    helper: "Hiển thị ở topbar và khối liên hệ nhanh."
  }
];

const heroSlides: HeroSlide[] = [
  {
    title: "Chăm sóc sức khỏe chủ động",
    subtitle: "Đặt lịch nhanh, nhắc hẹn tự động và theo dõi hồ sơ sau khám.",
    badge: "Đang hiển thị",
    tone: "success"
  },
  {
    title: "Gói khám tổng quát mùa hè",
    subtitle: "Ưu đãi cho gia đình và doanh nghiệp trong tháng này.",
    badge: "Bản nháp",
    tone: "neutral"
  },
  {
    title: "Tư vấn trực tuyến",
    subtitle: "Kết nối bác sĩ chuyên khoa trước khi đến phòng khám.",
    badge: "Chờ duyệt",
    tone: "warning"
  }
];

const modules = ref<WebsiteModule[]>([
  {
    label: "Giới thiệu phòng khám",
    description: "Thông tin chuyên khoa, giờ làm việc và đội ngũ chính.",
    enabled: true
  },
  {
    label: "Dịch vụ nổi bật",
    description: "Danh mục dịch vụ ưu tiên hiển thị trên trang chủ.",
    enabled: true
  },
  {
    label: "Bác sĩ phụ trách",
    description: "Danh sách bác sĩ và lịch làm việc công khai.",
    enabled: true
  },
  {
    label: "Bài viết sức khỏe",
    description: "CMS nội dung tư vấn, tin tức và hướng dẫn sau khám.",
    enabled: false
  }
]);

const publishSteps: PublishStep[] = [
  {
    label: "Domain",
    detail: mockTenant.defaultDomainName,
    status: "Verified",
    tone: "success"
  },
  {
    label: "SSL",
    detail: "Chứng chỉ còn hạn 87 ngày",
    status: "Healthy",
    tone: "success"
  },
  {
    label: "Nội dung",
    detail: "2 bản nháp cần duyệt trước khi publish",
    status: "Review",
    tone: "warning"
  }
];

const enabledModuleCount = computed(() => modules.value.filter((module) => module.enabled).length);

function toggleModule(target: WebsiteModule) {
  target.enabled = !target.enabled;
  saveState.value = "idle";
}

function saveDraft() {
  saveState.value = "saving";

  window.setTimeout(() => {
    saveState.value = "success";
  }, 480);
}

function simulateError() {
  saveState.value = "error";
}
</script>

<template>
  <section class="website-page">
    <StatePanel
      v-if="saveState === 'saving'"
      title="Đang lưu bản nháp website"
      description="Thay đổi đang được giữ trong state local của Clinic Admin."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="saveState === 'success'"
      title="Đã lưu bản nháp"
      description="Mock state xác nhận thay đổi website đã được ghi nhận trong UI."
      tone="success"
    />
    <StatePanel
      v-else-if="saveState === 'error'"
      title="Không lưu được bản nháp"
      description="Mock error state để kiểm tra bề mặt lỗi trước khi nối backend thật."
      tone="danger"
    >
      <template #action>
        <AppButton label="Thử lưu lại" variant="secondary" @click="saveDraft" />
      </template>
    </StatePanel>

    <section class="settings-hero" aria-labelledby="website-settings-title">
      <div>
        <p>Website tenant</p>
        <h2 id="website-settings-title">{{ mockTenant.defaultDomainName }}</h2>
        <span>{{ enabledModuleCount }}/{{ modules.length }} module trang chủ đang bật</span>
      </div>
      <div class="hero-actions">
        <AppButton label="Lưu bản nháp" :loading="saveState === 'saving'" @click="saveDraft" />
        <AppButton label="Mock lỗi" variant="secondary" @click="simulateError" />
      </div>
    </section>

    <div class="settings-grid">
      <section class="settings-panel brand-panel" aria-labelledby="brand-title">
        <div class="panel-heading">
          <div>
            <p>Brand</p>
            <h2 id="brand-title">Nhận diện thương hiệu</h2>
          </div>
          <StatusPill label="Local draft" tone="neutral" />
        </div>

        <div class="brand-list">
          <article v-for="field in brandFields" :key="field.label" class="brand-row">
            <span>{{ field.label }}</span>
            <strong>{{ field.value }}</strong>
            <p>{{ field.helper }}</p>
          </article>
        </div>
      </section>

      <section class="settings-panel publish-panel" aria-labelledby="publish-title">
        <div class="panel-heading">
          <div>
            <p>Publish</p>
            <h2 id="publish-title">Domain và xuất bản</h2>
          </div>
          <StatusPill label="Mock status" tone="info" />
        </div>

        <div class="publish-list">
          <article v-for="step in publishSteps" :key="step.label" class="publish-row">
            <div>
              <strong>{{ step.label }}</strong>
              <span>{{ step.detail }}</span>
            </div>
            <StatusPill :label="step.status" :tone="step.tone" />
          </article>
        </div>
      </section>
    </div>

    <section class="settings-panel slides-panel" aria-labelledby="slides-title">
      <div class="panel-heading">
        <div>
          <p>Homepage</p>
          <h2 id="slides-title">Hero slider</h2>
        </div>
        <StatusPill label="3 slides" tone="success" />
      </div>

      <div class="slide-grid">
        <article v-for="slide in heroSlides" :key="slide.title" class="slide-card">
          <StatusPill :label="slide.badge" :tone="slide.tone" />
          <h3>{{ slide.title }}</h3>
          <p>{{ slide.subtitle }}</p>
        </article>
      </div>
    </section>

    <section class="settings-panel modules-panel" aria-labelledby="modules-title">
      <div class="panel-heading">
        <div>
          <p>Template</p>
          <h2 id="modules-title">Module trang chủ</h2>
        </div>
        <StatusPill :label="`${enabledModuleCount} active`" tone="success" />
      </div>

      <div class="module-list">
        <article v-for="module in modules" :key="module.label" class="module-row">
          <div>
            <strong>{{ module.label }}</strong>
            <span>{{ module.description }}</span>
          </div>
          <button
            class="module-toggle"
            type="button"
            :aria-pressed="module.enabled"
            :data-enabled="module.enabled"
            @click="toggleModule(module)"
          >
            {{ module.enabled ? "Bật" : "Tắt" }}
          </button>
        </article>
      </div>
    </section>
  </section>
</template>

<style scoped>
.website-page {
  display: grid;
  gap: 18px;
}

.settings-hero,
.settings-panel {
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  background: #ffffff;
}

.settings-hero {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  padding: 20px;
}

.settings-hero p,
.settings-hero h2,
.settings-hero span,
.panel-heading p,
.panel-heading h2,
.brand-row span,
.brand-row strong,
.brand-row p,
.publish-row strong,
.publish-row span,
.slide-card h3,
.slide-card p,
.module-row strong,
.module-row span {
  margin: 0;
}

.settings-hero p,
.panel-heading p {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.settings-hero h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 26px;
  line-height: 32px;
  overflow-wrap: anywhere;
}

.settings-hero span {
  display: block;
  margin-top: 8px;
  color: #486581;
  font-size: 13px;
  font-weight: 700;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 10px;
}

.settings-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) minmax(320px, 0.75fr);
  gap: 14px;
}

.settings-panel {
  display: grid;
  gap: 14px;
  padding: 18px;
}

.panel-heading {
  display: flex;
  align-items: start;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading h2 {
  margin-top: 4px;
  color: #102a43;
  font-size: 18px;
  line-height: 24px;
}

.brand-list,
.publish-list,
.module-list {
  display: grid;
  gap: 10px;
}

.brand-row,
.publish-row,
.module-row {
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 12px;
  background: #f8fafc;
}

.brand-row {
  display: grid;
  gap: 5px;
}

.brand-row span {
  color: #627d98;
  font-size: 12px;
  font-weight: 800;
}

.brand-row strong,
.publish-row strong,
.module-row strong {
  color: #102a43;
  font-size: 14px;
  font-weight: 900;
  overflow-wrap: anywhere;
}

.brand-row p,
.publish-row span,
.module-row span,
.slide-card p {
  color: #627d98;
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.publish-row,
.module-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
}

.publish-row span,
.module-row span {
  display: block;
  margin-top: 4px;
}

.slide-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.slide-card {
  min-height: 154px;
  display: grid;
  align-content: start;
  gap: 12px;
  border: 1px solid #edf2f7;
  border-radius: 8px;
  padding: 14px;
  background: #f8fafc;
}

.slide-card h3 {
  color: #102a43;
  font-size: 17px;
  line-height: 22px;
}

.module-toggle {
  min-width: 64px;
  min-height: 36px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #486581;
  font-size: 12px;
  font-weight: 900;
}

.module-toggle[data-enabled="true"] {
  border-color: #047857;
  background: #ecfdf5;
  color: #047857;
}

@media (max-width: 1080px) {
  .settings-grid,
  .slide-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 720px) {
  .settings-hero {
    grid-template-columns: 1fr;
  }

  .hero-actions,
  .hero-actions :deep(.app-button) {
    width: 100%;
  }

  .publish-row,
  .module-row {
    grid-template-columns: 1fr;
    justify-items: start;
  }
}
</style>
