<script setup lang="ts">
import {
  Activity,
  AlertCircle,
  Apple,
  ArrowLeft,
  ArrowRight,
  BookHeart,
  Calendar,
  CalendarClock,
  Check,
  CheckCircle2,
  ChevronUp,
  Clock,
  Copy,
  FlaskConical,
  HeartPulse,
  Info,
  MapPin,
  Phone,
  Printer,
  RefreshCw,
  ScanLine,
  Search,
  ShieldCheck,
  Smile,
  Sparkles,
  Star,
  Stethoscope,
  Sun,
  UserRound,
  Users,
  X
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { Appointment, ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  bookingQuickSteps,
  buildBookingSummaryRows,
  buildUpcomingScheduleDays,
  createBookingManagementRequestDraft,
  doesDoctorMatchService,
  formatBookingPrice,
  formatVietnameseDate,
  formatVietnameseFullDate,
  loadStoredPublicBookings,
  maskBookingPhone,
  parseLocalIsoDate,
  resolveDoctorSeedMeta,
  saveStoredPublicBookings,
  toBookingDoctorCards,
  toBookingSpecialtyCards,
  validateVietnamesePhone,
  type StoredPublicBooking
} from "../components/publicBookingV3Model";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { normalizeVietnameseSearchText, type PublicServiceIconKey } from "../components/publicServicesV3Model";
import { authLoginRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type BookingMode = "book" | "manage";
type BookingTargetType = "self" | "relative";
type PatientGender = "Nữ" | "Nam" | "Khác";
type DoctorFilterMode = "all" | "matched" | "earliest" | "rating";

const route = useRoute();
const workspaceAnchorRef = ref<HTMLElement | null>(null);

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

const genderOptions: readonly PatientGender[] = ["Nữ", "Nam", "Khác"];
const relationshipOptions = ["Con cái", "Vợ / Chồng", "Cha / Mẹ", "Người thân khác"] as const;
const cancelReasonOptions = [
  "Có việc đột xuất",
  "Muốn đổi sang ngày khác",
  "Đã chọn nhầm dịch vụ / bác sĩ",
  "Triệu chứng đã thuyên giảm"
] as const;

const baseUpcomingDays = buildUpcomingScheduleDays(new Date(), 7, 0);

const routeMode = readQueryParam(route.query.mode);
const routeService = readQueryParam(route.query.service ?? route.query.serviceId);
const routeDoctor = readQueryParam(route.query.doctor);
const routeDate = readQueryParam(route.query.date);
const routeTime = readQueryParam(route.query.time);

const activeMode = ref<BookingMode>(routeMode === "manage" ? "manage" : "book");

// Luồng đặt lịch 3 bước tinh gọn (60 giây — không cần đăng nhập)
const currentStep = ref<1 | 2 | 3>(routeService ? 2 : 1);
const selectedService = ref<string>(routeService);
const selectedDoctor = ref<string>(routeDoctor);
const initialDateValid =
  routeDate && baseUpcomingDays.some((day) => day.isoDate === routeDate)
    ? routeDate
    : baseUpcomingDays[0]?.isoDate ?? "";
const selectedDate = ref<string>(initialDateValid);
const selectedTime = ref<string>(routeTime);

// Tìm kiếm & lọc bước 1 + bước 2
const serviceSearchQuery = ref("");
const selectedServiceCategory = ref("Tất cả");
const doctorFilterMode = ref<DoctorFilterMode>("all");

// Bước 3: Thông tin người bệnh & đặt hộ
const bookingFor = ref<BookingTargetType>("self");
const bookerName = ref("");
const bookerRelation = ref<string>(relationshipOptions[0]);
const patientName = ref("");
const patientPhone = ref("");
const phoneTouched = ref(false);
const patientBirthDate = ref("");
const patientGender = ref<PatientGender>("Nữ");
const patientNote = ref("");
const usesInsurance = ref(false);
const insuranceProvider = ref("BHYT");
const insuranceCode = ref("");

// Mobile Summary Sheet
const mobileSummarySheetOpen = ref(false);

// Xác nhận E-ticket
const submitted = ref(false);
const submittedAppointment = ref<Appointment | null>(null);
const copiedCode = ref(false);
let copyResetTimer: ReturnType<typeof setTimeout> | null = null;

// Tab 2: Tra cứu · Đổi / Hủy lịch hẹn
const recentBookings = ref<StoredPublicBooking[]>([]);
const lookupCode = ref("");
const lookupPhone = ref("");
const lookupFeedback = ref<{ tone: "info" | "success" | "error"; text: string } | null>(null);
const highlightedBookingId = ref<string>("");

const activeManageBookingId = ref<string>("");
const activeManageAction = ref<"reschedule" | "cancel" | null>(null);
const rescheduleDate = ref<string>(baseUpcomingDays[0]?.isoDate ?? "");
const rescheduleTime = ref<string>("");
const selectedCancelReason = ref<string>(cancelReasonOptions[0]);
const customCancelNote = ref("");

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const activeServices = computed(() => services.value.filter((service) => service.status === "active"));
const activeDoctors = computed(() =>
  doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
);

const serviceCards = computed(() => toBookingSpecialtyCards(activeServices.value));
const doctorCards = computed(() => toBookingDoctorCards(activeDoctors.value));

const serviceCategories = computed(() => {
  const unique = new Set(serviceCards.value.map((item) => item.categoryLabel));
  return ["Tất cả", ...Array.from(unique).sort((left, right) => left.localeCompare(right, "vi"))];
});

const selectedServiceItem = computed(() =>
  activeServices.value.find((service) => service.id === selectedService.value)
);
const selectedDoctorItem = computed(() =>
  activeDoctors.value.find((doctor) => doctor.id === selectedDoctor.value)
);

const selectedDoctorSeedOffset = computed(() =>
  selectedDoctorItem.value ? resolveDoctorSeedMeta(selectedDoctorItem.value).seedOffset : 0
);

const upcomingDays = computed(() =>
  buildUpcomingScheduleDays(new Date(), 7, selectedDoctorSeedOffset.value)
);

const activeManageBooking = computed(() =>
  recentBookings.value.find((item) => item.id === activeManageBookingId.value) ?? null
);

const rescheduleUpcomingDays = computed(() => {
  const target = activeManageBooking.value;
  if (!target) {
    return baseUpcomingDays;
  }
  const matchedDoctor = activeDoctors.value.find((doc) => doc.id === target.doctorId);
  const seedOffset = matchedDoctor ? resolveDoctorSeedMeta(matchedDoctor).seedOffset : 0;
  return buildUpcomingScheduleDays(new Date(), 7, seedOffset);
});

const preselectedDoctorCard = computed(() =>
  selectedDoctor.value ? doctorCards.value.find((card) => card.id === selectedDoctor.value) ?? null : null
);

const filteredServiceCards = computed(() => {
  const query = normalizeVietnameseSearchText(serviceSearchQuery.value);
  const filtered = serviceCards.value.filter((card) => {
    if (selectedServiceCategory.value !== "Tất cả" && card.categoryLabel !== selectedServiceCategory.value) {
      return false;
    }
    if (query) {
      const haystack = normalizeVietnameseSearchText(`${card.name} ${card.categoryLabel} ${card.description}`);
      if (!haystack.includes(query)) {
        return false;
      }
    }
    return true;
  });

  if (!selectedDoctorItem.value) {
    return filtered;
  }

  return [...filtered].sort((left, right) => {
    const leftSvc = activeServices.value.find((svc) => svc.id === left.id);
    const rightSvc = activeServices.value.find((svc) => svc.id === right.id);
    const leftMatch = doesDoctorMatchService(selectedDoctorItem.value!, leftSvc) ? 1 : 0;
    const rightMatch = doesDoctorMatchService(selectedDoctorItem.value!, rightSvc) ? 1 : 0;
    return rightMatch - leftMatch;
  });
});

function isServiceMatchingPreselectedDoctor(serviceId: string): boolean {
  if (!selectedDoctorItem.value) return false;
  const svc = activeServices.value.find((item) => item.id === serviceId);
  return doesDoctorMatchService(selectedDoctorItem.value, svc);
}

function isDoctorCardMatchingSelectedService(doctorId: string): boolean {
  if (!selectedServiceItem.value) return false;
  const staff = activeDoctors.value.find((item) => item.id === doctorId);
  return staff ? doesDoctorMatchService(staff, selectedServiceItem.value) : false;
}

const hasMatchingDoctors = computed(() =>
  doctorCards.value.some((card) => isDoctorCardMatchingSelectedService(card.id))
);

const visibleDoctorCards = computed(() => {
  let list = [...doctorCards.value];

  if (doctorFilterMode.value === "matched" && hasMatchingDoctors.value) {
    list = list.filter((card) => isDoctorCardMatchingSelectedService(card.id));
  }

  if (doctorFilterMode.value === "earliest") {
    return list.sort((left, right) => Number(right.hasTodaySlot) - Number(left.hasTodaySlot));
  }

  if (doctorFilterMode.value === "rating") {
    return list.sort(
      (left, right) => right.ratingScore - left.ratingScore || right.reviewCount - left.reviewCount
    );
  }

  // Mặc định: đưa bác sĩ đúng chuyên khoa lên trước
  return list.sort((left, right) => {
    const leftMatch = isDoctorCardMatchingSelectedService(left.id) ? 1 : 0;
    const rightMatch = isDoctorCardMatchingSelectedService(right.id) ? 1 : 0;
    return rightMatch - leftMatch;
  });
});

const activeDayObject = computed(
  () => upcomingDays.value.find((day) => day.isoDate === selectedDate.value) ?? upcomingDays.value[0] ?? null
);

const activeDayUnavailableSet = computed(() => new Set(activeDayObject.value?.unavailableSlots ?? []));

const rescheduleDayObject = computed(
  () =>
    rescheduleUpcomingDays.value.find((day) => day.isoDate === rescheduleDate.value)
    ?? rescheduleUpcomingDays.value[0]
    ?? null
);

const rescheduleUnavailableSet = computed(() => new Set(rescheduleDayObject.value?.unavailableSlots ?? []));

const phoneValidation = computed(() => validateVietnamesePhone(patientPhone.value));
const showPhoneError = computed(() => phoneTouched.value && !phoneValidation.value.valid);

const canGoStep2 = computed(() => Boolean(selectedServiceItem.value));
const canGoStep3 = computed(() => Boolean(selectedDoctorItem.value && selectedDate.value && selectedTime.value));
const canSubmit = computed(() => {
  const baseValid = Boolean(
    selectedServiceItem.value
    && selectedDoctorItem.value
    && selectedDate.value
    && selectedTime.value
    && patientName.value.trim().length >= 2
    && phoneValidation.value.valid
  );
  if (!baseValid) return false;
  if (bookingFor.value === "relative" && bookerName.value.trim().length < 2) {
    return false;
  }
  return true;
});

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

const activeStepMeta = computed(
  () => bookingQuickSteps.find((item) => item.step === currentStep.value) ?? bookingQuickSteps[0]
);

const mobileSummaryTopLine = computed(() => {
  if (selectedServiceItem.value) {
    return selectedServiceItem.value.name;
  }
  return "Chưa chọn dịch vụ";
});

const mobileSummarySubLine = computed(() => {
  const parts: string[] = [];
  if (selectedServiceItem.value) {
    parts.push(formatBookingPrice(selectedServiceItem.value.price, selectedServiceItem.value.currency));
  }
  if (selectedTime.value && selectedDate.value) {
    parts.push(`${selectedTime.value} · ${formatVietnameseDate(selectedDate.value)}`);
  } else if (selectedDoctorItem.value) {
    parts.push(selectedDoctorItem.value.fullName);
  }
  return parts.join(" · ") || "Không cần tài khoản";
});

const submittedTicketDateTime = computed(() => {
  const dateIso = submittedAppointment.value?.date || selectedDate.value;
  const rawTime = submittedAppointment.value?.startTime || selectedTime.value;
  const displayTime = rawTime ? rawTime.slice(0, 5) : "--:--";
  return `${displayTime} · ${formatVietnameseFullDate(dateIso)}`;
});

const submittedBookingCode = computed(() => submittedAppointment.value?.id ?? "");

const qrMatrixCells = computed(() => buildCheckInQrCells(submittedBookingCode.value || "CLINICOS-TIEPDON"));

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
    selectedDoctor.value = resolveRecommendedDoctorId(items);
  }
});

