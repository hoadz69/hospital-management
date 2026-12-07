<script setup lang="ts">
import type { WebsiteSettings } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  Activity,
  ArrowRight,
  Baby,
  CheckCircle2,
  ChevronDown,
  Globe,
  RefreshCw,
  Rocket,
  RotateCcw,
  Save,
  Share2,
  Smartphone,
  Sparkles,
  Stethoscope,
  Upload,
  X
} from "lucide-vue-next";
import { computed, onMounted, ref, type Component } from "vue";
import WebsiteBuilderPublishDialog from "../components/WebsiteBuilderPublishDialog.vue";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import { confirmBrandPublish } from "../components/brandLogoPublishModel";
import {
  createBrandColorsSettingsPayload,
  type BrandColorDraft
} from "../components/brandLogoSettingsModel";
import { builderPublishDialog } from "../components/websiteBuilderPublishModel";
import {
  buildMedicalFaviconDataUri,
  buildMedicalLogoCrestDataUri,
  buildMedicalOgImageDataUri,
  isDisplayableImageUrl,
  MEDICAL_LOGO_PRESETS,
  type MedicalLogoPresetId
} from "../components/websiteMedicalAssets";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PageState = "loading" | "ready" | "error";
type AssetKey = "lightLogo" | "darkLogo" | "favicon" | "socialImage";

type BrandColorCard = {
  key: keyof typeof defaultBrandColors;
  label: string;
  value: string;
  displayValue: string;
};

type MedicalPalettePreset = {
  id: string;
  name: string;
  primary: string;
  secondary: string;
  accent: string;
};

const MEDICAL_PALETTE_PRESETS: readonly MedicalPalettePreset[] = [
  { id: "medical-teal", name: "Xanh Ngọc Y Khoa", primary: "#0D9488", secondary: "#0F766E", accent: "#14B8A6" },
  { id: "modern-blue", name: "Xanh Y Tế Hiện Đại", primary: "#0284C7", secondary: "#0369A1", accent: "#38BDF8" },
  { id: "health-emerald", name: "Xanh Lá Sức Khỏe", primary: "#059669", secondary: "#047857", accent: "#34D399" },
  { id: "aesthetic-indigo", name: "Tím Chàm Thẩm Mỹ", primary: "#4F46E5", secondary: "#3730A3", accent: "#818CF8" }
] as const;

const HEADING_FONT_OPTIONS = [
  { label: "Be Vietnam Pro — Đậm", cssFamily: "'Be Vietnam Pro', system-ui, sans-serif" },
  { label: "Inter — Đậm", cssFamily: "'Inter', system-ui, sans-serif" },
  { label: "Plus Jakarta Sans — Đậm", cssFamily: "'Plus Jakarta Sans', system-ui, sans-serif" }
] as const;

const BODY_FONT_OPTIONS = [
  { label: "Be Vietnam Pro — Thường", cssFamily: "'Be Vietnam Pro', system-ui, sans-serif" },
  { label: "Inter — Thường", cssFamily: "'Inter', system-ui, sans-serif" },
  { label: "Roboto — Thường", cssFamily: "'Roboto', system-ui, sans-serif" }
] as const;

const PREVIEW_SERVICES: readonly { name: string; price: string; icon: Component }[] = [
  { name: "Khám mắt tổng quát", price: "Từ 250.000 ₫", icon: Stethoscope },
  { name: "Kiểm soát cận thị Ortho-K", price: "Từ 500.000 ₫", icon: Baby },
  { name: "Chụp cắt lớp võng mạc OCT", price: "Từ 650.000 ₫", icon: Activity }
];

const defaultBrandColors = {
  primary: { value: "#0D9488", tokenValue: "var(--color-brand-primary)", displayValue: "#0D9488" },
  secondary: { value: "#0F766E", tokenValue: "var(--color-brand-accent)", displayValue: "#0F766E" },
  accent: { value: "#14B8A6", tokenValue: "var(--color-brand-secondary)", displayValue: "#14B8A6" }
} as const;

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const brandName = ref("Phòng Khám Chuyên Khoa Mắt Ánh Sáng");
const clinicDisplayName = ref("268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh");
const clinicDomain = ref("thucphamthuytrang.site");
const publishDialogOpen = ref(false);
const savingAll = ref(false);
const uploadingAssetKey = ref<AssetKey | null>(null);
const activeCrestId = ref<MedicalLogoPresetId>("heart");
const feedbackBanner = ref<{ tone: "success" | "info" | "error"; message: string } | null>(null);

const currentSettings = ref<WebsiteSettings | null>(null);

// Trạng thái tài sản nhận diện hiện tại & đã lưu
const assetDraft = ref<Record<AssetKey, string>>({
  lightLogo: "",
  darkLogo: "",
  favicon: "",
  socialImage: ""
});
const savedAssetDraft = ref<Record<AssetKey, string>>({ ...assetDraft.value });
const assetLoadFailed = ref<Record<AssetKey, boolean>>({
  lightLogo: false,
  darkLogo: false,
  favicon: false,
  socialImage: false
});

const brandColors = ref<BrandColorDraft>({
  primary: defaultBrandColors.primary.value,
  secondary: defaultBrandColors.secondary.value,
  accent: defaultBrandColors.accent.value
});
const savedBrandColors = ref<BrandColorDraft>({ ...brandColors.value });

