<script setup lang="ts">
// Wizard 4 bước cho luồng tạo phòng khám của Quản trị viên Nền tảng.
// Bước: 1) Thông tin phòng khám, 2) Gói & Tính năng, 3) Tên miền mặc định, 4) Xác nhận.
import type {
  ApiConflictError,
  TenantConflictField,
  TenantCreateRequest,
  TenantModuleCode,
  TenantPlanCode
} from "@clinic-saas/shared-types";
import { AppButton, AppCard, ModuleChips, PlanBadge } from "@clinic-saas/ui";
import { Check, Plus } from "lucide-vue-next";
import { computed, nextTick, reactive, ref, watch } from "vue";
import { formatModuleCode, formatPlanLabel } from "../services/labels";
import ConflictState from "./ConflictState.vue";

const props = defineProps<{
  /** Lỗi trùng dữ liệu do parent đẩy xuống để wizard hiển thị banner và highlight trường lỗi. */
  conflict?: ApiConflictError;
  /** Cờ submitting để khóa nút và tránh gửi lặp. */
  submitting?: boolean;
}>();

const emit = defineEmits<{
  submit: [payload: TenantCreateRequest];
}>();

const steps = ["Phòng khám", "Gói & Tính năng", "Tên miền", "Xác nhận"];
const activeStep = ref(0);

const moduleOptions: { label: string; value: TenantModuleCode }[] = [
  { label: formatModuleCode("website"), value: "website" },
  { label: formatModuleCode("booking"), value: "booking" },
  { label: formatModuleCode("catalog"), value: "catalog" },
  { label: formatModuleCode("payments"), value: "payments" },
  { label: formatModuleCode("reports"), value: "reports" },
  { label: formatModuleCode("notifications"), value: "notifications" }
];

const form = reactive<TenantCreateRequest>({
  slug: "mat-anh-sang",
  displayName: "Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
  clinicName: "Công ty TNHH Phòng Khám Chuyên Khoa Mắt Ánh Sáng",
  planCode: "growth",
  specialty: "Chuyên khoa Mắt",
  contactEmail: "lienhe@thucphamthuytrang.site",
  phoneNumber: "1900 8668",
  addressLine: "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh",
  defaultDomainName: "thucphamthuytrang.site",
  moduleCodes: ["website", "booking", "catalog"]
});

const slugInput = ref<HTMLInputElement | null>(null);
const domainInput = ref<HTMLInputElement | null>(null);
const emailInput = ref<HTMLInputElement | null>(null);

const fieldToStep: Record<TenantConflictField, number> = {
  slug: 0,
  contactEmail: 0,
  defaultDomainName: 2
};

const conflictFields = computed(() => props.conflict?.fields ?? []);

