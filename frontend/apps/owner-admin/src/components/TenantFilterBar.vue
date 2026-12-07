<script setup lang="ts">
// Thanh bộ lọc danh sách phòng khám 2 tầng thoáng rộng, chuẩn Medical Teal.
import type { TenantDomainStatus, TenantPlanCode, TenantStatus } from "@clinic-saas/shared-types";
import { AppButton } from "@clinic-saas/ui";
import { ChevronDown, Download, RotateCcw } from "lucide-vue-next";
import { formatDomainStatus, formatModuleCode, formatPlanLabel, formatTenantStatus } from "../services/labels";

export type TenantFilters = {
  status: "all" | TenantStatus;
  plan: "all" | TenantPlanCode;
  domainStatus: "all" | TenantDomainStatus;
  moduleCode: "all" | "website" | "booking" | "catalog" | "payments" | "reports" | "notifications";
};

const filters = defineModel<TenantFilters>({ required: true });

defineProps<{
  exportDisabled?: boolean;
  exporting?: boolean;
}>();

defineEmits<{
  reset: [];
  export: [];
}>();

const statusOptions: { value: "all" | TenantStatus; label: string }[] = [
  { value: "all", label: "Tất cả trạng thái" },
  { value: "Active", label: formatTenantStatus("Active") },
  { value: "Draft", label: formatTenantStatus("Draft") },
  { value: "Suspended", label: formatTenantStatus("Suspended") },
  { value: "Archived", label: formatTenantStatus("Archived") }
];

const planOptions: { value: "all" | TenantPlanCode; label: string }[] = [
  { value: "all", label: "Tất cả gói dịch vụ" },
  { value: "starter", label: formatPlanLabel("starter") },
  { value: "growth", label: formatPlanLabel("growth") },
  { value: "premium", label: formatPlanLabel("premium") }
];

const domainOptions: { value: "all" | TenantDomainStatus; label: string }[] = [
  { value: "all", label: "Tất cả tên miền" },
  { value: "verified", label: formatDomainStatus("verified") },
  { value: "pending", label: formatDomainStatus("pending") },
  { value: "failed", label: formatDomainStatus("failed") },
  { value: "unknown", label: formatDomainStatus("unknown") }
];

const moduleOptions: { value: TenantFilters["moduleCode"]; label: string }[] = [
  { value: "all", label: "Tất cả tính năng" },
  { value: "website", label: formatModuleCode("website") },
  { value: "booking", label: formatModuleCode("booking") },
  { value: "catalog", label: formatModuleCode("catalog") },
  { value: "payments", label: formatModuleCode("payments") },
  { value: "reports", label: formatModuleCode("reports") },
  { value: "notifications", label: formatModuleCode("notifications") }
];

function setStatus(value: TenantFilters["status"]) {
  filters.value.status = value;
}

function setPlanFromEvent(event: Event) {
  filters.value.plan = (event.target as HTMLSelectElement).value as TenantFilters["plan"];
}

function setDomainStatusFromEvent(event: Event) {
  filters.value.domainStatus = (event.target as HTMLSelectElement).value as TenantFilters["domainStatus"];
}

function setModuleCodeFromEvent(event: Event) {
  filters.value.moduleCode = (event.target as HTMLSelectElement).value as TenantFilters["moduleCode"];
}
</script>

