<script setup lang="ts">
import {
  ArrowRight,
  Award,
  BadgeCheck,
  FileHeart,
  FlaskConical,
  HeartHandshake,
  MapPin,
  Phone,
  ShieldCheck,
  Stethoscope,
  Zap
} from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import DoctorAvatarPortrait from "../components/DoctorAvatarPortrait.vue";
import MedicalEditorialArtwork from "../components/MedicalEditorialArtwork.vue";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  canonicalizeVietnameseSpecialty,
  defaultAboutMilestones,
  defaultAboutValues,
  getCmsSectionText,
  resolveClinicBrandInfo,
  resolveDoctorPortraitTone
} from "../components/publicEditorialV3Model";
import { bookingRoutePath, contactRoutePath, doctorsRoutePath, homeRoutePath } from "../router/paths";
import { publicWebsiteClient } from "../services/publicWebsiteClient";

const settings = ref<WebsiteSettings | null>(null);
const aboutPage = ref<WebsitePage | null>(null);
const staffList = ref<StaffMember[]>([]);
const isLoading = ref(true);

const brand = computed(() => resolveClinicBrandInfo(settings.value));

const heroTitle = computed(() =>
  getCmsSectionText(
    aboutPage.value,
    "hero",
    "title",
    `Chăm sóc y khoa chuẩn mực & tận tâm tại ${brand.value.brandName}`
  )
);

const heroSubtitle = computed(() =>
  getCmsSectionText(
    aboutPage.value,
    "hero",
    "subtitle",
    settings.value?.seoMeta.description
      || "Kết hợp đội ngũ bác sĩ đầu ngành, trang thiết bị chẩn đoán hiện đại và trải nghiệm đặt lịch không chờ đợi."
  )
);

const missionCopy = computed(() =>
  getCmsSectionText(
    aboutPage.value,
    "mission",
    "subtitle",
    "Mang dịch vụ khám chữa bệnh minh bạch, cá thể hóa và dễ tiếp cận đến từng gia đình Việt Nam."
  )
);

const pillars = [
  {
    icon: Stethoscope,
    title: "Bác sĩ chuyên khoa sâu",
    detail: "100% bác sĩ có chứng chỉ hành nghề, nhiều năm kinh nghiệm tại các bệnh viện tuyến cuối."
  },
  {
    icon: Zap,
    title: "Quy trình không chờ đợi",
    detail: "Đặt lịch trong 60 giây không cần đăng nhập và nhận kết quả xét nghiệm trực tuyến."
  },
  {
    icon: ShieldCheck,
    title: "Minh bạch & bảo mật",
    detail: "Niêm yết giá rõ ràng trước khi khám, bảo mật hồ sơ bệnh án đa lớp."
  }
];

const accreditations = [
  { label: "Bộ Y Tế cấp phép", icon: ShieldCheck },
  { label: "ISO 9001:2015", icon: Award },
  { label: "Bảo hiểm Y tế (BHYT)", icon: FileHeart },
  { label: "Bảo Việt & PVI Care", icon: HeartHandshake },
  { label: "Manulife & Prudential", icon: BadgeCheck },
  { label: "Chứng nhận Lab chuẩn quốc tế", icon: FlaskConical }
];

type LeadershipCard = {
  id: string;
  name: string;
  role: string;
  bio: string;
  avatarUrl: string | null;
  tone: string;
  profileHref: string;
};

