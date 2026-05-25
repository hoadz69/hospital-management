<script setup lang="ts">
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import { mockTenant } from "@clinic-saas/shared-types";
import type { Appointment, ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel } from "@clinic-saas/ui";
import {
  bookingStepDefinitions,
  buildBookingSummaryRows,
  createBookingManagementRequestDraft,
  toBookingDoctorCards,
  toBookingSpecialtyCards,
  type BookingManagementAction,
  type BookingManagementRequestDraft
} from "../components/publicBookingV3Model";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

const route = useRoute();

const services = ref<ClinicService[]>([]);
const doctors = ref<StaffMember[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const submitError = ref("");
const isSubmitting = ref(false);

const timeSlots = [
  "08:00", "08:30", "09:00", "09:30", "10:00", "10:30",
  "11:00", "14:00", "14:30", "15:00", "15:30", "16:00"
];
const unavailableSlots = new Set(["09:30", "16:00"]);

const routeService = Array.isArray(route.query.service) ? route.query.service[0] : route.query.service;
const routeDoctor = Array.isArray(route.query.doctor) ? route.query.doctor[0] : route.query.doctor;

const hasStarted = ref(Boolean(routeService || routeDoctor));
const step = ref(routeDoctor && !routeService ? 2 : 1);
const selectedService = ref(typeof routeService === "string" ? routeService : "");
const selectedDoctor = ref(typeof routeDoctor === "string" ? routeDoctor : "");
const selectedDate = ref("");
const selectedTime = ref("");
const patientName = ref("");
const patientPhone = ref("");
const patientBirthDate = ref("");
const patientNote = ref("");
const usesInsurance = ref(false);
const insuranceProvider = ref("Bảo Việt");
const insuranceCode = ref("");
const insurancePlan = ref("Gói An Tâm 365");
const insuranceNote = ref("");
const doctorFilterMode = ref<"all" | "earliest" | "rating">("all");
const doctorFilterStatus = ref("");
const managementStatus = ref("");
const selectedManagementSlot = ref("09:00");
const cancelReason = ref("Có việc đột xuất");
const managementDraft = ref<BookingManagementRequestDraft | null>(null);
type BookingActionDraft = {
  label: string;
  title: string;
  detail: string;
  backendScope: string;
};

const bookingActionDraft = ref<BookingActionDraft | null>(null);
const submitted = ref(false);
const submittedAppointment = ref<Appointment | null>(null);

const activeServices = computed(() => services.value.filter((service) => service.status === "active"));
const activeDoctors = computed(() => doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor"));
const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));
const serviceCards = computed(() => toBookingSpecialtyCards(activeServices.value));
const doctorCards = computed(() => toBookingDoctorCards(activeDoctors.value));
const visibleDoctorCards = computed(() => {
  if (doctorFilterMode.value === "earliest") {
    return [...doctorCards.value].sort((left, right) => left.nextSlot.localeCompare(right.nextSlot, "vi"));
  }

  if (doctorFilterMode.value === "rating") {
    return [...doctorCards.value].sort((left, right) => extractRating(right.ratingLabel) - extractRating(left.ratingLabel));
  }

  return doctorCards.value;
});
const selectedServiceItem = computed(() => activeServices.value.find((service) => service.id === selectedService.value));
const selectedDoctorItem = computed(() => activeDoctors.value.find((doctor) => doctor.id === selectedDoctor.value));
const selectedServiceName = computed(() => selectedServiceItem.value?.name ?? "Chưa chọn dịch vụ");
const selectedDoctorName = computed(() => selectedDoctorItem.value?.fullName ?? "Chưa chọn bác sĩ");
const activeStep = computed(() => bookingStepDefinitions[step.value - 1]);
const progressLabel = computed(() => `${step.value}/${bookingStepDefinitions.length}`);
const canProceedStep1 = computed(() => Boolean(selectedServiceItem.value));
const canProceedStep2 = computed(() => Boolean(selectedDoctorItem.value));
const canProceedStep3 = computed(() => Boolean(selectedDate.value && selectedTime.value));
const canProceedStep4 = computed(() => Boolean(patientName.value.trim() && patientPhone.value.trim()));
const canSubmit = computed(() =>
  Boolean(selectedServiceItem.value && selectedDoctorItem.value && selectedDate.value && selectedTime.value && canProceedStep4.value)
);
const summaryRows = computed(() => buildBookingSummaryRows({
  service: selectedServiceItem.value,
  doctor: selectedDoctorItem.value,
  selectedDate: selectedDate.value,
  selectedTime: selectedTime.value,
  patientName: patientName.value.trim(),
  patientPhone: patientPhone.value.trim(),
  usesInsurance: usesInsurance.value
}));
const dateOptions = computed(() => buildDateOptions());

watch(activeServices, (items) => {
  if (selectedService.value && !items.some((service) => service.id === selectedService.value)) {
    selectedService.value = "";
  }
});

watch(activeDoctors, (items) => {
  if (selectedDoctor.value && !items.some((doctor) => doctor.id === selectedDoctor.value)) {
    selectedDoctor.value = "";
  }
});

onMounted(async () => {
  try {
    const [serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);

    services.value = serviceResult.items;
    doctors.value = staffResult.items;
    source.value = serviceResult.source === "api" && staffResult.source === "api" ? "api" : "mock";
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không tải được dữ liệu đặt lịch.";
  } finally {
    isLoading.value = false;
  }
});

