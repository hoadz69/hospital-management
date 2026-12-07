<script setup lang="ts">
import type {
  OwnerModuleCatalogRow,
  OwnerModuleEntitlement,
  OwnerPlanCatalogItem,
  OwnerTenantPlanAssignment,
  TenantPlanCode,
  TenantSummary
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, KPITile, PlanBadge, StatePanel } from "@clinic-saas/ui";
import { Check, Minus, RefreshCw } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import {
  buildOwnerPlanBulkChangeRequest,
  getBulkChangeTargetPlanState,
  shouldReloadPlanAssignmentsAfterBulkChange
} from "../components/planModuleCatalogModel";
import { formatFriendlyApiError, formatPlanLabel, formatVnd } from "../services/labels";
import { planCatalogClient } from "../services/planCatalogClient";
import { tenantClient } from "../services/tenantClient";

const planCatalog = ref<OwnerPlanCatalogItem[]>([]);
const moduleCatalog = ref<OwnerModuleCatalogRow[]>([]);
const assignments = ref<OwnerTenantPlanAssignment[]>([]);
const tenantLookupById = ref<Record<string, TenantSummary>>({});
const tenantLookupBySlug = ref<Record<string, TenantSummary>>({});
const isLoading = ref(true);
const isBulkChanging = ref(false);
const loadError = ref<string | null>(null);
const lastBulkAction = ref<string | null>(null);

const selectedAssignments = computed(() => assignments.value.filter((assignment) => assignment.selected));
const totalTenants = computed(() => planCatalog.value.reduce((total, plan) => total + plan.tenantCount, 0));
const totalMrr = computed(() => assignments.value.reduce((total, assignment) => total + assignment.currentMrr, 0));
const selectedMrrDiff = computed(() =>
  selectedAssignments.value.reduce((total, assignment) => total + planDiff(assignment), 0)
);
const bulkChangeTargetState = computed(() => getBulkChangeTargetPlanState(assignments.value));

function formatCurrency(value: number) {
  return formatVnd(value);
}

function planSegmentLabel(planCode: TenantPlanCode): string {
  if (planCode === "starter") {
    return "Phòng khám nhỏ";
  }
  if (planCode === "growth") {
    return "Tối ưu tăng trưởng";
  }
  return "Đa chi nhánh";
}

function planTone(planCode: TenantPlanCode) {
  if (planCode === "premium") {
    return "warning";
  }
  if (planCode === "growth") {
    return "neutral";
  }
  return "info";
}

function normalizeModuleName(raw: string): string {
  return raw
    .replace(/Bệnh án APSO/gi, "Bệnh án điện tử")
    .replace(/APSO/gi, "điện tử");
}

function normalizeEntitlementLabel(value: string): string {
  return value
    .replace(/Hotline\s*&\s*Email\s*24\/7/gi, "Hỗ trợ trực tiếp 24/7")
    .replace(/Điện thoại\s*&\s*email\s*24\/7/gi, "Hỗ trợ trực tiếp 24/7");
}

function resolveTenantDisplayName(assignment: OwnerTenantPlanAssignment): string {
  const byId = tenantLookupById.value[assignment.id];
  if (byId) {
    return byId.displayName || byId.clinicName || assignment.slug;
  }
  const bySlug = tenantLookupBySlug.value[assignment.slug.toLowerCase()];
  if (bySlug) {
    return bySlug.displayName || bySlug.clinicName || assignment.slug;
  }
  return assignment.slug;
}

function moduleSummary(planCode: TenantPlanCode) {
  const includedCount = moduleCatalog.value.filter((module) => module[planCode] !== false).length;
  return `${includedCount}/${moduleCatalog.value.length} tính năng`;
}

function cellClass(value: OwnerModuleEntitlement) {
  if (value === true) {
    return "is-included";
  }

  if (value === false) {
    return "is-muted";
  }

  return "is-limit";
}

function getPlanPrice(planCode: TenantPlanCode) {
  return planCatalog.value.find((plan) => plan.code === planCode)?.price ?? 0;
}

function planDiff(assignment: OwnerTenantPlanAssignment) {
  return getPlanPrice(assignment.targetPlan) - assignment.currentMrr;
}

function diffLabel(assignment: OwnerTenantPlanAssignment) {
  const diff = planDiff(assignment);

  if (diff === 0) {
    return "—";
  }

  return `${diff > 0 ? "+" : "-"}${formatCurrency(Math.abs(diff))}`;
}

function diffTone(assignment: OwnerTenantPlanAssignment) {
  const diff = planDiff(assignment);

  if (diff > 0) {
    return "positive";
  }

  if (diff < 0) {
    return "negative";
  }

  return "neutral";
}

