<script setup lang="ts">
import { mockTenant, type WebsiteSettings } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import WebsiteBuilderPublishDialog from "../components/WebsiteBuilderPublishDialog.vue";
import { confirmBrandPublish } from "../components/brandLogoPublishModel";
import {
  createBrandColorsSettingsPayload,
  createBrandMediaSettingsPayload,
  createBrandRefreshStatusMessage,
  type BrandColorDraft,
  type BrandMediaDraft
} from "../components/brandLogoSettingsModel";
import { builderConflictState, builderPublishDialog } from "../components/websiteBuilderPublishModel";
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
type BrandActionDraft = {
  action: string;
  surface: string;
  currentBrandName: string;
  currentClinicName: string;
  statusMessage: string;
};

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const brandName = ref("ClinicOS");
const clinicDisplayName = ref("Phòng khám đa khoa Sài Gòn Q1");
const publishDialogOpen = ref(false);
const publishStatusMessage = ref("");
const conflictAuditMessage = ref("");
const brandActionStatus = ref("");
const logoUploadError = ref("");
const uploadingLogo = ref(false);
const savingBrandColors = ref(false);
const savingBrandMedia = ref(false);
const logoFileInput = ref<HTMLInputElement | null>(null);
const currentSettings = ref<WebsiteSettings | null>(null);
const currentLogoUrl = ref<string | null>(null);
const brandActionDraft = ref<BrandActionDraft | null>(null);
const defaultBrandColors = {
  primary: { value: "#1E5BD6", tokenValue: "var(--color-brand-primary)", displayValue: "--color-brand-primary" },
  secondary: { value: "#14B8A6", tokenValue: "var(--color-brand-accent)", displayValue: "--color-brand-accent" },
  accent: { value: "#FFB7A0", tokenValue: "var(--color-brand-secondary)", displayValue: "--color-brand-secondary" }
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
  { label: "Logo (Light theme)", helper: "5:2 · 240×96 PNG/SVG", tone: "light" },
  { label: "Logo (Dark theme)", helper: "5:2 · 240×96 PNG/SVG", tone: "dark" },
  { label: "Favicon", helper: "1:1 · 64×64 PNG", tone: "favicon" },
  { label: "OG Image", helper: "1.91:1 · 1200×630 JPG", tone: "upload" }
];

const colorCards = computed<BrandColor[]>(() =>
  (["primary", "secondary", "accent"] as const).map((key) => {
    const value = brandColors.value[key] || defaultBrandColors[key].value;
    return {
      key,
      label: key === "primary" ? "Primary" : key === "secondary" ? "Secondary" : "Accent",
      value,
      displayValue: value.startsWith("var(") ? defaultBrandColors[key].displayValue : value.toUpperCase()
    };
  })
);
const hasBrandColorChanges = computed(() =>
  (["primary", "secondary", "accent"] as const).some((key) => brandColors.value[key] !== savedBrandColors.value[key])
);
const hasBrandMediaChanges = computed(() =>
  brandMedia.value.faviconUrl !== savedBrandMedia.value.faviconUrl
  || brandMedia.value.ogImageUrl !== savedBrandMedia.value.ogImageUrl
);

