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
          <span aria-hidden="true"></span>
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
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card, 16px);
  padding: var(--space-4, 16px) var(--space-5, 20px);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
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
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--domain-color, var(--color-status-info)) 26%, transparent);
  border-radius: var(--radius-pill, 999px);
  padding: 2px 10px;
  background: color-mix(in srgb, var(--domain-color, var(--color-status-info)) 10%, var(--color-surface-elevated));
  color: var(--domain-color, var(--color-status-info));
  font-size: 11px;
  font-weight: 600;
  line-height: 16px;
  white-space: nowrap;
}

.domain-state-row__badge span {
  width: 6px;
  height: 6px;
  border-radius: var(--radius-pill, 999px);
  background: currentColor;
}

.domain-state-row__actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--space-2, 8px);
  flex: 0 0 auto;
}

.domain-state-row__action {
  min-height: 34px;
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
    background var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    border-color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease),
    color var(--motion-duration-xs, 120ms) var(--motion-ease-standard, ease);
}

.domain-state-row__action[data-variant="primary"] {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.domain-state-row__action[data-variant="primary"]:hover:not(:disabled) {
  border-color: var(--color-brand-primary-strong);
  background: var(--color-brand-primary-strong);
}

.domain-state-row__action[data-variant="danger"] {
  border-color: color-mix(in srgb, var(--color-status-danger) 40%, transparent);
  background: color-mix(in srgb, var(--color-status-danger) 8%, var(--color-surface-elevated));
  color: var(--color-status-danger);
}

.domain-state-row__action[data-variant="ghost"] {
  border-color: transparent;
  background: transparent;
  color: var(--color-brand-primary-strong, var(--color-brand-primary));
}

.domain-state-row__action:hover:not(:disabled) {
  border-color: var(--color-brand-primary);
  background: var(--color-surface-hero-mint, #F0FDFA);
  color: var(--color-brand-primary-strong, #0F766E);
}

.domain-state-row__action:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring);
}

.domain-state-row__action:disabled {
  cursor: not-allowed;
  opacity: 0.56;
}

.domain-state-row[data-tone="success"] {
  --domain-color: var(--color-status-success);
}

.domain-state-row[data-tone="info"] {
  --domain-color: var(--color-status-info);
}

.domain-state-row[data-tone="warning"] {
  --domain-color: var(--color-status-warning);
}

.domain-state-row[data-tone="danger"] {
  --domain-color: var(--color-status-danger);
}

.domain-state-row[data-tone="neutral"] {
  --domain-color: var(--color-status-draft);
}

.domain-state-row[data-tone="specialty"] {
  --domain-color: var(--color-status-specialty);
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
  .domain-state-row__action {
    transition: none;
  }
}
</style>