watch(
  () => route.query.mode,
  (nextMode) => {
    if (readQueryParam(nextMode) === "manage") {
      activeMode.value = "manage";
    }
  }
);

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && mobileSummarySheetOpen.value) {
    mobileSummarySheetOpen.value = false;
  }
}

async function loadBookingCatalog() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [snapshotRes, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);

    settings.value = snapshotRes.data.settings;
    services.value = serviceResult.items;
    doctors.value = staffResult.items;

    // Chỉ tự chọn bác sĩ nếu đã có dịch vụ ở Bước 2 mà chưa có bác sĩ
    if (currentStep.value === 2 && !selectedDoctor.value && activeDoctors.value.length > 0) {
      selectedDoctor.value = resolveRecommendedDoctorId(activeDoctors.value);
    }

    // Xác thực khung giờ truyền từ URL không nằm trong khung giờ đã kín
    if (selectedTime.value && activeDayUnavailableSet.value.has(selectedTime.value)) {
      selectedTime.value = "";
    }
  } catch {
    loadError.value = "Không thể tải danh sách dịch vụ và bác sĩ lúc này. Vui lòng thử lại sau giây lát.";
  } finally {
    isLoading.value = false;
  }
}

onMounted(() => {
  recentBookings.value = loadStoredPublicBookings();
  void loadBookingCatalog();
  window.addEventListener("keydown", handleKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", handleKeydown);
  if (copyResetTimer) {
    clearTimeout(copyResetTimer);
  }
});

function readQueryParam(value: unknown): string {
  const raw = Array.isArray(value) ? value[0] : value;
  return typeof raw === "string" ? raw.trim() : "";
}

function resolveRecommendedDoctorId(items: readonly StaffMember[]): string {
  if (items.length === 0) return "";
  if (selectedServiceItem.value) {
    const matched = items.find((doc) => doesDoctorMatchService(doc, selectedServiceItem.value));
    if (matched) return matched.id;
  }
  return items[0].id;
}

function scrollWorkspaceTop() {
  void nextTick(() => {
    workspaceAnchorRef.value?.scrollIntoView({ behavior: "smooth", block: "start" });
  });
}

function chooseService(serviceId: string) {
  selectedService.value = serviceId;
  if (!selectedDoctor.value && activeDoctors.value.length > 0) {
    selectedDoctor.value = resolveRecommendedDoctorId(activeDoctors.value);
  }
  currentStep.value = 2;
  scrollWorkspaceTop();
}

function chooseDoctor(doctorId: string) {
  selectedDoctor.value = doctorId;
  const targetDoc = activeDoctors.value.find((doc) => doc.id === doctorId);
  if (targetDoc && selectedTime.value) {
    const meta = resolveDoctorSeedMeta(targetDoc);
    const matchingDay = meta.scheduleDays.find((day) => day.isoDate === selectedDate.value);
    if (matchingDay && matchingDay.unavailableSlots.includes(selectedTime.value)) {
      selectedTime.value = "";
    }
  }
}

function chooseDate(isoDate: string) {
  selectedDate.value = isoDate;
  const targetDay = upcomingDays.value.find((day) => day.isoDate === isoDate);
  if (targetDay && targetDay.unavailableSlots.includes(selectedTime.value)) {
    selectedTime.value = "";
  }
}

function chooseTime(slot: string) {
  if (activeDayUnavailableSet.value.has(slot)) return;
  selectedTime.value = slot;
}

function goStep(step: 1 | 2 | 3) {
  if (step === 2 && !canGoStep2.value) return;
  if (step === 3 && !canGoStep3.value) return;
  if (step === 2 && !selectedDoctor.value && activeDoctors.value.length > 0) {
    selectedDoctor.value = resolveRecommendedDoctorId(activeDoctors.value);
  }
  currentStep.value = step;
  scrollWorkspaceTop();
}

function goNextStep() {
  if (currentStep.value === 1 && canGoStep2.value) {
    goStep(2);
  } else if (currentStep.value === 2 && canGoStep3.value) {
    goStep(3);
  }
}

function goPrevStep() {
  if (currentStep.value > 1) {
    currentStep.value = (currentStep.value - 1) as 1 | 2 | 3;
    scrollWorkspaceTop();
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
  phoneTouched.value = true;
  const service = selectedServiceItem.value;
  const doctor = selectedDoctorItem.value;
  if (!service || !doctor || !canSubmit.value) {
    if (!phoneValidation.value.valid) {
      submitError.value = phoneValidation.value.message;
    } else if (bookingFor.value === "relative" && bookerName.value.trim().length < 2) {
      submitError.value = "Vui lòng nhập họ tên người đặt hộ lịch khám.";
    }
    return;
  }

  submitError.value = "";
  isSubmitting.value = true;

  const composedNotes = [
    bookingFor.value === "relative"
      ? `Đặt hộ người thân: ${bookerName.value.trim()} (${bookerRelation.value})`
      : "",
    `Giới tính: ${patientGender.value}`,
    patientBirthDate.value ? `Ngày sinh: ${formatVietnameseDate(patientBirthDate.value)}` : "",
    usesInsurance.value ? `Bảo hiểm: ${insuranceProvider.value} ${insuranceCode.value}`.trim() : "",
    patientNote.value.trim()
  ]
    .filter(Boolean)
    .join(" | ");

  try {
    const result = await publicWebsiteClient.createAppointment({
      patientName: patientName.value.trim(),
      patientPhone: phoneValidation.value.normalized,
      serviceId: service.id,
      serviceName: service.name,
      staffId: doctor.id,
      staffName: doctor.fullName,
      date: selectedDate.value,
      startTime: normalizeTimeForApi(selectedTime.value),
      endTime: addMinutesToTime(selectedTime.value, service.duration),
      source: "online",
      notes: composedNotes
    });

    submittedAppointment.value = result.data;
    submitted.value = true;

    const storedRecord: StoredPublicBooking = {
      id: result.data.id,
      patientName: patientName.value.trim(),
      patientPhone: phoneValidation.value.normalized,
      serviceId: service.id,
      serviceName: service.name,
      doctorId: doctor.id,
      doctorName: doctor.fullName,
      date: selectedDate.value,
      time: selectedTime.value,
      priceLabel: formatBookingPrice(service.price, service.currency),
      usesInsurance: usesInsurance.value,
      notes: composedNotes,
      status: "confirmed",
      updatedAt: new Date().toISOString()
    };

    const nextList = [storedRecord, ...recentBookings.value.filter((item) => item.id !== storedRecord.id)];
    recentBookings.value = nextList;
    saveStoredPublicBookings(nextList);

    scrollWorkspaceTop();
  } catch {
    submitError.value = "Không thể xác nhận lịch hẹn lúc này. Vui lòng kiểm tra kết nối và thử lại.";
  } finally {
    isSubmitting.value = false;
  }
}

async function copyBookingCode() {
  const code = submittedBookingCode.value;
  if (!code) return;
  try {
    if (typeof navigator !== "undefined" && navigator.clipboard) {
      await navigator.clipboard.writeText(code);
    }
    copiedCode.value = true;
    if (copyResetTimer) clearTimeout(copyResetTimer);
    copyResetTimer = setTimeout(() => {
      copiedCode.value = false;
    }, 2500);
  } catch {
    copiedCode.value = false;
  }
}

function printBookingTicket() {
  if (typeof window !== "undefined") {
    window.print();
  }
}

function openSubmittedInManageTab() {
  const code = submittedBookingCode.value;
  activeMode.value = "manage";
  highlightedBookingId.value = code;
  if (code) {
    lookupCode.value = code;
    lookupPhone.value = phoneValidation.value.normalized || patientPhone.value;
    openReschedulePanel(code);
  }
  scrollWorkspaceTop();
}

function resetBooking() {
  activeMode.value = "book";
  currentStep.value = 1;
  selectedService.value = "";
  selectedDoctor.value = "";
  selectedDate.value = upcomingDays.value[0]?.isoDate ?? "";
  selectedTime.value = "";
  bookingFor.value = "self";
  bookerName.value = "";
  bookerRelation.value = relationshipOptions[0];
  patientName.value = "";
  patientPhone.value = "";
  phoneTouched.value = false;
  patientBirthDate.value = "";
  patientGender.value = "Nữ";
  patientNote.value = "";
  usesInsurance.value = false;
  insuranceCode.value = "";
  submitError.value = "";
  submittedAppointment.value = null;
  submitted.value = false;
  scrollWorkspaceTop();
}

// Tab 2: Tra cứu · Đổi / Hủy lịch hẹn
function handleBookingLookup() {
  const code = lookupCode.value.trim();
  const phoneCheck = validateVietnamesePhone(lookupPhone.value);

  if (!code) {
    lookupFeedback.value = { tone: "error", text: "Vui lòng nhập mã lịch hẹn bạn đã nhận khi đặt lịch." };
    return;
  }
  if (!phoneCheck.valid) {
    lookupFeedback.value = { tone: "error", text: phoneCheck.message };
    return;
  }

  const existing = recentBookings.value.find(
    (item) =>
      item.id.toLowerCase() === code.toLowerCase()
      && validateVietnamesePhone(item.patientPhone).normalized === phoneCheck.normalized
  );

  if (existing) {
    highlightedBookingId.value = existing.id;
    lookupFeedback.value = {
      tone: "success",
      text: `Đã tìm thấy lịch hẹn ${existing.id}. Bạn có thể đổi ngày giờ hoặc hủy lịch ngay bên dưới.`
    };
    return;
  }

  const fallbackRecord: StoredPublicBooking = {
    id: code,
    patientName: "Quý khách hàng",
    patientPhone: phoneCheck.normalized,
    serviceId: activeServices.value[0]?.id ?? "",
    serviceName: activeServices.value[0]?.name ?? "Khám chuyên khoa theo lịch hẹn",
    doctorId: activeDoctors.value[0]?.id ?? "",
    doctorName: activeDoctors.value[0]?.fullName ?? "Bác sĩ phụ trách theo phân công",
    date: upcomingDays.value[0]?.isoDate ?? "",
    time: upcomingDays.value[0]?.slots[0] ?? "09:00",
    priceLabel: activeServices.value[0]
      ? formatBookingPrice(activeServices.value[0].price, activeServices.value[0].currency)
      : "Theo bảng giá phòng khám",
    usesInsurance: false,
    notes: "",
    status: "confirmed",
    updatedAt: new Date().toISOString()
  };

  recentBookings.value = [fallbackRecord, ...recentBookings.value];
  saveStoredPublicBookings(recentBookings.value);
  highlightedBookingId.value = fallbackRecord.id;
  lookupFeedback.value = {
    tone: "info",
    text: `Đã mở hồ sơ tra cứu cho mã ${fallbackRecord.id} (${maskBookingPhone(phoneCheck.normalized)}). Bạn có thể gửi yêu cầu đổi giờ hoặc hủy lịch bên dưới.`
  };
}

function openReschedulePanel(bookingId: string) {
  const target = recentBookings.value.find((item) => item.id === bookingId);
  if (!target) return;
  activeManageBookingId.value = bookingId;
  activeManageAction.value = "reschedule";
  rescheduleDate.value =
    upcomingDays.value.some((day) => day.isoDate === target.date)
      ? target.date
      : upcomingDays.value[0]?.isoDate ?? "";
  rescheduleTime.value = "";
}

function openCancelPanel(bookingId: string) {
  activeManageBookingId.value = bookingId;
  activeManageAction.value = "cancel";
  selectedCancelReason.value = cancelReasonOptions[0];
  customCancelNote.value = "";
}

function closeManagePanel() {
  activeManageBookingId.value = "";
  activeManageAction.value = null;
}

function confirmReschedule(booking: StoredPublicBooking) {
  if (!rescheduleDate.value || !rescheduleTime.value) {
    lookupFeedback.value = { tone: "error", text: "Vui lòng chọn ngày và khung giờ khám mới trước khi xác nhận." };
    return;
  }

  const slotLabel = `${rescheduleTime.value} · ${formatVietnameseDate(rescheduleDate.value)}`;
  const request = createBookingManagementRequestDraft({
    action: "reschedule",
    appointmentId: booking.id,
    patientPhone: booking.patientPhone,
    requestedSlot: slotLabel
  });

  if (!request) return;

  recentBookings.value = recentBookings.value.map((item) =>
    item.id === booking.id
      ? {
          ...item,
          date: rescheduleDate.value,
          time: rescheduleTime.value,
          status: "rescheduled",
          updatedAt: new Date().toISOString()
        }
      : item
  );
  saveStoredPublicBookings(recentBookings.value);
  closeManagePanel();
  lookupFeedback.value = {
    tone: "success",
    text: `Đã ghi nhận đổi lịch hẹn ${request.appointmentId} sang ${slotLabel}. Lễ tân sẽ gửi tin nhắn xác nhận qua số ${request.patientPhoneMasked}.`
  };
}

function confirmCancel(booking: StoredPublicBooking) {
  const reason = customCancelNote.value.trim()
    ? `${selectedCancelReason.value} — ${customCancelNote.value.trim()}`
    : selectedCancelReason.value;

  const request = createBookingManagementRequestDraft({
    action: "cancel",
    appointmentId: booking.id,
    patientPhone: booking.patientPhone,
    cancelReason: reason
  });

  if (!request) return;

  recentBookings.value = recentBookings.value.map((item) =>
    item.id === booking.id
      ? {
          ...item,
          status: "cancelled",
          cancelReason: reason,
          updatedAt: new Date().toISOString()
        }
      : item
  );
  saveStoredPublicBookings(recentBookings.value);
  closeManagePanel();
  lookupFeedback.value = {
    tone: "info",
    text: `Đã hủy lịch hẹn ${request.appointmentId} (lý do: ${reason}). Khi cần khám lại, bạn có thể đặt lịch mới bất cứ lúc nào.`
  };
}

function bookingStatusLabel(status: StoredPublicBooking["status"]): string {
  if (status === "rescheduled") return "Đã đổi giờ";
  if (status === "cancelled") return "Đã hủy lịch";
  return "Đã xác nhận";
}

function formatDateSafe(isoDate: string): string {
  return parseLocalIsoDate(isoDate) ? formatVietnameseDate(isoDate) : isoDate;
}

/**
 * Tạo ma trận mã QR tiếp đón SVG 21×21 ổn định theo mã lịch hẹn.
 */
function buildCheckInQrCells(seedText: string): Array<{ x: number; y: number }> {
  const size = 21;
  const cells: Array<{ x: number; y: number }> = [];
  const isFinderArea = (r: number, c: number) =>
    (r < 7 && c < 7) || (r < 7 && c >= size - 7) || (r >= size - 7 && c < 7);

  const isFinderBlack = (r: number, c: number) => {
    const lr = r >= size - 7 ? r - (size - 7) : r;
    const lc = c >= size - 7 ? c - (size - 7) : c;
    return (
      lr === 0 || lr === 6 || lc === 0 || lc === 6
      || (lr >= 2 && lr <= 4 && lc >= 2 && lc <= 4)
    );
  };

  let hash = 2166136261;
  for (let i = 0; i < seedText.length; i += 1) {
    hash ^= seedText.charCodeAt(i);
    hash = Math.imul(hash, 16777619);
  }

  for (let r = 0; r < size; r += 1) {
    for (let c = 0; c < size; c += 1) {
      if (isFinderArea(r, c)) {
        if (isFinderBlack(r, c)) {
          cells.push({ x: c, y: r });
        }
        continue;
      }
      if (r === 7 || c === 7) continue;
      const bitSeed = (hash ^ ((r + 1) * 73856093) ^ ((c + 1) * 19349663)) >>> 0;
      if (bitSeed % 2 === 0) {
        cells.push({ x: c, y: r });
      }
    }
  }
  return cells;
}
</script>

<template>
  <main class="booking-public" :class="{ 'has-mobile-bar': activeMode === 'book' && !submitted }">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: activeMode === 'manage' ? 'Tra cứu & Đổi / Hủy lịch hẹn' : 'Đặt lịch khám nhanh' }
      ]"
    />

    <!-- Banner tiêu đề + Mode Switcher -->
    <section class="booking-hero" aria-labelledby="booking-main-title">
      <div class="container hero-center">
        <span class="hero-pill">
          <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
          Đặt lịch 3 bước trong 60 giây · Không cần đăng nhập
        </span>
        <h1 id="booking-main-title">
          {{ activeMode === "manage" ? "Tra cứu, đổi giờ hoặc hủy lịch hẹn" : "Đặt lịch khám trực tuyến" }}
        </h1>
        <p>
          {{
            activeMode === "manage"
              ? "Chủ động điều chỉnh ngày giờ khám hoặc hủy lịch miễn phí trước giờ hẹn 2 tiếng."
              : "Chọn dịch vụ, bác sĩ chuyên khoa và khung giờ trống thực tế. Nhận phiếu hẹn điện tử ngay lập tức."
          }}
        </p>

        <!-- Segmented Pill Mode Switcher -->
        <div class="mode-switcher" role="tablist" aria-label="Chế độ đặt lịch và tra cứu">
          <button
            type="button"
            role="tab"
            class="mode-tab"
            :aria-selected="activeMode === 'book'"
            :class="{ active: activeMode === 'book' }"
            @click="activeMode = 'book'"
          >
            <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám mới</span>
          </button>
          <button
            type="button"
            role="tab"
            class="mode-tab"
            :aria-selected="activeMode === 'manage'"
            :class="{ active: activeMode === 'manage' }"
            @click="activeMode = 'manage'"
          >
            <CalendarClock :size="16" :stroke-width="2" aria-hidden="true" />
            <span>Tra cứu · Đổi / Hủy lịch hẹn</span>
            <span v-if="recentBookings.length > 0" class="mode-count-badge">
              {{ recentBookings.length }}
            </span>
          </button>
        </div>
      </div>
    </section>

    <div ref="workspaceAnchorRef" class="workspace-anchor"></div>

    <!-- ========================================================= -->
    <!-- TAB 2: TRA CỨU · ĐỔI / HỦY LỊCH HẸN                       -->
    <!-- ========================================================= -->
    <section v-if="activeMode === 'manage'" class="section-wrap">
      <div class="container manage-shell">
        <div class="manage-card">
          <div class="panel-head">
            <h2>Tra cứu nhanh lịch hẹn của bạn</h2>
            <p>Nhập mã lịch hẹn trên phiếu xác nhận và số điện thoại đã đăng ký để đổi giờ hoặc hủy lịch.</p>
          </div>

          <form class="lookup-form" @submit.prevent="handleBookingLookup">
            <label class="field">
              <span>Mã lịch hẹn *</span>
              <input
                v-model="lookupCode"
                type="text"
                class="mono-input"
                placeholder="Nhập mã lịch hẹn trên phiếu xác nhận"
              />
            </label>
            <label class="field">
              <span>Số điện thoại đã đặt *</span>
              <input
                v-model="lookupPhone"
                type="tel"
                placeholder="Ví dụ: 0901 234 567"
              />
            </label>
            <button type="submit" class="btn-primary lookup-submit-btn">
              <Search :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Tra cứu lịch hẹn</span>
            </button>
          </form>

          <div
            v-if="lookupFeedback"
            class="feedback-banner"
            :class="`tone-${lookupFeedback.tone}`"
            role="status"
          >
            <CheckCircle2 v-if="lookupFeedback.tone === 'success'" :size="18" :stroke-width="2" aria-hidden="true" />
            <AlertCircle v-else-if="lookupFeedback.tone === 'error'" :size="18" :stroke-width="2" aria-hidden="true" />
            <Info v-else :size="18" :stroke-width="2" aria-hidden="true" />
            <span>{{ lookupFeedback.text }}</span>
          </div>
        </div>

        <div class="manage-card">
          <div class="panel-head-row">
            <div>
              <h2>Lịch hẹn gần đây trên thiết bị này</h2>
              <p>Các lịch hẹn bạn vừa đặt được lưu thuận tiện để đổi giờ hoặc xem lại mã tiếp đón.</p>
            </div>
            <button type="button" class="btn-secondary small-btn" @click="activeMode = 'book'">
              <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch mới</span>
            </button>
          </div>

          <div v-if="recentBookings.length === 0" class="empty-manage-box">
            <CalendarClock :size="30" :stroke-width="1.7" aria-hidden="true" />
            <h3>Chưa có lịch hẹn nào được lưu trên thiết bị</h3>
            <p>Bạn có thể tra cứu bằng Mã lịch hẹn &amp; Số điện thoại ở khung trên hoặc đặt lịch khám mới ngay.</p>
            <button type="button" class="btn-primary" @click="activeMode = 'book'">
              <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám mới</span>
            </button>
          </div>

          <div v-else class="recent-booking-list">
            <article
              v-for="item in recentBookings"
              :key="item.id"
              class="recent-booking-card"
              :class="{
                highlighted: highlightedBookingId === item.id && item.status !== 'cancelled',
                cancelled: item.status === 'cancelled'
              }"
            >
              <div class="recent-card-top">
                <div class="code-and-status">
                  <span class="mono-code">{{ item.id }}</span>
                  <span class="status-badge" :class="`status-${item.status}`">
                    {{ bookingStatusLabel(item.status) }}
                  </span>
                </div>
                <span class="recent-price">{{ item.priceLabel }}</span>
              </div>

              <div class="recent-card-grid">
                <div>
                  <span class="meta-label">Dịch vụ khám</span>
                  <strong>{{ item.serviceName }}</strong>
                </div>
                <div>
                  <span class="meta-label">Bác sĩ phụ trách</span>
                  <strong>{{ item.doctorName }}</strong>
                </div>
                <div>
                  <span class="meta-label">Thời gian khám</span>
                  <strong class="time-highlight">{{ item.time }} · {{ formatDateSafe(item.date) }}</strong>
                </div>
                <div>
                  <span class="meta-label">Người bệnh</span>
                  <strong>{{ item.patientName }} · {{ maskBookingPhone(item.patientPhone) }}</strong>
                </div>
              </div>

              <p v-if="item.status === 'cancelled' && item.cancelReason" class="cancel-reason-note">
                Lý do hủy: {{ item.cancelReason }}
              </p>

              <div v-if="item.status !== 'cancelled'" class="recent-card-actions">
                <button
                  type="button"
                  class="btn-secondary small-btn"
                  @click="openReschedulePanel(item.id)"
                >
                  <CalendarClock :size="15" :stroke-width="2" aria-hidden="true" />
                  <span>Đổi ngày / giờ khám</span>
                </button>
                <button
                  type="button"
                  class="btn-danger-outline small-btn"
                  @click="openCancelPanel(item.id)"
                >
                  <X :size="15" :stroke-width="2" aria-hidden="true" />
                  <span>Hủy lịch hẹn</span>
                </button>
              </div>

              <!-- Panel Đổi ngày / giờ trực tiếp -->
              <div
                v-if="activeManageBookingId === item.id && activeManageAction === 'reschedule'"
                class="inline-manage-panel"
              >
                <div class="inline-panel-head">
                  <h4>Chọn ngày và khung giờ khám mới</h4>
                  <button type="button" class="icon-close-btn" aria-label="Đóng" @click="closeManagePanel">
                    <X :size="16" :stroke-width="2" aria-hidden="true" />
                  </button>
                </div>

                <div class="date-strip" role="group" aria-label="Chọn ngày đổi lịch">
                  <button
                    v-for="day in rescheduleUpcomingDays"
                    :key="`rs-${day.isoDate}`"
                    type="button"
                    class="date-chip"
                    :class="{ selected: rescheduleDate === day.isoDate }"
                    @click="rescheduleDate = day.isoDate; rescheduleTime = ''"
                  >
                    <span>{{ day.label }}</span>
                    <strong>{{ day.date }}</strong>
                  </button>
                </div>

                <div v-if="rescheduleDayObject" class="session-split-grid">
                  <div class="session-group">
                    <p class="session-label">
                      <Sun :size="15" :stroke-width="2" aria-hidden="true" />
                      <span>Buổi sáng</span>
                    </p>
                    <div class="slot-grid compact">
                      <button
                        v-for="slot in rescheduleDayObject.morningSlots"
                        :key="`rsm-${slot}`"
                        type="button"
                        class="slot-chip"
                        :class="{
                          selected: rescheduleTime === slot,
                          unavailable: rescheduleUnavailableSet.has(slot)
                        }"
                        :disabled="rescheduleUnavailableSet.has(slot)"
                        @click="rescheduleTime = slot"
                      >
                        {{ slot }}
                      </button>
                    </div>
                  </div>
                  <div class="session-group">
                    <p class="session-label">
                      <Clock :size="15" :stroke-width="2" aria-hidden="true" />
                      <span>Buổi chiều</span>
                    </p>
                    <div class="slot-grid compact">
                      <button
                        v-for="slot in rescheduleDayObject.afternoonSlots"
                        :key="`rsa-${slot}`"
                        type="button"
                        class="slot-chip"
                        :class="{
                          selected: rescheduleTime === slot,
                          unavailable: rescheduleUnavailableSet.has(slot)
                        }"
                        :disabled="rescheduleUnavailableSet.has(slot)"
                        @click="rescheduleTime = slot"
                      >
                        {{ slot }}
                      </button>
                    </div>
                  </div>
                </div>

                <div class="inline-panel-actions">
                  <button type="button" class="btn-secondary small-btn" @click="closeManagePanel">
                    Để sau
                  </button>
                  <button
                    type="button"
                    class="btn-primary small-btn"
                    :disabled="!rescheduleDate || !rescheduleTime"
                    @click="confirmReschedule(item)"
                  >
                    <Check :size="15" :stroke-width="2.2" aria-hidden="true" />
                    <span>Xác nhận đổi giờ khám</span>
                  </button>
                </div>
              </div>

              <!-- Panel Hủy lịch an toàn -->
              <div
                v-if="activeManageBookingId === item.id && activeManageAction === 'cancel'"
                class="inline-manage-panel danger-panel"
              >
                <div class="inline-panel-head">
                  <h4>Chọn lý do hủy lịch hẹn</h4>
                  <button type="button" class="icon-close-btn" aria-label="Đóng" @click="closeManagePanel">
                    <X :size="16" :stroke-width="2" aria-hidden="true" />
                  </button>
                </div>

                <div class="reason-chips">
                  <button
                    v-for="reason in cancelReasonOptions"
                    :key="reason"
                    type="button"
                    class="reason-chip"
                    :class="{ active: selectedCancelReason === reason }"
                    @click="selectedCancelReason = reason"
                  >
                    {{ reason }}
                  </button>
                </div>

                <label class="field">
                  <span>Ghi chú thêm (không bắt buộc)</span>
                  <input
                    v-model="customCancelNote"
                    type="text"
                    placeholder="Ví dụ: Sẽ đặt lại vào tuần sau..."
                  />
                </label>

                <div class="inline-panel-actions">
                  <button type="button" class="btn-secondary small-btn" @click="closeManagePanel">
                    Giữ lại lịch hẹn
                  </button>
                  <button type="button" class="btn-danger small-btn" @click="confirmCancel(item)">
                    <X :size="15" :stroke-width="2.2" aria-hidden="true" />
                    <span>Xác nhận hủy lịch hẹn</span>
                  </button>
                </div>
              </div>
            </article>
          </div>
        </div>
      </div>
    </section>

    <!-- ========================================================= -->
    <!-- MÀN HÌNH XÁC NHẬN — PHIẾU HẸN KHÁM ĐIỆN TỬ (E-TICKET)     -->
    <!-- ========================================================= -->
    <section v-else-if="submitted" class="section-wrap">
      <div class="container ticket-shell">
        <article class="e-ticket">
          <div class="ticket-header">
            <div class="ticket-header-left">
              <span class="ticket-badge">
                <CheckCircle2 :size="16" :stroke-width="2.2" aria-hidden="true" />
                Phiếu hẹn khám điện tử
              </span>
              <h2>Đặt lịch khám thành công!</h2>
              <p>Phòng khám đã tiếp nhận lịch hẹn của bạn. Vui lòng xuất trình mã hoặc QR khi đến quầy lễ tân.</p>

              <div class="ticket-code-row">
                <div class="ticket-code-box">
                  <span class="ticket-code-label">MÃ LỊCH HẸN</span>
                  <strong class="ticket-code-value">{{ submittedBookingCode }}</strong>
                </div>
                <button type="button" class="copy-code-btn" @click="copyBookingCode">
                  <Check v-if="copiedCode" :size="15" :stroke-width="2.4" aria-hidden="true" />
                  <Copy v-else :size="15" :stroke-width="2" aria-hidden="true" />
                  <span>{{ copiedCode ? "Đã sao chép" : "Sao chép mã" }}</span>
                </button>
              </div>
            </div>

            <div class="ticket-qr-card" aria-label="Mã QR tiếp đón tại quầy lễ tân">
              <svg class="qr-svg" viewBox="0 0 21 21" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="Mã QR tiếp đón">
                <rect width="21" height="21" fill="#FFFFFF" />
                <rect
                  v-for="(cell, idx) in qrMatrixCells"
                  :key="idx"
                  :x="cell.x"
                  :y="cell.y"
                  width="1"
                  height="1"
                  fill="#0F172A"
                />
              </svg>
              <span>Quét QR tiếp đón</span>
            </div>
          </div>

          <!-- Đường nét đứt cuống vé -->
          <div class="ticket-perforation" aria-hidden="true">
            <span class="notch left"></span>
            <span class="dash-line"></span>
            <span class="notch right"></span>
          </div>

          <div class="ticket-body">
            <div class="ticket-time-highlight">
              <Clock :size="20" :stroke-width="2" aria-hidden="true" />
              <div>
                <span>THỜI GIAN KHÁM ĐÃ XÁC NHẬN</span>
                <strong>{{ submittedTicketDateTime }}</strong>
              </div>
            </div>

            <div class="summary-list">
              <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
                <span>{{ row.label }}</span>
                <strong>{{ row.value }}</strong>
              </div>
            </div>

            <div class="clinic-contact-strip">
              <div>
                <MapPin :size="16" :stroke-width="2" aria-hidden="true" />
                <span><strong>{{ brand.brandName }}</strong> · {{ brand.address }}</span>
              </div>
              <div>
                <Phone :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Tổng đài hỗ trợ: <strong>{{ brand.phone }}</strong></span>
              </div>
            </div>

            <div class="previsit-box">
              <h3>Lưu ý trước khi đến khám</h3>
              <ul>
                <li>Có mặt trước giờ hẹn 10–15 phút để làm thủ tục tiếp đón nhanh tại quầy.</li>
                <li>Mang theo CCCD/CMND và thẻ BHYT hoặc thẻ bảo hiểm bảo lãnh (nếu có sử dụng).</li>
                <li>Nếu cần thay đổi lịch trình, bạn có thể đổi giờ hoặc hủy miễn phí trước 2 giờ.</li>
              </ul>
            </div>

            <div class="ticket-actions">
              <button type="button" class="btn-primary" @click="resetBooking">
                <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Đặt thêm lịch mới</span>
              </button>
              <button type="button" class="btn-secondary" @click="openSubmittedInManageTab">
                <CalendarClock :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Đổi giờ / Hủy lịch này</span>
              </button>
              <button type="button" class="btn-secondary" @click="printBookingTicket">
                <Printer :size="16" :stroke-width="2" aria-hidden="true" />
                <span>In phiếu hẹn</span>
              </button>
              <RouterLink :to="homeRoutePath" class="btn-ghost-link">
                <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Về Trang chủ</span>
              </RouterLink>
            </div>
          </div>
        </article>

        <aside class="portal-hint-card">
          <div class="portal-hint-icon" aria-hidden="true">
            <BookHeart :size="22" :stroke-width="2" />
          </div>
          <div class="portal-hint-copy">
            <h3>Muốn xem kết quả xét nghiệm &amp; đơn thuốc trực tuyến?</h3>
            <p>Đăng nhập Sổ khám bệnh điện tử sau khi khám để lưu hồ sơ sức khỏe và nhắn tin tư vấn bác sĩ.</p>
          </div>
          <RouterLink :to="`${authLoginRoutePath}?tab=patient`" class="portal-hint-link">
            <span>Mở Sổ khám bệnh</span>
            <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </aside>
      </div>
    </section>

    <!-- ========================================================= -->
    <!-- TAB 1: LUỒNG ĐẶT LỊCH NHANH 3 BƯỚC TRONG 60 GIÂY          -->
    <!-- ========================================================= -->
    <section v-else class="section-wrap">
      <div class="container">
        <!-- Desktop Stepper (3 bước ngang) -->
        <ol class="stepper desktop-stepper" aria-label="Tiến trình đặt lịch 3 bước">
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
              @click="item.step < currentStep && goStep(item.step)"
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

        <!-- Mobile Compact Progress Bar (~64px) -->
        <div class="mobile-progress-bar" aria-label="Tiến độ đặt lịch">
          <div class="mobile-progress-top">
            <div>
              <span class="mobile-step-kicker">Bước {{ currentStep }} / 3</span>
              <strong>{{ activeStepMeta.label }}</strong>
            </div>
            <span class="mobile-step-pct">{{ Math.round((currentStep / 3) * 100) }}%</span>
          </div>
          <div class="mobile-progress-track" aria-hidden="true">
            <div class="mobile-progress-fill" :style="{ width: `${(currentStep / 3) * 100}%` }"></div>
          </div>
        </div>

        <div v-if="loadError" class="error-banner" role="alert">
          <p>{{ loadError }}</p>
          <button type="button" class="retry-btn" @click="loadBookingCatalog">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </div>

        <div class="booking-workspace">
          <!-- Khu vực thao tác chính -->
          <div class="booking-card">
            <!-- BƯỚC 1: Chọn dịch vụ / chuyên khoa -->
            <div v-if="currentStep === 1" class="step-panel">
              <div class="panel-head">
                <h2>Bước 1: Chọn dịch vụ hoặc chuyên khoa</h2>
                <p>Mức giá và thời lượng được niêm yết công khai. Chạm vào dịch vụ để chuyển ngay sang bước chọn giờ.</p>
              </div>

              <!-- Banner mint nếu người dùng đi từ trang bác sĩ (?doctor=...) -->
              <div v-if="preselectedDoctorCard" class="preselected-doctor-banner">
                <DoctorAvatarPortrait
                  :name="preselectedDoctorCard.name"
                  :avatar-url="preselectedDoctorCard.avatarUrl"
                  :tone="preselectedDoctorCard.tone"
                  size="sm"
                  :verified="true"
                />
                <div class="preselected-copy">
                  <strong>Đang đặt lịch cùng {{ preselectedDoctorCard.name }}</strong>
                  <span>
                    Chuyên khoa {{ preselectedDoctorCard.specialty }}
                    <template v-if="selectedTime && selectedDate">
                      · Khung giờ đã chọn: <strong>{{ selectedTime }} · {{ formatVietnameseDate(selectedDate) }}</strong>
                    </template>
                    . Vui lòng chọn dịch vụ khám phù hợp bên dưới.
                  </span>
                </div>
              </div>

              <!-- Tìm kiếm nhanh & chip nhóm dịch vụ -->
              <div class="service-filter-controls">
                <div class="search-field">
                  <Search :size="17" :stroke-width="2" class="search-icon" aria-hidden="true" />
                  <input
                    v-model="serviceSearchQuery"
                    type="search"
                    placeholder="Tìm nhanh dịch vụ, chuyên khoa..."
                    aria-label="Tìm dịch vụ khám"
                  />
                  <button
                    v-if="serviceSearchQuery"
                    type="button"
                    class="clear-search-btn"
                    aria-label="Xóa từ khóa"
                    @click="serviceSearchQuery = ''"
                  >
                    <X :size="14" :stroke-width="2.2" aria-hidden="true" />
                  </button>
                </div>

                <div class="category-strip" role="group" aria-label="Lọc theo nhóm dịch vụ">
                  <button
                    v-for="cat in serviceCategories"
                    :key="cat"
                    type="button"
                    class="cat-chip"
                    :class="{ active: selectedServiceCategory === cat }"
                    @click="selectedServiceCategory = cat"
                  >
                    {{ cat }}
                  </button>
                </div>
              </div>

              <div v-if="isLoading" class="service-skeleton-grid" aria-hidden="true">
                <div v-for="n in 4" :key="n" class="skeleton-box"></div>
              </div>

              <div v-else class="service-grid" role="list" aria-label="Danh sách dịch vụ đặt lịch">
                <button
                  v-for="service in filteredServiceCards"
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
                    <div class="service-badges-right">
                      <span
                        v-if="isServiceMatchingPreselectedDoctor(service.id)"
                        class="match-pill"
                      >
                        Phù hợp bác sĩ đã chọn
                      </span>
                      <span class="duration-chip">
                        <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                        {{ service.durationLabel }}
                      </span>
                    </div>
                  </div>
                  <strong class="service-name">{{ service.name }}</strong>
                  <p class="service-desc">{{ service.description }}</p>
                  <div class="service-option-foot">
                    <span class="price-text">{{ service.priceLabel }}</span>
                    <span class="select-cue">
                      {{ selectedService === service.id ? "Đã chọn" : "Chọn dịch vụ" }}
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </span>
                  </div>
                </button>
              </div>

              <p v-if="!isLoading && filteredServiceCards.length === 0" class="empty-msg">
                Chưa tìm thấy dịch vụ phù hợp từ khóa. Thử xóa bộ lọc hoặc gọi {{ brand.phone }} để được hỗ trợ.
              </p>
            </div>

            <!-- BƯỚC 2: Chọn bác sĩ & ngày giờ khám -->
            <div v-if="currentStep === 2" class="step-panel">
              <div class="panel-head">
                <h2>Bước 2: Chọn bác sĩ và khung giờ khám</h2>
                <p>Chọn bác sĩ bạn tin tưởng cùng ngày giờ trống thực tế để không phải chờ đợi.</p>
              </div>

              <div class="sub-block">
                <div class="sub-block-head">
                  <h3>1. Chọn bác sĩ phụ trách</h3>
                  <div class="filter-pills" role="group" aria-label="Lọc và sắp xếp bác sĩ">
                    <button
                      type="button"
                      :class="{ active: doctorFilterMode === 'all' }"
                      @click="doctorFilterMode = 'all'"
                    >
                      Tất cả
                    </button>
                    <button
                      v-if="hasMatchingDoctors"
                      type="button"
                      :class="{ active: doctorFilterMode === 'matched' }"
                      @click="doctorFilterMode = 'matched'"
                    >
                      Đúng chuyên khoa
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
                    <DoctorAvatarPortrait
                      :name="doctor.name"
                      :avatar-url="doctor.avatarUrl"
                      :tone="doctor.tone"
                      size="sm"
                      :verified="true"
                    />
                    <span class="doc-info">
                      <span class="doc-title-row">
                        <strong>{{ doctor.name }}</strong>
                        <span
                          v-if="isDoctorCardMatchingSelectedService(doctor.id)"
                          class="match-pill"
                        >
                          Đúng chuyên khoa
                        </span>
                      </span>
                      <small>{{ doctor.specialty }} · {{ doctor.experienceYears }}+ năm kinh nghiệm</small>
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
                <div class="sub-block-head">
                  <h3>2. Chọn ngày khám</h3>
                  <span v-if="activeDayObject" class="selected-date-caption">
                    {{ activeDayObject.fullDate }}
                  </span>
                </div>
                <div class="date-strip" role="group" aria-label="Chọn ngày khám trong 7 ngày tới">
                  <button
                    v-for="item in upcomingDays"
                    :key="item.isoDate"
                    type="button"
                    class="date-chip"
                    :class="{ selected: selectedDate === item.isoDate }"
                    :aria-pressed="selectedDate === item.isoDate"
                    @click="chooseDate(item.isoDate)"
                  >
                    <span>{{ item.label }}</span>
                    <strong>{{ item.date }}</strong>
                  </button>
                </div>
              </div>

              <div v-if="activeDayObject" class="sub-block">
                <div class="sub-block-head">
                  <h3>3. Chọn khung giờ còn trống</h3>
                  <div class="slot-legend" aria-label="Chú thích trạng thái khung giờ">
                    <span><i class="dot free"></i>Còn trống</span>
                    <span><i class="dot active"></i>Đang chọn</span>
                    <span><i class="dot busy"></i>Đã kín</span>
                  </div>
                </div>

                <div class="session-split-grid">
                  <div class="session-group">
                    <p class="session-label">
                      <Sun :size="15" :stroke-width="2" aria-hidden="true" />
                      <span>Buổi sáng</span>
                    </p>
                    <div class="slot-grid" role="group" aria-label="Khung giờ buổi sáng">
                      <button
                        v-for="slot in activeDayObject.morningSlots"
                        :key="`m-${slot}`"
                        type="button"
                        class="slot-chip"
                        :class="{
                          selected: selectedTime === slot,
                          unavailable: activeDayUnavailableSet.has(slot)
                        }"
                        :disabled="activeDayUnavailableSet.has(slot)"
                        :aria-pressed="selectedTime === slot"
                        @click="chooseTime(slot)"
                      >
                        {{ slot }}
                      </button>
                    </div>
                  </div>

                  <div class="session-group">
                    <p class="session-label">
                      <Clock :size="15" :stroke-width="2" aria-hidden="true" />
                      <span>Buổi chiều</span>
                    </p>
                    <div class="slot-grid" role="group" aria-label="Khung giờ buổi chiều">
                      <button
                        v-for="slot in activeDayObject.afternoonSlots"
                        :key="`a-${slot}`"
                        type="button"
                        class="slot-chip"
                        :class="{
                          selected: selectedTime === slot,
                          unavailable: activeDayUnavailableSet.has(slot)
                        }"
                        :disabled="activeDayUnavailableSet.has(slot)"
                        :aria-pressed="selectedTime === slot"
                        @click="chooseTime(slot)"
                      >
                        {{ slot }}
                      </button>
                    </div>
                  </div>
                </div>
              </div>
            </div>

            <!-- BƯỚC 3: Thông tin người bệnh & Xác nhận ngay -->
            <div v-if="currentStep === 3" class="step-panel">
              <div class="panel-head">
                <h2>Bước 3: Thông tin người khám &amp; Xác nhận</h2>
                <p>Chỉ cần Họ tên và Số điện thoại để nhận mã xác nhận lịch hẹn — hoàn toàn không cần đăng nhập.</p>
              </div>

              <!-- Toggle Đặt cho bản thân / Đặt hộ người thân -->
              <div class="booking-for-switch" role="group" aria-label="Đối tượng đặt lịch khám">
                <button
                  type="button"
                  class="for-btn"
                  :class="{ active: bookingFor === 'self' }"
                  :aria-pressed="bookingFor === 'self'"
                  @click="bookingFor = 'self'"
                >
                  <UserRound :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>Đặt cho bản thân</span>
                </button>
                <button
                  type="button"
                  class="for-btn"
                  :class="{ active: bookingFor === 'relative' }"
                  :aria-pressed="bookingFor === 'relative'"
                  @click="bookingFor = 'relative'"
                >
                  <Users :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>Đặt hộ người thân</span>
                </button>
              </div>

              <form class="patient-form" @submit.prevent="submitBooking">
                <!-- Trường người đặt hộ -->
                <div v-if="bookingFor === 'relative'" class="relative-box">
                  <p class="relative-title">Thông tin người đặt lịch hộ</p>
                  <div class="form-grid-2">
                    <label class="field">
                      <span>Họ và tên người đặt lịch *</span>
                      <input
                        v-model="bookerName"
                        type="text"
                        placeholder="Ví dụ: Trần Văn Hùng"
                        required
                      />
                    </label>
                    <label class="field">
                      <span>Mối quan hệ với người khám</span>
                      <select v-model="bookerRelation">
                        <option v-for="rel in relationshipOptions" :key="rel" :value="rel">
                          {{ rel }}
                        </option>
                      </select>
                    </label>
                  </div>
                </div>

                <!-- Form 2x2 cân đối -->
                <div class="form-grid-2">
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
                    <span>Số điện thoại nhận mã hẹn *</span>
                    <input
                      v-model="patientPhone"
                      type="tel"
                      autocomplete="tel"
                      placeholder="Ví dụ: 0901 234 567"
                      :class="{ invalid: showPhoneError }"
                      required
                      @blur="phoneTouched = true"
                    />
                    <small v-if="showPhoneError" class="field-error">{{ phoneValidation.message }}</small>
                  </label>

                  <label class="field">
                    <span>Ngày sinh (tùy chọn)</span>
                    <input v-model="patientBirthDate" type="date" autocomplete="bday" />
                  </label>

                  <div class="field">
                    <span>Giới tính</span>
                    <div class="gender-chips" role="group" aria-label="Chọn giới tính người khám">
                      <button
                        v-for="gender in genderOptions"
                        :key="gender"
                        type="button"
                        class="gender-chip"
                        :class="{ active: patientGender === gender }"
                        :aria-pressed="patientGender === gender"
                        @click="patientGender = gender"
                      >
                        {{ gender }}
                      </button>
                    </div>
                  </div>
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
                    placeholder="Mô tả ngắn triệu chứng đang gặp, tiền sử dị ứng hoặc yêu cầu đặc biệt..."
                  ></textarea>
                </label>

                <div class="payment-note">
                  <Info :size="18" :stroke-width="2" aria-hidden="true" />
                  <span>Không cần đặt cọc trước. Thanh toán trực tiếp tại quầy sau khi khám.</span>
                </div>

                <p v-if="submitError" class="submit-error-msg" role="alert">
                  <AlertCircle :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>{{ submitError }}</span>
                </p>
              </form>
            </div>

            <!-- Thanh điều hướng bước (Desktop + Back trên Mobile) -->
            <div class="step-actions" :class="{ 'single-right': currentStep === 1 }">
              <button v-if="currentStep > 1" type="button" class="btn-secondary" @click="goPrevStep">
                <ArrowLeft :size="16" :stroke-width="2" aria-hidden="true" />
                <span>Quay lại bước trước</span>
              </button>

              <button
                v-if="currentStep === 1"
                type="button"
                class="btn-primary desktop-only-cta"
                :disabled="!canGoStep2"
                @click="goNextStep"
              >
                <span>Tiếp tục chọn bác sĩ &amp; giờ</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </button>

              <button
                v-else-if="currentStep === 2"
                type="button"
                class="btn-primary desktop-only-cta"
                :disabled="!canGoStep3"
                @click="goNextStep"
              >
                <span>Tiếp tục nhập thông tin</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </button>

              <button
                v-else
                type="button"
                class="btn-primary desktop-only-cta"
                :disabled="!canSubmit || isSubmitting"
                @click="submitBooking"
              >
                <CheckCircle2 :size="17" :stroke-width="2" aria-hidden="true" />
                <span>{{ isSubmitting ? "Đang xác nhận lịch hẹn..." : "Xác nhận đặt lịch ngay" }}</span>
              </button>
            </div>
          </div>

          <!-- Cột tóm tắt lịch hẹn Sticky (Desktop only — Mobile dùng bottom bar + sheet) -->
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
                  Miễn phí đổi / hủy trước 2 giờ
                </span>
              </div>
            </div>
          </aside>
        </div>
      </div>
    </section>

    <!-- Mobile Sticky Bottom Bar (≤ 980px, khi đang trong luồng 3 bước) -->
    <div
      v-if="activeMode === 'book' && !submitted"
      class="mobile-booking-bar"
      aria-label="Thanh tóm tắt và tiếp tục đặt lịch"
    >
      <button
        type="button"
        class="mobile-bar-summary"
        @click="mobileSummarySheetOpen = true"
      >
        <div class="mobile-bar-lines">
          <strong>{{ mobileSummaryTopLine }}</strong>
          <span>{{ mobileSummarySubLine }}</span>
        </div>
        <span class="mobile-detail-chip">
          <span>Chi tiết</span>
          <ChevronUp :size="14" :stroke-width="2.2" aria-hidden="true" />
        </span>
      </button>

      <button
        v-if="currentStep === 1"
        type="button"
        class="btn-primary mobile-bar-cta"
        :disabled="!canGoStep2"
        @click="goNextStep"
      >
        <span>Tiếp tục</span>
        <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
      </button>
      <button
        v-else-if="currentStep === 2"
        type="button"
        class="btn-primary mobile-bar-cta"
        :disabled="!canGoStep3"
        @click="goNextStep"
      >
        <span>Tiếp tục</span>
        <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
      </button>
      <button
        v-else
        type="button"
        class="btn-primary mobile-bar-cta"
        :disabled="!canSubmit || isSubmitting"
        @click="submitBooking"
      >
        <span>{{ isSubmitting ? "Đang gửi..." : "Xác nhận đặt lịch" }}</span>
      </button>
    </div>

    <!-- Mobile Summary Bottom Sheet -->
    <div
      v-if="mobileSummarySheetOpen"
      class="mobile-sheet-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="mobile-summary-title"
      @click.self="mobileSummarySheetOpen = false"
    >
      <div class="mobile-sheet">
        <div class="mobile-sheet-head">
          <h3 id="mobile-summary-title">Tóm tắt lịch hẹn của bạn</h3>
          <button
            type="button"
            class="icon-close-btn"
            aria-label="Đóng tóm tắt"
            @click="mobileSummarySheetOpen = false"
          >
            <X :size="18" :stroke-width="2.2" aria-hidden="true" />
          </button>
        </div>
        <div class="mobile-sheet-body">
          <div class="summary-list">
            <div v-for="row in summaryRows" :key="row.label" class="summary-row" :class="{ strong: row.strong }">
              <span>{{ row.label }}</span>
              <strong>{{ row.value }}</strong>
            </div>
          </div>
          <div class="summary-guarantees">
            <span>
              <CheckCircle2 :size="15" :stroke-width="2" aria-hidden="true" />
              Không cần tạo tài khoản · Xác nhận tức thì
            </span>
            <span>
              <ShieldCheck :size="15" :stroke-width="2" aria-hidden="true" />
              Miễn phí đổi / hủy trước 2 giờ
            </span>
          </div>
        </div>
      </div>
    </div>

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