const leadershipTeam = computed<LeadershipCard[]>(() => {
  const activeDoctors = staffList.value.filter((s) => s.status === "active" && s.role === "doctor");
  if (activeDoctors.length > 0) {
    return activeDoctors.slice(0, 4).map((member) => {
      const specialty = canonicalizeVietnameseSpecialty(member.specialization);
      return {
        id: member.id,
        name: member.fullName,
        role: specialty,
        bio: `Phụ trách chuyên môn ${specialty} với quy trình thăm khám tận tâm và lịch tiếp nhận linh hoạt.`,
        avatarUrl: member.avatarUrl ?? null,
        tone: resolveDoctorPortraitTone(specialty),
        profileHref: `${doctorsRoutePath}/${encodeURIComponent(member.id)}`
      };
    });
  }

  return [
    {
      id: "lead-1",
      name: "BS. CKII Trần Quốc Huy",
      role: "Giám đốc Chuyên môn · Tim mạch",
      bio: "16 năm kinh nghiệm điều trị tim mạch can thiệp và tầm soát chuyển hóa.",
      avatarUrl: null,
      tone: "rose",
      profileHref: doctorsRoutePath
    },
    {
      id: "lead-2",
      name: "BS. CKI Nguyễn Thanh Lan",
      role: "Trưởng khoa · Nội tổng quát",
      bio: "Chuyên sâu tầm soát bệnh mạn tính, nội tiết và chăm sóc sức khỏe gia đình.",
      avatarUrl: null,
      tone: "teal",
      profileHref: doctorsRoutePath
    },
    {
      id: "lead-3",
      name: "BS. CKII Phạm Thu Hà",
      role: "Trưởng khoa · Sản phụ khoa",
      bio: "Đồng hành hơn 5.000 thai kỳ an toàn và chăm sóc hậu sản toàn diện.",
      avatarUrl: null,
      tone: "violet",
      profileHref: doctorsRoutePath
    },
    {
      id: "lead-4",
      name: "ThS. BS. Lê Minh Châu",
      role: "Phụ trách · Dinh dưỡng",
      bio: "Xây dựng phác đồ dinh dưỡng cá thể hóa theo xét nghiệm chuyển hóa.",
      avatarUrl: null,
      tone: "emerald",
      profileHref: doctorsRoutePath
    }
  ];
});

const statsStrip = computed(() => [
  { value: "240K+", label: "Lượt khám an toàn" },
  { value: "12", label: "Chuyên khoa lâm sàng" },
  { value: `${Math.max(86, staffList.value.length * 10)}`, label: "Bác sĩ & điều dưỡng" },
  { value: "4.9/5", label: "Đánh giá hài lòng" }
]);

