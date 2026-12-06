<script setup lang="ts">
import { mockTenant, type WebsiteSettings } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  AlertTriangle,
  ArrowRight,
  ChevronDown,
  RefreshCw,
  Smartphone,
  Upload
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import WebsiteBuilderPublishDialog from "../components/WebsiteBuilderPublishDialog.vue";
import { confirmBrandPublish } from "../components/brandLogoPublishModel";
import {
  createBrandColorsSettingsPayload,
  createBrandMediaSettingsPayload,
  type BrandColorDraft,
  type BrandMediaDraft
} from "../components/brandLogoSettingsModel";
import { builderPublishDialog } from "../components/websiteBuilderPublishModel";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PageState = "loading" | "ready" | "error";
type BrandAsset = {
  label: string;
  helper: string;
  tone: "light" | "dark" | "favicon" | "upload";
};
type BrandColor = {
  key: keyof typeof defaultBrandColors;
  label: string;
  value: string;
  displayValue: string;
};

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const brandName = ref("Phòng khám Đa khoa An Tâm");
const clinicDisplayName = ref("128 Nguyễn Thị Minh Khai, Quận 3, TP.HCM");
const publishDialogOpen = ref(false);
const publishStatusMessage = ref("");
const brandActionStatus = ref("");
const logoUploadError = ref("");
const uploadingLogo = ref(false);
const savingBrandColors = ref(false);
const savingBrandMedia = ref(false);
const logoFileInput = ref<HTMLInputElement | null>(null);
const currentSettings = ref<WebsiteSettings | null>(null);
const currentLogoUrl = ref<string | null>(null);
const headingFont = ref("Be Vietnam Pro — Đậm");
const bodyFont = ref("Be Vietnam Pro — Thường");

const defaultBrandColors = {
  primary: { value: "#0D9488", tokenValue: "var(--color-brand-primary)", displayValue: "#0D9488" },
  secondary: { value: "#14B8A6", tokenValue: "var(--color-brand-accent)", displayValue: "#14B8A6" },
  accent: { value: "#F59E0B", tokenValue: "var(--color-brand-secondary)", displayValue: "#F59E0B" }
} as const;

const brandColors = ref<Record<keyof typeof defaultBrandColors, string>>({
  primary: defaultBrandColors.primary.value,
  secondary: defaultBrandColors.secondary.value,
  accent: defaultBrandColors.accent.value
});
const savedBrandColors = ref<BrandColorDraft>({ ...brandColors.value });
const brandMedia = ref<BrandMediaDraft>({
  faviconUrl: null,
  ogImageUrl: null
});
const savedBrandMedia = ref<BrandMediaDraft>({ ...brandMedia.value });

const assets: BrandAsset[] = [
  { label: "Logo (nền sáng)", helper: "5:2 · 240×96 PNG/SVG", tone: "light" },
  { label: "Logo (nền tối)", helper: "5:2 · 240×96 PNG/SVG", tone: "dark" },
  { label: "Biểu tượng tab (Favicon)", helper: "1:1 · 64×64 PNG", tone: "favicon" },
  { label: "Ảnh chia sẻ (OG Image)", helper: "1.91:1 · 1200×630 JPG", tone: "upload" }
];

const previewServices = [
  { name: "Khám tổng quát", price: "Từ 350.000 ₫" },
  { name: "Khám Nhi khoa", price: "Từ 300.000 ₫" },
  { name: "Siêu âm tổng quát", price: "Từ 420.000 ₫" }
];

const colorCards = computed<BrandColor[]>(() =>
  (["primary", "secondary", "accent"] as const).map((key) => {
    const value = brandColors.value[key] || defaultBrandColors[key].value;
    return {
      key,
      label: key === "primary" ? "Màu chủ đạo" : key === "secondary" ? "Màu phụ trợ" : "Màu nhấn",
      value,
      displayValue: value.startsWith("var(") ? defaultBrandColors[key].displayValue : value.toUpperCase()
    };
  })
);

const hasBrandColorChanges = computed(() =>
  (["primary", "secondary", "accent"] as const).some((key) => brandColors.value[key] !== savedBrandColors.value[key])
);

const hasBrandMediaChanges = computed(
  () =>
    brandMedia.value.faviconUrl !== savedBrandMedia.value.faviconUrl ||
    brandMedia.value.ogImageUrl !== savedBrandMedia.value.ogImageUrl
);