async function loadPlanCatalog() {
  isLoading.value = true;
  loadError.value = null;

  try {
    const [plans, modules, tenantAssignments, tenants] = await Promise.all([
      planCatalogClient.listPlans(),
      planCatalogClient.listModules(),
      planCatalogClient.listTenantPlanAssignments(),
      tenantClient.listTenants().catch(() => [] as TenantSummary[])
    ]);

    const byId: Record<string, TenantSummary> = {};
    const bySlug: Record<string, TenantSummary> = {};
    for (const tenant of tenants) {
      byId[tenant.id] = tenant;
      if (tenant.slug) {
        bySlug[tenant.slug.toLowerCase()] = tenant;
      }
    }
    tenantLookupById.value = byId;
    tenantLookupBySlug.value = bySlug;

    planCatalog.value = plans;
    moduleCatalog.value = modules;
    assignments.value = tenantAssignments.map((assignment) => ({ ...assignment }));
  } catch (error) {
    loadError.value = formatFriendlyApiError(
      error,
      "Không tải được danh mục gói dịch vụ và tính năng. Vui lòng thử lại."
    );
  } finally {
    isLoading.value = false;
  }
}

async function bulkChangePlan() {
  const selectedCount = selectedAssignments.value.length;

  if (selectedCount === 0) {
    lastBulkAction.value = "Chưa chọn phòng khám nào để chuyển đổi gói.";
    return;
  }

  const request = buildOwnerPlanBulkChangeRequest(
    assignments.value,
    "Chuyển đổi gói dịch vụ từ trang Quản lý gói & tính năng."
  );
  if (request === null) {
    lastBulkAction.value = bulkChangeTargetState.value.message;
    return;
  }

  isBulkChanging.value = true;
  lastBulkAction.value = null;

  try {
    const response = await planCatalogClient.bulkChangeTenantPlans(request);
    const diffVerb = response.mrrDiff >= 0 ? "tăng" : "giảm";

    lastBulkAction.value = `Đã cập nhật chuyển gói cho ${response.changedCount} phòng khám. Doanh thu định kỳ dự kiến ${diffVerb} ${formatCurrency(
      Math.abs(response.mrrDiff)
    )}.`;

    if (shouldReloadPlanAssignmentsAfterBulkChange(response)) {
      await loadPlanCatalog();
    }
  } catch (error) {
    lastBulkAction.value = formatFriendlyApiError(
      error,
      "Không chuyển đổi được gói dịch vụ. Vui lòng thử lại."
    );
  } finally {
    isBulkChanging.value = false;
  }
}

onMounted(() => {
  void loadPlanCatalog();
});
</script>