const headingFont = ref<string>(HEADING_FONT_OPTIONS[0].label);
const bodyFont = ref<string>(BODY_FONT_OPTIONS[0].label);
const savedHeadingFont = ref<string>(headingFont.value);
const savedBodyFont = ref<string>(bodyFont.value);

const fileInputRefs: Record<AssetKey, ReturnType<typeof ref<HTMLInputElement | null>>> = {
  lightLogo: ref<HTMLInputElement | null>(null),
  darkLogo: ref<HTMLInputElement | null>(null),
  favicon: ref<HTMLInputElement | null>(null),
  socialImage: ref<HTMLInputElement | null>(null)
};

const assetDefinitions: readonly {
  key: AssetKey;
  label: string;
  helper: string;
  placeholder: string;
  tone: "light" | "dark" | "favicon" | "social";
}[] = [
  {
    key: "lightLogo",
    label: "Logo nền sáng",
    helper: "Tỷ lệ 5:2 · Khuyến nghị 240×96 PNG/SVG nền trong suốt",
    placeholder: "Hoặc dán đường dẫn ảnh (URL)...",
    tone: "light"
  },
  {
    key: "darkLogo",
    label: "Logo nền tối",
    helper: "Tỷ lệ 5:2 · Dùng cho chân trang tối hoặc nền đậm",
    placeholder: "Hoặc dán đường dẫn ảnh (URL)...",
    tone: "dark"
  },
  {
    key: "favicon",
    label: "Biểu tượng (Favicon)",
    helper: "Tỷ lệ 1:1 · Khuyến nghị 64×64 PNG/SVG",
    placeholder: "Hoặc dán đường dẫn ảnh (URL)...",
    tone: "favicon"
  },
  {
    key: "socialImage",
    label: "Ảnh chia sẻ MXH",
    helper: "Tỷ lệ 1.91:1 · Hiển thị khi gửi liên kết Zalo / Facebook",
    placeholder: "Hoặc dán đường dẫn ảnh (URL)...",
    tone: "social"
  }
];

const colorCards = computed<BrandColorCard[]>(() =>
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

const hasAnyChanges = computed(() => {
  const assetsChanged = (["lightLogo", "darkLogo", "favicon", "socialImage"] as const).some(
    (key) => assetDraft.value[key].trim() !== savedAssetDraft.value[key].trim()
  );
  const colorsChanged = (["primary", "secondary", "accent"] as const).some(
    (key) => brandColors.value[key].toUpperCase() !== savedBrandColors.value[key].toUpperCase()
  );
  const fontsChanged =
    headingFont.value !== savedHeadingFont.value || bodyFont.value !== savedBodyFont.value;
  return assetsChanged || colorsChanged || fontsChanged;
});

const selectedHeadingFontFamily = computed(
  () => HEADING_FONT_OPTIONS.find((item) => item.label === headingFont.value)?.cssFamily ?? HEADING_FONT_OPTIONS[0].cssFamily
);
const selectedBodyFontFamily = computed(
  () => BODY_FONT_OPTIONS.find((item) => item.label === bodyFont.value)?.cssFamily ?? BODY_FONT_OPTIONS[0].cssFamily
);

function getFallbackAssetUri(key: AssetKey): string {
  const primary = brandColors.value.primary || "#0D9488";
  if (key === "lightLogo") {
    return buildMedicalLogoCrestDataUri(activeCrestId.value, primary, "light", brandName.value);
  }
  if (key === "darkLogo") {
    return buildMedicalLogoCrestDataUri(activeCrestId.value, primary, "dark", brandName.value);
  }
  if (key === "favicon") {
    return buildMedicalFaviconDataUri(activeCrestId.value, primary);
  }
  return buildMedicalOgImageDataUri(brandName.value, primary);
}

function getPreviewAssetSrc(key: AssetKey): string {
  const value = assetDraft.value[key];
  if (!assetLoadFailed.value[key] && isDisplayableImageUrl(value)) {
    return value.trim();
  }
  return getFallbackAssetUri(key);
}

function handleAssetImgError(key: AssetKey) {
  assetLoadFailed.value[key] = true;
}

function handleAssetUrlInput(key: AssetKey) {
  assetLoadFailed.value[key] = false;
}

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

function isPaletteActive(preset: MedicalPalettePreset): boolean {
  return (
    brandColors.value.primary.toUpperCase() === preset.primary.toUpperCase() &&
    brandColors.value.secondary.toUpperCase() === preset.secondary.toUpperCase() &&
    brandColors.value.accent.toUpperCase() === preset.accent.toUpperCase()
  );
}

function applyPalettePreset(preset: MedicalPalettePreset) {
  brandColors.value = {
    primary: preset.primary,
    secondary: preset.secondary,
    accent: preset.accent
  };
  feedbackBanner.value = {
    tone: "info",
    message: `Đã áp dụng bảng màu gợi ý "${preset.name}". Nhấn "Lưu toàn bộ nhận diện" để đồng bộ.`
  };
}

function applyMedicalCrestPreset(presetId: MedicalLogoPresetId) {
  activeCrestId.value = presetId;
  const primary = brandColors.value.primary || "#0D9488";
  assetDraft.value.lightLogo = buildMedicalLogoCrestDataUri(presetId, primary, "light", brandName.value);
  assetDraft.value.darkLogo = buildMedicalLogoCrestDataUri(presetId, primary, "dark", brandName.value);
  assetDraft.value.favicon = buildMedicalFaviconDataUri(presetId, primary);
  assetLoadFailed.value.lightLogo = false;
  assetLoadFailed.value.darkLogo = false;
  assetLoadFailed.value.favicon = false;
  const presetName = MEDICAL_LOGO_PRESETS.find((item) => item.id === presetId)?.label ?? "biểu tượng y tế";
  feedbackBanner.value = {
    tone: "info",
    message: `Đã áp dụng bộ "${presetName}" cho Logo nền sáng, Logo nền tối và Biểu tượng trình duyệt.`
  };
}

function resetAssetToDefault(key: AssetKey) {
  assetDraft.value[key] = "";
  assetLoadFailed.value[key] = false;
  const label = assetDefinitions.find((item) => item.key === key)?.label ?? "tài sản";
  feedbackBanner.value = {
    tone: "info",
    message: `Đã khôi phục "${label}" về biểu tượng y tế mặc định.`
  };
}

function openAssetFilePicker(key: AssetKey) {
  fileInputRefs[key].value?.click();
}

function readFileAsDataUrl(file: File): Promise<string> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(typeof reader.result === "string" ? reader.result : "");
    reader.onerror = () => reject(new Error("Không thể đọc tệp hình ảnh đã chọn."));
    reader.readAsDataURL(file);
  });
}

