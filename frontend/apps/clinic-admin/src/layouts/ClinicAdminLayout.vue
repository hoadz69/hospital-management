<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, RouterView, useRoute } from "vue-router";
import { mockTenant } from "@clinic-saas/shared-types";
import { websiteBuilderRoutePaths } from "../router";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

type NavItem = {
  icon: string;
  label: string;
  to: string;
  enabled: boolean;
};

const route = useRoute();
const sidebarOpen = ref(false);

const topbarTitle = computed(() => route.meta.title ?? "Clinic Admin");

const realtimeBadge = computed(() => {
  const state = clinicRealtimeService.connectionState.value;
  if (state === "connected") {
    return { label: "Live", tone: "live" as const };
  }
  if (state === "connecting" || state === "reconnecting") {
    return { label: "Đang kết nối", tone: "connecting" as const };
  }
  return { label: "Offline", tone: "offline" as const };
});

onMounted(() => {
  void clinicRealtimeService.start();
});

onUnmounted(() => {
  void clinicRealtimeService.stop();
});

const navItems: NavItem[] = [
  { icon: "▦", label: "Dashboard", to: "/dashboard", enabled: true },
  { icon: "✎", label: "Website Builder", to: websiteBuilderRoutePaths.builder, enabled: true },
  { icon: "☰", label: "Menu/Content", to: websiteBuilderRoutePaths.menuContent, enabled: true },
  { icon: "◷", label: "Publish History", to: websiteBuilderRoutePaths.publishHistory, enabled: true },
  { icon: "🎨", label: "Brand & Logo", to: websiteBuilderRoutePaths.brandLogo, enabled: true },
  { icon: "▭", label: "Sliders", to: websiteBuilderRoutePaths.sliders, enabled: true },
  { icon: "▱", label: "Templates", to: websiteBuilderRoutePaths.templates, enabled: true },
  { icon: "🌐", label: "Domains", to: websiteBuilderRoutePaths.domains, enabled: true },
  { icon: "🩺", label: "Services", to: "/services", enabled: true },
  { icon: "👨‍⚕", label: "Doctors", to: "/staff", enabled: true },
  { icon: "📅", label: "Appointments", to: "/appointments", enabled: true },
  { icon: "👥", label: "Patients", to: "/patients", enabled: true },
  { icon: "📋", label: "Records", to: "/records", enabled: true },
  { icon: "💳", label: "Payments", to: "/billing", enabled: true },
  { icon: "📊", label: "Reports", to: "/reports", enabled: true },
  { icon: "●", label: "Notifications", to: "/notifications", enabled: true },
  { icon: "⚙", label: "Settings", to: "/settings", enabled: true }
];

function toggleSidebar() {
  sidebarOpen.value = !sidebarOpen.value;
}

function closeSidebar() {
  sidebarOpen.value = false;
}

watch(
  () => route.fullPath,
  () => closeSidebar()
);
</script>

<template>
  <div class="clinic-layout" :class="{ 'clinic-layout--nav-open': sidebarOpen }">
    <aside class="clinic-sidebar" :class="{ 'clinic-sidebar--open': sidebarOpen }">
      <div class="brand-block">
        <span class="brand-mark" aria-hidden="true"></span>
        <strong>Clinic Admin</strong>
      </div>

      <nav class="sidebar-nav" aria-label="Clinic admin navigation">
        <template v-for="item in navItems" :key="item.label">
          <RouterLink v-if="item.enabled" class="nav-item" :to="item.to" @click="closeSidebar">
            <span aria-hidden="true">{{ item.icon }}</span>
            <strong>{{ item.label }}</strong>
          </RouterLink>
          <span v-else class="nav-item nav-item--disabled" :title="`${item.label} sẽ được đồng bộ ở slice tiếp theo`">
            <span aria-hidden="true">{{ item.icon }}</span>
            <strong>{{ item.label }}</strong>
          </span>
        </template>
      </nav>
    </aside>

    <div v-if="sidebarOpen" class="sidebar-backdrop" aria-hidden="true" @click="closeSidebar"></div>

    <div class="clinic-main">
      <header class="clinic-topbar">
        <button class="menu-button" type="button" :aria-expanded="sidebarOpen" @click="toggleSidebar">
          Menu
        </button>
        <h1>{{ topbarTitle }}</h1>
        <div class="topbar-spacer" aria-hidden="true"></div>
        <div class="topbar-status-group">
          <span
            class="realtime-pill"
            :class="`realtime-pill--${realtimeBadge.tone}`"
            role="status"
            aria-live="polite"
            :title="`Trạng thái realtime: ${realtimeBadge.label}`"
          >
            <span class="realtime-dot" aria-hidden="true"></span>
            <span>{{ realtimeBadge.label }}</span>
          </span>
          <button class="tenant-pill" type="button">
            <span aria-hidden="true">🏥</span>
            <strong>{{ mockTenant.slug }}</strong>
            <span aria-hidden="true">▾</span>
          </button>
        </div>
        <span class="user-avatar" aria-label="Current user">M</span>
      </header>

      <main class="clinic-content">
        <RouterView />
      </main>
    </div>
  </div>