function buildDateOptions() {
  const formatter = new Intl.DateTimeFormat("vi-VN", { day: "2-digit", month: "2-digit" });
  const weekdayFormatter = new Intl.DateTimeFormat("vi-VN", { weekday: "short" });
  const today = new Date();

  return Array.from({ length: 7 }, (_, index) => {
    const date = new Date(today);
    date.setDate(today.getDate() + index);
    const iso = date.toISOString().slice(0, 10);

    return {
      value: iso,
      label: formatter.format(date),
      weekday: index === 0 ? "Hôm nay" : weekdayFormatter.format(date)
    };
  });
}

function startBooking(mode: "service" | "doctor") {
  hasStarted.value = true;
  step.value = mode === "doctor" ? 2 : 1;
  bookingActionDraft.value = {
    label: "Local booking start draft",
    title: mode === "doctor" ? "Doctor-first flow" : "Service-first flow",
    detail: `Bắt đầu luồng đặt lịch từ ${mode === "doctor" ? "bác sĩ" : "dịch vụ"} trong UI local.`,
    backendScope: "Booking intent analytics, campaign attribution và abandoned-booking recovery vẫn là backend/provider scope sau."
  };
}

function startBookingWithService(serviceId: string) {
  chooseService(serviceId);
  hasStarted.value = true;
}

function startBookingWithDoctor(doctorId: string) {
  chooseDoctor(doctorId);
  hasStarted.value = true;
}

function chooseService(serviceId: string) {
  selectedService.value = serviceId;
  bookingActionDraft.value = {
    label: "Local service selection draft",
    title: selectedServiceName.value,
    detail: "Dịch vụ được chọn trong booking flow local; chưa khóa slot hay tính eligibility trên backend.",
    backendScope: "Booking eligibility, service availability search và cache invalidation vẫn là backend/provider scope sau."
  };
  if (!selectedDoctor.value) {
    step.value = 2;
  }
}

function chooseDoctor(doctorId: string) {
  selectedDoctor.value = doctorId;
  bookingActionDraft.value = {
    label: "Local doctor selection draft",
    title: selectedDoctorName.value,
    detail: "Bác sĩ được chọn trong booking flow local; ranking/filter vẫn dựa trên dữ liệu public staff hiện có.",
    backendScope: "Provider ranking, real availability search và conflict check vẫn là backend/provider scope sau."
  };
  if (selectedService.value) {
    step.value = 3;
  }
}

function extractRating(ratingLabel: string) {
  const ratingMatch = ratingLabel.match(/\d+(?:\.\d+)?/);
  return ratingMatch ? Number(ratingMatch[0]) : 0;
}

function selectDoctorFilterMode(mode: "all" | "earliest" | "rating") {
  doctorFilterMode.value = mode;
  doctorFilterStatus.value = mode === "all"
    ? "Dang hien thi tat ca bac si trong draft dat lich local."
    : `${mode === "earliest" ? "Som nhat" : "Rating cao"}: da sap xep danh sach bac si local; Booking API provider ranking van la scope sau.`;
}

function chooseDate(date: string) {
  selectedDate.value = date;
  bookingActionDraft.value = {
    label: "Local booking date draft",
    title: date,
    detail: "Ngày hẹn được chọn trong UI local; unavailable slots vẫn là fixture phía client.",
    backendScope: "Real slot search, timezone handling và provider conflict window vẫn là backend/API scope sau."
  };
}

function chooseTime(time: string) {
  if (unavailableSlots.has(time)) return;
  selectedTime.value = time;
  bookingActionDraft.value = {
    label: "Local booking time draft",
    title: time,
    detail: `${selectedDate.value || "Chưa chọn ngày"} ${time}: slot được chọn trong UI local.`,
    backendScope: "Slot hold, concurrent booking lock và conflict audit vẫn là backend/provider scope sau."
  };
}

function toggleInsuranceDraft() {
  usesInsurance.value = !usesInsurance.value;
  bookingActionDraft.value = {
    label: "Local insurance draft",
    title: usesInsurance.value ? "Insurance enabled" : "Insurance disabled",
    detail: usesInsurance.value
      ? `${insuranceProvider.value}: thông tin bảo hiểm được nhập trong booking form local.`
      : "Booking flow đã tắt bảo hiểm trong form local.",
    backendScope: "Insurance eligibility verification, payer policy mapping và audit trail vẫn là backend/provider scope sau."
  };
}

function canProceedCurrentStep() {
  if (step.value === 1) return canProceedStep1.value;
  if (step.value === 2) return canProceedStep2.value;
  if (step.value === 3) return canProceedStep3.value;
  if (step.value === 4) return canProceedStep4.value;
  return canSubmit.value;
}

function nextStep() {
  if (step.value < bookingStepDefinitions.length && canProceedCurrentStep()) {
    step.value++;
  }
}

function prevStep() {
  if (step.value > 1) {
    step.value--;
    return;
  }

  hasStarted.value = false;
}

function normalizeTimeForApi(time: string) {
  return time.length === 5 ? `${time}:00` : time;
}

function addMinutesToTime(time: string, minutes: number) {
  const [hourText, minuteText] = time.split(":");
  const date = new Date(Date.UTC(2000, 0, 1, Number(hourText), Number(minuteText), 0));
  date.setUTCMinutes(date.getUTCMinutes() + minutes);
  const hours = date.getUTCHours().toString().padStart(2, "0");
  const mins = date.getUTCMinutes().toString().padStart(2, "0");
  return `${hours}:${mins}:00`;
}

