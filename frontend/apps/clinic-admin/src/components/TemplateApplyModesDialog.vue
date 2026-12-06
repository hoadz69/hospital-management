<script setup lang="ts">
import { useFocusTrap, useReducedMotion } from "@clinic-saas/ui";
import { ArrowRight, Palette, X } from "lucide-vue-next";
import { computed, nextTick, onBeforeUnmount, ref, watch } from "vue";
import {
  defaultTemplateApplyMode,
  getDefaultSupportedTemplateApplyMode,
  getSupportedTemplateApplyModes,
  templateApplyModes,
  type TemplateApplyMode
} from "./templateApplyModesDialogModel";
import { translateTemplateDiffArea } from "./templateLibraryPresentation";

const props = defineProps<{
  open: boolean;
  templateName: string;
  supportedModes?: readonly string[];
  previewAreas?: readonly string[];
  previewSource?: "api" | "mock";
  palette?: readonly [string, string, string];
}>();

const emit = defineEmits<{
  close: [];
  confirm: [mode: TemplateApplyMode];
  modeChange: [mode: TemplateApplyMode];
}>();

const panelRef = ref<HTMLElement | null>(null);
const selectedMode = ref<TemplateApplyMode>(defaultTemplateApplyMode);
const previousBodyOverflow = ref<string | undefined>();
const { prefersReducedMotion } = useReducedMotion();

const supportedApplyModes = computed(() => getSupportedTemplateApplyModes(props.supportedModes));
const selectedModeDefinition = computed(
  () => supportedApplyModes.value.find((mode) => mode.id === selectedMode.value) ?? supportedApplyModes.value[0] ?? templateApplyModes[1]
);

const dialogTitle = computed(() => `Áp dụng mẫu giao diện ${props.templateName}`);
const afterPreviewStyle = computed(() => ({
  "--preview-primary": props.palette?.[0] ?? "#0D9488",
  "--preview-accent": props.palette?.[1] ?? "#14B8A6",
  "--preview-soft": props.palette?.[2] ?? "#CCFBF1"
}));
const diffAreas = computed(() => {
  const rawList =
    props.previewAreas && props.previewAreas.length > 0
      ? props.previewAreas.map(translateTemplateDiffArea)
      : selectedMode.value === "content"
        ? ["Nội dung trang chủ", "Dịch vụ mẫu", "Đội ngũ bác sĩ mẫu"]
        : selectedMode.value === "full"
          ? ["Bố cục trang chủ", "Bảng màu thương hiệu", "Nội dung mẫu"]
          : ["Bảng màu thương hiệu", "Phông chữ", "Khoảng cách bố cục"];

  return [...new Set(rawList)];
});

const focusTrap = useFocusTrap(panelRef, {
  restoreFocus: true,
  onEscape: () => emit("close")
});

function selectMode(mode: TemplateApplyMode): void {
  selectedMode.value = mode;
  emit("modeChange", mode);
}

function confirmMode(): void {
  emit("confirm", selectedMode.value);
}

watch(
  () => props.open,
  async (open) => {
    if (typeof document !== "undefined") {
      if (open) {
        previousBodyOverflow.value = document.body.style.overflow;
        document.body.style.overflow = "hidden";
      } else if (previousBodyOverflow.value !== undefined) {
        document.body.style.overflow = previousBodyOverflow.value;
        previousBodyOverflow.value = undefined;
      }
    }

    if (open) {
      selectedMode.value = getDefaultSupportedTemplateApplyMode(props.supportedModes);
      emit("modeChange", selectedMode.value);
      await nextTick();
      focusTrap.activate();
    } else {
      focusTrap.deactivate();
    }
  },
  { immediate: true }
);