function toEditableBrandColor(key: keyof typeof defaultBrandColors, value: string | undefined): string {
  if (!value || value === defaultBrandColors[key].tokenValue) {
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
    brandName.value = settings.seoMeta.title || "ClinicOS";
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
    pageMessage.value = error instanceof Error ? error.message : "Không tải được Brand & Logo settings.";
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
  publishStatusMessage.value = `Đang publish v${builderPublishDialog.version} qua Website CMS...`;

  try {
    const confirmation = await confirmBrandPublish(websiteSettingsClient);
    publishStatusMessage.value = confirmation.statusMessage;
  } catch (error) {
    publishStatusMessage.value = error instanceof Error ? error.message : "Không publish được Website CMS.";
  }
}

async function refreshConflictSettings() {
  await loadSettings();
  conflictAuditMessage.value = createBrandRefreshStatusMessage(
    builderConflictState.sectionName,
    currentSettings.value?.updatedAt ?? ""
  );
}

function recordConflictAudit(action: "override") {
  const actionLabel = "Override";
  const intent = "giữ thay đổi local của người dùng hiện tại";

  conflictAuditMessage.value =
    `Audit local: ${actionLabel} conflict section ${builderConflictState.sectionName} để ${intent}. Chưa có override/version API an toàn.`;
}

function resolveBrandActionSurface(action: string): string {
  if (action.includes("font")) {
    return "Typography";
  }

  if (action.includes("Preview")) {
    return "Live preview homepage";
  }

  return "Brand media";
}

function recordBrandAction(action: string) {
  brandActionDraft.value = {
    action,
    surface: resolveBrandActionSurface(action),
    currentBrandName: brandName.value,
    currentClinicName: clinicDisplayName.value,
    statusMessage:
      `${action}: draft thao tác local; chưa gọi Website CMS brand/media/typography API, upload provider hay persistence.`
  };
  brandActionStatus.value = brandActionDraft.value.statusMessage;
}

function openLogoFilePicker() {
  logoFileInput.value?.click();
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
    logoUploadError.value = "Chưa tải được cấu hình Website CMS hiện tại.";
    return;
  }

  uploadingLogo.value = true;
  logoUploadError.value = "";
  brandActionStatus.value = `Đang upload ${file.name} vào Website CMS.`;

  try {
    const uploaded = await websiteSettingsClient.uploadLogo(file);
    const snapshot = await websiteSettingsClient.saveWebsiteSettings(
      buildLogoSettingsPayload(currentSettings.value, uploaded.logoUrl)
    );

    currentSettings.value = snapshot.settings;
    currentLogoUrl.value = snapshot.settings.logoUrl;
    brandActionStatus.value =
      `${uploaded.storedFileName} đã upload và lưu logoUrl ${uploaded.logoUrl} vào Website CMS settings.`;
  } catch (error) {
    logoUploadError.value = error instanceof Error ? error.message : "Không upload được logo.";
    brandActionStatus.value = "";
  } finally {
    uploadingLogo.value = false;
  }
}

async function saveBrandColors() {
  if (!currentSettings.value) {
    brandActionStatus.value = "Chưa tải được cấu hình Website CMS hiện tại.";
    return;
  }

  savingBrandColors.value = true;
  brandActionStatus.value = "Đang lưu Brand colors vào Website CMS settings.";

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
    brandActionStatus.value = "Đã lưu Brand colors vào Website CMS settings.";
  } catch (error) {
    brandActionStatus.value = error instanceof Error ? error.message : "Không lưu được Brand colors.";
  } finally {
    savingBrandColors.value = false;
  }
}

async function saveBrandMedia() {
  if (!currentSettings.value) {
    brandActionStatus.value = "Chưa tải được cấu hình Website CMS hiện tại.";
    return;
  }

  savingBrandMedia.value = true;
  brandActionStatus.value = "Đang lưu favicon và OG image vào Website CMS settings.";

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
    brandActionStatus.value = "Đã lưu favicon và OG image vào Website CMS settings.";
  } catch (error) {
    brandActionStatus.value = error instanceof Error ? error.message : "Không lưu được favicon hoặc OG image.";
  } finally {
    savingBrandMedia.value = false;
  }
}
</script>

