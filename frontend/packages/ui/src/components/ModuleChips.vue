<script setup lang="ts">
import { computed } from "vue";

type ModuleChipTone = "success" | "info" | "warning" | "danger" | "neutral" | "specialty";

type ModuleChipItem = {
  key: string;
  label: string;
  enabled?: boolean;
  tone?: ModuleChipTone;
};

const props = withDefaults(
  defineProps<{
    items: ModuleChipItem[];
    label?: string;
    helper?: string;
    total?: number;
    showCount?: boolean;
    compact?: boolean;
  }>(),
  {
    label: undefined,
    helper: undefined,
    total: undefined,
    showCount: true,
    compact: false
  }
);

const enabledCount = computed(() => props.items.filter((item) => item.enabled !== false).length);
const totalCount = computed(() => props.total ?? props.items.length);

function itemTitle(item: ModuleChipItem): string {
  return `${item.label} — ${item.enabled !== false ? "Đang bật" : "Đang tắt"}`;
}
</script>

<template>
  <!-- Chế độ compact: căn thẳng 1 hàng ngang duy nhất (chấm trạng thái trái + badge số lượng phải) -->
  <div v-if="compact" class="module-chips module-chips--compact">
    <div class="module-chips__list" :aria-label="label">
      <span
        v-for="item in items"
        :key="item.key"
        class="module-chips__item"
        :data-tone="item.tone ?? 'success'"
        :data-enabled="item.enabled !== false"
        :title="itemTitle(item)"
      ></span>
    </div>
    <slot name="extra">
      <span v-if="showCount" class="module-chips__count">{{ enabledCount }}/{{ totalCount }}</span>
    </slot>
  </div>

  <!-- Chế độ đầy đủ -->
  <div v-else class="module-chips">
    <div v-if="label || showCount || $slots.extra" class="module-chips__header">
      <div class="module-chips__heading">
        <p v-if="label" class="module-chips__label">{{ label }}</p>
        <p v-if="helper" class="module-chips__helper">{{ helper }}</p>
      </div>
      <slot name="extra">
        <span v-if="showCount" class="module-chips__count">{{ enabledCount }}/{{ totalCount }}</span>
      </slot>
    </div>

    <div class="module-chips__list" :aria-label="label">
      <span
        v-for="item in items"
        :key="item.key"
        class="module-chips__item"
        :data-tone="item.tone ?? 'success'"
        :data-enabled="item.enabled !== false"
        :title="itemTitle(item)"
      >
        <span class="module-chips__dot" aria-hidden="true"></span>
        <span class="module-chips__text">{{ item.label }}</span>
      </span>
    </div>
  </div>
</template>

<style scoped>
.module-chips {
  display: grid;
  gap: var(--space-2, 8px);
  min-width: 0;
}

.module-chips--compact {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex-wrap: nowrap;
  min-width: 0;
}

.module-chips__header {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-3, 12px);
}

.module-chips__heading {
  min-width: 0;
}

.module-chips__label,
.module-chips__helper {
  margin: 0;
}

.module-chips__label {
  color: var(--color-text-primary);
  font-size: var(--text-caption-size, 12px);
  font-weight: 700;
  line-height: var(--text-caption-line-height, 18px);
}

.module-chips__helper {
  margin-top: var(--space-1, 4px);
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 16px;
}

.module-chips__count {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 22px;
  padding: 2px 9px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: var(--radius-pill, 999px);
  background: var(--color-surface-muted, #F1F5F9);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  line-height: 16px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  flex-shrink: 0;
}

.module-chips__list {
  display: flex;
  flex-wrap: wrap;
  gap: var(--space-2, 8px);
  min-width: 0;
}

.module-chips--compact .module-chips__list {
  display: inline-flex;
  align-items: center;
  flex-wrap: nowrap;
  gap: 4px;
}

.module-chips__item {
  min-height: 26px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  max-width: 100%;
  border: 1px solid var(--chip-border, var(--color-status-success-border, #A7F3D0));
  border-radius: var(--radius-pill, 999px);
  padding: 3px 10px;
  background: var(--chip-bg, var(--color-status-success-bg, #ECFDF5));
  color: var(--chip-text, var(--color-status-success-text, #047857));
  font-size: 12px;
  font-weight: 600;
  line-height: 16px;
}

.module-chips--compact .module-chips__item {
  width: 8px;
  height: 8px;
  min-height: 8px;
  flex: 0 0 auto;
  border: 0;
  border-radius: 999px;
  padding: 0;
  background: var(--chip-dot, var(--color-status-success, #059669));
}

.module-chips__item[data-enabled="false"] {
  border-color: var(--color-border-subtle, #E2E8F0);
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-muted, #64748B);
}

.module-chips--compact .module-chips__item[data-enabled="false"] {
  background: transparent;
  border: 1.5px solid #94A3B8;
}

.module-chips__dot {
  width: 6px;
  height: 6px;
  flex: 0 0 auto;
  border-radius: var(--radius-pill, 999px);
  background: var(--chip-dot, var(--color-status-success));
}

.module-chips__item[data-enabled="false"] .module-chips__dot {
  width: 7px;
  height: 7px;
  background: transparent;
  border: 1.5px solid #94A3B8;
}

.module-chips__text {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.module-chips__item[data-tone="success"] {
  --chip-bg: var(--color-status-success-bg, #ECFDF5);
  --chip-border: var(--color-status-success-border, #A7F3D0);
  --chip-text: var(--color-status-success-text, #047857);
  --chip-dot: var(--color-status-success, #059669);
}

.module-chips__item[data-tone="info"] {
  --chip-bg: var(--color-status-info-bg, #F0F9FF);
  --chip-border: var(--color-status-info-border, #BAE6FD);
  --chip-text: var(--color-status-info-text, #0369A1);
  --chip-dot: var(--color-status-info, #0284C7);
}

.module-chips__item[data-tone="warning"] {
  --chip-bg: var(--color-status-warning-bg, #FFFBEB);
  --chip-border: var(--color-status-warning-border, #FDE68A);
  --chip-text: var(--color-status-warning-text, #B45309);
  --chip-dot: var(--color-status-warning, #D97706);
}

.module-chips__item[data-tone="danger"] {
  --chip-bg: var(--color-status-danger-bg, #FEF2F2);
  --chip-border: var(--color-status-danger-border, #FECACA);
  --chip-text: var(--color-status-danger-text, #B91C1C);
  --chip-dot: var(--color-status-danger, #DC2626);
}

.module-chips__item[data-tone="neutral"] {
  --chip-bg: var(--color-status-neutral-bg, #F8FAFC);
  --chip-border: var(--color-status-neutral-border, #E2E8F0);
  --chip-text: var(--color-status-neutral-text, #475569);
  --chip-dot: var(--color-status-draft, #64748B);
}

.module-chips__item[data-tone="specialty"] {
  --chip-bg: var(--color-status-specialty-bg, #F0FDFA);
  --chip-border: var(--color-status-specialty-border, #99F6E4);
  --chip-text: var(--color-status-specialty-text, #0F766E);
  --chip-dot: var(--color-status-specialty, #0F766E);
}
</style>