async function submitBooking() {
  const service = selectedServiceItem.value;
  const doctor = selectedDoctorItem.value;
  if (!service || !doctor || !canSubmit.value) {
    return;
  }

  submitError.value = "";
  isSubmitting.value = true;

  try {
    const result = await publicWebsiteClient.createAppointment({
      patientName: patientName.value.trim(),
      patientPhone: patientPhone.value.trim(),
      serviceId: service.id,
      serviceName: service.name,
      staffId: doctor.id,
      staffName: doctor.fullName,
      date: selectedDate.value,
      startTime: normalizeTimeForApi(selectedTime.value),
      endTime: addMinutesToTime(selectedTime.value, service.duration),
      source: "online",
      notes: [
        patientNote.value.trim(),
        usesInsurance.value ? `BHYT: ${insuranceProvider.value} ${insuranceCode.value}` : ""
      ].filter(Boolean).join(" | ")
    });

    submittedAppointment.value = result.data;
    source.value = result.source;
    submitted.value = true;
    managementStatus.value = "";
    managementDraft.value = null;
  } catch (error) {
    submitError.value = error instanceof Error ? error.message : "Không thể tạo lịch hẹn.";
  } finally {
    isSubmitting.value = false;
  }
}

function resetBooking() {
  hasStarted.value = false;
  step.value = 1;
  selectedService.value = "";
  selectedDoctor.value = "";
  selectedDate.value = "";
  selectedTime.value = "";
  patientName.value = "";
  patientPhone.value = "";
  patientBirthDate.value = "";
  patientNote.value = "";
  usesInsurance.value = false;
  insuranceCode.value = "";
  insuranceNote.value = "";
  submitError.value = "";
  submittedAppointment.value = null;
  submitted.value = false;
  managementStatus.value = "";
  selectedManagementSlot.value = "09:00";
  cancelReason.value = "Có việc đột xuất";
  managementDraft.value = null;
}

function selectManagementSlot(slot: string) {
  selectedManagementSlot.value = slot;
  managementStatus.value = "";
}

function markManagementDraft(action: BookingManagementAction) {
  const draft = createBookingManagementRequestDraft({
    action,
    appointmentId: submittedAppointment.value?.id,
    patientPhone: patientPhone.value,
    requestedSlot: selectedManagementSlot.value,
    cancelReason: cancelReason.value
  });

  if (!draft) {
    managementStatus.value = "Chua co ma lich hen de tao yeu cau quan ly local.";
    return;
  }

  managementDraft.value = draft;
  managementStatus.value = action === "reschedule"
    ? `Da tao draft chuyen lich local sang ${draft.requestedSlot}; Booking API doi lich la backend slice sau.`
    : `Da tao draft huy lich local voi ly do ${draft.cancelReason}; Booking API huy lich la backend slice sau.`;
}
</script>