<template>
  <section class="brand-logo-page" aria-labelledby="brand-logo-title">
    <StatePanel
      v-if="pageState === 'loading'"
      title="Đang tải Brand & Logo"
      description="Clinic Admin đang đọc cấu hình nhận diện từ Website CMS client."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được Brand & Logo"
      :description="pageMessage ?? 'Kiểm tra tenant context hoặc API gateway rồi thử lại.'"
      tone="danger"
    />

    <template v-else>
      <section class="builder-conflict-banner" aria-label="Website Builder conflict state">
        <span class="builder-conflict-banner__icon" aria-hidden="true">!</span>
        <div>
          <strong>
            {{ builderConflictState.editorName }} đã sửa section {{ builderConflictState.sectionName }}
            {{ builderConflictState.editedAgo }}
          </strong>
          <p>{{ builderConflictState.message }}</p>
        </div>
        <button type="button" @click="refreshConflictSettings">Refresh</button>
        <button type="button" class="builder-conflict-banner__override" @click="recordConflictAudit('override')">
          Override
        </button>
        <p v-if="conflictAuditMessage" class="builder-conflict-banner__audit" role="status" aria-live="polite">
          {{ conflictAuditMessage }}
        </p>
      </section>

      <header class="builder-publish-toolbar">
        <p v-if="publishStatusMessage" role="status">{{ publishStatusMessage }}</p>
        <span v-else>Draft v{{ builderPublishDialog.version }} có thay đổi chưa publish.</span>
        <button type="button" @click="openPublishDialog">Xuất bản v{{ builderPublishDialog.version }}</button>
      </header>

      <div class="settings-stack">
        <section class="v3-panel logo-panel" aria-labelledby="brand-logo-title">
          <h2 id="brand-logo-title">Logo</h2>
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
                @click="asset.tone === 'light' ? openLogoFilePicker() : recordBrandAction(asset.label)"
              >
                <span v-if="asset.tone === 'favicon'" class="favicon-mark" aria-hidden="true"></span>
                <span v-else-if="asset.tone === 'upload'" class="upload-mark" aria-hidden="true">📤</span>
                <strong v-else>{{ asset.tone === 'light' && uploadingLogo ? "Uploading..." : brandName }}</strong>
                <small v-if="asset.tone === 'light'">{{ currentLogoUrl ?? "Upload PNG/JPG/WebP" }}</small>
                <small v-else-if="asset.tone === 'upload'">Drop file or click to upload</small>
              </button>
              <p>{{ asset.helper }}</p>
            </article>
          </div>
          <div class="brand-media-form" aria-label="Brand media URLs">
            <label>
              <span>Favicon URL</span>
              <input
                v-model="brandMedia.faviconUrl"
                type="url"
                placeholder="/assets/tenants/.../favicon.png"
              />
            </label>
            <label>
              <span>OG image URL</span>
              <input
                v-model="brandMedia.ogImageUrl"
                type="url"
                placeholder="/assets/tenants/.../og-image.jpg"
              />
            </label>
            <button
              type="button"
              :disabled="!hasBrandMediaChanges || savingBrandMedia"
              @click="saveBrandMedia"
            >
              {{ savingBrandMedia ? "Saving..." : "Save media URLs" }}
            </button>
          </div>
          <p v-if="logoUploadError" class="brand-upload-error" role="alert">{{ logoUploadError }}</p>
        </section>

        <section class="v3-panel colors-panel" aria-labelledby="brand-colors-title">
          <div class="panel-heading">
            <h2 id="brand-colors-title">Brand colors</h2>
            <button
              type="button"
              :disabled="!hasBrandColorChanges || savingBrandColors"
              @click="saveBrandColors"
            >
              {{ savingBrandColors ? "Saving..." : "Save colors" }}
            </button>
          </div>
          <div class="color-grid">
            <article v-for="color in colorCards" :key="color.label" class="color-card">
              <h3>{{ color.label }}</h3>
              <label class="color-button">
                <span class="color-swatch" :style="{ backgroundColor: color.value }" aria-hidden="true"></span>
                <span>
                  <strong>{{ color.displayValue }}</strong>
                  <small>Click để chọn màu</small>
                </span>
                <input
                  v-model="brandColors[color.key]"
                  type="color"
                  :aria-label="`${color.label} color`"
                />
              </label>
            </article>
          </div>
        </section>

        <section class="v3-panel typography-panel" aria-labelledby="typography-title">
          <h2 id="typography-title">Typography</h2>
          <div class="font-grid">
            <label>
              <span>Heading font</span>
              <button type="button" @click="recordBrandAction('Heading font')">Inter — Bold <b aria-hidden="true">▾</b></button>
            </label>
            <label>
              <span>Body font</span>
              <button type="button" @click="recordBrandAction('Body font')">Inter — Regular <b aria-hidden="true">▾</b></button>
            </label>
          </div>
          <div class="sample-box">
            <strong>Welcome to ClinicOS</strong>
            <p>Phòng khám đa khoa hiện đại — đặt lịch dễ dàng, chăm sóc tận tâm.</p>
          </div>
        </section>

        <p v-if="brandActionStatus" class="brand-action-status" role="status" aria-live="polite">
          {{ brandActionStatus }}
        </p>

        <section v-if="brandActionDraft" class="brand-action-draft-card" aria-labelledby="brand-action-draft-title">
          <p>Local brand action</p>
          <h2 id="brand-action-draft-title">{{ brandActionDraft.action }}</h2>
          <span>{{ brandActionDraft.surface }} · {{ brandActionDraft.currentBrandName }}</span>
          <small>{{ brandActionDraft.currentClinicName }}</small>
          <strong>{{ brandActionDraft.statusMessage }}</strong>
        </section>
      </div>

      <aside class="preview-panel" aria-label="Live preview homepage">
        <header>
          <span aria-hidden="true">📱</span>
          <strong>Live preview homepage</strong>
          <button type="button" aria-label="Refresh preview" @click="recordBrandAction('Refresh preview')">🔄</button>
        </header>
        <div class="mobile-preview">
          <div class="preview-nav">
            <span class="preview-logo" aria-hidden="true"></span>
            <strong>{{ brandName }}</strong>
            <button type="button" @click="recordBrandAction('Preview nav CTA')">Đặt lịch</button>
          </div>
          <section class="preview-hero">
            <h3>Chăm sóc sức khỏe tận tâm</h3>
            <p>{{ clinicDisplayName }}</p>
            <button type="button" @click="recordBrandAction('Preview hero CTA')">Đặt lịch ngay →</button>
          </section>
          <div class="preview-services">
            <article v-for="index in 3" :key="index">
              <span aria-hidden="true"></span>
              <strong>Service</strong>
              <small>Từ 350K</small>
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
  grid-template-columns: minmax(0, 700px) 420px;
  align-items: start;
  gap: 24px;
}