.booking-public *,
.booking-public *::before,
.booking-public *::after {
  box-sizing: border-box;
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  min-width: 0;
}

.workspace-anchor {
  scroll-margin-top: 84px;
}

/* Hero + Mode Switcher */
.booking-hero {
  padding: 34px 0 30px;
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
  font-size: clamp(26px, 3.6vw, 38px);
  line-height: 1.25;
  font-weight: 800;
}

.hero-center p {
  margin: 0;
  max-width: 640px;
  color: #475569;
  font-size: 15px;
  line-height: 1.6;
}

.mode-switcher {
  margin-top: 8px;
  display: inline-flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 6px;
  padding: 6px;
  border-radius: 999px;
  background: #FFFFFF;
  border: 1px solid #CBD5E1;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.05);
}

.mode-tab {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 44px;
  padding: 0 18px;
  border: 0;
  border-radius: 999px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 150ms ease, color 150ms ease;
}

.mode-tab:hover {
  color: #0F766E;
  background: #F0FDFA;
}

.mode-tab.active {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.25);
}

.mode-count-badge {
  min-width: 22px;
  height: 22px;
  padding: 0 6px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 800;
  display: inline-grid;
  place-items: center;
  font-variant-numeric: tabular-nums;
}

.mode-tab.active .mode-count-badge {
  background: rgba(255, 255, 255, 0.24);
  color: #FFFFFF;
}