function toEditableBrandColor(key: keyof typeof defaultBrandColors, value: string | undefined): string {
  if (!value || value === defaultBrandColors[key].tokenValue || !value.startsWith("#")) {
    return defaultBrandColors[key].value;
  }
  return value;
}

function normalizeOptionalUrl(value: string): string | null {
  const trimmed = value.trim();
  return trimmed.length > 0 ? trimmed : null;
}

async function loadSettings() {
  pageState.value = "loading";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.loadWebsiteSettings();
    const settings = snapshot.settings;
    currentSettings.value = settings;
    currentLogoUrl.value = settings.logoUrl;
    brandMedia.value = {
      faviconUrl: settings.faviconUrl,
      ogImageUrl: settings.seoMeta.ogImageUrl
    };
    savedBrandMedia.value = { ...brandMedia.value };
    brandName.value = settings.seoMeta.title || "Phòng khám Đa khoa An Tâm";
    clinicDisplayName.value = settings.seoMeta.description || mockTenant.clinicName;
    brandColors.value = {
      primary: toEditableBrandColor("primary", settings.brandColors.primary),
      secondary: toEditableBrandColor("secondary", settings.brandColors.secondary),
      accent: toEditableBrandColor("accent", settings.brandColors.accent)
    };
    savedBrandColors.value = { ...brandColors.value };
    pageState.value = "ready";
  } catch (error) {
    pageState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không thể tải cấu hình thương hiệu & logo.";
  }
}

onMounted(loadSettings);

function openPublishDialog() {
  publishDialogOpen.value = true;
  publishStatusMessage.value = "";
}

function closePublishDialog() {
  publishDialogOpen.value = false;
}

async function confirmPublish() {
  publishDialogOpen.value = false;
  publishStatusMessage.value = `Đang xuất bản phiên bản ${builderPublishDialog.version}...`;

  try {
    const confirmation = await confirmBrandPublish(websiteSettingsClient);
    publishStatusMessage.value = confirmation.statusMessage;
  } catch (error) {
    publishStatusMessage.value = error instanceof Error ? error.message : "Không thể xuất bản Website phòng khám.";
  }
}

function openLogoFilePicker() {
  logoFileInput.value?.click();
}

function notifyAssetHint(label: string) {
  brandActionStatus.value = `Bạn có thể nhập đường dẫn cho "${label}" ở biểu mẫu đường dẫn ảnh ngay bên dưới rồi bấm Lưu đường dẫn ảnh.`;
}

function refreshPreview() {
  brandActionStatus.value = "Đã làm mới khung xem trước trang chủ theo bộ màu và nhận diện hiện tại.";
}

function buildLogoSettingsPayload(settings: WebsiteSettings, logoUrl: string) {
  return {
    themeKey: settings.themeKey,
    logoUrl,
    faviconUrl: settings.faviconUrl,
    brandColors: settings.brandColors,
    contactInfo: settings.contactInfo,
    socialLinks: settings.socialLinks,
    seoMeta: settings.seoMeta,
    customDomain: settings.customDomain
  };
}

async function handleLogoUploadChange(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = "";

  if (!file) {
    return;
  }

  if (!currentSettings.value) {
    logoUploadError.value = "Chưa tải được cấu hình Website hiện tại.";
    return;
  }

  uploadingLogo.value = true;
  logoUploadError.value = "";
  brandActionStatus.value = `Đang tải lên tệp ${file.name}...`;

  try {
    const uploaded = await websiteSettingsClient.uploadLogo(file);
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(
      buildLogoSettingsPayload(currentSettings.value, uploaded.logoUrl)
    );

    currentSettings.value = snapshot.settings;
    currentLogoUrl.value = snapshot.settings.logoUrl;
    brandActionStatus.value = `Đã tải lên và lưu logo "${uploaded.storedFileName}" thành công.`;
  } catch (error) {
    logoUploadError.value = error instanceof Error ? error.message : "Không thể tải lên tệp logo.";
    brandActionStatus.value = "";
  } finally {
    uploadingLogo.value = false;
  }
}

