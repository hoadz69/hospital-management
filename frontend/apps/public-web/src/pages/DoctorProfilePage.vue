<script setup lang="ts">
import {
  ArrowRight,
  Award,
  Building2,
  Calendar,
  CheckCircle2,
  Clock,
  GraduationCap,
  MapPin,
  RefreshCw,
  ShieldCheck,
  Star,
  Stethoscope,
  Sun
} from "lucide-vue-next";
import { computed, onMounted, ref, watch } from "vue";
import { RouterLink, useRoute } from "vue-router";
import type { ClinicService, StaffMember, WebsiteSettings } from "@clinic-saas/shared-types";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import { doesDoctorMatchService, formatBookingPrice } from "../components/publicBookingV3Model";
import {
  buildPublicDoctorProfile,
  findPublicDoctorById,
  publicDoctorProfileTabs
} from "../components/publicDoctorProfileModel";
import { resolveClinicBrandInfo } from "../components/publicEditorialV3Model";
import { bookingRoutePath, doctorsRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const route = useRoute();
const settings = ref<WebsiteSettings | null>(null);
const staff = ref<StaffMember[]>([]);
const services = ref<ClinicService[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const activeProfileTab = ref<string>(publicDoctorProfileTabs[0]);
const selectedScheduleIso = ref<string>("");

const brand = computed(() => resolveClinicBrandInfo(settings.value));
const doctorId = computed(() => String(route.params.doctorId ?? ""));
const doctor = computed(() => findPublicDoctorById(staff.value, doctorId.value));
const profile = computed(() => (doctor.value ? buildPublicDoctorProfile(doctor.value) : null));

const activeServices = computed(() => services.value.filter((service) => service.status === "active"));

const doctorServices = computed<ClinicService[]>(() => {
  if (!doctor.value) {
    return [];
  }
  const matched = activeServices.value.filter((service) => doesDoctorMatchService(doctor.value!, service));
  return matched.length > 0 ? matched : activeServices.value.slice(0, 4);
});

const scheduleDays = computed(() => profile.value?.scheduleDays ?? []);

watch(
  profile,
  (nextProfile) => {
    if (!nextProfile) return;
    const days = nextProfile.scheduleDays;
    if (days.length > 0 && !days.some((day) => day.isoDate === selectedScheduleIso.value)) {
      selectedScheduleIso.value = nextProfile.earliestDay.isoDate;
    }
  },
  { immediate: true }
);

watch(doctorId, () => {
  activeProfileTab.value = publicDoctorProfileTabs[0];
  if (profile.value) {
    selectedScheduleIso.value = profile.value.earliestDay.isoDate;
  }
});

const activeScheduleDay = computed(
  () => scheduleDays.value.find((day) => day.isoDate === selectedScheduleIso.value) ?? scheduleDays.value[0] ?? null
);

const activeMorningSlots = computed(() => {
  if (!activeScheduleDay.value) return [];
  const unavailable = new Set(activeScheduleDay.value.unavailableSlots);
  return activeScheduleDay.value.morningSlots.filter((slot) => !unavailable.has(slot));
});

const activeAfternoonSlots = computed(() => {
  if (!activeScheduleDay.value) return [];
  const unavailable = new Set(activeScheduleDay.value.unavailableSlots);
  return activeScheduleDay.value.afternoonSlots.filter((slot) => !unavailable.has(slot));
});

const earliestSlotInfo = computed(() => {
  const current = profile.value;
  if (!current) {
    return {
      label: "09:00 · Hôm nay",
      href: bookingRoutePath
    };
  }
  const firstDay = current.earliestDay;
  const firstSlot = current.earliestSlot;
  return {
    label: `${firstSlot} · ${firstDay.date}`,
    href: `${bookingRoutePath}?doctor=${current.id}&date=${firstDay.isoDate}&time=${firstSlot}`
  };
});

async function loadProfileData() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [snapshotRes, staffRes, servicesRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listStaff(),
      publicWebsiteClient.listServices()
    ]);
    settings.value = snapshotRes.data.settings;
    staff.value = staffRes.items;
    services.value = servicesRes.items;
  } catch {
    loadError.value = "Không thể tải hồ sơ bác sĩ lúc này. Vui lòng thử lại sau giây lát.";
  } finally {
    isLoading.value = false;
  }
}

onMounted(() => {
  void loadProfileData();
});

function switchTab(tab: string) {
  activeProfileTab.value = tab;
}
</script>