.section-wrap {
  padding: 28px 0 68px;
}

/* Desktop Stepper */
.desktop-stepper {
  list-style: none;
  margin: 0 0 24px;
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
  padding: 15px 18px;
  border-radius: 16px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.stepper-btn:disabled {
  cursor: default;
  opacity: 0.72;
}

.stepper-item.active .stepper-btn {
  border-color: #0D9488;
  background: #F0FDFA;
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.1);
}

.stepper-item.done .stepper-btn {
  border-color: #99F6E4;
}

.step-circle {
  width: 34px;
  height: 34px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  display: grid;
  place-items: center;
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
  min-width: 0;
}

.step-meta strong {
  font-size: 14px;
  color: #0F172A;
}

.step-meta small {
  font-size: 12px;
  color: #64748B;
}

/* Mobile Compact Progress Bar */
.mobile-progress-bar {
  display: none;
}

/* Error Banner */
.error-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 14px 18px;
  margin-bottom: 18px;
  border-radius: 14px;
  border: 1px solid #FECACA;
  background: #FEF2F2;
  color: #991B1B;
}

.error-banner p {
  margin: 0;
  font-size: 14px;
  font-weight: 600;
}

.retry-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 38px;
  padding: 0 14px;
  border-radius: 10px;
  border: 1px solid #FCA5A5;
  background: #FFFFFF;
  color: #B91C1C;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

