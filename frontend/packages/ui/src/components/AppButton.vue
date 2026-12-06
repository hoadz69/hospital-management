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
    <span class="app-button__label">{{ loading ? "Đang xử lý..." : label }}</span>
  </button>
</template>

<style scoped>
.app-button {
  position: relative;
  isolation: isolate;
  overflow: hidden;
  box-sizing: border-box;
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: 1px solid transparent;
  border-radius: var(--radius-button, 12px);
  padding: 0 18px;
  background: var(--gradient-brand-teal, linear-gradient(135deg, #0D9488 0%, #0F766E 100%));
  color: var(--color-on-brand, #FFFFFF);
  font: inherit;
  font-size: 14px;
  font-weight: 600;
  line-height: 20px;
  cursor: pointer;
  white-space: nowrap;
  box-shadow: var(--shadow-brand-button, var(--shadow-button));
  transition:
    background-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    opacity var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    transform var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.app-button::before {
  content: "";
  position: absolute;
  inset: 0;
  z-index: -1;
  background: var(--gradient-brand-teal-hover, linear-gradient(135deg, #0F766E 0%, #115E59 100%));
  opacity: 0;
  transition: opacity var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.app-button :deep(svg) {
  flex-shrink: 0;
}

.app-button__label {
  display: inline-flex;
  align-items: center;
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
  box-shadow: var(--shadow-brand-button-hover, 0 8px 20px -4px rgba(13, 148, 136, 0.36));
  transform: translateY(-1px);
}

.app-button:hover:not(:disabled)::before {
  opacity: 1;
}

.app-button[data-variant="secondary"] {
  background: var(--color-surface-elevated, #FFFFFF);
  border-color: var(--color-input-border, #CBD5E1);
  color: var(--color-text-primary, #0F172A);
  box-shadow: var(--shadow-elevation-1);
}

.app-button[data-variant="secondary"]::before {
  display: none;
}

.app-button[data-variant="secondary"]:hover:not(:disabled) {
  background: var(--color-surface-hero-mint, #F0FDFA);
  border-color: var(--color-brand-primary, #0D9488);
  color: var(--color-brand-primary-strong, #0F766E);
  box-shadow: var(--shadow-elevation-1);
}

.app-button[data-variant="danger"] {
  background: linear-gradient(135deg, #DC2626 0%, #B91C1C 100%);
  color: var(--color-on-brand, #FFFFFF);
  box-shadow: 0 2px 6px rgba(220, 38, 38, 0.22), 0 1px 2px rgba(185, 28, 28, 0.16);
}

.app-button[data-variant="danger"]::before {
  background: linear-gradient(135deg, #B91C1C 0%, #991B1B 100%);
}

.app-button[data-variant="danger"]:hover:not(:disabled) {
  box-shadow: 0 8px 18px -4px rgba(220, 38, 38, 0.34), 0 2px 6px -1px rgba(185, 28, 28, 0.2);
}

.app-button[data-variant="ghost"] {
  background: transparent;
  color: var(--color-brand-primary-strong, #0F766E);
  box-shadow: none;
}

.app-button[data-variant="ghost"]::before {
  display: none;
}

.app-button[data-variant="ghost"]:hover:not(:disabled) {
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
  box-shadow: none;
  transform: none;
}

.app-button:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring-offset, 0 0 0 2px #FFFFFF, 0 0 0 4px rgba(13, 148, 136, 0.52));
}

.app-button[data-variant="danger"]:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring-danger, 0 0 0 2px #FFFFFF, 0 0 0 4px rgba(220, 38, 38, 0.45));
}

.app-button:active:not(:disabled) {
  transform: translateY(0) scale(0.985);
}

.app-button:disabled {
  cursor: not-allowed;
  opacity: 0.56;
  box-shadow: none;
}

.spinner {
  width: 14px;
  height: 14px;
  flex-shrink: 0;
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

@media (max-width: 768px) {
  .app-button[data-size="md"] {
    min-height: 44px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .app-button,
  .app-button::before {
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
