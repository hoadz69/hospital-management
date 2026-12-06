<script setup lang="ts">
import { Calendar, Clock, SlidersHorizontal, Star } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import type { StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import { RouterLink } from "vue-router";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

type DoctorCard = {
  id: string;
  name: string;
  specialty: string;
  rating: string;
  experienceYears: number;
  nextSlot: string;
  initials: string;
};

const settings = ref<WebsiteSettings | null>(null);
const doctors = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const selectedSpecialty = ref("Tất cả");
const sortMode = ref<"rating" | "experience">("rating");
const selectedDirectoryFilters = ref<Record<string, string>>({});

const filterGroups = [
  { label: "Chuyên khoa", options: ["Tất cả"] },
  { label: "Ngôn ngữ tư vấn", options: ["Tiếng Việt", "Tiếng Anh"] },
  { label: "Bảo hiểm hỗ trợ", options: ["BHYT", "Bảo Việt", "Manulife"] },
  { label: "Kinh nghiệm", options: ["Trên 5 năm", "Trên 10 năm"] },
  { label: "Lịch tiếp nhận", options: ["Hôm nay", "Trong tuần này"] }
];

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const activeStaff = computed(() =>
  doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor")
);
const specialties = computed(() => {
  const values = new Set(activeStaff.value.map((doctor) => doctor.specialization).filter(Boolean));
  return ["Tất cả", ...Array.from(values)];
});

const doctorCards = computed<DoctorCard[]>(() =>
  activeStaff.value.map((doctor, index) => {
    const parts = doctor.fullName.split(/\s+/).filter(Boolean).slice(-2);
    return {
      id: doctor.id,
      name: doctor.fullName,
      specialty: doctor.specialization || "Bác sĩ đa khoa",
      rating: (4.8 + (index % 2) / 10).toFixed(1),
      experienceYears: 9 + ((index * 3) % 8),
      nextSlot: index % 2 === 0 ? "Hôm nay · 14:30" : "Ngày mai · 09:00",
      initials: parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BS"
    };
  })
);

const filteredCards = computed(() => {
  const selected = selectedSpecialty.value;
  const items =
    selected === "Tất cả"
      ? doctorCards.value
      : doctorCards.value.filter((doctor) => doctor.specialty === selected);

  return sortMode.value === "experience"
    ? [...items].sort((left, right) => right.experienceYears - left.experienceYears)
    : [...items].sort((left, right) => Number(right.rating) - Number(left.rating));
});

const resultLabel = computed(() => {
  const count = filteredCards.value.length;
  const total = activeStaff.value.length;
  return count > 0 ? `Hiển thị ${count} trên tổng số ${total} bác sĩ` : "Chưa có bác sĩ phù hợp bộ lọc";
});

onMounted(async () => {
  try {
    const [snapshotRes, staffRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    doctors.value = staffRes.items;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải danh sách bác sĩ.";
  } finally {
    isLoading.value = false;
  }
});

function selectFilter(groupLabel: string, option: string) {
  if (groupLabel === "Chuyên khoa") {
    selectedSpecialty.value = option;
    return;
  }
  const current = selectedDirectoryFilters.value[groupLabel];
  if (current === option) {
    const next = { ...selectedDirectoryFilters.value };
    delete next[groupLabel];
    selectedDirectoryFilters.value = next;
  } else {
    selectedDirectoryFilters.value = {
      ...selectedDirectoryFilters.value,
      [groupLabel]: option
    };
  }
}

function clearFilters() {
  selectedSpecialty.value = "Tất cả";
  selectedDirectoryFilters.value = {};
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

    <section class="page-hero" aria-labelledby="public-doctors-title">
      <div class="container">
        <span class="eyebrow">ĐỘI NGŨ CHUYÊN MÔN · {{ brand.brandName }}</span>
        <h1 id="public-doctors-title">Tìm bác sĩ chuyên khoa phù hợp</h1>
        <p>Đội ngũ bác sĩ giàu kinh nghiệm trực tiếp thăm khám, tư vấn và đồng hành chăm sóc sức khỏe cùng bạn.</p>
        <p v-if="isLoading" class="load-note">Đang tải danh sách bác sĩ...</p>
        <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>
      </div>
    </section>

    <section class="doctors-section">
      <div class="container">
        <div class="sort-bar" aria-label="Kết quả và sắp xếp">
          <p>{{ resultLabel }}</p>
          <div class="sort-controls">
            <button
              v-if="selectedSpecialty !== 'Tất cả' || Object.keys(selectedDirectoryFilters).length > 0"
              type="button"
              class="clear-btn"
              @click="clearFilters"
            >
              Xóa bộ lọc
            </button>
            <label class="sort-select">
              <span>Sắp xếp:</span>
              <select v-model="sortMode" aria-label="Sắp xếp bác sĩ">
                <option value="rating">Đánh giá cao nhất</option>
                <option value="experience">Nhiều kinh nghiệm nhất</option>
              </select>
            </label>
          </div>
        </div>

        <div class="doctors-layout">
          <aside class="filter-rail" aria-label="Bộ lọc bác sĩ">
            <div class="filter-title">
              <SlidersHorizontal :size="17" :stroke-width="2" aria-hidden="true" />
              <h2>Bộ lọc tìm kiếm</h2>
            </div>

            <div v-for="group in filterGroups" :key="group.label" class="filter-group">
              <p>{{ group.label }}</p>
              <div class="filter-chips">
                <button
                  v-for="option in group.label === 'Chuyên khoa' ? specialties : group.options"
                  :key="option"
                  type="button"
                  :class="{
                    active:
                      group.label === 'Chuyên khoa'
                        ? selectedSpecialty === option
                        : selectedDirectoryFilters[group.label] === option
                  }"
                  :aria-pressed="
                    group.label === 'Chuyên khoa'
                      ? selectedSpecialty === option
                      : selectedDirectoryFilters[group.label] === option
                  "
                  @click="selectFilter(group.label, option)"
                >
                  {{ option }}
                </button>
              </div>
            </div>
          </aside>

          <div class="doctor-grid" aria-live="polite">
            <article v-for="doctor in filteredCards" :key="doctor.id" class="doctor-card">
              <div class="card-head">
                <div class="portrait">{{ doctor.initials }}</div>
                <span class="rating-badge">
                  <Star :size="13" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                  {{ doctor.rating }}
                </span>
              </div>

              <h2>{{ doctor.name }}</h2>
              <p class="specialty">{{ doctor.specialty }}</p>
              <p class="exp">{{ doctor.experienceYears }}+ năm kinh nghiệm lâm sàng</p>

              <span class="slot-pill">
                <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                {{ doctor.nextSlot }}
              </span>

              <div class="card-actions">
                <RouterLink :to="`/doctors/${doctor.id}`" class="profile-btn">Xem hồ sơ</RouterLink>
                <RouterLink :to="`${bookingRoutePath}?doctor=${doctor.id}`" class="book-btn">
                  <Calendar :size="14" :stroke-width="2" aria-hidden="true" />
                  <span>Đặt lịch</span>
                </RouterLink>
              </div>
            </article>

            <div v-if="!isLoading && filteredCards.length === 0" class="empty-box">
              <h3>Chưa tìm thấy bác sĩ phù hợp bộ lọc</h3>
              <button type="button" class="clear-btn" @click="clearFilters">Xem tất cả bác sĩ</button>
            </div>
          </div>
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
.doctors-public {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

.page-hero {
  padding: 40px 0 32px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.eyebrow {
  display: inline-block;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 8px;
}

.page-hero h1 {
  margin: 0 0 8px;
  font-size: clamp(28px, 3.8vw, 40px);
  font-weight: 800;
}

.page-hero p {
  margin: 0;
  color: #475569;
  font-size: 15.5px;
}

.load-note {
  margin-top: 10px !important;
  color: #0F766E !important;
  font-size: 13.5px !important;
  font-weight: 600;
}

.error-note {
  color: #DC2626 !important;
}

.doctors-section {
  padding: 32px 0 64px;
}

.sort-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  margin-bottom: 20px;
}

.sort-bar p {
  margin: 0;
  font-size: 14.5px;
  font-weight: 600;
  color: #475569;
}

.sort-controls {
  display: flex;
  align-items: center;
  gap: 10px;
}

.sort-select {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 8px 14px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  font-size: 13.5px;
  color: #475569;
}

.sort-select select {
  border: 0;
  background: transparent;
  color: #0F172A;
  font: inherit;
  font-weight: 700;
  outline: 0;
}

.clear-btn {
  border: 1px solid #CBD5E1;
  border-radius: 999px;
  background: #FFFFFF;
  color: #0F766E;
  padding: 8px 14px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.doctors-layout {
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr);
  gap: 24px;
  align-items: start;
}

.filter-rail {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 18px;
}

.filter-title {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.filter-title h2 {
  margin: 0;
  font-size: 16px;
  color: #0F172A;
}

.filter-group {
  display: grid;
  gap: 8px;
}

.filter-group p {
  margin: 0;
  font-size: 12px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
}

.filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.filter-chips button {
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #F8FAFC;
  padding: 6px 12px;
  color: #334155;
  font: inherit;
  font-size: 12.5px;
  font-weight: 600;
  cursor: pointer;
}

.filter-chips button.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 18px;
}

.doctor-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  gap: 10px;
  align-content: start;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.card-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.portrait {
  width: 56px;
  height: 56px;
  border-radius: 16px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-size: 18px;
  font-weight: 800;
}

.rating-badge {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #FEF3C7;
  color: #B45309;
  font-size: 12.5px;
  font-weight: 700;
}

.doctor-card h2 {
  margin: 4px 0 0;
  font-size: 17px;
  line-height: 1.35;
}

.specialty {
  margin: 0;
  font-size: 13.5px;
  font-weight: 700;
  color: #0F766E;
}

.exp {
  margin: 0;
  font-size: 13px;
  color: #64748B;
}

.slot-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 6px 10px;
  border-radius: 10px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 600;
}

.card-actions {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  margin-top: 6px;
}

.profile-btn,
.book-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 38px;
  border-radius: 10px;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.profile-btn {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.book-btn {
  background: #0D9488;
  color: #FFFFFF;
}

.empty-box {
  grid-column: 1 / -1;
  background: #FFFFFF;
  border: 1px dashed #CBD5E1;
  border-radius: 18px;
  padding: 36px;
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

@media (max-width: 1080px) {
  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 820px) {
  .doctors-layout {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 560px) {
  .doctor-grid {
    grid-template-columns: 1fr;
  }
}
</style>
