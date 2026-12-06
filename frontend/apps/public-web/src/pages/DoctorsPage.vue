<script setup lang="ts">
import {
  ArrowUpDown,
  Award,
  Calendar,
  CalendarCheck,
  ChevronDown,
  Clock,
  Globe,
  RefreshCw,
  Search,
  ShieldCheck,
  SlidersHorizontal,
  Star,
  UserRound,
  X
} from "lucide-vue-next";
import { computed, onBeforeUnmount, onMounted, ref } from "vue";
import type { StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import { RouterLink, useRoute } from "vue-router";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { buildDoctorDirectoryItem, type DoctorDirectoryItem } from "../components/publicDoctorProfileModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { normalizeVietnameseSearchText } from "../components/publicServicesV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type SortMode = "earliest" | "rating" | "experience";

type ActiveFilterChip = {
  id: string;
  group: string;
  label: string;
  onRemove: () => void;
};

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const doctors = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");

const searchQuery = ref(typeof route.query.q === "string" ? route.query.q : "");
const selectedSpecialty = ref("Tất cả");
const selectedAvailability = ref<string>("");
const selectedExperience = ref<string>("");
const selectedInsurance = ref<string>("");
const selectedLanguage = ref<string>("");
const sortMode = ref<SortMode>("earliest");
const mobileFilterOpen = ref(false);

const availabilityOptions = ["Hôm nay", "Ngày mai", "Trong tuần này"] as const;
const experienceOptions = ["Trên 5 năm", "Trên 10 năm", "Trên 15 năm"] as const;
const insuranceOptions = ["BHYT", "Bảo Việt", "Manulife"] as const;
const languageOptions = ["Tiếng Việt", "Tiếng Anh"] as const;

const brand = computed(() => resolveClinicBrandInfo(settings.value));

const activeStaff = computed(() =>
  doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
);

const specialties = computed(() => {
  const unique = new Set(activeStaff.value.map((doctor) => doctor.specialization).filter(Boolean));
  return ["Tất cả", ...Array.from(unique).sort((left, right) => left.localeCompare(right, "vi"))];
});

const directoryItems = computed<DoctorDirectoryItem[]>(() =>
  activeStaff.value.map((doctor) => buildDoctorDirectoryItem(doctor))
);

const isTodayQuickActive = computed(() => selectedAvailability.value === "Hôm nay");

const advancedFilterCount = computed(() => {
  let count = 0;
  if (selectedAvailability.value) count += 1;
  if (selectedExperience.value) count += 1;
  if (selectedInsurance.value) count += 1;
  if (selectedLanguage.value) count += 1;
  return count;
});

function parseMinExperience(label: string): number {
  if (label === "Trên 15 năm") return 15;
  if (label === "Trên 10 năm") return 10;
  if (label === "Trên 5 năm") return 5;
  return 0;
}

const filteredDoctors = computed<DoctorDirectoryItem[]>(() => {
  const normalizedQuery = normalizeVietnameseSearchText(searchQuery.value);
  const minYears = parseMinExperience(selectedExperience.value);

  const matched = directoryItems.value.filter((doctor) => {
    if (selectedSpecialty.value !== "Tất cả" && doctor.specialty !== selectedSpecialty.value) {
      return false;
    }

    if (selectedAvailability.value && !doctor.availabilityTags.includes(selectedAvailability.value)) {
      return false;
    }

    if (minYears > 0 && doctor.experienceYears < minYears) {
      return false;
    }

    if (selectedInsurance.value && !doctor.insuranceSupport.includes(selectedInsurance.value)) {
      return false;
    }

    if (selectedLanguage.value && !doctor.languages.includes(selectedLanguage.value)) {
      return false;
    }

    if (normalizedQuery) {
      const haystack = normalizeVietnameseSearchText(
        `${doctor.name} ${doctor.specialty} ${doctor.languages.join(" ")} ${doctor.insuranceSupport.join(" ")}`
      );
      if (!haystack.includes(normalizedQuery)) {
        return false;
      }
    }

    return true;
  });

  if (sortMode.value === "rating") {
    return [...matched].sort(
      (left, right) => right.ratingScore - left.ratingScore || right.reviewCount - left.reviewCount
    );
  }
  if (sortMode.value === "experience") {
    return [...matched].sort((left, right) => right.experienceYears - left.experienceYears);
  }

  return [...matched].sort(
    (left, right) => left.earliestSortOrder - right.earliestSortOrder || right.ratingScore - left.ratingScore
  );
});

const activeFilterChips = computed<ActiveFilterChip[]>(() => {
  const chips: ActiveFilterChip[] = [];

  if (searchQuery.value.trim()) {
    chips.push({
      id: "search",
      group: "Từ khóa",
      label: `"${searchQuery.value.trim()}"`,
      onRemove: () => {
        searchQuery.value = "";
      }
    });
  }
  if (selectedSpecialty.value !== "Tất cả") {
    chips.push({
      id: "specialty",
      group: "Chuyên khoa",
      label: selectedSpecialty.value,
      onRemove: () => {
        selectedSpecialty.value = "Tất cả";
      }
    });
  }
  if (selectedAvailability.value) {
    chips.push({
      id: "availability",
      group: "Lịch khám",
      label: selectedAvailability.value,
      onRemove: () => {
        selectedAvailability.value = "";
      }
    });
  }
  if (selectedExperience.value) {
    chips.push({
      id: "experience",
      group: "Kinh nghiệm",
      label: selectedExperience.value,
      onRemove: () => {
        selectedExperience.value = "";
      }
    });
  }
  if (selectedInsurance.value) {
    chips.push({
      id: "insurance",
      group: "Bảo hiểm",
      label: selectedInsurance.value,
      onRemove: () => {
        selectedInsurance.value = "";
      }
    });
  }
  if (selectedLanguage.value) {
    chips.push({
      id: "language",
      group: "Ngôn ngữ",
      label: selectedLanguage.value,
      onRemove: () => {
        selectedLanguage.value = "";
      }
    });
  }

  return chips;
});

const resultLabel = computed(() => {
  if (isLoading.value) {
    return "Đang tải danh sách bác sĩ...";
  }
  const count = filteredDoctors.value.length;
  const total = directoryItems.value.length;
  if (count === 0) {
    return "Không tìm thấy bác sĩ phù hợp bộ lọc";
  }
  if (count === total) {
    return `Hiển thị ${count} bác sĩ đang tiếp nhận đặt lịch`;
  }
  return `Tìm thấy ${count} trên ${total} bác sĩ phù hợp`;
});

async function loadDoctorsData() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [snapshotRes, staffRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    doctors.value = staffRes.items;
  } catch {
    loadError.value = "Không thể tải danh sách bác sĩ lúc này. Vui lòng thử lại sau giây lát.";
  } finally {
    isLoading.value = false;
  }
}

