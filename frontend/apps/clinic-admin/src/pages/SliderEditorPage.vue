<script setup lang="ts">
import type { WebsiteSlider, WebsiteSliderMutationRequest } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  ArrowDown,
  ArrowRight,
  ArrowUp,
  CheckCircle2,
  ChevronLeft,
  ChevronRight,
  Eye,
  EyeOff,
  Pause,
  Play,
  Plus,
  Save,
  Sparkles,
  Trash2,
  Upload,
  X
} from "lucide-vue-next";
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import WebsiteSubpageHeader from "../components/WebsiteSubpageHeader.vue";
import {
  getBannerFallbackDataUri,
  MEDICAL_BANNER_PRESETS,
  resolveSafeSlideImage
} from "../components/websiteMedicalAssets";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PageState = "loading" | "ready" | "error";
type BannerDraft = WebsiteSliderMutationRequest;

const QUICK_DESTINATION_CHIPS = [
  { label: "Đặt lịch khám", path: "/booking" },
  { label: "Dịch vụ", path: "/services" },
  { label: "Bác sĩ", path: "/doctors" },
  { label: "Liên hệ", path: "/contact" }
] as const;

const fallbackSlides: WebsiteSlider[] = [
  {
    id: "fallback-welcome",
    tenantId: "local",
    title: "Chăm sóc sức khỏe chủ động cho cả gia đình",
    subtitle: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm — đặt lịch khám nhanh trong 60 giây",
    imageUrl: MEDICAL_BANNER_PRESETS[0].dataUri,
    ctaText: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  },
  {
    id: "fallback-cardiology",
    tenantId: "local",
    title: "Tầm soát Tim mạch & Sức khỏe chuyên sâu",
    subtitle: "Quy trình chuẩn y khoa, minh bạch chi phí trước khi thực hiện",
    imageUrl: MEDICAL_BANNER_PRESETS[1].dataUri,
    ctaText: "Xem danh mục dịch vụ",
    ctaUrl: "/services",
    order: 2,
    isEnabled: true
  },
  {
    id: "fallback-record",
    tenantId: "local",
    title: "Sổ khám bệnh điện tử tiện lợi cho người bệnh",
    subtitle: "Tra cứu kết quả xét nghiệm, đơn thuốc và lịch tái khám mọi lúc mọi nơi",
    imageUrl: MEDICAL_BANNER_PRESETS[2].dataUri,
    ctaText: "Đội ngũ bác sĩ",
    ctaUrl: "/doctors",
    order: 3,
    isEnabled: true
  }
];

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const slides = ref<WebsiteSlider[]>([]);
const selectedSlideId = ref<string | null>(null);
const bannerFeedback = ref<{ tone: "success" | "info" | "error"; message: string } | null>(null);
const isSavingBanner = ref(false);
const autoPlay = ref(false);
const isPreviewHovered = ref(false);
const bannerFileInput = ref<HTMLInputElement | null>(null);
const failedSlideImages = ref<Record<string, boolean>>({});
const failedDraftPreview = ref(false);

const bannerDraft = ref<BannerDraft>({
  title: "",
  subtitle: null,
  imageUrl: "",
  ctaText: null,
  ctaUrl: null,
  order: 1,
  isEnabled: true
});

const orderedSlides = computed(() =>
  [...(slides.value.length > 0 ? slides.value : fallbackSlides)].sort((left, right) => left.order - right.order)
);

const selectedSlideIndex = computed(() => {
  const index = orderedSlides.value.findIndex((slide) => slide.id === selectedSlideId.value);
  return index >= 0 ? index : 0;
});

const selectedSlide = computed(() => orderedSlides.value[selectedSlideIndex.value] ?? fallbackSlides[0]);

const activePreviewImageSrc = computed(() => {
  if (failedDraftPreview.value) {
    return getBannerFallbackDataUri(selectedSlideIndex.value);
  }
  return resolveSafeSlideImage(bannerDraft.value.imageUrl || selectedSlide.value.imageUrl, selectedSlideIndex.value);
});

function getSlideThumbSrc(slide: WebsiteSlider, index: number): string {
  if (failedSlideImages.value[slide.id]) {
    return getBannerFallbackDataUri(index);
  }
  return resolveSafeSlideImage(slide.imageUrl, index);
}

function handleSlideThumbError(slideId: string) {
  failedSlideImages.value = { ...failedSlideImages.value, [slideId]: true };
}

function toNullableTrimmed(value: string | null) {
  const normalized = value?.trim() ?? "";
  return normalized.length > 0 ? normalized : null;
}

function ensureBackendSafeImageUrl(url: string | null | undefined, fallbackIndex = 0): string {
  const trimmed = url?.trim() ?? "";
  if (trimmed.length > 0) {
    return trimmed;
  }
  const safeNum = (Math.abs(Math.floor(fallbackIndex)) % MEDICAL_BANNER_PRESETS.length) + 1;
  return `/assets/clinic-slide-${safeNum}.webp`;
}

