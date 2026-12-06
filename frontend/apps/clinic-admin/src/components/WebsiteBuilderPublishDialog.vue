<script setup lang="ts">
import { useFocusTrap, useReducedMotion } from "@clinic-saas/ui";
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

const dialogTitle = computed(() => `Xuất bản phiên bản ${builderPublishDialog.version}?`);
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
        <header>
          <h2 id="builder-publish-title">{{ dialogTitle }}</h2>
          <p>{{ dialogDescription }}</p>
        </header>

        <section class="builder-publish-dialog__changes" aria-label="Thay đổi so với bản trước">
          <h3>Thay đổi so với bản {{ builderPublishDialog.previousVersion }}:</h3>
          <article v-for="change in builderPublishChanges" :key="change.id" :class="changeClass(change.tone)">
            <span aria-hidden="true">{{ change.marker }}</span>
            <p>{{ change.text }}</p>
          </article>
        </section>

        <p class="builder-publish-dialog__info">
          <strong aria-hidden="true">i</strong>
          Có thể khôi phục về phiên bản {{ builderPublishDialog.previousVersion }} trong vòng {{ builderPublishDialog.rollbackDays }}
          ngày tại mục Lịch sử xuất bản.
        </p>

        <footer>
          <button type="button" class="builder-publish-dialog__cancel" @click="$emit('close')">Hủy</button>
          <button type="button" class="builder-publish-dialog__confirm" @click="$emit('confirm')">
            Xuất bản v{{ builderPublishDialog.version }}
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
  padding: 32px;
  background: color-mix(in srgb, var(--color-admin-sidebar) 60%, transparent);
}

.builder-publish-dialog__panel {
  width: min(560px, calc(100vw - 64px));
  min-height: 460px;
  display: grid;
  align-content: start;
  gap: 16px;
  border-radius: 16px;
  padding: 32px 32px 24px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-3);
  outline: none;
}

.builder-publish-dialog h2,
.builder-publish-dialog h3,
.builder-publish-dialog p {
  margin: 0;
}

.builder-publish-dialog h2 {
  color: var(--color-text-primary);
  font-size: 22px;
  font-weight: 900;
  line-height: 28px;
}

.builder-publish-dialog header p {
  margin-top: 10px;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.builder-publish-dialog__changes {
  display: grid;
  gap: 8px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 16px;
  background: color-mix(in srgb, var(--color-surface-muted) 78%, var(--color-surface-elevated));
}

.builder-publish-dialog__changes h3 {
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
  line-height: 16px;
}

.publish-change {
  display: flex;
  align-items: center;
  gap: 8px;
  color: var(--color-text-primary);
}

.publish-change span {
  width: 20px;
  height: 20px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--change-color) 18%, var(--color-surface-elevated));
  color: var(--change-color);
  font-size: 11px;
  font-weight: 900;
  line-height: 14px;
}

.publish-change p {
  color: var(--color-text-primary);
  font-size: 12px;
  line-height: 18px;
}

.publish-change--success {
  --change-color: var(--color-status-success);
}

.publish-change--info {
  --change-color: var(--color-status-info);
}

.publish-change--neutral {
  --change-color: var(--color-text-muted);
}

.builder-publish-dialog__info {
  min-width: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  border-radius: 10px;
  padding: 10px 12px;
  background: color-mix(in srgb, var(--color-status-info) 10%, var(--color-surface-elevated));
  color: var(--color-status-info);
  font-size: 12px;
  line-height: 18px;
}

.builder-publish-dialog__info strong {
  width: 18px;
  height: 18px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 4px;
  background: color-mix(in srgb, var(--color-status-info) 18%, var(--color-surface-elevated));
  font-size: 11px;
}

.builder-publish-dialog footer {
  display: flex;
  justify-content: flex-end;
  gap: 12px;
  padding-top: 6px;
}

.builder-publish-dialog__cancel,
.builder-publish-dialog__confirm {
  min-height: 42px;
  border-radius: 10px;
  padding: 0 24px;
  font-size: 13px;
  font-weight: 800;
}

.builder-publish-dialog__cancel {
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.builder-publish-dialog__confirm {
  border: 0;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

@media (max-width: 640px) {
  .builder-publish-dialog {
    align-items: start;
    padding: 16px;
  }

  .builder-publish-dialog__panel {
    width: 100%;
    min-height: 0;
    border-radius: 14px;
    padding: 24px 20px;
  }

  .builder-publish-dialog h2 {
    font-size: 18px;
    line-height: 24px;
  }

  .builder-publish-dialog footer {
    display: grid;
    grid-template-columns: 1fr;
  }
}
</style>