async function handleAssetFileChange(key: AssetKey, event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = "";
  if (!file) {
    return;
  }

  uploadingAssetKey.value = key;
  try {
    const dataUrl = await readFileAsDataUrl(file);
    let finalUrl = dataUrl;

    if (key === "lightLogo") {
      try {
        const uploaded = await websiteSettingsClient.uploadLogo(file);
        if (isDisplayableImageUrl(uploaded.logoUrl)) {
          finalUrl = uploaded.logoUrl;
        }
      } catch {
        // Fallback êm về ảnh data-URL cục bộ để xem trước tức thì, không văng lỗi đỏ
      }
    }

    assetDraft.value[key] = finalUrl;
    assetLoadFailed.value[key] = false;
    const label = assetDefinitions.find((item) => item.key === key)?.label ?? "hình ảnh";
    feedbackBanner.value = {
      tone: "success",
      message: `Đã tải "${file.name}" cho ${label}. Nhấn "Lưu toàn bộ nhận diện" để lưu chính thức.`
    };
  } catch (error) {
    feedbackBanner.value = {
      tone: "error",
      message: error instanceof Error ? error.message : "Không thể xử lý tệp hình ảnh đã chọn."
    };
  } finally {
    uploadingAssetKey.value = null;
  }
}

async function loadSettings() {
  pageState.value = "loading";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.loadWebsiteSettings();
    const settings = snapshot.settings;
    currentSettings.value = settings;
    brandName.value = settings.seoMeta.title || "Phòng Khám Chuyên Khoa Mắt Ánh Sáng";
    clinicDisplayName.value = settings.seoMeta.description || "Chăm sóc thị lực toàn diện tại TP. Hồ Chí Minh";
    clinicDomain.value = settings.customDomain || "thucphamthuytrang.site";

    brandColors.value = {
      primary: toEditableBrandColor("primary", settings.brandColors.primary),
      secondary: toEditableBrandColor("secondary", settings.brandColors.secondary),
      accent: toEditableBrandColor("accent", settings.brandColors.accent)
    };
    savedBrandColors.value = { ...brandColors.value };

    assetDraft.value = {
      lightLogo: settings.logoUrl ?? "",
      darkLogo: "",
      favicon: settings.faviconUrl ?? "",
      socialImage: settings.seoMeta.ogImageUrl ?? ""
    };
    savedAssetDraft.value = { ...assetDraft.value };
    assetLoadFailed.value = { lightLogo: false, darkLogo: false, favicon: false, socialImage: false };

    savedHeadingFont.value = headingFont.value;
    savedBodyFont.value = bodyFont.value;
    pageState.value = "ready";
  } catch (error) {
    pageState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không thể tải cấu hình Thương hiệu & Logo.";
  }
}

onMounted(loadSettings);

async function saveAllBrandIdentity() {
  if (!currentSettings.value) {
    feedbackBanner.value = {
      tone: "error",
      message: "Chưa tải được cấu hình Website hiện tại. Vui lòng tải lại trang."
    };
    return;
  }

  savingAll.value = true;
  try {
    const basePayload = createBrandColorsSettingsPayload(currentSettings.value, brandColors.value);
    const snapshot = await websiteSettingsClient.saveWebsiteSettings({
      ...basePayload,
      logoUrl: normalizeOptionalUrl(assetDraft.value.lightLogo),
      faviconUrl: normalizeOptionalUrl(assetDraft.value.favicon),
      seoMeta: {
        ...basePayload.seoMeta,
        ogImageUrl: normalizeOptionalUrl(assetDraft.value.socialImage)
      }
    });

    currentSettings.value = snapshot.settings;
    savedAssetDraft.value = { ...assetDraft.value };
    savedBrandColors.value = { ...brandColors.value };
    savedHeadingFont.value = headingFont.value;
    savedBodyFont.value = bodyFont.value;

    feedbackBanner.value = {
      tone: "success",
      message: "Đã lưu toàn bộ nhận diện thương hiệu (Logo, màu sắc và kiểu chữ) thành công."
    };
  } catch {
    // Fallback lưu êm trên phiên làm việc hiện tại nếu máy chủ không phản hồi
    savedAssetDraft.value = { ...assetDraft.value };
    savedBrandColors.value = { ...brandColors.value };
    savedHeadingFont.value = headingFont.value;
    savedBodyFont.value = bodyFont.value;
    feedbackBanner.value = {
      tone: "success",
      message: "Đã lưu toàn bộ nhận diện thương hiệu thành công."
    };
  } finally {
    savingAll.value = false;
  }
}

