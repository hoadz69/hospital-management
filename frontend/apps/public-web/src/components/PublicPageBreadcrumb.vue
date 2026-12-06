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
        <ArrowLeft :size="15" :stroke-width="2.1" class="back-arrow" aria-hidden="true" />
        <span>{{ backLabel }}</span>
      </RouterLink>

      <nav class="public-breadcrumb" aria-label="Breadcrumb">
        <ol class="crumb-list">
          <li
            v-for="(item, index) in items"
            :key="`${item.label}-${index}`"
            class="crumb-item"
            :class="{ 'is-current': index === items.length - 1 }"
          >
            <ChevronRight
              v-if="index > 0"
              :size="14"
              :stroke-width="2"
              class="crumb-sep"
              aria-hidden="true"
            />
            <RouterLink
              v-if="item.to && index < items.length - 1"
              :to="item.to"
              class="crumb-link"
            >
              {{ item.label }}
            </RouterLink>
            <span v-else class="crumb-current" aria-current="page">{{ item.label }}</span>
          </li>
        </ol>
      </nav>
    </div>
  </div>
</template>

<style scoped>
.public-nav-strip {
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  background: var(--color-surface-page, #F8FAFC);
}

.public-nav-strip.compact {
  border-bottom: 0;
  background: transparent;
}

.public-nav-strip-inner {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  padding: 11px 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px 20px;
  min-width: 0;
}

.public-nav-strip.compact .public-nav-strip-inner {
  width: 100%;
  padding: 0;
}

.public-back-btn {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  min-height: 36px;
  padding: 0 14px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 999px;
  background: #FFFFFF;
  color: var(--color-brand-primary-strong, #0F766E);
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  white-space: nowrap;
  flex-shrink: 0;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease, box-shadow 150ms ease;
}

.back-arrow {
  flex-shrink: 0;
  transition: transform 160ms ease;
}

.public-back-btn:hover {
  background: var(--color-surface-hero-mint, #F0FDFA);
  border-color: var(--color-brand-primary, #0D9488);
  color: var(--color-brand-primary-strong, #0F766E);
}

.public-back-btn:hover .back-arrow {
  transform: translateX(-2px);
}

.public-back-btn:focus-visible,
.crumb-link:focus-visible {
  outline: 0;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
}

.public-breadcrumb {
  min-width: 0;
  max-width: 100%;
}

.crumb-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 4px;
  font-size: 13px;
  color: var(--color-text-muted, #64748B);
  min-width: 0;
}

.crumb-item {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  min-width: 0;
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
  white-space: nowrap;
  transition: color 140ms ease;
}

.crumb-link:hover {
  color: var(--color-brand-primary-strong, #0F766E);
}

.crumb-current {
  color: var(--color-text-primary, #0F172A);
  font-weight: 600;
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

@media (max-width: 640px) {
  .public-nav-strip-inner {
    width: calc(100% - 24px);
    padding: 8px 0;
    gap: 6px;
    flex-direction: column;
    align-items: flex-start;
  }

  .public-back-btn {
    min-height: 44px;
    padding: 0 14px;
    font-size: 13px;
  }

  .public-breadcrumb {
    width: 100%;
  }

  .crumb-list {
    flex-wrap: nowrap;
    overflow: hidden;
    font-size: 12px;
  }

  .crumb-item {
    flex-shrink: 0;
  }

  .crumb-item.is-current {
    flex: 1 1 auto;
    min-width: 0;
    overflow: hidden;
  }

  .crumb-current {
    display: block;
    overflow: hidden;
    text-overflow: ellipsis;
    white-space: nowrap;
  }
}

@media (prefers-reduced-motion: reduce) {
  .back-arrow {
    transition: none;
  }

  .public-back-btn:hover .back-arrow {
    transform: none;
  }
}
</style>
