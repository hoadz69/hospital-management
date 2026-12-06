<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowLeft,
  ArrowRight,
  BookHeart,
  Calendar,
  Check,
  CheckCircle2,
  Clock,
  FlaskConical,
  HeartPulse,
  Info,
  ScanLine,
  ShieldCheck,
  Smile,
  Sparkles,
  Star,
  Stethoscope
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { Appointment, ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  bookingQuickSteps,
  buildBookingSummaryRows,
  toBookingDoctorCards,
  toBookingSpecialtyCards
} from "../components/publicBookingV3Model";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import type { PublicServiceIconKey } from "../components/publicServicesV3Model";
import { authLoginRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();

const settings = ref<WebsiteSettings | null>(null);
const services = ref<ClinicService[]>([]);
const doctors = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const submitError = ref("");
const isSubmitting = ref(false);

const serviceIconMap: Record<PublicServiceIconKey, Component> = {
  stethoscope: Stethoscope,
  heart: HeartPulse,
  smile: Smile,
  sparkles: Sparkles,
  apple: Apple,
  activity: Activity,
  flask: FlaskConical,
  scan: ScanLine,
  shield: ShieldCheck
};

const timeSlots = [
  "08:00", "08:30", "09:00", "09:30", "10:00", "10:30",
  "11:00", "14:00", "14:30", "15:00", "15:30", "16:00"
];
const unavailableSlots = new Set(["09:30", "16:00"]);

const routeService = readQueryParam(route.query.service ?? route.query.serviceId);
const routeDoctor = readQueryParam(route.query.doctor);
const routeTime = readQueryParam(route.query.time);

// Luồng đặt lịch 3 bước tinh gọn (60 giây — không cần đăng nhập)
const currentStep = ref<1 | 2 | 3>(routeService ? 2 : 1);
const selectedService = ref<string>(routeService);
const selectedDoctor = ref<string>(routeDoctor);
const dateOptions = computed(() => buildDateOptions());
const selectedDate = ref<string>(buildDateOptions()[0]?.value ?? "");
const selectedTime = ref<string>(routeTime && !unavailableSlots.has(routeTime) ? routeTime : "");

const patientName = ref("");
const patientPhone = ref("");
const patientBirthDate = ref("");
const patientNote = ref("");
const usesInsurance = ref(false);
const insuranceProvider = ref("Bảo Việt");
const insuranceCode = ref("");

const doctorFilterMode = ref<"all" | "earliest" | "rating">("all");
const submitted = ref(false);
const submittedAppointment = ref<Appointment | null>(null);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const activeServices = computed(() => services.value.filter((service) => service.status === "active"));
const activeDoctors = computed(() => doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor"));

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

const canGoStep2 = computed(() => Boolean(selectedServiceItem.value));
const canGoStep3 = computed(() => Boolean(selectedDoctorItem.value && selectedDate.value && selectedTime.value));
const canSubmit = computed(() =>
  Boolean(
    selectedServiceItem.value
    && selectedDoctorItem.value
    && selectedDate.value
    && selectedTime.value
    && patientName.value.trim()
    && patientPhone.value.trim()
  )
);

const summaryRows = computed(() =>
  buildBookingSummaryRows({
    service: selectedServiceItem.value,
    doctor: selectedDoctorItem.value,
    selectedDate: selectedDate.value,
    selectedTime: selectedTime.value,
    patientName: patientName.value.trim(),
    patientPhone: patientPhone.value.trim(),
    usesInsurance: usesInsurance.value
  })
);

watch(activeServices, (items) => {
  if (selectedService.value && !items.some((service) => service.id === selectedService.value)) {
    selectedService.value = "";
    currentStep.value = 1;
  }
});

watch(activeDoctors, (items) => {
  if (selectedDoctor.value && !items.some((doctor) => doctor.id === selectedDoctor.value)) {
    selectedDoctor.value = "";
  } else if (!selectedDoctor.value && items.length > 0 && currentStep.value === 2) {
    selectedDoctor.value = items[0].id;
  }
});

onMounted(async () => {
  try {
    const [snapshotRes, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);

    settings.value = snapshotRes.data.settings;
    services.value = serviceResult.items;
    doctors.value = staffResult.items;
    if (!selectedDoctor.value && activeDoctors.value.length > 0) {
      selectedDoctor.value = activeDoctors.value[0].id;
    }
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải danh sách dịch vụ và bác sĩ.";
  } finally {
    isLoading.value = false;
  }
});

function readQueryParam(value: unknown): string {
  const raw = Array.isArray(value) ? value[0] : value;
  return typeof raw === "string" ? raw.trim() : "";
}

function extractRating(ratingLabel: string) {
  const match = ratingLabel.match(/\d+(?:\.\d+)?/);
  return match ? Number(match[0]) : 0;
}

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

function chooseService(serviceId: string) {
  selectedService.value = serviceId;
  if (!selectedDoctor.value && activeDoctors.value.length > 0) {
    selectedDoctor.value = activeDoctors.value[0].id;
  }
  currentStep.value = 2;
}

function chooseDoctor(doctorId: string) {
  selectedDoctor.value = doctorId;
}

function chooseDate(date: string) {
  selectedDate.value = date;
}

function chooseTime(slot: string) {
  if (unavailableSlots.has(slot)) return;
  selectedTime.value = slot;
}

function goNextStep() {
  if (currentStep.value === 1 && canGoStep2.value) {
    currentStep.value = 2;
  } else if (currentStep.value === 2 && canGoStep3.value) {
    currentStep.value = 3;
  }
}

function goPrevStep() {
  if (currentStep.value > 1) {
    currentStep.value = (currentStep.value - 1) as 1 | 2 | 3;
  }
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
        usesInsurance.value ? `BHYT/Bảo hiểm: ${insuranceProvider.value} ${insuranceCode.value}`.trim() : ""
      ]
        .filter(Boolean)
        .join(" | ")
    });

    submittedAppointment.value = result.data;
    submitted.value = true;
  } catch (error) {
    submitError.value = error instanceof Error ? error.message : "Không thể xác nhận lịch hẹn lúc này. Vui lòng thử lại.";
  } finally {
    isSubmitting.value = false;
  }
}