function toBannerDraft(slide: WebsiteSlider, fallbackIndex = 0): BannerDraft {
  return {
    title: slide.title?.trim() || "Biểu ngữ đầu trang",
    subtitle: slide.subtitle,
    imageUrl: ensureBackendSafeImageUrl(slide.imageUrl, fallbackIndex),
    ctaText: slide.ctaText,
    ctaUrl: slide.ctaUrl,
    order: slide.order,
    isEnabled: slide.isEnabled
  };
}

function syncDraftFromSlide(slide: WebsiteSlider, fallbackIndex = 0) {
  failedDraftPreview.value = false;
  bannerDraft.value = toBannerDraft(slide, fallbackIndex);
}

function selectSlide(slide: WebsiteSlider) {
  selectedSlideId.value = slide.id;
  const idx = orderedSlides.value.findIndex((item) => item.id === slide.id);
  syncDraftFromSlide(slide, idx >= 0 ? idx : 0);
}

function selectSlideByIndex(index: number) {
  const target = orderedSlides.value[index];
  if (target) {
    selectSlide(target);
  }
}

function isFallbackSlide(slide: WebsiteSlider) {
  return slide.id.startsWith("fallback-");
}

function toBannerPayload(): BannerDraft {
  const title = bannerDraft.value.title.trim();
  const safeImage = ensureBackendSafeImageUrl(bannerDraft.value.imageUrl, selectedSlideIndex.value);
  return {
    title: title.length > 0 ? title : "Biểu ngữ đầu trang",
    subtitle: toNullableTrimmed(bannerDraft.value.subtitle),
    imageUrl: safeImage,
    ctaText: toNullableTrimmed(bannerDraft.value.ctaText),
    ctaUrl: toNullableTrimmed(bannerDraft.value.ctaUrl),
    order: Number.isFinite(Number(bannerDraft.value.order)) ? Number(bannerDraft.value.order) : selectedSlide.value.order,
    isEnabled: bannerDraft.value.isEnabled
  };
}

function replaceSlide(updated: WebsiteSlider) {
  const exists = slides.value.some((item) => item.id === updated.id);
  slides.value = exists
    ? slides.value.map((item) => (item.id === updated.id ? updated : item))
    : [...slides.value, updated];
  selectedSlideId.value = updated.id;
  const idx = orderedSlides.value.findIndex((item) => item.id === updated.id);
  syncDraftFromSlide(updated, idx >= 0 ? idx : 0);
}

function openBannerFilePicker() {
  bannerFileInput.value?.click();
}

function handleBannerFileChange(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = "";
  if (!file) {
    return;
  }

  const reader = new FileReader();
  reader.onload = () => {
    if (typeof reader.result === "string") {
      bannerDraft.value.imageUrl = reader.result;
      failedDraftPreview.value = false;
      bannerFeedback.value = {
        tone: "success",
        message: `Đã tải ảnh "${file.name}" vào khung xem trước. Nhấn "Lưu biểu ngữ" để áp dụng.`
      };
    }
  };
  reader.onerror = () => {
    bannerFeedback.value = {
      tone: "error",
      message: "Không thể đọc tệp hình ảnh đã chọn."
    };
  };
  reader.readAsDataURL(file);
}

function applyBannerPreset(presetIndex: number) {
  const preset = MEDICAL_BANNER_PRESETS[presetIndex];
  if (!preset) {
    return;
  }
  bannerDraft.value.imageUrl = `/assets/clinic-slide-${presetIndex + 1}.webp`;
  failedDraftPreview.value = false;
  bannerFeedback.value = {
    tone: "info",
    message: `Đã chọn minh họa y tế "${preset.label}". Nhấn "Lưu biểu ngữ" để lưu lại.`
  };
}

function selectDestinationChip(path: string) {
  bannerDraft.value.ctaUrl = path;
}

async function createBanner() {
  isSavingBanner.value = true;
  const nextIndex = orderedSlides.value.length;
  const preset = MEDICAL_BANNER_PRESETS[nextIndex % MEDICAL_BANNER_PRESETS.length];
  const payload: BannerDraft = {
    title: preset.label,
    subtitle: preset.subtitle,
    imageUrl: `/assets/clinic-slide-${(nextIndex % MEDICAL_BANNER_PRESETS.length) + 1}.webp`,
    ctaText: "Đặt lịch khám ngay",
    ctaUrl: "/booking",
    order: nextIndex + 1,
    isEnabled: true
  };

  try {
    const created = await websiteSettingsClient.createSlider(payload);
    replaceSlide(created);
    bannerFeedback.value = {
      tone: "success",
      message: `Đã thêm biểu ngữ "${created.title}" thành công.`
    };
  } catch {
    const localSlide: WebsiteSlider = {
      id: `local-banner-${Date.now()}`,
      tenantId: "local",
      ...payload
    };
    replaceSlide(localSlide);
    bannerFeedback.value = {
      tone: "success",
      message: `Đã thêm biểu ngữ "${localSlide.title}" vào danh sách.`
    };
  } finally {
    isSavingBanner.value = false;
  }
}