function handleKeydown(event: KeyboardEvent) {
  if (event.key === "Escape" && mobileFilterOpen.value) {
    mobileFilterOpen.value = false;
  }
}

onMounted(() => {
  void loadDoctorsData();
  window.addEventListener("keydown", handleKeydown);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", handleKeydown);
});

function toggleSingleOption(target: "availability" | "experience" | "insurance" | "language", value: string) {
  if (target === "availability") {
    selectedAvailability.value = selectedAvailability.value === value ? "" : value;
  } else if (target === "experience") {
    selectedExperience.value = selectedExperience.value === value ? "" : value;
  } else if (target === "insurance") {
    selectedInsurance.value = selectedInsurance.value === value ? "" : value;
  } else {
    selectedLanguage.value = selectedLanguage.value === value ? "" : value;
  }
}

function toggleTodayQuick() {
  selectedAvailability.value = selectedAvailability.value === "Hôm nay" ? "" : "Hôm nay";
}

function clearAllFilters() {
  searchQuery.value = "";
  selectedSpecialty.value = "Tất cả";
  selectedAvailability.value = "";
  selectedExperience.value = "";
  selectedInsurance.value = "";
  selectedLanguage.value = "";
}

function formatDoctorInsuranceSummary(doctor: DoctorDirectoryItem): string {
  const ins = doctor.insuranceSupport.includes("BHYT")
    ? "Hỗ trợ BHYT"
    : `Hỗ trợ ${doctor.insuranceSupport[0] ?? "bảo hiểm"}`;
  return `${ins} · ${doctor.languages.join(", ")}`;
}
</script>

