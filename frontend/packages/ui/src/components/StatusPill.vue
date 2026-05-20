<script setup lang="ts">
withDefaults(
  defineProps<{
    label: string;
    tone?: "info" | "success" | "warning" | "danger" | "neutral";
  }>(),
  {
    tone: "info"
  }
);
</script>

<template>
  <span class="status-pill" :data-tone="tone">{{ label }}</span>
</template>

<style scoped>
.status-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 24px;
  border-radius: var(--radius-pill, 999px);
  padding: 3px 9px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 24%, transparent);
  background: color-mix(in srgb, var(--color-status-info) 12%, var(--color-surface-elevated));
  color: var(--color-status-info);
  font-size: 11px;
  font-weight: 800;
  line-height: 14px;
  white-space: nowrap;
}

.status-pill[data-tone="warning"] {
  border-color: color-mix(in srgb, var(--color-status-warning) 24%, transparent);
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.status-pill[data-tone="success"] {
  border-color: color-mix(in srgb, var(--color-status-success) 24%, transparent);
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
  color: var(--color-status-success);
}

.status-pill[data-tone="danger"] {
  border-color: color-mix(in srgb, var(--color-status-danger) 24%, transparent);
  background: color-mix(in srgb, var(--color-status-danger) 12%, var(--color-surface-elevated));
  color: var(--color-status-danger);
}

.status-pill[data-tone="neutral"] {
  border-color: color-mix(in srgb, var(--color-status-draft) 24%, transparent);
  background: color-mix(in srgb, var(--color-status-draft) 12%, var(--color-surface-elevated));
  color: var(--color-status-draft);
}
</style>