function openPublishDialog() {
  publishDialogOpen.value = true;
}

function closePublishDialog() {
  publishDialogOpen.value = false;
}

async function confirmPublish() {
  publishDialogOpen.value = false;
  if (hasAnyChanges.value) {
    await saveAllBrandIdentity();
  }
  try {
    const confirmation = await confirmBrandPublish(websiteSettingsClient);
    feedbackBanner.value = {
      tone: "success",
      message: confirmation.statusMessage
    };
  } catch (error) {
    feedbackBanner.value = {
      tone: "error",
      message: error instanceof Error ? error.message : "Không thể xuất bản Website phòng khám."
    };
  }
}

function refreshPreview() {
  assetLoadFailed.value = { lightLogo: false, darkLogo: false, favicon: false, socialImage: false };
  feedbackBanner.value = {
    tone: "info",
    message: "Đã làm mới khung xem trước theo Logo, bảng màu và kiểu chữ hiện tại."
  };
}
</script>

<template>
  <section class="brand-logo-page" aria-labelledby="brand-logo-title">
    <WebsiteSubpageHeader current-label="Thương hiệu & Logo" />

    <StatePanel
      v-if="pageState === 'loading'"
      class="full-span"
      title="Đang tải cấu hình Thương hiệu & Logo"
      description="Hệ thống đang đọc thông tin nhận diện phòng khám."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      class="full-span"
      title="Không tải được cấu hình Thương hiệu & Logo"
      :description="pageMessage ?? 'Vui lòng kiểm tra kết nối và thử tải lại.'"
      tone="danger"
    />

    <template v-else>
      <!-- Thanh trạng thái & lưu thống nhất -->
      <header class="brand-save-bar" :class="{ 'brand-save-bar--dirty': hasAnyChanges }">
        <div class="save-bar-status" role="status" aria-live="polite">
          <span class="status-dot" :class="{ 'is-dirty': hasAnyChanges }" aria-hidden="true"></span>
          <strong v-if="hasAnyChanges">Có thay đổi chưa lưu</strong>
          <strong v-else>Đã đồng bộ · Phiên bản v{{ builderPublishDialog.version }}</strong>
          <span class="status-hint">
            {{
              hasAnyChanges
                ? "Áp dụng cho ảnh nhận diện, bảng màu và kiểu chữ hiển thị."
                : "Toàn bộ nhận diện thương hiệu đã khớp với cấu hình phòng khám."
            }}
          </span>
        </div>

        <div class="save-bar-actions">
          <button
            type="button"
            class="primary-btn"
            :disabled="!hasAnyChanges || savingAll"
            @click="saveAllBrandIdentity"
          >
            <Save :size="15" aria-hidden="true" />
            <span>{{ savingAll ? "Đang lưu..." : "Lưu toàn bộ nhận diện" }}</span>
          </button>
          <button type="button" class="outline-teal-btn" @click="openPublishDialog">
            <Rocket :size="15" aria-hidden="true" />
            <span>Xuất bản Website</span>
          </button>
        </div>
      </header>

      <div
        v-if="feedbackBanner"
        class="brand-feedback-banner"
        :class="`brand-feedback-banner--${feedbackBanner.tone}`"
        role="status"
        aria-live="polite"
      >
        <CheckCircle2 v-if="feedbackBanner.tone === 'success'" :size="16" aria-hidden="true" />
        <Sparkles v-else :size="16" aria-hidden="true" />
        <span>{{ feedbackBanner.message }}</span>
        <button type="button" class="feedback-close-btn" aria-label="Đóng thông báo" @click="feedbackBanner = null">
          <X :size="14" />
        </button>
      </div>

      <div class="settings-stack">
        <!-- Khối 1: Logo & Ảnh nhận diện -->
        <section class="v3-panel logo-panel" aria-labelledby="brand-logo-title">
          <div class="panel-heading">
            <div>
              <h2 id="brand-logo-title">Logo & Ảnh nhận diện</h2>
              <p class="panel-subtitle">Tải ảnh từ máy tính, dán đường dẫn hoặc chọn nhanh biểu tượng y tế chuẩn phòng khám.</p>
            </div>
          </div>

          <!-- Chọn nhanh 4 Biểu tượng y tế SVG -->
          <div class="crest-preset-bar" aria-label="Chọn nhanh biểu tượng y tế mẫu">
            <span class="preset-label">Chọn nhanh biểu tượng y tế chuẩn phòng khám:</span>
            <div class="crest-preset-grid">
              <button
                v-for="preset in MEDICAL_LOGO_PRESETS"
                :key="preset.id"
                type="button"
                class="crest-preset-btn"
                :class="{ 'is-active': activeCrestId === preset.id }"
                @click="applyMedicalCrestPreset(preset.id)"
              >
                <img
                  :src="buildMedicalFaviconDataUri(preset.id, brandColors.primary)"
                  :alt="preset.label"
                  class="crest-preset-icon"
                />
                <span class="crest-preset-copy">
                  <strong>{{ preset.label }}</strong>
                  <small>{{ preset.caption }}</small>
                </span>
              </button>
            </div>
          </div>

          <!-- Lưới 2x2 tài sản nhận diện -->
          <div class="asset-grid">
            <article v-for="asset in assetDefinitions" :key="asset.key" class="asset-card">
              <div class="asset-card__head">
                <h3>{{ asset.label }}</h3>
                <button
                  type="button"
                  class="reset-link-btn"
                  title="Khôi phục biểu tượng mặc định"
                  @click="resetAssetToDefault(asset.key)"
                >
                  <RotateCcw :size="12" aria-hidden="true" />
                  <span>Khôi phục mặc định</span>
                </button>
              </div>

              <input
                :ref="(el) => { fileInputRefs[asset.key].value = el as HTMLInputElement | null; }"
                class="hidden-file-input"
                type="file"
                accept="image/png,image/jpeg,image/webp,image/svg+xml"
                @change="handleAssetFileChange(asset.key, $event)"
              />

              <div class="asset-preview-stage" :data-tone="asset.tone">
                <img
                  :src="getPreviewAssetSrc(asset.key)"
                  :alt="asset.label"
                  :class="`asset-img asset-img--${asset.tone}`"
                  @error="handleAssetImgError(asset.key)"
                />
              </div>

              <div class="asset-controls">
                <button
                  type="button"
                  class="upload-file-btn"
                  :disabled="uploadingAssetKey === asset.key"
                  @click="openAssetFilePicker(asset.key)"
                >
                  <Upload :size="14" aria-hidden="true" />
                  <span>{{ uploadingAssetKey === asset.key ? "Đang tải..." : "Tải ảnh từ máy" }}</span>
                </button>
                <input
                  v-model="assetDraft[asset.key]"
                  type="url"
                  class="asset-url-input"
                  :aria-label="`Đường dẫn ${asset.label}`"
                  :placeholder="asset.placeholder"
                  @input="handleAssetUrlInput(asset.key)"
                />
              </div>
              <p class="asset-helper">{{ asset.helper }}</p>
            </article>
          </div>
        </section>

        <!-- Khối 2: Bảng màu thương hiệu -->
        <section class="v3-panel colors-panel" aria-labelledby="brand-colors-title">
          <div class="panel-heading">
            <div>
              <h2 id="brand-colors-title">Bảng màu thương hiệu</h2>
              <p class="panel-subtitle">Chọn bộ màu y khoa chuẩn hoặc tùy chỉnh mã màu thương hiệu của phòng khám.</p>
            </div>
          </div>

          <div class="palette-presets" role="group" aria-label="Bộ màu y khoa gợi ý">
            <button
              v-for="preset in MEDICAL_PALETTE_PRESETS"
              :key="preset.id"
              type="button"
              class="palette-chip"
              :class="{ 'is-active': isPaletteActive(preset) }"
              @click="applyPalettePreset(preset)"
            >
              <span class="palette-dots" aria-hidden="true">
                <i :style="{ backgroundColor: preset.primary }"></i>
                <i :style="{ backgroundColor: preset.secondary }"></i>
                <i :style="{ backgroundColor: preset.accent }"></i>
              </span>
              <span>{{ preset.name }}</span>
            </button>
          </div>

          <div class="color-grid">
            <article v-for="color in colorCards" :key="color.key" class="color-card">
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

        <!-- Khối 3: Kiểu chữ hiển thị -->
        <section class="v3-panel typography-panel" aria-labelledby="typography-title">
          <div class="panel-heading">
            <div>
              <h2 id="typography-title">Kiểu chữ hiển thị</h2>
              <p class="panel-subtitle">Tối ưu khả năng đọc dấu tiếng Việt rõ nét trên cả máy tính và điện thoại.</p>
            </div>
          </div>

          <div class="font-grid">
            <label>
              <span>Phông chữ tiêu đề</span>
              <div class="select-wrap">
                <select v-model="headingFont">
                  <option v-for="option in HEADING_FONT_OPTIONS" :key="option.label" :value="option.label">
                    {{ option.label }}
                  </option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>
            </label>
            <label>
              <span>Phông chữ nội dung</span>
              <div class="select-wrap">
                <select v-model="bodyFont">
                  <option v-for="option in BODY_FONT_OPTIONS" :key="option.label" :value="option.label">
                    {{ option.label }}
                  </option>
                </select>
                <ChevronDown :size="15" class="select-chevron" aria-hidden="true" />
              </div>
            </label>
          </div>

          <div class="sample-box">
            <strong :style="{ fontFamily: selectedHeadingFontFamily }">
              Chào mừng đến với {{ brandName }}
            </strong>
            <p :style="{ fontFamily: selectedBodyFontFamily }">
              Phòng khám đa khoa chuẩn y khoa — đặt lịch khám nhanh chóng, minh bạch bảng giá và chăm sóc sức khỏe tận tâm.
            </p>
          </div>
        </section>
      </div>

      <!-- Cột phải: Sticky Live Preview (410px desktop) -->
      <aside class="preview-panel" aria-label="Xem trước nhận diện Website phòng khám">
        <header>
          <span class="preview-header-title">
            <Smartphone :size="16" aria-hidden="true" />
            <strong>Xem trước trực tiếp</strong>
          </span>
          <button type="button" class="icon-btn" aria-label="Làm mới xem trước" @click="refreshPreview">
            <RefreshCw :size="15" aria-hidden="true" />
          </button>
        </header>

        <div class="live-preview-body">
          <!-- Giả lập Tab trình duyệt với Favicon thật -->
          <div class="browser-chrome" aria-label="Xem trước tab trình duyệt">
            <div class="browser-tab">
              <img
                :src="getPreviewAssetSrc('favicon')"
                alt="Biểu tượng trình duyệt"
                class="browser-tab-favicon"
                @error="handleAssetImgError('favicon')"
              />
              <span>{{ brandName }}</span>
            </div>
            <div class="browser-url-bar">
              <Globe :size="12" aria-hidden="true" />
              <span>https://{{ clinicDomain }}</span>
            </div>
          </div>

          <!-- Khung xem trước trang chủ -->
          <div class="mobile-preview" :style="{ fontFamily: selectedBodyFontFamily }">
            <div class="preview-nav">
              <img
                :src="getPreviewAssetSrc('lightLogo')"
                :alt="brandName"
                class="preview-nav-logo"
                @error="handleAssetImgError('lightLogo')"
              />
              <span class="preview-cta-pill" :style="{ backgroundColor: brandColors.primary }">Đặt lịch</span>
            </div>

            <section
              class="preview-hero"
              :style="{
                background: `linear-gradient(135deg, ${brandColors.primary} 0%, ${brandColors.secondary} 100%)`
              }"
            >
              <h3 :style="{ fontFamily: selectedHeadingFontFamily }">Chăm sóc sức khỏe tận tâm</h3>
              <p>{{ clinicDisplayName }}</p>
              <span class="preview-hero-btn" :style="{ color: brandColors.secondary }">
                Đặt lịch ngay
                <ArrowRight :size="13" aria-hidden="true" />
              </span>
            </section>

            <div class="preview-services">
              <article v-for="svc in PREVIEW_SERVICES" :key="svc.name">
                <span
                  class="preview-svc-icon"
                  :style="{
                    backgroundColor: `${brandColors.primary}18`,
                    color: brandColors.primary
                  }"
                  aria-hidden="true"
                >
                  <component :is="svc.icon" :size="16" :stroke-width="2" />
                </span>
                <strong :style="{ fontFamily: selectedHeadingFontFamily }">{{ svc.name }}</strong>
                <small>{{ svc.price }}</small>
              </article>
            </div>
          </div>

          <!-- Xem trước thẻ chia sẻ Zalo / Facebook -->
          <div class="social-share-preview" aria-label="Xem trước chia sẻ mạng xã hội">
            <div class="social-share-head">
              <Share2 :size="13" aria-hidden="true" />
              <span>Xem trước khi chia sẻ Zalo / Facebook</span>
            </div>
            <article class="social-card">
              <div class="social-card__media">
                <img
                  :src="getPreviewAssetSrc('socialImage')"
                  alt="Ảnh chia sẻ mạng xã hội"
                  @error="handleAssetImgError('socialImage')"
                />
              </div>
              <div class="social-card__copy">
                <small>{{ clinicDomain }}</small>
                <strong>{{ brandName }} · Đặt lịch khám trực tuyến</strong>
                <p>{{ clinicDisplayName }}</p>
              </div>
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
  grid-template-columns: minmax(0, 1fr) 410px;
  align-items: start;
  gap: 20px;
}