</template>

<style scoped>
.clinic-layout {
  min-height: 100vh;
  display: grid;
  grid-template-columns: 240px minmax(0, 1fr);
  background: var(--color-surface-page);
  color: var(--color-text-primary);
}

.clinic-sidebar {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 4px;
  padding: 24px 16px;
  background: var(--color-admin-sidebar);
  color: var(--color-on-brand);
  overflow: hidden;
}

.brand-block {
  min-height: 44px;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 0 8px 16px;
}

.brand-mark {
  width: 28px;
  height: 28px;
  flex: 0 0 auto;
  border-radius: 8px;
  background: var(--color-brand-primary);
}

.brand-block strong {
  color: var(--color-on-brand);
  font-size: 13px;
  line-height: 16px;
}

.sidebar-nav {
  display: grid;
  gap: 4px;
}

.nav-item {
  min-height: 32px;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 8px;
  padding: 0 10px;
  color: color-mix(in srgb, var(--color-on-brand) 70%, var(--color-text-muted));
  font-size: 12px;
  line-height: 15px;
}

.nav-item span {
  width: 13px;
  flex: 0 0 13px;
  text-align: center;
  font-size: 13px;
  line-height: 13px;
}

.nav-item strong {
  min-width: 0;
  font-weight: 400;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.nav-item.router-link-active,
.nav-item.router-link-exact-active {
  background: color-mix(in srgb, var(--color-admin-sidebar) 82%, var(--color-surface-elevated));
  color: var(--color-on-brand);
}

.nav-item.router-link-active strong,
.nav-item.router-link-exact-active strong {
  font-weight: 700;
}

.nav-item--disabled {
  cursor: not-allowed;
  opacity: 0.78;
}

.clinic-main {
  min-width: 0;
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
}

.clinic-topbar {
  min-width: 0;
  min-height: 128px;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto auto;
  align-items: center;
  gap: 16px;
  border: 1px solid var(--color-border-subtle);
  border-left: 0;
  padding: 14px 28px;
  background: var(--color-surface-elevated);
}

.clinic-topbar h1 {
  margin: 0;
  color: var(--color-text-primary);
  font-size: 18px;
  line-height: 22px;
}

.topbar-spacer {
  min-width: 0;
}

.menu-button {
  display: none;
  min-height: 38px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 12px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 800;
}

.topbar-status-group {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-width: 0;
}

.realtime-pill {
  min-height: 27px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 700;
  line-height: 1;
  white-space: nowrap;
}

.realtime-dot {
  width: 6px;
  height: 6px;
  flex: 0 0 auto;
  border-radius: 999px;
  background: var(--color-text-muted);
}

.realtime-pill--live {
  border-color: color-mix(in srgb, var(--color-status-success) 26%, transparent);
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
  color: var(--color-status-success);
}

.realtime-pill--live .realtime-dot {
  background: var(--color-status-success);
}

.realtime-pill--connecting {
  border-color: color-mix(in srgb, var(--color-status-warning) 26%, transparent);
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.realtime-pill--connecting .realtime-dot {
  background: var(--color-status-warning);
}

.realtime-pill--offline {
  color: var(--color-text-muted);
}

.tenant-pill {
  min-height: 27px;
  display: flex;
  align-items: center;
  gap: 8px;
  border: 0;
  border-radius: 8px;
  padding: 0 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
}

.tenant-pill strong {
  max-width: 160px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.tenant-pill span:last-child {
  color: var(--color-text-muted);
  font-size: 10px;
}

.user-avatar {
  width: 32px;
  height: 32px;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: var(--color-brand-secondary);
  color: var(--color-on-brand);
  font-size: 13px;
  font-weight: 700;
}

.clinic-content {
  min-width: 0;
  padding: 24px 28px;
}

.sidebar-backdrop {
  position: fixed;
  inset: 0;
  z-index: 40;
  background: color-mix(in srgb, var(--color-admin-sidebar) 52%, transparent);
}

@media (max-width: 1023px) {
  .clinic-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .clinic-sidebar {
    position: fixed;
    inset: 0 auto 0 0;
    z-index: 50;
    width: min(280px, 84vw);
    transform: translateX(-100%);
    transition: transform var(--motion-duration-sm) var(--motion-ease-standard);
  }

  .clinic-sidebar--open {
    transform: translateX(0);
  }

  .menu-button {
    display: inline-flex;
    align-items: center;
    justify-content: center;
  }

  .clinic-topbar {
    grid-template-columns: auto minmax(0, 1fr) auto;
    min-height: 96px;
  }

  .topbar-spacer {
    display: none;
  }
}

@media (max-width: 640px) {
  .clinic-topbar {
    grid-template-columns: auto minmax(0, 1fr) auto;
    gap: 10px;
    padding: 14px 16px;
  }

  .clinic-topbar h1 {
    font-size: 16px;
    line-height: 20px;
  }

  .tenant-pill {
    display: none;
  }

  .clinic-content {
    padding: 16px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .clinic-sidebar {
    transition: none;
  }
}
</style>
