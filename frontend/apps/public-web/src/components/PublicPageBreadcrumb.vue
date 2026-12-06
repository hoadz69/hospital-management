<script setup lang="ts">
import { ArrowLeft, ChevronRight } from "lucide-vue-next";
import { RouterLink } from "vue-router";

export type BreadcrumbItem = {
  label: string;
  to?: string;
};

withDefaults(
  defineProps<{
    backTo: string;
    backLabel: string;
    items: readonly BreadcrumbItem[];
    compact?: boolean;
  }>(),
  {
    compact: false
  }
);
</script>

<template>
  <div class="public-nav-strip" :class="{ compact }">
    <div class="public-nav-strip-inner">
      <RouterLink :to="backTo" class="public-back-btn">
        <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
        <span>{{ backLabel }}</span>
      </RouterLink>

      <nav class="public-breadcrumb" aria-label="Đường dẫn trang">
        <template v-for="(item, index) in items" :key="`${item.label}-${index}`">
          <ChevronRight v-if="index > 0" :size="14" :stroke-width="2" class="crumb-sep" aria-hidden="true" />
          <RouterLink v-if="item.to && index < items.length - 1" :to="item.to" class="crumb-link">
            {{ item.label }}
          </RouterLink>
          <span v-else class="crumb-current" aria-current="page">{{ item.label }}</span>
        </template>
      </nav>
    </div>
  </div>
</template>

<style scoped>
.public-nav-strip {
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  background: var(--color-surface-elevated, #FFFFFF);
}

.public-nav-strip.compact {
  border-bottom: 0;
  background: transparent;
}

.public-nav-strip-inner {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  padding: 12px 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px 20px;
}

.public-nav-strip.compact .public-nav-strip-inner {
  width: 100%;
  padding: 0;
}

.public-back-btn {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 36px;
  padding: 0 14px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 999px;
  background: var(--color-surface-elevated, #FFFFFF);
  color: var(--color-brand-primary-strong, #0F766E);
  font-size: 13.5px;
  font-weight: 600;
  text-decoration: none;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.public-back-btn:hover {
  background: var(--color-surface-hero-mint, #F0FDFA);
  border-color: var(--color-brand-primary, #0D9488);
  color: var(--color-brand-primary-strong, #0F766E);
}

.public-back-btn:focus-visible,
.crumb-link:focus-visible {
  outline: 0;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
}

.public-breadcrumb {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 6px;
  font-size: 13px;
  color: var(--color-text-muted, #64748B);
}

.crumb-sep {
  color: #94A3B8;
  flex-shrink: 0;
}

.crumb-link {
  color: var(--color-text-secondary, #475569);
  font-weight: 500;
  text-decoration: none;
  border-radius: 6px;
  padding: 2px 4px;
}

.crumb-link:hover {
  color: var(--color-brand-primary-strong, #0F766E);
}

.crumb-current {
  color: var(--color-text-primary, #0F172A);
  font-weight: 600;
}
</style>
