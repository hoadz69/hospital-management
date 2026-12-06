<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, RouterView, useRoute } from "vue-router";
import { Building2, ChevronRight, ExternalLink, HeartPulse, Menu, X } from "lucide-vue-next";
import { clinicAdminNavGroups, publicWebsitePreviewUrl } from "../components/clinicNavigation";
import { clinicRealtimeService } from "../services/clinicRealtimeService";

const route = useRoute();
const sidebarOpen = ref(false);

const clinicDisplayName = "Phòng khám Đa khoa An Tâm";
const topbarTitle = computed(() => route.meta.title ?? "Quản trị Phòng khám");
const topbarSubtitle = computed(() => route.meta.subtitle ?? "");
const isDashboardRoute = computed(() => route.path === "/dashboard");

const realtimeBadge = computed(() => {
  const state = clinicRealtimeService.connectionState.value;
  if (state === "connected") {
    return { label: "Đang trực tuyến", tone: "live" as const };
  }
  if (state === "connecting" || state === "reconnecting") {
    return { label: "Đang kết nối...", tone: "connecting" as const };
  }
  return { label: "Ngoại tuyến", tone: "offline" as const };
});

onMounted(() => {
  void clinicRealtimeService.start();
});

onUnmounted(() => {
  void clinicRealtimeService.stop();
});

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
    <aside class="clinic-sidebar" :class="{ 'clinic-sidebar--open': sidebarOpen }" aria-label="Thanh điều hướng quản trị phòng khám">
      <div class="brand-block">
        <span class="brand-mark" aria-hidden="true">
          <HeartPulse :size="18" :stroke-width="2.2" />
        </span>
        <div class="brand-copy">
          <strong>Quản trị Phòng khám</strong>
          <small>ClinicOS · Cổng vận hành</small>
        </div>
        <button class="sidebar-close-btn" type="button" aria-label="Đóng danh mục" @click="closeSidebar">
          <X :size="18" />
        </button>
      </div>

      <nav class="sidebar-nav" aria-label="Danh mục chức năng">
        <div v-for="group in clinicAdminNavGroups" :key="group.id" class="nav-group">
          <p v-if="group.title" class="nav-group-title">{{ group.title }}</p>
          <template v-for="item in group.items" :key="item.to">
            <RouterLink v-if="item.enabled" class="nav-item" :to="item.to" @click="closeSidebar">
              <component :is="item.icon" class="nav-icon" :size="16" :stroke-width="1.9" aria-hidden="true" />
              <strong>{{ item.label }}</strong>
            </RouterLink>
            <span v-else class="nav-item nav-item--disabled" :title="`${item.label} sẽ sớm khả dụng`">
              <component :is="item.icon" class="nav-icon" :size="16" :stroke-width="1.9" aria-hidden="true" />
              <strong>{{ item.label }}</strong>
            </span>
          </template>
        </div>
      </nav>

      <div class="sidebar-footer">
        <a
          class="preview-site-link"
          :href="publicWebsitePreviewUrl"
          target="_blank"
          rel="noopener noreferrer"
        >
          <ExternalLink :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Xem Website thực tế</span>
        </a>
      </div>
    </aside>

    <div v-if="sidebarOpen" class="sidebar-backdrop" aria-hidden="true" @click="closeSidebar"></div>

    <div class="clinic-main">
      <header class="clinic-topbar">
        <button class="menu-button" type="button" :aria-expanded="sidebarOpen" aria-label="Mở danh mục quản trị" @click="toggleSidebar">
          <Menu :size="18" :stroke-width="2" aria-hidden="true" />
          <span>Danh mục</span>
        </button>

        <div class="topbar-heading">
          <nav v-if="!isDashboardRoute" class="topbar-breadcrumb" aria-label="Đường dẫn trang">
            <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
            <ChevronRight :size="13" aria-hidden="true" />
            <span aria-current="page">{{ topbarTitle }}</span>
          </nav>
          <h1>{{ topbarTitle }}</h1>
          <p v-if="topbarSubtitle">{{ topbarSubtitle }}</p>
        </div>

        <div class="topbar-status-group">
          <span
            class="realtime-pill"
            :class="`realtime-pill--${realtimeBadge.tone}`"
            role="status"
            aria-live="polite"
            :aria-label="`Trạng thái kết nối: ${realtimeBadge.label}`"
            :title="`Trạng thái kết nối: ${realtimeBadge.label}`"
          >
            <span class="realtime-dot" aria-hidden="true"></span>
            <span class="realtime-label">{{ realtimeBadge.label }}</span>
          </span>

          <div class="tenant-pill" :title="clinicDisplayName">
            <Building2 :size="14" :stroke-width="2" aria-hidden="true" />
            <strong>{{ clinicDisplayName }}</strong>
          </div>

          <span class="user-avatar" title="Quản trị viên phòng khám" aria-label="Quản trị viên phòng khám">QT</span>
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
  grid-template-columns: 260px minmax(0, 1fr);
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
}