<template>
  <main class="doctor-profile-page" :class="{ 'has-mobile-cta': Boolean(profile) }">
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
      <div v-if="loadError" class="error-banner" role="alert">
        <p>{{ loadError }}</p>
        <button type="button" class="retry-btn" @click="loadProfileData">
          <RefreshCw :size="15" :stroke-width="2" aria-hidden="true" />
          <span>Thử tải lại</span>
        </button>
      </div>

      <div v-if="isLoading" class="loading-grid" aria-hidden="true">
        <div class="skeleton-panel tall"></div>
        <div class="skeleton-stack">
          <div class="skeleton-panel short"></div>
          <div class="skeleton-panel medium"></div>
        </div>
      </div>

      <section v-else-if="profile" class="profile-body" :aria-labelledby="`doctor-${profile.id}-title`">
        <!-- Cột trái Sticky Profile Card -->
        <aside class="profile-card">
          <DoctorAvatarPortrait
            :name="profile.name"
            :avatar-url="profile.avatarUrl"
            :tone="profile.tone"
            size="hero"
            :verified="true"
          />

          <span class="verified-pill">
            <ShieldCheck :size="15" :stroke-width="2" aria-hidden="true" />
            Đã xác thực chứng chỉ hành nghề Bộ Y tế
          </span>

          <div class="identity-block">
            <h1 :id="`doctor-${profile.id}-title`">{{ profile.title }}</h1>
            <p class="spec">{{ profile.specialty }}</p>
          </div>

          <!-- 3 chỉ số nổi bật -->
          <div class="metric-strip">
            <div class="metric-tile">
              <strong class="metric-value amber">
                <Star :size="14" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                {{ profile.rating }}
              </strong>
              <span>{{ profile.reviewCount }} đánh giá</span>
            </div>
            <div class="metric-tile">
              <strong class="metric-value">{{ profile.experienceYears }}+ năm</strong>
              <span>Kinh nghiệm</span>
            </div>
            <div class="metric-tile">
              <strong class="metric-value teal">
                {{ profile.insuranceSupport.includes("BHYT") ? "BHYT" : profile.insuranceSupport[0] }}
              </strong>
              <span>Hỗ trợ bảo hiểm</span>
            </div>
          </div>

          <dl class="facts-list">
            <div v-for="fact in profile.facts" :key="fact.label">
              <dt>{{ fact.label }}</dt>
              <dd>{{ fact.value }}</dd>
            </div>
          </dl>

          <div class="cta-stack">
            <RouterLink :to="earliestSlotInfo.href" class="booking-cta">
              <Calendar :size="17" :stroke-width="2" aria-hidden="true" />
              <span>Đặt lịch khám với bác sĩ này</span>
            </RouterLink>
            <p class="cta-reassurance">Không cần tài khoản · Xác nhận tức thì</p>
          </div>
        </aside>

        <!-- Cột phải: 4 Tab hoạt động thật 100% -->
        <div class="profile-detail">
          <div class="tabs-bar" role="tablist" aria-label="Nội dung hồ sơ bác sĩ">
            <button
              v-for="tab in publicDoctorProfileTabs"
              :key="tab"
              type="button"
              role="tab"
              class="tab-btn"
              :aria-selected="activeProfileTab === tab"
              :class="{ active: activeProfileTab === tab }"
              @click="switchTab(tab)"
            >
              <span>{{ tab }}</span>
              <span v-if="tab === 'Đánh giá'" class="tab-badge">{{ profile.reviewCount }}</span>
            </button>
          </div>

          <!-- TAB 1: TỔNG QUAN -->
          <div v-if="activeProfileTab === 'Tổng quan'" class="tab-panel" role="tabpanel">
            <article class="detail-card">
              <h2>Giới thiệu bác sĩ</h2>
              <p class="bio-text">{{ profile.bio }}</p>
              <h3>Lĩnh vực chuyên sâu</h3>
              <div class="focus-list">
                <span v-for="area in profile.focusAreas" :key="area">{{ area }}</span>
              </div>
            </article>

            <!-- Chọn lịch nhanh 7 ngày -->
            <article class="detail-card">
              <div class="card-head-row">
                <div>
                  <h2>Chọn nhanh khung giờ khám</h2>
                  <p class="card-sub">Chọn ngày và giờ phù hợp để đi thẳng đến bước xác nhận lịch hẹn.</p>
                </div>
                <button type="button" class="inline-link-btn" @click="switchTab('Lịch khám')">
                  <span>Xem đầy đủ 7 ngày</span>
                  <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                </button>
              </div>

              <div class="day-strip" role="group" aria-label="Chọn ngày khám nhanh">
                <button
                  v-for="day in scheduleDays"
                  :key="day.isoDate"
                  type="button"
                  class="day-chip"
                  :class="{ active: activeScheduleDay?.isoDate === day.isoDate }"
                  :aria-pressed="activeScheduleDay?.isoDate === day.isoDate"
                  @click="selectedScheduleIso = day.isoDate"
                >
                  <span>{{ day.label }}</span>
                  <strong>{{ day.date }}</strong>
                </button>
              </div>

              <div v-if="activeScheduleDay" class="quick-slots-wrap">
                <p class="active-day-heading">
                  <Calendar :size="15" :stroke-width="2" aria-hidden="true" />
                  <span>{{ activeScheduleDay.fullDate }}</span>
                </p>
                <div class="slot-grid-compact">
                  <RouterLink
                    v-for="slot in activeScheduleDay.slots.slice(0, 8)"
                    :key="`${activeScheduleDay.isoDate}-${slot}`"
                    :to="`${bookingRoutePath}?doctor=${profile.id}&date=${activeScheduleDay.isoDate}&time=${slot}`"
                    class="slot-link-btn"
                  >
                    {{ slot }}
                  </RouterLink>
                </div>
              </div>
            </article>

            <!-- Dịch vụ phụ trách tiêu biểu -->
            <article class="detail-card">
              <div class="card-head-row">
                <div>
                  <h2>Dịch vụ phụ trách tiêu biểu</h2>
                  <p class="card-sub">Giá khám công khai minh bạch trước khi đặt lịch.</p>
                </div>
                <button type="button" class="inline-link-btn" @click="switchTab('Chuyên môn')">
                  <span>Xem chuyên môn</span>
                  <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                </button>
              </div>

              <div class="service-rows">
                <div v-for="svc in doctorServices.slice(0, 3)" :key="svc.id" class="service-row-card">
                  <div class="service-row-info">
                    <strong>{{ svc.name }}</strong>
                    <span class="service-row-meta">
                      <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                      {{ svc.duration }} phút
                    </span>
                  </div>
                  <div class="service-row-right">
                    <span class="service-price">{{ formatBookingPrice(svc.price, svc.currency) }}</span>
                    <RouterLink
                      :to="`${bookingRoutePath}?service=${svc.id}&doctor=${profile.id}`"
                      class="service-book-link"
                    >
                      <span>Đặt lịch</span>
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </RouterLink>
                  </div>
                </div>
              </div>
            </article>

            <!-- 2 Đánh giá nổi bật -->
            <article class="detail-card">
              <div class="card-head-row">
                <div>
                  <h2>Đánh giá nổi bật từ người bệnh</h2>
                  <p class="card-sub">{{ profile.rating }} / 5.0 từ {{ profile.reviewCount }} lượt khám thực tế.</p>
                </div>
                <button type="button" class="inline-link-btn" @click="switchTab('Đánh giá')">
                  <span>Xem tất cả đánh giá</span>
                  <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                </button>
              </div>

              <div class="review-list">
                <div v-for="review in profile.reviews.slice(0, 2)" :key="review.id" class="review-card">
                  <div class="review-head">
                    <div>
                      <strong>{{ review.author }}</strong>
                      <span class="review-meta">{{ review.date }} · {{ review.serviceName }}</span>
                    </div>
                    <span class="verified-visit-badge">
                      <CheckCircle2 :size="13" :stroke-width="2" aria-hidden="true" />
                      Đã khám
                    </span>
                  </div>
                  <div class="review-stars" :aria-label="`${review.rating} trên 5 sao`">
                    <Star
                      v-for="s in 5"
                      :key="s"
                      :size="14"
                      :stroke-width="2"
                      :fill="s <= review.rating ? 'currentColor' : 'none'"
                      aria-hidden="true"
                    />
                  </div>
                  <p class="review-comment">{{ review.comment }}</p>
                </div>
              </div>
            </article>
          </div>

          <!-- TAB 2: CHUYÊN MÔN -->
          <div v-else-if="activeProfileTab === 'Chuyên môn'" class="tab-panel" role="tabpanel">
            <article class="detail-card">
              <div class="section-title-icon">
                <GraduationCap :size="20" :stroke-width="2" aria-hidden="true" />
                <h2>Quá trình đào tạo</h2>
              </div>
              <ol class="timeline-list">
                <li v-for="item in profile.educationTimeline" :key="item.period" class="timeline-item">
                  <span class="timeline-period">{{ item.period }}</span>
                  <div class="timeline-content">
                    <strong>{{ item.title }}</strong>
                    <p class="timeline-org">{{ item.organization }}</p>
                    <p class="timeline-detail">{{ item.detail }}</p>
                  </div>
                </li>
              </ol>
            </article>

            <article class="detail-card">
              <div class="section-title-icon">
                <Building2 :size="20" :stroke-width="2" aria-hidden="true" />
                <h2>Quá trình công tác</h2>
              </div>
              <ol class="timeline-list">
                <li v-for="item in profile.careerTimeline" :key="item.period" class="timeline-item">
                  <span class="timeline-period">{{ item.period }}</span>
                  <div class="timeline-content">
                    <strong>{{ item.title }}</strong>
                    <p class="timeline-org">{{ item.organization }}</p>
                    <p class="timeline-detail">{{ item.detail }}</p>
                  </div>
                </li>
              </ol>
            </article>

            <article class="detail-card">
              <div class="section-title-icon">
                <Award :size="20" :stroke-width="2" aria-hidden="true" />
                <h2>Chứng chỉ &amp; Thành tựu chuyên sâu</h2>
              </div>
              <ul class="cert-list">
                <li v-for="cert in profile.certificates" :key="cert">
                  <CheckCircle2 :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>{{ cert }}</span>
                </li>
              </ul>
            </article>

            <article class="detail-card">
              <div class="section-title-icon">
                <Stethoscope :size="20" :stroke-width="2" aria-hidden="true" />
                <h2>Danh sách dịch vụ bác sĩ phụ trách</h2>
              </div>
              <p class="card-sub">Chọn trực tiếp một dịch vụ bên dưới để điền sẵn bác sĩ và gói khám tại trang đặt lịch.</p>

              <div class="service-rows">
                <div v-for="svc in doctorServices" :key="svc.id" class="service-row-card detailed">
                  <div class="service-row-info">
                    <strong>{{ svc.name }}</strong>
                    <p class="service-row-desc">{{ svc.description }}</p>
                    <span class="service-row-meta">
                      <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                      Thời lượng dự kiến: {{ svc.duration }} phút
                    </span>
                  </div>
                  <div class="service-row-right">
                    <span class="service-price">{{ formatBookingPrice(svc.price, svc.currency) }}</span>
                    <RouterLink
                      :to="`${bookingRoutePath}?service=${svc.id}&doctor=${profile.id}`"
                      class="service-book-link primary"
                    >
                      <span>Đặt dịch vụ này</span>
                      <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                    </RouterLink>
                  </div>
                </div>
              </div>
            </article>
          </div>

          <!-- TAB 3: LỊCH KHÁM -->
          <div v-else-if="activeProfileTab === 'Lịch khám'" class="tab-panel" role="tabpanel">
            <article class="detail-card">
              <h2>Lịch khám trống trong 7 ngày tới</h2>
              <p class="card-sub">
                Chọn ngày và khung giờ phù hợp để chuyển thẳng sang bước xác nhận đặt lịch (không cần đăng nhập).
              </p>

              <div class="day-strip" role="group" aria-label="Chọn ngày khám trong 7 ngày tới">
                <button
                  v-for="day in scheduleDays"
                  :key="day.isoDate"
                  type="button"
                  class="day-chip"
                  :class="{ active: activeScheduleDay?.isoDate === day.isoDate }"
                  :aria-pressed="activeScheduleDay?.isoDate === day.isoDate"
                  @click="selectedScheduleIso = day.isoDate"
                >
                  <span>{{ day.label }}</span>
                  <strong>{{ day.date }}</strong>
                  <small>{{ day.slots.length }} giờ trống</small>
                </button>
              </div>

              <div v-if="activeScheduleDay" class="schedule-session-stack">
                <p class="active-day-heading">
                  <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>{{ activeScheduleDay.fullDate }}</span>
                </p>

                <div class="session-block">
                  <div class="session-title">
                    <Sun :size="16" :stroke-width="2" aria-hidden="true" />
                    <h3>Buổi sáng</h3>
                    <span>({{ activeMorningSlots.length }} khung giờ trống)</span>
                  </div>
                  <div class="slot-grid-full">
                    <RouterLink
                      v-for="slot in activeMorningSlots"
                      :key="`m-${activeScheduleDay.isoDate}-${slot}`"
                      :to="`${bookingRoutePath}?doctor=${profile.id}&date=${activeScheduleDay.isoDate}&time=${slot}`"
                      class="slot-link-btn large"
                    >
                      {{ slot }}
                    </RouterLink>
                  </div>
                </div>

                <div class="session-block">
                  <div class="session-title">
                    <Clock :size="16" :stroke-width="2" aria-hidden="true" />
                    <h3>Buổi chiều</h3>
                    <span>({{ activeAfternoonSlots.length }} khung giờ trống)</span>
                  </div>
                  <div class="slot-grid-full">
                    <RouterLink
                      v-for="slot in activeAfternoonSlots"
                      :key="`a-${activeScheduleDay.isoDate}-${slot}`"
                      :to="`${bookingRoutePath}?doctor=${profile.id}&date=${activeScheduleDay.isoDate}&time=${slot}`"
                      class="slot-link-btn large"
                    >
                      {{ slot }}
                    </RouterLink>
                  </div>
                </div>

                <div class="clinic-location-note">
                  <MapPin :size="16" :stroke-width="2" aria-hidden="true" />
                  <span>Địa điểm khám: <strong>{{ brand.address }}</strong> · Miễn phí đổi hoặc hủy lịch trước 2 giờ.</span>
                </div>
              </div>
            </article>
          </div>

          <!-- TAB 4: ĐÁNH GIÁ -->
          <div v-else class="tab-panel" role="tabpanel">
            <article class="detail-card">
              <h2>Đánh giá từ người bệnh đã khám</h2>

              <div class="rating-overview-box">
                <div class="rating-score-big">
                  <strong>{{ profile.rating }}</strong>
                  <span class="rating-scale">/ 5.0</span>
                  <div class="review-stars big" aria-hidden="true">
                    <Star v-for="s in 5" :key="s" :size="16" :stroke-width="2" fill="currentColor" />
                  </div>
                  <p>Dựa trên {{ profile.reviewCount }} lượt đánh giá đã xác thực</p>
                </div>

                <div class="rating-bars">
                  <div v-for="row in profile.ratingBreakdown" :key="row.stars" class="rating-bar-row">
                    <span class="bar-label">{{ row.stars }} sao</span>
                    <div class="bar-track" aria-hidden="true">
                      <div class="bar-fill" :style="{ width: `${row.percentage}%` }"></div>
                    </div>
                    <span class="bar-pct">{{ row.percentage }}%</span>
                  </div>
                </div>
              </div>

              <div class="review-list">
                <div v-for="review in profile.reviews" :key="review.id" class="review-card">
                  <div class="review-head">
                    <div>
                      <strong>{{ review.author }}</strong>
                      <span class="review-meta">{{ review.date }} · {{ review.serviceName }}</span>
                    </div>
                    <span class="verified-visit-badge">
                      <CheckCircle2 :size="13" :stroke-width="2" aria-hidden="true" />
                      Đã khám
                    </span>
                  </div>
                  <div class="review-stars" :aria-label="`${review.rating} trên 5 sao`">
                    <Star
                      v-for="s in 5"
                      :key="s"
                      :size="14"
                      :stroke-width="2"
                      :fill="s <= review.rating ? 'currentColor' : 'none'"
                      aria-hidden="true"
                    />
                  </div>
                  <p class="review-comment">{{ review.comment }}</p>
                  <div class="highlight-tags">
                    <span v-for="tag in review.highlights" :key="tag">{{ tag }}</span>
                  </div>
                </div>
              </div>
            </article>
          </div>
        </div>
      </section>

      <section v-else class="not-found-box">
        <h1>Không tìm thấy hồ sơ bác sĩ</h1>
        <p>Hồ sơ bác sĩ này hiện chưa công khai hoặc đã được cập nhật.</p>
        <RouterLink :to="doctorsRoutePath" class="booking-cta">Quay lại danh sách bác sĩ</RouterLink>
      </section>
    </div>

    <!-- Mobile Sticky Bottom Bar (≤ 980px) -->
    <div v-if="profile" class="mobile-sticky-cta" aria-label="Đặt lịch nhanh với bác sĩ">
      <div class="mobile-cta-meta">
        <strong>{{ profile.name }}</strong>
        <span>Sớm nhất: {{ earliestSlotInfo.label }}</span>
      </div>
      <RouterLink :to="earliestSlotInfo.href" class="mobile-cta-btn">
        <Calendar :size="16" :stroke-width="2" aria-hidden="true" />
        <span>Đặt lịch ngay</span>
      </RouterLink>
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
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.doctor-profile-page *,
.doctor-profile-page *::before,
.doctor-profile-page *::after {
  box-sizing: border-box;
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
  min-width: 0;
}