/* Workspace Layout */
.booking-workspace {
  display: grid;
  grid-template-columns: minmax(0, 1fr) 348px;
  gap: 24px;
  align-items: start;
}

.booking-card,
.summary-box,
.manage-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 26px;
  box-shadow: 0 4px 18px rgba(15, 23, 42, 0.04);
  min-width: 0;
}

.step-panel {
  display: grid;
  gap: 20px;
}

.panel-head h2,
.panel-head-row h2 {
  margin: 0 0 6px;
  font-size: 21px;
  line-height: 1.3;
  font-weight: 800;
}

.panel-head p,
.panel-head-row p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.55;
}

.panel-head-row {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 18px;
}

/* Preselected Doctor Mint Banner */
.preselected-doctor-banner {
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 14px 16px;
  border-radius: 16px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
}

.preselected-copy {
  display: grid;
  gap: 3px;
  min-width: 0;
}

.preselected-copy strong {
  font-size: 14.5px;
  color: #0F766E;
}

.preselected-copy span {
  font-size: 13.5px;
  color: #334155;
  line-height: 1.5;
}

/* Step 1: Search & Category Chips */
.service-filter-controls {
  display: grid;
  gap: 12px;
}

.search-field {
  position: relative;
  display: flex;
  align-items: center;
}