<template>
  <main class="doctors-public">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Đội ngũ bác sĩ' }
      ]"
    />

    <!-- Hero gọn + Thanh tìm kiếm nổi bật -->
    <section class="page-hero" aria-labelledby="public-doctors-title">
      <div class="container hero-inner">
        <div class="hero-copy">
          <span class="eyebrow">ĐỘI NGŨ CHUYÊN MÔN · {{ brand.brandName }}</span>
          <h1 id="public-doctors-title">Tìm bác sĩ chuyên khoa &amp; chọn giờ khám ngay</h1>
          <p>
            Xem hồ sơ bác sĩ đã xác thực chứng chỉ hành nghề, chọn khung giờ trống thực tế và đặt lịch trong 60 giây không cần đăng nhập.
          </p>
        </div>

        <div class="hero-search-row" role="search" aria-label="Tìm kiếm bác sĩ">
          <div class="search-input-box">
            <Search :size="18" :stroke-width="2" class="search-icon" aria-hidden="true" />
            <input
              v-model="searchQuery"
              type="search"
              class="search-input"
              placeholder="Tìm tên bác sĩ, chuyên khoa..."
              aria-label="Tìm kiếm bác sĩ theo tên hoặc chuyên khoa"
            />
            <button
              v-if="searchQuery"
              type="button"
              class="search-clear-btn"
              aria-label="Xóa từ khóa tìm kiếm"
              @click="searchQuery = ''"
            >
              <X :size="15" :stroke-width="2.2" aria-hidden="true" />
            </button>
          </div>

          <button
            type="button"
            class="today-toggle-btn"
            :class="{ active: isTodayQuickActive }"
            :aria-pressed="isTodayQuickActive"
            @click="toggleTodayQuick"
          >
            <CalendarCheck :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Khám hôm nay</span>
          </button>
        </div>
      </div>
    </section>

    <section class="doctors-section">
      <div class="container">
        <!-- Mobile: Dải chuyên khoa trượt ngang + thanh lọc nhanh -->
        <div class="mobile-filter-bar">
          <div class="mobile-specialty-strip" role="group" aria-label="Chọn nhanh chuyên khoa">
            <button
              v-for="spec in specialties"
              :key="spec"
              type="button"
              class="specialty-pill"
              :class="{ active: selectedSpecialty === spec }"
              :aria-pressed="selectedSpecialty === spec"
              @click="selectedSpecialty = spec"
            >
              {{ spec }}
            </button>
          </div>

          <div class="mobile-control-row">
            <button
              type="button"
              class="mobile-filter-trigger"
              :class="{ 'has-active': advancedFilterCount > 0 }"
              @click="mobileFilterOpen = true"
            >
              <SlidersHorizontal :size="16" :stroke-width="2" aria-hidden="true" />
              <span>Bộ lọc nâng cao</span>
              <span v-if="advancedFilterCount > 0" class="filter-count-badge">{{ advancedFilterCount }}</span>
            </button>

            <div class="select-wrap mobile-sort-wrap">
              <ArrowUpDown :size="15" :stroke-width="2" class="select-prefix-icon" aria-hidden="true" />
              <select v-model="sortMode" aria-label="Sắp xếp bác sĩ">
                <option value="earliest">Có lịch sớm nhất</option>
                <option value="rating">Đánh giá cao nhất</option>
                <option value="experience">Nhiều kinh nghiệm nhất</option>
              </select>
              <ChevronDown :size="15" :stroke-width="2" class="select-chevron" aria-hidden="true" />
            </div>
          </div>
        </div>

        <!-- Thanh kết quả + Sắp xếp (Desktop) -->
        <div class="results-bar" aria-label="Kết quả tìm kiếm và sắp xếp">
          <div class="results-meta">
            <p class="results-count">{{ resultLabel }}</p>
            <div v-if="activeFilterChips.length > 0" class="active-chips-row">
              <button
                v-for="chip in activeFilterChips"
                :key="chip.id"
                type="button"
                class="active-chip"
                @click="chip.onRemove"
              >
                <span>{{ chip.group }}: <strong>{{ chip.label }}</strong></span>
                <X :size="13" :stroke-width="2.2" aria-hidden="true" />
              </button>
              <button type="button" class="clear-all-link" @click="clearAllFilters">
                Xóa tất cả
              </button>
            </div>
          </div>

          <div class="desktop-sort-box">
            <span class="sort-label">Sắp xếp:</span>
            <div class="select-wrap">
              <select v-model="sortMode" aria-label="Sắp xếp danh sách bác sĩ">
                <option value="earliest">Có lịch sớm nhất</option>
                <option value="rating">Đánh giá cao nhất</option>
                <option value="experience">Nhiều kinh nghiệm nhất</option>
              </select>
              <ChevronDown :size="15" :stroke-width="2" class="select-chevron" aria-hidden="true" />
            </div>
          </div>
        </div>

        <!-- Thông báo lỗi API nếu có -->
        <div v-if="loadError" class="error-banner" role="alert">
          <p>{{ loadError }}</p>
          <button type="button" class="retry-btn" @click="loadDoctorsData">
            <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
            <span>Thử tải lại</span>
          </button>
        </div>

        <div class="doctors-layout">
          <!-- Cột bộ lọc Desktop (5 nhóm lọc thật 100%) -->
          <aside class="filter-rail" aria-label="Bộ lọc bác sĩ">
            <div class="filter-rail-head">
              <div class="filter-title">
                <SlidersHorizontal :size="17" :stroke-width="2" aria-hidden="true" />
                <h2>Bộ lọc tìm kiếm</h2>
              </div>
              <button
                v-if="activeFilterChips.length > 0"
                type="button"
                class="reset-link"
                @click="clearAllFilters"
              >
                Đặt lại
              </button>
            </div>

            <!-- 1. Chuyên khoa -->
            <div class="filter-group">
              <p class="filter-group-title">Chuyên khoa</p>
              <div class="filter-chips">
                <button
                  v-for="spec in specialties"
                  :key="spec"
                  type="button"
                  :class="{ active: selectedSpecialty === spec }"
                  :aria-pressed="selectedSpecialty === spec"
                  @click="selectedSpecialty = spec"
                >
                  {{ spec }}
                </button>
              </div>
            </div>

            <!-- 2. Lịch tiếp nhận -->
            <div class="filter-group">
              <p class="filter-group-title">Lịch tiếp nhận</p>
              <div class="filter-chips">
                <button
                  v-for="opt in availabilityOptions"
                  :key="opt"
                  type="button"
                  :class="{ active: selectedAvailability === opt }"
                  :aria-pressed="selectedAvailability === opt"
                  @click="toggleSingleOption('availability', opt)"
                >
                  {{ opt }}
                </button>
              </div>
            </div>

            <!-- 3. Kinh nghiệm -->
            <div class="filter-group">
              <p class="filter-group-title">Kinh nghiệm</p>
              <div class="filter-chips">
                <button
                  v-for="opt in experienceOptions"
                  :key="opt"
                  type="button"
                  :class="{ active: selectedExperience === opt }"
                  :aria-pressed="selectedExperience === opt"
                  @click="toggleSingleOption('experience', opt)"
                >
                  {{ opt }}
                </button>
              </div>
            </div>

            <!-- 4. Bảo hiểm hỗ trợ -->
            <div class="filter-group">
              <p class="filter-group-title">Bảo hiểm hỗ trợ</p>
              <div class="filter-chips">
                <button
                  v-for="opt in insuranceOptions"
                  :key="opt"
                  type="button"
                  :class="{ active: selectedInsurance === opt }"
                  :aria-pressed="selectedInsurance === opt"
                  @click="toggleSingleOption('insurance', opt)"
                >
                  {{ opt }}
                </button>
              </div>
            </div>

            <!-- 5. Ngôn ngữ tư vấn -->
            <div class="filter-group">
              <p class="filter-group-title">Ngôn ngữ tư vấn</p>
              <div class="filter-chips">
                <button
                  v-for="opt in languageOptions"
                  :key="opt"
                  type="button"
                  :class="{ active: selectedLanguage === opt }"
                  :aria-pressed="selectedLanguage === opt"
                  @click="toggleSingleOption('language', opt)"
                >
                  {{ opt }}
                </button>
              </div>
            </div>
          </aside>

          <!-- Lưới thẻ bác sĩ: 2 cột thoáng Desktop, 1 cột Mobile -->
          <div class="doctor-grid" aria-live="polite">
            <template v-if="isLoading">
              <div v-for="n in 4" :key="`skeleton-${n}`" class="doctor-card skeleton-card" aria-hidden="true">
                <div class="skeleton-top">
                  <div class="skeleton-avatar"></div>
                  <div class="skeleton-lines">
                    <div class="skeleton-line w-70"></div>
                    <div class="skeleton-line w-45"></div>
                    <div class="skeleton-line w-60"></div>
                  </div>
                </div>
                <div class="skeleton-slots"></div>
                <div class="skeleton-actions">
                  <div class="skeleton-btn"></div>
                  <div class="skeleton-btn"></div>
                </div>
              </div>
            </template>

            <template v-else>
              <article v-for="doctor in filteredDoctors" :key="doctor.id" class="doctor-card">
                <div class="card-top">
                  <RouterLink :to="`/doctors/${doctor.id}`" class="avatar-link" :aria-label="`Xem hồ sơ ${doctor.name}`">
                    <DoctorAvatarPortrait
                      :name="doctor.name"
                      :avatar-url="doctor.avatarUrl"
                      :tone="doctor.tone"
                      size="md"
                      :verified="true"
                    />
                  </RouterLink>

                  <div class="doctor-identity">
                    <div class="identity-head">
                      <h2>
                        <RouterLink :to="`/doctors/${doctor.id}`" class="doctor-name-link">
                          {{ doctor.name }}
                        </RouterLink>
                      </h2>
                      <span class="rating-pill">
                        <Star :size="13" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                        <strong>{{ doctor.rating }}</strong>
                        <span class="review-count">· {{ doctor.reviewCount }} đánh giá</span>
                      </span>
                    </div>

                    <p class="specialty">{{ doctor.specialty }}</p>

                    <div class="meta-rows">
                      <span class="meta-item">
                        <Award :size="14" :stroke-width="2" aria-hidden="true" />
                        {{ doctor.experienceYears }}+ năm kinh nghiệm lâm sàng
                      </span>
                      <span class="meta-item">
                        <ShieldCheck :size="14" :stroke-width="2" aria-hidden="true" />
                        {{ formatDoctorInsuranceSummary(doctor) }}
                      </span>
                    </div>
                  </div>
                </div>

                <!-- Khối chọn nhanh khung giờ trống chuẩn Zocdoc -->
                <div class="quick-slot-panel">
                  <div class="quick-slot-head">
                    <Clock :size="14" :stroke-width="2" aria-hidden="true" />
                    <span>
                      Lịch trống sớm nhất · <strong>{{ doctor.quickSlotDateLabel }}</strong>
                    </span>
                  </div>
                  <div class="quick-slot-list">
                    <RouterLink
                      v-for="slot in doctor.quickSlots"
                      :key="`${doctor.id}-${slot}`"
                      :to="`${bookingRoutePath}?doctor=${doctor.id}&date=${doctor.quickSlotDateIso}&time=${slot}`"
                      class="quick-slot-btn"
                    >
                      {{ slot }}
                    </RouterLink>
                  </div>
                </div>

                <!-- Hành động đáy thẻ -->
                <div class="card-actions">
                  <RouterLink :to="`/doctors/${doctor.id}`" class="profile-btn">
                    <UserRound :size="15" :stroke-width="2" aria-hidden="true" />
                    <span>Xem hồ sơ chi tiết</span>
                  </RouterLink>
                  <RouterLink :to="`${bookingRoutePath}?doctor=${doctor.id}`" class="book-btn">
                    <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
                    <span>Đặt lịch khám</span>
                  </RouterLink>
                </div>
              </article>

              <div v-if="filteredDoctors.length === 0" class="empty-box">
                <div class="empty-halo" aria-hidden="true">
                  <Globe :size="26" :stroke-width="1.8" />
                </div>
                <h3>Chưa tìm thấy bác sĩ phù hợp bộ lọc</h3>
                <p>Hãy thử bỏ bớt một số tiêu chí lọc hoặc tìm theo tên chuyên khoa khác.</p>
                <button type="button" class="book-btn empty-reset-btn" @click="clearAllFilters">
                  Xem toàn bộ đội ngũ bác sĩ
                </button>
              </div>
            </template>
          </div>
        </div>
      </div>
    </section>

    <!-- Mobile Bottom Sheet Bộ lọc nâng cao -->
    <div
      v-if="mobileFilterOpen"
      class="mobile-sheet-backdrop"
      role="dialog"
      aria-modal="true"
      aria-labelledby="mobile-filter-sheet-title"
      @click.self="mobileFilterOpen = false"
    >
      <div class="mobile-sheet">
        <div class="mobile-sheet-head">
          <div class="filter-title">
            <SlidersHorizontal :size="18" :stroke-width="2" aria-hidden="true" />
            <h2 id="mobile-filter-sheet-title">Bộ lọc nâng cao</h2>
          </div>
          <button
            type="button"
            class="sheet-close-btn"
            aria-label="Đóng bộ lọc"
            @click="mobileFilterOpen = false"
          >
            <X :size="18" :stroke-width="2.2" aria-hidden="true" />
          </button>
        </div>

        <div class="mobile-sheet-body">
          <div class="filter-group">
            <p class="filter-group-title">Lịch tiếp nhận</p>
            <div class="filter-chips">
              <button
                v-for="opt in availabilityOptions"
                :key="opt"
                type="button"
                :class="{ active: selectedAvailability === opt }"
                :aria-pressed="selectedAvailability === opt"
                @click="toggleSingleOption('availability', opt)"
              >
                {{ opt }}
              </button>
            </div>
          </div>

          <div class="filter-group">
            <p class="filter-group-title">Kinh nghiệm</p>
            <div class="filter-chips">
              <button
                v-for="opt in experienceOptions"
                :key="opt"
                type="button"
                :class="{ active: selectedExperience === opt }"
                :aria-pressed="selectedExperience === opt"
                @click="toggleSingleOption('experience', opt)"
              >
                {{ opt }}
              </button>
            </div>
          </div>

          <div class="filter-group">
            <p class="filter-group-title">Bảo hiểm hỗ trợ</p>
            <div class="filter-chips">
              <button
                v-for="opt in insuranceOptions"
                :key="opt"
                type="button"
                :class="{ active: selectedInsurance === opt }"
                :aria-pressed="selectedInsurance === opt"
                @click="toggleSingleOption('insurance', opt)"
              >
                {{ opt }}
              </button>
            </div>
          </div>

          <div class="filter-group">
            <p class="filter-group-title">Ngôn ngữ tư vấn</p>
            <div class="filter-chips">
              <button
                v-for="opt in languageOptions"
                :key="opt"
                type="button"
                :class="{ active: selectedLanguage === opt }"
                :aria-pressed="selectedLanguage === opt"
                @click="toggleSingleOption('language', opt)"
              >
                {{ opt }}
              </button>
            </div>
          </div>
        </div>

        <div class="mobile-sheet-footer">
          <button type="button" class="profile-btn sheet-action-btn" @click="clearAllFilters">
            Đặt lại
          </button>
          <button type="button" class="book-btn sheet-action-btn" @click="mobileFilterOpen = false">
            Áp dụng ({{ filteredDoctors.length }} bác sĩ)
          </button>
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
.doctors-public {
  min-height: 100vh;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.doctors-public *,
.doctors-public *::before,
.doctors-public *::after {
  box-sizing: border-box;
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  min-width: 0;
}

/* Hero gọn + Thanh tìm kiếm nổi bật */
.page-hero {
  padding: 34px 0 32px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-inner {
  display: grid;
  gap: 20px;
}

.hero-copy {
  max-width: 760px;
}

.eyebrow {
  display: inline-block;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.page-hero h1 {
  margin: 0 0 8px;
  font-size: clamp(26px, 3.4vw, 38px);
  line-height: 1.25;
  font-weight: 800;
  color: #0F172A;
}

.page-hero p {
  margin: 0;
  color: #475569;
  font-size: 15px;
  line-height: 1.6;
}

.hero-search-row {
  display: flex;
  align-items: center;
  gap: 12px;
  max-width: 780px;
}

.search-input-box {
  position: relative;
  flex: 1 1 auto;
  min-width: 0;
  display: flex;
  align-items: center;
}

.search-icon {
  position: absolute;
  left: 15px;
  color: #64748B;
  pointer-events: none;
}

.search-input {
  width: 100%;
  min-height: 48px;
  padding: 0 42px 0 44px;
  border-radius: 14px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 14.5px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
  transition: border-color 150ms ease, box-shadow 150ms ease;
}

.search-input::placeholder {
  color: #64748B;
}

.search-input:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.search-clear-btn {
  position: absolute;
  right: 8px;
  width: 32px;
  height: 32px;
  border: 0;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.search-clear-btn:hover {
  background: #E2E8F0;
  color: #0F172A;
}

.today-toggle-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  padding: 0 18px;
  border-radius: 14px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  font: inherit;
  font-size: 14px;
  font-weight: 700;
  white-space: nowrap;
  flex-shrink: 0;
  cursor: pointer;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease;
}

.today-toggle-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

.today-toggle-btn.active {
  border-color: #0D9488;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
}

/* Nội dung chính */
.doctors-section {
  padding: 28px 0 68px;
}

.mobile-filter-bar {
  display: none;
}

.results-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 14px;
  margin-bottom: 20px;
}

.results-meta {
  display: grid;
  gap: 10px;
  min-width: 0;
  flex: 1 1 auto;
}

.results-count {
  margin: 0;
  font-size: 14.5px;
  font-weight: 600;
  color: #334155;
}

.active-chips-row {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
}

.active-chip {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 32px;
  padding: 0 11px;
  border-radius: 999px;
  border: 1px solid #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
  font: inherit;
  font-size: 12.5px;
  cursor: pointer;
}

.active-chip:hover {
  background: #CCFBF1;
}

.clear-all-link {
  border: 0;
  background: transparent;
  color: #0F766E;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  padding: 4px 6px;
  cursor: pointer;
  text-decoration: underline;
}

.desktop-sort-box {
  display: inline-flex;
  align-items: center;
  gap: 10px;
  flex-shrink: 0;
}

.sort-label {
  font-size: 13.5px;
  font-weight: 600;
  color: #475569;
}

.select-wrap {
  position: relative;
  display: inline-flex;
  align-items: center;
}

.select-wrap select {
  appearance: none;
  min-height: 42px;
  padding: 0 36px 0 14px;
  border-radius: 12px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
  font: inherit;
  font-size: 13.5px;
  font-weight: 600;
  cursor: pointer;
}

.select-wrap select:focus {
  outline: 0;
  border-color: #0D9488;
  box-shadow: 0 0 0 3px rgba(13, 148, 136, 0.2);
}

.select-prefix-icon {
  position: absolute;
  left: 12px;
  color: #64748B;
  pointer-events: none;
}

.select-chevron {
  position: absolute;
  right: 12px;
  color: #64748B;
  pointer-events: none;
}

.error-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  padding: 14px 18px;
  margin-bottom: 20px;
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

/* Layout chính */
.doctors-layout {
  display: grid;
  grid-template-columns: 276px minmax(0, 1fr);
  gap: 24px;
  align-items: start;
}

.filter-rail {
  position: sticky;
  top: 90px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 20px;
  display: grid;
  gap: 18px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.filter-rail-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding-bottom: 12px;
  border-bottom: 1px solid #F1F5F9;
}

.filter-title {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.filter-title h2 {
  margin: 0;
  font-size: 15.5px;
  font-weight: 700;
  color: #0F172A;
}

.reset-link {
  border: 0;
  background: transparent;
  color: #0F766E;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  cursor: pointer;
}

.filter-group {
  display: grid;
  gap: 9px;
}

.filter-group-title {
  margin: 0;
  font-size: 12px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.04em;
}

.filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 7px;
}

.filter-chips button {
  min-height: 34px;
  padding: 0 12px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.filter-chips button:hover {
  border-color: #99F6E4;
  background: #F0FDFA;
  color: #0F766E;
}

.filter-chips button.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

/* Lưới bác sĩ: 2 cột thoáng Desktop, 1 cột Mobile */
.doctor-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 20px;
  min-width: 0;
}

.doctor-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: flex;
  flex-direction: column;
  gap: 16px;
  min-width: 0;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  transition: border-color 160ms ease, box-shadow 160ms ease, transform 160ms ease;
}

.doctor-card:hover {
  border-color: #99F6E4;
  box-shadow: 0 12px 28px rgba(15, 23, 42, 0.07);
  transform: translateY(-2px);
}

.card-top {
  display: flex;
  align-items: flex-start;
  gap: 16px;
  min-width: 0;
}

.avatar-link {
  display: block;
  text-decoration: none;
  flex-shrink: 0;
}

.doctor-identity {
  flex: 1 1 auto;
  min-width: 0;
  display: grid;
  gap: 5px;
}

.identity-head {
  display: grid;
  gap: 6px;
}

.doctor-identity h2 {
  margin: 0;
  font-size: 17.5px;
  line-height: 1.35;
  font-weight: 700;
}

.doctor-name-link {
  color: #0F172A;
  text-decoration: none;
  transition: color 140ms ease;
}

.doctor-name-link:hover {
  color: #0D9488;
}

.rating-pill {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  width: fit-content;
  padding: 3px 9px;
  border-radius: 999px;
  background: #FEF3C7;
  color: #B45309;
  font-size: 12px;
  font-variant-numeric: tabular-nums;
}

.rating-pill strong {
  font-weight: 700;
}

.review-count {
  color: #92400E;
  font-weight: 500;
}

.specialty {
  margin: 0;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
}

.meta-rows {
  display: grid;
  gap: 4px;
  margin-top: 2px;
}

.meta-item {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #475569;
  font-size: 12.5px;
  line-height: 1.45;
}

.meta-item svg {
  color: #0D9488;
  flex-shrink: 0;
}

/* Khối chọn nhanh khung giờ chuẩn Zocdoc */
.quick-slot-panel {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
  display: grid;
  gap: 10px;
}

.quick-slot-head {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: #475569;
}

.quick-slot-head svg {
  color: #0D9488;
  flex-shrink: 0;
}

.quick-slot-head strong {
  color: #0F766E;
  font-weight: 700;
}

.quick-slot-list {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 8px;
}

.quick-slot-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  padding: 0 8px;
  border-radius: 9px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  text-decoration: none;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease, transform 140ms ease;
}