async function saveBrandColors() {
  if (!currentSettings.value) {
    brandActionStatus.value = "Chưa tải được cấu hình Website hiện tại.";
    return;
  }

  savingBrandColors.value = true;
  brandActionStatus.value = "Đang lưu bảng màu thương hiệu...";

  try {
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(
      createBrandColorsSettingsPayload(currentSettings.value, brandColors.value)
    );

    currentSettings.value = snapshot.settings;
    brandColors.value = {
      primary: toEditableBrandColor("primary", snapshot.settings.brandColors.primary),
      secondary: toEditableBrandColor("secondary", snapshot.settings.brandColors.secondary),
      accent: toEditableBrandColor("accent", snapshot.settings.brandColors.accent)
    };
    savedBrandColors.value = { ...brandColors.value };
    brandActionStatus.value = "Đã lưu bảng màu thương hiệu thành công.";
  } catch (error) {
    brandActionStatus.value = error instanceof Error ? error.message : "Không thể lưu bảng màu thương hiệu.";
  } finally {
    savingBrandColors.value = false;
  }
}

async function saveBrandMedia() {
  if (!currentSettings.value) {
    brandActionStatus.value = "Chưa tải được cấu hình Website hiện tại.";
    return;
  }

  savingBrandMedia.value = true;
  brandActionStatus.value = "Đang lưu đường dẫn favicon và ảnh chia sẻ...";

  try {
    const media = {
      faviconUrl: normalizeOptionalUrl(brandMedia.value.faviconUrl ?? ""),
      ogImageUrl: normalizeOptionalUrl(brandMedia.value.ogImageUrl ?? "")
    };
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(
      createBrandMediaSettingsPayload(currentSettings.value, media)
    );

    currentSettings.value = snapshot.settings;
    brandMedia.value = {
      faviconUrl: snapshot.settings.faviconUrl,
      ogImageUrl: snapshot.settings.seoMeta.ogImageUrl
    };
    savedBrandMedia.value = { ...brandMedia.value };
    brandActionStatus.value = "Đã lưu đường dẫn ảnh nhận diện thành công.";
  } catch (error) {
    brandActionStatus.value = error instanceof Error ? error.message : "Không thể lưu đường dẫn ảnh nhận diện.";
  } finally {
    savingBrandMedia.value = false;
  }
}
</script>