function resetBooking() {
  currentStep.value = 1;
  selectedService.value = "";
  selectedDoctor.value = activeDoctors.value[0]?.id ?? "";
  selectedDate.value = dateOptions.value[0]?.value ?? "";
  selectedTime.value = "";
  patientName.value = "";
  patientPhone.value = "";
  patientBirthDate.value = "";
  patientNote.value = "";
  usesInsurance.value = false;
  insuranceCode.value = "";
  submitError.value = "";
  submittedAppointment.value = null;
  submitted.value = false;
}
</script>

<template>
  <main class="booking-public">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Đặt lịch khám nhanh' }
      ]"
    />

    <!-- Banner tiêu đề -->
    <section class="booking-hero" aria-labelledby="booking-main-title">
      <div class="container hero-center">
        <span class="hero-pill">
          <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
          Đặt lịch 3 bước trong 60 giây · Không cần đăng nhập
        </span>
        <h1 id="booking-main-title">Đặt lịch khám trực tuyến</h1>
        <p>Chọn dịch vụ, bác sĩ và khung giờ thuận tiện. Bạn sẽ nhận được mã xác nhận lịch hẹn ngay lập tức.</p>
      </div>
    </section>

    <!-- Màn hình xác nhận thành công -->
    <section v-if="submitted" class="section-wrap">
      <div class="container result-shell">
        <div class="success-banner">
          <div class="success-icon" aria-hidden="true">
            <CheckCircle2 :size="32" :stroke-width="2" />
          </div>
          <div>
            <h2>Đặt lịch khám thành công!</h2>
            <p>Phòng khám đã ghi nhận lịch hẹn của bạn và sẽ gửi nhắc lịch trước giờ khám.</p>
            <span v-if="submittedAppointment" class="booking-code">
              Mã lịch hẹn: <strong>{{ submittedAppointment.id }}</strong>
            </span>
          </div>
        </div>

        <div class="confirm-card">
          <h3>Chi tiết lịch hẹn đã xác nhận</h3>
          <div class="summary-list">
            <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
              <span>{{ row.label }}</span>
              <strong>{{ row.value }}</strong>
            </div>
          </div>

          <div class="result-actions">
            <RouterLink :to="homeRoutePath" class="btn-secondary">
              <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Về Trang chủ</span>
            </RouterLink>
            <button type="button" class="btn-primary" @click="resetBooking">
              <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Đặt thêm lịch mới</span>
            </button>
          </div>
        </div>

        <aside class="portal-hint-card">
          <div class="portal-hint-icon" aria-hidden="true">
            <BookHeart :size="22" :stroke-width="2" />
          </div>
          <div>
            <h3>Muốn xem kết quả xét nghiệm & đơn thuốc trực tuyến?</h3>
            <p>Kích hoạt Sổ khám bệnh điện tử để lưu lịch sử khám, đổi/hủy lịch nhanh và nhắn tin hỏi bác sĩ sau khám.</p>
          </div>
          <RouterLink :to="`${authLoginRoutePath}?tab=patient`" class="portal-hint-link">
            <span>Mở Sổ khám bệnh</span>
            <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </aside>
      </div>
    </section>

    <!-- Luồng 3 bước đặt lịch -->
    <section v-else class="section-wrap">
      <div class="container">
        <!-- Thanh tiến trình 3 bước -->
        <ol class="stepper" aria-label="Tiến trình đặt lịch 3 bước">
          <li
            v-for="item in bookingQuickSteps"
            :key="item.id"
            class="stepper-item"
            :class="{ done: item.step < currentStep, active: item.step === currentStep }"
          >
            <button
              type="button"
              class="stepper-btn"
              :disabled="item.step > currentStep"
              @click="item.step < currentStep && (currentStep = item.step)"
            >
              <span class="step-circle">
                <Check v-if="item.step < currentStep" :size="16" :stroke-width="2.4" aria-hidden="true" />
                <template v-else>{{ item.step }}</template>
              </span>
              <span class="step-meta">
                <strong>Bước {{ item.step }}: {{ item.label }}</strong>
                <small>{{ item.helper }}</small>
              </span>
            </button>
          </li>
        </ol>

        <p v-if="isLoading" class="state-msg">Đang tải danh sách dịch vụ và bác sĩ...</p>
        <p v-if="loadError" class="state-msg error-msg">{{ loadError }}</p>

        <div class="booking-workspace">
          <!-- Khu vực chính -->
          <div class="booking-card">
            <!-- BƯỚC 1: Chọn dịch vụ / chuyên khoa -->
            <div v-if="currentStep === 1" class="step-panel">
              <div class="panel-head">
                <h2>Bước 1: Chọn dịch vụ hoặc chuyên khoa</h2>
                <p>Giá khám và thời lượng được niêm yết rõ ràng trước khi bạn đặt lịch.</p>
              </div>

              <div class="service-grid" role="list" aria-label="Danh sách dịch vụ đặt lịch">
                <button
                  v-for="service in serviceCards"
                  :key="service.id"
                  type="button"
                  class="service-option"
                  :class="{ selected: selectedService === service.id }"
                  :aria-pressed="selectedService === service.id"
                  @click="chooseService(service.id)"
                >
                  <div class="service-option-top">
                    <span class="service-icon" :class="`tone-${service.tone}`" aria-hidden="true">
                      <component :is="serviceIconMap[service.icon]" :size="20" :stroke-width="2" />
                    </span>
                    <span class="duration-chip">
                      <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                      {{ service.durationLabel }}
                    </span>
                  </div>
                  <strong>{{ service.name }}</strong>
                  <p>{{ service.description }}</p>
                  <div class="service-option-foot">
                    <span class="price-text">{{ service.priceLabel }}</span>
                    <span class="select-cue">
                      {{ selectedService === service.id ? "Đã chọn" : "Chọn dịch vụ" }}
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </span>
                  </div>
                </button>
              </div>

              <p v-if="!isLoading && serviceCards.length === 0" class="empty-msg">
                Hiện chưa có dịch vụ mở đặt lịch trực tuyến. Vui lòng gọi {{ brand.phone }} để được hỗ trợ.
              </p>
            </div>

            <!-- BƯỚC 2: Chọn bác sĩ & ngày giờ khám -->
            <div v-if="currentStep === 2" class="step-panel">
              <div class="panel-head">
                <h2>Bước 2: Chọn bác sĩ và khung giờ khám</h2>
                <p>Chọn bác sĩ bạn mong muốn cùng ngày giờ phù hợp để không phải chờ đợi.</p>
              </div>

              <div class="sub-block">
                <div class="sub-block-head">
                  <h3>1. Chọn bác sĩ phụ trách</h3>
                  <div class="filter-pills" role="group" aria-label="Sắp xếp danh sách bác sĩ">
                    <button
                      type="button"
                      :class="{ active: doctorFilterMode === 'all' }"
                      @click="doctorFilterMode = 'all'"
                    >
                      Tất cả
                    </button>
                    <button
                      type="button"
                      :class="{ active: doctorFilterMode === 'earliest' }"
                      @click="doctorFilterMode = 'earliest'"
                    >
                      <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                      Sớm nhất
                    </button>
                    <button
                      type="button"
                      :class="{ active: doctorFilterMode === 'rating' }"
                      @click="doctorFilterMode = 'rating'"
                    >
                      <Star :size="13" :stroke-width="2" aria-hidden="true" />
                      Đánh giá cao
                    </button>
                  </div>
                </div>

                <div class="doctor-list">
                  <button
                    v-for="doctor in visibleDoctorCards"
                    :key="doctor.id"
                    type="button"
                    class="doctor-option"
                    :class="{ selected: selectedDoctor === doctor.id }"
                    :aria-pressed="selectedDoctor === doctor.id"
                    @click="chooseDoctor(doctor.id)"
                  >
                    <span class="doc-avatar">{{ doctor.initials }}</span>
                    <span class="doc-info">
                      <strong>{{ doctor.name }}</strong>
                      <small>{{ doctor.specialty }}</small>
                      <em>
                        <Star :size="12" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                        {{ doctor.ratingLabel }} · {{ doctor.nextSlot }}
                      </em>
                    </span>
                    <span class="check-radio" aria-hidden="true">
                      <Check v-if="selectedDoctor === doctor.id" :size="14" :stroke-width="2.5" />
                    </span>
                  </button>
                </div>
              </div>

              <div class="sub-block">
                <h3>2. Chọn ngày khám</h3>
                <div class="date-row" role="group" aria-label="Chọn ngày khám">
                  <button
                    v-for="item in dateOptions"
                    :key="item.value"
                    type="button"
                    class="date-chip"
                    :class="{ selected: selectedDate === item.value }"
                    :aria-pressed="selectedDate === item.value"
                    @click="chooseDate(item.value)"
                  >
                    <span>{{ item.weekday }}</span>
                    <strong>{{ item.label }}</strong>
                  </button>
                </div>
              </div>

              <div class="sub-block">
                <h3>3. Chọn khung giờ còn trống</h3>
                <div class="slot-grid" role="group" aria-label="Chọn giờ khám">
                  <button
                    v-for="slot in timeSlots"
                    :key="slot"
                    type="button"
                    class="slot-chip"
                    :class="{ selected: selectedTime === slot, unavailable: unavailableSlots.has(slot) }"
                    :disabled="unavailableSlots.has(slot)"
                    :aria-pressed="selectedTime === slot"
                    @click="chooseTime(slot)"
                  >
                    {{ slot }}
                  </button>
                </div>
              </div>
            </div>

            <!-- BƯỚC 3: Thông tin người bệnh & Xác nhận ngay -->
            <div v-if="currentStep === 3" class="step-panel">
              <div class="panel-head">
                <h2>Bước 3: Nhập thông tin & Xác nhận đặt lịch</h2>
                <p>Chỉ cần Họ tên và Số điện thoại để phòng khám xác nhận lịch hẹn — hoàn toàn không cần đăng nhập.</p>
              </div>

              <form class="patient-form" @submit.prevent="submitBooking">
                <div class="form-grid">
                  <label class="field">
                    <span>Họ và tên người khám *</span>
                    <input
                      v-model="patientName"
                      type="text"
                      autocomplete="name"
                      placeholder="Ví dụ: Nguyễn Minh Anh"
                      required
                    />
                  </label>
                  <label class="field">
                    <span>Số điện thoại liên hệ *</span>
                    <input
                      v-model="patientPhone"
                      type="tel"
                      autocomplete="tel"
                      placeholder="Ví dụ: 0901 234 567"
                      required
                    />
                  </label>
                  <label class="field">
                    <span>Ngày sinh (không bắt buộc)</span>
                    <input v-model="patientBirthDate" type="date" autocomplete="bday" />
                  </label>
                </div>

                <div class="insurance-card">
                  <button
                    type="button"
                    class="insurance-toggle"
                    :aria-pressed="usesInsurance"
                    @click="usesInsurance = !usesInsurance"
                  >
                    <span class="ins-label">
                      <ShieldCheck :size="18" :stroke-width="2" aria-hidden="true" />
                      <span>Sử dụng thẻ BHYT hoặc Bảo hiểm sức khỏe</span>
                    </span>
                    <span class="switch-pill" :class="{ on: usesInsurance }" aria-hidden="true"></span>
                  </button>

                  <div v-if="usesInsurance" class="insurance-fields">
                    <label class="field">
                      <span>Đơn vị bảo hiểm</span>
                      <select v-model="insuranceProvider">
                        <option>BHYT</option>
                        <option>Bảo Việt</option>
                        <option>Manulife</option>
                        <option>PVI Care</option>
                        <option>Prudential</option>
                      </select>
                    </label>
                    <label class="field">
                      <span>Mã số thẻ / Hợp đồng</span>
                      <input v-model="insuranceCode" type="text" placeholder="Nhập mã thẻ bảo hiểm (nếu có)" />
                    </label>
                  </div>
                </div>

                <label class="field">
                  <span>Triệu chứng hoặc lưu ý cho bác sĩ (không bắt buộc)</span>
                  <textarea
                    v-model="patientNote"
                    rows="3"
                    placeholder="Mô tả ngắn triệu chứng đang gặp hoặc yêu cầu đặc biệt..."
                  ></textarea>
                </label>

                <div class="payment-note">
                  <Info :size="18" :stroke-width="2" aria-hidden="true" />
                  <span>Không cần đặt cọc trước. Bạn thanh toán trực tiếp tại quầy sau khi hoàn tất khám.</span>
                </div>

                <p v-if="submitError" class="state-msg error-msg" role="alert">{{ submitError }}</p>
              </form>
            </div>

            <!-- Thanh điều hướng bước -->
            <div class="step-actions">
              <button v-if="currentStep > 1" type="button" class="btn-secondary" @click="goPrevStep">
                <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Quay lại bước trước</span>
              </button>
              <RouterLink v-else :to="homeRoutePath" class="btn-secondary">
                <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Quay lại Trang chủ</span>
              </RouterLink>

              <button
                v-if="currentStep === 1"
                type="button"
                class="btn-primary"
                :disabled="!canGoStep2"
                @click="goNextStep"
              >
                <span>Tiếp tục chọn bác sĩ & giờ</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </button>

              <button
                v-else-if="currentStep === 2"
                type="button"
                class="btn-primary"
                :disabled="!canGoStep3"
                @click="goNextStep"
              >
                <span>Tiếp tục nhập thông tin</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </button>

              <button
                v-else
                type="button"
                class="btn-primary"
                :disabled="!canSubmit || isSubmitting"
                @click="submitBooking"
              >
                <CheckCircle2 :size="17" :stroke-width="2" aria-hidden="true" />
                <span>{{ isSubmitting ? "Đang xác nhận lịch hẹn..." : "Xác nhận đặt lịch ngay" }}</span>
              </button>
            </div>
          </div>

          <!-- Cột tóm tắt lịch hẹn -->
          <aside class="summary-sidebar" aria-label="Tóm tắt lịch hẹn">
            <div class="summary-box">
              <h3>Tóm tắt lịch hẹn</h3>
              <div class="summary-list">
                <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
                  <span>{{ row.label }}</span>
                  <strong>{{ row.value }}</strong>
                </div>
              </div>
              <div class="summary-guarantees">
                <span>
                  <CheckCircle2 :size="15" :stroke-width="2" aria-hidden="true" />
                  Không cần tạo tài khoản
                </span>
                <span>
                  <ShieldCheck :size="15" :stroke-width="2" aria-hidden="true" />
                  Miễn phí đổi/hủy trước 2 giờ
                </span>
              </div>
            </div>
          </aside>
        </div>
      </div>
    </section>

    <PublicSiteFooter
      :brand-name="brand.brandName"
      :phone="brand.phone"
      :email="brand.email"
      :address="brand.address"
    />
  </main>
