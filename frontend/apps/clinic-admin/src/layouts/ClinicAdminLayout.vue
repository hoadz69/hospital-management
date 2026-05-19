<script setup lang="ts">
import { computed, ref, watch } from "vue";
import { RouterLink, RouterView, useRoute } from "vue-router";
import { mockTenant } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";

const route = useRoute();
const sidebarOpen = ref(false);

const topbarTitle = computed(() => route.meta.title ?? "Clinic Admin");
const topbarSubtitle = computed(() => route.meta.subtitle ?? "Quản trị vận hành trong tenant hiện tại.");

const navItems = [
  { label: "T\u1ed5ng quan", to: "/dashboard", enabled: true },
  { label: "D\u1ecbch v\u1ee5", to: "/services", enabled: true },
  { label: "Nh\u00e2n s\u1ef1", to: "/staff", enabled: true },
  { label: "L\u1ecbch h\u1eb9n", to: "/appointments", enabled: true },
  { label: "B\u1ec7nh nh\u00e2n", to: "/patients", enabled: true },
  { label: "Website", to: "/website", enabled: true },
  { label: "Thanh toan", to: "/billing", enabled: true },
  { label: "B\u00e1o c\u00e1o", to: "/reports", enabled: true }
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
        <span class="brand-mark" aria-hidden="true">C</span>
        <div>
          <p>Clinic Admin</p>
          <strong>{{ mockTenant.clinicName }}</strong>
        </div>
      </div>

      <div class="tenant-card" aria-label="Tenant context">
        <span>{{ mockTenant.defaultDomainName }}</span>
        <StatusPill label="Tenant active" tone="success" />
      </div>

      <nav class="sidebar-nav" aria-label="Clinic admin navigation">
        <template v-for="item in navItems" :key="item.label">
          <RouterLink v-if="item.enabled" class="nav-item" :to="item.to" @click="closeSidebar">
            {{ item.label }}
          </RouterLink>
          <span v-else class="nav-item nav-item--disabled">
            {{ item.label }}
            <small>Sắp mở</small>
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
        <div class="topbar-copy">
          <p>Tenant scoped</p>
          <h1>{{ topbarTitle }}</h1>
          <span>{{ topbarSubtitle }}</span>
        </div>
        <div class="topbar-status">
          <StatusPill label="Online" tone="success" />
          <span>Hôm nay 24 lịch hẹn</span>
        </div>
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
  grid-template-columns: 256px minmax(0, 1fr);
  background: #f7fafc;
  color: #102a43;
}

.clinic-sidebar {
  min-width: 0;
  display: grid;
  align-content: start;
  gap: 18px;
  padding: 24px 18px;
  background: #102a43;
  color: #f8fafc;
}

.brand-block {
  display: grid;
  grid-template-columns: 44px minmax(0, 1fr);
  align-items: center;
  gap: 12px;
}

.brand-mark {
  width: 44px;
  height: 44px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: #0e7c86;
  color: #ffffff;
  font-weight: 900;
}

.brand-block p,
.brand-block strong,
.tenant-card span,
.topbar-copy p,
.topbar-copy h1,
.topbar-copy span,
.topbar-status span {
  margin: 0;
}

.brand-block p {
  color: #9fb3c8;
  font-size: 12px;
  font-weight: 800;
  text-transform: uppercase;
}

.brand-block strong {
  display: block;
  margin-top: 4px;
  color: #ffffff;
  font-size: 14px;
  line-height: 18px;
}

.tenant-card {
  display: grid;
  gap: 10px;
  border: 1px solid rgba(255, 255, 255, 0.14);
  border-radius: 8px;
  padding: 14px;
  background: rgba(255, 255, 255, 0.06);
}

.tenant-card span {
  color: #dbeafe;
  font-size: 12px;
  font-weight: 700;
  overflow-wrap: anywhere;
}

.sidebar-nav {
  display: grid;
  gap: 8px;
}

.nav-item {
  min-height: 42px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  border-radius: 8px;
  padding: 0 12px;
  color: #e0f2fe;
  font-size: 13px;
  font-weight: 800;
}

.nav-item.router-link-active {
  background: #0e7c86;
  color: #ffffff;
}

.nav-item--disabled {
  color: #9fb3c8;
  cursor: not-allowed;
}

.nav-item small {
  color: #d9e2ec;
  font-size: 11px;
  font-weight: 800;
}

.clinic-main {
  min-width: 0;
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
}

.clinic-topbar {
  min-width: 0;
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
  border-bottom: 1px solid #d9e2ec;
  padding: 18px 24px;
  background: #ffffff;
}

.menu-button {
  display: none;
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  background: #ffffff;
  color: #102a43;
  font-size: 13px;
  font-weight: 900;
}

.topbar-copy {
  min-width: 0;
  display: grid;
  gap: 3px;
}

.topbar-copy p {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.topbar-copy h1 {
  color: #102a43;
  font-size: 24px;
  line-height: 30px;
}

.topbar-copy span,
.topbar-status span {
  color: #486581;
  font-size: 13px;
  font-weight: 700;
}

.topbar-status {
  display: flex;
  align-items: center;
  justify-content: flex-end;
  gap: 10px;
  white-space: nowrap;
}

.clinic-content {
  min-width: 0;
  padding: 24px;
}

.sidebar-backdrop {
  position: fixed;
  inset: 0;
  z-index: 40;
  background: rgba(16, 42, 67, 0.52);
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
    transition: transform 180ms ease;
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
    grid-template-columns: auto minmax(0, 1fr);
  }

  .topbar-status {
    grid-column: 1 / -1;
    justify-content: flex-start;
  }
}

@media (max-width: 640px) {
  .clinic-topbar,
  .clinic-content {
    padding: 16px;
  }

  .topbar-copy h1 {
    font-size: 20px;
    line-height: 26px;
  }
}

@media (prefers-reduced-motion: reduce) {
  .clinic-sidebar {
    transition: none;
  }
}
</style>
