<script setup lang="ts">
withDefaults(
  defineProps<{
    label: string;
    variant?: "primary" | "secondary" | "danger" | "ghost";
    loading?: boolean;
    disabled?: boolean;
    type?: "button" | "submit";
    size?: "sm" | "md" | "lg";
    pill?: boolean;
  }>(),
  {
    variant: "primary",
    loading: false,
    disabled: false,
    type: "button",
    size: "md",
    pill: false
  }
);
</script>

<template>
  <button
    class="app-button"
    :class="{ 'is-pill': pill }"
    :data-variant="variant"
    :data-size="size"
    :disabled="disabled || loading"
    :type="type"
  >
    <span v-if="loading" class="spinner" aria-hidden="true"></span>
    <slot v-else name="icon" />
    <span>{{ loading ? "Đang xử lý..." : label }}</span>
  </button>
</template>

<style scoped>
.app-button {
  box-sizing: border-box;
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: 1px solid transparent;
  border-radius: var(--radius-button, 12px);
  padding: 0 18px;
  background: var(--gradient-brand-teal, var(--color-brand-primary));
  color: var(--color-on-brand);
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  line-height: 20px;
  cursor: pointer;
  white-space: nowrap;
  box-shadow: var(--shadow-brand-button, var(--shadow-button));
  transition:
    background var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    opacity var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.app-button.is-pill {
  border-radius: var(--radius-pill, 999px);
}

.app-button[data-size="sm"] {
  min-height: 34px;
  padding: 0 14px;
  font-size: 13px;
}

.app-button[data-size="lg"] {
  min-height: 48px;
  padding: 0 24px;
  font-size: 15px;
}

.app-button:hover:not(:disabled) {
  background: var(--color-brand-primary-strong, #0F766E);
  box-shadow: 0 4px 12px rgba(15, 118, 110, 0.28);
  transform: translateY(-1px);
}

.app-button[data-variant="secondary"] {
  background: var(--color-surface-elevated, #FFFFFF);
  border-color: var(--color-border-strong, #CBD5E1);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
}

.app-button[data-variant="secondary"]:hover:not(:disabled) {
  background: var(--color-surface-hero-mint, #F0FDFA);
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong, #0F766E);
  box-shadow: var(--shadow-elevation-1);
}

.app-button[data-variant="danger"] {
  background: var(--color-status-danger);
  color: var(--color-on-brand);
  box-shadow: 0 2px 6px rgba(220, 38, 38, 0.22);
}

.app-button[data-variant="danger"]:hover:not(:disabled) {
  background: color-mix(in srgb, var(--color-status-danger) 88%, black);
  box-shadow: 0 4px 12px rgba(220, 38, 38, 0.28);
}

.app-button[data-variant="ghost"] {
  background: transparent;
  color: var(--color-brand-primary-strong, var(--color-brand-primary));
  box-shadow: none;
}

.app-button[data-variant="ghost"]:hover:not(:disabled) {
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
  box-shadow: none;
}

.app-button:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
}

.app-button:active:not(:disabled) {
  transform: translateY(0);
}

.app-button:disabled {
  cursor: not-allowed;
  opacity: 0.56;
  box-shadow: none;
}

.spinner {
  width: 14px;
  height: 14px;
  border: 2px solid currentColor;
  border-right-color: transparent;
  border-radius: 999px;
  animation: spin 700ms linear infinite;
}

@keyframes spin {
  to {
    transform: rotate(360deg);
  }
}

@media (prefers-reduced-motion: reduce) {
  .app-button {
    transition: none;
  }

  .app-button:hover:not(:disabled),
  .app-button:active:not(:disabled) {
    transform: none;
  }

  .spinner {
    animation-duration: 1200ms;
  }
}
</style>
