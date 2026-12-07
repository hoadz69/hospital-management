<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from "vue";
import { RouterLink, RouterView, useRoute } from "vue-router";
import {
  ArrowLeft,
  Building2,
  ChevronDown,
  ChevronRight,
  ExternalLink,
  HeartPulse,
  Menu,
  X
} from "lucide-vue-next";
import { clinicAdminNavGroups, publicWebsitePreviewUrl } from "../components/clinicNavigation";
import { clinicOperationsClient } from "../services/clinicOperationsClient";
import { clinicRealtimeService } from "../services/clinicRealtimeService";
import { websiteSettingsClient } from "../services/websiteSettingsClient";

const route = useRoute();
const sidebarOpen = ref(false);
const websiteGroupExpanded = ref(true);
const isBrowserOnline = ref(typeof navigator !== "undefined" ? navigator.onLine : true);

const DEFAULT_CLINIC_DISPLAY_NAME = "Phòng Khám Chuyên Khoa Mắt Ánh Sáng";
const DEFAULT_CLINIC_DOMAIN = "thucphamthuytrang.site";
const clinicDisplayName = ref(DEFAULT_CLINIC_DISPLAY_NAME);
const clinicDomainLabel = ref(DEFAULT_CLINIC_DOMAIN);
const topbarTitle = computed(() => route.meta.title ?? "Quản trị Phòng khám");
const topbarSubtitle = computed(() => route.meta.subtitle ?? "");
const isDashboardRoute = computed(() => route.path === "/dashboard");

const realtimeBadge = computed(() => {
  if (!isBrowserOnline.value) {
    return {
      label: "Mất kết nối mạng",
      tone: "danger" as const,
      tooltip: "Trình duyệt đang ngoại tuyến. Vui lòng kiểm tra kết nối internet để đồng bộ dữ liệu."
    };
  }

  const state = clinicRealtimeService.connectionState.value;
  if (state === "connected") {
    return {
      label: "Đồng bộ trực tiếp",
      tone: "live" as const,
      tooltip: "Đang kết nối đồng bộ thời gian thực với hệ thống phòng khám."
    };
  }

  if (state === "connecting" || state === "reconnecting") {
    return {
      label: "Đang kết nối...",
      tone: "connecting" as const,
      tooltip: "Đang thiết lập kênh đồng bộ thời gian thực..."
    };
  }

  return {
    label: "Đồng bộ tiêu chuẩn",
    tone: "standard" as const,
    tooltip: "Hệ thống đang hoạt động bình thường ở chế độ đồng bộ tiêu chuẩn."
  };
});

function handleOnline() {
  isBrowserOnline.value = true;
}

function handleOffline() {
  isBrowserOnline.value = false;
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && sidebarOpen.value) {
    closeSidebar();
  }
}

function isPlaceholderBrandName(value: string | null | undefined): boolean {
  const normalized = (value ?? "").trim().toLowerCase();
  return !normalized || normalized === "demo clinic" || normalized.includes("smoke clinic");
}

async function loadClinicIdentity() {
  try {
    const settingsRes = await clinicOperationsClient.getSystemSettings();
    const loadedName = settingsRes.items.clinicInfo.clinicName;
    if (!isPlaceholderBrandName(loadedName)) {
      clinicDisplayName.value = loadedName.trim();
    }
  } catch {
    // Giữ tên mặc định Phòng Khám Chuyên Khoa Mắt Ánh Sáng
  }

  try {
    const websiteRes = await websiteSettingsClient.loadWebsiteSettings();
    if (clinicDisplayName.value === DEFAULT_CLINIC_DISPLAY_NAME && !isPlaceholderBrandName(websiteRes.settings.seoMeta.title)) {
      clinicDisplayName.value = websiteRes.settings.seoMeta.title.trim();
    }
    const domain = websiteRes.settings.customDomain?.trim();
    if (domain) {
      clinicDomainLabel.value = domain;
    }
  } catch {
    // Giữ tên miền mặc định thucphamthuytrang.site
  }
}

onMounted(() => {
  void clinicRealtimeService.start();
  void loadClinicIdentity();
  window.addEventListener("online", handleOnline);
  window.addEventListener("offline", handleOffline);
  window.addEventListener("keydown", handleKeydown);
});

