<script setup lang="ts">
import { ArrowRight, ShieldCheck, Stethoscope, Zap } from "lucide-vue-next";
import { computed, onMounted, ref } from "vue";
import { RouterLink } from "vue-router";
import type { StaffMember, WebsitePage, WebsiteSettings } from "@clinic-saas/shared-types";
import PublicPageBreadcrumb from "../components/PublicPageBreadcrumb.vue";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  defaultAboutMilestones,
  defaultAboutValues,
  getCmsSectionText,
  resolveClinicBrandInfo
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
  "Bộ Y Tế cấp phép",
  "ISO 9001:2015",
  "Bảo hiểm Y tế (BHYT)",
  "Bảo Việt & PVI Care",
  "Manulife & Prudential",
  "Chứng nhận Lab chuẩn quốc tế"
];

const leadershipTeam = computed(() => {
  const activeDoctors = staffList.value.filter((s) => s.status === "active");
  if (activeDoctors.length > 0) {
    return activeDoctors.slice(0, 4).map((member) => ({
      id: member.id,
      name: member.fullName,
      role: member.specialization || "Bác sĩ chuyên khoa",
      initials: member.fullName.split(/\s+/).slice(-2).map((p) => p[0] ?? "").join("").toUpperCase() || "BS",
      bio: `Phụ trách chuyên môn ${member.specialization || "khám tổng quát"} với lịch tiếp nhận linh hoạt.`
    }));
  }

  return [
    {
      id: "lead-1",
      name: "BS. CKII Trần Quốc Huy",
      role: "Giám đốc Chuyên môn · Tim mạch",
      initials: "QH",
      bio: "16 năm kinh nghiệm điều trị tim mạch can thiệp và tầm soát chuyển hóa."
    },
    {
      id: "lead-2",
      name: "BS. CKI Nguyễn Thanh Lan",
      role: "Trưởng khoa Nội tổng quát",
      initials: "TL",
      bio: "Chuyên sâu tầm soát bệnh mạn tính, nội tiết và chăm sóc sức khỏe gia đình."
    },
    {
      id: "lead-3",
      name: "BS. CKII Phạm Thu Hà",
      role: "Trưởng khoa Sản & Mẹ Bé",
      initials: "TH",
      bio: "Đồng hành hơn 5.000 thai kỳ an toàn và chăm sóc hậu sản toàn diện."
    },
    {
      id: "lead-4",
      name: "ThS. BS. Lê Minh Châu",
      role: "Phụ trách Dinh dưỡng lâm sàng",
      initials: "MC",
      bio: "Xây dựng phác đồ dinh dưỡng cá thể hóa theo xét nghiệm chuyển hóa."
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

    <!-- Hero 2-col -->
    <section class="about-hero">
      <div class="v3-container hero-grid">
        <div class="hero-copy">
          <span class="eyebrow">VỀ CHÚNG TÔI · {{ brand.brandName }}</span>
          <h1>{{ heroTitle }}</h1>
          <p>{{ heroSubtitle }}</p>
          <div class="hero-actions">
            <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch khám ngay</RouterLink>
            <RouterLink :to="doctorsRoutePath" class="btn-secondary">Xem đội ngũ bác sĩ</RouterLink>
          </div>
        </div>

        <div class="hero-visual-card">
          <div class="visual-badge">Tiêu chuẩn chăm sóc y khoa hiện đại</div>
          <h2>Hệ sinh thái y khoa lấy người bệnh làm trung tâm</h2>
          <p>
            {{ isLoading ? "Đang đồng bộ hồ sơ phòng khám..." : `Hoạt động tại ${brand.address} · Hotline ${brand.phone}` }}
          </p>
          <div class="mini-kpis">
            <div>
              <strong>&lt; 10 phút</strong>
              <span>Thời gian chờ trung bình</span>
            </div>
            <div>
              <strong>100%</strong>
              <span>Hồ sơ bệnh án số hóa APSO</span>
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
              <component :is="pillar.icon" :size="24" :stroke-width="2" />
            </span>
            <h3>{{ pillar.title }}</h3>
            <p>{{ pillar.detail }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Dark Mission & 5 Core Values -->
    <section class="mission-dark-section">
      <div class="v3-container">
        <div class="mission-header">
          <span class="eyebrow-mint">SỨ MỆNH & GIÁ TRỊ CỐT LÕI</span>
          <h2>{{ missionCopy }}</h2>
        </div>

        <div class="values-grid">
          <article v-for="val in defaultAboutValues" :key="val.code" class="value-card">
            <span class="value-code">{{ val.code }}</span>
            <h3>{{ val.title }}</h3>
            <p>{{ val.detail }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- 6-Milestone History Timeline (2014..2025) -->
    <section class="v3-section">
      <div class="v3-container">
        <div class="section-heading">
          <span class="eyebrow">HÀNH TRÌNH PHÁT TRIỂN</span>
          <h2>11 năm kiến tạo chuẩn mực chăm sóc sức khỏe</h2>
        </div>

        <div class="timeline-grid">
          <article v-for="milestone in defaultAboutMilestones" :key="milestone.year" class="timeline-card">
            <span class="timeline-year">{{ milestone.year }}</span>
            <h3>{{ milestone.title }}</h3>
            <p>{{ milestone.description }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Accreditation / Partner chips -->
    <section class="accreditation-strip">
      <div class="v3-container">
        <p class="strip-label">Chứng nhận chuyên môn & Đối tác bảo lãnh viện phí</p>
        <div class="chip-row">
          <span v-for="chip in accreditations" :key="chip" class="accred-chip">{{ chip }}</span>
        </div>
      </div>
    </section>

    <!-- Leadership Team Grid -->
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
            <div class="team-avatar" aria-hidden="true">{{ leader.initials }}</div>
            <h3>{{ leader.name }}</h3>
            <span class="team-role">{{ leader.role }}</span>
            <p>{{ leader.bio }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Dark Stats Strip -->
    <section class="stats-dark-strip">
      <div class="v3-container stats-grid">
        <article v-for="stat in statsStrip" :key="stat.label" class="stat-item">
          <strong>{{ stat.value }}</strong>
          <span>{{ stat.label }}</span>
        </article>
      </div>
    </section>

    <!-- CTA -->
    <section class="v3-section cta-band">
      <div class="v3-container cta-box">
        <div>
          <h2>Sẵn sàng trải nghiệm dịch vụ khám chữa bệnh chuẩn mực?</h2>
          <p>Đặt lịch hẹn trực tuyến chỉ trong 60 giây hoặc liên hệ bộ phận chăm sóc khách hàng.</p>
        </div>
        <div class="hero-actions">
          <RouterLink :to="bookingRoutePath" class="btn-primary">Đặt lịch ngay</RouterLink>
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

.about-hero {
  padding: 64px 0 48px;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  border-bottom: 1px solid #E2E8F0;
}

.hero-grid {
  display: grid;
  grid-template-columns: 1.15fr 0.85fr;
  gap: 36px;
  align-items: center;
}

.eyebrow {
  display: inline-block;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 800;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 12px;
}

.eyebrow-mint {
  display: inline-block;
  color: #5EEAD4;
  font-size: 12px;
  font-weight: 800;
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
  font-size: clamp(32px, 4.2vw, 46px);
  line-height: 1.15;
  font-weight: 800;
}

.hero-copy p {
  margin: 0 0 28px;
  color: #475569;
  font-size: 17px;
  line-height: 27px;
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
  min-height: 46px;
  padding: 0 22px;
  border-radius: 12px;
  font-weight: 700;
  font-size: 15px;
  text-decoration: none;
}

.btn-primary {
  background: #0D7A72;
  color: #FFFFFF;
}

.btn-secondary {
  background: #FFFFFF;
  color: #0F172A;
  border: 1px solid #E2E8F0;
}

.hero-visual-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 32px;
  box-shadow: 0 12px 32px rgba(15, 23, 42, 0.06);
  display: grid;
  gap: 16px;
}

.visual-badge {
  width: fit-content;
  padding: 6px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D7A72;
  font-size: 12px;
  font-weight: 700;
}

.hero-visual-card h2 {
  margin: 0;
  font-size: 22px;
  line-height: 30px;
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.hero-visual-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 22px;
}

.mini-kpis {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 12px;
  padding-top: 12px;
  border-top: 1px solid #E2E8F0;
}

.mini-kpis strong {
  display: block;
  color: #0D7A72;
  font-size: 22px;
  font-weight: 800;
}

.mini-kpis span {
  font-size: 12.5px;
  color: #64748B;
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
  padding: 28px;
  display: grid;
  gap: 10px;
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
  line-height: 22px;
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
  font-size: clamp(26px, 3vw, 34px);
  line-height: 1.3;
  color: #FFFFFF;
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
}

.value-code {
  color: #5EEAD4;
  font-family: "JetBrains Mono", monospace;
  font-size: 13px;
  font-weight: 700;
}

.value-card h3 {
  margin: 0;
  font-size: 16px;
  color: #FFFFFF;
}

.value-card p {
  margin: 0;
  font-size: 13.5px;
  line-height: 20px;
  color: #CBD5E1;
}

.section-heading {
  margin-bottom: 32px;
}

.section-heading h2 {
  font-size: clamp(24px, 3vw, 32px);
}

.row-between {
  display: flex;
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
  text-decoration: none;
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
  padding: 24px;
  display: grid;
  gap: 8px;
}

.timeline-year {
  width: fit-content;
  padding: 4px 12px;
  border-radius: 999px;
  background: #F0FDFA;
  color: #0D7A72;
  font-weight: 800;
  font-size: 13px;
}

.timeline-card h3 {
  margin: 4px 0 0;
  font-size: 16px;
}

.timeline-card p {
  margin: 0;
  color: #475569;
  font-size: 14px;
  line-height: 21px;
}

.accreditation-strip {
  background: #FFFFFF;
  border-top: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
  padding: 28px 0;
}

.strip-label {
  margin: 0 0 14px;
  font-size: 13px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.05em;
}

.chip-row {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
}

.accred-chip {
  padding: 8px 14px;
  border: 1px solid #E2E8F0;
  border-radius: 999px;
  background: #F8FAFC;
  color: #0F172A;
  font-size: 13.5px;
  font-weight: 600;
}

.team-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 20px;
}

.team-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  padding: 24px;
  display: grid;
  gap: 8px;
}

.team-avatar {
  width: 52px;
  height: 52px;
  border-radius: 14px;
  background: #0D7A72;
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-weight: 800;
  font-size: 17px;
  margin-bottom: 4px;
}

.team-card h3 {
  margin: 0;
  font-size: 16px;
}

.team-role {
  color: #0D7A72;
  font-size: 13px;
  font-weight: 700;
}

.team-card p {
  margin: 0;
  color: #475569;
  font-size: 13.5px;
  line-height: 20px;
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
  font-size: clamp(28px, 3.6vw, 40px);
  color: #5EEAD4;
  font-weight: 800;
}

.stat-item span {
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
}

.cta-box p {
  margin: 0;
  color: #475569;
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
  .hero-grid,
  .pillars-grid,
  .timeline-grid,
  .stats-grid {
    grid-template-columns: 1fr;
  }

  .values-grid,
  .team-grid {
    grid-template-columns: 1fr;
  }
}
</style>
