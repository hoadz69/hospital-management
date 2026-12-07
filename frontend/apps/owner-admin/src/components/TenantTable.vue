<script setup lang="ts">
import type { TenantStatus, TenantSummary } from "@clinic-saas/shared-types";
import { ModuleChips, PlanBadge, StatusPill } from "@clinic-saas/ui";
import { ChevronRight, Globe, Layers } from "lucide-vue-next";
import {
  formatDateVi,
  formatModuleCode,
  formatPlanLabel,
  formatTenantStatus,
  resolveTenantDomain,
  resolveTenantModules
} from "../services/labels";

type DisplayTone = "success" | "warning" | "danger" | "info" | "neutral";

defineProps<{
  tenants: TenantSummary[];
  selectedTenantId?: string;
  loading?: boolean;
}>();

defineEmits<{
  select: [tenantId: string];
}>();

const moduleTotal = 6;

function statusTone(status: TenantStatus): DisplayTone {
  if (status === "Active") {
    return "success";
  }

  if (status === "Suspended") {
    return "danger";
  }

  if (status === "Archived") {
    return "neutral";
  }

  return "warning";
}

function planTone(planCode: TenantSummary["planCode"]): DisplayTone {
  if (planCode === "premium") {
    return "warning";
  }

  if (planCode === "growth") {
    return "neutral";
  }

  return "info";
}

function resolvedModuleItems(tenant: TenantSummary) {
  return resolveTenantModules(tenant).map((moduleCode) => ({
    key: moduleCode,
    label: formatModuleCode(moduleCode),
    enabled: true,
    tone: "success" as const
  }));
}

function resolvedModuleCount(tenant: TenantSummary) {
  return resolveTenantModules(tenant).length;
}
</script>