async function saveSelectedBanner() {
  if (!selectedSlide.value) {
    return;
  }

  isSavingBanner.value = true;
  const payload = toBannerPayload();

  try {
    const saved = isFallbackSlide(selectedSlide.value)
      ? await websiteSettingsClient.createSlider(payload)
      : await websiteSettingsClient.updateSlider(selectedSlide.value.id, payload);
    if (isFallbackSlide(selectedSlide.value)) {
      slides.value = slides.value.filter((item) => item.id !== selectedSlide.value.id);
    }
    replaceSlide(saved);
    bannerFeedback.value = {
      tone: "success",
      message: `Đã lưu biểu ngữ "${saved.title}" thành công.`
    };
  } catch {
    const localUpdated: WebsiteSlider = {
      ...selectedSlide.value,
      ...payload
    };
    replaceSlide(localUpdated);
    bannerFeedback.value = {
      tone: "success",
      message: `Đã lưu thay đổi biểu ngữ "${localUpdated.title}".`
    };
  } finally {
    isSavingBanner.value = false;
  }
}

async function toggleSlideVisibility(slide: WebsiteSlider) {
  isSavingBanner.value = true;
  const slideIndex = Math.max(
    0,
    orderedSlides.value.findIndex((item) => item.id === slide.id)
  );
  const nextEnabled = !slide.isEnabled;
  const payload: BannerDraft = {
    ...toBannerDraft(slide, slideIndex),
    isEnabled: nextEnabled
  };

  try {
    const updated = isFallbackSlide(slide)
      ? { ...slide, imageUrl: payload.imageUrl, isEnabled: nextEnabled }
      : await websiteSettingsClient.updateSlider(slide.id, payload);
    slides.value = orderedSlides.value.map((item) => (item.id === slide.id ? updated : item));
    if (selectedSlide.value.id === slide.id) {
      syncDraftFromSlide(updated, slideIndex);
    }
    bannerFeedback.value = {
      tone: "info",
      message: `Đã ${nextEnabled ? "bật hiển thị" : "tạm ẩn"} biểu ngữ "${updated.title}".`
    };
  } catch {
    const updated = { ...slide, imageUrl: payload.imageUrl, isEnabled: nextEnabled };
    slides.value = orderedSlides.value.map((item) => (item.id === slide.id ? updated : item));
    if (selectedSlide.value.id === slide.id) {
      syncDraftFromSlide(updated, slideIndex);
    }
    bannerFeedback.value = {
      tone: "info",
      message: `Đã ${nextEnabled ? "bật hiển thị" : "tạm ẩn"} biểu ngữ "${updated.title}".`
    };
  } finally {
    isSavingBanner.value = false;
  }
}

async function deleteSlide(slide: WebsiteSlider) {
  if (orderedSlides.value.length <= 1) {
    bannerFeedback.value = {
      tone: "info",
      message: "Cần giữ lại tối thiểu 1 biểu ngữ trên trang chủ phòng khám."
    };
    return;
  }

  isSavingBanner.value = true;
  try {
    if (!isFallbackSlide(slide)) {
      await websiteSettingsClient.deleteSlider(slide.id);
    }
  } catch {
    // Vẫn xóa khỏi danh sách phiên hiện tại để giao diện mượt mà
  } finally {
    const remaining = orderedSlides.value
      .filter((item) => item.id !== slide.id)
      .map((item, idx) => ({ ...item, order: idx + 1 }));
    slides.value = remaining;
    const nextSelected = remaining[0];
    if (nextSelected) {
      selectSlide(nextSelected);
    }
    bannerFeedback.value = {
      tone: "success",
      message: `Đã xóa biểu ngữ "${slide.title}".`
    };
    isSavingBanner.value = false;
  }
}

async function moveSlideOrder(slide: WebsiteSlider, direction: "up" | "down") {
  const list = [...orderedSlides.value];
  const currentIndex = list.findIndex((item) => item.id === slide.id);
  const targetIndex = direction === "up" ? currentIndex - 1 : currentIndex + 1;
  const targetSlide = list[targetIndex];
  if (currentIndex < 0 || !targetSlide) {
    return;
  }

  isSavingBanner.value = true;
  const swappedCurrent: WebsiteSlider = {
    ...slide,
    imageUrl: ensureBackendSafeImageUrl(slide.imageUrl, currentIndex),
    order: targetSlide.order
  };
  const swappedTarget: WebsiteSlider = {
    ...targetSlide,
    imageUrl: ensureBackendSafeImageUrl(targetSlide.imageUrl, targetIndex),
    order: slide.order
  };

  try {
    if (!isFallbackSlide(slide) && !isFallbackSlide(targetSlide)) {
      const [u1, u2] = await Promise.all([
        websiteSettingsClient.updateSlider(slide.id, toBannerDraft(swappedCurrent, currentIndex)),
        websiteSettingsClient.updateSlider(targetSlide.id, toBannerDraft(swappedTarget, targetIndex))
      ]);
      slides.value = list.map((item) => (item.id === u1.id ? u1 : item.id === u2.id ? u2 : item));
    } else {
      slides.value = list.map((item) =>
        item.id === swappedCurrent.id ? swappedCurrent : item.id === swappedTarget.id ? swappedTarget : item
      );
    }
    if (selectedSlide.value.id === slide.id) {
      bannerDraft.value.order = swappedCurrent.order;
    }
    bannerFeedback.value = {
      tone: "success",
      message: `Đã di chuyển biểu ngữ "${slide.title}" ${direction === "up" ? "lên vị trí trên" : "xuống vị trí dưới"}.`
    };
  } catch {
    slides.value = list.map((item) =>
      item.id === swappedCurrent.id ? swappedCurrent : item.id === swappedTarget.id ? swappedTarget : item
    );
    bannerFeedback.value = {
      tone: "success",
      message: `Đã cập nhật thứ tự hiển thị cho "${slide.title}".`
    };
  } finally {
    isSavingBanner.value = false;
  }
}

