<script setup lang="ts">
// Quy trình khởi tạo phòng khám mới toàn màn hình gồm 5 bước, luôn giữ nút quay lại và breadcrumb rõ ràng.
import { isApiConflictError } from "@clinic-saas/api-client";
import type { ApiConflictError, TenantConflictField, TenantPlanCode } from "@clinic-saas/shared-types";
import { AppButton, PlanBadge, StatePanel, StatusPill } from "@clinic-saas/ui";
import {
  ArrowLeft,
  Building2,
  Check,
  ChevronRight,
  HeartPulse,
  ImagePlus,
  Sparkles,
  Trash2
} from "lucide-vue-next";
import { computed, onBeforeUnmount, reactive, ref } from "vue";
import { useRouter } from "vue-router";
import {
  buildTenantCreateRequest,
  createOwnerOnboardingDraft,
  createSampleOwnerOnboardingDraft,
  modulesForPlan,
  ownerOnboardingPlans,
  ownerOnboardingSteps,
  ownerOnboardingTemplates,
  syncDomainFromSlug
} from "../components/ownerOnboardingWizardModel";
import { formatFriendlyApiError, formatModuleCode, formatPlanLabel } from "../services/labels";
import { ownerOnboardingClient } from "../services/ownerOnboardingClient";
import { tenantClient } from "../services/tenantClient";

const router = useRouter();
const draft = reactive(createOwnerOnboardingDraft());
const activeStepIndex = ref(0);
const submitting = ref(false);
const conflict = ref<ApiConflictError | undefined>();
const error = ref<string | null>(null);
const logoInputRef = ref<HTMLInputElement | null>(null);
const logoPreviewUrl = ref<string | null>(null);
const logoPreviewError = ref(false);
const statusMessage = ref(
  "Hoàn tất 5 bước thiết lập để khởi tạo phòng khám mới, cấp tên miền phụ và gửi thư mời quản trị viên."
);

const activeStep = computed(() => ownerOnboardingSteps[activeStepIndex.value]);
const selectedPlan = computed(() => ownerOnboardingPlans.find((plan) => plan.code === draft.planCode));
const selectedTemplate = computed(() => ownerOnboardingTemplates.find((template) => template.id === draft.selectedTemplateId));
const conflictFields = computed(() => conflict.value?.fields ?? []);
const shortStepLabel = computed(() => `Bước ${activeStepIndex.value + 1}/${ownerOnboardingSteps.length}`);
const progressLabel = computed(() => `${shortStepLabel.value} · ${activeStep.value.label}`);
const canGoBack = computed(() => activeStepIndex.value > 0 && !submitting.value);
const canGoNext = computed(() => isStepValid(activeStepIndex.value) && !submitting.value);

const conflictFieldLabels: Record<TenantConflictField, string> = {
  slug: "Mã định danh",
  contactEmail: "Email liên hệ",
  defaultDomainName: "Tên miền phụ mặc định"
};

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

function fillSampleData() {
  const sample = createSampleOwnerOnboardingDraft();
  Object.assign(draft, sample);
  conflict.value = undefined;
  error.value = null;
  statusMessage.value = "Đã điền sẵn dữ liệu mẫu phòng khám. Bạn có thể chỉnh sửa lại bất kỳ trường nào trước khi tiếp tục.";
}

function skipTemplateStep() {
  draft.selectedTemplateId = "";
  statusMessage.value = "Đã bỏ qua bước chọn mẫu: phòng khám sẽ bắt đầu với khung trang trống và có thể đổi mẫu bất cứ lúc nào.";
  next();
}

function skipCustomDomain() {
  draft.customDomainName = "";
  statusMessage.value = "Đã bỏ qua tên miền riêng: phòng khám sẽ sử dụng tên miền phụ mặc định trước.";
  next();
}

function triggerLogoPicker() {
  logoInputRef.value?.click();
}

function clearLogo() {
  if (logoPreviewUrl.value) {
    URL.revokeObjectURL(logoPreviewUrl.value);
    logoPreviewUrl.value = null;
  }
  logoPreviewError.value = false;
  draft.logoFileName = "";
  if (logoInputRef.value) {
    logoInputRef.value.value = "";
  }
}