.quick-slot-btn:hover {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
  transform: translateY(-1px);
}

/* Nút đáy thẻ */
.card-actions {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 10px;
  margin-top: auto;
}

.profile-btn,
.book-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 7px;
  min-height: 44px;
  padding: 0 14px;
  border-radius: 12px;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 150ms ease, border-color 150ms ease, color 150ms ease, box-shadow 150ms ease;
}

.profile-btn {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.profile-btn:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.book-btn {
  border: 0;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 4px 12px rgba(13, 148, 136, 0.22);
}

.book-btn:hover {
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.3);
}

/* Empty & Skeleton */
.empty-box {
  grid-column: 1 / -1;
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 20px;
  padding: 40px 24px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 10px;
}

.empty-halo {
  width: 56px;
  height: 56px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D9488;
  display: grid;
  place-items: center;
}

.empty-box h3 {
  margin: 0;
  font-size: 18px;
}

.empty-box p {
  margin: 0 0 6px;
  color: #64748B;
  font-size: 14px;
}

.empty-reset-btn {
  padding: 0 20px;
}

.skeleton-card {
  pointer-events: none;
}

.skeleton-top {
  display: flex;
  gap: 14px;
}

.skeleton-avatar {
  width: 76px;
  height: 76px;
  border-radius: 18px;
  background: #E2E8F0;
}