.search-field .search-icon {
  position: absolute;
  left: 14px;
  color: #64748B;
  pointer-events: none;
}

.search-field input {
  width: 100%;
  min-height: 46px;
  padding: 0 40px 0 42px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
}

.search-field input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.clear-search-btn {
  position: absolute;
  right: 8px;
  width: 30px;
  height: 30px;
  border: 0;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.category-strip {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.cat-chip {
  min-height: 36px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}

.cat-chip.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

/* Service Grid */
.service-grid,
.service-skeleton-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.skeleton-box {
  height: 158px;
  border-radius: 16px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s infinite linear;
}

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

.service-option {
  display: flex;
  flex-direction: column;
  gap: 10px;
  padding: 18px;
  border-radius: 16px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 150ms ease, box-shadow 150ms ease, transform 150ms ease;
}

.service-option:hover {
  border-color: #14B8A6;
  box-shadow: 0 8px 20px rgba(15, 23, 42, 0.06);
  transform: translateY(-1px);
}

.service-option.selected {
  border-color: #0D9488;
  background: #F0FDFA;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.14);
}

.service-option-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.service-badges-right {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: flex-end;
  gap: 6px;
}

.service-icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.service-icon.tone-teal { background: #CCFBF1; color: #0F766E; }
.service-icon.tone-rose { background: #FFE4E6; color: #BE123C; }
.service-icon.tone-violet { background: #EDE9FE; color: #6D28D9; }
.service-icon.tone-amber { background: #FEF3C7; color: #B45309; }
.service-icon.tone-emerald { background: #D1FAE5; color: #047857; }
.service-icon.tone-sky { background: #E0F2FE; color: #0369A1; }

.duration-chip {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 9px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
  white-space: nowrap;
}

.match-pill {
  display: inline-flex;
  align-items: center;
  padding: 3px 9px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
  white-space: nowrap;
}

.service-name {
  font-size: 15.5px;
  line-height: 1.35;
  color: #0F172A;
}

.service-desc {
  margin: 0;
  font-size: 13px;
  color: #64748B;
  line-height: 1.5;
  display: -webkit-box;
  -webkit-line-clamp: 2;
  -webkit-box-orient: vertical;
  overflow: hidden;
}

.service-option-foot {
  margin-top: auto;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}

.price-text {
  font-size: 16px;
  font-weight: 800;
  color: #0F766E;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.select-cue {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-size: 13px;
  font-weight: 700;
  color: #0D9488;
  white-space: nowrap;
}

/* Step 2: Doctor, Date, Slots */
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
  font-size: 15.5px;
  font-weight: 700;
}

.selected-date-caption {
  font-size: 13px;
  font-weight: 700;
  color: #0F766E;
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
  min-height: 34px;
  padding: 0 11px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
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
  gap: 10px;
}

.doctor-option {
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 14px 16px;
  border-radius: 16px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  text-align: left;
  font: inherit;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease;
}

.doctor-option:hover {
  border-color: #14B8A6;
}

.doctor-option.selected {
  border-color: #0D9488;
  background: #F0FDFA;
}

.doc-info {
  flex: 1 1 auto;
  min-width: 0;
  display: grid;
  gap: 3px;
}

.doc-title-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.doc-info strong {
  font-size: 15px;
  color: #0F172A;
}

.doc-info small {
  font-size: 13px;
  color: #0F766E;
  font-weight: 600;
}

.doc-info em {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  font-style: normal;
  font-size: 12.5px;
  color: #64748B;
}

.doc-info em svg {
  color: #F59E0B;
}

.check-radio {
  width: 24px;
  height: 24px;
  border-radius: 999px;
  border: 2px solid #CBD5E1;
  display: grid;
  place-items: center;
  color: #FFFFFF;
  flex-shrink: 0;
}

.doctor-option.selected .check-radio {
  border-color: #0D9488;
  background: #0D9488;
}

/* Date Strip */
.date-strip {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
}

.date-chip {
  min-height: 60px;
  padding: 8px 6px;
  border-radius: 12px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 3px;
  cursor: pointer;
}

.date-chip span {
  font-size: 11.5px;
  font-weight: 600;
  color: #64748B;
}

.date-chip strong {
  font-size: 13.5px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.date-chip.selected {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.date-chip.selected span {
  color: #CCFBF1;
}

/* Slot Legend & Morning/Afternoon Grid */
.slot-legend {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  font-size: 12px;
  color: #64748B;
  font-weight: 600;
}

.slot-legend span {
  display: inline-flex;
  align-items: center;
  gap: 5px;
}

.slot-legend .dot {
  width: 10px;
  height: 10px;
  border-radius: 999px;
  display: inline-block;
}

.dot.free { background: #FFFFFF; border: 1.5px solid #94A3B8; }
.dot.active { background: #0D9488; }
.dot.busy { background: #E2E8F0; }

.session-split-grid {
  display: grid;
  gap: 14px;
}

.session-group {
  padding: 14px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  display: grid;
  gap: 10px;
}

.session-label {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  font-size: 13.5px;
  font-weight: 700;
  color: #0F766E;
}

.slot-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(92px, 1fr));
  gap: 8px;
}

.slot-chip {
  min-height: 46px;
  padding: 0 10px;
  border-radius: 10px;
  border: 1.5px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.slot-chip:hover:not(:disabled) {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.slot-chip.selected {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.slot-chip.unavailable {
  border-color: #E2E8F0;
  background: #F1F5F9;
  color: #94A3B8;
  text-decoration: line-through;
  cursor: not-allowed;
}

/* Step 3: Patient Form */
.booking-for-switch {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 8px;
  padding: 5px;
  border-radius: 14px;
  background: #F1F5F9;
}

.for-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 44px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.for-btn.active {
  background: #FFFFFF;
  color: #0F766E;
  box-shadow: 0 2px 8px rgba(15, 23, 42, 0.08);
}

.patient-form {
  display: grid;
  gap: 16px;
}

.relative-box {
  padding: 16px;
  border-radius: 14px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  display: grid;
  gap: 12px;
}

.relative-title {
  margin: 0;
  font-size: 13.5px;
  font-weight: 700;
  color: #0F766E;
}

.form-grid-2 {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 14px;
}

.field {
  display: grid;
  gap: 6px;
  min-width: 0;
}

.field > span {
  font-size: 13px;
  font-weight: 700;
  color: #334155;
}

.field input,
.field select,
.field textarea {
  width: 100%;
  min-height: 46px;
  padding: 10px 14px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14px;
  transition: border-color 140ms ease, box-shadow 140ms ease;
}

.field textarea {
  min-height: 92px;
  resize: vertical;
}

.field input:focus,
.field select:focus,
.field textarea:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.field input.invalid {
  border-color: #DC2626;
}

.field-error {
  color: #DC2626;
  font-size: 12px;
  font-weight: 600;
}

.gender-chips {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.gender-chip {
  min-height: 46px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.gender-chip.active {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.insurance-card {
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 14px 16px;
  background: #F8FAFC;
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
  gap: 12px;
  font: inherit;
  cursor: pointer;
}

.ins-label {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  color: #0F172A;
  font-size: 14px;
  font-weight: 700;
  text-align: left;
}

.ins-label svg {
  color: #0D9488;
  flex-shrink: 0;
}

.switch-pill {
  position: relative;
  width: 44px;
  height: 24px;
  border-radius: 999px;
  background: #CBD5E1;
  flex-shrink: 0;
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
  align-items: center;
  gap: 10px;
  padding: 12px 14px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 600;
}

.submit-error-msg {
  margin: 0;
  display: flex;
  align-items: center;
  gap: 8px;
  padding: 12px 14px;
  border-radius: 12px;
  background: #FEF2F2;
  border: 1px solid #FECACA;
  color: #B91C1C;
  font-size: 13.5px;
  font-weight: 600;
}

/* Action Buttons */
.step-actions {
  margin-top: 24px;
  padding-top: 18px;
  border-top: 1px solid #E2E8F0;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.step-actions.single-right {
  justify-content: flex-end;
}

.btn-primary,
.btn-secondary,
.btn-danger,
.btn-danger-outline,
.btn-ghost-link {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 20px;
  border-radius: 12px;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 150ms ease, border-color 150ms ease, box-shadow 150ms ease;
}

.btn-primary {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 5px 14px rgba(13, 148, 136, 0.24);
}

.btn-primary:disabled {
  opacity: 0.5;
  cursor: not-allowed;
  box-shadow: none;
}

.btn-secondary {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.btn-secondary:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.btn-danger {
  border: 0;
  background: #DC2626;
  color: #FFFFFF;
}

.btn-danger-outline {
  border: 1px solid #FCA5A5;
  background: #FFFFFF;
  color: #DC2626;
}

.btn-danger-outline:hover {
  background: #FEF2F2;
}

.btn-ghost-link {
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
}

.small-btn {
  min-height: 40px;
  padding: 0 14px;
  font-size: 13px;
}

/* Sticky Summary Sidebar */
.summary-sidebar {
  position: sticky;
  top: 90px;
}

.summary-box h3 {
  margin: 0 0 14px;
  font-size: 17px;
  font-weight: 800;
}

.summary-list {
  display: grid;
  gap: 10px;
}

.summary-row {
  display: flex;
  justify-content: space-between;
  align-items: baseline;
  gap: 14px;
  padding-bottom: 10px;
  border-bottom: 1px solid #F1F5F9;
  font-size: 13.5px;
}

.summary-row span {
  color: #64748B;
  flex-shrink: 0;
}

.summary-row strong {
  color: #0F172A;
  text-align: right;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.summary-row.strong {
  border-bottom: 0;
  padding-bottom: 0;
  padding-top: 4px;
}

.summary-row.strong strong {
  font-size: 17px;
  color: #0F766E;
  white-space: nowrap;
}

.summary-guarantees {
  margin-top: 16px;
  padding-top: 14px;
  border-top: 1px solid #E2E8F0;
  display: grid;
  gap: 8px;
}

.summary-guarantees span {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  font-size: 12.5px;
  color: #0F766E;
  font-weight: 600;
}

/* ========================================================= */
/* E-TICKET SUCCESS SCREEN                                   */
/* ========================================================= */
.ticket-shell {
  max-width: 760px;
  display: grid;
  gap: 20px;
}

.e-ticket {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 22px;
  overflow: hidden;
  box-shadow: 0 14px 36px rgba(15, 23, 42, 0.08);
}

.ticket-header {
  padding: 28px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 20px;
}

.ticket-header-left {
  display: grid;
  gap: 10px;
  min-width: 0;
}

.ticket-badge {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.18);
  font-size: 12.5px;
  font-weight: 700;
}

.ticket-header h2 {
  margin: 0;
  font-size: 26px;
  font-weight: 800;
}

.ticket-header p {
  margin: 0;
  color: #CCFBF1;
  font-size: 14px;
  line-height: 1.55;
}

.ticket-code-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px;
  margin-top: 4px;
}

.ticket-code-box {
  padding: 8px 14px;
  border-radius: 12px;
  background: rgba(15, 23, 42, 0.24);
  display: grid;
  gap: 2px;
}

.ticket-code-label {
  font-size: 10.5px;
  letter-spacing: 0.08em;
  color: #CCFBF1;
  font-weight: 700;
}

.ticket-code-value {
  font-family: "JetBrains Mono", ui-monospace, SFMono-Regular, monospace;
  font-size: 15px;
  font-weight: 700;
  color: #FFFFFF;
  word-break: break-all;
}

.copy-code-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 44px;
  padding: 0 14px;
  border-radius: 12px;
  border: 1px solid rgba(255, 255, 255, 0.35);
  background: rgba(255, 255, 255, 0.14);
  color: #FFFFFF;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.copy-code-btn:hover {
  background: rgba(255, 255, 255, 0.24);
}

.ticket-qr-card {
  background: #FFFFFF;
  border-radius: 16px;
  padding: 12px;
  display: grid;
  justify-items: center;
  gap: 6px;
  flex-shrink: 0;
  box-shadow: 0 6px 18px rgba(15, 23, 42, 0.14);
}

.qr-svg {
  width: 108px;
  height: 108px;
  display: block;
}

.ticket-qr-card span {
  font-size: 11px;
  font-weight: 700;
  color: #0F766E;
}

/* Perforated Divider */
.ticket-perforation {
  position: relative;
  height: 24px;
  display: flex;
  align-items: center;
  background: #FFFFFF;
}

.dash-line {
  width: 100%;
  border-top: 2px dashed #CBD5E1;
}

.notch {
  position: absolute;
  width: 24px;
  height: 24px;
  border-radius: 999px;
  background: var(--color-surface-page, #F8FAFC);
  border: 1px solid #E2E8F0;
}

.notch.left { left: -12px; }
.notch.right { right: -12px; }

.ticket-body {
  padding: 20px 28px 28px;
  display: grid;
  gap: 20px;
}

.ticket-time-highlight {
  display: flex;
  align-items: center;
  gap: 14px;
  padding: 16px 18px;
  border-radius: 14px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
}

.ticket-time-highlight span {
  display: block;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.06em;
}

.ticket-time-highlight strong {
  display: block;
  font-size: 19px;
  font-weight: 800;
  color: #0F172A;
  font-variant-numeric: tabular-nums;
}

.clinic-contact-strip {
  display: grid;
  gap: 8px;
  padding: 14px 16px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  font-size: 13.5px;
  color: #334155;
}

.clinic-contact-strip > div {
  display: flex;
  align-items: flex-start;
  gap: 8px;
}

.clinic-contact-strip svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.previsit-box {
  padding: 16px 18px;
  border-radius: 14px;
  background: #FFFBEB;
  border: 1px solid #FDE68A;
}

.previsit-box h3 {
  margin: 0 0 8px;
  font-size: 14.5px;
  color: #92400E;
}

.previsit-box ul {
  margin: 0;
  padding-left: 18px;
  display: grid;
  gap: 5px;
  font-size: 13.5px;
  color: #78350F;
  line-height: 1.5;
}

.ticket-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
}

/* Portal Hint */
.portal-hint-card {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 16px;
  padding: 20px 22px;
  border-radius: 18px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
}

.portal-hint-icon {
  width: 48px;
  height: 48px;
  border-radius: 14px;
  background: #F0FDFA;
  color: #0D9488;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.portal-hint-copy {
  flex: 1 1 260px;
}

.portal-hint-copy h3 {
  margin: 0 0 4px;
  font-size: 15.5px;
}

.portal-hint-copy p {
  margin: 0;
  font-size: 13.5px;
  color: #475569;
}

.portal-hint-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 42px;
  padding: 0 16px;
  border-radius: 999px;
  border: 1px solid #0D9488;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.portal-hint-link:hover {
  background: #0D9488;
  color: #FFFFFF;
}

/* ========================================================= */
/* TAB 2: TRA CỨU · ĐỔI / HỦY LỊCH HẸN                       */
/* ========================================================= */
.manage-shell {
  max-width: 920px;
  display: grid;
  gap: 22px;
}

.lookup-form {
  margin-top: 16px;
  display: grid;
  grid-template-columns: 1.6fr 1fr auto;
  gap: 12px;
  align-items: end;
}

.field input.mono-input {
  font-family: var(--font-family-mono, "JetBrains Mono", ui-monospace, SFMono-Regular, monospace);
  font-size: 13px;
}

.lookup-submit-btn {
  min-height: 46px;
}

.feedback-banner {
  margin-top: 16px;
  display: flex;
  align-items: flex-start;
  gap: 10px;
  padding: 13px 16px;
  border-radius: 12px;
  font-size: 13.5px;
  font-weight: 600;
  line-height: 1.5;
}

.feedback-banner.tone-success {
  background: #ECFDF5;
  border: 1px solid #A7F3D0;
  color: #065F46;
}

.feedback-banner.tone-info {
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
}

.feedback-banner.tone-error {
  background: #FEF2F2;
  border: 1px solid #FECACA;
  color: #991B1B;
}

.empty-manage-box {
  padding: 36px 20px;
  border-radius: 16px;
  border: 1px dashed #CBD5E1;
  background: #F8FAFC;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
  color: #475569;
}

.empty-manage-box svg {
  color: #0D9488;
}

.empty-manage-box h3 {
  margin: 0;
  color: #0F172A;
  font-size: 17px;
}

.empty-manage-box p {
  margin: 0 0 6px;
  max-width: 480px;
  font-size: 14px;
}

.recent-booking-list {
  display: grid;
  gap: 14px;
}

.recent-booking-card {
  padding: 18px 20px;
  border-radius: 16px;
  border: 1.5px solid #E2E8F0;
  background: #FFFFFF;
  display: grid;
  gap: 14px;
}

.recent-booking-card.highlighted {
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.12);
}

.recent-booking-card.cancelled {
  border-color: #FECACA;
  background: #FFFDFD;
  box-shadow: none;
}

.recent-card-top {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.code-and-status {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.mono-code {
  font-family: "JetBrains Mono", ui-monospace, monospace;
  font-size: 13px;
  font-weight: 700;
  padding: 4px 10px;
  border-radius: 8px;
  background: #F1F5F9;
  color: #0F172A;
}

.status-badge {
  padding: 4px 10px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 700;
}

.status-confirmed { background: #ECFDF5; color: #047857; }
.status-rescheduled { background: #F0FDFA; color: #0F766E; }
.status-cancelled { background: #FEF2F2; color: #B91C1C; }

.recent-price {
  font-size: 15.5px;
  font-weight: 800;
  color: #0F766E;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.recent-card-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
}

.meta-label {
  display: block;
  font-size: 12px;
  color: #64748B;
  margin-bottom: 2px;
}

.recent-card-grid strong {
  font-size: 14px;
  color: #0F172A;
}

.time-highlight {
  color: #0F766E !important;
  font-variant-numeric: tabular-nums;
}

.cancel-reason-note {
  margin: 0;
  padding: 10px 12px;
  border-radius: 10px;
  background: #FEF2F2;
  color: #991B1B;
  font-size: 13px;
}

.recent-card-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  padding-top: 10px;
  border-top: 1px solid #F1F5F9;
}

.inline-manage-panel {
  margin-top: 4px;
  padding: 16px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px solid #CBD5E1;
  display: grid;
  gap: 14px;
}

.inline-manage-panel.danger-panel {
  background: #FEF2F2;
  border-color: #FECACA;
}

.inline-panel-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
}

.inline-panel-head h4 {
  margin: 0;
  font-size: 14.5px;
}

.icon-close-btn {
  width: 36px;
  height: 36px;
  border-radius: 10px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.reason-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.reason-chip {
  min-height: 38px;
  padding: 0 13px;
  border-radius: 999px;
  border: 1px solid #FECACA;
  background: #FFFFFF;
  color: #7F1D1D;
  font: inherit;
  font-size: 13px;
  font-weight: 600;
  cursor: pointer;
}

.reason-chip.active {
  border-color: #DC2626;
  background: #DC2626;
  color: #FFFFFF;
}

.inline-panel-actions {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 10px;
}

.empty-msg {
  margin: 0;
  padding: 20px;
  border-radius: 14px;
  background: #F8FAFC;
  border: 1px dashed #CBD5E1;
  color: #475569;
  font-size: 14px;
  text-align: center;
}

/* Mobile Sticky Bottom Bar + Sheet */
.mobile-booking-bar {
  display: none;
}

.mobile-sheet-backdrop {
  position: fixed;
  inset: 0;
  z-index: 65;
  background: rgba(15, 23, 42, 0.48);
  display: flex;
  align-items: flex-end;
  justify-content: center;
}

.mobile-sheet {
  width: 100%;
  max-width: 520px;
  background: #FFFFFF;
  border-radius: 22px 22px 0 0;
  overflow: hidden;
  box-shadow: 0 -10px 30px rgba(15, 23, 42, 0.16);
}

.mobile-sheet-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 16px 20px;
  border-bottom: 1px solid #E2E8F0;
}

.mobile-sheet-head h3 {
  margin: 0;
  font-size: 16px;
}

.mobile-sheet-body {
  padding: 18px 20px 24px;
}

/* ========================================================= */
/* RESPONSIVE                                                */
/* ========================================================= */
@media (max-width: 980px) {
  .container {
    width: min(1240px, calc(100% - 24px));
  }

  .booking-public.has-mobile-bar {
    padding-bottom: 92px;
  }

  .desktop-stepper,
  .summary-sidebar,
  .desktop-only-cta {
    display: none;
  }

  .mobile-progress-bar {
    display: grid;
    gap: 8px;
    padding: 12px 16px;
    margin-bottom: 16px;
    border-radius: 14px;
    background: #FFFFFF;
    border: 1px solid #E2E8F0;
  }

  .mobile-progress-top {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
  }

  .mobile-step-kicker {
    display: inline-block;
    margin-right: 8px;
    padding: 2px 8px;
    border-radius: 999px;
    background: #CCFBF1;
    color: #0F766E;
    font-size: 11.5px;
    font-weight: 800;
  }

  .mobile-progress-top strong {
    font-size: 14px;
    color: #0F172A;
  }

  .mobile-step-pct {
    font-size: 12.5px;
    font-weight: 800;
    color: #0F766E;
    font-variant-numeric: tabular-nums;
  }

  .mobile-progress-track {
    height: 6px;
    border-radius: 999px;
    background: #E2E8F0;
    overflow: hidden;
  }

  .mobile-progress-fill {
    height: 100%;
    border-radius: 999px;
    background: linear-gradient(90deg, #0D9488 0%, #14B8A6 100%);
    transition: width 220ms ease;
  }

  .booking-workspace {
    grid-template-columns: 1fr;
  }

  .date-strip {
    display: flex;
    overflow-x: auto;
    gap: 8px;
    padding-bottom: 4px;
    scrollbar-width: none;
  }

  .date-strip::-webkit-scrollbar {
    display: none;
  }

  .date-chip {
    flex: 0 0 84px;
  }

  .step-actions.single-right {
    display: none;
  }

  .mobile-booking-bar {
    position: fixed;
    left: 0;
    right: 0;
    bottom: 0;
    z-index: 50;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
    padding: 10px 12px;
    background: rgba(255, 255, 255, 0.96);
    backdrop-filter: blur(10px);
    border-top: 1px solid #E2E8F0;
    box-shadow: 0 -8px 24px rgba(15, 23, 42, 0.08);
  }

  .mobile-bar-summary {
    flex: 1 1 auto;
    min-width: 0;
    border: 0;
    background: transparent;
    padding: 0;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 6px;
    text-align: left;
    font: inherit;
    cursor: pointer;
  }

  .mobile-bar-lines {
    min-width: 0;
    display: grid;
    gap: 2px;
  }

  .mobile-bar-lines strong {
    font-size: 12.5px;
    color: #0F172A;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .mobile-bar-lines span {
    font-size: 11.5px;
    color: #0F766E;
    font-weight: 700;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
    font-variant-numeric: tabular-nums;
  }

  .mobile-detail-chip {
    display: inline-flex;
    align-items: center;
    gap: 2px;
    padding: 4px 7px;
    border-radius: 999px;
    background: #F1F5F9;
    color: #334155;
    font-size: 11px;
    font-weight: 700;
    flex-shrink: 0;
    white-space: nowrap;
  }

  .mobile-bar-cta {
    min-height: 44px;
    padding: 0 13px;
    font-size: 13px;
    flex-shrink: 0;
  }
}

@media (max-width: 720px) {
  .booking-card,
  .manage-card {
    padding: 18px;
  }

  .service-grid,
  .service-skeleton-grid,
  .form-grid-2,
  .insurance-fields,
  .lookup-form,
  .recent-card-grid,
  .ticket-actions {
    grid-template-columns: 1fr;
  }

  .mode-switcher {
    width: 100%;
    border-radius: 16px;
    display: grid;
    grid-template-columns: 1fr;
  }

  .mode-tab {
    width: 100%;
  }

  .ticket-header {
    flex-direction: column;
    align-items: flex-start;
    padding: 22px 18px;
  }

  .ticket-body {
    padding: 16px 18px 22px;
  }

  .preselected-doctor-banner {
    align-items: flex-start;
  }
}

@media print {
  .booking-hero,
  .ticket-actions,
  .portal-hint-card,
  .mobile-booking-bar {
    display: none !important;
  }
}
</style>