onBeforeUnmount(() => {
  focusTrap.deactivate();

  if (typeof document !== "undefined" && previousBodyOverflow.value !== undefined) {
    document.body.style.overflow = previousBodyOverflow.value;
  }
});
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="template-apply-dialog"
      :class="{ 'template-apply-dialog--reduced-motion': prefersReducedMotion }"
      @click.self="$emit('close')"
    >
      <section
        ref="panelRef"
        class="template-apply-dialog__panel"
        role="dialog"
        aria-modal="true"
        aria-labelledby="template-apply-title"
        tabindex="-1"
      >
        <header class="template-apply-dialog__header">
          <div class="template-apply-dialog__icon" aria-hidden="true">
            <Palette :size="28" :stroke-width="2" />
          </div>
          <div>
            <h2 id="template-apply-title">{{ dialogTitle }}</h2>
            <p>Chọn phương thức áp dụng mẫu giao diện phù hợp với phòng khám.</p>
          </div>
          <button class="template-apply-dialog__close" type="button" aria-label="Đóng hộp thoại" @click="$emit('close')">
            <X :size="18" />
          </button>
        </header>

        <div class="template-apply-dialog__modes" role="radiogroup" aria-label="Chọn cách áp dụng mẫu giao diện">
          <button
            v-for="mode in supportedApplyModes"
            :key="mode.id"
            class="template-apply-dialog__mode"
            :class="{ 'template-apply-dialog__mode--selected': selectedMode === mode.id }"
            :data-tone="mode.tone"
            :aria-checked="selectedMode === mode.id"
            type="button"
            role="radio"
            @click="selectMode(mode.id)"
          >
            <span class="template-apply-dialog__radio" aria-hidden="true">
              <span v-if="selectedMode === mode.id"></span>
            </span>
            <strong>{{ mode.title }}</strong>
            <span>{{ mode.description }}</span>
            <small>{{ mode.badge }}</small>
          </button>
        </div>

        <section class="template-apply-dialog__diff" aria-labelledby="template-apply-diff-title">
          <h3 id="template-apply-diff-title">Xem trước các thay đổi</h3>
          <div class="template-apply-dialog__diff-grid">
            <article class="template-apply-dialog__diff-card">
              <span>Trước (hiện tại)</span>
              <div class="template-apply-dialog__mini">
                <strong>Biểu ngữ hiện tại · Be Vietnam Pro</strong>
                <div>
                  <i></i>
                  <i></i>
                  <i></i>
                </div>
              </div>
            </article>

            <article
              class="template-apply-dialog__diff-card template-apply-dialog__diff-card--after"
              :style="afterPreviewStyle"
            >
              <span>Sau ({{ selectedModeDefinition.title }})</span>
              <div class="template-apply-dialog__mini template-apply-dialog__mini--after">
                <strong>{{ selectedMode === "content" ? "Giữ giao diện · Nạp nội dung mẫu" : "Bảng màu mới · Be Vietnam Pro" }}</strong>
                <div>
                  <i></i>
                  <i></i>
                  <i></i>
                </div>
              </div>
            </article>
          </div>
          <ul class="template-apply-dialog__diff-list" aria-label="Vùng thay đổi dự kiến">
            <li v-for="area in diffAreas" :key="area">{{ area }}</li>
          </ul>
        </section>

        <footer class="template-apply-dialog__footer">
          <button type="button" class="template-apply-dialog__cancel" @click="$emit('close')">Hủy</button>
          <button type="button" class="template-apply-dialog__confirm" @click="confirmMode">
            <span>{{ selectedModeDefinition.actionLabel }}</span>
            <ArrowRight :size="15" aria-hidden="true" />
          </button>
        </footer>
      </section>
    </div>
  </Teleport>
</template>

<style scoped>
.template-apply-dialog {
  position: fixed;
  inset: 0;
  z-index: 120;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 32px;
  background: color-mix(in srgb, var(--color-admin-sidebar) 70%, transparent);
}

.template-apply-dialog__panel {
  width: min(1136px, calc(100vw - 64px));
  max-height: calc(100vh - 64px);
  display: grid;
  gap: 24px;
  overflow: hidden auto;
  border-radius: 20px;
  padding: 32px 36px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-3);
  outline: none;
}

.template-apply-dialog__header {
  min-width: 0;
  display: grid;
  grid-template-columns: 80px minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
}

.template-apply-dialog__icon {
  width: 68px;
  height: 68px;
  display: grid;
  place-items: center;
  border-radius: 16px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0d9488;
}

.template-apply-dialog h2,
.template-apply-dialog h3,
.template-apply-dialog p,
.template-apply-dialog strong,
.template-apply-dialog small {
  margin: 0;
}

.template-apply-dialog h2 {
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
  font-size: 22px;
  line-height: 28px;
}

.template-apply-dialog__header p {
  margin-top: 4px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 18px;
}

.template-apply-dialog__close {
  width: 40px;
  height: 40px;
  display: grid;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  background: #ffffff;
  color: var(--color-text-secondary);
  cursor: pointer;
  transition: border-color 140ms ease, color 140ms ease, background-color 140ms ease;
}