.skeleton-lines {
  flex: 1;
  display: grid;
  gap: 8px;
  align-content: center;
}

.skeleton-line,
.skeleton-slots,
.skeleton-btn {
  border-radius: 8px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s infinite linear;
}

.skeleton-line {
  height: 14px;
}

.w-70 { width: 70%; }
.w-60 { width: 60%; }
.w-45 { width: 45%; }

.skeleton-slots {
  height: 74px;
  border-radius: 12px;
}

.skeleton-actions {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 10px;
}

.skeleton-btn {
  height: 44px;
  border-radius: 12px;
}

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

/* Mobile Sheet */
.mobile-sheet-backdrop {
  position: fixed;
  inset: 0;
  z-index: 60;
  background: rgba(15, 23, 42, 0.45);
  display: flex;
  align-items: flex-end;
  justify-content: center;
}

.mobile-sheet {
  width: 100%;
  max-width: 520px;
  max-height: 85vh;
  background: #FFFFFF;
  border-radius: 22px 22px 0 0;
  display: flex;
  flex-direction: column;
  overflow: hidden;
  box-shadow: 0 -10px 30px rgba(15, 23, 42, 0.16);
}

.mobile-sheet-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
  padding: 18px 20px;
  border-bottom: 1px solid #E2E8F0;
}