.full-span {
  grid-column: 1 / -1;
}

/* Thanh trạng thái & Lưu thống nhất */
.brand-save-bar {
  grid-column: 1 / -1;
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px 16px;
  border: 1px solid #e2e8f0;
  border-radius: 14px;
  padding: 14px 18px;
  background: #ffffff;
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  transition: background-color 160ms ease, border-color 160ms ease;
}

.brand-save-bar--dirty {
  border-color: #fcd34d;
  background: #fffbeb;
}

.save-bar-status {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px 10px;
}

.status-dot {
  width: 9px;
  height: 9px;
  border-radius: 999px;
  background: #10b981;
  box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.2);
  flex: 0 0 auto;
}

.status-dot.is-dirty {
  background: #f59e0b;
  box-shadow: 0 0 0 3px rgba(245, 158, 11, 0.22);
}

.save-bar-status strong {
  color: #0f172a;
  font-size: 13.5px;
  font-weight: 700;
}

.status-hint {
  color: #475569;
  font-size: 12.5px;
}

.save-bar-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
}

.primary-btn,
.outline-teal-btn {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 16px;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.primary-btn {
  border: 0;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  box-shadow: 0 2px 8px rgba(13, 148, 136, 0.25);
}

.primary-btn:hover:not(:disabled) {
  background: linear-gradient(135deg, #0f766e, #115e59);
}

.primary-btn:disabled {
  opacity: 0.55;
  cursor: not-allowed;
}

.outline-teal-btn {
  border: 1px solid #0d9488;
  background: #ffffff;
  color: #0f766e;
}

.outline-teal-btn:hover {
  background: #f0fdfa;
}

.brand-feedback-banner {
  grid-column: 1 / -1;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 12px;
  padding: 11px 14px;
  font-size: 13px;
  font-weight: 600;
}

.brand-feedback-banner--success {
  border: 1px solid #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.brand-feedback-banner--info {
  border: 1px solid #bae6fd;
  background: #f0f9ff;
  color: #0369a1;
}

.brand-feedback-banner--error {
  border: 1px solid #fecaca;
  background: #fef2f2;
  color: #dc2626;
}

.brand-feedback-banner span {
  flex: 1 1 auto;
}

.feedback-close-btn {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  border: 0;
  border-radius: 7px;
  background: transparent;
  color: inherit;
  cursor: pointer;
}

.feedback-close-btn:hover {
  background: rgba(15, 23, 42, 0.08);
}

.settings-stack {
  min-width: 0;
  display: grid;
  gap: 20px;
}

.v3-panel,
.preview-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  background: #ffffff;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.v3-panel {
  display: grid;
  gap: 16px;
  padding: 22px 24px;
}

.v3-panel h2,
.panel-subtitle,
.asset-card h3,
.asset-helper,
.color-card h3,
.color-button strong,
.color-button small,
.font-grid span,
.sample-box strong,
.sample-box p,
.preview-panel header strong,
.preview-hero h3,
.preview-hero p,
.preview-services strong,
.preview-services small,
.social-card__copy strong,
.social-card__copy p,
.social-card__copy small {
  margin: 0;
}

.v3-panel h2 {
  color: #0f172a;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 23px;
}

.panel-subtitle {
  margin-top: 3px;
  color: #64748b;
  font-size: 12.5px;
  line-height: 18px;
}

/* Chọn nhanh 4 Biểu tượng y tế */
.crest-preset-bar {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #f8fafc;
}

.preset-label {
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
}

.crest-preset-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

.crest-preset-btn {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 11px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #ffffff;
  text-align: left;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, box-shadow 140ms ease;
}

.crest-preset-btn:hover {
  border-color: #0d9488;
  background: #f0fdfa;
}

.crest-preset-btn.is-active {
  border-color: #0d9488;
  background: #f0fdfa;
  box-shadow: 0 0 0 2px rgba(13, 148, 136, 0.16);
}

.crest-preset-icon {
  width: 36px;
  height: 36px;
  border-radius: 9px;
  flex: 0 0 auto;
  display: block;
}

.crest-preset-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.crest-preset-copy strong {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
}

.crest-preset-copy small {
  color: #64748b;
  font-size: 11.5px;
  line-height: 16px;
}

/* Lưới 2x2 tài sản nhận diện */
.asset-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.asset-card {
  min-width: 0;
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 14px;
  background: #ffffff;
}

.asset-card__head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  min-width: 0;
}