<template>
  <main class="booking-public">
    <nav class="site-nav" aria-label="Website navigation">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chủ">
        <span aria-hidden="true"></span>
        <strong>ClinicOS · Đặt lịch</strong>
      </RouterLink>
      <div class="nav-links">
        <RouterLink to="/">Trang chủ</RouterLink>
        <RouterLink to="/search">Tìm kiếm</RouterLink>
        <RouterLink to="/services">Dịch vụ</RouterLink>
        <RouterLink to="/doctors">Bác sĩ</RouterLink>
        <RouterLink to="/booking">Đặt lịch</RouterLink>
      </div>
      <StatusPill :label="sourceLabel" :tone="sourceTone" />
    </nav>

    <section v-if="!hasStarted && !submitted" class="entry-hero" aria-labelledby="booking-entry-title">
      <div class="hero-pill">Đặt lịch 5 bước đơn giản</div>
      <h1 id="booking-entry-title">Chỉ 60 giây để đặt lịch khám với bác sĩ</h1>
      <p>Bắt đầu bằng cách chọn dịch vụ hoặc bác sĩ. Bạn có thể đổi lựa chọn trong các bước sau.</p>
      <p v-if="isLoading" class="load-state">Đang tải dịch vụ và bác sĩ...</p>
      <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>

      <div class="entry-actions">
        <button type="button" class="entry-card primary" @click="startBooking('service')">
          <span aria-hidden="true">🩺</span>
          <strong>Đặt theo dịch vụ</strong>
          <small>Tôi biết mình cần khám gì</small>
          <b aria-hidden="true">→</b>
        </button>
        <button type="button" class="entry-card" @click="startBooking('doctor')">
          <span aria-hidden="true">👨‍⚕</span>
          <strong>Đặt theo bác sĩ</strong>
          <small>Tôi muốn chọn bác sĩ trước</small>
          <b aria-hidden="true">→</b>
        </button>
      </div>
    </section>

    <section v-if="!hasStarted && !submitted" class="entry-quick">
      <div class="quick-section">
        <h2>Dịch vụ phổ biến</h2>
        <div class="chip-row">
          <button
            v-for="service in serviceCards.slice(0, 8)"
            :key="service.id"
            type="button"
            class="quick-chip"
            @click="startBookingWithService(service.id)"
          >
            <span aria-hidden="true">{{ service.icon }}</span>
            {{ service.name }}
          </button>
        </div>
      </div>

      <div class="quick-section">
        <div class="section-row">
          <h2>Bác sĩ vừa xem</h2>
          <span aria-hidden="true">‹ ›</span>
        </div>
        <div class="recent-doctor-grid">
          <button
            v-for="doctor in doctorCards.slice(0, 4)"
            :key="doctor.id"
            type="button"
            class="recent-doctor-card"
            @click="startBookingWithDoctor(doctor.id)"
          >
            <span class="avatar" :class="doctor.tone">{{ doctor.initials }}</span>
            <strong>{{ doctor.name }}</strong>
            <small>{{ doctor.specialty }}</small>
            <em>{{ doctor.nextSlot }}</em>
          </button>
        </div>
      </div>
    </section>

    <section v-if="submitted" class="booking-result">
      <StatePanel
        title="Yêu cầu đặt lịch đã được ghi nhận"
        :description="source === 'api' ? 'Booking API đã tạo lịch hẹn và trả về mã lịch.' : 'Đang dùng mock fallback; phòng khám sẽ xác nhận thật khi Booking API được wire.'"
        :tone="source === 'api' ? 'success' : 'info'"
      />
      <div class="confirm-card">
        <div class="result-title">
          <h1>Xác nhận đặt lịch</h1>
          <p v-if="submittedAppointment">Mã lịch: {{ submittedAppointment.id }}</p>
        </div>
        <div class="summary-list">
          <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
            <span>{{ row.label }}</span>
            <strong>{{ row.value }}</strong>
          </div>
        </div>
        <AppButton label="Đặt lịch mới" @click="resetBooking" />
      </div>

      <div class="management-grid" aria-label="Quản lý lịch hẹn">
        <article class="management-card reschedule">
          <h2>Chuyển lịch hẹn</h2>
          <p>Lịch gốc sẽ được giữ cho đến khi phòng khám xác nhận khung giờ mới.</p>
          <div class="mini-slot-row">
            <button
              v-for="slot in ['08:00', '09:00', '14:30']"
              :key="slot"
              type="button"
              :class="{ selected: selectedManagementSlot === slot }"
              :aria-pressed="selectedManagementSlot === slot"
              @click="selectManagementSlot(slot)"
            >
              {{ slot }}
            </button>
          </div>
          <button type="button" class="text-action" @click="markManagementDraft('reschedule')">Xác nhận chuyển</button>
        </article>
        <article class="management-card cancel">
          <h2>Hủy lịch hẹn?</h2>
          <p>Chọn lý do hủy và liên hệ phòng khám nếu lịch đã sát giờ hẹn.</p>
          <label>
            <input v-model="cancelReason" type="radio" value="Có việc đột xuất" />
            Có việc đột xuất
          </label>
          <label>
            <input v-model="cancelReason" type="radio" value="Đặt nhầm dịch vụ" />
            Đặt nhầm dịch vụ
          </label>
          <button type="button" class="danger-action" @click="markManagementDraft('cancel')">Xác nhận hủy</button>
        </article>
      </div>
      <section v-if="managementDraft" class="management-draft-panel" aria-label="Yeu cau quan ly lich hen local">
        <p>Management draft local</p>
        <strong>{{ managementDraft.actionLabel }} · {{ managementDraft.appointmentId }}</strong>
        <span v-if="managementDraft.action === 'reschedule'">
          Khung moi {{ managementDraft.requestedSlot }} · SDT {{ managementDraft.patientPhoneMasked }}
        </span>
        <span v-else>
          Ly do {{ managementDraft.cancelReason }} · SDT {{ managementDraft.patientPhoneMasked }}
        </span>
      </section>
      <p v-if="managementStatus" class="management-status" role="status">{{ managementStatus }}</p>
    </section>

    <section v-if="hasStarted && !submitted" class="flow-shell" aria-labelledby="booking-flow-title">
      <div class="desktop-stepper" aria-label="Tiến trình đặt lịch">
        <div
          v-for="(item, index) in bookingStepDefinitions"
          :key="item.id"
          class="step-token"
          :class="{ done: index + 1 < step, active: index + 1 === step }"
        >
          <span>{{ index + 1 < step ? "✓" : index + 1 }}</span>
          <strong>{{ item.label }}</strong>
        </div>
      </div>

      <div class="mobile-topbar">
        <button type="button" aria-label="Quay lại" @click="prevStep">‹</button>
        <div class="mobile-progress" aria-hidden="true">
          <span :style="{ width: `${(step / bookingStepDefinitions.length) * 100}%` }"></span>
        </div>
        <strong>{{ progressLabel }}</strong>
      </div>

      <div class="flow-card">
        <div class="flow-heading">
          <p>{{ progressLabel }} · {{ activeStep.label }}</p>
          <h1 id="booking-flow-title">
            <template v-if="step === 1">Bạn cần khám gì?</template>
            <template v-else-if="step === 2">Chọn bác sĩ</template>
            <template v-else-if="step === 3">Chọn ngày và giờ</template>
            <template v-else-if="step === 4">Thông tin bệnh nhân</template>
            <template v-else>Xác nhận đặt lịch</template>
          </h1>
          <span v-if="isLoading" class="load-state">Đang tải dữ liệu...</span>
          <span v-if="loadError" class="load-state error-state">{{ loadError }}</span>
        </div>

        <section v-if="bookingActionDraft" class="booking-action-draft-card" aria-labelledby="booking-action-draft-title">
          <p>{{ bookingActionDraft.label }}</p>
          <h2 id="booking-action-draft-title">{{ bookingActionDraft.title }}</h2>
          <span>{{ bookingActionDraft.detail }}</span>
          <small>{{ bookingActionDraft.backendScope }}</small>
        </section>

        <div v-if="step === 1" class="specialty-grid" aria-label="Chọn dịch vụ">
          <button
            v-for="service in serviceCards"
            :key="service.id"
            type="button"
            class="specialty-card"
            :class="[service.tone, { selected: selectedService === service.id }]"
            :aria-pressed="selectedService === service.id"
            @click="chooseService(service.id)"
          >
            <span class="service-icon" aria-hidden="true">{{ service.icon }}</span>
            <strong>{{ service.name }}</strong>
            <small>{{ service.durationLabel }} · {{ service.priceLabel }}</small>
          </button>
          <p v-if="!isLoading && serviceCards.length === 0" class="empty-state">
            Chưa có dịch vụ công khai để đặt lịch cho tenant này.
          </p>
        </div>

        <div v-if="step === 2" class="doctor-step">
          <div class="filter-pills" aria-label="Bộ lọc bác sĩ">
            <button
              type="button"
              :class="{ active: doctorFilterMode === 'all' }"
              :aria-pressed="doctorFilterMode === 'all'"
              @click="selectDoctorFilterMode('all')"
            >
              Tất cả
            </button>
            <button
              type="button"
              :class="{ active: doctorFilterMode === 'earliest' }"
              :aria-pressed="doctorFilterMode === 'earliest'"
              @click="selectDoctorFilterMode('earliest')"
            >
              ⏰ Sớm nhất
            </button>
            <button
              type="button"
              :class="{ active: doctorFilterMode === 'rating' }"
              :aria-pressed="doctorFilterMode === 'rating'"
              @click="selectDoctorFilterMode('rating')"
            >
              ★ Rating cao
            </button>
          </div>
          <p v-if="doctorFilterStatus" class="doctor-filter-status" role="status">{{ doctorFilterStatus }}</p>
          <div class="doctor-list" aria-label="Chọn bác sĩ">
            <button
              v-for="doctor in visibleDoctorCards"
              :key="doctor.id"
              type="button"
              class="doctor-select-card"
              :class="{ selected: selectedDoctor === doctor.id }"
              :aria-pressed="selectedDoctor === doctor.id"
              @click="chooseDoctor(doctor.id)"
            >
              <span class="avatar" :class="doctor.tone">{{ doctor.initials }}</span>
              <span>
                <strong>{{ doctor.name }} ✓</strong>
                <small>{{ doctor.specialty }}</small>
                <em>{{ doctor.ratingLabel }} · {{ doctor.nextSlot }}</em>
              </span>
              <b aria-hidden="true"></b>
            </button>
            <p v-if="!isLoading && visibleDoctorCards.length === 0" class="empty-state">
              Chưa có bác sĩ công khai để đặt lịch cho tenant này.
            </p>
          </div>
        </div>

        <div v-if="step === 3" class="schedule-step">
          <div class="date-scroll" aria-label="Chọn ngày">
            <button
              v-for="item in dateOptions"
              :key="item.value"
              type="button"
              :class="{ selected: selectedDate === item.value }"
              @click="chooseDate(item.value)"
            >
              <span>{{ item.weekday }}</span>
              <strong>{{ item.label }}</strong>
            </button>
          </div>
          <div class="slot-grid" aria-label="Chọn giờ">
            <button
              v-for="slot in timeSlots"
              :key="slot"
              type="button"
              :class="{ selected: selectedTime === slot, unavailable: unavailableSlots.has(slot) }"
              :disabled="unavailableSlots.has(slot)"
              @click="chooseTime(slot)"
            >
              {{ slot }}
            </button>
          </div>
        </div>

        <div v-if="step === 4" class="patient-step">
          <div class="field-grid">
            <label>
              <span>Họ tên *</span>
              <input v-model="patientName" type="text" autocomplete="name" placeholder="Nguyễn Mai Lan" />
            </label>
            <label>
              <span>Số điện thoại *</span>
              <input v-model="patientPhone" type="tel" autocomplete="tel" placeholder="0901 234 567" />
            </label>
            <label>
              <span>Ngày sinh</span>
              <input v-model="patientBirthDate" type="date" autocomplete="bday" />
            </label>
          </div>

          <div class="insurance-box">
            <button type="button" class="toggle-row" :aria-pressed="usesInsurance" @click="toggleInsuranceDraft">
              <span>🛡 Sử dụng BHYT</span>
              <b :class="{ enabled: usesInsurance }" aria-hidden="true"></b>
            </button>
            <div v-if="usesInsurance" class="insurance-fields">
              <label>
                <span>Hãng bảo hiểm</span>
                <select v-model="insuranceProvider">
                  <option>Bảo Việt</option>
                  <option>BHYT</option>
                  <option>Manulife</option>
                </select>
              </label>
              <label>
                <span>Mã hợp đồng</span>
                <input v-model="insuranceCode" type="text" placeholder="BV-2026-..." />
              </label>
              <label class="wide">
                <span>Gói bảo hiểm chi tiết</span>
                <input v-model="insurancePlan" type="text" />
              </label>
              <label class="wide">
                <span>Bảo hiểm phụ</span>
                <textarea v-model="insuranceNote" placeholder="Mô tả nếu có bảo hiểm phụ khác..."></textarea>
              </label>
              <p class="insurance-valid">✓ Phòng khám sẽ xác minh bảo hiểm trước khi tiếp nhận.</p>
            </div>
          </div>

          <label class="note-field">
            <span>Ghi chú thêm</span>
            <textarea v-model="patientNote" placeholder="Triệu chứng, lưu ý cho bác sĩ..."></textarea>
          </label>
        </div>

        <div v-if="step === 5" class="confirm-step">
          <div class="summary-list">
            <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
              <span>{{ row.label }}</span>
              <strong>{{ row.value }}</strong>
            </div>
          </div>
          <div class="payment-note">
            <strong>ℹ</strong>
            <span>Thanh toán tại quầy. Nếu dùng bảo hiểm, phòng khám sẽ xác minh trước khi tiếp nhận.</span>
          </div>
          <p v-if="submitError" class="load-state error-state">{{ submitError }}</p>
        </div>

        <div class="flow-actions">
          <AppButton label="Quay lại" variant="secondary" @click="prevStep" />
          <AppButton
            v-if="step < bookingStepDefinitions.length"
            label="Tiếp tục →"
            :disabled="!canProceedCurrentStep()"
            @click="nextStep"
          />
          <AppButton
            v-else
            label="Xác nhận đặt lịch ✓"
            :disabled="!canSubmit || isSubmitting"
            @click="submitBooking"
          />
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.booking-public {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.site-nav,
.brand-mark,
.nav-links,
.entry-actions,
.section-row,
.desktop-stepper,
.step-token,
.mobile-topbar,
.flow-actions,
.toggle-row,
.management-grid {
  display: flex;
  align-items: center;
}

.site-nav {
  justify-content: space-between;
  gap: 24px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 7vw, 64px);
}