<template>
  <div class="filter-bar">
    <div class="filter-tier-top">
      <div class="filter-group filter-group-status">
        <span class="group-label">Trạng thái phòng khám</span>
        <div class="status-pills" role="group" aria-label="Lọc theo trạng thái">
          <button
            v-for="opt in statusOptions"
            :key="opt.value"
            type="button"
            class="filter-chip"
            :class="{ active: filters.status === opt.value }"
            :aria-pressed="filters.status === opt.value"
            @click="setStatus(opt.value)"
          >
            {{ opt.label }}
          </button>
        </div>
      </div>

      <div class="filter-actions">
        <AppButton label="Đặt lại" variant="secondary" size="sm" @click="$emit('reset')">
          <template #icon>
            <RotateCcw :size="14" :stroke-width="2" />
          </template>
        </AppButton>
        <AppButton
          label="Xuất danh sách (CSV)"
          variant="secondary"
          size="sm"
          :disabled="exportDisabled"
          :loading="exporting"
          @click="$emit('export')"
        >
          <template #icon>
            <Download :size="14" :stroke-width="2" />
          </template>
        </AppButton>
      </div>
    </div>

    <div class="filter-tier-selects">
      <label class="filter-group">
        <span class="group-label">Gói dịch vụ</span>
        <div class="select-wrap">
          <select class="filter-select" :value="filters.plan" @change="setPlanFromEvent">
            <option v-for="opt in planOptions" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
          </select>
          <ChevronDown :size="16" :stroke-width="2" class="select-chevron" aria-hidden="true" />
        </div>
      </label>

      <label class="filter-group">
        <span class="group-label">Tên miền</span>
        <div class="select-wrap">
          <select class="filter-select" :value="filters.domainStatus" @change="setDomainStatusFromEvent">
            <option v-for="opt in domainOptions" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
          </select>
          <ChevronDown :size="16" :stroke-width="2" class="select-chevron" aria-hidden="true" />
        </div>
      </label>

      <label class="filter-group">
        <span class="group-label">Tính năng</span>
        <div class="select-wrap">
          <select class="filter-select" :value="filters.moduleCode" @change="setModuleCodeFromEvent">
            <option v-for="opt in moduleOptions" :key="opt.value" :value="opt.value">{{ opt.label }}</option>
          </select>
          <ChevronDown :size="16" :stroke-width="2" class="select-chevron" aria-hidden="true" />
        </div>
      </label>
    </div>
  </div>
</template>

<style scoped>
.filter-bar {
  display: grid;
  gap: var(--space-4);
  min-width: 0;
  max-width: 100%;
}

.filter-tier-top {
  display: flex;
  align-items: flex-end;
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.filter-tier-selects {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-3);
  padding-top: var(--space-3);
  border-top: 1px solid var(--color-border-subtle, #e2e8f0);
}

.filter-group {
  display: grid;
  gap: 6px;
  min-width: 0;
}

.filter-group-status {
  flex: 1 1 420px;
}

.group-label {
  color: var(--color-text-muted, #64748b);
  font-size: 11px;
  font-weight: 700;
  line-height: 16px;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.status-pills {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.filter-chip {
  min-height: 36px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-pill, 999px);
  padding: 0 14px;
  background: #ffffff;
  color: var(--color-text-secondary, #475569);
  cursor: pointer;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  white-space: nowrap;
  transition: background 150ms ease, border-color 150ms ease, color 150ms ease;
}

.filter-chip:hover {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary-strong, #0f766e);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.filter-chip:focus-visible {
  outline: 2px solid var(--color-brand-primary, #0d9488);
  outline-offset: 2px;
}

.filter-chip.active {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.filter-chip.active:hover {
  background: var(--color-brand-primary-strong, #0f766e);
  color: #ffffff;
}

.select-wrap {
  position: relative;
  display: flex;
  align-items: center;
  min-width: 0;
}

.filter-select {
  appearance: none;
  -webkit-appearance: none;
  width: 100%;
  min-height: 40px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 36px 0 12px;
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  font: inherit;
  font-size: 13px;
  font-weight: 500;
  cursor: pointer;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.filter-select:hover {
  border-color: #94a3b8;
}

.filter-select:focus {
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
  outline: none;
}

.select-chevron {
  position: absolute;
  right: 12px;
  pointer-events: none;
  color: var(--color-text-muted, #64748b);
}

.filter-actions {
  display: flex;
  align-items: center;
  gap: var(--space-2);
  flex-wrap: wrap;
}

@media (max-width: 820px) {
  .filter-tier-selects {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 640px) {
  .filter-tier-top {
    align-items: stretch;
    flex-direction: column;
  }

  .filter-chip {
    min-height: 40px;
  }

  .filter-select {
    min-height: 44px;
  }

  .filter-actions {
    display: grid;
    grid-template-columns: 1fr;
  }

  .filter-actions :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
