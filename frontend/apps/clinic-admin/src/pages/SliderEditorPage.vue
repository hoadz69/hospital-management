<script setup lang="ts">
import type { WebsiteSlider, WebsiteSliderMutationRequest } from "@clinic-saas/shared-types";
import { StatePanel } from "@clinic-saas/ui";
import {
  ArrowDown,
  ArrowRight,
  ArrowUp,
  ChevronLeft,
  ChevronRight,
  Eye,
  EyeOff,
  GripVertical,
  Image as ImageIcon,
  Plus,
  Save
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

type PageState = "loading" | "ready" | "error";
type SliderDraft = WebsiteSliderMutationRequest;

const pageState = ref<PageState>("loading");
const pageMessage = ref<string | undefined>();
const slides = ref<WebsiteSlider[]>([]);
const selectedSlideId = ref<string | null>(null);
const sliderActionStatus = ref("");
const isSavingSlider = ref(false);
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
    title: "Chăm sóc sức khỏe chủ động cho cả gia đình",
    subtitle: "Đội ngũ bác sĩ chuyên khoa giàu kinh nghiệm — đặt lịch khám nhanh trong 60 giây",
    imageUrl: "",
    ctaText: "Đặt lịch ngay",
    ctaUrl: "/booking",
    order: 1,
    isEnabled: true
  },
  {
    id: "fallback-doctors",
    tenantId: "local",
    title: "Đội ngũ bác sĩ chuyên khoa đầu ngành",
    subtitle: "Chuyên môn vững vàng, tư vấn tận tâm và lịch khám linh hoạt",
    imageUrl: "",
    ctaText: "Xem đội ngũ bác sĩ",
    ctaUrl: "/doctors",
    order: 2,
    isEnabled: true
  },
  {
    id: "fallback-screening",
    tenantId: "local",
    title: "Gói tầm soát sức khỏe tổng quát",
    subtitle: "Quy trình chuẩn y khoa, minh bạch chi phí trước khi thực hiện",
    imageUrl: "",
    ctaText: "Xem bảng giá dịch vụ",
    ctaUrl: "/services",
    order: 3,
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
    title: title.length > 0 ? title : "Biểu ngữ trang chủ",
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
    title: `Biểu ngữ trang chủ ${orderedSlides.value.length + 1}`,
    subtitle: "Thông điệp nổi bật giới thiệu dịch vụ phòng khám.",
    imageUrl: "/assets/clinic-slide-primary.webp",
    ctaText: "Đặt lịch khám",
    ctaUrl: "/booking",
    order: orderedSlides.value.length + 1,
    isEnabled: true
  };
}

async function createSlide() {
  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang tạo biểu ngữ mới...";

  try {
    const slider = await websiteSettingsClient.createSlider(buildNewSlidePayload());
    replaceSlide(slider);
    sliderActionStatus.value = `Đã tạo biểu ngữ "${slider.title}" thành công.`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không thể tạo biểu ngữ mới.";
  } finally {
    isSavingSlider.value = false;
  }
}

async function saveSelectedSlide() {
  if (!selectedSlide.value) {
    return;
  }

  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang lưu thay đổi biểu ngữ...";

  try {
    const slider = isFallbackSlide(selectedSlide.value)
      ? await websiteSettingsClient.createSlider(toSliderPayload())
      : await websiteSettingsClient.updateSlider(selectedSlide.value.id, toSliderPayload());
    replaceSlide(slider);
    sliderActionStatus.value = `Đã lưu biểu ngữ "${slider.title}" thành công.`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không thể lưu biểu ngữ.";
  } finally {
    isSavingSlider.value = false;
  }
}

