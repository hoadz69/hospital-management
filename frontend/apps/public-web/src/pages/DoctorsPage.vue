<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { StaffMember } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

type DoctorCard = {
  id: string;
  name: string;
  specialty: string;
  rating: string;
  experienceYears: number;
  nextSlot: string;
  portraitToneClass: string;
};

const doctors = ref<StaffMember[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const selectedSpecialty = ref("Tat ca");
const sortMode = ref("rating");

const filterGroups = [
  { label: "Chuyen khoa", options: ["Tat ca", "Tim mach", "Noi tong quat", "Da lieu"] },
  { label: "Ngon ngu", options: ["Viet", "Anh", "Phap"] },
  { label: "Bao hiem", options: ["BHYT", "Bao Viet", "Manulife"] },
  { label: "Gioi tinh BS", options: ["Nam", "Nu", "Khong phan biet"] },
  { label: "Nam kinh nghiem", options: ["1-5", "5-10", "10+"] },
  { label: "Dat lich online", options: ["Co", "Hom nay"] }
];

const portraitTones = [
  "tone-danger",
  "tone-warning",
  "tone-secondary",
  "tone-specialty",
  "tone-info",
  "tone-success"
];

const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));
const activeStaff = computed(() => doctors.value.filter((doctor) => doctor.status === "active" && doctor.role === "doctor"));
const specialties = computed(() => {
  const values = new Set(activeStaff.value.map((doctor) => doctor.specialization).filter(Boolean));
  return ["Tat ca", ...Array.from(values)];
});
const doctorCards = computed<DoctorCard[]>(() => activeStaff.value.map((doctor, index) => ({
  id: doctor.id,
  name: doctor.fullName,
  specialty: doctor.specialization || "Bac si da khoa",
  rating: (4.7 + (index % 3) / 10).toFixed(1),
  experienceYears: 8 + ((index * 3) % 8),
  nextSlot: index % 2 === 0 ? "Hom nay 14:30" : "Mai 09:00",
  portraitToneClass: portraitTones[index % portraitTones.length]
})));
const filteredCards = computed(() => {
  const selected = selectedSpecialty.value;
  const items = selected === "Tat ca"
    ? doctorCards.value
    : doctorCards.value.filter((doctor) => doctor.specialty === selected);

  return sortMode.value === "experience"
    ? [...items].sort((left, right) => right.experienceYears - left.experienceYears)
    : [...items].sort((left, right) => Number(right.rating) - Number(left.rating));
});
const resultLabel = computed(() => {
  const count = filteredCards.value.length;
  const total = activeStaff.value.length;
  return count > 0 ? `Hien thi 1-${count} trong ${total} bac si` : `Hien thi 0 trong ${total} bac si`;
});

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.listStaff();
    doctors.value = result.items;
    source.value = result.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc danh sach bac si.";
  } finally {
    isLoading.value = false;
  }
});

function selectFilter(groupLabel: string, option: string) {
  if (groupLabel === "Chuyen khoa") {
    selectedSpecialty.value = option;
  }
}
</script>

