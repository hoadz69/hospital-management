<script setup lang="ts">
import {
  Activity,
  Building2,
  Compass,
  CreditCard,
  Globe,
  HeartPulse,
  Layers,
  LayoutDashboard,
  Palette,
  Plus,
  Settings,
  ShieldCheck
} from "lucide-vue-next";
import { type Component, computed, onMounted, ref } from "vue";
import { useRoute } from "vue-router";
import { tenantClient } from "../services/tenantClient";

type NavItem = {
  label: string;
  to: string;
  enabled: boolean;
  icon: Component;
  count?: string;
};

const route = useRoute();
const clinicCount = ref<number | null>(null);

// Danh mục điều hướng chính phân hệ Quản trị Nền tảng dùng 100% icon SVG Lucide.
const navItems = computed<NavItem[]>(() => [
  { label: "Toàn cảnh dự án", to: "/overview", enabled: true, icon: Compass },
  { label: "Tổng quan", to: "/dashboard", enabled: true, icon: LayoutDashboard },
  {
    label: "Phòng khám",
    to: "/clinics",
    enabled: true,
    icon: Building2,
    count: clinicCount.value !== null ? String(clinicCount.value) : undefined
  },
  { label: "Gói & tính năng", to: "/plans", enabled: true, icon: Layers },
  { label: "Tên miền & SSL", to: "/domains", enabled: true, icon: Globe },
  { label: "Kho giao diện", to: "/templates", enabled: true, icon: Palette },
  { label: "Thanh toán", to: "/billing", enabled: true, icon: CreditCard },
  { label: "Giám sát hệ thống", to: "/monitoring", enabled: true, icon: Activity },
  { label: "Nhật ký bảo mật", to: "/audit-logs", enabled: true, icon: ShieldCheck },
  { label: "Cài đặt nền tảng", to: "/settings", enabled: true, icon: Settings }
]);

const emit = defineEmits<{
  (event: "navigate"): void;
}>();

function isItemActive(to: string): boolean {
  const path = route.path;
  if (to === "/overview") {
    return path === "/overview";
  }
  if (to === "/dashboard") {
    return path === "/dashboard";
  }
  if (to === "/clinics") {
    return path === "/clinics" || path.startsWith("/clinics/") || path === "/owner/tenants/onboard";
  }
  return path === to || path.startsWith(`${to}/`);
}

function handleNavigate() {
  emit("navigate");
}

onMounted(async () => {
  try {
    const tenants = await tenantClient.listTenants();
    clinicCount.value = tenants.length;
  } catch {
    clinicCount.value = null;
  }
});
</script>

<template>
  <aside class="sidebar">
    <RouterLink class="brand" to="/dashboard" aria-label="ClinicOS Quản trị Nền tảng" @click="handleNavigate">
      <span class="brand-mark" aria-hidden="true">
        <HeartPulse :size="18" :stroke-width="2.2" />
      </span>
      <div class="brand-copy">
        <strong>ClinicOS</strong>
        <span>Nền tảng Y tế</span>
      </div>
    </RouterLink>

    <span class="role-badge">Quản trị viên Nền tảng</span>

    <nav class="nav-list" aria-label="Điều hướng Quản trị Nền tảng">
      <template v-for="item in navItems" :key="item.to">
        <RouterLink
          v-if="item.enabled"
          class="nav-item"
          :class="{ 'nav-item--active': isItemActive(item.to) }"
          :aria-current="isItemActive(item.to) ? 'page' : undefined"
          :to="item.to"
          @click="handleNavigate"
        >
          <span class="nav-icon" aria-hidden="true">
            <component :is="item.icon" :size="18" :stroke-width="1.8" />
          </span>
          <span class="nav-label">{{ item.label }}</span>
          <span v-if="item.count" class="count-badge" aria-hidden="true">{{ item.count }}</span>
        </RouterLink>

        <button
          v-else
          type="button"
          class="nav-item disabled"
          disabled
          tabindex="-1"
          aria-disabled="true"
          title="Sắp ra mắt"
        >
          <span class="nav-icon" aria-hidden="true">
            <component :is="item.icon" :size="18" :stroke-width="1.8" />
          </span>
          <span class="nav-label">{{ item.label }}</span>
          <span class="soon-badge">Sắp ra mắt</span>
        </button>
      </template>
    </nav>

    <div class="sidebar-footer">
      <RouterLink to="/owner/tenants/onboard" class="sidebar-create" @click="handleNavigate">
        <Plus :size="16" :stroke-width="2.1" aria-hidden="true" />
        <span>Tạo phòng khám mới</span>
      </RouterLink>
    </div>
  </aside>
