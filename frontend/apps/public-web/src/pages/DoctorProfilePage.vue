<script setup lang="ts">
import { Calendar, CheckCircle2, Star } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  buildPublicDoctorProfile,
  findPublicDoctorById,
  publicDoctorProfileTabs,
  publicDoctorScheduleDays
} from "../components/publicDoctorProfileModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { doctorsRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const activeProfileTab = ref(publicDoctorProfileTabs[0]);

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const doctorId = computed(() => String(route.params.doctorId ?? ""));
const doctor = computed(() => findPublicDoctorById(staff.value, doctorId.value));
const profile = computed(() => (doctor.value ? buildPublicDoctorProfile(doctor.value) : null));
const initials = computed(() => {
  const parts = (profile.value?.name || "BS").split(/\s+/).filter(Boolean).slice(-2);
  return parts.map((p) => p[0]?.toUpperCase() ?? "").join("") || "BS";
});

onMounted(async () => {
  try {
    const [snapshotRes, staffRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    staff.value = staffRes.items;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải hồ sơ bác sĩ lúc này.";
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="doctor-profile-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="doctorsRoutePath"
      back-label="Quay lại Đội ngũ Bác sĩ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Đội ngũ bác sĩ', to: doctorsRoutePath },
        { label: profile?.name ?? 'Hồ sơ bác sĩ' }
      ]"
    />

    <div class="container page-wrap">
      <p v-if="isLoading" class="load-note">Đang tải hồ sơ bác sĩ...</p>
      <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>

      <section v-if="profile" class="profile-body" :aria-labelledby="`doctor-${profile.id}-title`">
        <aside class="profile-card">
          <div class="portrait" aria-hidden="true">{{ initials }}</div>
          <span class="verified-pill">
            <CheckCircle2 :size="14" :stroke-width="2" aria-hidden="true" />
            Bác sĩ đã xác thực chứng chỉ hành nghề
          </span>
          <h1 :id="`doctor-${profile.id}-title`">{{ profile.title }}</h1>
          <p class="spec">{{ profile.specialty }}</p>
          <div class="rating-row">
            <Star :size="16" :stroke-width="2" fill="currentColor" aria-hidden="true" />
            <strong>{{ profile.rating }} / 5.0</strong>
            <span>({{ profile.reviewCount }} đánh giá từ người bệnh)</span>
          </div>

          <dl class="facts-list">
            <div v-for="fact in profile.facts" :key="fact.label">
              <dt>{{ fact.label }}</dt>
              <dd>{{ fact.value }}</dd>
            </div>
          </dl>

          <RouterLink :to="profile.bookingHref" class="booking-cta">
            <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám với bác sĩ này</span>
          </RouterLink>
        </aside>

        <div class="profile-detail">
          <div class="tabs" role="tablist" aria-label="Nội dung hồ sơ bác sĩ">
            <button
              v-for="tab in publicDoctorProfileTabs"
              :key="tab"
              type="button"
              role="tab"
              :aria-selected="activeProfileTab === tab"
              :class="{ active: activeProfileTab === tab }"
              @click="activeProfileTab = tab"
            >
              {{ tab }}
            </button>
          </div>

          <article class="detail-card">
            <h2>Giới thiệu chuyên môn</h2>
            <p>{{ profile.bio }}</p>
            <h3>Lĩnh vực chuyên sâu</h3>
            <div class="focus-list">
              <span v-for="area in profile.focusAreas" :key="area">{{ area }}</span>
            </div>
          </article>

          <article class="schedule-card">
            <h2>Lịch khám trống trong 7 ngày tới</h2>
            <p class="schedule-hint">Chọn trực tiếp một khung giờ bên dưới để chuyển nhanh sang trang đặt lịch (không cần đăng nhập).</p>
            <div class="schedule-grid">
              <div v-for="day in publicDoctorScheduleDays" :key="day.label" class="schedule-day">
                <strong>{{ day.label }}</strong>
                <span>{{ day.date }}</span>
                <RouterLink
                  v-for="slot in day.slots"
                  :key="slot"
                  :to="`${profile.bookingHref}&time=${slot}`"
                >
                  {{ slot }}
                </RouterLink>
              </div>
            </div>
          </article>
        </div>
      </section>

      <section v-else-if="!isLoading" class="not-found-box">
        <h1>Không tìm thấy hồ sơ bác sĩ</h1>
        <p>Hồ sơ bác sĩ này hiện chưa công khai hoặc đã được cập nhật.</p>
        <RouterLink :to="doctorsRoutePath" class="booking-cta">Quay lại danh sách bác sĩ</RouterLink>
      </section>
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
.doctor-profile-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.page-wrap {
  padding: 32px 0 64px;
}

.load-note {
  margin: 0 0 16px;
  color: #0F766E;
  font-weight: 600;
}

.error-note {
  color: #DC2626;
}

.profile-body {
  display: grid;
  grid-template-columns: minmax(320px, 420px) minmax(0, 1fr);
  gap: 28px;
  align-items: start;
}

.profile-card,
.detail-card,
.schedule-card,
.not-found-box {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 26px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
}

.profile-card {
  display: grid;
  gap: 14px;
}

.portrait {
  min-height: 220px;
  border-radius: 16px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-size: 44px;
  font-weight: 800;
}

.verified-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.profile-card h1 {
  margin: 0;
  font-size: 24px;
  font-weight: 800;
}

.spec {
  margin: 0;
  color: #0F766E;
  font-size: 15px;
  font-weight: 700;
}

.rating-row {
  display: flex;
  align-items: center;
  gap: 6px;
  font-size: 14px;
}

.rating-row svg {
  color: #F59E0B;
}

.rating-row span {
  color: #64748B;
  font-size: 13px;
}

.facts-list {
  margin: 0;
  display: grid;
  gap: 8px;
}

.facts-list div {
  display: flex;
  justify-content: space-between;
  gap: 12px;
  padding-top: 8px;
  border-top: 1px solid #F1F5F9;
  font-size: 13.5px;
}

.facts-list dt {
  color: #64748B;
}

.facts-list dd {
  margin: 0;
  font-weight: 600;
  text-align: right;
}

.booking-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  padding: 0 22px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-weight: 700;
  text-decoration: none;
}

.profile-detail {
  display: grid;
  gap: 20px;
}

.tabs {
  display: flex;
  gap: 6px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 6px;
}

.tabs button {
  flex: 1;
  min-height: 40px;
  border: 0;
  border-radius: 10px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
}

.tabs button.active {
  background: #0D9488;
  color: #FFFFFF;
}

.detail-card,
.schedule-card {
  display: grid;
  gap: 12px;
}

.detail-card h2,
.schedule-card h2 {
  margin: 0;
  font-size: 20px;
}

.detail-card h3 {
  margin: 6px 0 0;
  font-size: 15px;
}

.detail-card p,
.schedule-hint {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.65;
}

.focus-list {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.focus-list span {
  padding: 6px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.schedule-grid {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
}

.schedule-day {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 10px 8px;
  display: grid;
  justify-items: center;
  align-content: start;
  gap: 6px;
}

.schedule-day strong {
  font-size: 12px;
  color: #64748B;
}

.schedule-day span {
  font-size: 13.5px;
  font-weight: 700;
}

.schedule-day a {
  width: 100%;
  padding: 6px 0;
  border-radius: 8px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
  text-align: center;
  text-decoration: none;
}

.schedule-day a:hover {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.not-found-box {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
}

@media (max-width: 980px) {
  .profile-body {
    grid-template-columns: 1fr;
  }

  .schedule-grid {
    grid-template-columns: repeat(3, minmax(0, 1fr));
  }
}
</style>