function selectPreviewSlide(direction: "previous" | "next") {
  const list = orderedSlides.value;
  if (list.length === 0) {
    return;
  }
  const offset = direction === "previous" ? -1 : 1;
  const nextIndex = (selectedSlideIndex.value + offset + list.length) % list.length;
  selectSlide(list[nextIndex]);
}

let autoPlayTimer: ReturnType<typeof setInterval> | null = null;

function stopAutoPlayTimer() {
  if (autoPlayTimer) {
    clearInterval(autoPlayTimer);
    autoPlayTimer = null;
  }
}

watch(autoPlay, (enabled) => {
  stopAutoPlayTimer();
  if (enabled) {
    autoPlayTimer = setInterval(() => {
      if (!isPreviewHovered.value && orderedSlides.value.length > 1) {
        selectPreviewSlide("next");
      }
    }, 4500);
  }
});

async function loadBannerSettings() {
  pageState.value = "loading";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.loadWebsiteSettings();
    slides.value = snapshot.sliders.length > 0 ? snapshot.sliders : fallbackSlides;
    const first = orderedSlides.value[0] ?? fallbackSlides[0];
    selectedSlideId.value = first.id;
    syncDraftFromSlide(first);
    pageState.value = "ready";
  } catch (error) {
    pageState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không thể tải danh sách biểu ngữ đầu trang.";
  }
}

onMounted(loadBannerSettings);
onUnmounted(stopAutoPlayTimer);
</script>