<template>
  <div class="tenant-list-wrapper">
    <!-- Bảng dữ liệu Desktop -->
    <div class="table-shell">
      <table aria-label="Danh sách phòng khám trên nền tảng">
        <colgroup>
          <col class="col-slug" />
          <col class="col-name" />
          <col class="col-status" />
          <col class="col-plan" />
          <col class="col-modules" />
          <col class="col-domain" />
          <col class="col-date" />
          <col class="col-action" />
        </colgroup>
        <thead>
          <tr>
            <th>Mã định danh</th>
            <th>Tên phòng khám</th>
            <th>Trạng thái</th>
            <th>Gói dịch vụ</th>
            <th>Tính năng</th>
            <th>Tên miền</th>
            <th>Ngày tạo</th>
            <th class="action-col" aria-label="Chi tiết"></th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="loading">
            <td colspan="8" class="state-cell">Đang tải danh sách phòng khám...</td>
          </tr>
          <tr v-else-if="tenants.length === 0">
            <td colspan="8" class="state-cell">Không có phòng khám phù hợp bộ lọc hiện tại.</td>
          </tr>
          <tr
            v-for="tenant in tenants"
            v-else
            :key="tenant.id"
            :class="{ selected: tenant.id === selectedTenantId }"
            tabindex="0"
            @click="$emit('select', tenant.id)"
            @keydown.enter.prevent="$emit('select', tenant.id)"
            @keydown.space.prevent="$emit('select', tenant.id)"
          >
            <td class="slug-cell" :title="tenant.slug">
              <span class="truncate-line">{{ tenant.slug }}</span>
            </td>
            <td class="name-cell" :title="tenant.displayName">
              <strong>{{ tenant.displayName }}</strong>
            </td>
            <td>
              <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
            </td>
            <td>
              <PlanBadge :label="formatPlanLabel(tenant.planCode, tenant.planDisplayName)" :tone="planTone(tenant.planCode)" />
            </td>
            <td>
              <ModuleChips
                :items="resolvedModuleItems(tenant)"
                :total="moduleTotal"
                compact
                :aria-label="`${resolvedModuleCount(tenant)}/${moduleTotal} tính năng đang bật`"
              />
            </td>
            <td class="domain-cell" :title="resolveTenantDomain(tenant)">
              <span class="truncate-line">{{ resolveTenantDomain(tenant) }}</span>
            </td>
            <td class="date-cell">{{ formatDateVi(tenant.createdAt) }}</td>
            <td class="action-col" aria-hidden="true">
              <ChevronRight :size="16" :stroke-width="2" />
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Card Stack Mobile (<= 768px) -->
    <div class="mobile-tenant-list" aria-label="Danh sách phòng khám dạng thẻ">
      <div v-if="loading" class="mobile-state-box">Đang tải danh sách phòng khám...</div>
      <div v-else-if="tenants.length === 0" class="mobile-state-box">Không có phòng khám phù hợp bộ lọc hiện tại.</div>
      <article
        v-for="tenant in tenants"
        v-else
        :key="tenant.id"
        class="mobile-tenant-card"
        :class="{ selected: tenant.id === selectedTenantId }"
      >
        <div class="mobile-card-head">
          <div class="mobile-card-title">
            <strong>{{ tenant.displayName }}</strong>
            <span class="mobile-slug">{{ tenant.slug }}</span>
          </div>
          <StatusPill :label="formatTenantStatus(tenant.status)" :tone="statusTone(tenant.status)" />
        </div>

        <div class="mobile-card-domain">
          <Globe :size="14" :stroke-width="2" aria-hidden="true" />
          <span>{{ resolveTenantDomain(tenant) }}</span>
        </div>

        <div class="mobile-card-badges">
          <PlanBadge :label="formatPlanLabel(tenant.planCode, tenant.planDisplayName)" :tone="planTone(tenant.planCode)" />
          <span class="mobile-module-pill">
            <Layers :size="13" :stroke-width="2" aria-hidden="true" />
            {{ resolvedModuleCount(tenant) }}/{{ moduleTotal }} tính năng
          </span>
        </div>

        <div class="mobile-card-footer">
          <span class="mobile-date">Ngày tạo: {{ formatDateVi(tenant.createdAt) }}</span>
          <button
            type="button"
            class="mobile-detail-btn"
            @click="$emit('select', tenant.id)"
          >
            <span>Xem chi tiết</span>
            <ChevronRight :size="16" :stroke-width="2" aria-hidden="true" />
          </button>
        </div>
      </article>
    </div>
  </div>
</template>

<style scoped>
.tenant-list-wrapper {
  width: 100%;
  min-width: 0;
  max-width: 100%;
}

.table-shell {
  width: 100%;
  min-width: 0;
  overflow-x: auto;
  border-radius: var(--radius-card);
}

table {
  width: 100%;
  min-width: 920px;
  table-layout: fixed;
  border-collapse: collapse;
}

.col-slug {
  width: 12%;
}

.col-name {
  width: 18%;
}

.col-status {
  width: 14%;
}

.col-plan {
  width: 14%;
}

.col-modules {
  width: 10%;
}

.col-domain {
  width: 19%;
}

.col-date {
  width: 10%;
}

.col-action {
  width: 3%;
}

thead {
  position: sticky;
  top: 0;
  z-index: 1;
}

th {
  height: 46px;
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  padding: 10px 10px;
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted, #64748b);
  font-size: 11px;
  font-weight: 700;
  text-align: left;
  text-transform: uppercase;
  letter-spacing: 0.03em;
  white-space: nowrap;
}

td {
  min-height: 56px;
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  padding: 10px 10px;
  color: var(--color-text-secondary);
  font-size: 13px;
  vertical-align: middle;
}

tbody tr {
  cursor: pointer;
  transition:
    background var(--motion-duration-xs) var(--motion-ease-standard),
    box-shadow var(--motion-duration-xs) var(--motion-ease-standard);
}