<template>
  <main class="doctors-public">
    <nav class="site-nav" aria-label="Website navigation">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu">
        <span aria-hidden="true"></span>
        <strong>ClinicOS</strong>
      </RouterLink>
      <div class="nav-links">
        <RouterLink to="/">Trang chu</RouterLink>
        <RouterLink to="/search">Tim kiem</RouterLink>
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <RouterLink to="/booking">Dat lich</RouterLink>
      </div>
    </nav>

    <section class="page-heading" aria-labelledby="public-doctors-title">
      <div class="heading-kicker">
        <p>Doi ngu bac si</p>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>
      <h1 id="public-doctors-title">Tim bac si phu hop</h1>
      <p>Loc theo 6 tieu chi tu ho so nhan su cong khai cua {{ mockTenant.clinicName }}.</p>
      <p v-if="isLoading" class="load-state">Dang tai danh sach bac si...</p>
      <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
    </section>

    <section class="sort-row" aria-label="Ket qua va sap xep">
      <p>{{ resultLabel }}</p>
      <label>
        <span>Sap xep:</span>
        <select v-model="sortMode" aria-label="Sap xep bac si">
          <option value="rating">Danh gia cao</option>
          <option value="experience">Nhieu kinh nghiem</option>
        </select>
      </label>
    </section>

    <section class="doctors-body">
      <aside class="filter-rail" aria-label="Bo loc bac si">
        <h2>Bo loc 6 chieu</h2>
        <div v-for="group in filterGroups" :key="group.label" class="filter-group">
          <p>{{ group.label }}</p>
          <div class="filter-chips">
            <button
              v-for="option in group.label === 'Chuyen khoa' ? specialties : group.options"
              :key="option"
              type="button"
              :class="{ active: group.label === 'Chuyen khoa' ? selectedSpecialty === option : option === group.options[0] }"
              @click="selectFilter(group.label, option)"
            >
              {{ option }}
            </button>
          </div>
        </div>
      </aside>

      <div class="doctor-grid" aria-live="polite">
        <article v-for="doctor in filteredCards" :key="doctor.id" class="doctor-card">
          <div class="portrait" :class="doctor.portraitToneClass">
            <span>{{ doctor.name.slice(0, 2).toUpperCase() }}</span>
          </div>
          <h2>{{ doctor.name }}</h2>
          <p>{{ doctor.specialty }} · CK II</p>
          <div class="doctor-meta">
            <span class="rating">★ {{ doctor.rating }}</span>
            <span>· {{ doctor.experienceYears }} nam</span>
          </div>
          <span class="slot-pill">{{ doctor.nextSlot }}</span>
          <RouterLink :to="`/doctors/${doctor.id}`" class="profile-link">Xem ho so</RouterLink>
          <RouterLink :to="`/booking?doctor=${doctor.id}`" class="doctor-cta">Dat voi bac si nay</RouterLink>
        </article>

        <p v-if="!isLoading && filteredCards.length === 0" class="empty-state">
          Chua co bac si phu hop voi bo loc hien tai.
        </p>
      </div>
    </section>

    <nav class="pager" aria-label="Phan trang bac si">
      <button type="button" aria-label="Trang truoc">‹</button>
      <button type="button" class="active" aria-current="page">1</button>
      <button type="button">2</button>
      <button type="button">3</button>
      <button type="button">4</button>
      <button type="button">5</button>
      <button type="button" aria-label="Trang sau">›</button>
    </nav>
  </main>
</template>

<style scoped>
.doctors-public {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.site-nav,
.brand-mark,
.nav-links,
.heading-kicker,
.sort-row,
.sort-row label,
.doctor-meta,
.pager {
  display: flex;
  align-items: center;
}

.site-nav {
  justify-content: space-between;
  gap: 32px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 7vw, 64px);
}

.brand-mark,
.nav-links a,
.profile-link,
.doctor-cta {
  text-decoration: none;
}

.brand-mark {
  gap: 8px;
  color: var(--color-text-primary);
}

.brand-mark span {
  width: 28px;
  height: 28px;
  border-radius: 999px;
  background: var(--color-brand-primary);
}

.brand-mark strong {
  font-size: 18px;
  font-weight: 900;
}

.nav-links {
  flex: 1;
  justify-content: center;
  gap: 24px;
}

.nav-links a {
  color: var(--color-text-primary);
  font-size: 14px;
  font-weight: 650;
}

.nav-links a.router-link-active {
  color: var(--color-brand-primary);
  font-weight: 850;
}

.page-heading {
  display: grid;
  gap: 8px;
  padding: 56px clamp(16px, 7vw, 64px) 24px;
}

.heading-kicker,
.sort-row label,
.doctor-meta,
.pager {
  gap: 8px;
}

.heading-kicker {
  flex-wrap: wrap;
}

.heading-kicker p,
.page-heading h1,
.page-heading > p,
.sort-row p,
.filter-rail h2,
.filter-group p,
.doctor-card h2,
.doctor-card p,
.empty-state {
  margin: 0;
}

.heading-kicker p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 850;
  letter-spacing: 0;
  text-transform: uppercase;
}

.page-heading h1 {
  font-size: 36px;
  line-height: 44px;
}

.page-heading > p,
.sort-row p {
  color: var(--color-text-secondary);
  font-size: 14px;
  font-weight: 600;
}