.brand-mark,
.nav-links a {
  color: var(--color-text-primary);
  text-decoration: none;
}

.brand-mark {
  gap: 8px;
}

.brand-mark span {
  width: 28px;
  height: 28px;
  border-radius: 999px;
  background: var(--color-brand-primary);
}

.brand-mark strong {
  font-size: 16px;
  font-weight: 900;
}

.nav-links {
  flex: 1;
  justify-content: center;
  gap: 24px;
}

.nav-links a {
  font-size: 14px;
  font-weight: 700;
}

.nav-links a.router-link-active {
  color: var(--color-brand-primary);
}

.entry-hero {
  display: grid;
  justify-items: center;
  gap: 20px;
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-muted));
  padding: 64px clamp(16px, 7vw, 64px) 56px;
  text-align: center;
}

.hero-pill {
  border-radius: 999px;
  background: var(--color-surface-elevated);
  color: var(--color-brand-primary);
  padding: 6px 14px;
  font-size: 11px;
  font-weight: 900;
  letter-spacing: .06em;
  text-transform: uppercase;
}

.entry-hero h1 {
  max-width: 820px;
  margin: 0;
  font-size: clamp(32px, 4vw, 44px);
  line-height: 1.18;
}

.entry-hero p,
.load-state,
.entry-card small,
.recent-doctor-card small,
.recent-doctor-card em,
.empty-state,
.payment-note,
.management-card p,
.management-status {
  color: var(--color-text-secondary);
}