onMounted(async () => {
  try {
    const [snapshotRes, pageRes, staffRes] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.getWebsitePage("about"),
      publicWebsiteClient.listStaff()
    ]);
    settings.value = snapshotRes.data.settings;
    aboutPage.value = pageRes.data ?? snapshotRes.data.pages.find((p) => p.pageKey === "about") ?? null;
    staffList.value = staffRes.items;
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="v3-about-page">
    <PublicSiteHeader :brand-name="brand.brandName" :logo-url="brand.logoUrl" />

    <PublicPageBreadcrumb
      :back-to="homeRoutePath"
      back-label="Quay lại Trang chủ"
      :items="[
        { label: 'Trang chủ', to: homeRoutePath },
        { label: 'Giới thiệu phòng khám' }
      ]"
    />

    <!-- Hero 2 cột (1.1fr 0.9fr) -->
    <section class="about-hero">
      <div class="v3-container hero-grid">
        <div class="hero-copy">
          <span class="eyebrow">VỀ CHÚNG TÔI · {{ brand.brandName }}</span>
          <h1>{{ heroTitle }}</h1>
          <p>{{ heroSubtitle }}</p>
          <div class="hero-actions">
            <RouterLink :to="bookingRoutePath" class="btn-primary">
              <span>Đặt lịch khám ngay</span>
              <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
            <RouterLink :to="doctorsRoutePath" class="btn-secondary">Xem đội ngũ bác sĩ</RouterLink>
          </div>
        </div>

        <div class="hero-visual-card">
          <div class="hero-artwork-frame">
            <MedicalEditorialArtwork variant="clinic-ecosystem" />
          </div>

          <div class="hero-card-body">
            <div class="visual-badge">Tiêu chuẩn chăm sóc y khoa hiện đại</div>
            <h2>Hệ sinh thái y khoa lấy người bệnh làm trung tâm</h2>
            <div class="clinic-location-meta">
              <p class="meta-line">
                <MapPin :size="15" :stroke-width="2" aria-hidden="true" />
                <span>{{ isLoading ? "Đang đồng bộ hồ sơ phòng khám..." : brand.address }}</span>
              </p>
              <a :href="`tel:${brand.phone}`" class="meta-line phone-line">
                <Phone :size="15" :stroke-width="2" aria-hidden="true" />
                <span>Hotline {{ brand.phone }}</span>
              </a>
            </div>

            <div class="mini-kpis">
              <div class="mini-kpi-item">
                <strong class="num-value">&lt; 10 phút</strong>
                <span>Thời gian chờ trung bình</span>
              </div>
              <div class="mini-kpi-item">
                <strong class="num-value">100%</strong>
                <span>Hồ sơ Sổ khám bệnh điện tử</span>
              </div>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 3 Pillars -->
    <section class="v3-section">
      <div class="v3-container">
        <div class="pillars-grid">
          <article v-for="pillar in pillars" :key="pillar.title" class="pillar-card">
            <span class="pillar-icon" aria-hidden="true">
              <component :is="pillar.icon" :size="24" :stroke-width="1.9" />
            </span>
            <h3>{{ pillar.title }}</h3>
            <p>{{ pillar.detail }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Sứ mệnh & 5 Giá trị cốt lõi -->
    <section class="mission-dark-section">
      <div class="v3-container">
        <div class="mission-header">
          <span class="eyebrow-mint">SỨ MỆNH & GIÁ TRỊ CỐT LÕI</span>
          <h2>{{ missionCopy }}</h2>
        </div>

        <div class="values-grid">
          <article v-for="val in defaultAboutValues" :key="val.code" class="value-card">
            <span class="value-code num-value">{{ val.code }}</span>
            <h3>{{ val.title }}</h3>
            <p>{{ val.detail }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Hành trình 11 năm (Timeline có chấm tròn Medical Teal + đường nối mảnh) -->
    <section class="v3-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">HÀNH TRÌNH PHÁT TRIỂN</span>
          <h2>11 năm kiến tạo chuẩn mực chăm sóc sức khỏe</h2>
        </div>

        <div class="timeline-grid">
          <article v-for="milestone in defaultAboutMilestones" :key="milestone.year" class="timeline-card">
            <div class="timeline-node-row" aria-hidden="true">
              <span class="timeline-dot" />
              <span class="timeline-connector" />
            </div>
            <span class="timeline-year num-value">{{ milestone.year }}</span>
            <h3>{{ milestone.title }}</h3>
            <p>{{ milestone.description }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Chứng nhận chuyên môn & Đối tác -->
    <section class="accreditation-strip">
      <div class="v3-container">
        <p class="strip-label">Chứng nhận chuyên môn & Đối tác bảo lãnh viện phí</p>
        <div class="chip-row">
          <span v-for="chip in accreditations" :key="chip.label" class="accred-chip">
            <component :is="chip.icon" :size="16" :stroke-width="2" class="accred-icon" aria-hidden="true" />
            <span>{{ chip.label }}</span>
          </span>
        </div>
      </div>
    </section>

    <!-- Ban Chuyên môn (4 bác sĩ với DoctorAvatarPortrait) -->
    <section class="v3-section">
      <div class="v3-container">
        <div class="section-heading row-between">
          <div>
            <span class="eyebrow">BAN CHUYÊN MÔN</span>
            <h2>Đội ngũ lãnh đạo & Bác sĩ nòng cốt</h2>
          </div>
          <RouterLink :to="doctorsRoutePath" class="link-arrow">
            <span>Xem tất cả bác sĩ</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </div>

        <div class="team-grid">
          <article v-for="leader in leadershipTeam" :key="leader.id" class="team-card">
            <div class="team-top">
              <DoctorAvatarPortrait
                :name="leader.name"
                :avatar-url="leader.avatarUrl"
                :tone="leader.tone"
                size="md"
                verified
              />
            </div>
            <div class="team-info">
              <h3>{{ leader.name }}</h3>
              <span class="team-role">{{ leader.role }}</span>
              <p>{{ leader.bio }}</p>
            </div>
            <RouterLink :to="leader.profileHref" class="team-profile-link">
              <span>Xem hồ sơ bác sĩ</span>
              <ArrowRight :size="15" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </article>
        </div>
      </div>
    </section>

    <!-- Dark Stats Strip -->
    <section class="stats-dark-strip">
      <div class="v3-container stats-grid">
        <article v-for="stat in statsStrip" :key="stat.label" class="stat-item">
          <strong class="num-value">{{ stat.value }}</strong>
          <span>{{ stat.label }}</span>
        </article>
      </div>
    </section>

    <!-- CTA -->
    <section class="v3-section cta-band">
      <div class="v3-container cta-box">
        <div>
          <h2>Sẵn sàng trải nghiệm dịch vụ khám chữa bệnh chuẩn mực?</h2>
          <p>Đặt lịch hẹn trực tuyến chỉ trong 60 giây không cần đăng nhập hoặc liên hệ bộ phận chăm sóc khách hàng.</p>
        </div>
        <div class="hero-actions">
          <RouterLink :to="bookingRoutePath" class="btn-primary">
            <span>Đặt lịch ngay</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
          <RouterLink :to="contactRoutePath" class="btn-secondary">Liên hệ tư vấn</RouterLink>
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
.v3-about-page {
  min-height: 100vh;
  background: #F8FAFC;
  color: #0F172A;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.v3-container {
  width: min(1200px, calc(100% - 32px));
  margin: 0 auto;
}

.v3-section {
  padding: 64px 0;
}

.num-value {
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.about-hero {
  padding: 56px 0 52px;
  background: linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-grid {
  display: grid;
  grid-template-columns: 1.1fr 0.9fr;
  gap: 36px;
  align-items: center;
}

.eyebrow {
  display: inline-block;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 12px;
}

.eyebrow-mint {
  display: inline-block;
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 12px;
}

.hero-copy h1,
.section-heading h2,
.mission-header h2,
.cta-box h2 {
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  margin: 0 0 16px;
}

.hero-copy h1 {
  font-size: clamp(30px, 4vw, 44px);
  line-height: 1.2;
  font-weight: 800;
  letter-spacing: -0.02em;
}

.hero-copy p {
  margin: 0 0 28px;
  color: #475569;
  font-size: 16.5px;
  line-height: 1.65;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
}

.btn-primary,
.btn-secondary {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font-weight: 700;
  font-size: 14.5px;
  text-decoration: none;
  transition: transform 160ms ease, box-shadow 160ms ease, background-color 160ms ease, border-color 160ms ease;
}

.btn-primary {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 6px 18px rgba(13, 148, 136, 0.24);
}

.btn-primary:hover {
  transform: translateY(-1px);
  box-shadow: 0 10px 24px rgba(15, 118, 110, 0.3);
}

.btn-secondary {
  background: #FFFFFF;
  color: #0F172A;
  border: 1px solid #CBD5E1;
}

.btn-secondary:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
}

.hero-visual-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  overflow: hidden;
  box-shadow: 0 16px 36px rgba(15, 23, 42, 0.07);
  display: grid;
}

.hero-artwork-frame {
  height: 210px;
  width: 100%;
  border-bottom: 1px solid #E2E8F0;
}

.hero-card-body {
  padding: 24px 26px 26px;
  display: grid;
  gap: 14px;
}

.visual-badge {
  width: fit-content;
  padding: 5px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.hero-visual-card h2 {
  margin: 0;
  font-size: 20px;
  line-height: 1.35;
  font-weight: 700;
}

.clinic-location-meta {
  display: grid;
  gap: 6px;
}

.meta-line {
  margin: 0;
  display: flex;
  align-items: flex-start;
  gap: 8px;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.5;
  text-decoration: none;
}

.meta-line svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.phone-line {
  color: #0F766E;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.mini-kpis {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
  padding-top: 14px;
  border-top: 1px solid #E2E8F0;
}

.mini-kpi-item {
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  border-radius: 12px;
  padding: 12px 14px;
}

.mini-kpi-item strong {
  display: block;
  color: #0F766E;
  font-size: 22px;
  font-weight: 800;
  line-height: 1.25;
}

.mini-kpi-item span {
  display: block;
  margin-top: 2px;
  font-size: 12.5px;
  color: #475569;
  line-height: 1.4;
}

.pillars-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.pillar-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 26px;
  display: grid;
  align-content: start;
  gap: 12px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
  transition: transform 180ms ease, border-color 180ms ease, box-shadow 180ms ease;
}

.pillar-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 28px rgba(13, 148, 136, 0.08);
}

.pillar-icon {
  width: 48px;
  height: 48px;
  border-radius: 14px;
  background: #CCFBF1;
  color: #0F766E;
  display: grid;
  place-items: center;
}

.pillar-card h3 {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
}

.pillar-card p {
  margin: 0;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.6;
}

.mission-dark-section {
  background: #0F172A;
  color: #FFFFFF;
  padding: 72px 0;
}

.mission-header {
  max-width: 780px;
  margin-bottom: 36px;
}

.mission-header h2 {
  font-size: clamp(24px, 3vw, 34px);
  line-height: 1.35;
  color: #FFFFFF;
  font-weight: 700;
}

.values-grid {
  display: grid;
  grid-template-columns: repeat(5, minmax(0, 1fr));
  gap: 16px;
}

.value-card {
  background: #1E293B;
  border: 1px solid #334155;
  border-radius: 16px;
  padding: 22px;
  display: grid;
  align-content: start;
  gap: 10px;
  transition: border-color 180ms ease, transform 180ms ease;
}

.value-card:hover {
  border-color: #14B8A6;
  transform: translateY(-2px);
}

.value-code {
  color: #14B8A6;
  font-family: "JetBrains Mono", monospace;
  font-size: 13px;
  font-weight: 700;
}

.value-card h3 {
  margin: 0;
  font-size: 16px;
  color: #FFFFFF;
  font-weight: 700;
}

.value-card p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #CBD5E1;
}

.section-heading {
  margin-bottom: 32px;
}

.section-heading h2 {
  font-size: clamp(24px, 3vw, 32px);
  font-weight: 700;
  line-height: 1.3;
}

.row-between {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
}

.link-arrow {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  color: #0F766E;
  font-weight: 700;
  font-size: 14.5px;
  text-decoration: none;
}

.link-arrow:hover {
  color: #0D9488;
}

.timeline-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.timeline-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 22px 24px 24px;
  display: grid;
  align-content: start;
  gap: 10px;
  box-shadow: 0 4px 14px rgba(15, 23, 42, 0.03);
  transition: border-color 180ms ease, box-shadow 180ms ease;
}

