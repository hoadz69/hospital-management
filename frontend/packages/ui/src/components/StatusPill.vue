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
  gap: 7px;
  min-height: 24px;
  border-radius: var(--radius-pill, 999px);
  padding: 3px 10px;
  border: 1px solid var(--pill-border, var(--color-status-info-border, #BAE6FD));
  background: var(--pill-bg, var(--color-status-info-bg, #F0F9FF));
  color: var(--pill-text, var(--color-status-info-text, #0369A1));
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
  background: var(--pill-dot, var(--color-status-info));
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--pill-dot, var(--color-status-info)) 20%, transparent);
}

.status-pill[data-tone="info"] {
  --pill-bg: var(--color-status-info-bg, #F0F9FF);
  --pill-border: var(--color-status-info-border, #BAE6FD);
  --pill-text: var(--color-status-info-text, #0369A1);
  --pill-dot: var(--color-status-info, #0284C7);
}

.status-pill[data-tone="warning"] {
  --pill-bg: var(--color-status-warning-bg, #FFFBEB);
  --pill-border: var(--color-status-warning-border, #FDE68A);
  --pill-text: var(--color-status-warning-text, #B45309);
  --pill-dot: var(--color-status-warning, #D97706);
}

.status-pill[data-tone="success"] {
  --pill-bg: var(--color-status-success-bg, #ECFDF5);
  --pill-border: var(--color-status-success-border, #A7F3D0);
  --pill-text: var(--color-status-success-text, #047857);
  --pill-dot: var(--color-status-success, #059669);
}

.status-pill[data-tone="danger"] {
  --pill-bg: var(--color-status-danger-bg, #FEF2F2);
  --pill-border: var(--color-status-danger-border, #FECACA);
  --pill-text: var(--color-status-danger-text, #B91C1C);
  --pill-dot: var(--color-status-danger, #DC2626);
}

.status-pill[data-tone="neutral"] {
  --pill-bg: var(--color-status-neutral-bg, #F8FAFC);
  --pill-border: var(--color-status-neutral-border, #E2E8F0);
  --pill-text: var(--color-status-neutral-text, #475569);
  --pill-dot: var(--color-status-draft, #64748B);
}
</style>