function handleLogoChange(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  if (!file) {
    return;
  }

  if (logoPreviewUrl.value) {
    URL.revokeObjectURL(logoPreviewUrl.value);
  }

  logoPreviewError.value = false;
  logoPreviewUrl.value = URL.createObjectURL(file);
  draft.logoFileName = file.name;
  statusMessage.value = `Đã chọn tệp logo ${draft.logoFileName} cho hồ sơ khởi tạo phòng khám.`;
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
  return "Quản trị viên Nền tảng";
}

function operationReason(action: string) {
  return `Yêu cầu ${action} từ trình khởi tạo phòng khám mới`;
}

async function queueOnboardingOperations(tenantId: string) {
  const operations = [];
  const requestedByValue = requestedBy();

  if (draft.selectedTemplateId.trim() !== "") {
    operations.push(ownerOnboardingClient.requestTemplateApply(tenantId, {
      templateId: draft.selectedTemplateId.trim(),
      reason: operationReason("áp dụng mẫu giao diện"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.logoFileName.trim() !== "") {
    operations.push(ownerOnboardingClient.requestLogoUpload(tenantId, {
      logoFileName: draft.logoFileName.trim(),
      reason: operationReason("tiếp nhận logo phòng khám"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.customDomainName.trim() !== "") {
    operations.push(ownerOnboardingClient.requestCustomDomain(tenantId, {
      customDomainName: draft.customDomainName.trim(),
      reason: operationReason("cấu hình tên miền riêng"),
      requestedBy: requestedByValue
    }));
  }

  if (draft.contactEmail.trim() !== "") {
    operations.push(ownerOnboardingClient.requestAdminInvite(tenantId, {
      inviteEmail: draft.contactEmail.trim(),
      reason: operationReason("gửi thư mời quản trị viên phòng khám"),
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
  statusMessage.value = "Đang khởi tạo hồ sơ phòng khám và xếp lịch thiết lập tự động...";

  try {
    const tenant = await tenantClient.createTenant(buildTenantCreateRequest(draft));
    const operationCount = await queueOnboardingOperations(tenant.id);
    statusMessage.value = `Đã khởi tạo ${tenant.displayName} thành công cùng ${operationCount} tác vụ thiết lập ban đầu.`;
    await router.push(`/clinics/${tenant.id}`);
  } catch (createError) {
    if (isApiConflictError(createError)) {
      const apiConflict = createError as ApiConflictError;
      conflict.value = apiConflict;
      focusConflictStep(apiConflict.fields);
      statusMessage.value = "Thông tin bị trùng với phòng khám khác; dữ liệu đã nhập vẫn được giữ nguyên để bạn điều chỉnh.";
      return;
    }

    error.value = formatFriendlyApiError(createError, "Không thể kích hoạt phòng khám mới. Vui lòng thử lại.");
  } finally {
    submitting.value = false;
  }
}

onBeforeUnmount(() => {
  if (logoPreviewUrl.value) {
    URL.revokeObjectURL(logoPreviewUrl.value);
  }
});
</script>

<template>
  <main class="onboarding-page">
    <header class="onboarding-topbar">
      <div class="topbar-left">
        <RouterLink to="/clinics" class="back-link">
          <span class="back-btn-desktop">
            <AppButton label="Quay lại Danh sách phòng khám" variant="secondary" size="sm">
              <template #icon>
                <ArrowLeft :size="15" :stroke-width="2" />
              </template>
            </AppButton>
          </span>
          <span class="back-btn-mobile">
            <AppButton label="Phòng khám" variant="secondary" size="sm">
              <template #icon>
                <ArrowLeft :size="15" :stroke-width="2" />
              </template>
            </AppButton>
          </span>
        </RouterLink>

        <nav class="topbar-breadcrumb" aria-label="Đường dẫn điều hướng">
          <RouterLink to="/dashboard">Quản trị Nền tảng</RouterLink>
          <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
          <RouterLink to="/clinics">Phòng khám</RouterLink>
          <ChevronRight :size="14" :stroke-width="2" aria-hidden="true" />
          <span aria-current="page">Tạo phòng khám mới</span>
        </nav>
      </div>

      <div class="topbar-actions">
        <RouterLink to="/dashboard" class="brand-link" aria-label="ClinicOS Quản trị Nền tảng">
          <span class="brand-mark" aria-hidden="true">
            <HeartPulse :size="16" :stroke-width="2.2" />
          </span>
          <strong>ClinicOS</strong>
        </RouterLink>
        <span class="progress-pill progress-pill--desktop">{{ progressLabel }}</span>
        <span class="progress-pill progress-pill--mobile">{{ shortStepLabel }}</span>
      </div>
    </header>

    <section class="wizard-shell">
      <!-- Mobile Stepper gọn nhẹ (<= 768px) để ô nhập liệu hiện ngay màn hình đầu tiên -->
      <div class="mobile-stepper-bar" aria-label="Tiến độ các bước khởi tạo">
        <div class="mobile-stepper-head">
          <span class="mobile-stepper-title">{{ progressLabel }}</span>
        </div>
        <div class="mobile-stepper-dots" role="tablist">
          <button
            v-for="(step, index) in ownerOnboardingSteps"
            :key="step.id"
            type="button"
            class="mobile-step-dot"
            :data-active="activeStepIndex === index"
            :data-done="activeStepIndex > index"
            :aria-label="`Bước ${index + 1}: ${step.label}`"
            :aria-current="activeStepIndex === index ? 'step' : undefined"
            @click="activeStepIndex = index"
          >
            <Check v-if="activeStepIndex > index" :size="13" :stroke-width="2.5" aria-hidden="true" />
            <template v-else>{{ index + 1 }}</template>
          </button>
        </div>
      </div>

      <!-- Desktop Stepper Rail -->
      <aside class="wizard-rail" aria-label="Các bước khởi tạo phòng khám">
        <p class="eyebrow">Khởi tạo cơ sở y tế</p>
        <h1>Thiết lập phòng khám mới — 5 bước</h1>
        <p class="rail-copy">Điền thông tin cơ sở, chọn gói dịch vụ, mẫu giao diện và tên miền để sẵn sàng vận hành.</p>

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
            <span class="step-badge">
              <Check v-if="activeStepIndex > index" :size="16" :stroke-width="2.4" aria-hidden="true" />
              <template v-else>{{ index + 1 }}</template>
            </span>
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
          <div class="main-heading-right">
            <AppButton
              v-if="activeStep.id === 'clinic'"
              label="Điền thử dữ liệu mẫu"
              variant="secondary"
              size="sm"
              @click="fillSampleData"
            >
              <template #icon>
                <Sparkles :size="14" :stroke-width="2" />
              </template>
            </AppButton>
            <StatusPill label="Tự động đồng bộ" tone="success" />
          </div>
        </div>

        <StatePanel v-if="error" title="Không thể kích hoạt phòng khám" :description="error" tone="danger">
          <template #action>
            <AppButton label="Đóng" variant="secondary" @click="error = null" />
          </template>
        </StatePanel>

        <StatePanel
          v-if="conflict"
          title="Thông tin phòng khám bị trùng"
          :description="`Các trường sau đã tồn tại trên hệ thống: ${conflict.fields.map((field) => conflictFieldLabels[field] ?? field).join(', ')}.`"
          tone="warning"
        />

        <!-- BƯỚC 1: THÔNG TIN PHÒNG KHÁM -->
        <section v-if="activeStep.id === 'clinic'" class="form-grid">
          <label :class="{ conflict: fieldHasConflict('slug') }">
            <span>Mã định danh (đường dẫn) *</span>
            <input
              :value="draft.slug"
              placeholder="vd: mat-anh-sang"
              required
              :aria-invalid="fieldHasConflict('slug')"
              @input="updateSlug(($event.target as HTMLInputElement).value)"
            />
          </label>
          <label>
            <span>Tên hiển thị *</span>
            <input v-model="draft.displayName" placeholder="vd: Phòng Khám Chuyên Khoa Mắt Ánh Sáng" required />
          </label>
          <label>
            <span>Tên pháp lý phòng khám *</span>
            <input v-model="draft.clinicName" placeholder="vd: Công ty TNHH PK Chuyên Khoa Mắt Ánh Sáng" required />
          </label>
          <label>
            <span>Chuyên khoa chính *</span>
            <input v-model="draft.specialty" placeholder="vd: Chuyên khoa Mắt, Khúc xạ, Phẫu thuật Phaco..." required />
          </label>
          <label>
            <span>Người đại diện / Chủ phòng khám *</span>
            <input v-model="draft.ownerName" placeholder="vd: BS. CKII Nguyễn Minh Quang" required />
          </label>
          <label :class="{ conflict: fieldHasConflict('contactEmail') }">
            <span>Email quản trị liên hệ *</span>
            <input
              v-model="draft.contactEmail"
              type="email"
              placeholder="vd: lienhe@thucphamthuytrang.site"
              required
              :aria-invalid="fieldHasConflict('contactEmail')"
            />
          </label>
          <label>
            <span>Số điện thoại *</span>
            <input v-model="draft.phoneNumber" placeholder="vd: 1900 8668" required />
          </label>

          <!-- Khối tải logo tiếng Việt tùy biến — không dùng native file input hiển thị ra UI -->
          <div class="logo-field">
            <span class="field-label">Logo phòng khám (tùy chọn)</span>
            <input
              ref="logoInputRef"
              type="file"
              class="hidden-file-input"
              accept="image/png,image/jpeg,image/webp"
              @change="handleLogoChange"
            />

            <div v-if="draft.logoFileName" class="logo-preview-card">
              <div class="logo-thumb">
                <img
                  v-if="logoPreviewUrl && !logoPreviewError"
                  :src="logoPreviewUrl"
                  alt="Xem trước logo phòng khám"
                  @error="logoPreviewError = true"
                />
                <Building2 v-else :size="20" :stroke-width="1.8" aria-hidden="true" />
              </div>
              <div class="logo-meta">
                <strong>{{ draft.logoFileName }}</strong>
                <small>Sẵn sàng tải lên khi kích hoạt</small>
              </div>
              <div class="logo-actions">
                <button type="button" class="logo-action-btn" @click="triggerLogoPicker">Đổi ảnh</button>
                <button type="button" class="logo-action-btn logo-action-btn--danger" aria-label="Xóa logo" @click="clearLogo">
                  <Trash2 :size="14" :stroke-width="2" aria-hidden="true" />
                  <span>Xóa</span>
                </button>
              </div>
            </div>

            <button v-else type="button" class="logo-upload-trigger" @click="triggerLogoPicker">
              <span class="logo-upload-icon" aria-hidden="true">
                <ImagePlus :size="18" :stroke-width="2" />
              </span>
              <span class="logo-upload-copy">
                <strong>Tải logo phòng khám</strong>
                <small>Định dạng PNG, JPG hoặc WebP</small>
              </span>
            </button>
          </div>

          <label class="wide">
            <span>Địa chỉ phòng khám *</span>
            <input
              v-model="draft.addressLine"
              placeholder="vd: 268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
              required
            />
          </label>
        </section>

        <!-- BƯỚC 2: CHỌN GÓI DỊCH VỤ -->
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

        <!-- BƯỚC 3: CHỌN MẪU GIAO DIỆN -->
        <section v-else-if="activeStep.id === 'template'" class="template-section">
          <div class="optional-row">
            <p>Chọn trước một mẫu giao diện theo chuyên khoa hoặc bỏ qua để phòng khám tự thiết kế sau.</p>
            <AppButton label="Bỏ qua bước này" variant="secondary" @click="skipTemplateStep" />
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

        <!-- BƯỚC 4: CẤU HÌNH TÊN MIỀN -->
        <section v-else-if="activeStep.id === 'domain'" class="form-grid">
          <label :class="{ conflict: fieldHasConflict('defaultDomainName') }">
            <span>Tên miền phụ mặc định *</span>
            <input
              v-model="draft.defaultDomainName"
              placeholder="vd: mat-anh-sang.clinicos.vn"
              required
              :aria-invalid="fieldHasConflict('defaultDomainName')"
            />
          </label>
          <label>
            <span>Tên miền riêng (tùy chọn)</span>
            <input v-model="draft.customDomainName" placeholder="vd: thucphamthuytrang.site" />
          </label>
          <div class="domain-note wide">
            <strong>Hướng dẫn cấu hình tên miền</strong>
            <p>
              Hệ thống sẽ kích hoạt ngay tên miền phụ mặc định. Nếu bạn nhập thêm tên miền riêng, yêu cầu xác minh bản ghi DNS
              và cấp chứng chỉ SSL sẽ được theo dõi tại mục Tên miền &amp; SSL.
            </p>
            <AppButton label="Bỏ qua tên miền riêng" variant="secondary" @click="skipCustomDomain" />
          </div>
        </section>

        <!-- BƯỚC 5: XÁC NHẬN & KÍCH HOẠT -->
        <section v-else class="review-grid">
          <article>
            <span>Phòng khám</span>
            <strong>{{ draft.displayName || "Chưa nhập tên hiển thị" }}</strong>
            <p>{{ draft.addressLine || "Chưa nhập địa chỉ" }}</p>
          </article>
          <article>
            <span>Gói dịch vụ</span>
            <PlanBadge
              :label="selectedPlan?.label ?? formatPlanLabel(draft.planCode)"
              :tone="draft.planCode === 'premium' ? 'warning' : 'info'"
            />
            <p>{{ draft.moduleCodes.map(formatModuleCode).join(", ") }}</p>
          </article>
          <article>
            <span>Mẫu giao diện</span>
            <strong>{{ selectedTemplate?.name ?? "Chưa chọn mẫu" }}</strong>
            <p>{{ draft.logoFileName || "Chưa tải lên logo" }}</p>
          </article>
          <article>
            <span>Tên miền</span>
            <strong>{{ draft.defaultDomainName || "Chưa thiết lập tên miền phụ" }}</strong>
            <p>{{ draft.customDomainName || "Chưa đăng ký tên miền riêng" }}</p>
          </article>
        </section>

        <p class="status-line" aria-live="polite">{{ statusMessage }}</p>

        <div class="wizard-actions">
          <AppButton
            v-if="activeStepIndex > 0"
            label="Quay lại bước trước"
            variant="secondary"
            :disabled="!canGoBack"
            @click="back"
          />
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
        <p class="eyebrow">Tóm tắt thiết lập</p>
        <h2>{{ draft.displayName || "Phòng khám mới" }}</h2>
        <p>
          {{ draft.specialty || "Chưa chọn chuyên khoa" }}
          <template v-if="draft.ownerName"> · {{ draft.ownerName }}</template>
        </p>
        <div class="summary-plan">
          <PlanBadge
            :label="selectedPlan?.label ?? formatPlanLabel(draft.planCode)"
            :tone="draft.planCode === 'premium' ? 'warning' : 'info'"
          />
        </div>
        <dl>
          <div>
            <dt>Tên miền chính</dt>
            <dd>{{ draft.defaultDomainName || "Tự động tạo theo mã định danh" }}</dd>
          </div>
          <div>
            <dt>Mẫu giao diện</dt>
            <dd>{{ selectedTemplate?.name ?? "Đã bỏ qua" }}</dd>
          </div>
          <div>
            <dt>Số tính năng bật</dt>
            <dd class="tabular-num">{{ draft.moduleCodes.length }} tính năng</dd>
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
  max-width: 100vw;
  overflow-x: clip;
  display: grid;
  grid-template-rows: auto 1fr;
  background:
    linear-gradient(135deg, rgba(13, 148, 136, 0.08), transparent 42%),
    var(--color-surface-page, #f8fafc);
  color: var(--color-text-primary);
}

.onboarding-page *,
.onboarding-page *::before,
.onboarding-page *::after {
  box-sizing: border-box;
}

.hidden-file-input {
  display: none !important;
}

.onboarding-topbar,
.topbar-left,
.topbar-breadcrumb,
.wizard-shell,
.main-heading,
.main-heading-right,
.topbar-actions,
.brand-link,
.optional-row,
.wizard-actions {
  display: flex;
  align-items: center;
}

.onboarding-topbar {
  justify-content: space-between;
  flex-wrap: wrap;
  gap: var(--space-3);
  border-bottom: 1px solid var(--color-border-subtle, #e2e8f0);
  padding: var(--space-3) var(--space-6);
  background: var(--color-surface-elevated, #ffffff);
}

.topbar-left {
  flex-wrap: wrap;
  gap: var(--space-4);
  min-width: 0;
}

.back-link {
  text-decoration: none;
  flex-shrink: 0;
}

.back-btn-mobile,
.progress-pill--mobile,
.mobile-stepper-bar {
  display: none;
}

.topbar-breadcrumb {
  gap: 6px;
  font-size: 13px;
  font-weight: 600;
  color: var(--color-text-muted);
}

.topbar-breadcrumb a {
  color: var(--color-brand-primary);
  text-decoration: none;
}

.topbar-breadcrumb a:hover {
  text-decoration: underline;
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
  background: linear-gradient(135deg, #0d9488, #0f766e);
  color: #ffffff;
}

.topbar-actions {
  gap: var(--space-3);
  flex-shrink: 0;
}

.progress-pill {
  border: 1px solid rgba(13, 148, 136, 0.25);
  border-radius: var(--radius-pill, 999px);
  padding: 6px 12px;
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.wizard-shell {
  align-items: stretch;
  gap: var(--space-5);
  width: min(1380px, 100%);
  min-width: 0;
  margin: 0 auto;
  padding: var(--space-6);
}

.wizard-rail,
.wizard-main,
.summary-panel {
  min-width: 0;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-card, 16px);
  background: var(--color-surface-elevated, #ffffff);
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
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 12px;
  font-weight: 700;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.wizard-rail h1,
.summary-panel h2 {
  margin-top: var(--space-2);
  font-size: 20px;
  font-weight: 700;
  line-height: 28px;
}

.rail-copy,
.summary-panel p {
  margin-top: var(--space-2);
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.summary-plan {
  margin-top: var(--space-3);
}

.stepper {
  display: grid;
  gap: var(--space-3);
  margin-top: var(--space-5);
}

.stepper button {
  display: grid;
  grid-template-columns: 36px 1fr;
  gap: 2px var(--space-3);
  align-items: center;
  min-height: 56px;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-input, 10px);
  padding: var(--space-2) var(--space-3);
  background: var(--color-surface-elevated, #ffffff);
  color: var(--color-text-secondary);
  cursor: pointer;
  text-align: left;
  font: inherit;
  transition: border-color 150ms ease, background 150ms ease;
}

.stepper button[data-active="true"],
.stepper button[data-done="true"] {
  border-color: rgba(13, 148, 136, 0.45);
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-text-primary);
}

.step-badge {
  grid-row: span 2;
  width: 34px;
  height: 34px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill, 999px);
  background: var(--color-surface-muted, #f1f5f9);
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.stepper button[data-active="true"] .step-badge,
.stepper button[data-done="true"] .step-badge {
  background: var(--color-brand-primary, #0d9488);
  color: #ffffff;
}

.stepper strong {
  color: inherit;
  font-size: 13px;
  font-weight: 700;
}

.stepper small {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 600;
}

.main-heading {
  justify-content: space-between;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.main-heading-right {
  gap: var(--space-2);
  flex-wrap: wrap;
}

.main-heading h2 {
  margin-top: var(--space-1);
  font-size: 22px;
  font-weight: 700;
  line-height: 30px;
}

.form-grid,
.plan-grid,
.template-grid,
.review-grid {
  display: grid;
  gap: var(--space-4);
}

.form-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

label,
.logo-field {
  display: grid;
  gap: 6px;
  align-content: start;
  min-width: 0;
}

label span,
.field-label {
  color: var(--color-text-secondary, #475569);
  font-size: 12px;
  font-weight: 700;
}

input {
  width: 100%;
  min-height: 42px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 0 var(--space-3);
  background: #ffffff;
  color: var(--color-text-primary, #0f172a);
  font: inherit;
  font-size: 14px;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

input::placeholder {
  color: #94a3b8;
}

input:focus {
  border-color: var(--color-brand-primary, #0d9488);
  box-shadow: var(--shadow-focus-ring, 0 0 0 3px rgba(13, 148, 136, 0.22));
  outline: none;
}

label.conflict input {
  border-color: var(--color-status-danger, #dc2626);
  background: color-mix(in srgb, var(--color-status-danger) 6%, #ffffff);
}

.logo-upload-trigger {
  min-height: 42px;
  width: 100%;
  display: flex;
  align-items: center;
  gap: 10px;
  border: 1px dashed var(--color-input-border, #cbd5e1);
  border-radius: var(--radius-input, 10px);
  padding: 6px 12px;
  background: #ffffff;
  color: var(--color-text-primary);
  cursor: pointer;
  text-align: left;
  font: inherit;
  transition: border-color 150ms ease, background 150ms ease;
}

.logo-upload-trigger:hover {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.logo-upload-icon {
  width: 30px;
  height: 30px;
  border-radius: 8px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  background: var(--color-surface-teal-soft, #ccfbf1);
  color: var(--color-brand-primary-strong, #0f766e);
}

.logo-upload-copy {
  display: grid;
  line-height: 1.25;
}

.logo-upload-copy strong {
  font-size: 13px;
  font-weight: 600;
  color: var(--color-brand-primary-strong, #0f766e);
}

.logo-upload-copy small {
  font-size: 11px;
  color: var(--color-text-muted);
}

.logo-preview-card {
  display: flex;
  align-items: center;
  gap: 10px;
  min-height: 42px;
  border: 1px solid rgba(13, 148, 136, 0.35);
  border-radius: var(--radius-input, 10px);
  padding: 6px 10px;
  background: var(--color-surface-hero-mint, #f0fdfa);
}

.logo-thumb {
  width: 34px;
  height: 34px;
  border-radius: 8px;
  overflow: hidden;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  background: #ffffff;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  color: var(--color-brand-primary-strong, #0f766e);
}

.logo-thumb img {
  width: 100%;
  height: 100%;
  object-fit: cover;
}

.logo-meta {
  flex: 1 1 auto;
  min-width: 0;
  display: grid;
}

.logo-meta strong {
  font-size: 12px;
  font-weight: 700;
  color: var(--color-text-primary);
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}

.logo-meta small {
  font-size: 11px;
  color: var(--color-text-muted);
}

.logo-actions {
  display: flex;
  align-items: center;
  gap: 6px;
  flex-shrink: 0;
}

.logo-action-btn {
  min-height: 28px;
  display: inline-flex;
  align-items: center;
  gap: 4px;
  border: 1px solid var(--color-input-border, #cbd5e1);
  border-radius: 7px;
  padding: 0 8px;
  background: #ffffff;
  color: var(--color-text-primary);
  font: inherit;
  font-size: 11px;
  font-weight: 600;
  cursor: pointer;
}

.logo-action-btn:hover {
  border-color: var(--color-brand-primary, #0d9488);
  color: var(--color-brand-primary-strong, #0f766e);
}

.logo-action-btn--danger:hover {
  border-color: var(--color-status-danger, #dc2626);
  color: var(--color-status-danger, #dc2626);
}

.wide {
  grid-column: 1 / -1;
}

.plan-grid,
.template-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.plan-card,
.template-card {
  min-width: 0;
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-card, 14px);
  padding: var(--space-4);
  background: var(--color-surface-elevated, #ffffff);
  color: var(--color-text-primary);
  cursor: pointer;
  text-align: left;
  font: inherit;
  transition: border-color 150ms ease, background 150ms ease, box-shadow 150ms ease;
}

.plan-card[data-active="true"],
.template-card[data-active="true"] {
  border-color: var(--color-brand-primary, #0d9488);
  background: var(--color-surface-hero-mint, #f0fdfa);
  box-shadow: var(--shadow-elevation-1);
}

.plan-card span,
.preview-strip {
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 13px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.plan-card strong,
.template-card strong,
.review-grid strong {
  display: block;
  margin-top: var(--space-2);
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 700;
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
  font-weight: 600;
}

.template-section {
  display: grid;
  gap: var(--space-4);
}

.optional-row {
  justify-content: space-between;
  flex-wrap: wrap;
  gap: var(--space-3);
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-input, 10px);
  padding: var(--space-3);
  background: var(--color-surface-page, #f8fafc);
  color: var(--color-text-secondary);
  font-size: 13px;
}

.preview-strip {
  display: block;
  border-radius: var(--radius-input, 10px);
  padding: var(--space-2) var(--space-3);
  background: var(--color-surface-teal-soft, #ccfbf1);
}

.domain-note,
.review-grid article {
  border: 1px solid var(--color-border-subtle, #e2e8f0);
  border-radius: var(--radius-card, 14px);
  padding: var(--space-4);
  background: var(--color-surface-page, #f8fafc);
}

.domain-note {
  display: grid;
  gap: var(--space-3);
  justify-items: start;
}

.domain-note p {
  color: var(--color-text-secondary);
  font-size: 13px;
  line-height: 20px;
}

.review-grid {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.review-grid article span {
  font-size: 11px;
  font-weight: 700;
  color: var(--color-text-muted);
  text-transform: uppercase;
}

.review-grid article p {
  margin-top: 6px;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.status-line {
  border-radius: var(--radius-input, 10px);
  padding: var(--space-3);
  background: var(--color-surface-hero-mint, #f0fdfa);
  color: var(--color-brand-primary-strong, #0f766e);
  font-size: 13px;
  font-weight: 600;
}

.wizard-actions {
  justify-content: flex-end;
  gap: var(--space-3);
  flex-wrap: wrap;
}

.summary-panel dl {
  display: grid;
  gap: var(--space-3);
  margin: var(--space-4) 0 0;
  border-top: 1px solid var(--color-border-subtle, #e2e8f0);
  padding-top: var(--space-4);
}

.summary-panel dt {
  color: var(--color-text-muted);
  font-size: 11px;
  font-weight: 700;
  text-transform: uppercase;
}

.summary-panel dd {
  margin: 4px 0 0;
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 700;
  overflow-wrap: anywhere;
}

.tabular-num {
  font-variant-numeric: tabular-nums;
}

@media (max-width: 1160px) {
  .wizard-shell {
    flex-direction: column;
  }

  .wizard-rail,
  .summary-panel {
    flex: 1 1 auto;
  }
}

@media (max-width: 768px) {
  .wizard-rail {
    display: none;
  }

  .mobile-stepper-bar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: var(--space-3);
    border: 1px solid var(--color-border-subtle, #e2e8f0);
    border-radius: 12px;
    padding: 10px 14px;
    background: #ffffff;
    box-shadow: var(--shadow-elevation-1);
  }

  .mobile-stepper-title {
    font-size: 13px;
    font-weight: 700;
    color: var(--color-text-primary);
  }

  .mobile-stepper-dots {
    display: flex;
    align-items: center;
    gap: 6px;
    flex-shrink: 0;
  }

  .mobile-step-dot {
    width: 28px;
    height: 28px;
    display: inline-grid;
    place-items: center;
    border: 1px solid var(--color-border-subtle, #e2e8f0);
    border-radius: 999px;
    background: var(--color-surface-page, #f8fafc);
    color: var(--color-text-muted);
    font: inherit;
    font-size: 12px;
    font-weight: 700;
    font-variant-numeric: tabular-nums;
    cursor: pointer;
  }

  .mobile-step-dot[data-active="true"],
  .mobile-step-dot[data-done="true"] {
    border-color: var(--color-brand-primary, #0d9488);
    background: var(--color-brand-primary, #0d9488);
    color: #ffffff;
  }

  .form-grid,
  .plan-grid,
  .template-grid,
  .review-grid {
    grid-template-columns: 1fr;
  }

  .wizard-shell {
    padding: var(--space-4);
    gap: var(--space-4);
  }

  .wizard-main,
  .summary-panel {
    padding: var(--space-4);
  }
}

@media (max-width: 640px) {
  .onboarding-topbar {
    flex-wrap: nowrap;
    padding: 10px var(--space-4);
  }

  .topbar-breadcrumb,
  .brand-link,
  .back-btn-desktop,
  .progress-pill--desktop {
    display: none;
  }

  .back-btn-mobile,
  .progress-pill--mobile {
    display: inline-flex;
  }

  .wizard-actions {
    flex-direction: column-reverse;
    align-items: stretch;
  }

  .wizard-actions :deep(.app-button) {
    width: 100%;
    min-height: 44px;
  }
}
</style>