async function disableSelectedSlide() {
  if (!selectedSlide.value) {
    return;
  }

  if (isFallbackSlide(selectedSlide.value)) {
    sliderActionStatus.value = "Vui lòng lưu biểu ngữ này trước khi tắt hiển thị.";
    return;
  }

  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang ẩn biểu ngữ...";

  try {
    const slider = await websiteSettingsClient.deleteSlider(selectedSlide.value.id);
    replaceSlide(slider);
    sliderActionStatus.value = `Đã ẩn biểu ngữ "${slider.title}".`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không thể ẩn biểu ngữ.";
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
  syncDraftFromSlide(nextSlide);
}

async function persistSlideOrder(direction: "previous" | "next") {
  const slidesToReorder = orderedSlides.value;
  const currentIndex = slidesToReorder.findIndex((slide) => slide.id === selectedSlide.value.id);
  const targetIndex = direction === "previous" ? currentIndex - 1 : currentIndex + 1;
  const targetSlide = slidesToReorder[targetIndex];

  if (currentIndex < 0 || !targetSlide) {
    sliderActionStatus.value = direction === "previous" ? "Biểu ngữ đang ở vị trí đầu tiên." : "Biểu ngữ đang ở vị trí cuối cùng.";
    return;
  }

  if (isFallbackSlide(selectedSlide.value) || isFallbackSlide(targetSlide)) {
    sliderActionStatus.value = "Vui lòng lưu các biểu ngữ mẫu trước khi đổi thứ tự.";
    return;
  }

  isSavingSlider.value = true;
  sliderActionStatus.value = "Đang cập nhật thứ tự hiển thị...";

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
    sliderActionStatus.value = `Đã cập nhật thứ tự hiển thị cho "${currentUpdated.title}".`;
  } catch (error) {
    sliderActionStatus.value = error instanceof Error ? error.message : "Không thể cập nhật thứ tự biểu ngữ.";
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
    pageMessage.value = error instanceof Error ? error.message : "Không thể tải danh sách slider trang chủ.";
  }
}

onMounted(loadSliderSettings);
</script>