onUnmounted(() => {
  void clinicRealtimeService.stop();
  window.removeEventListener("online", handleOnline);
  window.removeEventListener("offline", handleOffline);
  window.removeEventListener("keydown", handleKeydown);
});

function toggleSidebar() {
  sidebarOpen.value = !sidebarOpen.value;
}

function closeSidebar() {
  sidebarOpen.value = false;
}

function toggleWebsiteGroup() {
  websiteGroupExpanded.value = !websiteGroupExpanded.value;
}

function isGroupExpanded(groupId: string): boolean {
  if (groupId !== "website") {
    return true;
  }
  return websiteGroupExpanded.value;
}

function isNavItemActive(itemTo: string): boolean {
  return route.path === itemTo || route.path.startsWith(`${itemTo}/`);
}

watch(
  () => route.fullPath,
  () => {
    closeSidebar();
    if (route.path.startsWith("/website")) {
      websiteGroupExpanded.value = true;
    }
  }
);
</script>

<template>
  <div class="clinic-layout" :class="{ 'clinic-layout--nav-open': sidebarOpen }">
    <aside
      id="clinic-admin-sidebar"
      class="clinic-sidebar"
      :class="{ 'clinic-sidebar--open': sidebarOpen }"
      aria-label="Thanh điều hướng quản trị phòng khám"
    >
      <div class="brand-block">
        <span class="brand-mark" aria-hidden="true">
          <HeartPulse :size="18" :stroke-width="2.2" />
        </span>
        <div class="brand-copy">
          <strong>Quản trị Phòng khám</strong>
          <small>{{ clinicDomainLabel }}</small>
        </div>
        <button class="sidebar-close-btn" type="button" aria-label="Đóng danh mục" @click="closeSidebar">
          <X :size="18" />
        </button>
      </div>

      <nav class="sidebar-nav" aria-label="Danh mục chức năng">
        <div
          v-for="group in clinicAdminNavGroups"
          :key="group.id"
          class="nav-group"
          :class="{ 'nav-group--collapsible': group.id === 'website' }"
        >
          <button
            v-if="group.id === 'website' && group.title"
            type="button"
            class="nav-group-toggle"
            :aria-expanded="websiteGroupExpanded"
            aria-controls="sidebar-group-website"
            @click="toggleWebsiteGroup"
          >
            <span>{{ group.title }}</span>
            <ChevronDown
              :size="14"
              class="nav-group-chevron"
              :class="{ 'is-collapsed': !websiteGroupExpanded }"
              aria-hidden="true"
            />
          </button>
          <p v-else-if="group.title" class="nav-group-title">{{ group.title }}</p>

          <div
            v-show="isGroupExpanded(group.id)"
            :id="group.id === 'website' ? 'sidebar-group-website' : undefined"
            class="nav-group-items"
          >
            <template v-for="item in group.items" :key="item.to">
              <RouterLink
                v-if="item.enabled"
                class="nav-item"
                :class="{ 'nav-item--active': isNavItemActive(item.to) }"
                :to="item.to"
                @click="closeSidebar"
              >
                <component :is="item.icon" class="nav-icon" :size="16" :stroke-width="1.85" aria-hidden="true" />
                <strong>{{ item.label }}</strong>
              </RouterLink>
              <span v-else class="nav-item nav-item--disabled" :title="`${item.label} sẽ sớm khả dụng`">
                <component :is="item.icon" class="nav-icon" :size="16" :stroke-width="1.85" aria-hidden="true" />
                <strong>{{ item.label }}</strong>
              </span>
            </template>
          </div>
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
        <button
          class="menu-button"
          type="button"
          aria-controls="clinic-admin-sidebar"
          :aria-expanded="sidebarOpen"
          aria-label="Mở danh mục quản trị"
          @click="toggleSidebar"
        >
          <Menu :size="18" :stroke-width="2" aria-hidden="true" />
          <span>Danh mục</span>
        </button>

        <div class="topbar-heading">
          <nav v-if="!isDashboardRoute" class="topbar-breadcrumb topbar-breadcrumb--desktop" aria-label="Đường dẫn trang">
            <RouterLink to="/dashboard">Quản trị Phòng khám</RouterLink>
            <ChevronRight :size="13" aria-hidden="true" />
            <span aria-current="page">{{ topbarTitle }}</span>
          </nav>
          <RouterLink v-if="!isDashboardRoute" to="/dashboard" class="topbar-back-mobile">
            <ArrowLeft :size="13" :stroke-width="2.2" aria-hidden="true" />
            <span>Tổng quan</span>
          </RouterLink>
          <h1>{{ topbarTitle }}</h1>
          <p v-if="topbarSubtitle">{{ topbarSubtitle }}</p>
        </div>

        <div class="topbar-status-group">
          <span
            class="realtime-pill"
            :class="`realtime-pill--${realtimeBadge.tone}`"
            role="status"
            aria-live="polite"
            :aria-label="`Trạng thái hệ thống: ${realtimeBadge.label}`"
            :title="realtimeBadge.tooltip"
          >
            <span class="realtime-dot" aria-hidden="true"></span>
            <span class="realtime-label">{{ realtimeBadge.label }}</span>
          </span>

          <div class="tenant-pill" :title="clinicDisplayName">
            <Building2 :size="14" :stroke-width="2" aria-hidden="true" />
            <strong>{{ clinicDisplayName }}</strong>
          </div>

          <span
            class="user-avatar"
            :title="`Quản trị viên phòng khám · ${realtimeBadge.label}`"
            :aria-label="`Quản trị viên phòng khám · Trạng thái: ${realtimeBadge.label}`"
          >
            QT
            <span
              class="avatar-status-dot"
              :class="`avatar-status-dot--${realtimeBadge.tone}`"
              aria-hidden="true"
            ></span>
          </span>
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
  padding: 16px 12px 14px;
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
  padding: 2px 8px 14px;
  margin-bottom: 6px;
  border-bottom: 1px solid rgba(148, 163, 184, 0.14);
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
  width: 36px;
  height: 36px;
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
  gap: 12px;
  padding: 4px 4px 8px 0;
  scrollbar-width: thin;
  scrollbar-color: rgba(148, 163, 184, 0.28) transparent;
}

