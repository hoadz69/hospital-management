<script setup lang="ts">
withDefaults(
  defineProps<{
    padded?: boolean;
    tone?: "default" | "muted" | "danger";
  }>(),
  {
    padded: true,
    tone: "default"
  }
);
</script>

<template>
  <section class="app-card" :class="{ 'is-padded': padded }" :data-tone="tone">
    <slot />
  </section>
</template>

<style scoped>
.app-card {
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card, 16px);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.app-card.is-padded {
  padding: var(--space-5, 18px);
}

.app-card[data-tone="muted"] {
  background: var(--color-surface-muted);
  box-shadow: none;
}

.app-card[data-tone="danger"] {
  border-color: var(--color-status-danger);
  background: color-mix(in srgb, var(--color-status-danger) 8%, var(--color-surface-elevated));
}
</style>
