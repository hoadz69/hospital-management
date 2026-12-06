<script setup lang="ts">
import { computed, useId } from "vue";
import {
  Activity,
  AlertTriangle,
  BarChart3,
  Clock,
  HeartPulse,
  Layers,
  TrendingUp
} from "lucide-vue-next";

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

const SPARKLINE_WIDTH = 72;
const SPARKLINE_HEIGHT = 28;
const SPARKLINE_PADDING = 3;
const gradientId = `kpi-sparkline-${useId()}`;

const sparklineCoords = computed(() => {
  if (props.sparkline.length < 2) {
    return [] as Array<{ x: number; y: number }>;
  }

  const min = Math.min(...props.sparkline);
  const max = Math.max(...props.sparkline);
  const range = max - min || 1;
  const step = (SPARKLINE_WIDTH - SPARKLINE_PADDING * 2) / (props.sparkline.length - 1);

  return props.sparkline.map((point, index) => {
    const x = SPARKLINE_PADDING + index * step;
    const normalized = (point - min) / range;
    const y = SPARKLINE_HEIGHT - SPARKLINE_PADDING - normalized * (SPARKLINE_HEIGHT - SPARKLINE_PADDING * 2);
    return { x, y };
  });
});

const sparklinePoints = computed(() =>
  sparklineCoords.value.map((pt) => `${pt.x.toFixed(2)},${pt.y.toFixed(2)}`).join(" ")
);

const sparklineAreaPoints = computed(() => {
  if (sparklineCoords.value.length < 2) {
    return "";
  }
  const first = sparklineCoords.value[0];
  const last = sparklineCoords.value[sparklineCoords.value.length - 1];
  const baseline = (SPARKLINE_HEIGHT - 1).toFixed(2);
  return `${first.x.toFixed(2)},${baseline} ${sparklinePoints.value} ${last.x.toFixed(2)},${baseline}`;
});

const sparklineLastPoint = computed(() =>
  sparklineCoords.value.length >= 2 ? sparklineCoords.value[sparklineCoords.value.length - 1] : null
);

