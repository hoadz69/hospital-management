<script setup lang="ts">
// Full-screen Owner Admin onboarding theo V3 missing frame.
// Tenant create chạy trước, các bước template/logo/domain/invite được ghi nhận bằng operation-intent provider-free.
import { isApiConflictError } from "@clinic-saas/api-client";
import type { ApiConflictError, TenantConflictField, TenantPlanCode } from "@clinic-saas/shared-types";
import { AppButton, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import { computed, reactive, ref } from "vue";
import { useRouter } from "vue-router";
import {
  buildTenantCreateRequest,
  createOwnerOnboardingDraft,
  modulesForPlan,
  ownerOnboardingPlans,
  ownerOnboardingSteps,
  ownerOnboardingTemplates,
  syncDomainFromSlug
} from "../components/ownerOnboardingWizardModel";
import { formatModuleCode } from "../services/labels";
import { ownerOnboardingClient } from "../services/ownerOnboardingClient";
import { tenantClient } from "../services/tenantClient";

const router = useRouter();
const draft = reactive(createOwnerOnboardingDraft());
const activeStepIndex = ref(0);
const submitting = ref(false);
const conflict = ref<ApiConflictError | undefined>();
const error = ref<string | null>(null);
const statusMessage = ref(
  "Tenant API tạo phòng khám; template, logo, custom domain và email invite sẽ được queue bằng onboarding operation intents."
);

const activeStep = computed(() => ownerOnboardingSteps[activeStepIndex.value]);
const selectedPlan = computed(() => ownerOnboardingPlans.find((plan) => plan.code === draft.planCode));
const selectedTemplate = computed(() => ownerOnboardingTemplates.find((template) => template.id === draft.selectedTemplateId));
const conflictFields = computed(() => conflict.value?.fields ?? []);
const progressLabel = computed(() => `Bước ${activeStepIndex.value + 1}/${ownerOnboardingSteps.length} · ${activeStep.value.label}`);
const canGoBack = computed(() => activeStepIndex.value > 0 && !submitting.value);
const canGoNext = computed(() => isStepValid(activeStepIndex.value) && !submitting.value);

function fieldHasConflict(field: TenantConflictField) {
  return conflictFields.value.includes(field);
}

function setPlan(planCode: TenantPlanCode) {
  draft.planCode = planCode;
  draft.moduleCodes = modulesForPlan(planCode);
}

function updateSlug(value: string) {
  draft.slug = value;
  draft.defaultDomainName = syncDomainFromSlug(value);
}

function selectTemplate(templateId: string) {
  draft.selectedTemplateId = templateId;
}

function skipTemplateStep() {
  draft.selectedTemplateId = "";
  statusMessage.value = "Bỏ qua template: tenant sẽ dùng website draft trống cho tới khi template-service được wire.";
  next();
}

function skipCustomDomain() {
  draft.customDomainName = "";
  statusMessage.value = "Bỏ qua custom domain: chỉ gửi default subdomain hiện tại vào Tenant API.";
  next();
}

function handleLogoChange(event: Event) {
  const input = event.target as HTMLInputElement;
  draft.logoFileName = input.files?.[0]?.name ?? "";
  if (draft.logoFileName) {
    statusMessage.value = `${draft.logoFileName}: logo chỉ được giữ trong UI draft, chưa upload media.`;
  }
}

function isStepValid(step: number) {
  if (step === 0) {
    return (
      draft.displayName.trim() !== "" &&
      draft.clinicName.trim() !== "" &&
      draft.slug.trim() !== "" &&
      draft.specialty.trim() !== "" &&
      draft.ownerName.trim() !== "" &&
      draft.contactEmail.trim() !== "" &&
      draft.phoneNumber.trim() !== "" &&
      draft.addressLine.trim() !== ""
    );
  }

  if (step === 1) {
    return draft.moduleCodes.length > 0;
  }

  if (step === 3) {
    return draft.defaultDomainName.trim() !== "";
  }

  return true;
}

function next() {
  if (!isStepValid(activeStepIndex.value)) {
    return;
  }

  activeStepIndex.value = Math.min(activeStepIndex.value + 1, ownerOnboardingSteps.length - 1);
}

function back() {
  activeStepIndex.value = Math.max(activeStepIndex.value - 1, 0);
}

function focusConflictStep(fields: TenantConflictField[]) {
  if (fields.includes("slug") || fields.includes("contactEmail")) {
    activeStepIndex.value = 0;
    return;
  }

  if (fields.includes("defaultDomainName")) {
    activeStepIndex.value = 3;
  }
}

function requestedBy() {
  return "Owner Admin UI";
}

function operationReason(action: string) {
  return `${action} requested from Owner Admin onboarding wizard`;
}

async function queueOnboardingOperations(tenantId: string) {
  const operations = [];
  const requestedByValue = requestedBy();

  if (draft.selectedTemplateId.trim() !== "") {
    operations.push(ownerOnboardingClient.requestTemplateApply(tenantId, {
      templateId: draft.selectedTemplateId.trim(),
      reason: operationReason("Template apply"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.logoFileName.trim() !== "") {
    operations.push(ownerOnboardingClient.requestLogoUpload(tenantId, {
      logoFileName: draft.logoFileName.trim(),
      reason: operationReason("Logo metadata intake"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.customDomainName.trim() !== "") {
    operations.push(ownerOnboardingClient.requestCustomDomain(tenantId, {
      customDomainName: draft.customDomainName.trim(),
      reason: operationReason("Custom domain intake"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.contactEmail.trim() !== "") {
    operations.push(ownerOnboardingClient.requestAdminInvite(tenantId, {
      inviteEmail: draft.contactEmail.trim(),
      reason: operationReason("Clinic Admin invite"),
      requestedBy: requestedByValue
    }));
  }

  if (operations.length === 0) {
    return 0;
  }

  await Promise.all(operations);
  const operationList = await ownerOnboardingClient.listOnboardingOperations(tenantId);
  return operationList.items.length;
}

async function activateClinic() {
  submitting.value = true;
  conflict.value = undefined;
  error.value = null;
  statusMessage.value = "Đang tạo tenant và queue onboarding operation intents.";

  try {
    const tenant = await tenantClient.createTenant(buildTenantCreateRequest(draft));
    const operationCount = await queueOnboardingOperations(tenant.id);
    statusMessage.value = `${tenant.displayName} đã được tạo. Đã queue ${operationCount} onboarding operation intents.`;
    await router.push(`/clinics/${tenant.id}`);
  } catch (createError) {
    if (isApiConflictError(createError)) {
      const apiConflict = createError as ApiConflictError;
      conflict.value = apiConflict;
      focusConflictStep(apiConflict.fields);
      statusMessage.value = "Tenant API trả 409; dữ liệu wizard được giữ nguyên để Owner Admin chỉnh field trùng.";
      return;
    }

    error.value = createError instanceof Error ? createError.message : "Không kích hoạt hoặc queue onboarding được phòng khám.";
  } finally {
    submitting.value = false;
  }
}
</script>

<template>
  <main class="onboarding-page">
    <header class="onboarding-topbar">
      <RouterLink to="/clinics" class="brand-link">
        <span class="brand-mark">+</span>
        <strong>ClinicOS Owner</strong>
      </RouterLink>
      <div class="topbar-actions">
        <span class="progress-pill">{{ progressLabel }}</span>
        <RouterLink to="/clinics">
          <AppButton label="Thoát" variant="secondary" />
        </RouterLink>
      </div>
    </header>

    <section class="wizard-shell">
      <aside class="wizard-rail" aria-label="Onboarding steps">
        <p class="eyebrow">Clinic setup</p>
        <h1>Onboarding Wizard</h1>
        <p class="rail-copy">Thiết lập tenant mới trong 5 bước, chỉ persist các trường Tenant API hiện hỗ trợ.</p>

        <div class="stepper">
          <button
            v-for="(step, index) in ownerOnboardingSteps"
            :key="step.id"
            type="button"
            :data-active="activeStepIndex === index"
            :data-done="activeStepIndex > index"
            :aria-current="activeStepIndex === index ? 'step' : undefined"
            :aria-label="`${step.label}: bước ${index + 1} trên ${ownerOnboardingSteps.length}`"
            @click="activeStepIndex = index"
          >
            <span>{{ activeStepIndex > index ? "OK" : index + 1 }}</span>
            <strong>{{ step.label }}</strong>
            <small>{{ step.shortLabel }}</small>
          </button>
        </div>
      </aside>

      <section class="wizard-main" aria-live="polite">
        <div class="main-heading">
          <div>
            <p class="eyebrow">{{ progressLabel }}</p>
            <h2>{{ activeStep.label }}</h2>
          </div>
        <StatusPill label="API-backed onboarding" tone="success" />
        </div>

        <StatePanel v-if="error" title="Không kích hoạt được phòng khám" :description="error" tone="danger">
          <template #action>
            <AppButton label="Đóng" variant="secondary" @click="error = null" />
          </template>
        </StatePanel>

        <StatePanel
          v-if="conflict"
          title="Trùng dữ liệu tenant"
          :description="`Tenant API trả 409 cho field: ${conflict.fields.join(', ')}.`"
          tone="warning"
        />

        <section v-if="activeStep.id === 'clinic'" class="form-grid">
          <label :class="{ conflict: fieldHasConflict('slug') }">
            <span>Slug tenant</span>
            <input
              :value="draft.slug"
              required
              :aria-invalid="fieldHasConflict('slug')"
              @input="updateSlug(($event.target as HTMLInputElement).value)"
            />
          </label>
          <label>
            <span>Tên hiển thị</span>
            <input v-model="draft.displayName" required />
          </label>
          <label>
            <span>Tên phòng khám</span>
            <input v-model="draft.clinicName" required />
          </label>
          <label>
            <span>Chuyên khoa</span>
            <input v-model="draft.specialty" required />
          </label>
          <label>
            <span>Chủ sở hữu</span>
            <input v-model="draft.ownerName" required />
          </label>
          <label :class="{ conflict: fieldHasConflict('contactEmail') }">
            <span>Email liên hệ</span>
            <input v-model="draft.contactEmail" type="email" required :aria-invalid="fieldHasConflict('contactEmail')" />
          </label>
          <label>
            <span>Số điện thoại</span>
            <input v-model="draft.phoneNumber" required />
          </label>
          <label>
            <span>Logo upload</span>
            <input type="file" accept="image/png,image/jpeg,image/webp" @change="handleLogoChange" />
          </label>
          <label class="wide">
            <span>Địa chỉ</span>
            <input v-model="draft.addressLine" required />
          </label>
        </section>

        <section v-else-if="activeStep.id === 'plan'" class="plan-grid">
          <button
            v-for="plan in ownerOnboardingPlans"
            :key="plan.code"
            type="button"
            class="plan-card"
            :data-active="draft.planCode === plan.code"
            :aria-pressed="draft.planCode === plan.code"
            @click="setPlan(plan.code)"
          >
            <span>{{ plan.price }}</span>
            <strong>{{ plan.label }}</strong>
            <p>{{ plan.helper }}</p>
            <small>{{ plan.modules.map(formatModuleCode).join(" · ") }}</small>
          </button>
        </section>

        <section v-else-if="activeStep.id === 'template'" class="template-section">
          <div class="optional-row">
            <p>Template selection sẽ queue operation-intent; template-service apply side effect vẫn là worker/provider bước sau.</p>
            <AppButton label="Skip cấu hình" variant="secondary" @click="skipTemplateStep" />
          </div>
          <div class="template-grid">
            <button
              v-for="template in ownerOnboardingTemplates"
              :key="template.id"
              type="button"
              class="template-card"
              :data-active="draft.selectedTemplateId === template.id"
              :aria-pressed="draft.selectedTemplateId === template.id"
              @click="selectTemplate(template.id)"
            >
              <span class="preview-strip">{{ template.palette }}</span>
              <strong>{{ template.name }}</strong>
              <p>{{ template.specialty }}</p>
              <small>{{ template.sections }}</small>
            </button>
          </div>
        </section>

        <section v-else-if="activeStep.id === 'domain'" class="form-grid">
          <label :class="{ conflict: fieldHasConflict('defaultDomainName') }">
            <span>Auto subdomain</span>
            <input v-model="draft.defaultDomainName" required :aria-invalid="fieldHasConflict('defaultDomainName')" />
          </label>
          <label>
            <span>Custom domain tùy chọn</span>
            <input v-model="draft.customDomainName" placeholder="clinic.example.com" />
          </label>
          <div class="domain-note wide">
            <strong>Domain handoff</strong>
            <p>
              Submit gửi default subdomain vào Tenant API và queue custom-domain operation-intent nếu có. DNS verify và SSL order
              vẫn chờ worker/provider bước sau.
            </p>
            <AppButton label="Skip custom domain" variant="secondary" @click="skipCustomDomain" />
          </div>
        </section>

        <section v-else class="review-grid">
          <article>
            <span>Phòng khám</span>
            <strong>{{ draft.displayName }}</strong>
            <p>{{ draft.addressLine }}</p>
          </article>
          <article>
            <span>Gói</span>
            <PlanBadge :label="selectedPlan?.label ?? draft.planCode" :tone="draft.planCode === 'premium' ? 'warning' : 'info'" />
            <p>{{ draft.moduleCodes.map(formatModuleCode).join(", ") }}</p>
          </article>
          <article>
            <span>Template</span>
            <strong>{{ selectedTemplate?.name ?? "Bỏ qua template" }}</strong>
            <p>{{ draft.logoFileName || "Chưa upload logo" }}</p>
          </article>
          <article>
            <span>Domain</span>
            <strong>{{ draft.defaultDomainName }}</strong>
            <p>{{ draft.customDomainName || "Chưa cấu hình custom domain" }}</p>
          </article>
        </section>

        <p class="status-line" aria-live="polite">{{ statusMessage }}</p>

        <div class="wizard-actions">
          <AppButton label="Quay lại" variant="secondary" :disabled="!canGoBack" @click="back" />
          <AppButton
            v-if="activeStep.id !== 'review'"
            label="Tiếp tục"
            :disabled="!canGoNext"
            @click="next"
          />
          <AppButton
            v-else
            label="Kích hoạt phòng khám"
            :loading="submitting"
            :disabled="submitting"
            @click="activateClinic"
          />
        </div>
      </section>

      <aside class="summary-panel">
        <p class="eyebrow">Review live</p>
        <h2>{{ draft.displayName }}</h2>
        <p>{{ draft.specialty }} · {{ draft.ownerName }}</p>
        <PlanBadge :label="selectedPlan?.label ?? draft.planCode" :tone="draft.planCode === 'premium' ? 'warning' : 'info'" />
        <dl>
          <div>
            <dt>Domain</dt>
            <dd>{{ draft.defaultDomainName }}</dd>
          </div>
          <div>
            <dt>Template</dt>
            <dd>{{ selectedTemplate?.name ?? "Skipped" }}</dd>
          </div>
          <div>
            <dt>Modules</dt>
            <dd>{{ draft.moduleCodes.length }}</dd>
          </div>
        </dl>
      </aside>
    </section>
  </main>
</template>

<style scoped>
.onboarding-page {
  box-sizing: border-box;
  min-height: 100vh;
  display: grid;
  grid-template-rows: auto 1fr;
  background:
    linear-gradient(135deg, color-mix(in srgb, var(--color-brand-primary) 8%, transparent), transparent 38%),
    var(--color-surface-muted);
  color: var(--color-text-primary);
}

.onboarding-page *,
.onboarding-page *::before,
.onboarding-page *::after {
  box-sizing: border-box;
}

.onboarding-topbar,
.wizard-shell,
.main-heading,
.topbar-actions,
.brand-link,
.optional-row,
.wizard-actions {
  display: flex;
  align-items: center;
}

.onboarding-topbar {
  justify-content: space-between;
  gap: var(--space-4);
  border-bottom: 1px solid var(--color-border-subtle);
  padding: var(--space-4) var(--space-6);
  background: color-mix(in srgb, var(--color-surface-elevated) 94%, transparent);
}

.brand-link {
  gap: var(--space-2);
  color: var(--color-text-primary);
  text-decoration: none;
}

.brand-mark {
  width: 30px;
  height: 30px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: var(--color-brand-primary);
  color: var(--color-surface-elevated);
  font-weight: 900;
}

.topbar-actions {
  gap: var(--space-3);
}

.progress-pill {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-pill);
  padding: var(--space-2) var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 850;
}

.wizard-shell {
  align-items: stretch;
  gap: var(--space-5);
  width: min(1380px, 100%);
  margin: 0 auto;
  padding: var(--space-6);
}

.wizard-rail,
.wizard-main,
.summary-panel {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.wizard-rail {
  flex: 0 0 280px;
  padding: var(--space-5);
}

.wizard-main {
  flex: 1 1 auto;
  display: grid;
  align-content: start;
  gap: var(--space-5);
  padding: var(--space-5);
}

.summary-panel {
  flex: 0 0 300px;
  padding: var(--space-5);
}

.eyebrow,
.wizard-rail h1,
.wizard-rail p,
.main-heading h2,
.main-heading p,
.optional-row p,
.status-line,
.summary-panel h2,
.summary-panel p,
.review-grid p,
.domain-note p,
.plan-card p,
.template-card p {
  margin: 0;
}

.eyebrow {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.wizard-rail h1,
.summary-panel h2 {
  margin-top: var(--space-2);
  font-size: 24px;
  line-height: 32px;
}

.rail-copy,
.summary-panel p {
  margin-top: var(--space-2);
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.stepper {
  display: grid;
  gap: var(--space-3);
  margin-top: var(--space-5);
}

.stepper button {
  display: grid;
  grid-template-columns: 36px 1fr;
  gap: var(--space-2);
  align-items: center;
  min-height: 56px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-2);
  background: var(--color-surface-elevated);
  color: var(--color-text-secondary);
  cursor: pointer;
  text-align: left;
}

.stepper button[data-active="true"],
.stepper button[data-done="true"] {
  border-color: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
  color: var(--color-text-primary);
}

.stepper button span {
  grid-row: span 2;
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 900;
}

.stepper button[data-active="true"] span,
.stepper button[data-done="true"] span {
  background: var(--color-brand-primary);
  color: var(--color-surface-elevated);
}

.stepper strong {
  color: inherit;
}

.stepper small {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 750;
}

.main-heading {
  justify-content: space-between;
  gap: var(--space-3);
}

.main-heading h2 {
  margin-top: var(--space-1);
  font-size: 26px;
  line-height: 34px;
}

.form-grid,
.plan-grid,
.template-grid,
.review-grid {
  display: grid;
  gap: var(--space-3);
}

.form-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

label {
  display: grid;
  gap: var(--space-2);
}

label span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 850;
}

input {
  width: 100%;
  min-height: 42px;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: 0 var(--space-3);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font: inherit;
}

input[type="file"] {
  padding: 9px var(--space-3);
}

input:focus {
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 26%, transparent);
  outline-offset: 2px;
}

label.conflict input {
  border-color: var(--color-status-danger);
  background: color-mix(in srgb, var(--color-status-danger) 7%, var(--color-surface-elevated));
}

.wide {
  grid-column: 1 / -1;
}

.plan-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.plan-card,
.template-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  cursor: pointer;
  text-align: left;
  font: inherit;
}

.plan-card[data-active="true"],
.template-card[data-active="true"] {
  border-color: color-mix(in srgb, var(--color-brand-primary) 48%, var(--color-border-subtle));
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
  box-shadow: var(--shadow-elevation-1);
}

.plan-card span,
.preview-strip {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
}

.plan-card strong,
.template-card strong,
.review-grid strong {
  display: block;
  margin-top: var(--space-2);
  color: var(--color-text-primary);
  font-size: 18px;
}

.plan-card p,
.template-card p {
  margin-top: var(--space-2);
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.plan-card small,
.template-card small {
  display: block;
  margin-top: var(--space-3);
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 750;
}

.template-section {
  display: grid;
  gap: var(--space-4);
}

.optional-row {
  justify-content: space-between;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: var(--color-surface-muted);
  color: var(--color-text-secondary);
  font-size: 13px;
}

.template-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.preview-strip {
  display: block;
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background:
    linear-gradient(90deg, color-mix(in srgb, var(--color-brand-primary) 18%, transparent), transparent),
    var(--color-surface-muted);
}

.domain-note,
.review-grid article {
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4);
  background: var(--color-surface-muted);
}

.domain-note {
  display: grid;
  gap: var(--space-3);
}

.domain-note p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.review-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.review-grid span {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 850;
}

.review-grid p {
  margin-top: var(--space-2);
  overflow-wrap: anywhere;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.status-line {
  border-radius: var(--radius-input);
  padding: var(--space-3);
  background: color-mix(in srgb, var(--color-status-warning) 10%, var(--color-surface-muted));
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.wizard-actions {
  justify-content: flex-end;
  gap: var(--space-3);
}

.summary-panel dl {
  display: grid;
  gap: var(--space-3);
  margin: var(--space-5) 0 0;
}

.summary-panel div {
  border-top: 1px solid var(--color-border-subtle);
  padding-top: var(--space-3);
}

.summary-panel dt {
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 850;
}

.summary-panel dd {
  margin: var(--space-1) 0 0;
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
  font-weight: 800;
}

a {
  text-decoration: none;
}

@media (max-width: 1180px) {
  .wizard-shell {
    flex-wrap: wrap;
  }

  .wizard-rail,
  .summary-panel {
    flex: 1 1 100%;
  }

  .stepper {
    grid-template-columns: repeat(5, minmax(0, 1fr));
  }

  .stepper button {
    grid-template-columns: 1fr;
    justify-items: center;
    text-align: center;
  }
}

@media (max-width: 760px) {
  .onboarding-topbar,
  .topbar-actions,
  .main-heading,
  .optional-row,
  .wizard-actions {
    align-items: stretch;
    flex-direction: column;
  }

  .wizard-shell {
    padding: var(--space-4);
  }

  .form-grid,
  .plan-grid,
  .template-grid,
  .review-grid,
  .stepper {
    grid-template-columns: 1fr;
  }
}
</style>
