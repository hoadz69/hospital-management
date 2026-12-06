<script setup lang="ts">
import { useFocusTrap, useReducedMotion } from "@clinic-saas/ui";
import { Info, Rocket, X } from "lucide-vue-next";
import { computed, nextTick, onBeforeUnmount, ref, watch } from "vue";
import {
  builderPublishChanges,
  builderPublishDialog,
  type BuilderPublishChangeTone
} from "./websiteBuilderPublishModel";

const props = defineProps<{
  open: boolean;
}>();

const emit = defineEmits<{
  close: [];
  confirm: [];
}>();

const panelRef = ref<HTMLElement | null>(null);
const previousBodyOverflow = ref<string | undefined>();
const { prefersReducedMotion } = useReducedMotion();

const dialogTitle = computed(() => `Xuất bản phiên bản v${builderPublishDialog.version}?`);
const dialogDescription = computed(
  () =>
    `Bản nháp sẽ được xuất bản lên tên miền ${builderPublishDialog.domain} để bệnh nhân và khách truy cập có thể xem ngay.`
);

const focusTrap = useFocusTrap(panelRef, {
  restoreFocus: true,
  onEscape: () => emit("close")
});

function changeClass(tone: BuilderPublishChangeTone) {
  return `publish-change publish-change--${tone}`;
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
      class="builder-publish-dialog"
      :class="{ 'builder-publish-dialog--reduced-motion': prefersReducedMotion }"
      @click.self="$emit('close')"
    >
      <section
        ref="panelRef"
        class="builder-publish-dialog__panel"
        role="dialog"
        aria-modal="true"
        aria-labelledby="builder-publish-title"
        tabindex="-1"
      >
        <header class="dialog-header">
          <div class="dialog-header__copy">
            <span class="dialog-eyebrow">Xác nhận xuất bản Website</span>
            <h2 id="builder-publish-title">{{ dialogTitle }}</h2>
            <p>{{ dialogDescription }}</p>
          </div>
          <button
            type="button"
            class="dialog-close-btn"
            aria-label="Đóng hộp thoại xuất bản"
            @click="$emit('close')"
          >
            <X :size="18" aria-hidden="true" />
          </button>
        </header>

        <section class="builder-publish-dialog__changes" aria-label="Thay đổi so với bản trước">
          <h3>Thay đổi so với bản v{{ builderPublishDialog.previousVersion }}:</h3>
          <article v-for="change in builderPublishChanges" :key="change.id" :class="changeClass(change.tone)">
            <span aria-hidden="true">{{ change.marker }}</span>
            <p>{{ change.text }}</p>
          </article>
        </section>

        <div class="builder-publish-dialog__info" role="note">
          <span class="info-icon-badge" aria-hidden="true">
            <Info :size="15" :stroke-width="2" />
          </span>
          <p>
            Có thể khôi phục về phiên bản v{{ builderPublishDialog.previousVersion }} trong vòng
            {{ builderPublishDialog.rollbackDays }} ngày tại mục Lịch sử xuất bản.
          </p>
        </div>

        <footer>
          <button type="button" class="builder-publish-dialog__cancel" @click="$emit('close')">Hủy bỏ</button>
          <button type="button" class="builder-publish-dialog__confirm" @click="$emit('confirm')">
            <Rocket :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Xuất bản v{{ builderPublishDialog.version }}</span>
          </button>
        </footer>
      </section>
    </div>
  </Teleport>
</template>

<style scoped>
.builder-publish-dialog {
  position: fixed;
  inset: 0;
  z-index: 130;
  display: grid;
  place-items: center;
  padding: 24px;
  background: rgba(15, 23, 42, 0.56);
  backdrop-filter: blur(3px);
}

.builder-publish-dialog__panel {
  width: min(560px, calc(100vw - 32px));
  display: grid;
  align-content: start;
  gap: 18px;
  border: 1px solid #e2e8f0;
  border-radius: 16px;
  padding: 28px 28px 24px;
  background: #ffffff;
  color: #0f172a;
  box-shadow: 0 24px 56px rgba(15, 23, 42, 0.22);
  outline: none;
}

.dialog-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
}