<template>
  <div class="plans-page">
    <section class="page-heading">
      <div>
        <p class="eyebrow">Quản trị Nền tảng</p>
        <h2>Danh mục Gói dịch vụ &amp; Tính năng</h2>
        <p class="heading-copy">
          Quản lý các gói cước nền tảng, ma trận phân quyền tính năng theo gói và chuyển đổi gói hàng loạt cho các phòng khám.
        </p>
      </div>
      <AppButton label="Tải lại" variant="secondary" :disabled="isLoading" @click="loadPlanCatalog">
        <template #icon>
          <RefreshCw :size="15" :stroke-width="2" />
        </template>
      </AppButton>
    </section>

    <StatePanel v-if="loadError" title="Không tải được danh mục gói" :description="loadError" tone="danger">
      <template #action>
        <AppButton label="Thử lại" variant="secondary" @click="loadPlanCatalog" />
      </template>
    </StatePanel>

    <StatePanel
      v-else-if="isLoading"
      title="Đang tải danh mục gói dịch vụ"
      description="Hệ thống đang đồng bộ danh sách gói cước, bảng quyền tính năng và phân bổ phòng khám."
      tone="loading"
      busy
    />

    <template v-else>
      <div class="kpi-grid">
        <KPITile label="Tổng phòng khám" :value="totalTenants" meta="Đang sử dụng các gói cước" tone="info" />
        <KPITile
          label="Gói đang mở bán"
          :value="planCatalog.length"
          meta="Khởi đầu · Tăng trưởng · Chuyên nghiệp"
          tone="neutral"
        />
        <KPITile
          label="Tổng doanh thu gói"
          :value="formatCurrency(totalMrr)"
          meta="Theo phân bổ phòng khám hiện tại"
          tone="primary"
        />
        <KPITile
          label="Chênh lệch dự kiến"
          :value="formatCurrency(selectedMrrDiff)"
          meta="Áp dụng từ kỳ gia hạn tiếp theo"
          tone="specialty"
        />
      </div>

      <section class="plan-grid" aria-label="Danh sách gói dịch vụ">
        <AppCard
          v-for="plan in planCatalog"
          :key="plan.code"
          class="plan-card"
          :class="[`plan-card--${plan.code}`, { featured: plan.popular }]"
        >
          <div class="plan-card__badges">
            <span class="segment-pill" :class="{ 'segment-pill--featured': plan.popular }">
              {{ planSegmentLabel(plan.code) }}
            </span>
            <span v-if="plan.popular" class="popular-pill">Phổ biến nhất</span>
          </div>
          <div class="plan-card__header">
            <h3>{{ formatPlanLabel(plan.code, plan.name) }}</h3>
          </div>
          <div class="plan-price">
            <strong class="tabular nowrap">{{ formatCurrency(plan.price) }}</strong>
            <span>/tháng</span>
          </div>
          <p>{{ plan.description }}</p>
          <div class="plan-card__footer">
            <span>
              <b class="tabular">{{ plan.tenantCount }}</b>
              phòng khám
            </span>
            <span>
              <b class="tabular">{{ moduleSummary(plan.code) }}</b>
              được bật
            </span>
          </div>
        </AppCard>
      </section>

      <AppCard class="matrix-card" :padded="false">
        <header class="section-heading">
          <div>
            <h3>Bảng phân quyền tính năng theo gói</h3>
            <p>So sánh chi tiết 12 tính năng trên 3 gói dịch vụ: bao gồm, giới hạn hoặc chưa mở.</p>
          </div>
        </header>

        <div class="matrix-scroll">
          <div class="matrix-table" role="table" aria-label="Bảng phân quyền tính năng theo gói">
            <div class="matrix-row matrix-row--head" role="row">
              <span>Tính năng</span>
              <span>Nhóm</span>
              <span>Khởi đầu</span>
              <span>Tăng trưởng</span>
              <span>Chuyên nghiệp</span>
            </div>
            <div v-for="module in moduleCatalog" :key="module.id" class="matrix-row" role="row">
              <strong>{{ normalizeModuleName(module.name) }}</strong>
              <span>{{ module.category }}</span>
              <span :class="cellClass(module.starter)">
                <Check v-if="module.starter === true" :size="15" :stroke-width="2.5" aria-label="Bao gồm" />
                <Minus v-else-if="module.starter === false" :size="15" :stroke-width="2.2" aria-label="Không bao gồm" />
                <template v-else>{{ normalizeEntitlementLabel(module.starter) }}</template>
              </span>
              <span :class="cellClass(module.growth)">
                <Check v-if="module.growth === true" :size="15" :stroke-width="2.5" aria-label="Bao gồm" />
                <Minus v-else-if="module.growth === false" :size="15" :stroke-width="2.2" aria-label="Không bao gồm" />
                <template v-else>{{ normalizeEntitlementLabel(module.growth) }}</template>
              </span>
              <span :class="cellClass(module.premium)">
                <Check v-if="module.premium === true" :size="15" :stroke-width="2.5" aria-label="Bao gồm" />
                <Minus v-else-if="module.premium === false" :size="15" :stroke-width="2.2" aria-label="Không bao gồm" />
                <template v-else>{{ normalizeEntitlementLabel(module.premium) }}</template>
              </span>
            </div>
          </div>
        </div>
      </AppCard>

      <AppCard class="assignment-card" :padded="false">
        <header class="section-heading assignment-heading">
          <div>
            <h3>Phân bổ &amp; chuyển đổi gói phòng khám</h3>
            <p>{{ bulkChangeTargetState.message }}</p>
          </div>
          <AppButton
            :label="`Áp dụng thay đổi (${bulkChangeTargetState.changedCount})`"
            :disabled="!bulkChangeTargetState.canSubmit"
            :loading="isBulkChanging"
            @click="bulkChangePlan"
          />
        </header>

        <div class="assignment-table" role="table" aria-label="Bảng phân bổ gói cho phòng khám">
          <div class="assignment-row assignment-row--head" role="row">
            <span>Phòng khám</span>
            <span>Gói hiện tại</span>
            <span>Doanh thu/tháng</span>
            <span>Ngày gia hạn kế</span>
            <span>Chuyển sang gói</span>
            <span>Chênh lệch</span>
          </div>
          <div v-for="assignment in assignments" :key="assignment.id" class="assignment-row" role="row">
            <label class="tenant-check">
              <input v-model="assignment.selected" type="checkbox" />
              <span class="tenant-identity">
                <strong>{{ resolveTenantDisplayName(assignment) }}</strong>
                <small>{{ assignment.slug }}</small>
              </span>
            </label>
            <div class="assignment-cell">
              <span class="mobile-label">Gói hiện tại</span>
              <PlanBadge
                :label="formatPlanLabel(assignment.currentPlan, assignment.currentPlanName)"
                :tone="planTone(assignment.currentPlan)"
              />
            </div>
            <div class="assignment-cell">
              <span class="mobile-label">Doanh thu/tháng</span>
              <strong class="tabular nowrap">{{ formatCurrency(assignment.currentMrr) }}</strong>
            </div>
            <div class="assignment-cell">
              <span class="mobile-label">Ngày gia hạn kế</span>
              <span class="tabular nowrap">{{ assignment.nextRenewal }}</span>
            </div>
            <div class="assignment-cell">
              <span class="mobile-label">Chuyển sang gói</span>
              <select
                v-model="assignment.targetPlan"
                class="plan-select"
                :aria-label="`Đổi gói cho ${resolveTenantDisplayName(assignment)}`"
              >
                <option v-for="plan in planCatalog" :key="plan.code" :value="plan.code">
                  {{ formatPlanLabel(plan.code, plan.name) }}
                </option>
              </select>
            </div>
            <div class="assignment-cell">
              <span class="mobile-label">Chênh lệch</span>
              <b :data-tone="diffTone(assignment)" class="tabular nowrap">{{ diffLabel(assignment) }}</b>
            </div>
          </div>
        </div>

        <p v-if="lastBulkAction" class="bulk-result" role="status">{{ lastBulkAction }}</p>
      </AppCard>
    </template>
  </div>