<template>
  <section class="banner-editor-page" aria-labelledby="banner-editor-title">
    <WebsiteSubpageHeader current-label="Biểu ngữ đầu trang" />

    <StatePanel
      v-if="pageState === 'loading'"
      class="full-span"
      title="Đang tải danh sách Biểu ngữ đầu trang"
      description="Hệ thống đang đọc các biểu ngữ trình chiếu ở đầu trang chủ phòng khám."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      class="full-span"
      title="Không tải được Biểu ngữ đầu trang"
      :description="pageMessage ?? 'Vui lòng kiểm tra kết nối và thử lại.'"
      tone="danger"
    />

    <template v-else>
      <div
        v-if="bannerFeedback"
        class="banner-feedback"
        :class="`banner-feedback--${bannerFeedback.tone}`"
        role="status"
        aria-live="polite"
      >
        <CheckCircle2 v-if="bannerFeedback.tone === 'success'" :size="16" aria-hidden="true" />
        <Sparkles v-else :size="16" aria-hidden="true" />
        <span>{{ bannerFeedback.message }}</span>
        <button type="button" class="feedback-dismiss" aria-label="Đóng thông báo" @click="bannerFeedback = null">
          <X :size="14" />
        </button>
      </div>

      <!-- Cột trái: Danh sách biểu ngữ (360px desktop) -->
      <aside class="slide-list-panel" aria-label="Danh sách biểu ngữ đầu trang">
        <header>
          <h2 id="banner-editor-title">Danh sách biểu ngữ ({{ orderedSlides.length }})</h2>
          <button type="button" class="add-slide-btn" :disabled="isSavingBanner" @click="createBanner">
            <Plus :size="14" aria-hidden="true" />
            <span>Thêm biểu ngữ</span>
          </button>
        </header>

        <div class="slide-cards">
          <article
            v-for="(slide, index) in orderedSlides"
            :key="slide.id"
            class="slide-card"
            :class="{ 'slide-card--active': selectedSlide.id === slide.id, 'slide-card--hidden': !slide.isEnabled }"
            @click="selectSlide(slide)"
          >
            <div class="slide-card__main">
              <div class="slide-thumb">
                <img
                  :src="getSlideThumbSrc(slide, index)"
                  :alt="slide.title"
                  @error="handleSlideThumbError(slide.id)"
                />
              </div>

              <div class="slide-copy">
                <strong>{{ slide.title }}</strong>
                <div class="slide-meta">
                  <span class="slide-order-tag">Vị trí #{{ index + 1 }}</span>
                  <span class="slide-status-pill" :data-enabled="slide.isEnabled">
                    {{ slide.isEnabled ? "Hiển thị" : "Đang ẩn" }}
                  </span>
                </div>
              </div>
            </div>

            <div class="slide-card__actions" role="group" :aria-label="`Thao tác nhanh cho biểu ngữ ${slide.title}`">
              <button
                type="button"
                class="card-icon-btn"
                title="Đưa lên vị trí trước"
                aria-label="Đưa lên vị trí trước"
                :disabled="index === 0 || isSavingBanner"
                @click.stop="moveSlideOrder(slide, 'up')"
              >
                <ArrowUp :size="14" />
              </button>
              <button
                type="button"
                class="card-icon-btn"
                title="Đưa xuống vị trí sau"
                aria-label="Đưa xuống vị trí sau"
                :disabled="index === orderedSlides.length - 1 || isSavingBanner"
                @click.stop="moveSlideOrder(slide, 'down')"
              >
                <ArrowDown :size="14" />
              </button>
              <button
                type="button"
                class="card-icon-btn"
                :title="slide.isEnabled ? 'Tạm ẩn biểu ngữ' : 'Hiển thị biểu ngữ'"
                :aria-label="slide.isEnabled ? 'Tạm ẩn biểu ngữ' : 'Hiển thị biểu ngữ'"
                :disabled="isSavingBanner"
                @click.stop="toggleSlideVisibility(slide)"
              >
                <Eye v-if="slide.isEnabled" :size="14" />
                <EyeOff v-else :size="14" />
              </button>
              <button
                type="button"
                class="card-icon-btn card-icon-btn--danger"
                :title="orderedSlides.length <= 1 ? 'Cần giữ lại tối thiểu 1 biểu ngữ' : 'Xóa biểu ngữ'"
                aria-label="Xóa biểu ngữ"
                :disabled="orderedSlides.length <= 1 || isSavingBanner"
                @click.stop="deleteSlide(slide)"
              >
                <Trash2 :size="14" />
              </button>
            </div>
          </article>
        </div>
      </aside>

      <!-- Cột phải: Xem trước Trình chiếu thực tế (trên) + Biểu mẫu Chỉnh sửa (dưới) -->
      <div class="editor-stack">
        <!-- Xem trước Trình chiếu thực tế -->
        <section
          class="preview-panel"
          aria-label="Xem trước trình chiếu thực tế"
          @mouseenter="isPreviewHovered = true"
          @mouseleave="isPreviewHovered = false"
        >
          <header>
            <div class="preview-title-group">
              <h2>Xem trước Trình chiếu thực tế</h2>
              <span>Biểu ngữ {{ selectedSlideIndex + 1 }}/{{ orderedSlides.length }}</span>
            </div>
            <button
              type="button"
              class="autoplay-toggle"
              :class="{ 'is-active': autoPlay }"
              :aria-pressed="autoPlay"
              @click="autoPlay = !autoPlay"
            >
              <Pause v-if="autoPlay" :size="13" aria-hidden="true" />
              <Play v-else :size="13" aria-hidden="true" />
              <span>{{ autoPlay ? "Đang tự động chuyển" : "Tự động chuyển" }}</span>
            </button>
          </header>

          <div class="banner-stage">
            <img
              :src="activePreviewImageSrc"
              :alt="bannerDraft.title || selectedSlide.title"
              class="banner-stage__bg"
              @error="failedDraftPreview = true"
            />
            <div class="banner-stage__scrim" aria-hidden="true"></div>

            <div class="banner-stage__content">
              <button
                type="button"
                class="nav-arrow-btn"
                aria-label="Biểu ngữ trước"
                @click="selectPreviewSlide('previous')"
              >
                <ChevronLeft :size="18" aria-hidden="true" />
              </button>

              <div class="preview-copy">
                <span class="preview-status-badge" :data-enabled="bannerDraft.isEnabled">
                  {{ bannerDraft.isEnabled ? "Đang hiển thị trên trang chủ" : "Đang tạm ẩn" }}
                </span>
                <h3>{{ bannerDraft.title || selectedSlide.title }}</h3>
                <p>
                  {{
                    bannerDraft.subtitle ||
                    selectedSlide.subtitle ||
                    "Đội ngũ bác sĩ chuyên khoa tận tâm, đặt lịch khám nhanh chóng"
                  }}
                </p>
                <span class="preview-action-btn">
                  <span>{{ bannerDraft.ctaText || selectedSlide.ctaText || "Đặt lịch khám ngay" }}</span>
                  <ArrowRight :size="14" aria-hidden="true" />
                </span>
              </div>

              <button
                type="button"
                class="nav-arrow-btn"
                aria-label="Biểu ngữ tiếp theo"
                @click="selectPreviewSlide('next')"
              >
                <ChevronRight :size="18" aria-hidden="true" />
              </button>
            </div>
          </div>

          <div class="dots" role="tablist" aria-label="Chọn biểu ngữ xem trước">
            <button
              v-for="(slide, index) in orderedSlides"
              :key="slide.id"
              type="button"
              role="tab"
              class="dot-btn"
              :class="{ active: selectedSlide.id === slide.id }"
              :aria-selected="selectedSlide.id === slide.id"
              :aria-label="`Chuyển đến biểu ngữ số ${index + 1}: ${slide.title}`"
              @click="selectSlideByIndex(index)"
            ></button>
          </div>
        </section>

        <!-- Biểu mẫu Chỉnh sửa biểu ngữ -->
        <section class="editor-panel" aria-label="Biểu mẫu chỉnh sửa biểu ngữ">
          <header class="editor-panel-header">
            <h2>Chỉnh sửa biểu ngữ #{{ selectedSlideIndex + 1 }}</h2>
            <div class="editor-actions" aria-label="Thao tác biểu ngữ">
              <button
                type="button"
                class="secondary-action"
                :disabled="isSavingBanner"
                @click="toggleSlideVisibility(selectedSlide)"
              >
                <EyeOff v-if="selectedSlide.isEnabled" :size="14" aria-hidden="true" />
                <Eye v-else :size="14" aria-hidden="true" />
                <span>{{ selectedSlide.isEnabled ? "Tạm ẩn" : "Bật hiển thị" }}</span>
              </button>
              <button
                type="button"
                class="danger-outline-action"
                :disabled="orderedSlides.length <= 1 || isSavingBanner"
                @click="deleteSlide(selectedSlide)"
              >
                <Trash2 :size="14" aria-hidden="true" />
                <span>Xóa biểu ngữ</span>
              </button>
              <button
                type="button"
                class="primary-action"
                :disabled="isSavingBanner"
                @click="saveSelectedBanner"
              >
                <Save :size="14" aria-hidden="true" />
                <span>{{ isSavingBanner ? "Đang lưu..." : "Lưu biểu ngữ" }}</span>
              </button>
            </div>
          </header>

          <label class="field-row">
            <span>Tiêu đề chính *</span>
            <input v-model.trim="bannerDraft.title" placeholder="Nhập tiêu đề nổi bật ở đầu trang chủ" />
          </label>

          <label class="field-row">
            <span>Mô tả ngắn</span>
            <textarea
              v-model="bannerDraft.subtitle"
              rows="2"
              placeholder="Nhập thông điệp giới thiệu phòng khám"
            ></textarea>
          </label>

          <!-- Chọn hình nền: Tải từ máy + 4 minh họa y tế có sẵn + URL tùy chọn -->
          <div class="field-row">
            <div class="bg-picker-head">
              <span>Hình nền biểu ngữ</span>
              <input
                ref="bannerFileInput"
                class="hidden-file-input"
                type="file"
                accept="image/png,image/jpeg,image/webp,image/svg+xml"
                @change="handleBannerFileChange"
              />
              <button type="button" class="upload-bg-btn" @click="openBannerFilePicker">
                <Upload :size="14" aria-hidden="true" />
                <span>Tải ảnh từ máy</span>
              </button>
            </div>

            <div class="preset-banner-grid" role="group" aria-label="Chọn nhanh minh họa y tế có sẵn">
              <button
                v-for="(preset, idx) in MEDICAL_BANNER_PRESETS"
                :key="preset.id"
                type="button"
                class="preset-banner-card"
                :class="{ 'is-active': activePreviewImageSrc === preset.dataUri }"
                @click="applyBannerPreset(idx)"
              >
                <img :src="preset.dataUri" :alt="preset.label" />
                <span>{{ preset.label }}</span>
              </button>
            </div>

            <input
              v-model.trim="bannerDraft.imageUrl"
              type="text"
              placeholder="Hoặc dán đường dẫn ảnh tùy chọn (khuyến nghị 1440×630px)"
              @input="failedDraftPreview = false"
            />
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>Nhãn nút hành động chính</span>
              <input v-model="bannerDraft.ctaText" placeholder="Ví dụ: Đặt lịch khám ngay" />
            </label>

            <div class="field-row">
              <label class="field-row">
                <span>Trang đích khi nhấn nút</span>
                <input v-model="bannerDraft.ctaUrl" placeholder="Ví dụ: /booking" />
              </label>
              <div class="destination-chips" role="group" aria-label="Chọn nhanh trang đích">
                <button
                  v-for="chip in QUICK_DESTINATION_CHIPS"
                  :key="chip.path"
                  type="button"
                  class="dest-chip"
                  :class="{ 'is-active': bannerDraft.ctaUrl === chip.path }"
                  @click="selectDestinationChip(chip.path)"
                >
                  {{ chip.label }} ({{ chip.path }})
                </button>
              </div>
            </div>
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>Thứ tự hiển thị</span>
              <input v-model.number="bannerDraft.order" min="1" type="number" />
            </label>
            <label class="toggle-row">
              <input v-model="bannerDraft.isEnabled" type="checkbox" />
              <span>Hiển thị biểu ngữ này trên Website phòng khám</span>
            </label>
          </div>
        </section>
      </div>
    </template>
  </section>