tbody tr:hover,
tbody tr:focus-visible,
tbody tr.selected {
  background: var(--color-surface-hero-mint, #f0fdfa);
  box-shadow: inset 3px 0 0 var(--color-brand-primary, #0d9488);
  outline: none;
}

tbody tr:focus-visible {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 34%, transparent);
  outline-offset: -2px;
}

.truncate-line {
  display: block;
  width: 100%;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.name-cell strong {
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
  line-height: 18px;
}

.slug-cell {
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 12px;
  font-weight: 600;
  color: var(--color-text-secondary);
}

.domain-cell {
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 12px;
  color: var(--color-brand-primary-strong, #0f766e);
  font-weight: 600;
}

.date-cell {
  font-size: 12px;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.state-cell {
  height: 140px;
  color: var(--color-text-secondary);
  text-align: center;
}

.action-col {
  padding: 0 6px;
  color: var(--color-text-muted);
  text-align: center;
}

.mobile-tenant-list {
  display: none;
}

@media (max-width: 768px) {
  .table-shell {
    display: none;
  }

  .mobile-tenant-list {
    display: grid;
    gap: var(--space-3);
    padding: var(--space-3);
    min-width: 0;
  }

  .mobile-state-box {
    padding: var(--space-6) var(--space-4);
    text-align: center;
    color: var(--color-text-secondary);
    font-size: 13px;
  }

  .mobile-tenant-card {
    display: grid;
    gap: var(--space-3);
    border: 1px solid var(--color-border-subtle, #e2e8f0);
    border-radius: 14px;
    padding: var(--space-4);
    background: #ffffff;
    min-width: 0;
  }

  .mobile-tenant-card.selected {
    border-color: var(--color-brand-primary, #0d9488);
    background: var(--color-surface-hero-mint, #f0fdfa);
  }

  .mobile-card-head {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: var(--space-2);
  }

  .mobile-card-title {
    display: grid;
    gap: 2px;
    min-width: 0;
  }

  .mobile-card-title strong {
    color: var(--color-text-primary);
    font-size: 15px;
    font-weight: 700;
    line-height: 1.35;
    overflow-wrap: anywhere;
  }

  .mobile-slug {
    font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
    font-size: 12px;
    color: var(--color-text-muted);
    overflow-wrap: anywhere;
  }

  .mobile-card-domain {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    padding: 8px 10px;
    border-radius: 8px;
    background: var(--color-surface-page, #f8fafc);
    color: var(--color-brand-primary-strong, #0f766e);
    font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
    font-size: 12px;
    font-weight: 600;
    overflow-wrap: anywhere;
  }

  .mobile-card-badges {
    display: flex;
    align-items: center;
    flex-wrap: wrap;
    gap: var(--space-2);
  }

  .mobile-module-pill {
    display: inline-flex;
    align-items: center;
    gap: 5px;
    min-height: 26px;
    padding: 0 10px;
    border-radius: var(--radius-pill, 999px);
    background: var(--color-surface-teal-soft, #ccfbf1);
    color: var(--color-brand-primary-strong, #0f766e);
    font-size: 12px;
    font-weight: 600;
    font-variant-numeric: tabular-nums;
  }

  .mobile-card-footer {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: var(--space-2);
    padding-top: var(--space-3);
    border-top: 1px solid var(--color-border-subtle, #e2e8f0);
  }

  .mobile-date {
    color: var(--color-text-muted);
    font-size: 12px;
    font-variant-numeric: tabular-nums;
  }

  .mobile-detail-btn {
    min-height: 44px;
    display: inline-flex;
    align-items: center;
    gap: 4px;
    border: 1px solid var(--color-input-border, #cbd5e1);
    border-radius: 10px;
    padding: 0 14px;
    background: #ffffff;
    color: var(--color-brand-primary-strong, #0f766e);
    font: inherit;
    font-size: 13px;
    font-weight: 700;
    cursor: pointer;
  }

  .mobile-detail-btn:hover,
  .mobile-detail-btn:focus-visible {
    border-color: var(--color-brand-primary, #0d9488);
    background: var(--color-surface-hero-mint, #f0fdfa);
    outline: none;
  }
}
</style>