.page-wrap {
  padding: 28px 0 68px;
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

/* Loading Skeleton */
.loading-grid {
  display: grid;
  grid-template-columns: minmax(320px, 380px) minmax(0, 1fr);
  gap: 28px;
}

.skeleton-stack {
  display: grid;
  gap: 18px;
}

.skeleton-panel {
  border-radius: 20px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s infinite linear;
}

.skeleton-panel.tall { height: 520px; }
.skeleton-panel.short { height: 64px; }
.skeleton-panel.medium { height: 320px; }

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

/* Layout 2 cột */
.profile-body {
  display: grid;
  grid-template-columns: minmax(320px, 390px) minmax(0, 1fr);
  gap: 28px;
  align-items: start;
}

.profile-card,
.detail-card,
.not-found-box {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 24px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  min-width: 0;
}

/* Cột trái Sticky */
.profile-card {
  position: sticky;
  top: 90px;
  display: grid;
  gap: 16px;
}

.verified-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  width: fit-content;
  padding: 6px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.identity-block {
  display: grid;
  gap: 4px;
}

.profile-card h1 {
  margin: 0;
  font-size: 23px;
  line-height: 1.3;
  font-weight: 800;
}

.spec {
  margin: 0;
  color: #0F766E;
  font-size: 15px;
  font-weight: 700;
}

.metric-strip {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 8px;
}

.metric-tile {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 10px 8px;
  text-align: center;
  display: grid;
  gap: 3px;
}

.metric-value {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 4px;
  font-size: 14.5px;
  font-weight: 800;
  color: #0F172A;
  font-variant-numeric: tabular-nums;
}

.metric-value.amber {
  color: #B45309;
}

.metric-value.teal {
  color: #0F766E;
}

.metric-tile span {
  font-size: 11.5px;
  color: #64748B;
  font-weight: 500;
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
  font-size: 13px;
}

.facts-list dt {
  color: #64748B;
  flex-shrink: 0;
}

.facts-list dd {
  margin: 0;
  font-weight: 600;
  text-align: right;
  color: #0F172A;
}

.cta-stack {
  display: grid;
  gap: 8px;
  margin-top: 4px;
}

.booking-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 50px;
  padding: 0 20px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14.5px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.25);
  transition: transform 150ms ease, box-shadow 150ms ease;
}