</template>

<style scoped>
.booking-public {
  min-height: 100vh;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.booking-hero {
  padding: 40px 0 32px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-center {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.hero-pill {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 6px 14px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
}

.hero-center h1 {
  margin: 0;
  font-size: clamp(28px, 3.8vw, 40px);
  line-height: 1.25;
  font-weight: 800;
}

.hero-center p {
  margin: 0;
  max-width: 620px;
  color: #475569;
  font-size: 15.5px;
  line-height: 1.6;
}

.section-wrap {
  padding: 36px 0 64px;
}

/* 3-Step Stepper */
.stepper {
  list-style: none;
  margin: 0 0 28px;
  padding: 0;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.stepper-btn {
  width: 100%;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 16px 18px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
}

.stepper-btn:disabled {
  cursor: default;
}

.stepper-item.active .stepper-btn {
  border-color: #0D9488;
  background: #F0FDFA;
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.12);
}

.stepper-item.done .stepper-btn {
  border-color: #99F6E4;
  background: #FFFFFF;
}

.step-circle {
  width: 34px;
  height: 34px;
  border-radius: 999px;
  display: grid;
  place-items: center;
  background: #F1F5F9;
  color: #475569;
  font-size: 14px;
  font-weight: 800;
  flex-shrink: 0;
}

.stepper-item.active .step-circle,
.stepper-item.done .step-circle {
  background: #0D9488;
  color: #FFFFFF;
}

.step-meta {
  display: grid;
  gap: 2px;
}

.step-meta strong {
  font-size: 14px;
  color: #0F172A;
}

.step-meta small {
  font-size: 12px;
  color: #64748B;
}

.booking-workspace {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 340px;
  gap: 24px;
  align-items: start;
}

.booking-card,
.summary-box,
.confirm-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: clamp(20px, 3vw, 32px);
  box-shadow: 0 6px 24px rgba(15, 23, 42, 0.04);
}

.step-panel {
  display: grid;
  gap: 24px;
}

.panel-head h2 {
  margin: 0 0 6px;
  font-size: 22px;
  font-weight: 800;
}

.panel-head p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
}

/* Step 1 Services */
.service-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.service-option {
  display: grid;
  gap: 10px;
  padding: 18px;
  border-radius: 16px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 150ms ease, box-shadow 150ms ease, background-color 150ms ease;
}

.service-option:hover {
  border-color: #5EEAD4;
  background: #F8FAFC;
}

.service-option.selected {
  border-color: #0D9488;
  background: #F0FDFA;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.12);
}

.service-option-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.service-icon {
  width: 40px;
  height: 40px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  background: #CCFBF1;
  color: #0F766E;
}

.service-icon.tone-rose { background: #FFE4E6; color: #BE123C; }
.service-icon.tone-violet { background: #EDE9FE; color: #6D28D9; }
.service-icon.tone-amber { background: #FEF3C7; color: #B45309; }
.service-icon.tone-emerald { background: #D1FAE5; color: #047857; }
.service-icon.tone-sky { background: #E0F2FE; color: #0369A1; }

.duration-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.service-option strong {
  font-size: 16px;
  color: #0F172A;
}

.service-option p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #475569;
}

.service-option-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.price-text {
  font-size: 16px;
  font-weight: 800;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.select-cue {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-size: 13px;
  font-weight: 700;
  color: #0D9488;
}

/* Step 2 Doctor & Schedule */
.sub-block {
  display: grid;
  gap: 12px;
}

.sub-block-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.sub-block h3 {
  margin: 0;
  font-size: 16px;
  font-weight: 700;
  color: #0F172A;
}

.filter-pills {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.filter-pills button {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 6px 12px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #475569;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.filter-pills button.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.doctor-list {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.doctor-option {
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 16px;
  border-radius: 14px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
}

.doctor-option.selected {
  border-color: #0D9488;
  background: #F0FDFA;
}

.doc-avatar {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-weight: 800;
  flex-shrink: 0;
}

.doc-info {
  min-width: 0;
  flex: 1;
  display: grid;
  gap: 2px;
}

.doc-info strong {
  font-size: 14.5px;
  color: #0F172A;
}

.doc-info small {
  font-size: 12.5px;
  font-weight: 600;
  color: #0F766E;
}

.doc-info em {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-style: normal;
  font-size: 12px;
  color: #64748B;
}

.doc-info em svg {
  color: #F59E0B;
}

.check-radio {
  width: 22px;
  height: 22px;
  border-radius: 999px;
  border: 2px solid #CBD5E1;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.doctor-option.selected .check-radio {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.date-row {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
}

.date-chip {
  display: grid;
  justify-items: center;
  gap: 3px;
  padding: 12px 6px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  font: inherit;
  cursor: pointer;
}

.date-chip span {
  font-size: 11.5px;
  color: #64748B;
}

.date-chip strong {
  font-size: 14px;
  color: #0F172A;
}

.date-chip.selected {
  border-color: #0D9488;
  background: #0D9488;
}

.date-chip.selected span,
.date-chip.selected strong {
  color: #FFFFFF;
}

.slot-grid {
  display: grid;
  grid-template-columns: repeat(6, minmax(0, 1fr));
  gap: 10px;
}

.slot-chip {
  min-height: 44px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
}

.slot-chip:hover:not(:disabled) {
  border-color: #0D9488;
  background: #F0FDFA;
}

.slot-chip.selected {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.slot-chip.unavailable {
  background: #F1F5F9;
  border-color: #E2E8F0;
  color: #94A3B8;
  text-decoration: line-through;
  cursor: not-allowed;
}

/* Step 3 Patient Form */
.patient-form {
  display: grid;
  gap: 18px;
}

.form-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.field {
  display: grid;
  gap: 6px;
}

.field span {
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.field input,
.field select,
.field textarea {
  width: 100%;
  box-sizing: border-box;
  border: 1px solid var(--color-input-border, #CBD5E1);
  border-radius: 12px;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14.5px;
  padding: 11px 14px;
}

.field input:focus,
.field select:focus,
.field textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.insurance-card {
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  background: #F8FAFC;
  padding: 14px 16px;
  display: grid;
  gap: 14px;
}

.insurance-toggle {
  width: 100%;
  border: 0;
  background: transparent;
  padding: 0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  font: inherit;
  cursor: pointer;
}

.ins-label {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 14px;
  font-weight: 700;
  color: #0F172A;
}

.ins-label svg {
  color: #0D9488;
}

.switch-pill {
  width: 44px;
  height: 24px;
  border-radius: 999px;
  background: #CBD5E1;
  position: relative;
  transition: background-color 150ms ease;
}

.switch-pill::after {
  content: "";
  position: absolute;
  top: 3px;
  left: 3px;
  width: 18px;
  height: 18px;
  border-radius: 999px;
  background: #FFFFFF;
  transition: transform 150ms ease;
}

.switch-pill.on {
  background: #0D9488;
}

.switch-pill.on::after {
  transform: translateX(20px);
}

.insurance-fields {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.payment-note {
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 14px 16px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13.5px;
  line-height: 1.55;
}

.payment-note svg {
  flex-shrink: 0;
  margin-top: 2px;
}

/* Actions */
.step-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-top: 28px;
  padding-top: 20px;
  border-top: 1px solid #E2E8F0;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 999px;
  font: inherit;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
}

.btn-primary {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

.btn-primary:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.btn-secondary:hover {
  border-color: #0D9488;
  color: #0F766E;
}

/* Summary Sidebar */
.summary-sidebar {
  position: sticky;
  top: 96px;
}

.summary-box {
  display: grid;
  gap: 16px;
}

.summary-box h3,
.confirm-card h3 {
  margin: 0;
  font-size: 17px;
  font-weight: 700;
}

.summary-list {
  display: grid;
  gap: 10px;
}

.summary-row {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding-bottom: 10px;
  border-bottom: 1px solid #F1F5F9;
  font-size: 13.5px;
}

.summary-row span {
  color: #64748B;
}

.summary-row strong {
  color: #0F172A;
  text-align: right;
}

.summary-row.strong {
  border-bottom: 0;
  padding-top: 4px;
  font-size: 15.5px;
}

.summary-row.strong strong {
  color: #0F766E;
  font-size: 18px;
  font-variant-numeric: tabular-nums;
}

.summary-guarantees {
  display: grid;
  gap: 8px;
  padding-top: 12px;
  border-top: 1px solid #E2E8F0;
}

.summary-guarantees span {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  font-size: 13px;
  font-weight: 600;
  color: #475569;
}

.summary-guarantees svg {
  color: #0D9488;
}

/* Result Page */
.result-shell {
  max-width: 740px;
  display: grid;
  gap: 20px;
}

.success-banner {
  display: flex;
  align-items: flex-start;
  gap: 16px;
  padding: 24px;
  border-radius: 20px;
  background: #F0FDFA;
  border: 1px solid #5EEAD4;
}

.success-icon {
  width: 52px;
  height: 52px;
  border-radius: 16px;
  background: #0D9488;
  color: #FFFFFF;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.success-banner h2 {
  margin: 0 0 6px;
  font-size: 22px;
  color: #0F172A;
}

.success-banner p {
  margin: 0 0 10px;
  color: #334155;
  font-size: 14.5px;
}

.booking-code {
  display: inline-block;
  padding: 5px 12px;
  border-radius: 999px;
  background: #FFFFFF;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-family: "JetBrains Mono", monospace;
}

.result-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 20px;
}

.portal-hint-card {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 16px;
  padding: 20px 24px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
}

.portal-hint-icon {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  background: #EFF8FF;
  color: #0284C7;
  display: grid;
  place-items: center;
}

.portal-hint-card h3 {
  margin: 0 0 4px;
  font-size: 15.5px;
}

.portal-hint-card p {
  margin: 0;
  font-size: 13.5px;
  color: #475569;
}

.portal-hint-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.state-msg {
  margin: 0 0 16px;
  font-size: 14px;
  font-weight: 600;
  color: #0F766E;
}

.error-msg {
  color: #DC2626;
}

.empty-msg {
  margin: 0;
  color: #64748B;
}

@media (max-width: 980px) {
  .booking-workspace {
    grid-template-columns: 1fr;
  }

  .summary-sidebar {
    position: static;
  }

  .stepper {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .service-grid,
  .doctor-list,
  .form-grid,
  .insurance-fields {
    grid-template-columns: 1fr;
  }

  .date-row {
    grid-template-columns: repeat(4, minmax(0, 1fr));
  }

  .slot-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }

  .portal-hint-card {
    grid-template-columns: 1fr;
    justify-items: start;
  }
}
</style>
