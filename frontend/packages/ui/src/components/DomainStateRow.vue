<script setup lang="ts">
type DomainStateTone = "success" | "info" | "warning" | "danger" | "neutral" | "specialty";

type DomainStateAction = {
  key: string;
  label: string;
  disabled?: boolean;
  tone?: "primary" | "secondary" | "danger" | "ghost";
};

withDefaults(
  defineProps<{
    label: string;
    value?: string;
    helper?: string;
    tone?: DomainStateTone;
    actions?: DomainStateAction[];
  }>(),
  {
    value: undefined,
    helper: undefined,
    tone: "info",
    actions: () => []
  }
);

defineEmits<{
  action: [key: string];
}>();
</script>

<template>
  <article class="domain-state-row" :data-tone="tone">
    <div class="domain-state-row__main">
      <div class="domain-state-row__heading">
        <strong>{{ label }}</strong>
        <span v-if="value" class="domain-state-row__badge">
          <span class="domain-state-row__dot" aria-hidden="true"></span>
          {{ value }}
        </span>
      </div>
      <p v-if="helper">{{ helper }}</p>
      <slot></slot>
    </div>

    <div v-if="actions.length > 0 || $slots.actions" class="domain-state-row__actions">
      <slot name="actions">
        <button
          v-for="action in actions"
          :key="action.key"
          type="button"
          class="domain-state-row__action"
          :data-variant="action.tone ?? 'secondary'"
          :disabled="action.disabled"
          :aria-disabled="action.disabled"
          @click="$emit('action', action.key)"
        >
          {{ action.label }}
        </button>
      </slot>
    </div>

    <slot name="extra"></slot>
  </article>
</template>

<style scoped>
.domain-state-row {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: var(--space-4, 16px);
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-card, 16px);
  padding: var(--space-4, 16px) var(--space-5, 20px);
  background: var(--color-surface-elevated, #FFFFFF);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
  transition:
    border-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease),
    background-color var(--motion-duration-sm, 180ms) var(--motion-ease-standard, ease);
}