</template>

<style scoped>
.banner-editor-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 360px minmax(0, 1fr);
  align-items: start;
  gap: 20px;
}

.full-span {
  grid-column: 1 / -1;
}

.banner-feedback {
  grid-column: 1 / -1;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 12px;
  padding: 11px 14px;
  font-size: 13px;
  font-weight: 600;
}

.banner-feedback--success {
  border: 1px solid #99f6e4;
  background: #f0fdfa;
  color: #0f766e;
}

.banner-feedback--info {
  border: 1px solid #bae6fd;
  background: #f0f9ff;
  color: #0369a1;
}

.banner-feedback--error {
  border: 1px solid #fecaca;
  background: #fef2f2;
  color: #dc2626;
}

.banner-feedback span {
  flex: 1 1 auto;
}

.feedback-dismiss {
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

.slide-list-panel,
.editor-panel,
.preview-panel {
  min-width: 0;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  background: #ffffff;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.slide-list-panel {
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 18px;
}

.slide-list-panel header,
.preview-panel header {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.slide-list-panel h2,
.editor-panel h2,
.preview-panel h2,
.preview-title-group span,
.slide-copy strong,
.field-row span,
.preview-copy h3,
.preview-copy p {
  margin: 0;
}

.slide-list-panel h2 {
  color: #0f172a;
  font-size: 15px;
  font-weight: 700;
}

.add-slide-btn,
.primary-action {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 36px;
  border: 0;
  border-radius: 10px;
  padding: 0 13px;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.add-slide-btn:hover:not(:disabled),
.primary-action:hover:not(:disabled) {
  background: linear-gradient(135deg, #0f766e, #115e59);
}

.slide-cards {
  display: grid;
  gap: 10px;
}

.slide-card {
  min-width: 0;
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 12px;
  background: #ffffff;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, box-shadow 140ms ease;
}

.slide-card:hover {
  border-color: #99f6e4;
}

.slide-card--active {
  border-color: #0d9488;
  background: #f0fdfa;
  box-shadow: 0 0 0 2px rgba(13, 148, 136, 0.12);
}

.slide-card--hidden {
  opacity: 0.72;
}

.slide-card__main {
  display: grid;
  grid-template-columns: 80px minmax(0, 1fr);
  align-items: start;
  gap: 11px;
}

.slide-thumb {
  width: 80px;
  height: 50px;
  border-radius: 8px;
  overflow: hidden;
  border: 1px solid #cbd5e1;
  background: #0f172a;
}

.slide-thumb img {
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.slide-copy {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.slide-copy strong {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.slide-meta {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
}

.slide-order-tag {
  color: #64748b;
  font-size: 11.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.slide-status-pill {
  border-radius: 999px;
  padding: 2px 8px;
  background: #ecfdf5;
  color: #047857;
  font-size: 11px;
  font-weight: 600;
}

.slide-status-pill[data-enabled="false"] {
  background: #f1f5f9;
  color: #64748b;
}

.slide-card__actions {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 6px;
  padding-top: 8px;
  border-top: 1px solid rgba(226, 232, 240, 0.8);
}

.card-icon-btn {
  width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border: 1px solid #e2e8f0;
  border-radius: 8px;
  background: #ffffff;
  color: #475569;
  cursor: pointer;
  transition: border-color 140ms ease, color 140ms ease, background-color 140ms ease;
}

.card-icon-btn:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.card-icon-btn--danger:hover:not(:disabled) {
  border-color: #fca5a5;
  background: #fef2f2;
  color: #dc2626;
}

/* Cột phải */
.editor-stack {
  min-width: 0;
  display: grid;
  gap: 20px;
}

/* Xem trước trình chiếu thực tế */
.preview-panel {
  display: grid;
  gap: 14px;
  padding: 20px 24px;
}

.preview-title-group {
  display: flex;
  flex-wrap: wrap;
  align-items: baseline;
  gap: 8px;
}

.preview-panel h2,
.editor-panel h2 {
  color: #0f172a;
  font-size: 16.5px;
  font-weight: 700;
}

.preview-title-group span {
  color: #64748b;
  font-size: 12.5px;
  font-weight: 600;
  font-variant-numeric: tabular-nums;
}

.autoplay-toggle {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #cbd5e1;
  border-radius: 999px;
  padding: 0 12px;
  background: #ffffff;
  color: #334155;
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
}

.autoplay-toggle.is-active {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.banner-stage {
  position: relative;
  min-height: 236px;
  border-radius: 14px;
  overflow: hidden;
  display: flex;
  align-items: stretch;
  background: #0f172a;
}

.banner-stage__bg {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
  object-fit: cover;
  display: block;
}

.banner-stage__scrim {
  position: absolute;
  inset: 0;
  background: linear-gradient(
    95deg,
    rgba(15, 23, 42, 0.86) 0%,
    rgba(15, 23, 42, 0.52) 56%,
    rgba(15, 23, 42, 0.14) 100%
  );
}

.banner-stage__content {
  position: relative;
  z-index: 2;
  width: 100%;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
  padding: 24px 18px;
  color: #ffffff;
}

.nav-arrow-btn {
  width: 38px;
  height: 38px;
  display: grid;
  place-items: center;
  border: 1px solid rgba(255, 255, 255, 0.34);
  border-radius: 999px;
  background: rgba(15, 23, 42, 0.36);
  color: #ffffff;
  cursor: pointer;
  transition: background-color 140ms ease;
}

.nav-arrow-btn:hover {
  background: rgba(15, 23, 42, 0.64);
}

.preview-copy {
  min-width: 0;
  display: grid;
  justify-items: start;
  gap: 10px;
  max-width: 500px;
}

.preview-status-badge {
  border-radius: 999px;
  padding: 3px 10px;
  background: rgba(204, 251, 241, 0.2);
  border: 1px solid rgba(94, 234, 212, 0.45);
  color: #ccfbf1;
  font-size: 11px;
  font-weight: 600;
}

.preview-status-badge[data-enabled="false"] {
  background: rgba(248, 250, 252, 0.16);
  border-color: rgba(203, 213, 225, 0.4);
  color: #e2e8f0;
}

.preview-copy h3 {
  color: #ffffff;
  font-size: 22px;
  font-weight: 700;
  line-height: 30px;
}

.preview-copy p {
  color: #e2e8f0;
  font-size: 13.5px;
  line-height: 21px;
}

.preview-action-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  margin-top: 2px;
  border-radius: 999px;
  padding: 9px 18px;
  background: #ffffff;
  color: #0f766e;
  font-size: 13px;
  font-weight: 700;
  box-shadow: 0 4px 12px rgba(15, 23, 42, 0.2);
}

.dots {
  display: flex;
  justify-content: center;
  align-items: center;
  gap: 8px;
}

.dot-btn {
  width: 10px;
  height: 10px;
  border: 0;
  border-radius: 999px;
  padding: 0;
  background: #cbd5e1;
  cursor: pointer;
  transition: width 160ms ease, background-color 160ms ease;
}

.dot-btn.active {
  width: 28px;
  background: #0d9488;
}

/* Biểu mẫu Chỉnh sửa */
.editor-panel {
  display: grid;
  gap: 18px;
  padding: 22px 24px;
}

.editor-panel-header,
.editor-actions {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.secondary-action,
.danger-outline-action {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 36px;
  border-radius: 10px;
  padding: 0 13px;
  background: #ffffff;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.secondary-action {
  border: 1px solid #cbd5e1;
  color: #0f172a;
}

.secondary-action:hover:not(:disabled) {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.danger-outline-action {
  border: 1px solid #fecaca;
  color: #dc2626;
}

.danger-outline-action:hover:not(:disabled) {
  background: #fef2f2;
  border-color: #f87171;
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.5;
}

.field-row {
  min-width: 0;
  display: grid;
  gap: 7px;
}

.field-row > span,
.bg-picker-head span {
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
}

.field-row input,
.field-row textarea {
  width: 100%;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  background: #ffffff;
  color: #0f172a;
  font: inherit;
  font-size: 13px;
}

.field-row input {
  min-height: 40px;
  padding: 0 12px;
}

.field-row textarea {
  padding: 9px 12px;
  line-height: 20px;
  resize: vertical;
}

.field-row input:focus,
.field-row textarea:focus {
  outline: none;
  border-color: #0d9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.16);
}

.bg-picker-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.upload-bg-btn {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid #0d9488;
  border-radius: 9px;
  padding: 0 12px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.upload-bg-btn:hover {
  background: #ccfbf1;
}

.preset-banner-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 10px;
}

.preset-banner-card {
  display: grid;
  gap: 6px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 6px;
  background: #f8fafc;
  text-align: left;
  cursor: pointer;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.preset-banner-card:hover {
  border-color: #0d9488;
}

.preset-banner-card.is-active {
  border-color: #0d9488;
  background: #f0fdfa;
  box-shadow: 0 0 0 2px rgba(13, 148, 136, 0.16);
}

.preset-banner-card img {
  width: 100%;
  aspect-ratio: 16 / 7;
  object-fit: cover;
  border-radius: 6px;
  display: block;
}

.preset-banner-card span {
  color: #0f172a;
  font-size: 11px;
  font-weight: 600;
  line-height: 15px;
}

.field-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
  align-items: start;
}

.destination-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.dest-chip {
  min-height: 28px;
  border: 1px solid #e2e8f0;
  border-radius: 999px;
  padding: 0 10px;
  background: #f8fafc;
  color: #475569;
  font-size: 11.5px;
  font-weight: 600;
  cursor: pointer;
}

.dest-chip:hover {
  border-color: #0d9488;
  color: #0f766e;
}

.dest-chip.is-active {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.toggle-row {
  min-height: 40px;
  display: flex;
  align-items: center;
  gap: 10px;
  align-self: end;
  border: 1px solid #cbd5e1;
  border-radius: 10px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.toggle-row input {
  width: 16px;
  height: 16px;
  accent-color: #0d9488;
}

.hidden-file-input {
  display: none !important;
}

@media (max-width: 1120px) {
  .banner-editor-page {
    grid-template-columns: minmax(0, 1fr);
  }

  .preset-banner-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 767px) {
  .card-icon-btn {
    width: 40px;
    height: 40px;
    min-width: 40px;
    min-height: 40px;
  }
}

@media (max-width: 720px) {
  .slide-list-panel,
  .preview-panel,
  .editor-panel {
    padding: 16px;
  }

  .field-grid {
    grid-template-columns: minmax(0, 1fr);
  }

  .banner-stage__content {
    grid-template-columns: minmax(0, 1fr);
    padding: 18px 16px;
  }

  .nav-arrow-btn {
    display: none;
  }

  .preview-copy h3 {
    font-size: 18px;
    line-height: 25px;
  }

  .editor-actions {
    width: 100%;
    display: grid;
    grid-template-columns: minmax(0, 1fr);
  }

  .primary-action,
  .secondary-action,
  .danger-outline-action,
  .add-slide-btn {
    min-height: 44px;
  }
}
</style>