<template>
  <section class="brand-logo-page" aria-labelledby="brand-logo-title">
    <StatePanel
      v-if="pageState === 'loading'"
      title="Đang tải cấu hình Thương hiệu & Logo"
      description="Hệ thống đang đọc thông tin nhận diện phòng khám."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được cấu hình Thương hiệu & Logo"
      :description="pageMessage ?? 'Vui lòng kiểm tra kết nối và thử tải lại.'"
      tone="danger"
    />

    <template v-else>
      <header class="builder-publish-toolbar">
        <div class="toolbar-copy">
          <AlertTriangle v-if="logoUploadError" :size="16" class="toolbar-warn-icon" aria-hidden="true" />
          <p v-if="publishStatusMessage" role="status">{{ publishStatusMessage }}</p>
          <span v-else>Phiên bản nháp v{{ builderPublishDialog.version }} sẵn sàng áp dụng lên Website phòng khám.</span>
        </div>
        <button type="button" class="primary-btn" @click="openPublishDialog">
          Xuất bản phiên bản v{{ builderPublishDialog.version }}
        </button>
      </header>

      <div class="settings-stack">
        <section class="v3-panel logo-panel" aria-labelledby="brand-logo-title">
          <h2 id="brand-logo-title">Logo & Ảnh nhận diện</h2>
          <input
            ref="logoFileInput"
            class="sr-only"
            type="file"
            accept="image/png,image/jpeg,image/webp"
            @change="handleLogoUploadChange"
          />
          <div class="asset-grid">
            <article v-for="asset in assets" :key="asset.label" class="asset-card">
              <h3>{{ asset.label }}</h3>
              <button
                class="asset-dropzone"
                :data-tone="asset.tone"
                type="button"
                :disabled="uploadingLogo && asset.tone === 'light'"
                @click="asset.tone === 'light' ? openLogoFilePicker() : notifyAssetHint(asset.label)"
              >
                <span v-if="asset.tone === 'favicon'" class="favicon-mark" :style="{ backgroundColor: brandColors.primary }" aria-hidden="true"></span>
                <Upload v-else-if="asset.tone === 'upload'" :size="20" aria-hidden="true" />
                <strong v-else>{{ asset.tone === "light" && uploadingLogo ? "Đang tải lên..." : brandName }}</strong>
                <small v-if="asset.tone === 'light'">{{ currentLogoUrl ?? "Tải lên PNG, JPG hoặc WebP" }}</small>
                <small v-else-if="asset.tone === 'upload'">Kéo thả hoặc nhấn để chọn tệp</small>
              </button>
              <p>{{ asset.helper }}</p>
            </article>
          </div>

          <div class="brand-media-form" aria-label="Đường dẫn ảnh nhận diện">
            <label>
              <span>Đường dẫn Favicon</span>
              <input
                v-model="brandMedia.faviconUrl"
                type="url"
                placeholder="https://phongkham.vn/assets/favicon.png"
              />
            </label>
            <label>
              <span>Đường dẫn ảnh chia sẻ (OG Image)</span>
              <input
                v-model="brandMedia.ogImageUrl"
                type="url"
                placeholder="https://phongkham.vn/assets/og-image.jpg"
              />
            </label>
            <button
              type="button"
              class="secondary-btn"
              :disabled="!hasBrandMediaChanges || savingBrandMedia"
              @click="saveBrandMedia"
            >
              {{ savingBrandMedia ? "Đang lưu..." : "Lưu đường dẫn ảnh" }}
            </button>
          </div>
          <p v-if="logoUploadError" class="brand-upload-error" role="alert">{{ logoUploadError }}</p>
        </section>

        <section class="v3-panel colors-panel" aria-labelledby="brand-colors-title">
          <div class="panel-heading">
            <h2 id="brand-colors-title">Bảng màu thương hiệu</h2>
            <button
              type="button"
              class="primary-btn-sm"
              :disabled="!hasBrandColorChanges || savingBrandColors"
              @click="saveBrandColors"
            >
              {{ savingBrandColors ? "Đang lưu..." : "Lưu bảng màu" }}
            </button>
          </div>
          <div class="color-grid">
            <article v-for="color in colorCards" :key="color.label" class="color-card">
              <h3>{{ color.label }}</h3>
              <label class="color-button">
                <span class="color-swatch" :style="{ backgroundColor: color.value }" aria-hidden="true"></span>
                <span>
                  <strong>{{ color.displayValue }}</strong>
                  <small>Nhấn để chọn màu</small>
                </span>
                <input
                  v-model="brandColors[color.key]"
                  type="color"
                  :aria-label="`Chọn ${color.label}`"
                />
              </label>
            </article>
          </div>
        </section>

        <section class="v3-panel typography-panel" aria-labelledby="typography-title">
          <h2 id="typography-title">Kiểu chữ hiển thị</h2>
          <div class="font-grid">
            <label>
              <span>Phông chữ tiêu đề</span>
              <div class="select-wrap">
                <select v-model="headingFont">
                  <option value="Be Vietnam Pro — Đậm">Be Vietnam Pro — Đậm</option>
                  <option value="Inter — Đậm">Inter — Đậm</option>
                  <option value="Plus Jakarta Sans — Đậm">Plus Jakarta Sans — Đậm</option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>
            </label>
            <label>
              <span>Phông chữ nội dung</span>
              <div class="select-wrap">
                <select v-model="bodyFont">
                  <option value="Be Vietnam Pro — Thường">Be Vietnam Pro — Thường</option>
                  <option value="Inter — Thường">Inter — Thường</option>
                  <option value="Roboto — Thường">Roboto — Thường</option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>
            </label>
          </div>
          <div class="sample-box">
            <strong>Chào mừng đến với {{ brandName }}</strong>
            <p>Phòng khám đa khoa hiện đại — đặt lịch khám nhanh chóng, chăm sóc sức khỏe tận tâm.</p>
          </div>
        </section>

        <p v-if="brandActionStatus" class="brand-action-status" role="status" aria-live="polite">
          {{ brandActionStatus }}
        </p>
      </div>

      <aside class="preview-panel" aria-label="Xem trước trang chủ trên điện thoại">
        <header>
          <span class="preview-header-title">
            <Smartphone :size="16" aria-hidden="true" />
            <strong>Xem trước trang chủ</strong>
          </span>
          <button type="button" class="icon-btn" aria-label="Làm mới xem trước" @click="refreshPreview">
            <RefreshCw :size="15" aria-hidden="true" />
          </button>
        </header>
        <div class="mobile-preview">
          <div class="preview-nav">
            <span class="preview-logo" :style="{ backgroundColor: brandColors.primary }" aria-hidden="true"></span>
            <strong>{{ brandName }}</strong>
            <span class="preview-cta-pill" :style="{ backgroundColor: brandColors.primary }">Đặt lịch</span>
          </div>
          <section class="preview-hero" :style="{ backgroundColor: brandColors.primary }">
            <h3>Chăm sóc sức khỏe tận tâm</h3>
            <p>{{ clinicDisplayName }}</p>
            <span class="preview-hero-btn">
              Đặt lịch ngay
              <ArrowRight :size="13" aria-hidden="true" />
            </span>
          </section>
          <div class="preview-services">
            <article v-for="svc in previewServices" :key="svc.name">
              <span class="preview-svc-dot" :style="{ backgroundColor: brandColors.secondary }" aria-hidden="true"></span>
              <strong>{{ svc.name }}</strong>
              <small>{{ svc.price }}</small>
            </article>
          </div>
        </div>
      </aside>

      <WebsiteBuilderPublishDialog
        :open="publishDialogOpen"
        @close="closePublishDialog"
        @confirm="confirmPublish"
      />
    </template>
  </section>
