<script setup lang="ts">
withDefaults(
  defineProps<{
    label: string;
    tone?: "info" | "success" | "warning" | "danger" | "neutral";
    dot?: boolean;
  }>(),
  {
    tone: "info",
    dot: true
  }
);
</script>

<template>
  <span class="status-pill" :data-tone="tone">
    <span v-if="dot" class="status-pill__dot" aria-hidden="true"></span>
    <span>{{ label }}</span>
  </span>
</template>

<style scoped>
.status-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 24px;
  border-radius: var(--radius-pill, 999px);
  padding: 3px 10px;
  border: 1px solid color-mix(in srgb, var(--pill-color, var(--color-status-info)) 24%, transparent);
  background: color-mix(in srgb, var(--pill-color, var(--color-status-info)) 10%, var(--color-surface-elevated));
  color: var(--pill-color, var(--color-status-info));
  font-size: 12px;
  font-weight: 600;
  line-height: 16px;
  white-space: nowrap;
}

.status-pill__dot {
  width: 6px;
  height: 6px;
  flex: 0 0 auto;
  border-radius: 999px;
  background: currentColor;
}

.status-pill[data-tone="info"] {
  --pill-color: var(--color-status-info);
}

.status-pill[data-tone="warning"] {
  --pill-color: var(--color-status-warning);
}

.status-pill[data-tone="success"] {
  --pill-color: var(--color-status-success);
}

.status-pill[data-tone="danger"] {
  --pill-color: var(--color-status-danger);
}

.status-pill[data-tone="neutral"] {
  --pill-color: var(--color-status-draft);
}
</style>