.builder-conflict-banner,
.builder-publish-toolbar {
  grid-column: 1 / -1;
}

.builder-conflict-banner {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 16px;
  border: 1px solid var(--color-status-warning);
  border-radius: 12px;
  padding: 16px 20px;
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.builder-conflict-banner__audit {
  grid-column: 2 / -1;
  border-top: 1px solid color-mix(in srgb, var(--color-status-warning) 30%, transparent);
  padding-top: 10px;
  color: var(--color-text-secondary);
}

.builder-conflict-banner__icon {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-status-warning) 20%, var(--color-surface-elevated));
  color: var(--color-status-warning);
  font-size: 18px;
  font-weight: 900;
}

.builder-conflict-banner div {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.builder-conflict-banner strong,
.builder-conflict-banner p,
.builder-publish-toolbar p,
.builder-publish-toolbar span {
  margin: 0;
}

.builder-conflict-banner strong {
  color: var(--color-status-warning);
  font-size: 14px;
  line-height: 20px;
}

.builder-conflict-banner p {
  color: var(--color-status-warning);
  font-size: 12px;
  line-height: 18px;
}

.builder-conflict-banner button,
.builder-publish-toolbar button {
  min-height: 36px;
  border-radius: 10px;
  padding: 0 14px;
  font-size: 13px;
  font-weight: 800;
  white-space: nowrap;
}

.builder-conflict-banner button {
  border: 1px solid var(--color-status-warning);
  background: var(--color-surface-elevated);
  color: var(--color-status-warning);
}

.builder-conflict-banner button.builder-conflict-banner__override {
  border-color: transparent;
  background: var(--color-status-warning);
  color: var(--color-on-brand);
}

.builder-publish-toolbar {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 12px 16px;
  background: var(--color-surface-elevated);
}

.builder-publish-toolbar p,
.builder-publish-toolbar span {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.builder-publish-toolbar button {
  border: 0;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.settings-stack {
  min-width: 0;
  display: grid;
  gap: 20px;
}

.v3-panel,
.preview-panel {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  overflow: hidden;
}

.v3-panel {
  display: grid;
  gap: 16px;
  padding: 24px 28px;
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
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.panel-heading {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.panel-heading button {
  min-height: 32px;
  border: 1px solid var(--color-border-strong);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
}

.panel-heading button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.asset-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 12px;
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
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 700;
  line-height: 15px;
}

.brand-media-form input {
  min-width: 0;
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 13px;
}

.brand-media-form button {
  min-height: 40px;
  border: 1px solid var(--color-border-strong);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
}

.brand-media-form button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.asset-card {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.asset-card h3,
.color-card h3,
.font-grid span {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 15px;
  font-weight: 700;
}

.asset-dropzone {
  width: 100%;
  height: 90px;
  display: grid;
  place-items: center;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.asset-dropzone[data-tone="dark"] {
  background: var(--color-admin-sidebar);
  color: var(--color-on-brand);
}

.asset-dropzone[data-tone="upload"] {
  border-style: dashed;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
}

.asset-dropzone strong {
  font-size: 16px;
  line-height: 20px;
}

.asset-dropzone:disabled {
  cursor: wait;
  opacity: 0.7;
}

.asset-dropzone small {
  max-width: 100%;
  overflow-wrap: anywhere;
  color: var(--color-text-muted);
  font-size: 11px;
  line-height: 13px;
}

.asset-card p {
  color: var(--color-text-muted);
  font-size: 10px;
  line-height: 12px;
}

.favicon-mark {
  width: 32px;
  height: 32px;
  border-radius: 4px;
  background: var(--color-brand-primary);
}

.upload-mark {
  font-size: 22px;
  line-height: 24px;
}

.color-grid,
.font-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.color-card,
.font-grid label {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.color-button {
  min-width: 0;
  width: 100%;
  min-height: 56px;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 8px 12px 8px 8px;
  background: var(--color-surface-muted);
  text-align: left;
  cursor: pointer;
}

.color-swatch {
  width: 40px;
  height: 40px;
  flex: 0 0 auto;
  border-radius: 6px;
}

.color-button span:last-child {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.color-button strong {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 16px;
}

.color-button small {
  color: var(--color-text-muted);
  font-size: 10px;
  line-height: 12px;
}

.color-button input {
  width: 34px;
  min-height: 34px;
  margin-left: auto;
  border: 0;
  border-radius: 6px;
  padding: 0;
  background: transparent;
  cursor: pointer;
}

.font-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.font-grid button {
  min-height: 40px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 14px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 13px;
}

.font-grid b {
  color: var(--color-text-muted);
  font-weight: 400;
}

.sample-box {
  display: grid;
  gap: 8px;
  border-radius: var(--radius-input);
  padding: 16px 20px;
  background: var(--color-surface-muted);
}

.brand-action-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.brand-action-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.brand-action-draft-card p,
.brand-action-draft-card h2,
.brand-action-draft-card span,
.brand-action-draft-card small,
.brand-action-draft-card strong {
  margin: 0;
}

.brand-action-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.brand-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
}

.brand-action-draft-card span,
.brand-action-draft-card small,
.brand-action-draft-card strong {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.brand-action-draft-card strong {
  color: var(--color-text-primary);
}

.brand-upload-error {
  margin: 0;
  border: 1px solid var(--color-status-danger);
  border-radius: 8px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-danger) 8%, var(--color-surface-elevated));
  color: var(--color-status-danger);
  font-size: 12px;
  font-weight: 750;
  line-height: 18px;
}

.sr-only {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip: rect(0, 0, 0, 0);
  white-space: nowrap;
}

.sample-box strong {
  color: var(--color-text-primary);
  font-size: 28px;
  line-height: 34px;
}

.sample-box p {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 22px;
}

.preview-panel {
  height: min(924px, calc(100vh - 176px));
  min-height: 560px;
  display: grid;
  grid-template-rows: 124px minmax(0, 1fr);
}

.preview-panel header {
  display: flex;
  align-items: center;
  gap: 8px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 16px;
  background: var(--color-surface-muted);
}

.preview-panel header strong {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 15px;
}

.preview-panel header button {
  margin-left: auto;
  border: 0;
  background: transparent;
  font-size: 12px;
}

.mobile-preview {
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 16px;
  background: var(--color-surface-page);
}

.preview-nav {
  min-height: 116px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 8px 12px;
  background: var(--color-surface-elevated);
}

.preview-logo {
  width: 20px;
  height: 20px;
  border-radius: 4px;
  background: var(--color-brand-primary);
}

.preview-nav strong {
  color: var(--color-text-primary);
  font-size: 11px;
}

.preview-nav button,
.preview-hero button {
  margin-left: auto;
  border: 0;
  border-radius: 4px;
  padding: 4px 8px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 9px;
  font-weight: 700;
}

.preview-hero {
  display: grid;
  justify-items: start;
  gap: 8px;
  border-radius: 8px;
  padding: 20px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
}

.preview-hero h3 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.preview-hero p {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
}

.preview-hero button {
  margin-left: 0;
  border-radius: 6px;
  padding: 6px 10px;
  background: var(--color-brand-secondary);
  color: var(--color-text-primary);
  font-size: 10px;
}

.preview-services {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 6px;
}

.preview-services article {
  min-width: 0;
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 8px;
  background: var(--color-surface-elevated);
}

.preview-services span {
  width: 20px;
  height: 20px;
  border-radius: 4px;
  background: var(--color-brand-accent);
}

.preview-services strong {
  color: var(--color-text-primary);
  font-size: 9px;
  line-height: 11px;
}

.preview-services small {
  color: var(--color-text-secondary);
  font-size: 8px;
  line-height: 10px;
}

@media (max-width: 1180px) {
  .brand-logo-page {
    grid-template-columns: 1fr;
  }

  .preview-panel {
    height: auto;
  }
}

@media (max-width: 760px) {
  .builder-conflict-banner,
  .builder-publish-toolbar {
    align-items: stretch;
    grid-template-columns: 1fr;
  }

  .builder-conflict-banner button,
  .builder-publish-toolbar button {
    width: 100%;
  }

  .builder-publish-toolbar {
    flex-direction: column;
  }

  .asset-grid,
  .brand-media-form,
  .color-grid,
  .font-grid {
    grid-template-columns: 1fr;
  }

  .v3-panel {
    padding: 20px;
  }

  .sample-box strong {
    font-size: 22px;
    line-height: 28px;
  }
}
</style>