</template>

<style scoped>
.plans-page {
  display: grid;
  gap: var(--space-5);
  color: var(--color-text-primary);
  min-width: 0;
}

.page-heading,
.section-heading,
.plan-card__header,
.plan-card__footer,
.assignment-heading {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-4);
}

.page-heading {
  border: 1px solid color-mix(in srgb, var(--color-border-subtle) 75%, var(--color-brand-primary));
  border-radius: var(--radius-card);
  padding: var(--space-5);
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 46%),
    var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.page-heading p,
.page-heading h2,
.section-heading h3,
.section-heading p,
.plan-card h3,
.plan-card p,
.bulk-result {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.04em;
  text-transform: uppercase;
}

.page-heading h2 {
  margin-top: var(--space-1);
  color: var(--color-text-primary);
  font-size: 24px;
  font-weight: 700;
  line-height: 32px;
}

.heading-copy,
.section-heading p {
  margin-top: var(--space-1);
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.kpi-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: var(--space-3);
}

.plan-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: var(--space-4);
}

.plan-card {
  position: relative;
  min-height: 224px;
  display: grid;
  align-content: start;
  gap: var(--space-3);
  transition: border-color 150ms ease, transform 150ms ease, box-shadow 150ms ease;
}

.plan-card:hover {
  transform: translateY(-2px);
  box-shadow: var(--shadow-elevation-2);
}

