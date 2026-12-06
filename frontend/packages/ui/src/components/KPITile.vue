<script setup lang="ts">
import { computed } from "vue";

type KPITone = "primary" | "success" | "warning" | "danger" | "info" | "neutral" | "specialty";

const props = withDefaults(
  defineProps<{
    label: string;
    value: string | number;
    helper?: string;
    meta?: string;
    tone?: KPITone;
    trendLabel?: string;
    trendTone?: KPITone;
    sparkline?: number[];
  }>(),
  {
    helper: undefined,
    meta: undefined,
    tone: "primary",
    trendLabel: undefined,
    trendTone: "success",
    sparkline: () => []
  }
);

const SPARKLINE_WIDTH = 64;
const SPARKLINE_HEIGHT = 24;
const SPARKLINE_PADDING = 2;

const sparklinePoints = computed(() => {
  if (props.sparkline.length < 2) {
    return "";
  }

  const min = Math.min(...props.sparkline);
  const max = Math.max(...props.sparkline);
  const range = max - min || 1;
  const step = (SPARKLINE_WIDTH - SPARKLINE_PADDING * 2) / (props.sparkline.length - 1);

  return props.sparkline
    .map((point, index) => {
      const x = SPARKLINE_PADDING + index * step;
      const normalized = (point - min) / range;
      const y = SPARKLINE_HEIGHT - SPARKLINE_PADDING - normalized * (SPARKLINE_HEIGHT - SPARKLINE_PADDING * 2);

      return `${x.toFixed(2)},${y.toFixed(2)}`;
    })
    .join(" ");
});
</script>

<template>
  <article class="kpi-tile" :data-tone="tone">
    <div class="kpi-tile__header">
      <p class="kpi-tile__label">{{ label }}</p>
      <slot name="extra">
        <svg
          v-if="sparklinePoints"
          class="kpi-tile__sparkline"
          :viewBox="`0 0 ${SPARKLINE_WIDTH} ${SPARKLINE_HEIGHT}`"
          role="img"
          :aria-label="helper ?? label"
        >
          <polyline :points="sparklinePoints" />
        </svg>
        <span v-else class="kpi-tile__mark" aria-hidden="true"></span>
      </slot>
    </div>

    <strong class="kpi-tile__value">{{ value }}</strong>

    <div v-if="meta || trendLabel" class="kpi-tile__footer">
      <span v-if="trendLabel" class="kpi-tile__trend" :data-tone="trendTone">{{ trendLabel }}</span>
      <span v-if="meta" class="kpi-tile__meta">{{ meta }}</span>
    </div>

    <p v-if="helper" class="kpi-tile__helper">{{ helper }}</p>
  </article>
</template>

<style scoped>
.kpi-tile {
  position: relative;
  min-height: 116px;
  display: grid;
  align-content: start;
  gap: var(--space-2, 8px);
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-card, 16px);
  padding: var(--space-5, 20px);
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: var(--shadow-elevation-1);
  color: var(--color-text-primary);
  transition:
    border-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.kpi-tile:hover {
  border-color: color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 36%, var(--color-border-subtle));
  box-shadow: var(--shadow-elevation-2);
  transform: translateY(-1px);
}

.kpi-tile__header,
.kpi-tile__footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3, 12px);
  min-width: 0;
}

.kpi-tile__label,
.kpi-tile__meta,
.kpi-tile__helper {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 18px;
}

.kpi-tile__label {
  font-weight: 600;
}

.kpi-tile__meta {
  color: var(--color-text-muted);
  font-size: 12px;
}

.kpi-tile__value {
  display: block;
  color: var(--color-text-primary);
  font-size: 28px;
  font-weight: 700;
  line-height: 36px;
  letter-spacing: -0.02em;
  font-variant-numeric: tabular-nums;
}

.kpi-tile__helper {
  color: var(--color-text-muted);
  font-size: 12px;
}

.kpi-tile__mark {
  width: 44px;
  height: 22px;
  border-radius: 8px;
  background:
    linear-gradient(var(--tone-color, var(--color-brand-primary)), var(--tone-color, var(--color-brand-primary))) 8px 14px / 28px 2.5px no-repeat,
    color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 12%, transparent);
}

.kpi-tile__sparkline {
  width: 64px;
  height: 24px;
  color: var(--tone-color, var(--color-brand-primary));
}

.kpi-tile__sparkline polyline {
  fill: none;
  stroke: currentColor;
  stroke-linecap: round;
  stroke-linejoin: round;
  stroke-width: 2.2;
}

.kpi-tile__trend {
  display: inline-flex;
  align-items: center;
  border-radius: var(--radius-pill, 999px);
  padding: 2px 8px;
  background: color-mix(in srgb, var(--trend-color, var(--color-status-success)) 12%, var(--color-surface-elevated));
  color: var(--trend-color, var(--color-status-success));
  font-size: 11px;
  font-weight: 600;
  line-height: 16px;
  font-variant-numeric: tabular-nums;
}

.kpi-tile__trend[data-tone="primary"] {
  --trend-color: var(--color-brand-primary-strong, var(--color-brand-primary));
}

.kpi-tile__trend[data-tone="success"] {
  --trend-color: var(--color-status-success);
}

.kpi-tile__trend[data-tone="warning"] {
  --trend-color: var(--color-status-warning);
}

.kpi-tile__trend[data-tone="danger"] {
  --trend-color: var(--color-status-danger);
}

.kpi-tile__trend[data-tone="info"] {
  --trend-color: var(--color-status-info);
}

.kpi-tile__trend[data-tone="neutral"] {
  --trend-color: var(--color-status-draft);
}

.kpi-tile__trend[data-tone="specialty"] {
  --trend-color: var(--color-status-specialty);
}

.kpi-tile[data-tone="primary"] {
  --tone-color: var(--color-brand-primary);
}

.kpi-tile[data-tone="success"] {
  --tone-color: var(--color-status-success);
}

.kpi-tile[data-tone="warning"] {
  --tone-color: var(--color-status-warning);
}

.kpi-tile[data-tone="danger"] {
  --tone-color: var(--color-status-danger);
}

.kpi-tile[data-tone="info"] {
  --tone-color: var(--color-status-info);
}

.kpi-tile[data-tone="neutral"] {
  --tone-color: var(--color-status-draft);
}

.kpi-tile[data-tone="specialty"] {
  --tone-color: var(--color-status-specialty);
}

@media (prefers-reduced-motion: reduce) {
  .kpi-tile {
    transition: none;
  }

  .kpi-tile:hover {
    transform: none;
  }
}
</style>
