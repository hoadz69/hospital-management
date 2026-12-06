<script setup lang="ts">
type PlanBadgeTone = "primary" | "success" | "warning" | "danger" | "info" | "neutral" | "specialty";

withDefaults(
  defineProps<{
    label: string;
    value?: string | number;
    helper?: string;
    tone?: PlanBadgeTone;
  }>(),
  {
    value: undefined,
    helper: undefined,
    tone: "primary"
  }
);
</script>

<template>
  <span class="plan-badge" :data-tone="tone" :aria-label="helper ? `${label}: ${helper}` : label">
    <span class="plan-badge__label">{{ label }}</span>
    <span v-if="value !== undefined" class="plan-badge__value">{{ value }}</span>
    <slot name="extra"></slot>
  </span>
</template>

<style scoped>
.plan-badge {
  min-height: 26px;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  max-width: 100%;
  border: 1px solid var(--plan-border, var(--color-status-specialty-border, #99F6E4));
  border-radius: var(--radius-pill, 999px);
  padding: 3px 12px;
  background: var(--plan-bg, var(--color-status-specialty-bg, #F0FDFA));
  color: var(--plan-text, var(--color-status-specialty-text, #0F766E));
  font-size: 12px;
  font-weight: 600;
  line-height: 16px;
  white-space: nowrap;
}

.plan-badge__label,
.plan-badge__value {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
}

.plan-badge__value {
  border-left: 1px solid color-mix(in srgb, var(--plan-text, #0F766E) 24%, transparent);
  padding-left: 8px;
  color: var(--color-text-primary, #0F172A);
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.plan-badge[data-tone="primary"],
.plan-badge[data-tone="specialty"] {
  --plan-bg: var(--color-status-specialty-bg, #F0FDFA);
  --plan-border: var(--color-status-specialty-border, #99F6E4);
  --plan-text: var(--color-status-specialty-text, #0F766E);
}

.plan-badge[data-tone="success"] {
  --plan-bg: var(--color-status-success-bg, #ECFDF5);
  --plan-border: var(--color-status-success-border, #A7F3D0);
  --plan-text: var(--color-status-success-text, #047857);
}

.plan-badge[data-tone="warning"] {
  --plan-bg: var(--color-status-warning-bg, #FFFBEB);
  --plan-border: var(--color-status-warning-border, #FDE68A);
  --plan-text: var(--color-status-warning-text, #B45309);
}

.plan-badge[data-tone="danger"] {
  --plan-bg: var(--color-status-danger-bg, #FEF2F2);
  --plan-border: var(--color-status-danger-border, #FECACA);
  --plan-text: var(--color-status-danger-text, #B91C1C);
}

.plan-badge[data-tone="info"] {
  --plan-bg: var(--color-status-info-bg, #F0F9FF);
  --plan-border: var(--color-status-info-border, #BAE6FD);
  --plan-text: var(--color-status-info-text, #0369A1);
}

.plan-badge[data-tone="neutral"] {
  --plan-bg: var(--color-status-neutral-bg, #F8FAFC);
  --plan-border: var(--color-status-neutral-border, #E2E8F0);
  --plan-text: var(--color-status-neutral-text, #475569);
}
</style>