.booking-cta:hover {
  transform: translateY(-1px);
  box-shadow: 0 10px 22px rgba(13, 148, 136, 0.32);
}

.cta-reassurance {
  margin: 0;
  text-align: center;
  font-size: 12.5px;
  color: #64748B;
  font-weight: 500;
}

/* Cột phải & Tabs */
.profile-detail {
  display: grid;
  gap: 20px;
  min-width: 0;
}

.tabs-bar {
  display: flex;
  gap: 6px;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 6px;
  box-shadow: 0 2px 10px rgba(15, 23, 42, 0.03);
}

.tab-btn {
  flex: 1 1 0;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 6px;
  min-height: 44px;
  padding: 0 12px;
  border: 0;
  border-radius: 11px;
  background: transparent;
  color: #475569;
  font: inherit;
  font-size: 13.5px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
  transition: background-color 140ms ease, color 140ms ease;
}

.tab-btn:hover {
  background: #F8FAFC;
  color: #0F766E;
}

.tab-btn.active {
  background: #0D9488;
  color: #FFFFFF;
}

.tab-badge {
  padding: 1px 7px;
  border-radius: 999px;
  background: rgba(15, 23, 42, 0.08);
  font-size: 11.5px;
  font-variant-numeric: tabular-nums;
}

.tab-btn.active .tab-badge {
  background: rgba(255, 255, 255, 0.22);
  color: #FFFFFF;
}

