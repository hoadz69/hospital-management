<script setup lang="ts">
import { AppButton } from "@clinic-saas/ui";
import { Bell, ChevronRight, Menu, Plus, Search, X } from "lucide-vue-next";

withDefaults(
  defineProps<{
    title?: string;
    subtitle?: string;
    showSearch?: boolean;
    showCreateAction?: boolean;
    sidebarOpen?: boolean;
  }>(),
  {
    title: "Quản lý phòng khám",
    subtitle: "Điều phối toàn bộ phòng khám và trạng thái vận hành nền tảng.",
    showSearch: true,
    showCreateAction: true,
    sidebarOpen: false
  }
);

const emit = defineEmits<{
  (event: "toggle-sidebar"): void;
  (event: "open-command-palette"): void;
}>();
</script>

<template>
  <header class="topbar">
    <button
      type="button"
      class="hamburger"
      :aria-label="sidebarOpen ? 'Đóng menu điều hướng' : 'Mở menu điều hướng'"
      :aria-expanded="sidebarOpen"
      @click="emit('toggle-sidebar')"
    >
      <X v-if="sidebarOpen" :size="20" :stroke-width="2" aria-hidden="true" />
      <Menu v-else :size="20" :stroke-width="2" aria-hidden="true" />
    </button>

    <div class="topbar-heading" aria-label="Đường dẫn hiện tại">
      <RouterLink to="/dashboard" class="topbar-root">Quản trị Nền tảng</RouterLink>
      <ChevronRight :size="14" :stroke-width="2" class="topbar-sep" aria-hidden="true" />
      <h1>{{ title }}</h1>
      <p v-if="subtitle">{{ subtitle }}</p>
    </div>

    <div class="topbar-actions">
      <button
        v-if="showSearch"
        type="button"
        class="search"
        aria-label="Mở bảng tìm kiếm nhanh"
        @click="emit('open-command-palette')"
      >
        <Search :size="16" :stroke-width="2" class="search-icon" aria-hidden="true" />
        <span class="search-label">Tìm phòng khám, mã định danh hoặc tên miền...</span>
        <kbd>Ctrl K</kbd>
      </button>
      <RouterLink to="/monitoring" class="icon-button" aria-label="Cảnh báo và giám sát hệ thống" title="Giám sát hệ thống">
        <Bell :size="18" :stroke-width="1.9" aria-hidden="true" />
      </RouterLink>
      <RouterLink v-if="showCreateAction" to="/owner/tenants/onboard" class="create-link">
        <AppButton label="Thêm phòng khám" pill>
          <template #icon>
            <Plus :size="16" :stroke-width="2.2" />
          </template>
        </AppButton>
      </RouterLink>
    </div>
  </header>
</template>

<style scoped>
.topbar {
  box-sizing: border-box;
  min-height: 60px;
  min-width: 0;
  max-width: 100%;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-5);
  overflow-x: clip;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 var(--space-6);
  background: var(--color-surface-elevated);
}

.topbar *,
.topbar *::before,
.topbar *::after {
  box-sizing: border-box;
}

.hamburger {
  display: none;
  width: 40px;
  height: 40px;
  flex-shrink: 0;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  cursor: pointer;
}

.hamburger:hover {
  background: var(--color-surface-hero-mint, #f0fdfa);
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong, #0f766e);
}

.hamburger:focus-visible {
  outline: 2px solid var(--color-brand-primary);
  outline-offset: 2px;
}

.topbar-heading {
  flex: 1 1 auto;
  display: flex;
  align-items: center;
  gap: 6px;
  min-width: 0;
  color: var(--color-text-muted);
  font-size: 13px;
  white-space: nowrap;
}

.topbar-root {
  color: var(--color-text-secondary);
  font-weight: 600;
  text-decoration: none;
}

.topbar-root:hover {
  color: var(--color-brand-primary);
}

.topbar-sep {
  flex-shrink: 0;
  color: var(--color-text-muted);
}

.topbar-heading h1,
.topbar-heading p {
  margin: 0;
}

.topbar-heading h1 {
  min-width: 0;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 700;
  text-overflow: ellipsis;
}

.topbar-heading p {
  display: none;
}

.topbar-actions {
  min-width: 0;
  display: flex;
  flex: 0 1 auto;
  align-items: center;
  gap: var(--space-3);
}

.search {
  width: min(360px, 34vw);
  min-width: 0;
  min-height: 38px;
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: var(--space-2);
  align-items: center;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-muted);
  cursor: pointer;
  text-align: left;
  font: inherit;
  font-size: 13px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-icon {
  color: var(--color-brand-primary);
}

.search-label {
  min-width: 0;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.search:hover,
.search:focus-visible {
  border-color: var(--color-brand-primary);
  box-shadow: var(--shadow-focus-ring);
  outline: none;
}

.search kbd {
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  padding: 2px 6px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
}

.icon-button {
  width: 38px;
  height: 38px;
  display: inline-grid;
  place-items: center;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  text-decoration: none;
  cursor: pointer;
  transition: border-color 150ms ease, color 150ms ease, background 150ms ease;
}

.icon-button:hover,
.icon-button:focus-visible {
  background: var(--color-surface-hero-mint, #f0fdfa);
  border-color: var(--color-brand-primary);
  color: var(--color-brand-primary-strong, #0f766e);
  outline: none;
}

.create-link {
  flex: 0 0 auto;
  text-decoration: none;
}

@media (max-width: 1023px) {
  .hamburger {
    display: inline-flex;
  }

  .topbar {
    padding: 0 var(--space-5);
    gap: var(--space-3);
  }

  .search {
    width: min(240px, 38vw);
  }
}

@media (max-width: 640px) {
  .topbar {
    min-height: 60px;
    align-items: center;
    flex-wrap: nowrap;
    gap: var(--space-2);
    padding: 0 var(--space-4);
  }

  .hamburger {
    width: 44px;
    height: 44px;
    min-height: 44px;
  }

  .topbar-heading {
    flex: 1 1 auto;
    overflow: hidden;
  }

  .topbar-actions {
    flex: 0 0 auto;
    flex-basis: auto;
    flex-wrap: nowrap;
    justify-content: flex-end;
    gap: var(--space-2);
  }

  .search {
    width: 44px;
    height: 44px;
    min-height: 44px;
    grid-template-columns: 1fr;
    place-items: center;
    padding: 0;
  }

  .search-label,
  .search kbd,
  .icon-button,
  .create-link {
    display: none;
  }
}
</style>