.entry-hero p {
  margin: 0;
  font-size: 16px;
}

.entry-actions {
  flex-wrap: wrap;
  justify-content: center;
  gap: 16px;
  padding-top: 10px;
}

.entry-card {
  display: grid;
  grid-template-columns: auto 1fr auto;
  gap: 8px 12px;
  width: min(360px, calc(100vw - 32px));
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  padding: 24px 28px;
  text-align: left;
  cursor: pointer;
}

.entry-card.primary {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.entry-card span {
  font-size: 24px;
}

.entry-card strong {
  font-size: 18px;
}

.entry-card small {
  grid-column: 2 / 4;
  font-size: 13px;
  font-style: normal;
}

.entry-card.primary small {
  color: color-mix(in srgb, var(--color-on-brand) 78%, transparent);
}

.entry-quick,
.flow-shell,
.booking-result {
  display: grid;
  gap: 32px;
  padding: 32px clamp(16px, 7vw, 64px) 56px;
}

.quick-section {
  display: grid;
  gap: 16px;
}

.quick-section h2,
.management-card h2 {
  margin: 0;
  font-size: 16px;
}

.section-row {
  justify-content: space-between;
}

.chip-row,
.recent-doctor-grid,
.specialty-grid,
.slot-grid,
.date-scroll,
.doctor-list,
.field-grid,
.insurance-fields,
.summary-list {
  display: grid;
  gap: 12px;
}

.chip-row {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.quick-chip,
.filter-pills button {
  min-height: 38px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 999px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  padding: 8px 16px;
  font-weight: 750;
  cursor: pointer;
}

.recent-doctor-grid {
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 16px;
}

.recent-doctor-card,
.specialty-card,
.doctor-select-card,
.confirm-card,
.management-card,
.flow-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
}

.recent-doctor-card {
  display: grid;
  justify-items: start;
  gap: 8px;
  padding: 16px;
  color: var(--color-text-primary);
  text-align: left;
  cursor: pointer;
}

.recent-doctor-card em {
  border-radius: 6px;
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
  color: var(--color-status-success);
  padding: 4px 8px;
  font-size: 11px;
  font-style: normal;
  font-weight: 800;
}

.avatar {
  display: grid;
  width: 56px;
  height: 56px;
  place-items: center;
  border-radius: 999px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-weight: 900;
}

.avatar.red {
  background: var(--color-status-danger);
}

.avatar.peach {
  background: var(--color-brand-secondary);
  color: var(--color-text-primary);
}

.avatar.mint {
  background: var(--color-brand-accent);
}

.avatar.blue {
  background: var(--color-brand-primary);
}

.avatar.violet {
  background: var(--color-status-specialty);
}

.avatar.amber {
  background: var(--color-status-warning);
  color: var(--color-text-primary);
}

.desktop-stepper {
  justify-content: space-between;
  gap: 12px;
  overflow-x: auto;
}

.step-token {
  flex: 1;
  min-width: 120px;
  gap: 8px;
  color: var(--color-text-secondary);
}

.step-token span {
  display: grid;
  width: 32px;
  height: 32px;
  place-items: center;
  border-radius: 999px;
  background: var(--color-surface-elevated);
  font-size: 13px;
  font-weight: 900;
}

.step-token.done span,
.step-token.active span {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.step-token.active strong {
  color: var(--color-brand-primary);
}

.mobile-topbar {
  display: none;
}

.flow-card {
  display: grid;
  gap: 24px;
  padding: clamp(18px, 4vw, 40px);
}

.flow-heading {
  display: grid;
  gap: 6px;
}

.flow-heading p,
.flow-heading h1 {
  margin: 0;
}

.flow-heading p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.flow-heading h1,
.confirm-card h1 {
  font-size: clamp(24px, 3vw, 30px);
  line-height: 1.2;
}

.booking-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px dashed var(--color-border-strong);
  border-radius: 8px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 5%, var(--color-surface-elevated));
}

