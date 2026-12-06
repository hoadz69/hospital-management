<script setup lang="ts">
defineProps<{
  label: string;
  value: string | number;
  meta?: string;
  tone?: "primary" | "success" | "warning" | "danger" | "neutral";
}>();
</script>

<template>
  <article class="metric-card" :data-tone="tone ?? 'primary'">
    <div class="metric-mark" aria-hidden="true"></div>
    <div>
      <p class="metric-label">{{ label }}</p>
      <strong class="metric-value">{{ value }}</strong>
      <p v-if="meta" class="metric-meta">{{ meta }}</p>
    </div>
  </article>
</template>

<style scoped>
.metric-card {
  display: grid;
  gap: var(--space-2, 8px);
  position: relative;
  min-height: 112px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card, 16px);
  padding: 18px 20px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
  transition:
    border-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.metric-card:hover {
  border-color: color-mix(in srgb, var(--color-brand-primary) 34%, var(--color-border-subtle));
  box-shadow: var(--shadow-elevation-2);
  transform: translateY(-1px);
}

.metric-card > div {
  padding-right: 64px;
}

.metric-mark {
  position: absolute;
  top: 18px;
  right: 20px;
  width: 48px;
  height: 24px;
  border-radius: 8px;
  background:
    linear-gradient(var(--color-brand-primary), var(--color-brand-primary)) 8px 15px / 32px 2.5px no-repeat,
    color-mix(in srgb, var(--color-brand-primary) 12%, transparent);
}

.metric-card[data-tone="success"] .metric-mark {
  background:
    linear-gradient(var(--color-status-success), var(--color-status-success)) 8px 15px / 32px 2.5px no-repeat,
    color-mix(in srgb, var(--color-status-success) 12%, transparent);
}

.metric-card[data-tone="warning"] .metric-mark {
  background:
    linear-gradient(var(--color-status-warning), var(--color-status-warning)) 8px 15px / 32px 2.5px no-repeat,
    color-mix(in srgb, var(--color-status-warning) 12%, transparent);
}

.metric-card[data-tone="danger"] .metric-mark {
  background:
    linear-gradient(var(--color-status-danger), var(--color-status-danger)) 8px 15px / 32px 2.5px no-repeat,
    color-mix(in srgb, var(--color-status-danger) 12%, transparent);
}

.metric-card[data-tone="neutral"] .metric-mark {
  background:
    linear-gradient(var(--color-status-draft), var(--color-status-draft)) 8px 15px / 32px 2.5px no-repeat,
    color-mix(in srgb, var(--color-status-draft) 12%, transparent);
}

.metric-label {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 600;
}

.metric-meta {
  margin: 6px 0 0;
  color: var(--color-text-muted);
  font-size: 12px;
}

.metric-value {
  display: block;
  margin-top: 6px;
  color: var(--color-text-primary);
  font-size: 28px;
  font-weight: 700;
  line-height: 36px;
  letter-spacing: -0.02em;
  font-variant-numeric: tabular-nums;
}

@media (prefers-reduced-motion: reduce) {
  .metric-card {
    transition: none;
  }

  .metric-card:hover {
    transform: none;
  }
}
</style>