<template>
  <section class="slider-editor-page" aria-labelledby="slider-editor-title">
    <StatePanel
      v-if="pageState === 'loading'"
      title="Đang tải danh sách Slider trang chủ"
      description="Hệ thống đang đọc các biểu ngữ trang chủ của phòng khám."
      tone="loading"
      busy
    />
    <StatePanel
      v-else-if="pageState === 'error'"
      title="Không tải được Slider trang chủ"
      :description="pageMessage ?? 'Vui lòng kiểm tra kết nối và thử lại.'"
      tone="danger"
    />

    <template v-else>
      <aside class="slide-list-panel" aria-label="Danh sách biểu ngữ trang chủ">
        <header>
          <h2 id="slider-editor-title">Danh sách biểu ngữ ({{ orderedSlides.length }})</h2>
          <button type="button" class="add-slide-btn" :disabled="isSavingSlider" @click="createSlide">
            <Plus :size="14" aria-hidden="true" />
            <span>Thêm biểu ngữ</span>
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
          <GripVertical :size="15" class="drag-handle" aria-hidden="true" />
          <span class="slide-thumb" aria-hidden="true">
            <ImageIcon :size="15" />
          </span>
          <span class="slide-copy">
            <strong>{{ slide.title }}</strong>
            <small>Vị trí {{ index + 1 }}</small>
          </span>
          <span
            class="visibility-badge"
            :data-enabled="slide.isEnabled"
            :title="slide.isEnabled ? 'Đang hiển thị' : 'Đang ẩn'"
          >
            <Eye v-if="slide.isEnabled" :size="13" aria-hidden="true" />
            <EyeOff v-else :size="13" aria-hidden="true" />
          </span>
        </button>
      </aside>

      <div class="editor-stack">
        <section class="editor-panel" aria-label="Chỉnh sửa biểu ngữ">
          <header class="editor-panel-header">
            <h2>Chỉnh sửa biểu ngữ #{{ selectedSlide.order }}</h2>
            <div class="editor-actions" aria-label="Thao tác biểu ngữ">
              <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="disableSelectedSlide">
                Ẩn biểu ngữ
              </button>
              <button type="button" class="primary-action" :disabled="isSavingSlider" @click="saveSelectedSlide">
                <Save :size="14" aria-hidden="true" />
                <span>Lưu biểu ngữ</span>
              </button>
            </div>
          </header>

          <label class="field-row">
            <span>Tiêu đề chính *</span>
            <input v-model.trim="sliderDraft.title" placeholder="Nhập tiêu đề nổi bật trên trang chủ" />
          </label>

          <label class="field-row">
            <span>Mô tả ngắn</span>
            <input v-model="sliderDraft.subtitle" placeholder="Nhập thông điệp giới thiệu phòng khám" />
          </label>

          <div class="field-row">
            <span>Đường dẫn hình nền *</span>
            <div class="image-picker">
              <span class="image-thumb" aria-hidden="true">
                <ImageIcon :size="18" />
              </span>
              <span>
                <strong>{{ sliderDraft.imageUrl || "/assets/clinic-slide-primary.webp" }}</strong>
                <small>Khuyến nghị ảnh ngang tỷ lệ 16:7, độ phân giải tối thiểu 1440×630px.</small>
              </span>
            </div>
            <input v-model.trim="sliderDraft.imageUrl" placeholder="/assets/clinic-slide-primary.webp" />
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>Nhãn nút kêu gọi (CTA)</span>
              <input v-model="sliderDraft.ctaText" placeholder="Ví dụ: Đặt lịch ngay" />
            </label>
            <label class="field-row">
              <span>Đường dẫn khi nhấn nút</span>
              <input v-model="sliderDraft.ctaUrl" placeholder="Ví dụ: /booking" />
            </label>
          </div>

          <div class="field-grid">
            <label class="field-row">
              <span>Thứ tự hiển thị</span>
              <input v-model.number="sliderDraft.order" min="1" type="number" />
            </label>
            <label class="toggle-row">
              <input v-model="sliderDraft.isEnabled" type="checkbox" />
              <span>Hiển thị trên Website phòng khám</span>
            </label>
          </div>
        </section>

        <section class="preview-panel" aria-label="Xem trước trình chiếu trang chủ">
          <header>
            <h2>Xem trước trình chiếu</h2>
            <span>Tự động chuyển sau 5 giây · Tạm dừng khi rê chuột</span>
          </header>

          <div class="slider-preview">
            <button type="button" class="nav-arrow-btn" aria-label="Biểu ngữ trước" @click="selectPreviewSlide('previous')">
              <ChevronLeft :size="18" aria-hidden="true" />
            </button>
            <div class="preview-copy">
              <h3>{{ sliderDraft.title || selectedSlide.title }}</h3>
              <p>{{ sliderDraft.subtitle || selectedSlide.subtitle || "Đội ngũ bác sĩ chuyên khoa tận tâm, đặt lịch dễ dàng" }}</p>
              <span class="preview-cta">
                {{ sliderDraft.ctaText || selectedSlide.ctaText || "Đặt lịch ngay" }}
                <ArrowRight :size="14" aria-hidden="true" />
              </span>
            </div>
            <button type="button" class="nav-arrow-btn" aria-label="Biểu ngữ tiếp theo" @click="selectPreviewSlide('next')">
              <ChevronRight :size="18" aria-hidden="true" />
            </button>
          </div>

          <div class="dots" aria-hidden="true">
            <span v-for="slide in orderedSlides" :key="slide.id" :class="{ active: selectedSlide.id === slide.id }"></span>
          </div>

          <div class="preview-order-actions" aria-label="Đổi thứ tự biểu ngữ">
            <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="persistSlideOrder('previous')">
              <ArrowUp :size="14" aria-hidden="true" />
              <span>Đưa lên trước</span>
            </button>
            <button type="button" class="secondary-action" :disabled="isSavingSlider" @click="persistSlideOrder('next')">
              <ArrowDown :size="14" aria-hidden="true" />
              <span>Đưa xuống sau</span>
            </button>
          </div>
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
  gap: 20px;
}

