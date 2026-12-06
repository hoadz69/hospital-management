<script setup lang="ts">
import { Inbox } from "lucide-vue-next";

type EmptyStateTone = "primary" | "success" | "warning" | "danger" | "info" | "neutral" | "specialty";

withDefaults(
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
</script>

<template>
  <section class="empty-state" :data-tone="tone" :aria-label="label">
    <slot name="icon">
      <div class="empty-state__icon" aria-hidden="true">
        <Inbox :size="32" :stroke-width="1.75" />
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
  border: 1px dashed color-mix(in srgb, var(--empty-color, var(--color-brand-primary)) 26%, var(--color-border-subtle));
  border-radius: var(--radius-card-lg, 20px);
  padding: var(--space-10, 40px) var(--space-6, 24px);
  background: var(--color-surface-elevated, #FFFFFF);
  color: var(--color-text-primary);
  text-align: center;
}

.empty-state__icon {
  width: 72px;
  height: 72px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill, 999px);
  background: color-mix(in srgb, var(--empty-color, var(--color-brand-primary)) 12%, var(--color-surface-hero-mint, #F0FDFA));
  color: var(--empty-color, var(--color-brand-primary));
  box-shadow: 0 0 0 8px color-mix(in srgb, var(--empty-color, var(--color-brand-primary)) 5%, transparent);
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
}

.empty-state[data-tone="success"] {
  --empty-color: var(--color-status-success);
}

.empty-state[data-tone="warning"] {
  --empty-color: var(--color-status-warning);
}

.empty-state[data-tone="danger"] {
  --empty-color: var(--color-status-danger);
}

.empty-state[data-tone="info"] {
  --empty-color: var(--color-status-info);
}

.empty-state[data-tone="neutral"] {
  --empty-color: var(--color-status-draft);
}

.empty-state[data-tone="specialty"] {
  --empty-color: var(--color-status-specialty);
}

@media (max-width: 640px) {
  .empty-state {
    padding: var(--space-8, 32px) var(--space-5, 20px);
  }
}
</style>
