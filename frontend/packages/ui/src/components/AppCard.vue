<script setup lang="ts">
withDefaults(
  defineProps<{
    padded?: boolean;
    tone?: "default" | "muted" | "danger";
    interactive?: boolean;
  }>(),
  {
    padded: true,
    tone: "default",
    interactive: false
  }
);
</script>

<template>
  <section
    class="app-card"
    :class="{ 'is-padded': padded, 'is-interactive': interactive }"
    :data-tone="tone"
  >
    <slot />
  </section>
</template>

<style scoped>
.app-card {
  box-sizing: border-box;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-card, 16px);
  background: var(--color-surface-elevated, #FFFFFF);
  box-shadow: var(--shadow-elevation-1);
  transition:
    border-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.app-card.is-padded {
  padding: var(--space-5, 20px);
}

.app-card.is-interactive:hover {
  border-color: color-mix(in srgb, var(--color-brand-primary) 38%, var(--color-border-subtle));
  box-shadow: var(--shadow-elevation-2);
  transform: translateY(-1px);
}

.app-card[data-tone="muted"] {
  background: var(--color-surface-hero-mint, #F0FDFA);
  border-color: color-mix(in srgb, var(--color-brand-primary) 16%, var(--color-border-subtle));
  box-shadow: none;
}

.app-card[data-tone="danger"] {
  border-color: color-mix(in srgb, var(--color-status-danger) 36%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-status-danger) 5%, var(--color-surface-elevated));
}

@media (prefers-reduced-motion: reduce) {
  .app-card {
    transition: none;
  }

  .app-card.is-interactive:hover {
    transform: none;
  }
}
</style>
