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
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.app-card.is-padded {
  padding: var(--space-5, 20px);
}

.app-card.is-interactive {
  cursor: pointer;
}

.app-card.is-interactive:hover {
  border-color: color-mix(in srgb, var(--color-brand-primary, #0D9488) 42%, var(--color-border-subtle, #E2E8F0));
  box-shadow: var(--shadow-card-hover, var(--shadow-elevation-2));
  transform: translateY(-2px);
}

.app-card.is-interactive:focus-within {
  border-color: var(--color-brand-primary, #0D9488);
  box-shadow: var(--shadow-focus-ring), var(--shadow-elevation-2);
}

.app-card[data-tone="muted"] {
  background: var(--gradient-surface-mint, linear-gradient(180deg, #F8FAFC 0%, #F0FDFA 100%));
  border-color: color-mix(in srgb, var(--color-brand-primary, #0D9488) 18%, var(--color-border-subtle, #E2E8F0));
  box-shadow: none;
}

.app-card[data-tone="danger"] {
  border-color: var(--color-status-danger-border, #FECACA);
  background: var(--color-status-danger-bg, #FEF2F2);
}

.app-card[data-tone="danger"].is-interactive:hover {
  border-color: var(--color-status-danger, #DC2626);
  box-shadow: 0 12px 26px -6px rgba(220, 38, 38, 0.14), 0 4px 10px -2px rgba(220, 38, 38, 0.08);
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