.clinic-sidebar {
  position: sticky;
  top: 0;
  height: 100vh;
  min-width: 0;
  display: flex;
  flex-direction: column;
  padding: 20px 14px 16px;
  background: var(--color-admin-sidebar, #0F172A);
  color: #F8FAFC;
  border-right: 1px solid rgba(148, 163, 184, 0.14);
  overflow: hidden;
}

.brand-block {
  flex: 0 0 auto;
  display: flex;
  align-items: center;
  gap: 10px;
  padding: 4px 8px 16px;
  margin-bottom: 6px;
  border-bottom: 1px solid rgba(148, 163, 184, 0.16);
}

.brand-mark {
  width: 34px;
  height: 34px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 10px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.35);
}

.brand-copy {
  min-width: 0;
  display: grid;
  gap: 2px;
}

.brand-copy strong {
  color: #FFFFFF;
  font-size: 13px;
  font-weight: 700;
  line-height: 17px;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.brand-copy small {
  color: #94A3B8;
  font-size: 11px;
  line-height: 14px;
}

.sidebar-close-btn {
  display: none;
  margin-left: auto;
  width: 32px;
  height: 32px;
  border: 0;
  border-radius: 8px;
  background: rgba(255, 255, 255, 0.08);
  color: #E2E8F0;
  place-items: center;
  cursor: pointer;
}

.sidebar-nav {
  flex: 1 1 auto;
  min-height: 0;
  overflow-y: auto;
  display: flex;
  flex-direction: column;
  gap: 14px;
  padding: 8px 4px 8px 0;
}

.nav-group {
  display: grid;
  gap: 3px;
}

.nav-group-title {
  margin: 0 0 4px;
  padding: 0 10px;
  color: #94A3B8;
  font-size: 10.5px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.nav-item {
  min-height: 36px;
  display: flex;
  align-items: center;
  gap: 10px;
  border-radius: 9px;
  padding: 0 11px;
  color: #CBD5E1;
  font-size: 13px;
  line-height: 18px;
  transition: background-color 140ms ease, color 140ms ease;
}

.nav-item:hover:not(.router-link-active):not(.nav-item--disabled) {
  background: rgba(255, 255, 255, 0.07);
  color: #FFFFFF;
}

.nav-icon {
  flex: 0 0 auto;
  opacity: 0.85;
}

.nav-item strong {
  min-width: 0;
  font-weight: 500;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.nav-item.router-link-active,
.nav-item.router-link-exact-active {
  background: #0D9488;
  color: #FFFFFF;
  box-shadow: 0 2px 8px rgba(13, 148, 136, 0.32);
}

.nav-item.router-link-active .nav-icon,
.nav-item.router-link-exact-active .nav-icon {
  opacity: 1;
}

.nav-item.router-link-active strong,
.nav-item.router-link-exact-active strong {
  font-weight: 700;
}

.nav-item--disabled {
  cursor: not-allowed;
  opacity: 0.5;
}

.sidebar-footer {
  flex: 0 0 auto;
  padding-top: 12px;
  margin-top: 8px;
  border-top: 1px solid rgba(148, 163, 184, 0.16);
}

.preview-site-link {
  min-height: 38px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border: 1px solid rgba(45, 212, 191, 0.35);
  border-radius: 10px;
  padding: 0 12px;
  background: rgba(13, 148, 136, 0.14);
  color: #5EEAD4;
  font-size: 12.5px;
  font-weight: 600;
  transition: background-color 140ms ease, color 140ms ease;
}

.preview-site-link:hover {
  background: rgba(13, 148, 136, 0.28);
  color: #FFFFFF;
}

.clinic-main {
  min-width: 0;
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
}

.clinic-topbar {
  position: sticky;
  top: 0;
  z-index: 20;
  min-width: 0;
  min-height: 68px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  padding: 12px 24px;
  background: var(--color-surface-elevated, #FFFFFF);
}

.topbar-heading {
  min-width: 0;
  flex: 1 1 auto;
  display: grid;
  gap: 2px;
}

.topbar-breadcrumb {
  display: flex;
  align-items: center;
  gap: 5px;
  color: #64748B;
  font-size: 11.5px;
  font-weight: 500;
  line-height: 15px;
}

.topbar-breadcrumb a {
  color: #0D9488;
  font-weight: 600;
}

.topbar-breadcrumb a:hover {
  text-decoration: underline;
}

.topbar-breadcrumb span[aria-current="page"] {
  color: #475569;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.topbar-heading h1 {
  margin: 0;
  color: var(--color-text-primary, #0F172A);
  font-size: 18px;
  font-weight: 700;
  line-height: 24px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.topbar-heading p {
  margin: 0;
  color: var(--color-text-secondary, #475569);
  font-size: 12px;
  line-height: 16px;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.menu-button {
  display: none;
  min-height: 36px;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 9px;
  padding: 0 12px;
  background: #FFFFFF;
  color: var(--color-text-primary, #0F172A);
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  flex: 0 0 auto;
}

.topbar-status-group {
  display: flex;
  align-items: center;
  gap: 10px;
  flex: 0 0 auto;
  min-width: 0;
}

.realtime-pill {
  min-height: 30px;
  display: inline-flex;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 999px;
  padding: 0 12px;
  background: #F8FAFC;
  color: var(--color-text-secondary, #475569);
  font-size: 12px;
  font-weight: 600;
  line-height: 1;
  white-space: nowrap;
}

.realtime-dot {
  width: 7px;
  height: 7px;
  flex: 0 0 auto;
  border-radius: 999px;
  background: #94A3B8;
}

.realtime-pill--live {
  border-color: #A7F3D0;
  background: #ECFDF5;
  color: #047857;
}

.realtime-pill--live .realtime-dot {
  background: #10B981;
}

.realtime-pill--connecting {
  border-color: #FDE68A;
  background: #FFFBEB;
  color: #B45309;
}

.realtime-pill--connecting .realtime-dot {
  background: #F59E0B;
}

.realtime-pill--offline {
  border-color: #E2E8F0;
  background: #F1F5F9;
  color: #64748B;
}

.tenant-pill {
  min-height: 32px;
  max-width: 300px;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  border: 1px solid var(--color-border-subtle, #E2E8F0);
  border-radius: 999px;
  padding: 0 12px;
  background: #F8FAFC;
  color: var(--color-text-primary, #0F172A);
  font-size: 12.5px;
}

.tenant-pill svg {
  flex: 0 0 auto;
  color: #0D9488;
}

.tenant-pill strong {
  min-width: 0;
  font-weight: 600;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.user-avatar {
  width: 34px;
  height: 34px;
  flex: 0 0 auto;
  display: grid;
  place-items: center;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488, #0F766E);
  color: #FFFFFF;
  font-size: 12px;
  font-weight: 700;
}

.clinic-content {
  min-width: 0;
  padding: 20px 24px 28px;
}

.sidebar-backdrop {
  position: fixed;
  inset: 0;
  z-index: 40;
  background: rgba(15, 23, 42, 0.56);
  backdrop-filter: blur(2px);
}

@media (max-width: 1279px) {
  .tenant-pill {
    max-width: 220px;
  }
}

@media (max-width: 1180px) {
  .tenant-pill {
    max-width: 180px;
  }
}

@media (max-width: 1023px) {
  .clinic-layout {
    grid-template-columns: minmax(0, 1fr);
  }

  .clinic-sidebar {
    position: fixed;
    inset: 0 auto 0 0;
    z-index: 50;
    width: min(280px, 85vw);
    transform: translateX(-100%);
    transition: transform 180ms cubic-bezier(0.2, 0, 0, 1);
  }

  .clinic-sidebar--open {
    transform: translateX(0);
  }

  .sidebar-close-btn {
    display: grid;
  }

  .menu-button {
    display: inline-flex;
  }

  .clinic-topbar {
    padding: 12px 16px;
  }

  .topbar-heading p {
    display: none;
  }
}

@media (max-width: 720px) {
  .clinic-topbar {
    gap: 10px;
    padding: 10px 14px;
  }

  .menu-button {
    width: 44px;
    height: 44px;
    min-height: 44px;
    padding: 0;
    justify-content: center;
  }

  .menu-button span {
    display: none;
  }

  .tenant-pill {
    display: none;
  }

  .clinic-content {
    padding: 16px;
  }

  .topbar-heading h1 {
    font-size: 16px;
    line-height: 22px;
  }
}

@media (max-width: 520px) {
  .topbar-status-group {
    gap: 8px;
  }

  .realtime-pill {
    width: 32px;
    height: 32px;
    min-height: 32px;
    padding: 0;
    justify-content: center;
  }

  .realtime-label {
    display: none;
  }
}

@media (prefers-reduced-motion: reduce) {
  .clinic-sidebar {
    transition: none;
  }
}
</style>
