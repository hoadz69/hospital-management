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
  <section class="state-panel" :data-tone="props.tone" :aria-busy="props.busy || props.tone === 'loading'">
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
  border: 1px solid color-mix(in srgb, var(--state-panel-color, var(--color-brand-primary)) 22%, var(--color-border-subtle));
  border-radius: var(--radius-card, 16px);
  padding: var(--space-4, 16px) var(--space-5, 20px);
  background: color-mix(in srgb, var(--state-panel-color, var(--color-brand-primary)) 6%, var(--color-surface-elevated));
  color: var(--color-text-primary);
  box-shadow: var(--shadow-elevation-1);
}

.state-panel::before {
  content: "";
  position: absolute;
  inset: 0 auto 0 0;
  width: 4px;
  background: var(--state-panel-color, var(--color-brand-primary));
}

.state-panel__mark {
  width: 38px;
  height: 38px;
  display: grid;
  place-items: center;
  border-radius: 12px;
  background: color-mix(in srgb, var(--state-panel-color, var(--color-brand-primary)) 12%, var(--color-surface-elevated));
  color: var(--state-panel-color, var(--color-brand-primary));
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
  justify-content: flex-end;
  gap: var(--space-2, 8px);
}

.state-panel[data-tone="loading"] {
  --state-panel-color: var(--color-brand-primary);
}

.state-panel[data-tone="info"] {
  --state-panel-color: var(--color-status-info);
}

.state-panel[data-tone="success"] {
  --state-panel-color: var(--color-status-success);
}

.state-panel[data-tone="warning"] {
  --state-panel-color: var(--color-status-warning);
}

.state-panel[data-tone="danger"] {
  --state-panel-color: var(--color-status-danger);
}

.state-panel[data-tone="neutral"] {
  --state-panel-color: var(--color-status-draft);
}

.state-panel[data-tone="specialty"] {
  --state-panel-color: var(--color-status-specialty);
}

@keyframes state-panel-spin {
  to {
    transform: rotate(360deg);
  }
}

@media (max-width: 640px) {
  .state-panel {
    grid-template-columns: 1fr;
    justify-items: start;
  }

  .state-panel__action,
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