.dialog-header__copy {
  display: grid;
  gap: 6px;
}

.dialog-eyebrow {
  display: inline-flex;
  width: fit-content;
  border-radius: 999px;
  padding: 3px 10px;
  background: #f0fdfa;
  border: 1px solid #99f6e4;
  color: #0f766e;
  font-size: 11.5px;
  font-weight: 600;
}

.dialog-close-btn {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border: 1px solid #e2e8f0;
  border-radius: 10px;
  background: #f8fafc;
  color: #475569;
  cursor: pointer;
  transition: border-color 140ms ease, color 140ms ease, background-color 140ms ease;
}

.dialog-close-btn:hover {
  border-color: #0d9488;
  background: #f0fdfa;
  color: #0f766e;
}

.builder-publish-dialog h2,
.builder-publish-dialog h3,
.builder-publish-dialog p {
  margin: 0;
}

.builder-publish-dialog h2 {
  color: #0f172a;
  font-size: 21px;
  font-weight: 700;
  line-height: 28px;
}

.dialog-header p {
  color: #475569;
  font-size: 13.5px;
  line-height: 21px;
}

.builder-publish-dialog__changes {
  display: grid;
  gap: 10px;
  border: 1px solid #e2e8f0;
  border-radius: 12px;
  padding: 16px;
  background: #f8fafc;
}

.builder-publish-dialog__changes h3 {
  color: #0f172a;
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
}

.publish-change {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  color: #0f172a;
}

.publish-change span {
  width: 22px;
  height: 22px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 999px;
  background: color-mix(in srgb, var(--change-color) 16%, #ffffff);
  color: var(--change-color);
  font-size: 12px;
  font-weight: 700;
  line-height: 1;
}

.publish-change p {
  color: #334155;
  font-size: 13px;
  line-height: 20px;
}

.publish-change--success {
  --change-color: #059669;
}

.publish-change--info {
  --change-color: #0284c7;
}

.publish-change--neutral {
  --change-color: #64748b;
}

.builder-publish-dialog__info {
  min-width: 0;
  display: flex;
  align-items: flex-start;
  gap: 10px;
  border: 1px solid #bae6fd;
  border-radius: 12px;
  padding: 12px 14px;
  background: #f0f9ff;
  color: #0369a1;
  font-size: 12.5px;
  line-height: 19px;
}

.info-icon-badge {
  width: 22px;
  height: 22px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 6px;
  background: #e0f2fe;
  color: #0284c7;
}

.builder-publish-dialog footer {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
  padding-top: 4px;
}

.builder-publish-dialog__cancel,
.builder-publish-dialog__confirm {
  min-height: 42px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  border-radius: 10px;
  padding: 0 20px;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.builder-publish-dialog__cancel {
  border: 1px solid #cbd5e1;
  background: #ffffff;
  color: #0f172a;
}

.builder-publish-dialog__cancel:hover {
  border-color: #94a3b8;
  background: #f8fafc;
}

.builder-publish-dialog__confirm {
  border: 0;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.28);
}

.builder-publish-dialog__confirm:hover {
  background: linear-gradient(135deg, #0f766e, #115e59);
}

@media (max-width: 640px) {
  .builder-publish-dialog {
    align-items: center;
    padding: 16px;
  }

  .builder-publish-dialog__panel {
    width: 100%;
    border-radius: 14px;
    padding: 20px 18px;
  }

  .builder-publish-dialog h2 {
    font-size: 18px;
    line-height: 24px;
  }

  .builder-publish-dialog footer {
    display: grid;
    grid-template-columns: 1fr;
  }

  .builder-publish-dialog__cancel,
  .builder-publish-dialog__confirm {
    min-height: 44px;
    width: 100%;
  }
}
</style>
