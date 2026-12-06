<script setup lang="ts">
import { computed } from "vue";
import {
  Activity,
  AlertCircle,
  AlertTriangle,
  BarChart3,
  CheckCircle2
} from "lucide-vue-next";

const props = defineProps<{
  label: string;
  value: string | number;
  meta?: string;
  tone?: "primary" | "success" | "warning" | "danger" | "neutral";
}>();

const resolvedTone = computed(() => props.tone ?? "primary");

const toneIcon = computed(() => {
  switch (resolvedTone.value) {
    case "success":
      return CheckCircle2;
    case "warning":
      return AlertTriangle;
    case "danger":
      return AlertCircle;
    case "neutral":
      return BarChart3;
    case "primary":
    default:
      return Activity;
  }
});
</script>

<template>
  <article class="metric-card" :data-tone="resolvedTone">
    <div class="metric-card__header">
      <p class="metric-label">{{ label }}</p>
      <span class="metric-card__icon" aria-hidden="true">
        <component :is="toneIcon" :size="18" :stroke-width="1.9" />
      </span>
    </div>
    <strong class="metric-value">{{ value }}</strong>
    <p v-if="meta" class="metric-meta">{{ meta }}</p>
  </article>
</template>

<style scoped>
.metric-card {
  position: relative;
  overflow: hidden;
  display: grid;
  align-content: start;
  gap: var(--space-2, 8px);
  min-height: 116px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-card, 16px);
  padding: 18px 20px;
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: var(--shadow-elevation-1);
  transition:
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.metric-card::before {
  content: "";
  position: absolute;
  inset: 0 0 auto 0;
  height: 2.5px;
  background: var(--tone-color, var(--color-brand-primary));
  opacity: 0;
  transition: opacity var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.metric-card:hover {
  border-color: color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 40%, var(--color-border-subtle, #E2E8F0));
  box-shadow: var(--shadow-card-hover, var(--shadow-elevation-2));
  transform: translateY(-2px);
}

.metric-card:hover::before {
  opacity: 1;
}

.metric-card__header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  min-width: 0;
}

.metric-card__icon {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: inline-grid;
  place-items: center;
  border-radius: var(--radius-md, 10px);
  border: 1px solid var(--tone-border, var(--color-status-specialty-border, #99F6E4));
  background: var(--tone-bg, var(--color-status-specialty-bg, #F0FDFA));
  color: var(--tone-text, var(--color-brand-primary-strong, #0F766E));
}

.metric-label {
  margin: 0;
  min-width: 0;
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 600;
  line-height: 18px;
}

.metric-value {
  display: block;
  margin: 0;
  color: var(--color-text-primary);
  font-size: 28px;
  font-weight: 700;
  line-height: 36px;
  letter-spacing: -0.02em;
  font-variant-numeric: tabular-nums;
}

.metric-meta {
  margin: 0;
  color: var(--color-text-muted);
  font-size: 12px;
  line-height: 18px;
}

.metric-card[data-tone="primary"] {
  --tone-color: var(--color-brand-primary);
  --tone-bg: var(--color-status-specialty-bg, #F0FDFA);
  --tone-border: var(--color-status-specialty-border, #99F6E4);
  --tone-text: var(--color-brand-primary-strong, #0F766E);
}

.metric-card[data-tone="success"] {
  --tone-color: var(--color-status-success);
  --tone-bg: var(--color-status-success-bg, #ECFDF5);
  --tone-border: var(--color-status-success-border, #A7F3D0);
  --tone-text: var(--color-status-success-text, #047857);
}

.metric-card[data-tone="warning"] {
  --tone-color: var(--color-status-warning);
  --tone-bg: var(--color-status-warning-bg, #FFFBEB);
  --tone-border: var(--color-status-warning-border, #FDE68A);
  --tone-text: var(--color-status-warning-text, #B45309);
}

.metric-card[data-tone="danger"] {
  --tone-color: var(--color-status-danger);
  --tone-bg: var(--color-status-danger-bg, #FEF2F2);
  --tone-border: var(--color-status-danger-border, #FECACA);
  --tone-text: var(--color-status-danger-text, #B91C1C);
}

.metric-card[data-tone="neutral"] {
  --tone-color: var(--color-status-draft);
  --tone-bg: var(--color-status-neutral-bg, #F8FAFC);
  --tone-border: var(--color-status-neutral-border, #E2E8F0);
  --tone-text: var(--color-status-neutral-text, #475569);
}

@media (prefers-reduced-motion: reduce) {
  .metric-card,
  .metric-card::before {
    transition: none;
  }

  .metric-card:hover {
    transform: none;
  }
}
</style>