.plan-card.featured {
  border-color: var(--color-brand-primary);
  background: linear-gradient(145deg, #0f172a, #0f766e);
  color: #ffffff;
}

.plan-card__badges {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: var(--space-2);
  flex-wrap: wrap;
}

.segment-pill {
  display: inline-flex;
  align-items: center;
  min-height: 24px;
  border-radius: var(--radius-pill);
  padding: 2px 10px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 11px;
  font-weight: 600;
}

.segment-pill--featured {
  background: rgba(255, 255, 255, 0.14);
  color: #ccfbf1;
}

.popular-pill {
  display: inline-flex;
  align-items: center;
  min-height: 24px;
  border-radius: var(--radius-pill);
  padding: 2px 10px;
  background: #2dd4bf;
  color: #0f172a;
  font-size: 11px;
  font-weight: 700;
}

.plan-card h3 {
  color: inherit;
  font-size: 21px;
  font-weight: 700;
  line-height: 28px;
}

.plan-price {
  display: flex;
  align-items: baseline;
  gap: 6px;
}

.plan-price strong {
  color: var(--color-brand-primary);
  font-size: 28px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.plan-card.featured .plan-price strong {
  color: #5eead4;
}

.plan-price span {
  color: color-mix(in srgb, currentColor 80%, transparent);
  font-size: 13px;
  font-weight: 600;
}

.plan-card p,
.plan-card__footer span {
  color: color-mix(in srgb, currentColor 82%, transparent);
  font-size: 13px;
  line-height: 20px;
}

.plan-card__footer {
  align-items: stretch;
  border-top: 1px solid color-mix(in srgb, currentColor 18%, transparent);
  padding-top: var(--space-3);
}

.plan-card__footer span {
  display: grid;
  gap: 2px;
}

.plan-card__footer b {
  color: inherit;
  font-size: 16px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.matrix-card,
.assignment-card {
  overflow: hidden;
  min-width: 0;
}

.section-heading {
  padding: var(--space-5) var(--space-6);
  background: var(--color-surface-page);
}

.section-heading h3 {
  color: var(--color-text-primary);
  font-size: 18px;
  font-weight: 700;
}

.matrix-scroll {
  width: 100%;
  max-width: 100%;
  min-width: 0;
  overflow-x: auto;
}

.matrix-table,
.assignment-table {
  display: grid;
  min-width: 0;
}

.matrix-row {
  min-width: 780px;
  display: grid;
  grid-template-columns: minmax(190px, 1.4fr) minmax(120px, 0.85fr) repeat(3, minmax(120px, 1fr));
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-6);
  color: var(--color-text-secondary);
  font-size: 13px;
}

.assignment-row {
  display: grid;
  grid-template-columns: minmax(210px, 1.45fr) minmax(130px, 0.9fr) minmax(120px, 0.8fr) minmax(110px, 0.75fr) minmax(160px, 0.95fr) minmax(110px, 0.75fr);
  align-items: center;
  gap: var(--space-3);
  border-top: 1px solid var(--color-border-subtle);
  padding: 14px var(--space-6);
  color: var(--color-text-secondary);
  font-size: 13px;
}

.matrix-row:not(.matrix-row--head):hover,
.assignment-row:not(.assignment-row--head):hover {
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.matrix-row--head,
.assignment-row--head {
  border-top: 0;
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
}

.matrix-row strong,
.assignment-row strong {
  color: var(--color-text-primary);
}

.tabular {
  font-variant-numeric: tabular-nums;
}

.nowrap {
  white-space: nowrap;
}

.matrix-row .is-included {
  width: 26px;
  height: 26px;
  display: inline-grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--color-status-success);
  color: #ffffff;
}

.matrix-row .is-muted {
  width: 26px;
  height: 26px;
  display: inline-grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
}

.matrix-row .is-limit {
  justify-self: start;
  border-radius: var(--radius-pill);
  padding: 4px 10px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 600;
}

.tenant-check {
  display: inline-flex;
  align-items: flex-start;
  gap: var(--space-2);
  min-width: 0;
  cursor: pointer;
}

.tenant-check input {
  width: 16px;
  height: 16px;
  margin-top: 2px;
  flex-shrink: 0;
  accent-color: var(--color-brand-primary);
}

.tenant-identity {
  display: grid;
  gap: 2px;
  min-width: 0;
}

.tenant-identity strong {
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-primary);
  overflow-wrap: anywhere;
}

.tenant-identity small {
  font-family: var(--font-family-mono);
  font-size: 11px;
  color: var(--color-text-muted);
  overflow-wrap: anywhere;
}

.assignment-cell {
  display: grid;
  gap: 4px;
  min-width: 0;
}

.mobile-label {
  display: none;
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.03em;
  color: var(--color-text-muted);
}

.plan-select {
  min-height: 38px;
  width: 100%;
  min-width: 0;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: var(--color-input-bg, #ffffff);
  color: var(--color-text-primary);
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.plan-select:focus {
  outline: none;
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.2));
}

b[data-tone="positive"] {
  color: var(--color-status-success);
}

b[data-tone="negative"] {
  color: var(--color-status-danger);
}

b[data-tone="neutral"] {
  color: var(--color-text-muted);
}

.bulk-result {
  border-top: 1px solid rgba(13, 148, 136, 0.2);
  padding: var(--space-4) var(--space-6);
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 13px;
  font-weight: 600;
}

@media (max-width: 1180px) {
  .kpi-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .plan-grid {
    grid-template-columns: 1fr;
  }

  .assignment-row--head {
    display: none;
  }

  .assignment-row {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    padding: var(--space-4);
    gap: var(--space-3);
  }

  .tenant-check {
    grid-column: 1 / -1;
  }

  .mobile-label {
    display: block;
  }
}

@media (max-width: 640px) {
  .page-heading,
  .section-heading,
  .assignment-heading {
    align-items: stretch;
    flex-direction: column;
    padding: var(--space-4);
  }

  .kpi-grid {
    grid-template-columns: 1fr;
  }

  .assignment-row {
    grid-template-columns: 1fr;
    padding: var(--space-4);
  }

  .plan-select {
    min-height: 44px;
    width: 100%;
  }

  .assignment-heading :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
