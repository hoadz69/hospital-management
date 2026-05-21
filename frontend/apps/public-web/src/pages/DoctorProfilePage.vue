<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { StaffMember } from "@clinic-saas/shared-types";
import {
  buildPublicDoctorProfile,
  findPublicDoctorById,
  publicDoctorProfileTabs,
  publicDoctorScheduleDays
} from "../components/publicDoctorProfileModel";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

const route = useRoute();
const staff = ref<StaffMember[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");

const doctorId = computed(() => String(route.params.doctorId ?? ""));
const doctor = computed(() => findPublicDoctorById(staff.value, doctorId.value));
const profile = computed(() => doctor.value ? buildPublicDoctorProfile(doctor.value) : null);
const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.listStaff();
    staff.value = result.items;
    source.value = result.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc ho so bac si.";
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="doctor-profile-page">
    <nav class="profile-topbar" aria-label="Website navigation">
      <RouterLink to="/" class="brand-link">ClinicOS · {{ profile?.name ?? "Ho so bac si" }}</RouterLink>
      <div>
        <RouterLink to="/search">Tim kiem</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/booking">Dat lich</RouterLink>
      </div>
    </nav>

    <p class="breadcrumb">
      <RouterLink to="/">Trang chu</RouterLink> / <RouterLink to="/doctors">Bac si</RouterLink> / {{ profile?.name ?? doctorId }}
    </p>

    <p v-if="isLoading" class="load-state">Dang tai ho so bac si...</p>
    <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>

    <section v-if="profile" class="profile-body" :aria-labelledby="`doctor-${profile.id}-title`">
      <aside class="profile-card">
        <div class="portrait" aria-hidden="true">{{ profile.name.slice(0, 2).toUpperCase() }}</div>
        <h1 :id="`doctor-${profile.id}-title`">{{ profile.title }}</h1>
        <p>{{ profile.specialty }}</p>
        <div class="rating-row">
          <strong>{{ profile.rating }}</strong>
          <span>({{ profile.reviewCount }} danh gia)</span>
          <span>{{ sourceLabel }}</span>
        </div>
        <dl>
          <div v-for="fact in profile.facts" :key="fact.label">
            <dt>{{ fact.label }}</dt>
            <dd>{{ fact.value }}</dd>
          </div>
        </dl>
        <RouterLink :to="profile.bookingHref" class="booking-cta">Dat lich voi bac si nay</RouterLink>
      </aside>

      <div class="profile-detail">
        <div class="tabs" role="tablist" aria-label="Noi dung ho so bac si">
          <button
            v-for="(tab, index) in publicDoctorProfileTabs"
            :key="tab"
            type="button"
            role="tab"
            :aria-selected="index === 0"
            :class="{ active: index === 0 }"
          >
            {{ tab }}
          </button>
        </div>

        <article class="detail-card">
          <h2>Tieu su</h2>
          <p>{{ profile.bio }}</p>
          <h3>Linh vuc chuyen sau</h3>
          <div class="focus-list">
            <span v-for="area in profile.focusAreas" :key="area">{{ area }}</span>
          </div>
        </article>

        <article class="schedule-card">
          <h2>Lich trong 7 ngay toi</h2>
          <div class="schedule-grid">
            <div v-for="day in publicDoctorScheduleDays" :key="day.label" class="schedule-day">
              <strong>{{ day.label }}</strong>
              <span>{{ day.date }}</span>
              <RouterLink v-for="slot in day.slots" :key="slot" :to="`${profile.bookingHref}&time=${slot}`">
                {{ slot }}
              </RouterLink>
            </div>
          </div>
        </article>
      </div>
    </section>

    <section v-else-if="!isLoading" class="not-found">
      <h1>Khong tim thay bac si</h1>
      <p>Ho so nay chua co trong danh sach nhan su cong khai.</p>
      <RouterLink to="/doctors">Quay lai danh sach bac si</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.doctor-profile-page {
  min-height: 100vh;
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.profile-topbar,
.profile-topbar div,
.rating-row,
.tabs,
.schedule-grid {
  display: flex;
  align-items: center;
}

.profile-topbar {
  justify-content: space-between;
  gap: 24px;
  border: 1px solid var(--color-border-subtle);
  background: var(--color-surface-elevated);
  padding: 18px clamp(16px, 6vw, 64px);
}

.brand-link,
.profile-topbar a,
.breadcrumb a,
.booking-cta,
.schedule-day a,
.not-found a {
  text-decoration: none;
}

.brand-link {
  color: var(--color-text-primary);
  font-size: 16px;
  font-weight: 900;
}

.profile-topbar div {
  gap: 22px;
}

.profile-topbar a,
.breadcrumb,
.breadcrumb a {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.breadcrumb {
  margin: 0;
  padding: 16px clamp(16px, 6vw, 64px) 0;
}

.load-state {
  margin: 0;
  padding: 14px clamp(16px, 6vw, 64px) 0;
  font-size: 13px;
  font-weight: 800;
}

.error-state {
  color: var(--color-status-danger);
}

.profile-body {
  display: grid;
  grid-template-columns: minmax(320px, 500px) minmax(0, 1fr);
  gap: 32px;
  padding: 24px clamp(16px, 6vw, 64px) 48px;
}

.profile-card,
.detail-card,
.schedule-card,
.not-found {
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
}

.profile-card {
  display: grid;
  gap: 16px;
  align-content: start;
  padding: 28px;
}

.portrait {
  min-height: 360px;
  display: grid;
  place-items: center;
  border-radius: 16px;
  background: color-mix(in srgb, var(--color-status-danger) 86%, var(--color-surface-muted));
  color: var(--color-on-brand);
  font-size: 32px;
  font-weight: 900;
}

.profile-card h1,
.profile-card p,
.detail-card h2,
.detail-card h3,
.detail-card p,
.schedule-card h2,
.not-found h1,
.not-found p {
  margin: 0;
}

.profile-card h1 {
  font-size: 26px;
  line-height: 32px;
}

.profile-card p,
.detail-card p,
.not-found p {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 24px;
}

.rating-row {
  gap: 8px;
  flex-wrap: wrap;
}

.rating-row strong {
  color: var(--color-status-warning);
}

.rating-row span {
  color: var(--color-text-secondary);
  font-size: 12px;
}

.profile-card dl {
  display: grid;
  gap: 8px;
  margin: 0;
}

.profile-card dl div {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  gap: 12px;
  padding: 8px 0;
}

.profile-card dt {
  color: var(--color-text-secondary);
  font-size: 12px;
}

.profile-card dd {
  margin: 0;
  font-size: 13px;
  font-weight: 850;
}

.booking-cta,
.not-found a {
  min-height: 48px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: var(--radius-button);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  padding: 0 24px;
  font-weight: 850;
}

.profile-detail {
  display: grid;
  align-content: start;
  gap: 16px;
}

.tabs {
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 12px;
  background: var(--color-surface-elevated);
  padding: 6px;
}

.tabs button {
  flex: 1;
  min-height: 40px;
  border: 0;
  border-radius: 8px;
  background: transparent;
  color: var(--color-text-secondary);
  font: inherit;
  font-size: 13px;
  font-weight: 750;
}

.tabs button.active {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
}

.detail-card,
.schedule-card {
  display: grid;
  gap: 14px;
  padding: 24px 28px;
}

.detail-card h2,
.schedule-card h2 {
  font-size: 20px;
}

.detail-card h3 {
  font-size: 14px;
}

.focus-list {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.focus-list span {
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  padding: 5px 10px;
  font-size: 12px;
  font-weight: 800;
}

.schedule-grid {
  align-items: stretch;
  gap: 8px;
  overflow-x: auto;
}

.schedule-day {
  min-width: 104px;
  display: grid;
  justify-items: center;
  gap: 6px;
  border-radius: 12px;
  background: var(--color-surface-muted);
  padding: 12px;
}

.schedule-day strong {
  color: var(--color-text-secondary);
  font-size: 11px;
}

.schedule-day span {
  font-size: 14px;
  font-weight: 900;
}

.schedule-day a {
  width: 100%;
  border: 1px solid var(--color-border-subtle);
  border-radius: 6px;
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
  padding: 5px 0;
  font-size: 11px;
  text-align: center;
}

.not-found {
  display: grid;
  justify-items: start;
  gap: 12px;
  margin: 24px clamp(16px, 6vw, 64px);
  padding: 28px;
}

@media (max-width: 980px) {
  .profile-body {
    grid-template-columns: 1fr;
  }

  .portrait {
    min-height: 260px;
  }
}

@media (max-width: 620px) {
  .profile-topbar {
    align-items: flex-start;
    flex-direction: column;
  }

  .profile-topbar div,
  .tabs {
    width: 100%;
    overflow-x: auto;
  }

  .tabs button {
    min-width: 112px;
  }

  .profile-card dl div {
    grid-template-columns: 1fr;
  }
}
</style>