.domain-state-row:hover {
  border-color: var(--color-border-strong, #CBD5E1);
  box-shadow: var(--shadow-elevation-2);
}

.domain-state-row__main {
  display: grid;
  gap: var(--space-2, 8px);
  min-width: 0;
}

.domain-state-row__heading {
  display: flex;
  align-items: center;
  gap: var(--space-3, 12px);
  min-width: 0;
  flex-wrap: wrap;
}

.domain-state-row__heading strong {
  min-width: 0;
  overflow-wrap: anywhere;
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
}

.domain-state-row__main p,
.domain-state-row__main :deep(p) {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.domain-state-row__badge {
  min-height: 24px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid var(--domain-border, var(--color-status-info-border, #BAE6FD));
  border-radius: var(--radius-pill, 999px);
  padding: 2px 10px;
  background: var(--domain-bg, var(--color-status-info-bg, #F0F9FF));
  color: var(--domain-text, var(--color-status-info-text, #0369A1));
  font-size: 11px;
  font-weight: 600;
  line-height: 16px;
  white-space: nowrap;
}

.domain-state-row__dot {
  width: 6px;
  height: 6px;
  flex: 0 0 auto;
  border-radius: var(--radius-pill, 999px);
  background: var(--domain-dot, var(--color-status-info));
  box-shadow: 0 0 0 3px color-mix(in srgb, var(--domain-dot, var(--color-status-info)) 20%, transparent);
}

.domain-state-row__actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--space-2, 8px);
  flex: 0 0 auto;
}

.domain-state-row__action {
  min-height: 36px;
  border: 1px solid var(--color-border-strong, #CBD5E1);
  border-radius: var(--radius-input, 12px);
  padding: 0 var(--space-3, 12px);
  background: var(--color-surface-elevated, #FFFFFF);
  color: var(--color-text-primary);
  cursor: pointer;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  transition:
    background-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    border-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    box-shadow var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

/* Primary variant */
.domain-state-row__action[data-variant="primary"] {
  border-color: var(--color-brand-primary, #0D9488);
  background: var(--color-brand-primary, #0D9488);
  color: var(--color-on-brand, #FFFFFF);
}

.domain-state-row__action[data-variant="primary"]:hover:not(:disabled) {
  border-color: var(--color-brand-primary-strong, #0F766E);
  background: var(--color-brand-primary-strong, #0F766E);
  color: var(--color-on-brand, #FFFFFF);
}

/* Secondary variant */
.domain-state-row__action[data-variant="secondary"]:hover:not(:disabled) {
  border-color: var(--color-brand-primary, #0D9488);
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
}

/* Danger variant — giữ nguyên bảng màu đỏ khi hover */
.domain-state-row__action[data-variant="danger"] {
  border-color: var(--color-status-danger-border, #FECACA);
  background: var(--color-status-danger-bg, #FEF2F2);
  color: var(--color-status-danger-text, #B91C1C);
}

.domain-state-row__action[data-variant="danger"]:hover:not(:disabled) {
  border-color: var(--color-status-danger, #DC2626);
  background: var(--color-status-danger, #DC2626);
  color: var(--color-on-brand, #FFFFFF);
}

.domain-state-row__action[data-variant="danger"]:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring-danger, 0 0 0 2px #FFFFFF, 0 0 0 4px rgba(220, 38, 38, 0.45));
}

/* Ghost variant */
.domain-state-row__action[data-variant="ghost"] {
  border-color: transparent;
  background: transparent;
  color: var(--color-brand-primary-strong, #0F766E);
}

.domain-state-row__action[data-variant="ghost"]:hover:not(:disabled) {
  border-color: transparent;
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
}

.domain-state-row__action:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring-offset, 0 0 0 2px #FFFFFF, 0 0 0 4px rgba(13, 148, 136, 0.52));
}

.domain-state-row__action:disabled {
  cursor: not-allowed;
  opacity: 0.56;
}

.domain-state-row[data-tone="success"] {
  --domain-bg: var(--color-status-success-bg, #ECFDF5);
  --domain-border: var(--color-status-success-border, #A7F3D0);
  --domain-text: var(--color-status-success-text, #047857);
  --domain-dot: var(--color-status-success, #059669);
}

.domain-state-row[data-tone="info"] {
  --domain-bg: var(--color-status-info-bg, #F0F9FF);
  --domain-border: var(--color-status-info-border, #BAE6FD);
  --domain-text: var(--color-status-info-text, #0369A1);
  --domain-dot: var(--color-status-info, #0284C7);
}

.domain-state-row[data-tone="warning"] {
  --domain-bg: var(--color-status-warning-bg, #FFFBEB);
  --domain-border: var(--color-status-warning-border, #FDE68A);
  --domain-text: var(--color-status-warning-text, #B45309);
  --domain-dot: var(--color-status-warning, #D97706);
}

.domain-state-row[data-tone="danger"] {
  --domain-bg: var(--color-status-danger-bg, #FEF2F2);
  --domain-border: var(--color-status-danger-border, #FECACA);
  --domain-text: var(--color-status-danger-text, #B91C1C);
  --domain-dot: var(--color-status-danger, #DC2626);
}

.domain-state-row[data-tone="neutral"] {
  --domain-bg: var(--color-status-neutral-bg, #F8FAFC);
  --domain-border: var(--color-status-neutral-border, #E2E8F0);
  --domain-text: var(--color-status-neutral-text, #475569);
  --domain-dot: var(--color-status-draft, #64748B);
}

.domain-state-row[data-tone="specialty"] {
  --domain-bg: var(--color-status-specialty-bg, #F0FDFA);
  --domain-border: var(--color-status-specialty-border, #99F6E4);
  --domain-text: var(--color-status-specialty-text, #0F766E);
  --domain-dot: var(--color-status-specialty, #0F766E);
}

@media (max-width: 640px) {
  .domain-state-row {
    flex-direction: column;
  }

  .domain-state-row__actions {
    justify-content: flex-start;
  }
}

@media (prefers-reduced-motion: reduce) {
  .domain-state-row,
  .domain-state-row__action {
    transition: none;
  }
}
</style>