</template>

<style scoped>
.brand-logo-page {
  min-width: 0;
  display: grid;
  grid-template-columns: minmax(0, 1fr) 380px;
  align-items: start;
  gap: 20px;
}

.builder-publish-toolbar {
  grid-column: 1 / -1;
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 12px;
  padding: 14px 18px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
}

.toolbar-copy {
  display: flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.toolbar-warn-icon {
  color: var(--color-status-warning, #d97706);
  flex-shrink: 0;
}

.builder-publish-toolbar p,
.builder-publish-toolbar span {
  margin: 0;
  color: var(--color-text-secondary, #475569);
  font-size: 13px;
  line-height: 20px;
}

.primary-btn,
.primary-btn-sm {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border: 0;
  border-radius: 10px;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 0.15s ease;
}

.primary-btn {
  min-height: 38px;
  padding: 0 16px;
  font-size: 13px;
}

.primary-btn-sm {
  min-height: 34px;
  padding: 0 14px;
  font-size: 12px;
}

.primary-btn:hover:not(:disabled),
.primary-btn-sm:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.secondary-btn {
  min-height: 40px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 14px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.secondary-btn:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

.primary-btn:disabled,
.primary-btn-sm:disabled,
.secondary-btn:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.settings-stack {
  min-width: 0;
  display: grid;
  gap: 20px;
}

.v3-panel,
.preview-panel {
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.v3-panel {
  display: grid;
  gap: 16px;
  padding: 22px 24px;
}

.v3-panel h2,
.asset-card h3,
.asset-card p,
.color-card h3,
.color-button strong,
.color-button small,
.font-grid span,
.sample-box strong,
.sample-box p,
.preview-panel header strong,
.preview-nav strong,
.preview-hero h3,
.preview-hero p,
.preview-services strong,
.preview-services small {
  margin: 0;
}

.v3-panel h2 {
  color: var(--color-text-primary, #0f172a);
  font-size: 16px;
  font-weight: 800;
  line-height: 22px;
}

.panel-heading {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.asset-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.asset-card {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.asset-card h3,
.color-card h3,
.font-grid span {
  color: var(--color-text-primary, #0f172a);
  font-size: 13px;
  line-height: 18px;
  font-weight: 700;
}

.asset-dropzone {
  width: 100%;
  min-height: 92px;
  display: grid;
  place-items: center;
  align-content: center;
  gap: 6px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 12px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  cursor: pointer;
  transition: border-color 0.15s ease;
}

.asset-dropzone:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0d9488);
}

.asset-dropzone[data-tone="dark"] {
  border-color: #1e293b;
  background: #0f172a;
  color: #ffffff;
}

.asset-dropzone[data-tone="upload"] {
  border-style: dashed;
  background: #f8fafc;
  color: var(--color-text-secondary, #475569);
}

.asset-dropzone strong {
  font-size: 14px;
  line-height: 20px;
  text-align: center;
}

.asset-dropzone small {
  max-width: 100%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 11px;
  color: var(--color-text-muted, #64748b);
}

.asset-dropzone[data-tone="dark"] small {
  color: #cbd5e1;
}

.favicon-mark {
  width: 34px;
  height: 34px;
  border-radius: 8px;
}

.asset-card p {
  color: var(--color-text-muted, #64748b);
  font-size: 12px;
  line-height: 16px;
}

.brand-media-form {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr)) auto;
  align-items: end;
  gap: 12px;
}

.brand-media-form label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.brand-media-form span {
  color: var(--color-text-primary, #0f172a);
  font-size: 12px;
  font-weight: 700;
}

.brand-media-form input {
  min-width: 0;
  min-height: 40px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  font-size: 13px;
}

.brand-media-form input:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.brand-upload-error {
  margin: 0;
  border: 1px solid #fecaca;
  border-radius: 8px;
  padding: 10px 12px;
  background: #fef2f2;
  color: #dc2626;
  font-size: 13px;
  font-weight: 600;
}

.color-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.color-card {
  min-width: 0;
  display: grid;
  gap: 8px;
}

.color-button {
  position: relative;
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 10px 12px;
  background: #ffffff;
  cursor: pointer;
}

.color-button:hover {
  border-color: var(--color-brand-primary, #0d9488);
}

.color-button input[type="color"] {
  position: absolute;
  inset: 0;
  opacity: 0;
  cursor: pointer;
  width: 100%;
  height: 100%;
}

.color-swatch {
  width: 34px;
  height: 34px;
  flex-shrink: 0;
  border-radius: 8px;
  border: 1px solid rgba(15, 23, 42, 0.12);
}

.color-button > span:nth-child(2) {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.color-button strong {
  font-size: 13px;
  font-weight: 800;
  color: var(--color-text-primary, #0f172a);
  font-variant-numeric: tabular-nums;
}

.color-button small {
  font-size: 11px;
  color: var(--color-text-muted, #64748b);
}

.font-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.font-grid label {
  display: grid;
  gap: 6px;
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
}

.select-wrap select {
  width: 100%;
  min-height: 40px;
  appearance: none;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 34px 0 12px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.select-wrap select:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.select-chevron {
  position: absolute;
  right: 12px;
  pointer-events: none;
  color: var(--color-text-muted, #64748b);
}

.sample-box {
  display: grid;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 16px;
  background: #f8fafc;
}

.sample-box strong {
  font-size: 18px;
  font-weight: 800;
  color: var(--color-text-primary, #0f172a);
}

.sample-box p {
  font-size: 13px;
  line-height: 20px;
  color: var(--color-text-secondary, #475569);
}

.brand-action-status {
  margin: 0;
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

.preview-panel {
  position: sticky;
  top: 84px;
}

.preview-panel header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  border-bottom: 1px solid #e2e8f0;
  padding: 14px 16px;
  background: #f8fafc;
}

.preview-header-title {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  color: var(--color-text-primary, #0f172a);
  font-size: 13px;
}

.icon-btn {
  width: 32px;
  height: 32px;
  display: grid;
  place-items: center;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  background: #ffffff;
  color: var(--color-text-secondary, #475569);
  cursor: pointer;
}

.icon-btn:hover {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

.mobile-preview {
  display: grid;
  gap: 14px;
  padding: 16px;
  background: #f8fafc;
}

.preview-nav {
  display: flex;
  align-items: center;
  gap: 8px;
  border-radius: 10px;
  padding: 10px 12px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
}

.preview-logo {
  width: 24px;
  height: 24px;
  border-radius: 6px;
  flex-shrink: 0;
}

.preview-nav strong {
  min-width: 0;
  flex: 1;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
  font-size: 12px;
  font-weight: 800;
  color: #0f172a;
}

.preview-cta-pill {
  border-radius: 999px;
  padding: 4px 10px;
  color: #ffffff;
  font-size: 11px;
  font-weight: 700;
  white-space: nowrap;
}

.preview-hero {
  display: grid;
  gap: 8px;
  border-radius: 12px;
  padding: 18px 16px;
  color: #ffffff;
}

.preview-hero h3 {
  font-size: 16px;
  font-weight: 800;
  line-height: 22px;
}

.preview-hero p {
  font-size: 12px;
  line-height: 18px;
  opacity: 0.92;
}

.preview-hero-btn {
  justify-self: start;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-top: 4px;
  border-radius: 8px;
  padding: 7px 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
}

.preview-services {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.preview-services article {
  display: grid;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 10px;
  background: #ffffff;
}

.preview-svc-dot {
  width: 20px;
  height: 20px;
  border-radius: 6px;
}

.preview-services strong {
  font-size: 11px;
  font-weight: 700;
  color: #0f172a;
  line-height: 15px;
}

.preview-services small {
  font-size: 10px;
  color: #64748b;
  font-variant-numeric: tabular-nums;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
}

@media (max-width: 1100px) {
  .brand-logo-page {
    grid-template-columns: minmax(0, 1fr);
  }

  .preview-panel {
    position: static;
  }
}

@media (max-width: 720px) {
  .asset-grid,
  .brand-media-form,
  .color-grid,
  .font-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