function planLabel(planCode: TenantPlanCode) {
  return formatPlanLabel(planCode);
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

function moduleChipItems(moduleCodes: TenantModuleCode[]) {
  return moduleCodes.map((moduleCode) => ({
    key: moduleCode,
    label: formatModuleCode(moduleCode),
    enabled: true,
    tone: "success" as const
  }));
}

function fieldHasConflict(field: keyof TenantCreateRequest) {
  return conflictFields.value.includes(field as TenantConflictField);
}

function focusFirstConflictField() {
  const firstField = props.conflict?.fields?.[0];
  if (!firstField) {
    return;
  }

  activeStep.value = fieldToStep[firstField] ?? 0;

  void nextTick(() => {
    if (firstField === "slug") {
      slugInput.value?.focus();
    } else if (firstField === "defaultDomainName") {
      domainInput.value?.focus();
    } else if (firstField === "contactEmail") {
      emailInput.value?.focus();
    }
  });
}

watch(
  () => props.conflict,
  (next) => {
    if (next) {
      focusFirstConflictField();
    }
  }
);

function setPlan(planCode: TenantPlanCode) {
  form.planCode = planCode;

  if (planCode === "starter") {
    form.moduleCodes = ["website"];
  }

  if (planCode === "growth") {
    form.moduleCodes = ["website", "booking", "catalog"];
  }

  if (planCode === "premium") {
    form.moduleCodes = ["website", "booking", "catalog", "payments", "reports", "notifications"];
  }
}

function toggleModule(moduleCode: TenantModuleCode) {
  if (form.moduleCodes.includes(moduleCode)) {
    form.moduleCodes = form.moduleCodes.filter((item) => item !== moduleCode);
    return;
  }

  form.moduleCodes = [...form.moduleCodes, moduleCode];
}

function isStepValid(step: number): boolean {
  if (step === 0) {
    return (
      form.displayName.trim() !== "" &&
      form.clinicName.trim() !== "" &&
      form.slug.trim() !== "" &&
      form.specialty.trim() !== "" &&
      form.contactEmail.trim() !== "" &&
      form.phoneNumber.trim() !== "" &&
      form.addressLine.trim() !== ""
    );
  }

  if (step === 1) {
    return form.moduleCodes.length >= 1;
  }

  if (step === 2) {
    return form.defaultDomainName.trim() !== "";
  }

  return true;
}

function next() {
  if (!isStepValid(activeStep.value)) {
    return;
  }
  activeStep.value = Math.min(activeStep.value + 1, steps.length - 1);
}

function back() {
  activeStep.value = Math.max(activeStep.value - 1, 0);
}

function submit() {
  emit("submit", { ...form, moduleCodes: [...form.moduleCodes] });
}
</script>

<template>
  <div class="wizard-grid">
    <AppCard>
      <div class="stepper">
        <button
          v-for="(step, index) in steps"
          :key="step"
          type="button"
          :class="{ active: activeStep === index, done: activeStep > index }"
          @click="activeStep = index"
        >
          <span class="step-number">
            <Check v-if="activeStep > index" :size="14" :stroke-width="2.5" aria-hidden="true" />
            <template v-else>{{ index + 1 }}</template>
          </span>
          <span class="step-label step-label--full">Bước {{ index + 1 }}: {{ step }}</span>
          <span class="step-label step-label--short">{{ step }}</span>
        </button>
      </div>

      <ConflictState v-if="conflict" class="conflict" :conflict="conflict" />

      <form class="wizard-form" @submit.prevent="submit">
        <section v-if="activeStep === 0" class="form-section">
          <label :class="{ conflict: fieldHasConflict('displayName') }">
            <span>Tên hiển thị</span>
            <input v-model="form.displayName" required />
          </label>
          <label>
            <span>Tên pháp lý phòng khám</span>
            <input v-model="form.clinicName" required />
          </label>
          <label :class="{ conflict: fieldHasConflict('slug') }">
            <span>Mã định danh phòng khám</span>
            <input ref="slugInput" v-model="form.slug" required />
          </label>
          <label>
            <span>Chuyên khoa</span>
            <input v-model="form.specialty" required />
          </label>
          <label :class="{ conflict: fieldHasConflict('contactEmail') }">
            <span>Email chủ sở hữu</span>
            <input ref="emailInput" v-model="form.contactEmail" type="email" required />
          </label>
          <label>
            <span>Số điện thoại</span>
            <input v-model="form.phoneNumber" required />
          </label>
          <label class="wide">
            <span>Địa chỉ</span>
            <input v-model="form.addressLine" required />
          </label>
        </section>

        <section v-else-if="activeStep === 1" class="form-section">
          <div class="plan-options">
            <button type="button" :class="{ selected: form.planCode === 'starter' }" @click="setPlan('starter')">
              <strong>{{ formatPlanLabel("starter") }}</strong>
              <span>Website giới thiệu phòng khám</span>
            </button>
            <button type="button" :class="{ selected: form.planCode === 'growth' }" @click="setPlan('growth')">
              <strong>{{ formatPlanLabel("growth") }}</strong>
              <span>Đặt lịch và danh mục dịch vụ</span>
            </button>
            <button type="button" :class="{ selected: form.planCode === 'premium' }" @click="setPlan('premium')">
              <strong>{{ formatPlanLabel("premium") }}</strong>
              <span>Thu ngân, báo cáo và thông báo</span>
            </button>
          </div>

          <div class="module-options">
            <button
              v-for="moduleItem in moduleOptions"
              :key="moduleItem.value"
              type="button"
              :class="{ selected: form.moduleCodes.includes(moduleItem.value) }"
              @click="toggleModule(moduleItem.value)"
            >
              <Check v-if="form.moduleCodes.includes(moduleItem.value)" :size="14" :stroke-width="2.4" aria-hidden="true" />
              <Plus v-else :size="14" :stroke-width="2.4" aria-hidden="true" />
              {{ moduleItem.label }}
            </button>
          </div>
        </section>

        <section v-else-if="activeStep === 2" class="form-section">
          <label :class="{ conflict: fieldHasConflict('defaultDomainName') }">
            <span>Tên miền mặc định</span>
            <input ref="domainInput" v-model="form.defaultDomainName" required />
          </label>
          <AppCard tone="muted" class="wide">
            <p class="note-title">Tự động cấu hình DNS và chứng chỉ SSL</p>
            <p class="note-copy">
              Hệ thống tên miền sẽ tự động xác minh bản ghi DNS và cấp chứng chỉ SSL ngay sau khi phòng khám được khởi tạo thành công.
            </p>
          </AppCard>
        </section>

        <section v-else class="preview-section">
          <div>
            <span>Phòng khám</span>
            <strong>{{ form.displayName }}</strong>
          </div>
          <div>
            <span>Gói dịch vụ</span>
            <PlanBadge :label="planLabel(form.planCode)" :tone="planTone(form.planCode)" />
          </div>
          <div>
            <span>Tên miền</span>
            <strong>{{ form.defaultDomainName }}</strong>
          </div>
          <div>
            <span>Tính năng</span>
            <ModuleChips :items="moduleChipItems(form.moduleCodes)" :total="moduleOptions.length" />
          </div>
        </section>

        <div class="wizard-actions">
          <AppButton v-if="activeStep > 0" label="Quay lại" variant="secondary" :disabled="submitting" @click="back" />
          <AppButton
            v-if="activeStep < steps.length - 1"
            label="Tiếp tục"
            variant="primary"
            :disabled="!isStepValid(activeStep) || submitting"
            @click="next"
          />
          <AppButton
            v-else
            label="Tạo phòng khám"
            type="submit"
            :loading="submitting"
            :disabled="submitting"
          />
        </div>
      </form>
    </AppCard>

    <AppCard class="side-preview">
      <p class="preview-eyebrow">Xem trước thiết lập</p>
      <h2>{{ form.displayName }}</h2>
      <p>Phòng khám {{ form.specialty }} đang đăng ký {{ planLabel(form.planCode) }}.</p>
      <PlanBadge :label="planLabel(form.planCode)" :tone="planTone(form.planCode)" />
      <div class="preview-domain">{{ form.defaultDomainName }}</div>
      <ModuleChips :items="moduleChipItems(form.moduleCodes)" :total="moduleOptions.length" />
    </AppCard>
  </div>
</template>

<style scoped>
.wizard-grid {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 340px;
  gap: var(--space-5);
  min-width: 0;
}

.wizard-grid > * {
  min-width: 0;
}

.wizard-grid > :deep(.app-card) {
  border-color: color-mix(in srgb, var(--color-border-subtle) 82%, var(--color-brand-primary));
}

.stepper {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: var(--radius-card);
  padding: var(--space-4) var(--space-5);
  background: color-mix(in srgb, var(--color-surface-muted) 52%, var(--color-surface-elevated));
}

.stepper button {
  position: relative;
  min-width: 0;
  min-height: 36px;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 0;
  background: transparent;
  color: var(--color-text-secondary);
  cursor: pointer;
  font: inherit;
  font-weight: 700;
  text-align: left;
}

.stepper button:not(:last-child)::after {
  content: "";
  position: absolute;
  right: 12px;
  left: 148px;
  top: 50%;
  height: 2px;
  background: var(--color-border-subtle);
}

.stepper button.done:not(:last-child)::after {
  background: var(--color-brand-primary);
}

.stepper button.active,
.stepper button.done {
  color: var(--color-text-primary);
}

.step-number {
  width: 28px;
  height: 28px;
  display: grid;
  place-items: center;
  flex: 0 0 auto;
  border-radius: 999px;
  background: var(--color-surface-muted);
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.stepper button.active .step-number,
.stepper button.done .step-number {
  background: var(--color-brand-primary);
  color: var(--color-surface-elevated);
}

.step-label {
  position: relative;
  z-index: 1;
  max-width: 132px;
  min-width: 0;
  padding-right: 10px;
}

.step-label--short {
  display: none;
}

.conflict {
  margin-top: 16px;
}

.wizard-form {
  display: grid;
  gap: 18px;
  margin-top: 20px;
}

.form-section {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

label {
  display: grid;
  gap: 6px;
}

label span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
}

input {
  box-sizing: border-box;
  width: 100%;
  min-height: 42px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 12px;
  background: #ffffff;
  color: var(--color-text-primary);
  font: inherit;
}

input:focus {
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
  outline: none;
}

label.conflict input {
  border-color: var(--color-status-danger);
  background: color-mix(in srgb, var(--color-status-danger) 6%, #ffffff);
}

.wide {
  grid-column: 1 / -1;
}

.plan-options,
.module-options {
  grid-column: 1 / -1;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 12px;
}

.module-options {
  display: flex;
  flex-wrap: wrap;
}

.plan-options button,
.module-options button {
  min-height: 74px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  padding: 12px;
  background: #ffffff;
  color: var(--color-text-primary);
  cursor: pointer;
  text-align: left;
  font: inherit;
  transition:
    border-color var(--motion-duration-xs) var(--motion-ease-standard),
    background var(--motion-duration-xs) var(--motion-ease-standard),
    transform var(--motion-duration-xs) var(--motion-ease-standard);
}

.module-options button {
  min-height: 34px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  border-radius: 999px;
  padding: 0 14px;
  text-align: center;
  font-size: 13px;
  font-weight: 600;
}

.plan-options button.selected,
.module-options button.selected {
  border-color: var(--color-brand-primary);
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-text-primary);
}

.module-options button.selected {
  color: var(--color-brand-primary-strong, #0f766e);
}

.plan-options button:hover,
.module-options button:hover,
.plan-options button:focus-visible,
.module-options button:focus-visible {
  border-color: color-mix(in srgb, var(--color-brand-primary) 42%, var(--color-border-subtle));
  outline: 2px solid color-mix(in srgb, var(--color-brand-primary) 18%, transparent);
  outline-offset: 2px;
  transform: translateY(-1px);
}

.plan-options strong,
.plan-options span {
  display: block;
}

.plan-options span {
  margin-top: 6px;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.note-title,
.note-copy,
.preview-section span,
.preview-eyebrow {
  margin: 0;
}

.note-title {
  color: var(--color-text-primary);
  font-weight: 700;
}

.note-copy {
  margin-top: 6px;
  color: var(--color-text-secondary);
}

.preview-section {
  display: grid;
  gap: 14px;
}

.preview-section span,
.preview-eyebrow {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
}

.preview-section strong {
  display: block;
  margin-top: 4px;
  overflow-wrap: anywhere;
  color: var(--color-text-primary);
}

.wizard-actions {
  display: flex;
  justify-content: flex-end;
  gap: 10px;
}

.side-preview {
  align-self: start;
  position: sticky;
  top: var(--space-5);
  border-color: color-mix(in srgb, var(--color-brand-accent) 34%, var(--color-border-subtle));
  background:
    linear-gradient(180deg, color-mix(in srgb, var(--color-brand-accent) 9%, var(--color-surface-elevated)), var(--color-surface-elevated));
}

.side-preview h2,
.side-preview p {
  margin: 0;
}

.side-preview h2 {
  margin-top: 8px;
}

.side-preview p {
  margin-top: 10px;
  color: var(--color-text-secondary);
}

.preview-domain {
  margin-top: 18px;
  border-radius: var(--radius-input);
  padding: 12px;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
  overflow-wrap: anywhere;
  font-family: var(--font-family-mono, ui-monospace, SFMono-Regular, Consolas, monospace);
  font-size: 13px;
  font-weight: 700;
}

@media (max-width: 1080px) {
  .wizard-grid {
    grid-template-columns: 1fr;
  }

  .side-preview {
    position: static;
  }
}

@media (max-width: 720px) {
  .form-section,
  .plan-options {
    grid-template-columns: 1fr;
  }

  .stepper {
    grid-template-columns: repeat(4, minmax(0, 1fr));
    gap: var(--space-2);
    padding: var(--space-3);
  }

  .stepper button {
    min-height: 58px;
    flex-direction: column;
    justify-content: center;
    gap: var(--space-1);
    text-align: center;
  }

  .step-label {
    max-width: none;
    padding-right: 0;
    font-size: 10px;
    line-height: 12px;
  }

  .step-label--full {
    display: none;
  }

  .step-label--short {
    display: block;
  }

  .stepper button:not(:last-child)::after {
    display: none;
  }

  .wizard-form {
    gap: var(--space-4);
    margin-top: var(--space-4);
  }

  .plan-options button {
    min-height: 64px;
  }

  .module-options button {
    min-height: 36px;
    padding: 0 var(--space-3);
    font-size: 12px;
  }

  .wizard-actions {
    flex-direction: column;
  }

  .wizard-actions :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
