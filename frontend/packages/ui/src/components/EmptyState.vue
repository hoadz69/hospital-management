<script setup lang="ts">
import { computed } from "vue";
import {
  AlertCircle,
  AlertTriangle,
  CheckCircle2,
  FolderOpen,
  Inbox,
  Info,
  Sparkles
} from "lucide-vue-next";

type EmptyStateTone = "primary" | "success" | "warning" | "danger" | "info" | "neutral" | "specialty";

const props = withDefaults(
  defineProps<{
    label: string;
    helper?: string;
    tone?: EmptyStateTone;
  }>(),
  {
    helper: undefined,
    tone: "primary"
  }
);

const toneIcon = computed(() => {
  switch (props.tone) {
    case "success":
      return CheckCircle2;
    case "warning":
      return AlertTriangle;
    case "danger":
      return AlertCircle;
    case "info":
      return Info;
    case "specialty":
      return Sparkles;
    case "neutral":
      return FolderOpen;
    case "primary":
    default:
      return Inbox;
  }
});
</script>

<template>
  <section class="empty-state" :data-tone="tone" :aria-label="label">
    <slot name="icon">
      <div class="empty-state__halo" aria-hidden="true">
        <div class="empty-state__icon">
          <component :is="toneIcon" :size="30" :stroke-width="1.75" />
        </div>
      </div>
    </slot>

    <div class="empty-state__copy">
      <h2>{{ label }}</h2>
      <p v-if="helper">{{ helper }}</p>
      <slot></slot>
    </div>

    <div v-if="$slots.action" class="empty-state__action">
      <slot name="action"></slot>
    </div>

    <slot name="extra"></slot>
  </section>
</template>

<style scoped>
.empty-state {
  display: grid;
  justify-items: center;
  gap: var(--space-4, 16px);
  border: 1px dashed var(--empty-border, color-mix(in srgb, var(--empty-color, var(--color-brand-primary)) 32%, var(--color-border-subtle)));
  border-radius: var(--radius-card-lg, 20px);
  padding: var(--space-10, 40px) var(--space-6, 24px);
  background: linear-gradient(180deg, #FFFFFF 0%, #F8FAFC 100%);
  color: var(--color-text-primary);
  text-align: center;
}

.empty-state__halo {
  width: 88px;
  height: 88px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill, 999px);
  background: color-mix(in srgb, var(--empty-color, var(--color-brand-primary)) 8%, transparent);
}

.empty-state__icon {
  width: 68px;
  height: 68px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill, 999px);
  border: 1px solid var(--empty-border, var(--color-status-specialty-border, #99F6E4));
  background: var(--empty-bg, var(--color-status-specialty-bg, #F0FDFA));
  color: var(--empty-text, var(--empty-color, var(--color-brand-primary)));
  box-shadow: var(--shadow-elevation-1);
}

.empty-state__copy {
  display: grid;
  gap: var(--space-2, 8px);
  max-width: 480px;
}

.empty-state__copy h2,
.empty-state__copy p {
  margin: 0;
}

.empty-state__copy h2 {
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 700;
  line-height: 26px;
}

.empty-state__copy p,
.empty-state__copy :deep(p) {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 22px;
}

.empty-state__action {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: var(--space-3, 12px);
}

.empty-state[data-tone="primary"] {
  --empty-color: var(--color-brand-primary);
  --empty-bg: var(--color-status-specialty-bg, #F0FDFA);
  --empty-border: var(--color-status-specialty-border, #99F6E4);
  --empty-text: var(--color-brand-primary-strong, #0F766E);
}

.empty-state[data-tone="success"] {
  --empty-color: var(--color-status-success);
  --empty-bg: var(--color-status-success-bg, #ECFDF5);
  --empty-border: var(--color-status-success-border, #A7F3D0);
  --empty-text: var(--color-status-success-text, #047857);
}

.empty-state[data-tone="warning"] {
  --empty-color: var(--color-status-warning);
  --empty-bg: var(--color-status-warning-bg, #FFFBEB);
  --empty-border: var(--color-status-warning-border, #FDE68A);
  --empty-text: var(--color-status-warning-text, #B45309);
}

.empty-state[data-tone="danger"] {
  --empty-color: var(--color-status-danger);
  --empty-bg: var(--color-status-danger-bg, #FEF2F2);
  --empty-border: var(--color-status-danger-border, #FECACA);
  --empty-text: var(--color-status-danger-text, #B91C1C);
}

.empty-state[data-tone="info"] {
  --empty-color: var(--color-status-info);
  --empty-bg: var(--color-status-info-bg, #F0F9FF);
  --empty-border: var(--color-status-info-border, #BAE6FD);
  --empty-text: var(--color-status-info-text, #0369A1);
}

.empty-state[data-tone="neutral"] {
  --empty-color: var(--color-status-draft);
  --empty-bg: var(--color-status-neutral-bg, #F8FAFC);
  --empty-border: var(--color-status-neutral-border, #E2E8F0);
  --empty-text: var(--color-status-neutral-text, #475569);
}

.empty-state[data-tone="specialty"] {
  --empty-color: var(--color-status-specialty);
  --empty-bg: var(--color-status-specialty-bg, #F0FDFA);
  --empty-border: var(--color-status-specialty-border, #99F6E4);
  --empty-text: var(--color-status-specialty-text, #0F766E);
}

@media (max-width: 640px) {
  .empty-state {
    padding: var(--space-8, 32px) var(--space-5, 20px);
  }
}
</style>