.timeline-card:hover {
  border-color: #99F6E4;
  box-shadow: 0 10px 24px rgba(13, 148, 136, 0.08);
}

.timeline-node-row {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 2px;
}

.timeline-dot {
  width: 12px;
  height: 12px;
  border-radius: 999px;
  background: #0D9488;
  box-shadow: 0 0 0 4px #CCFBF1;
  flex-shrink: 0;
}

.timeline-connector {
  height: 2px;
  flex: 1;
  background: linear-gradient(90deg, #99F6E4 0%, #E2E8F0 100%);
  border-radius: 999px;
}

.timeline-year {
  width: fit-content;
  padding: 4px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-weight: 800;
  font-size: 13px;
}

.timeline-card h3 {
  margin: 2px 0 0;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.4;
}

.timeline-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 1.55;
}

.accreditation-strip {
  background: #FFFFFF;
  border-top: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
  padding: 30px 0;
}

.strip-label {
  margin: 0 0 14px;
  font-size: 12.5px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.06em;
}

.chip-row {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.accred-chip {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 9px 15px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #F8FAFC;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 600;
}

.accred-icon {
  color: #0D9488;
  flex-shrink: 0;
}

.team-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 20px;
}

.team-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 22px;
  display: grid;
  grid-template-rows: auto 1fr auto;
  gap: 14px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.03);
  transition: transform 180ms ease, border-color 180ms ease, box-shadow 180ms ease;
}