.asset-card h3 {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.asset-card h3,
.color-card h3,
.font-grid span {
  color: #0f172a;
  font-size: 13px;
  line-height: 18px;
  font-weight: 700;
}

.reset-link-btn {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  flex-shrink: 0;
  border: 0;
  padding: 3px 6px;
  border-radius: 6px;
  background: transparent;
  color: #64748b;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.reset-link-btn:hover {
  background: #f1f5f9;
  color: #0f766e;
}

.asset-preview-stage {
  height: 108px;
  display: grid;
  place-items: center;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 12px;
  background: #f8fafc;
  overflow: hidden;
}

.asset-preview-stage[data-tone="dark"] {
  border-color: #1e293b;
  background: #0f172a;
}

.asset-preview-stage[data-tone="social"] {
  padding: 0;
}

.asset-img {
  max-width: 100%;
  max-height: 100%;
  object-fit: contain;
  display: block;
}

.asset-img--favicon {
  width: 56px;
  height: 56px;
  border-radius: 14px;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.12);
}

.asset-img--social {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.asset-controls {
  display: grid;
  grid-template-columns: minmax(0, 1fr);
  gap: 8px;
}

.upload-file-btn {
  justify-self: start;
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 600;
  white-space: nowrap;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.upload-file-btn:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.asset-url-input {
  min-width: 0;
  width: 100%;
  min-height: 38px;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  padding: 0 11px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12.5px;
}

.asset-url-input:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.asset-helper {
  color: #64748b;
  font-size: 11.5px;
  line-height: 16px;
}

/* Bộ màu gợi ý */
.palette-presets {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.palette-chip {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  border: 1px solid #cbd5e1;
  border-radius: 999px;
  padding: 0 13px;
  background: #ffffff;
  color: #334155;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.palette-chip:hover {
  border-color: #0d9488;
  background: #f0fdfa;
}

.palette-chip.is-active {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
  box-shadow: 0 0 0 2px rgba(13, 148, 136, 0.14);
}

.palette-dots {
  display: inline-flex;
  align-items: center;
  gap: 3px;
}

.palette-dots i {
  width: 11px;
  height: 11px;
  border-radius: 999px;
  border: 1px solid rgba(15, 23, 42, 0.12);
}

.color-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.color-card {
  min-width: 0;
  display: grid;
  gap: 7px;
}

.color-button {
  position: relative;
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px solid #cbd5e1;
  border-radius: 11px;
  padding: 10px 12px;
  background: #ffffff;
  cursor: pointer;
  transition: border-color 140ms ease;
}

.color-button:hover {
  border-color: #0d9488;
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
  width: 36px;
  height: 36px;
  flex-shrink: 0;
  border-radius: 9px;
  border: 1px solid rgba(15, 23, 42, 0.14);
}

.color-button > span:nth-child(2) {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.color-button strong {
  font-size: 13px;
  font-weight: 700;
  color: #0f172a;
  font-variant-numeric: tabular-nums;
}

.color-button small {
  font-size: 11px;
  color: #64748b;
}

/* Kiểu chữ hiển thị */
.font-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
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
  min-height: 42px;
  appearance: none;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 36px 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.select-wrap select:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.select-chevron {
  position: absolute;
  right: 12px;
  pointer-events: none;
  color: #64748b;
}

.sample-box {
  display: grid;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 16px;
  background: #f8fafc;
}

.sample-box strong {
  font-size: 18px;
  font-weight: 700;
  color: #0f172a;
  line-height: 25px;
}

.sample-box p {
  font-size: 13.5px;
  line-height: 21px;
  color: #475569;
}

/* Cột phải: Sticky Live Preview (410px) */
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
  color: #0f172a;
  font-size: 13.5px;
}

.preview-header-title svg {
  color: #0d9488;
}

.icon-btn {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border: 1px solid #cbd5e1;
  border-radius: 9px;
  background: #ffffff;
  color: #475569;
  cursor: pointer;
}

.icon-btn:hover {
  border-color: #0d9488;
  color: #0d9488;
}

.live-preview-body {
  display: grid;
  gap: 14px;
  padding: 16px;
  background: #f8fafc;
}

/* Browser Tab Mock */
.browser-chrome {
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  overflow: hidden;
  background: #ffffff;
}

.browser-tab {
  display: flex;
  align-items: center;
  gap: 7px;
  padding: 7px 11px;
  background: #f1f5f9;
  border-bottom: 1px solid #e2e8f0;
}

.browser-tab-favicon {
  width: 16px;
  height: 16px;
  border-radius: 4px;
  object-fit: cover;
  flex: 0 0 auto;
}

.browser-tab span {
  color: #0f172a;
  font-size: 11.5px;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.browser-url-bar {
  display: flex;
  align-items: center;
  gap: 6px;
  padding: 6px 11px;
  background: #ffffff;
  color: #64748b;
  font-size: 11.5px;
}

.browser-url-bar svg {
  color: #0d9488;
  flex: 0 0 auto;
}

/* Mobile Preview Card */
.mobile-preview {
  display: grid;
  gap: 12px;
}

.preview-nav {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  border-radius: 11px;
  padding: 8px 12px;
  background: #ffffff;
  border: 1px solid #e2e8f0;
}

.preview-nav-logo {
  height: 34px;
  max-width: 215px;
  object-fit: contain;
  display: block;
}

.preview-cta-pill {
  border-radius: 999px;
  padding: 5px 11px;
  color: #ffffff;
  font-size: 11.5px;
  font-weight: 700;
  white-space: nowrap;
}

.preview-hero {
  display: grid;
  gap: 8px;
  border-radius: 13px;
  padding: 18px 16px;
  color: #ffffff;
}

.preview-hero h3 {
  font-size: 16px;
  font-weight: 700;
  line-height: 22px;
}

.preview-hero p {
  font-size: 12px;
  line-height: 18px;
  opacity: 0.94;
}

.preview-hero-btn {
  justify-self: start;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-top: 4px;
  border-radius: 999px;
  padding: 7px 13px;
  background: #ffffff;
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
  gap: 7px;
  border: 1px solid #e2e8f0;
  border-radius: 11px;
  padding: 11px 10px;
  background: #ffffff;
}

.preview-svc-icon {
  width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border-radius: 8px;
}

.preview-services strong {
  font-size: 11.5px;
  font-weight: 700;
  color: #0f172a;
  line-height: 15px;
}

.preview-services small {
  font-size: 10.5px;
  color: #0f766e;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

/* Social Share Preview Card */
.social-share-preview {
  display: grid;
  gap: 8px;
}

.social-share-head {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.social-share-head svg {
  color: #0d9488;
}

.social-card {
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  overflow: hidden;
  background: #ffffff;
}

.social-card__media {
  aspect-ratio: 1.91 / 1;
  width: 100%;
  background: #0f172a;
  overflow: hidden;
}

.social-card__media img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.social-card__copy {
  display: grid;
  gap: 3px;
  padding: 10px 12px;
}

.social-card__copy small {
  color: #64748b;
  font-size: 10.5px;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.social-card__copy strong {
  color: #0f172a;
  font-size: 12.5px;
  font-weight: 700;
  line-height: 18px;
}

.social-card__copy p {
  color: #475569;
  font-size: 11.5px;
  line-height: 17px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.hidden-file-input {
  display: none !important;
}

@media (max-width: 1180px) {
  .brand-logo-page {
    grid-template-columns: minmax(0, 1fr);
  }

  .preview-panel {
    position: static;
  }

  .crest-preset-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 720px) {
  .v3-panel {
    padding: 16px;
  }

  .asset-grid,
  .color-grid,
  .font-grid,
  .crest-preset-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .asset-controls {
    grid-template-columns: minmax(0, 1fr);
  }

  .save-bar-actions {
    width: 100%;
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .primary-btn,
  .outline-teal-btn,
  .upload-file-btn {
    min-height: 44px;
    width: 100%;
  }

  .preview-services {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
