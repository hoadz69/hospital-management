<script setup lang="ts">
import type { WebsiteSlider, WebsiteSliderMutationRequest } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import { computed, onMounted, ref } from "vue";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PageState = "loading" | "ready" | "error";
type SliderDraft = WebsiteSliderMutationRequest;
type SliderPreviewDraft = {
  direction: "previous" | "next";
  slideId: string;
  slideTitle: string;
  order: number;
  statusMessage: string;
};

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const slides = ref<WebsiteSlider[]>([]);
const selectedSlideId = ref<string | null>(null);
const sliderActionStatus = ref("");
const isSavingSlider = ref(false);
const sliderPreviewDraft = ref<SliderPreviewDraft | null>(null);
const sliderDraft = ref<SliderDraft>({
  title: "",
  subtitle: null,
  imageUrl: "",
  ctaText: null,
  ctaUrl: null,
  order: 1,
  isEnabled: true
});

const fallbackSlides: WebsiteSlider[] = [
  {
    id: "fallback-welcome",
    tenantId: "local",
    title: "Welcome to ClinicOS",
    subtitle: "Đội ngũ bác sĩ chuyên khoa với hơn 12 năm kinh nghiệm",
    imageUrl: "",
    ctaText: "Đặt lịch ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  },
  {
    id: "fallback-doctors",
    tenantId: "local",
    title: "Đội ngũ bác sĩ",
    subtitle: "Chuyên khoa tận tâm, lịch khám linh hoạt",
    imageUrl: "",
    ctaText: "Xem bác sĩ",
    ctaUrl: "/doctors",
    order: 2,
    isEnabled: true
  },
  {
    id: "fallback-screening",
    tenantId: "local",
    title: "Tầm soát ung thư miễn phí",
    subtitle: "Ưu đãi cho khách hàng đặt lịch trong tháng này",
    imageUrl: "",
    ctaText: "Xem chương trình",
    ctaUrl: "/services",
    order: 3,
    isEnabled: true
  },
  {
    id: "fallback-promo",
    tenantId: "local",
    title: "Khuyến mãi tháng 5",
    subtitle: "Các gói khám tổng quát với chi phí tối ưu",
    imageUrl: "",
    ctaText: "Xem ưu đãi",
    ctaUrl: "/pricing",
    order: 4,
    isEnabled: false
  },
  {
    id: "fallback-vaccine",
    tenantId: "local",
    title: "Chương trình tiêm chủng",
    subtitle: "Nhắc lịch và theo dõi hồ sơ tiêm chủng dễ dàng",
    imageUrl: "",
    ctaText: "Đặt lịch",
    ctaUrl: "/booking",
    order: 5,
    isEnabled: true
  }
];

const orderedSlides = computed(() =>
  [...(slides.value.length > 0 ? slides.value : fallbackSlides)].sort((left, right) => left.order - right.order)
);

const selectedSlide = computed(() => {
  const targetId = selectedSlideId.value ?? orderedSlides.value[0]?.id;
  return orderedSlides.value.find((slide) => slide.id === targetId) ?? orderedSlides.value[0] ?? fallbackSlides[0];
});

function selectSlide(slide: WebsiteSlider) {
  selectedSlideId.value = slide.id;
  sliderPreviewDraft.value = null;
  syncDraftFromSlide(slide);
}

function toNullableTrimmed(value: string | null) {
  const normalized = value?.trim() ?? "";
  return normalized.length > 0 ? normalized : null;
}

function toSliderDraft(slide: WebsiteSlider): SliderDraft {
  return {
    title: slide.title,
    subtitle: slide.subtitle,
    imageUrl: slide.imageUrl,
    ctaText: slide.ctaText,
    ctaUrl: slide.ctaUrl,
    order: slide.order,
    isEnabled: slide.isEnabled
  };
}

function syncDraftFromSlide(slide: WebsiteSlider) {
  sliderDraft.value = toSliderDraft(slide);
}

function toSliderPayload(): SliderDraft {
  const title = sliderDraft.value.title.trim();
  return {
    title: title.length > 0 ? title : "Slide homepage",
    subtitle: toNullableTrimmed(sliderDraft.value.subtitle),
    imageUrl: sliderDraft.value.imageUrl.trim() || "/assets/clinic-slide-primary.webp",
    ctaText: toNullableTrimmed(sliderDraft.value.ctaText),
    ctaUrl: toNullableTrimmed(sliderDraft.value.ctaUrl),
    order: Number.isFinite(Number(sliderDraft.value.order)) ? Number(sliderDraft.value.order) : selectedSlide.value.order,
    isEnabled: sliderDraft.value.isEnabled
  };
}

function replaceSlide(slider: WebsiteSlider) {
  const existingIndex = slides.value.findIndex((item) => item.id === slider.id);
  if (existingIndex >= 0) {
    slides.value = slides.value.map((item) => (item.id === slider.id ? slider : item));
  } else {
    slides.value = [...slides.value, slider];
  }

  selectedSlideId.value = slider.id;
  syncDraftFromSlide(slider);
}

function isFallbackSlide(slider: WebsiteSlider) {
  return slider.id.startsWith("fallback-");
}

function buildNewSlidePayload(): SliderDraft {
  return {
    title: `Slide homepage ${orderedSlides.value.length + 1}`,
    subtitle: "Thong diep noi bat cho public website.",
    imageUrl: "/assets/clinic-slide-primary.webp",
    ctaText: "Dat lich",
    ctaUrl: "/booking",
    order: orderedSlides.value.length + 1,
    isEnabled: true
  };
}

async function createSlide() {
  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang tạo slide mới qua Website CMS...";

  try {
    const slider = await websiteSettingsClient.createSlider(buildNewSlidePayload());
    replaceSlide(slider);
    sliderActionStatus.value = `Đã tạo slide "${slider.title}" qua Website CMS.`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không tạo được slide mới.";
  } finally {
    isSavingSlider.value = false;
  }
}

async function saveSelectedSlide() {
  if (!selectedSlide.value) {
    return;
  }

  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang lưu slide qua Website CMS...";

  try {
    const slider = isFallbackSlide(selectedSlide.value)
      ? await websiteSettingsClient.createSlider(toSliderPayload())
      : await websiteSettingsClient.updateSlider(selectedSlide.value.id, toSliderPayload());
    replaceSlide(slider);
    sliderActionStatus.value = `Đã lưu slide "${slider.title}" qua Website CMS.`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không lưu được slide.";
  } finally {
    isSavingSlider.value = false;
  }
}

async function disableSelectedSlide() {
  if (!selectedSlide.value) {
    return;
  }

  if (isFallbackSlide(selectedSlide.value)) {
    sliderActionStatus.value = "Slide mẫu chưa tồn tại trong Website CMS; hãy lưu slide trước khi tắt.";
    return;
  }

  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang tắt slide qua Website CMS...";

  try {
    const slider = await websiteSettingsClient.deleteSlider(selectedSlide.value.id);
    replaceSlide(slider);
    sliderActionStatus.value = `Đã tắt slide "${slider.title}".`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không tắt được slide.";
  } finally {
    isSavingSlider.value = false;
  }
}

function selectPreviewSlide(direction: "previous" | "next") {
  const slidesToNavigate = orderedSlides.value;
  const currentIndex = slidesToNavigate.findIndex((slide) => slide.id === selectedSlide.value.id);
  const fallbackIndex = currentIndex < 0 ? 0 : currentIndex;
  const offset = direction === "previous" ? -1 : 1;
  const nextIndex = (fallbackIndex + offset + slidesToNavigate.length) % slidesToNavigate.length;
  const nextSlide = slidesToNavigate[nextIndex];

  if (!nextSlide) {
    return;
  }

  selectedSlideId.value = nextSlide.id;
  sliderPreviewDraft.value = {
    direction,
    slideId: nextSlide.id,
    slideTitle: nextSlide.title,
    order: nextSlide.order,
    statusMessage:
      `Dang preview ${nextSlide.title} bang dieu huong ${direction}; chua luu thu tu/autoplay vao Website CMS.`
  };
  sliderActionStatus.value = sliderPreviewDraft.value.statusMessage;
}

async function persistSlideOrder(direction: "previous" | "next") {
  const slidesToReorder = orderedSlides.value;
  const currentIndex = slidesToReorder.findIndex((slide) => slide.id === selectedSlide.value.id);
  const targetIndex = direction === "previous" ? currentIndex - 1 : currentIndex + 1;
  const targetSlide = slidesToReorder[targetIndex];

  if (currentIndex < 0 || !targetSlide) {
    sliderActionStatus.value = direction === "previous" ? "Slide đã ở đầu danh sách." : "Slide đã ở cuối danh sách.";
    return;
  }

  if (isFallbackSlide(selectedSlide.value) || isFallbackSlide(targetSlide)) {
    sliderActionStatus.value = "Slide mẫu chưa tồn tại trong Website CMS; hãy lưu slide trước khi đổi thứ tự.";
    return;
  }

  isSavingSlider.value = true;
  sliderPreviewDraft.value = null;
  sliderActionStatus.value = "Đang lưu thứ tự slide qua Website CMS...";

  const currentPayload: SliderDraft = {
    ...toSliderDraft(selectedSlide.value),
    order: targetSlide.order
  };
  const targetPayload: SliderDraft = {
    ...toSliderDraft(targetSlide),
    order: selectedSlide.value.order
  };

  try {
    const [currentUpdated, targetUpdated] = await Promise.all([
      websiteSettingsClient.updateSlider(selectedSlide.value.id, currentPayload),
      websiteSettingsClient.updateSlider(targetSlide.id, targetPayload)
    ]);
    replaceSlide(currentUpdated);
    replaceSlide(targetUpdated);
    selectedSlideId.value = currentUpdated.id;
    syncDraftFromSlide(currentUpdated);
    sliderActionStatus.value = `Đã lưu thứ tự "${currentUpdated.title}" và "${targetUpdated.title}" qua Website CMS.`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không lưu được thứ tự slide.";
  } finally {
    isSavingSlider.value = false;
  }
}

async function loadSliderSettings() {
  pageState.value = "loading";
  pageMessage.value = undefined;

  try {
    const snapshot = await websiteSettingsClient.loadWebsiteSettings();
    slides.value = snapshot.sliders.length > 0 ? snapshot.sliders : fallbackSlides;
    selectedSlideId.value = slides.value[0]?.id ?? fallbackSlides[0].id;
    syncDraftFromSlide(slides.value[0] ?? fallbackSlides[0]);
    pageState.value = "ready";
  } catch (error) {
    pageState.value = "error";
    pageMessage.value = error instanceof Error ? error.message : "Không tải được slider từ Website CMS.";
  }
}

onMounted(loadSliderSettings);
</script>

<template>
  <section class="slider-editor-page" aria-labelledby="slider-editor-title">
    <StatePanel
      v-if="pageState === 'loading'"
      title="Đang tải Slider Editor"
      description="Clinic Admin đang đọc danh sách slider từ Website CMS client."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được Slider Editor"
      :description="pageMessage ?? 'Kiểm tra tenant context hoặc API gateway rồi thử lại.'"
      tone="danger"
    />

    <template v-else>
      <aside class="slide-list-panel" aria-label="Slides">
        <header>
          <h2 id="slider-editor-title">Slides ({{ orderedSlides.length }})</h2>
          <button type="button" :disabled="isSavingSlider" @click="createSlide">
            <span aria-hidden="true">+</span> Thêm slide
          </button>
        </header>

        <button
          v-for="(slide, index) in orderedSlides"
          :key="slide.id"
          class="slide-row"
          :class="{ 'slide-row--active': selectedSlide.id === slide.id }"
          type="button"
          @click="selectSlide(slide)"
        >
          <span class="drag-handle" aria-hidden="true">≡</span>
          <span class="slide-thumb" aria-hidden="true"></span>
          <span class="slide-copy">
            <strong>{{ slide.title }}</strong>
            <small>Slide {{ index + 1 }}</small>
          </span>
          <span class="visibility-badge" :data-enabled="slide.isEnabled" aria-hidden="true">
            {{ slide.isEnabled ? "👁" : "×" }}
          </span>
          <span class="row-menu" aria-hidden="true">⋮</span>
        </button>
      </aside>

      <div class="editor-stack">
        <section class="editor-panel" aria-label="Chỉnh sửa slide">
          <header class="editor-panel-header">
            <h2>Chỉnh sửa slide {{ selectedSlide.order }} — {{ selectedSlide.title }}</h2>
            <div class="editor-actions" aria-label="Slider actions">
              <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="disableSelectedSlide">
                Tắt slide
              </button>
              <button type="button" :disabled="isSavingSlider" @click="saveSelectedSlide">Lưu slide</button>
            </div>
          </header>

          <label class="field-row">
            <span>Tiêu đề *</span>
            <input v-model.trim="sliderDraft.title" />
          </label>

          <label class="field-row">
            <span>Phụ đề</span>
            <input v-model="sliderDraft.subtitle" />
          </label>

          <div class="field-row">
            <span>URL hình nền *</span>
            <div class="image-picker">
              <span class="image-thumb" aria-hidden="true"></span>
              <span>
                <strong>{{ sliderDraft.imageUrl || "/assets/clinic-slide-primary.webp" }}</strong>
                <small>Website CMS slider API lưu URL ảnh; upload media riêng là slice sau.</small>
              </span>
            </div>
            <input v-model.trim="sliderDraft.imageUrl" />
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>CTA label</span>
              <input v-model="sliderDraft.ctaText" />
            </label>
            <label class="field-row">
              <span>CTA URL</span>
              <input v-model="sliderDraft.ctaUrl" />
            </label>
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>Thứ tự</span>
              <input v-model.number="sliderDraft.order" min="1" type="number" />
            </label>
            <label class="toggle-row">
              <input v-model="sliderDraft.isEnabled" type="checkbox" />
              <span>Hiển thị trên public website</span>
            </label>
          </div>
        </section>

        <section class="preview-panel" aria-label="Live preview slider">
          <header>
            <h2>Live preview slider</h2>
            <span>Auto-play 5s · Pause on hover</span>
          </header>

          <div class="slider-preview">
            <button type="button" aria-label="Previous slide" @click="selectPreviewSlide('previous')">‹</button>
            <div class="preview-copy">
              <h3>{{ selectedSlide.title }}</h3>
              <p>{{ selectedSlide.subtitle ?? "Đội ngũ bác sĩ chuyên khoa với hơn 12 năm kinh nghiệm" }}</p>
              <a :href="selectedSlide.ctaUrl ?? '/booking'">{{ selectedSlide.ctaText ?? "Đặt lịch ngay" }} →</a>
            </div>
            <button type="button" aria-label="Next slide" @click="selectPreviewSlide('next')">›</button>
          </div>

          <div class="dots" aria-hidden="true">
            <span v-for="slide in orderedSlides" :key="slide.id" :class="{ active: selectedSlide.id === slide.id }"></span>
          </div>

          <div class="preview-order-actions" aria-label="Lưu thứ tự slide">
            <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="persistSlideOrder('previous')">
              Đưa lên trước
            </button>
            <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="persistSlideOrder('next')">
              Đưa xuống sau
            </button>
          </div>
        </section>

        <section v-if="sliderPreviewDraft" class="slider-preview-draft-card" aria-labelledby="slider-preview-draft-title">
          <p>Local preview navigation</p>
          <h2 id="slider-preview-draft-title">{{ sliderPreviewDraft.slideTitle }}</h2>
          <span>Slide {{ sliderPreviewDraft.order }} · {{ sliderPreviewDraft.direction }}</span>
          <small>{{ sliderPreviewDraft.slideId }}</small>
          <strong>{{ sliderPreviewDraft.statusMessage }}</strong>
        </section>

        <p v-if="sliderActionStatus" class="slider-action-status" role="status" aria-live="polite">
          {{ sliderActionStatus }}
        </p>
      </div>
    </template>
  </section>
</template>

<style scoped>
.slider-editor-page {
  min-width: 0;
  display: grid;
  grid-template-columns: 320px minmax(0, 1fr);
  align-items: start;
  gap: 24px;
}

.slide-list-panel,
.editor-panel,
.preview-panel {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  overflow: hidden;
}

.slide-list-panel {
  min-height: min(760px, calc(100vh - 176px));
  display: grid;
  align-content: start;
  gap: 8px;
  padding: 20px;
}

.slide-list-panel header,
.preview-panel header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.slide-list-panel h2,
.editor-panel h2,
.preview-panel h2,
.preview-panel header span,
.slide-copy strong,
.slide-copy small,
.field-row span,
.image-picker strong,
.image-picker small,
.preview-copy h3,
.preview-copy p {
  margin: 0;
}

.slide-list-panel h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.slide-list-panel header button {
  min-height: 30px;
  border: 0;
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 700;
}

.slide-row {
  min-width: 0;
  width: 100%;
  min-height: 76px;
  display: grid;
  grid-template-columns: 14px 60px minmax(0, 1fr) auto 13px;
  align-items: center;
  gap: 10px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  text-align: left;
}

.slide-row--active {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
}

.drag-handle,
.row-menu {
  color: var(--color-text-muted);
  text-align: center;
}

.slide-thumb {
  width: 60px;
  height: 36px;
  border-radius: 6px;
  background: color-mix(in srgb, var(--color-brand-primary) 14%, var(--color-surface-muted));
}

.slide-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.slide-copy strong {
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 11px;
  line-height: 14px;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.slide-copy small {
  color: var(--color-text-muted);
  font-size: 9px;
  line-height: 12px;
}

.visibility-badge {
  min-width: 24px;
  min-height: 20px;
  display: grid;
  place-items: center;
  border-radius: 4px;
  background: var(--color-status-success);
  color: var(--color-on-brand);
  font-size: 10px;
}

.visibility-badge[data-enabled="false"] {
  background: var(--color-text-muted);
}

.editor-stack {
  min-width: 0;
  display: grid;
  gap: 16px;
}

.editor-panel {
  display: grid;
  gap: 14px;
  padding: 24px 28px;
}

.editor-panel-header,
.editor-actions {
  min-width: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.editor-panel h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.editor-actions button {
  min-height: 34px;
  border: 0;
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-size: 11px;
  font-weight: 700;
}

.editor-actions .secondary-action {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.slide-list-panel header button:disabled,
.editor-actions button:disabled {
  cursor: not-allowed;
  opacity: 0.62;
}

.field-row {
  min-width: 0;
  display: grid;
  gap: 4px;
}

.field-row span {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 15px;
  font-weight: 700;
}

.field-row input {
  width: 100%;
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 14px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 13px;
}

.image-picker {
  min-width: 0;
  min-height: 60px;
  display: grid;
  grid-template-columns: 64px minmax(0, 1fr);
  align-items: center;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-muted));
}

.image-thumb {
  width: 64px;
  height: 40px;
  border-radius: 6px;
  background: color-mix(in srgb, var(--color-brand-primary) 28%, var(--color-surface-muted));
}

.image-picker span:nth-child(2) {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.image-picker strong {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 15px;
}

.image-picker small {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
}

.image-picker button {
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 6px 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 700;
}

.slider-action-status {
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

.slider-preview-draft-card {
  display: grid;
  gap: 8px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.slider-preview-draft-card p,
.slider-preview-draft-card h2,
.slider-preview-draft-card span,
.slider-preview-draft-card small,
.slider-preview-draft-card strong {
  margin: 0;
}

.slider-preview-draft-card p {
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 900;
  line-height: 15px;
  text-transform: uppercase;
}

.slider-preview-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
  line-height: 22px;
}

.slider-preview-draft-card span,
.slider-preview-draft-card small,
.slider-preview-draft-card strong {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  line-height: 18px;
}

.slider-preview-draft-card strong {
  color: var(--color-text-primary);
}

.field-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.toggle-row {
  min-height: 40px;
  display: flex;
  align-items: center;
  gap: 10px;
  align-self: end;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 700;
}

.toggle-row input {
  width: 16px;
  height: 16px;
  accent-color: var(--color-brand-primary);
}

.schedule-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto minmax(0, 1fr);
  align-items: center;
  gap: 12px;
}

.schedule-row span {
  min-height: 40px;
  display: flex;
  align-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 400;
}

.schedule-row strong {
  color: var(--color-text-secondary);
  font-size: 14px;
}

.preview-panel {
  display: grid;
  gap: 8px;
  padding: 16px 20px;
}

.preview-panel h2 {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 16px;
}

.preview-panel header span {
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
}

.slider-preview {
  min-height: 280px;
  display: grid;
  grid-template-columns: 40px minmax(0, 1fr) 40px;
  align-items: center;
  gap: 16px;
  border-radius: 12px;
  padding: 32px;
  background: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-surface-muted));
}

.slider-preview > button {
  width: 40px;
  height: 40px;
  border: 0;
  border-radius: 999px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 700;
}

.preview-copy {
  min-width: 0;
  display: grid;
  justify-items: start;
  gap: 8px;
  color: var(--color-on-brand);
}

.preview-copy h3 {
  color: var(--color-on-brand);
  font-size: 28px;
  line-height: 34px;
}

.preview-copy p {
  color: var(--color-on-brand);
  font-size: 14px;
  line-height: 18px;
}

.preview-copy a {
  border-radius: 8px;
  padding: 8px 16px;
  background: var(--color-brand-secondary);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 700;
}

.dots {
  display: flex;
  justify-content: center;
  gap: 6px;
}

.dots span {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: var(--color-text-muted);
}

.dots span.active {
  width: 24px;
  background: var(--color-brand-primary);
}

.preview-order-actions {
  display: flex;
  justify-content: center;
  gap: 10px;
  padding-top: 16px;
  flex-wrap: wrap;
}

@media (max-width: 1180px) {
  .slider-editor-page {
    grid-template-columns: 1fr;
  }

  .slide-list-panel {
    min-height: 0;
  }
}

@media (max-width: 760px) {
  .slider-editor-page,
  .editor-stack {
    gap: 16px;
  }

  .editor-panel {
    padding: 20px;
  }

  .field-grid,
  .schedule-row,
  .image-picker,
  .slider-preview {
    grid-template-columns: 1fr;
  }

  .slider-preview {
    justify-items: start;
    padding: 24px;
  }

  .preview-copy h3 {
    font-size: 22px;
    line-height: 28px;
  }
}
</style>