.booking-action-draft-card p,
.booking-action-draft-card h2,
.booking-action-draft-card span,
.booking-action-draft-card small {
  margin: 0;
}

.booking-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.booking-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 15px;
  line-height: 20px;
}

.booking-action-draft-card span,
.booking-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.specialty-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.specialty-card {
  display: grid;
  gap: 12px;
  min-height: 150px;
  padding: 18px;
  color: var(--color-text-primary);
  text-align: left;
  cursor: pointer;
}

.specialty-card.selected,
.doctor-select-card.selected {
  border-width: 2px;
  border-color: var(--color-brand-primary);
  box-shadow: var(--shadow-elevation-2);
}

.service-icon {
  display: grid;
  width: 48px;
  height: 48px;
  place-items: center;
  border-radius: 12px;
  background: color-mix(in srgb, var(--color-brand-primary) 12%, var(--color-surface-muted));
  font-size: 22px;
}

.specialty-card.peach .service-icon {
  background: color-mix(in srgb, var(--color-brand-secondary) 28%, var(--color-surface-muted));
}

.specialty-card.mint .service-icon,
.specialty-card.green .service-icon {
  background: color-mix(in srgb, var(--color-brand-accent) 18%, var(--color-surface-muted));
}

.specialty-card.amber .service-icon {
  background: color-mix(in srgb, var(--color-status-warning) 18%, var(--color-surface-muted));
}

.specialty-card.violet .service-icon {
  background: color-mix(in srgb, var(--color-status-specialty) 16%, var(--color-surface-muted));
}

.specialty-card.red .service-icon {
  background: color-mix(in srgb, var(--color-status-danger) 12%, var(--color-surface-muted));
}

.doctor-step {
  display: grid;
  gap: 16px;
}

.doctor-filter-status {
  margin: -6px 0 0;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 800;
}

.filter-pills {
  display: flex;
  gap: 8px;
  overflow-x: auto;
}