</template>

<style scoped>
.sidebar {
  position: sticky;
  top: 0;
  min-height: 100vh;
  display: flex;
  flex-direction: column;
  gap: var(--space-4);
  padding: var(--space-5) var(--space-4);
  background: var(--color-admin-sidebar, #0f172a);
  color: color-mix(in srgb, var(--color-surface-elevated) 78%, transparent);
}

.brand {
  display: flex;
  align-items: center;
  gap: var(--space-3);
  min-height: 52px;
  color: var(--color-surface-elevated);
  text-decoration: none;
}

.brand-mark {
  width: 36px;
  height: 36px;
  display: inline-grid;
  place-items: center;
  border-radius: 10px;
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.35);
}

.brand-copy {
  display: grid;
  line-height: 1.2;
}

.brand strong {
  font-size: 17px;
  font-weight: 800;
  color: #ffffff;
}

.brand-copy span {
  font-size: 11px;
  font-weight: 600;
  color: #5eead4;
}

.role-badge {
  align-self: flex-start;
  border-radius: var(--radius-pill, 999px);
  padding: 5px 12px;
  background: rgba(13, 148, 136, 0.16);
  border: 1px solid rgba(45, 212, 191, 0.28);
  color: #99f6e4;
  font-size: 11px;
  font-weight: 700;
}

.nav-list {
  display: grid;
  gap: 4px;
  margin-top: var(--space-1);
}

.nav-item {
  min-height: 42px;
  display: flex;
  align-items: center;
  gap: var(--space-3);
  width: 100%;
  border: 1px solid transparent;
  border-radius: 10px;
  padding: 0 var(--space-3);
  background: transparent;
  color: rgba(241, 245, 249, 0.78);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  text-align: left;
  text-decoration: none;
  cursor: pointer;
  transition: background 150ms ease, color 150ms ease, border-color 150ms ease;
}

.nav-item:hover:not(.disabled):not(:disabled) {
  background: rgba(255, 255, 255, 0.07);
  color: #ffffff;
}

.nav-item:focus-visible,
.sidebar-create:focus-visible,
.brand:focus-visible {
  outline: 2px solid #2dd4bf;
  outline-offset: 2px;
}

.nav-item--active {
  border-color: rgba(45, 212, 191, 0.48);
  background: linear-gradient(135deg, rgba(13, 148, 136, 0.34), rgba(15, 118, 110, 0.24));
  color: #ffffff;
  font-weight: 700;
}

.nav-item--active .nav-icon {
  color: #5eead4;
}

.nav-item.disabled,
.nav-item:disabled {
  color: rgba(241, 245, 249, 0.42);
  cursor: not-allowed;
}

.nav-icon {
  width: 20px;
  height: 20px;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
  color: rgba(148, 163, 184, 0.9);
}

.nav-label {
  flex: 1 1 auto;
  min-width: 0;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.count-badge {
  flex-shrink: 0;
  border-radius: var(--radius-pill, 999px);
  padding: 2px 8px;
  background: rgba(13, 148, 136, 0.28);
  color: #ccfbf1;
  font-size: 11px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.soon-badge {
  flex-shrink: 0;
  border-radius: var(--radius-pill, 999px);
  padding: 2px 6px;
  background: rgba(255, 255, 255, 0.1);
  color: rgba(255, 255, 255, 0.64);
  font-size: 10px;
  font-weight: 700;
  white-space: nowrap;
}

.sidebar-footer {
  margin-top: auto;
  padding-top: var(--space-3);
  border-top: 1px solid rgba(148, 163, 184, 0.14);
}

.sidebar-create {
  min-height: 44px;
  display: flex;
  align-items: center;
  justify-content: center;
  gap: var(--space-2);
  border: 1px solid rgba(148, 163, 184, 0.24);
  border-radius: 10px;
  background: rgba(255, 255, 255, 0.06);
  color: #e2e8f0;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  transition: background 150ms ease, border-color 150ms ease, color 150ms ease;
}

.sidebar-create:hover {
  border-color: rgba(45, 212, 191, 0.55);
  background: rgba(13, 148, 136, 0.18);
  color: #ffffff;
}

@media (max-width: 1023px) {
  .sidebar {
    position: static;
    min-height: 100vh;
    box-shadow: 8px 0 24px color-mix(in srgb, var(--color-text-primary) 32%, transparent);
  }
}
</style>
