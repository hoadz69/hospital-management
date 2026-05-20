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
  padding: 16px 18px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
  transition:
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.metric-card:hover {
  border-color: var(--color-border-strong);
  box-shadow: var(--shadow-elevation-2);
  transform: translateY(-1px);
}

.metric-card > div {
  padding-right: 76px;
}

.metric-mark {
  position: absolute;
  top: 16px;
  right: 18px;
  width: 60px;
  height: 24px;
  border-radius: 4px;
  background:
    linear-gradient(var(--color-text-primary), var(--color-text-primary)) 4px 16px / 52px 2px
      no-repeat,
    color-mix(in srgb, var(--color-text-primary) 10%, transparent);
}

.metric-card[data-tone="success"] .metric-mark {
  background:
    linear-gradient(var(--color-status-success), var(--color-status-success)) 4px 16px / 52px
      2px no-repeat,
    color-mix(in srgb, var(--color-status-success) 10%, transparent);
}

.metric-card[data-tone="warning"] .metric-mark {
  background:
    linear-gradient(var(--color-status-warning), var(--color-status-warning)) 4px 16px / 52px
      2px no-repeat,
    color-mix(in srgb, var(--color-status-warning) 10%, transparent);
}

.metric-card[data-tone="danger"] .metric-mark {
  background:
    linear-gradient(var(--color-status-danger), var(--color-status-danger)) 4px 16px / 52px
      2px no-repeat,
    color-mix(in srgb, var(--color-status-danger) 10%, transparent);
}

.metric-card[data-tone="neutral"] .metric-mark {
  background:
    linear-gradient(var(--color-status-draft), var(--color-status-draft)) 4px 16px / 52px 2px
      no-repeat,
    color-mix(in srgb, var(--color-status-draft) 10%, transparent);
}

.metric-label,
.metric-meta {
  margin: 0;
  color: var(--color-text-muted);
  font-size: 12px;
}

.metric-value {
  display: block;
  margin-top: 6px;
  color: var(--color-text-primary);
  font-size: 26px;
  line-height: 34px;
}

.metric-meta {
  margin-top: 6px;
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