.filter-pills .active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.doctor-list {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

.doctor-select-card {
  display: grid;
  grid-template-columns: auto 1fr auto;
  align-items: center;
  gap: 12px;
  min-height: 100px;
  padding: 12px;
  color: var(--color-text-primary);
  text-align: left;
  cursor: pointer;
}

.doctor-select-card span:not(.avatar) {
  display: grid;
  gap: 3px;
}

.doctor-select-card small,
.doctor-select-card em {
  color: var(--color-text-secondary);
  font-style: normal;
}

.doctor-select-card em {
  color: var(--color-brand-accent);
  font-weight: 800;
}

.doctor-select-card b {
  width: 20px;
  height: 20px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 999px;
}

.doctor-select-card.selected b {
  border: 5px solid var(--color-brand-primary);
}

.date-scroll {
  grid-auto-flow: column;
  grid-auto-columns: minmax(96px, 1fr);
  overflow-x: auto;
  scroll-snap-type: x mandatory;
}

.date-scroll button,
.slot-grid button {
  min-height: 44px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-weight: 850;
  cursor: pointer;
}

.date-scroll button {
  display: grid;
  gap: 4px;
  justify-items: center;
  padding: 10px 8px;
  scroll-snap-align: start;
}

.date-scroll span {
  color: var(--color-text-secondary);
  font-size: 11px;
}

.date-scroll .selected,
.slot-grid .selected {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.date-scroll .selected span {
  color: var(--color-on-brand);
}

.slot-grid {
  grid-template-columns: repeat(6, minmax(76px, 1fr));
}

.slot-grid .unavailable {
  color: var(--color-text-muted);
  cursor: not-allowed;
  text-decoration: line-through;
}

.field-grid,
.insurance-fields {
  grid-template-columns: repeat(2, minmax(0, 1fr));
}

label,
.note-field {
  display: grid;
  gap: 6px;
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 850;
}

input,
select,
textarea {
  width: 100%;
  min-height: 48px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  padding: 12px 14px;
  font: inherit;
  font-size: 14px;
  font-weight: 650;
}

textarea {
  min-height: 84px;
  resize: vertical;
}

input:focus,
select:focus,
textarea:focus,
button:focus-visible {
  outline: 3px solid color-mix(in srgb, var(--color-brand-primary) 28%, transparent);
  outline-offset: 2px;
}

.patient-step {
  display: grid;
  gap: 18px;
}

.insurance-box {
  display: grid;
  gap: 14px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 14px;
  padding: 16px;
  background: color-mix(in srgb, var(--color-surface-muted) 58%, var(--color-surface-elevated));
}

.toggle-row {
  justify-content: space-between;
  width: 100%;
  border: 0;
  background: transparent;
  color: var(--color-text-primary);
  padding: 0;
  font-size: 14px;
  font-weight: 850;
  cursor: pointer;
}

.toggle-row b {
  width: 42px;
  height: 24px;
  border-radius: 999px;
  background: var(--color-border-subtle);
  position: relative;
}

.toggle-row b::after {
  content: "";
  position: absolute;
  top: 3px;
  left: 3px;
  width: 18px;
  height: 18px;
  border-radius: 999px;
  background: var(--color-surface-elevated);
  transition: transform 180ms ease-out;
}

.toggle-row b.enabled {
  background: var(--color-brand-primary);
}

.toggle-row b.enabled::after {
  transform: translateX(18px);
}

.insurance-fields .wide,
.note-field {
  grid-column: 1 / -1;
}

.insurance-valid,
.payment-note {
  border-radius: 10px;
  background: color-mix(in srgb, var(--color-status-success) 10%, var(--color-surface-elevated));
  color: var(--color-status-success);
  padding: 12px 14px;
  font-size: 13px;
  font-weight: 800;
}

.summary-list {
  border-radius: 12px;
  background: var(--color-surface-muted);
  padding: 14px 16px;
}

.summary-row {
  display: flex;
  justify-content: space-between;
  gap: 16px;
  color: var(--color-text-secondary);
  font-size: 13px;
}

.summary-row strong {
  color: var(--color-text-primary);
  text-align: right;
}

.summary-row.strong strong {
  color: var(--color-brand-primary);
  font-size: 15px;
}

.payment-note {
  display: flex;
  gap: 8px;
  align-items: center;
  background: color-mix(in srgb, var(--color-status-warning) 12%, var(--color-surface-elevated));
  color: var(--color-status-warning);
}

.flow-actions {
  justify-content: space-between;
  gap: 12px;
  padding-top: 8px;
}

.booking-result {
  max-width: 1120px;
  margin: 0 auto;
}

.confirm-card {
  display: grid;
  gap: 20px;
  padding: 28px;
}

.result-title h1,
.result-title p {
  margin: 0;
}

.result-title {
  display: grid;
  gap: 4px;
}

.management-grid {
  align-items: stretch;
  gap: 16px;
}

.management-card {
  flex: 1;
  display: grid;
  gap: 12px;
  padding: 20px;
}

.management-card.reschedule {
  border-color: var(--color-brand-primary);
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.management-card.cancel {
  border-color: color-mix(in srgb, var(--color-status-danger) 28%, var(--color-border-subtle));
}

.mini-slot-row {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.mini-slot-row button,
.text-action,
.danger-action {
  min-height: 40px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 10px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  padding: 8px 14px;
  font-weight: 850;
}

.mini-slot-row button.selected {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.text-action {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.danger-action {
  border-color: var(--color-status-danger);
  background: var(--color-status-danger);
  color: var(--color-on-brand);
}

.management-status {
  margin: 0;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
  padding: 12px 14px;
  font-weight: 800;
}

.management-draft-panel {
  display: grid;
  gap: 4px;
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 26%, var(--color-border-subtle));
  border-radius: 12px;
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
  padding: 14px 16px;
}

.management-draft-panel p,
.management-draft-panel strong,
.management-draft-panel span {
  margin: 0;
}

.management-draft-panel p {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.management-draft-panel span {
  color: var(--color-text-secondary);
  font-weight: 750;
}

.error-state {
  color: var(--color-status-danger);
}

@media (max-width: 900px) {
  .nav-links {
    display: none;
  }

  .entry-hero {
    padding-top: 36px;
  }

  .recent-doctor-grid,
  .specialty-grid,
  .doctor-list,
  .field-grid,
  .insurance-fields,
  .management-grid {
    grid-template-columns: 1fr;
  }

  .desktop-stepper {
    display: none;
  }

  .mobile-topbar {
    display: flex;
    gap: 10px;
  }

  .mobile-topbar button {
    width: 36px;
    height: 36px;
    border: 0;
    border-radius: 999px;
    background: var(--color-surface-elevated);
    color: var(--color-text-primary);
    font-size: 20px;
    font-weight: 900;
  }

  .mobile-progress {
    flex: 1;
    height: 6px;
    border-radius: 999px;
    background: var(--color-border-subtle);
    overflow: hidden;
  }

  .mobile-progress span {
    display: block;
    height: 100%;
    border-radius: inherit;
    background: var(--color-brand-primary);
  }

  .flow-shell {
    padding: 16px 12px 96px;
  }

  .flow-card {
    border-radius: 24px;
    padding: 20px 16px;
  }

  .specialty-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .slot-grid {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }

  .flow-actions {
    position: sticky;
    right: 0;
    bottom: 0;
    left: 0;
    z-index: 5;
    margin: 0 -16px -20px;
    border-top: 1px solid var(--color-border-subtle);
    background: var(--color-surface-elevated);
    padding: 12px 16px calc(16px + env(safe-area-inset-bottom));
  }
}

@media (max-width: 480px) {
  .site-nav {
    padding: 14px 16px;
  }

  .brand-mark strong {
    font-size: 14px;
  }

  .entry-actions {
    width: 100%;
  }

  .entry-card {
    width: 100%;
  }

  .entry-quick,
  .booking-result {
    padding: 24px 16px 56px;
  }

  .slot-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