.sheet-close-btn {
  width: 44px;
  height: 44px;
  border-radius: 12px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  display: grid;
  place-items: center;
  cursor: pointer;
}

.mobile-sheet-body {
  padding: 18px 20px;
  overflow-y: auto;
  display: grid;
  gap: 18px;
}

.mobile-sheet-body .filter-chips button {
  min-height: 44px;
  padding: 0 14px;
  font-size: 13.5px;
}

.mobile-sheet-footer {
  display: grid;
  grid-template-columns: 1fr 2fr;
  gap: 10px;
  padding: 14px 20px 18px;
  border-top: 1px solid #E2E8F0;
  background: #FFFFFF;
}

.sheet-action-btn {
  min-height: 46px;
}

/* Responsive Breakpoints */
@media (max-width: 1120px) {
  .doctors-layout {
    grid-template-columns: 248px minmax(0, 1fr);
    gap: 18px;
  }

  .doctor-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 880px) {
  .container {
    width: min(1240px, calc(100% - 24px));
  }

  .filter-rail,
  .desktop-sort-box {
    display: none;
  }

  .doctors-layout {
    grid-template-columns: 1fr;
  }

  .mobile-filter-bar {
    display: grid;
    gap: 12px;
    margin-bottom: 16px;
  }

  .mobile-specialty-strip {
    display: flex;
    gap: 8px;
    overflow-x: auto;
    padding-bottom: 4px;
    scrollbar-width: none;
    -webkit-overflow-scrolling: touch;
  }

  .mobile-specialty-strip::-webkit-scrollbar {
    display: none;
  }

  .specialty-pill {
    flex-shrink: 0;
    min-height: 44px;
    padding: 0 15px;
    border-radius: 999px;
    border: 1px solid #CBD5E1;
    background: #FFFFFF;
    color: #334155;
    font: inherit;
    font-size: 13.5px;
    font-weight: 600;
    white-space: nowrap;
    cursor: pointer;
  }

  .specialty-pill.active {
    border-color: #0D9488;
    background: #0D9488;
    color: #FFFFFF;
  }

  .mobile-control-row {
    display: grid;
    grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
    gap: 10px;
  }

  .mobile-filter-trigger {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 7px;
    min-height: 44px;
    padding: 0 12px;
    border-radius: 12px;
    border: 1px solid #CBD5E1;
    background: #FFFFFF;
    color: #0F172A;
    font: inherit;
    font-size: 13.5px;
    font-weight: 700;
    cursor: pointer;
    white-space: nowrap;
  }

  .mobile-filter-trigger.has-active {
    border-color: #0D9488;
    background: #F0FDFA;
    color: #0F766E;
  }

  .filter-count-badge {
    min-width: 20px;
    height: 20px;
    padding: 0 6px;
    border-radius: 999px;
    background: #0D9488;
    color: #FFFFFF;
    font-size: 11.5px;
    font-weight: 700;
    display: inline-grid;
    place-items: center;
  }

  .mobile-sort-wrap {
    width: 100%;
  }

  .mobile-sort-wrap select {
    width: 100%;
    min-height: 44px;
    padding: 0 32px 0 34px;
    font-size: 13px;
  }
}

@media (max-width: 600px) {
  .page-hero {
    padding: 24px 0 22px;
  }

  .hero-search-row {
    flex-direction: column;
    align-items: stretch;
  }

  .today-toggle-btn {
    width: 100%;
  }

  .doctor-card {
    padding: 18px;
  }

  .quick-slot-list {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .quick-slot-btn {
    min-height: 44px;
    font-size: 14px;
  }

  .card-actions {
    grid-template-columns: 1fr;
  }
}

@media (prefers-reduced-motion: reduce) {
  .doctor-card,
  .quick-slot-btn {
    transition: none;
  }

  .doctor-card:hover,
  .quick-slot-btn:hover {
    transform: none;
  }
}
</style>