.template-apply-dialog__close:hover {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.template-apply-dialog__modes {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.template-apply-dialog__mode {
  min-width: 0;
  min-height: 160px;
  display: grid;
  align-content: start;
  gap: 12px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  padding: 22px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  text-align: left;
  cursor: pointer;
  transition: border-color 150ms ease, background-color 150ms ease, box-shadow 150ms ease;
}

.template-apply-dialog__mode:hover:not(.template-apply-dialog__mode--selected) {
  border-color: #99f6e4;
  background: #f8fafc;
}

.template-apply-dialog__mode--selected {
  border: 2px solid var(--color-brand-primary);
  padding: 23px;
  background: color-mix(in srgb, var(--color-brand-primary) 6%, var(--color-surface-elevated));
}

.template-apply-dialog__radio {
  width: 20px;
  height: 20px;
  display: grid;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: 999px;
  background: var(--color-surface-elevated);
}

.template-apply-dialog__mode--selected .template-apply-dialog__radio {
  border-color: var(--color-brand-primary);
}

.template-apply-dialog__radio span {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  background: var(--color-brand-primary);
}

.template-apply-dialog__mode strong {
  color: var(--color-text-primary);
  font-size: 16px;
  line-height: 20px;
}

.template-apply-dialog__mode > span:not(.template-apply-dialog__radio) {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.template-apply-dialog__mode small {
  justify-self: start;
  border-radius: 6px;
  padding: 6px 10px;
  background: var(--color-surface-muted);
  font-size: 11px;
  line-height: 14px;
  font-weight: 700;
}

.template-apply-dialog__mode[data-tone="danger"] small {
  color: var(--color-status-danger);
}

.template-apply-dialog__mode[data-tone="success"] small {
  color: var(--color-status-success);
}

.template-apply-dialog__mode[data-tone="info"] small {
  color: var(--color-status-info);
}

.template-apply-dialog__diff {
  display: grid;
  gap: 12px;
}

.template-apply-dialog__diff h3 {
  color: var(--color-text-primary);
  font-size: 13px;
  line-height: 17px;
}

.template-apply-dialog__diff-grid {
  min-width: 0;
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 16px;
}

.template-apply-dialog__diff-card {
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 16px;
  background: var(--color-surface-muted);
}

.template-apply-dialog__diff-card--after {
  border-color: var(--preview-primary, #0d9488);
  background: color-mix(in srgb, var(--preview-soft, #ccfbf1) 32%, #ffffff);
}

.template-apply-dialog__diff-card > span {
  justify-self: start;
  border-radius: 4px;
  padding: 2px 6px;
  background: var(--color-text-secondary);
  color: var(--color-on-brand);
  font-size: 9px;
  line-height: 12px;
  font-weight: 700;
}

.template-apply-dialog__diff-card--after > span {
  background: var(--preview-primary, #0d9488);
}

.template-apply-dialog__diff-list {
  min-width: 0;
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  margin: 0;
  padding: 0;
  list-style: none;
}

.template-apply-dialog__diff-list li {
  border: 1px solid var(--color-border-subtle);
  border-radius: 4px;
  padding: 4px 8px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  line-height: 14px;
  font-weight: 700;
}

.template-apply-dialog__mini {
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 8px;
  background: var(--color-surface-elevated);
}

.template-apply-dialog__mini strong {
  min-height: 50px;
  display: grid;
  place-items: center;
  border-radius: 4px;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  color: var(--color-text-primary);
  font-size: 9px;
  line-height: 12px;
}

.template-apply-dialog__mini--after strong {
  background: var(--preview-primary, #0d9488);
  color: #ffffff;
}

.template-apply-dialog__mini div {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 4px;
}

.template-apply-dialog__mini i {
  height: 32px;
  border-radius: 4px;
  background: var(--color-surface-muted);
}

.template-apply-dialog__mini--after i {
  background: var(--preview-soft, #ccfbf1);
}

.template-apply-dialog__footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
}

.template-apply-dialog__cancel,
.template-apply-dialog__confirm {
  min-height: 44px;
  border-radius: 12px;
  padding: 0 24px;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.template-apply-dialog__cancel {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.template-apply-dialog__cancel:hover {
  border-color: #0d9488;
  color: #0f766e;
  background: #f0fdfa;
}

.template-apply-dialog__confirm {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border: 0;
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.template-apply-dialog__confirm:hover {
  background: var(--color-brand-primary-strong, #0f766e);
}

@media (max-width: 900px) {
  .template-apply-dialog__modes,
  .template-apply-dialog__diff-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .template-apply-dialog {
    align-items: flex-start;
    padding: 16px;
  }

  .template-apply-dialog__panel {
    width: 100%;
    max-height: calc(100vh - 32px);
    gap: 20px;
    border-radius: 16px;
    padding: 20px;
  }

  .template-apply-dialog__header {
    grid-template-columns: 56px minmax(0, 1fr) auto;
  }

  .template-apply-dialog__icon {
    width: 56px;
    height: 56px;
    font-size: 22px;
  }

  .template-apply-dialog h2 {
    font-size: 18px;
    line-height: 24px;
  }

  .template-apply-dialog__mode {
    min-height: 0;
    padding: 18px;
  }

  .template-apply-dialog__mode--selected {
    padding: 17px;
  }

  .template-apply-dialog__footer {
    display: grid;
    grid-template-columns: 1fr;
  }
}

@media (prefers-reduced-motion: reduce) {
  .template-apply-dialog,
  .template-apply-dialog__panel {
    scroll-behavior: auto;
  }
}
</style>