.load-state {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.error-state {
  color: var(--color-status-danger);
}

.sort-row {
  justify-content: space-between;
  gap: 16px;
  padding: 0 clamp(16px, 7vw, 64px) 16px;
}

.sort-row label {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  padding: 8px 12px;
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 650;
}

.sort-row select {
  border: 0;
  background: transparent;
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
}

.doctors-body {
  display: grid;
  grid-template-columns: 280px minmax(0, 1fr);
  gap: 24px;
  align-items: start;
  padding: 12px clamp(16px, 7vw, 64px) 0;
}

.filter-rail,
.doctor-card {
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
}

.filter-rail {
  display: grid;
  gap: 16px;
  padding: 24px;
}

.filter-rail h2 {
  font-size: 16px;
  line-height: 22px;
}

.filter-group {
  display: grid;
  gap: 8px;
}

.filter-group p {
  color: var(--color-text-secondary);
  font-size: 11px;
  font-weight: 850;
  letter-spacing: 0;
  text-transform: uppercase;
}

.filter-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.filter-chips button {
  border: 0;
  border-radius: 999px;
  background: var(--color-surface-muted);
  padding: 5px 10px;
  color: var(--color-text-primary);
  font-size: 11px;
  font-weight: 650;
  cursor: pointer;
}

.filter-chips button.active {
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  font-weight: 850;
}

.doctor-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 16px;
}

.doctor-card {
  display: grid;
  gap: 12px;
  padding: 20px;
  overflow: hidden;
}

.portrait {
  --portrait-color: var(--color-brand-primary);
  min-height: 180px;
  display: grid;
  place-items: center;
  border-radius: 8px;
  background: linear-gradient(
    135deg,
    var(--portrait-color),
    color-mix(in srgb, var(--portrait-color) 72%, var(--color-surface-elevated))
  );
  color: var(--color-surface-elevated);
  font-size: 13px;
  font-weight: 800;
}

.portrait.tone-danger {
  --portrait-color: var(--color-status-danger);
}

.portrait.tone-warning {
  --portrait-color: var(--color-status-warning);
}

.portrait.tone-secondary {
  --portrait-color: var(--color-brand-secondary);
}

.portrait.tone-specialty {
  --portrait-color: var(--color-status-specialty);
}

.portrait.tone-info {
  --portrait-color: var(--color-status-info);
}

.portrait.tone-success {
  --portrait-color: var(--color-status-success);
}

.doctor-card h2 {
  color: var(--color-text-primary);
  font-size: 17px;
  line-height: 24px;
}

.doctor-card p,
.doctor-meta {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 650;
}

.rating {
  color: var(--color-text-primary);
  font-weight: 850;
}

.slot-pill {
  width: fit-content;
  border-radius: 8px;
  background: color-mix(in srgb, var(--color-status-success) 12%, var(--color-surface-elevated));
  padding: 6px 8px;
  color: var(--color-status-success);
  font-size: 11px;
  font-weight: 850;
}

.slot-pill::before {
  content: "";
  width: 6px;
  height: 6px;
  display: inline-block;
  margin-right: 5px;
  border-radius: 999px;
  background: currentColor;
  vertical-align: middle;
}

.profile-link {
  color: var(--color-brand-primary);
  font-size: 12px;
  font-weight: 850;
}

.doctor-cta {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: 8px;
  background: var(--color-brand-primary);
  color: var(--color-surface-elevated);
  font-size: 12px;
  font-weight: 850;
}

.empty-state {
  grid-column: 1 / -1;
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 750;
}

.pager {
  justify-content: center;
  padding: 32px clamp(16px, 7vw, 64px) 48px;
}

.pager button {
  width: 36px;
  height: 36px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 8px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  font-size: 13px;
  font-weight: 850;
}

.pager button.active {
  border-color: var(--color-brand-primary);
  background: var(--color-brand-primary);
  color: var(--color-surface-elevated);
}

@media (max-width: 1080px) {
  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 820px) {
  .nav-links {
    display: none;
  }

  .sort-row,
  .doctors-body {
    grid-template-columns: 1fr;
  }

  .sort-row {
    align-items: flex-start;
    flex-direction: column;
  }

  .filter-rail {
    position: static;
  }
}

@media (max-width: 560px) {
  .page-heading h1 {
    font-size: 30px;
    line-height: 38px;
  }

  .doctor-grid {
    grid-template-columns: 1fr;
  }

  .pager {
    flex-wrap: wrap;
  }
}
</style>
