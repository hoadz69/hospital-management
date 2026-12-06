<script setup lang="ts">
import { computed } from "vue";
import {
  AlertCircle,
  AlertTriangle,
  CheckCircle2,
  CircleDot,
  Info,
  Loader2,
  Sparkles
} from "lucide-vue-next";

type StatePanelTone = "loading" | "info" | "success" | "warning" | "danger" | "neutral" | "specialty";

const props = withDefaults(
  defineProps<{
    title: string;
    description?: string;
    tone?: StatePanelTone;
    busy?: boolean;
  }>(),
  {
    description: undefined,
    tone: "info",
    busy: false
  }
);

const iconComponent = computed(() => {
  switch (props.tone) {
    case "loading":
      return Loader2;
    case "success":
      return CheckCircle2;
    case "warning":
      return AlertTriangle;
    case "danger":
      return AlertCircle;
    case "specialty":
      return Sparkles;
    case "neutral":
      return CircleDot;
    case "info":
    default:
      return Info;
  }
});
</script>

<template>
  <section
    class="state-panel"
    :data-tone="props.tone"
    :role="props.tone === 'danger' ? 'alert' : 'status'"
    :aria-busy="props.busy || props.tone === 'loading'"
  >
    <div class="state-panel__mark" aria-hidden="true">
      <component
        :is="iconComponent"
        :size="18"
        :stroke-width="2"
        :class="{ 'state-panel__spin': props.tone === 'loading' }"
      />
    </div>

    <div class="state-panel__copy">
      <h2>{{ props.title }}</h2>
      <p v-if="props.description">{{ props.description }}</p>
      <slot></slot>
    </div>

    <div v-if="$slots.action" class="state-panel__action">
      <slot name="action"></slot>
    </div>
  </section>
</template>

<style scoped>
.state-panel {
  position: relative;
  overflow: hidden;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: var(--space-4, 16px);
  border: 1px solid var(--state-panel-border, var(--color-status-info-border, #BAE6FD));
  border-radius: var(--radius-card, 16px);
  padding: var(--space-4, 16px) var(--space-5, 20px) var(--space-4, 16px) 22px;
  background: linear-gradient(
    95deg,
    var(--state-panel-bg, var(--color-status-info-bg, #F0F9FF)) 0%,
    var(--color-surface-elevated, #FFFFFF) 75%
  );
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
}

.state-panel::before {
  content: "";
  position: absolute;
  inset: 10px auto 10px 0;
  width: 3.5px;
  border-radius: 0 4px 4px 0;
  background: var(--state-panel-color, var(--color-brand-primary));
}

.state-panel__mark {
  width: 40px;
  height: 40px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: var(--radius-button, 12px);
  border: 1px solid var(--state-panel-border, var(--color-border-subtle, #E2E8F0));
  background: var(--color-surface-elevated, #FFFFFF);
  color: var(--state-panel-text, var(--state-panel-color, var(--color-brand-primary)));
  box-shadow: var(--shadow-elevation-1);
}

.state-panel__spin {
  animation: state-panel-spin 900ms linear infinite;
}

.state-panel__copy {
  min-width: 0;
  display: grid;
  gap: var(--space-1, 4px);
}

.state-panel__copy h2,
.state-panel__copy p,
.state-panel__copy :deep(p) {
  margin: 0;
}

.state-panel__copy h2 {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 700;
  line-height: 20px;
  overflow-wrap: anywhere;
}

.state-panel__copy p,
.state-panel__copy :deep(p) {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 500;
  line-height: 20px;
}

.state-panel__action {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: var(--space-2, 8px);
}

.state-panel[data-tone="loading"] {
  --state-panel-color: var(--color-brand-primary);
  --state-panel-bg: var(--color-status-specialty-bg, #F0FDFA);
  --state-panel-border: var(--color-status-specialty-border, #99F6E4);
  --state-panel-text: var(--color-brand-primary-strong, #0F766E);
}

.state-panel[data-tone="info"] {
  --state-panel-color: var(--color-status-info);
  --state-panel-bg: var(--color-status-info-bg, #F0F9FF);
  --state-panel-border: var(--color-status-info-border, #BAE6FD);
  --state-panel-text: var(--color-status-info-text, #0369A1);
}

.state-panel[data-tone="success"] {
  --state-panel-color: var(--color-status-success);
  --state-panel-bg: var(--color-status-success-bg, #ECFDF5);
  --state-panel-border: var(--color-status-success-border, #A7F3D0);
  --state-panel-text: var(--color-status-success-text, #047857);
}

.state-panel[data-tone="warning"] {
  --state-panel-color: var(--color-status-warning);
  --state-panel-bg: var(--color-status-warning-bg, #FFFBEB);
  --state-panel-border: var(--color-status-warning-border, #FDE68A);
  --state-panel-text: var(--color-status-warning-text, #B45309);
}

.state-panel[data-tone="danger"] {
  --state-panel-color: var(--color-status-danger);
  --state-panel-bg: var(--color-status-danger-bg, #FEF2F2);
  --state-panel-border: var(--color-status-danger-border, #FECACA);
  --state-panel-text: var(--color-status-danger-text, #B91C1C);
}

.state-panel[data-tone="neutral"] {
  --state-panel-color: var(--color-status-draft);
  --state-panel-bg: var(--color-status-neutral-bg, #F8FAFC);
  --state-panel-border: var(--color-status-neutral-border, #E2E8F0);
  --state-panel-text: var(--color-status-neutral-text, #475569);
}

.state-panel[data-tone="specialty"] {
  --state-panel-color: var(--color-status-specialty);
  --state-panel-bg: var(--color-status-specialty-bg, #F0FDFA);
  --state-panel-border: var(--color-status-specialty-border, #99F6E4);
  --state-panel-text: var(--color-status-specialty-text, #0F766E);
}

@keyframes state-panel-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 640px) {
  .state-panel {
    grid-template-columns: auto minmax(0, 1fr);
    align-items: start;
  }

  .state-panel__action {
    grid-column: 1 / -1;
    width: 100%;
    justify-content: flex-start;
  }

  .state-panel__action :deep(.app-button) {
    width: 100%;
  }
}

@media (prefers-reduced-motion: reduce) {
  .state-panel__spin {
    animation-duration: 1600ms;
  }
}
</style>