.slide-list-panel,
.editor-panel,
.preview-panel {
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: 14px;
  background: var(--color-surface-elevated, #ffffff);
  box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.slide-list-panel {
  display: grid;
  align-content: start;
  gap: 10px;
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
  color: var(--color-text-primary, #0f172a);
  font-size: 14px;
  font-weight: 800;
}

.add-slide-btn,
.primary-action {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 34px;
  border: 0;
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.add-slide-btn:hover:not(:disabled),
.primary-action:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0f766e);
}

.slide-row {
  min-width: 0;
  width: 100%;
  min-height: 68px;
  display: grid;
  grid-template-columns: 16px 46px minmax(0, 1fr) auto;
  align-items: center;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 10px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  text-align: left;
  cursor: pointer;
  transition: border-color 0.15s ease, background-color 0.15s ease;
}

.slide-row:hover {
  border-color: #99f6e4;
}

.slide-row--active {
  border-color: var(--color-brand-primary, #0d9488);
  background: #f0fdfa;
}

.drag-handle {
  color: #94a3b8;
}

.slide-thumb {
  width: 46px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: 7px;
  background: #ccfbf1;
  color: #0f766e;
}

.slide-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.slide-copy strong {
  overflow: hidden;
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.slide-copy small {
  color: #64748b;
  font-size: 11px;
}

.visibility-badge {
  width: 26px;
  height: 24px;
  display: grid;
  place-items: center;
  border-radius: 6px;
  background: #ecfdf5;
  color: #059669;
}

.visibility-badge[data-enabled="false"] {
  background: #f1f5f9;
  color: #64748b;
}

.editor-stack {
  min-width: 0;
  display: grid;
  gap: 18px;
}

.editor-panel {
  display: grid;
  gap: 16px;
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

.editor-panel h2,
.preview-panel h2 {
  color: #0f172a;
  font-size: 16px;
  font-weight: 800;
}

.secondary-action {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 34px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}

.secondary-action:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary, #0d9488);
}

button:disabled {
  cursor: not-allowed;
  opacity: 0.55;
}

.field-row {
  min-width: 0;
  display: grid;
  gap: 6px;
}

.field-row span {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
}

.field-row input {
  width: 100%;
  min-height: 40px;
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
}

.field-row input:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.image-picker {
  min-width: 0;
  display: grid;
  grid-template-columns: 52px minmax(0, 1fr);
  align-items: center;
  gap: 12px;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  padding: 10px 12px;
  background: #f8fafc;
}

.image-thumb {
  width: 52px;
  height: 38px;
  display: grid;
  place-items: center;
  border-radius: 7px;
  background: #ccfbf1;
  color: #0f766e;
}

.image-picker span:nth-child(2) {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.image-picker strong {
  color: #0f172a;
  font-size: 12px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.image-picker small {
  color: #64748b;
  font-size: 11px;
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
  border: 1px solid #cbd5e1;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #0f172a;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.toggle-row input {
  accent-color: var(--color-brand-primary, #0d9488);
}

.preview-panel {
  display: grid;
  gap: 14px;
  padding: 20px 24px;
}

.preview-panel header span {
  color: #64748b;
  font-size: 12px;
}

.slider-preview {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 14px;
  border-radius: 12px;
  padding: 24px 18px;
  background: linear-gradient(135deg, #0f172a 0%, #0f766e 100%);
  color: #ffffff;
}

.nav-arrow-btn {
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border: 1px solid rgba(255, 255, 255, 0.28);
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.12);
  color: #ffffff;
  cursor: pointer;
}

.nav-arrow-btn:hover {
  background: rgba(255, 255, 255, 0.24);
}

.preview-copy {
  min-width: 0;
  display: grid;
  gap: 8px;
}

.preview-copy h3 {
  font-size: 18px;
  font-weight: 800;
  line-height: 24px;
}

.preview-copy p {
  font-size: 13px;
  line-height: 20px;
  opacity: 0.9;
}

.preview-cta {
  justify-self: start;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  margin-top: 4px;
  border-radius: 8px;
  padding: 8px 14px;
  background: #ffffff;
  color: #0f766e;
  font-size: 13px;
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
  background: #cbd5e1;
}

.dots span.active {
  width: 22px;
  background: var(--color-brand-primary, #0d9488);
}

.preview-order-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 8px;
}

.slider-action-status {
  margin: 0;
  border: 1px solid #ccfbf1;
  border-radius: 10px;
  padding: 10px 14px;
  background: #f0fdfa;
  color: #0f766e;
  font-size: 13px;
  font-weight: 600;
}

@media (max-width: 960px) {
  .slider-editor-page {
    grid-template-columns: minmax(0, 1fr);
  }
}

@media (max-width: 640px) {
  .field-grid {
    grid-template-columns: minmax(0, 1fr);
  }
}
</style>