.team-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 14px 28px rgba(13, 148, 136, 0.08);
}

.team-info {
  display: grid;
  align-content: start;
  gap: 6px;
}

.team-card h3 {
  margin: 0;
  font-size: 16.5px;
  font-weight: 700;
  line-height: 1.35;
}

.team-role {
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
}

.team-card p {
  margin: 4px 0 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 1.55;
}

.team-profile-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
  color: #0F766E;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
}

.team-profile-link:hover {
  color: #0D9488;
}

.stats-dark-strip {
  background: #0F172A;
  color: #FFFFFF;
  padding: 48px 0;
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 20px;
  text-align: center;
}

.stat-item strong {
  display: block;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
  font-size: clamp(28px, 3.4vw, 40px);
  color: #14B8A6;
  font-weight: 800;
  line-height: 1.2;
}

.stat-item span {
  display: block;
  margin-top: 6px;
  font-size: 14px;
  color: #CBD5E1;
}

.cta-box {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 36px;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  box-shadow: 0 8px 24px rgba(15, 23, 42, 0.04);
}

.cta-box p {
  margin: 0;
  color: #475569;
  font-size: 15px;
  line-height: 1.6;
}

@media (max-width: 1024px) {
  .values-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .team-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 820px) {
  .v3-section {
    padding: 44px 0;
  }

  .about-hero {
    padding: 36px 0 40px;
  }

  .hero-grid,
  .pillars-grid,
  .timeline-grid,
  .values-grid,
  .team-grid {
    grid-template-columns: 1fr;
  }

  .stats-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .cta-box {
    padding: 24px;
  }

  .btn-primary,
  .btn-secondary {
    min-height: 46px;
  }
}
</style>