.sidebar-nav::-webkit-scrollbar {
  width: 5px;
}

.sidebar-nav::-webkit-scrollbar-track {
  background: transparent;
}

.sidebar-nav::-webkit-scrollbar-thumb {
  border-radius: 999px;
  background: rgba(148, 163, 184, 0.26);
}

.sidebar-nav::-webkit-scrollbar-thumb:hover {
  background: rgba(148, 163, 184, 0.42);
}

.nav-group {
  display: grid;
  gap: 3px;
}

.nav-group-items {
  display: grid;
  gap: 2px;
}

.nav-group-title {
  margin: 0 0 2px;
  padding: 0 10px;
  color: #94A3B8;
  font-size: 10.5px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.nav-group-toggle {
  width: 100%;
  min-height: 26px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  border: 0;
  border-radius: 7px;
  padding: 2px 10px;
  background: transparent;
  color: #94A3B8;
  font: inherit;
  font-size: 10.5px;
  font-weight: 700;
  letter-spacing: 0.06em;
  text-transform: uppercase;
  cursor: pointer;
  transition: color 140ms ease, background-color 140ms ease;
}

.nav-group-toggle:hover {
  background: rgba(255, 255, 255, 0.05);
  color: #E2E8F0;
}

.nav-group-chevron {
  flex: 0 0 auto;
  transition: transform 160ms ease;
}

.nav-group-chevron.is-collapsed {
  transform: rotate(-90deg);
}

.nav-item {
  position: relative;
  min-height: 34px;
  display: flex;
  align-items: center;
  gap: 10px;
  border-left: 3px solid transparent;
  border-radius: 8px;
  padding: 0 10px 0 9px;
  color: #CBD5E1;
  font-size: 13px;
  line-height: 18px;
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
}

.nav-item:hover:not(.router-link-active):not(.nav-item--active):not(.nav-item--disabled) {
  background: rgba(255, 255, 255, 0.06);
  color: #FFFFFF;
}

.nav-icon {
  flex: 0 0 auto;
  color: #94A3B8;
  transition: color 140ms ease;
}

.nav-item:hover .nav-icon {
  color: #E2E8F0;
}

.nav-item strong {
  min-width: 0;
  font-weight: 500;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.nav-item.router-link-active,
.nav-item.router-link-exact-active,
.nav-item.nav-item--active {
  background: rgba(13, 148, 136, 0.22);
  border-left-color: #14B8A6;
  color: #FFFFFF;
}

.nav-item.router-link-active .nav-icon,
.nav-item.router-link-exact-active .nav-icon,
.nav-item.nav-item--active .nav-icon {
  color: #2DD4BF;
}

.nav-item.router-link-active strong,
.nav-item.router-link-exact-active strong,
.nav-item.nav-item--active strong {
  font-weight: 600;
}

.nav-item--disabled {
  cursor: not-allowed;
  opacity: 0.5;
}

.sidebar-footer {
  flex: 0 0 auto;
  padding-top: 10px;
  margin-top: 6px;
  border-top: 1px solid rgba(148, 163, 184, 0.14);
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
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
}

.preview-site-link:hover {
  background: rgba(13, 148, 136, 0.28);
  border-color: rgba(45, 212, 191, 0.55);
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
  min-height: 66px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
  padding: 10px 24px;
  background: rgba(255, 255, 255, 0.96);
  backdrop-filter: blur(8px);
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

.topbar-back-mobile {
  display: none;
  align-items: center;
  gap: 4px;
  width: fit-content;
  color: #0D9488;
  font-size: 12px;
  font-weight: 600;
  line-height: 16px;
}

.topbar-back-mobile:hover {
  color: #0F766E;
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
  min-height: 38px;
  align-items: center;
  gap: 6px;
  border: 1px solid var(--color-input-border, #CBD5E1);
  border-radius: 10px;
  padding: 0 12px;
  background: #FFFFFF;
  color: var(--color-text-primary, #0F172A);
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  flex: 0 0 auto;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.menu-button:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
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
  gap: 7px;
  border: 1px solid #CCFBF1;
  border-radius: 999px;
  padding: 0 12px;
  background: #F0FDFA;
  color: #0F766E;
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
  background: #14B8A6;
}

.realtime-pill--live {
  border-color: #A7F3D0;
  background: #ECFDF5;
  color: #047857;
}

.realtime-pill--live .realtime-dot {
  background: #10B981;
  box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.2);
}

.realtime-pill--connecting {
  border-color: #FDE68A;
  background: #FFFBEB;
  color: #B45309;
}

.realtime-pill--connecting .realtime-dot {
  background: #F59E0B;
}

.realtime-pill--standard {
  border-color: #CCFBF1;
  background: #F0FDFA;
  color: #0F766E;
}

.realtime-pill--standard .realtime-dot {
  background: #14B8A6;
}

.realtime-pill--danger {
  border-color: #FECACA;
  background: #FEF2F2;
  color: #B91C1C;
}

.realtime-pill--danger .realtime-dot {
  background: #DC2626;
}

.tenant-pill {
  min-height: 32px;
  max-width: 280px;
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
  position: relative;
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
  box-shadow: 0 2px 6px rgba(13, 148, 136, 0.25);
}

.avatar-status-dot {
  display: none;
  position: absolute;
  right: -1px;
  bottom: -1px;
  width: 9px;
  height: 9px;
  border-radius: 999px;
  border: 2px solid #FFFFFF;
  background: #14B8A6;
}

.avatar-status-dot--live {
  background: #10B981;
}

.avatar-status-dot--connecting {
  background: #F59E0B;
}

.avatar-status-dot--standard {
  background: #14B8A6;
}

.avatar-status-dot--danger {
  background: #DC2626;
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

.nav-item:focus-visible,
.nav-group-toggle:focus-visible,
.preview-site-link:focus-visible,
.menu-button:focus-visible,
.sidebar-close-btn:focus-visible,
.topbar-back-mobile:focus-visible {
  outline: none;
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.26));
}

@media (max-width: 1279px) {
  .tenant-pill {
    max-width: 210px;
  }
}

@media (max-width: 1180px) {
  .tenant-pill {
    max-width: 170px;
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

  .topbar-breadcrumb--desktop {
    display: none;
  }

  .topbar-back-mobile {
    display: inline-flex;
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
    display: none;
  }

  .avatar-status-dot {
    display: block;
  }
}

@media (prefers-reduced-motion: reduce) {
  .clinic-sidebar,
  .nav-group-chevron {
    transition: none;
  }
}

@media print {
  .clinic-sidebar,
  .clinic-topbar,
  .sidebar-backdrop {
    display: none !important;
  }

  .clinic-layout {
    display: block !important;
    background: #FFFFFF !important;
  }

  .clinic-content {
    padding: 0 !important;
  }
}
</style>