const toneIcon = computed(() => {
  switch (props.tone) {
    case "success":
      return TrendingUp;
    case "warning":
      return Clock;
    case "danger":
      return AlertTriangle;
    case "info":
      return Layers;
    case "specialty":
      return HeartPulse;
    case "neutral":
      return BarChart3;
    case "primary":
    default:
      return Activity;
  }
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
          <defs>
            <linearGradient :id="gradientId" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stop-color="currentColor" stop-opacity="0.24" />
              <stop offset="100%" stop-color="currentColor" stop-opacity="0" />
            </linearGradient>
          </defs>
          <polygon
            v-if="sparklineAreaPoints"
            class="kpi-tile__sparkline-area"
            :points="sparklineAreaPoints"
            :fill="`url(#${gradientId})`"
          />
          <polyline class="kpi-tile__sparkline-line" :points="sparklinePoints" />
          <circle
            v-if="sparklineLastPoint"
            class="kpi-tile__sparkline-dot"
            :cx="sparklineLastPoint.x"
            :cy="sparklineLastPoint.y"
            r="2.5"
          />
        </svg>
        <span v-else class="kpi-tile__icon" aria-hidden="true">
          <component :is="toneIcon" :size="18" :stroke-width="1.9" />
        </span>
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
  overflow: hidden;
  min-height: 118px;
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
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.kpi-tile::before {
  content: "";
  position: absolute;
  inset: 0 0 auto 0;
  height: 2.5px;
  background: var(--tone-color, var(--color-brand-primary));
  opacity: 0;
  transition: opacity var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.kpi-tile:hover {
  border-color: color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 38%, var(--color-border-subtle));
  box-shadow: var(--shadow-card-hover, var(--shadow-elevation-2));
  transform: translateY(-2px);
}

.kpi-tile:hover::before {
  opacity: 1;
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
  min-width: 0;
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

.kpi-tile__icon {
  width: 36px;
  height: 36px;
  flex: 0 0 auto;
  display: inline-grid;
  place-items: center;
  border-radius: var(--radius-md, 10px);
  border: 1px solid var(--tone-border, color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 22%, transparent));
  background: var(--tone-bg, color-mix(in srgb, var(--tone-color, var(--color-brand-primary)) 10%, var(--color-surface-elevated)));
  color: var(--tone-text, var(--tone-color, var(--color-brand-primary)));
}

.kpi-tile__sparkline {
  width: 72px;
  height: 28px;
  flex: 0 0 auto;
  color: var(--tone-color, var(--color-brand-primary));
  overflow: visible;
}

.kpi-tile__sparkline-line {
  fill: none;
  stroke: currentColor;
  stroke-linecap: round;
  stroke-linejoin: round;
  stroke-width: 2;
}

.kpi-tile__sparkline-dot {
  fill: currentColor;
  stroke: var(--color-surface-elevated, #FFFFFF);
  stroke-width: 1.5;
}

.kpi-tile__trend {
  display: inline-flex;
  align-items: center;
  border-radius: var(--radius-pill, 999px);
  padding: 2px 9px;
  border: 1px solid var(--trend-border, var(--color-status-success-border, #A7F3D0));
  background: var(--trend-bg, var(--color-status-success-bg, #ECFDF5));
  color: var(--trend-text, var(--color-status-success-text, #047857));
  font-size: 11px;
  font-weight: 600;
  line-height: 16px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.kpi-tile__trend[data-tone="primary"],
.kpi-tile__trend[data-tone="specialty"] {
  --trend-bg: var(--color-status-specialty-bg, #F0FDFA);
  --trend-border: var(--color-status-specialty-border, #99F6E4);
  --trend-text: var(--color-status-specialty-text, #0F766E);
}

.kpi-tile__trend[data-tone="success"] {
  --trend-bg: var(--color-status-success-bg, #ECFDF5);
  --trend-border: var(--color-status-success-border, #A7F3D0);
  --trend-text: var(--color-status-success-text, #047857);
}

.kpi-tile__trend[data-tone="warning"] {
  --trend-bg: var(--color-status-warning-bg, #FFFBEB);
  --trend-border: var(--color-status-warning-border, #FDE68A);
  --trend-text: var(--color-status-warning-text, #B45309);
}

.kpi-tile__trend[data-tone="danger"] {
  --trend-bg: var(--color-status-danger-bg, #FEF2F2);
  --trend-border: var(--color-status-danger-border, #FECACA);
  --trend-text: var(--color-status-danger-text, #B91C1C);
}

.kpi-tile__trend[data-tone="info"] {
  --trend-bg: var(--color-status-info-bg, #F0F9FF);
  --trend-border: var(--color-status-info-border, #BAE6FD);
  --trend-text: var(--color-status-info-text, #0369A1);
}

.kpi-tile__trend[data-tone="neutral"] {
  --trend-bg: var(--color-status-neutral-bg, #F8FAFC);
  --trend-border: var(--color-status-neutral-border, #E2E8F0);
  --trend-text: var(--color-status-neutral-text, #475569);
}

.kpi-tile[data-tone="primary"] {
  --tone-color: var(--color-brand-primary);
  --tone-bg: var(--color-status-specialty-bg, #F0FDFA);
  --tone-border: var(--color-status-specialty-border, #99F6E4);
  --tone-text: var(--color-brand-primary-strong, #0F766E);
}

.kpi-tile[data-tone="success"] {
  --tone-color: var(--color-status-success);
  --tone-bg: var(--color-status-success-bg, #ECFDF5);
  --tone-border: var(--color-status-success-border, #A7F3D0);
  --tone-text: var(--color-status-success-text, #047857);
}

.kpi-tile[data-tone="warning"] {
  --tone-color: var(--color-status-warning);
  --tone-bg: var(--color-status-warning-bg, #FFFBEB);
  --tone-border: var(--color-status-warning-border, #FDE68A);
  --tone-text: var(--color-status-warning-text, #B45309);
}

.kpi-tile[data-tone="danger"] {
  --tone-color: var(--color-status-danger);
  --tone-bg: var(--color-status-danger-bg, #FEF2F2);
  --tone-border: var(--color-status-danger-border, #FECACA);
  --tone-text: var(--color-status-danger-text, #B91C1C);
}

.kpi-tile[data-tone="info"] {
  --tone-color: var(--color-status-info);
  --tone-bg: var(--color-status-info-bg, #F0F9FF);
  --tone-border: var(--color-status-info-border, #BAE6FD);
  --tone-text: var(--color-status-info-text, #0369A1);
}

.kpi-tile[data-tone="neutral"] {
  --tone-color: var(--color-status-draft);
  --tone-bg: var(--color-status-neutral-bg, #F8FAFC);
  --tone-border: var(--color-status-neutral-border, #E2E8F0);
  --tone-text: var(--color-status-neutral-text, #475569);
}

.kpi-tile[data-tone="specialty"] {
  --tone-color: var(--color-status-specialty);
  --tone-bg: var(--color-status-specialty-bg, #F0FDFA);
  --tone-border: var(--color-status-specialty-border, #99F6E4);
  --tone-text: var(--color-status-specialty-text, #0F766E);
}

@media (prefers-reduced-motion: reduce) {
  .kpi-tile,
  .kpi-tile::before {
    transition: none;
  }

  .kpi-tile:hover {
    transform: none;
  }
}
</style>