.tab-panel {
  display: grid;
  gap: 20px;
  min-width: 0;
}

.detail-card {
  display: grid;
  gap: 14px;
}

.detail-card h2 {
  margin: 0;
  font-size: 19px;
  line-height: 1.35;
  font-weight: 700;
}

.detail-card h3 {
  margin: 4px 0 0;
  font-size: 15px;
  font-weight: 700;
}

.bio-text,
.card-sub {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.65;
}

.card-head-row {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px 16px;
}

.inline-link-btn {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  border: 0;
  background: #F0FDFA;
  color: #0F766E;
  padding: 7px 12px;
  border-radius: 999px;
  font: inherit;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
  white-space: nowrap;
}

.inline-link-btn:hover {
  background: #CCFBF1;
}

.focus-list {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.focus-list span {
  padding: 6px 13px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

/* Chọn ngày & khung giờ */
.day-strip {
  display: grid;
  grid-template-columns: repeat(7, minmax(0, 1fr));
  gap: 8px;
}

.day-chip {
  min-height: 62px;
  padding: 8px 6px;
  border-radius: 12px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  font: inherit;
  display: grid;
  justify-items: center;
  align-content: center;
  gap: 2px;
  cursor: pointer;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease;
}

.day-chip span {
  font-size: 11.5px;
  font-weight: 600;
  color: #64748B;
}

.day-chip strong {
  font-size: 13.5px;
  font-weight: 800;
  font-variant-numeric: tabular-nums;
}

.day-chip small {
  font-size: 10.5px;
  color: #0F766E;
  font-weight: 600;
}

.day-chip:hover {
  border-color: #99F6E4;
  background: #F0FDFA;
}

.day-chip.active {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.day-chip.active span,
.day-chip.active small {
  color: #CCFBF1;
}

.quick-slots-wrap,
.schedule-session-stack {
  display: grid;
  gap: 14px;
}

.active-day-heading {
  margin: 0;
  display: inline-flex;
  align-items: center;
  gap: 7px;
  font-size: 14px;
  font-weight: 700;
  color: #0F766E;
}

.slot-grid-compact {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 9px;
}

.slot-grid-full {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(96px, 1fr));
  gap: 10px;
}

.slot-link-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 44px;
  padding: 0 10px;
  border-radius: 10px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  text-decoration: none;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.slot-link-btn:hover {
  border-color: #0D9488;
  background: #0D9488;
  color: #FFFFFF;
}

.session-block {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 14px;
  padding: 16px;
  display: grid;
  gap: 12px;
}

.session-title {
  display: flex;
  align-items: center;
  gap: 8px;
  color: #0F766E;
}

.session-title h3 {
  margin: 0;
  font-size: 14.5px;
  color: #0F172A;
}

.session-title span {
  font-size: 12.5px;
  color: #64748B;
  font-weight: 500;
}

.clinic-location-note {
  display: flex;
  align-items: flex-start;
  gap: 8px;
  padding: 12px 14px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13.5px;
  line-height: 1.5;
}

.clinic-location-note svg {
  flex-shrink: 0;
  margin-top: 2px;
}

/* Dịch vụ phụ trách */
.service-rows {
  display: grid;
  gap: 12px;
}

.service-row-card {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 14px 16px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
}

.service-row-info {
  display: grid;
  gap: 4px;
  min-width: 0;
}

.service-row-info strong {
  font-size: 15px;
  color: #0F172A;
}

.service-row-desc {
  margin: 0;
  font-size: 13px;
  color: #475569;
  line-height: 1.5;
}

.service-row-meta {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  font-size: 12.5px;
  color: #64748B;
}

.service-row-right {
  display: flex;
  align-items: center;
  gap: 12px;
  flex-shrink: 0;
}

.service-price {
  font-size: 15.5px;
  font-weight: 800;
  color: #0F766E;
  white-space: nowrap;
  font-variant-numeric: tabular-nums;
}

.service-book-link {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  min-height: 38px;
  padding: 0 13px;
  border-radius: 10px;
  border: 1px solid #0D9488;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.service-book-link.primary,
.service-book-link:hover {
  background: #0D9488;
  color: #FFFFFF;
}

/* Timeline Chuyên môn */
.section-title-icon {
  display: flex;
  align-items: center;
  gap: 9px;
  color: #0D9488;
}

.section-title-icon h2 {
  color: #0F172A;
}

.timeline-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 16px;
}

.timeline-item {
  display: grid;
  grid-template-columns: 118px minmax(0, 1fr);
  gap: 14px;
  padding-left: 14px;
  border-left: 2px solid #99F6E4;
}

.timeline-period {
  font-size: 12.5px;
  font-weight: 700;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.timeline-content {
  display: grid;
  gap: 3px;
}

.timeline-content strong {
  font-size: 15px;
  color: #0F172A;
}

.timeline-org {
  margin: 0;
  font-size: 13.5px;
  font-weight: 600;
  color: #334155;
}

.timeline-detail {
  margin: 0;
  font-size: 13.5px;
  color: #64748B;
  line-height: 1.55;
}

.cert-list {
  list-style: none;
  margin: 0;
  padding: 0;
  display: grid;
  gap: 10px;
}

.cert-list li {
  display: flex;
  align-items: flex-start;
  gap: 9px;
  font-size: 14px;
  color: #334155;
  line-height: 1.5;
}

.cert-list svg {
  color: #059669;
  flex-shrink: 0;
  margin-top: 2px;
}

/* Đánh giá */
.rating-overview-box {
  display: grid;
  grid-template-columns: 200px minmax(0, 1fr);
  gap: 24px;
  align-items: center;
  padding: 18px 20px;
  border-radius: 16px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
}

.rating-score-big {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 4px;
}

.rating-score-big strong {
  font-size: 38px;
  line-height: 1.1;
  font-weight: 800;
  color: #0F172A;
  font-variant-numeric: tabular-nums;
}

.rating-scale {
  font-size: 13px;
  color: #64748B;
  font-weight: 600;
}

.rating-score-big p {
  margin: 4px 0 0;
  font-size: 12.5px;
  color: #64748B;
}

.rating-bars {
  display: grid;
  gap: 8px;
}

.rating-bar-row {
  display: grid;
  grid-template-columns: 44px minmax(0, 1fr) 38px;
  align-items: center;
  gap: 10px;
  font-size: 12.5px;
  color: #475569;
  font-variant-numeric: tabular-nums;
}

.bar-track {
  height: 8px;
  border-radius: 999px;
  background: #E2E8F0;
  overflow: hidden;
}

.bar-fill {
  height: 100%;
  border-radius: 999px;
  background: linear-gradient(90deg, #F59E0B 0%, #D97706 100%);
}

.bar-pct {
  text-align: right;
  font-weight: 600;
}

.review-list {
  display: grid;
  gap: 14px;
}

.review-card {
  padding: 16px 18px;
  border-radius: 14px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  display: grid;
  gap: 8px;
}

.review-head {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-start;
  justify-content: space-between;
  gap: 8px;
}

.review-head strong {
  display: block;
  font-size: 14.5px;
  color: #0F172A;
}

.review-meta {
  display: block;
  font-size: 12.5px;
  color: #64748B;
}

.verified-visit-badge {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 3px 9px;
  border-radius: 999px;
  background: #ECFDF5;
  color: #047857;
  font-size: 12px;
  font-weight: 700;
}

.review-stars {
  display: inline-flex;
  gap: 3px;
  color: #F59E0B;
}

.review-comment {
  margin: 0;
  font-size: 14px;
  color: #334155;
  line-height: 1.6;
}

.highlight-tags {
  display: flex;
  flex-wrap: wrap;
  gap: 6px;
}

.highlight-tags span {
  padding: 4px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0F766E;
  font-size: 12px;
  font-weight: 600;
}

.not-found-box {
  text-align: center;
  display: grid;
  justify-items: center;
  gap: 12px;
  padding: 48px 24px;
}

/* Mobile Sticky Bottom Bar */
.mobile-sticky-cta {
  display: none;
}

@media (max-width: 980px) {
  .container {
    width: min(1240px, calc(100% - 24px));
  }

  .doctor-profile-page.has-mobile-cta {
    padding-bottom: 86px;
  }

  .loading-grid,
  .profile-body {
    grid-template-columns: 1fr;
  }

  .profile-card {
    position: static;
  }

  .tabs-bar {
    overflow-x: auto;
    scrollbar-width: none;
    -webkit-overflow-scrolling: touch;
  }

  .tabs-bar::-webkit-scrollbar {
    display: none;
  }

  .tab-btn {
    flex: 0 0 auto;
    padding: 0 15px;
  }

  .day-strip {
    display: flex;
    overflow-x: auto;
    gap: 8px;
    padding-bottom: 4px;
    scrollbar-width: none;
  }

  .day-strip::-webkit-scrollbar {
    display: none;
  }

  .day-chip {
    flex: 0 0 88px;
  }

  .mobile-sticky-cta {
    position: fixed;
    left: 0;
    right: 0;
    bottom: 0;
    z-index: 45;
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 10px;
    padding: 10px 14px;
    background: rgba(255, 255, 255, 0.96);
    backdrop-filter: blur(10px);
    border-top: 1px solid #E2E8F0;
    box-shadow: 0 -8px 24px rgba(15, 23, 42, 0.08);
  }

  .mobile-cta-meta {
    display: grid;
    gap: 2px;
    min-width: 0;
    flex: 1 1 auto;
  }

  .mobile-cta-meta strong {
    font-size: 13.5px;
    color: #0F172A;
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
  }

  .mobile-cta-meta span {
    font-size: 12px;
    color: #0F766E;
    font-weight: 700;
    font-variant-numeric: tabular-nums;
    white-space: nowrap;
  }

  .mobile-cta-btn {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    min-height: 46px;
    padding: 0 14px;
    border-radius: 12px;
    background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
    color: #FFFFFF;
    font-size: 13px;
    font-weight: 700;
    text-decoration: none;
    white-space: nowrap;
    flex-shrink: 0;
  }
}

@media (max-width: 640px) {
  .detail-card,
  .profile-card {
    padding: 18px;
  }

  .slot-grid-compact {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .service-row-card {
    flex-direction: column;
    align-items: flex-start;
  }

  .service-row-right {
    width: 100%;
    justify-content: space-between;
  }

  .timeline-item {
    grid-template-columns: 1fr;
    gap: 4px;
  }

  .rating-overview-box {
    grid-template-columns: 1fr;
    gap: 16px;
  }
}
</style>
