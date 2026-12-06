<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService, StaffMember, WebsiteHomepageModule, WebsitePage, WebsitePageSection } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";
import {
  buildHomepageDoctorCards,
  buildHomepageSpecialtyCards,
  homepageBookingSteps,
  homepageFaqItems,
  homepagePaymentPartners,
  homepageTestimonials,
  homepageTrustPartners
} from "../components/publicHomepageV3Model";
import {
  publicWebsiteClient,
  selectPublicHomePageSection,
  type PublicWebsiteSource
} from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

type HomepageDoctorCard = ReturnType<typeof buildHomepageDoctorCards>[number];

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const websiteSource = ref<PublicWebsiteSource>("mock");
const servicesSource = ref<PublicWebsiteSource>("mock");
const staffSource = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");
const expandedFaq = ref(homepageFaqItems[0]?.question ?? "");
const faqActionDraft = ref<{
  title: string;
  detail: string;
  backendScope: string;
} | null>(null);
const homeBookingActionDraft = ref<{
  label: string;
  title: string;
  detail: string;
  backendScope: string;
} | null>(null);

const heroSlide = computed(() => snapshot.value?.sliders.find((slider) => slider.isEnabled) ?? snapshot.value?.sliders[0]);
const settings = computed(() => snapshot.value?.settings);
const homePage = computed<WebsitePage | undefined>(() =>
  snapshot.value?.pages.find((page) => page.pageKey === "home" && page.publishStatus === "published")
  ?? snapshot.value?.pages.find((page) => page.pageKey === "home")
);
const homeSectionMap = computed(() => {
  const map = new Map<string, WebsitePageSection>();
  for (const sec of homePage.value?.sections ?? []) {
    map.set(sec.sectionKey, sec);
  }
  return map;
});
const homeHeroSection = computed(
  () =>
    homeSectionMap.value.get("hero")
    ?? homeSectionMap.value.get("intro")
    ?? selectPublicHomePageSection(snapshot.value?.pages ?? [])
);
const brandThemeStyle = computed(() => {
  const primary = settings.value?.brandColors.primary;
  const accent = settings.value?.brandColors.secondary ?? settings.value?.brandColors.accent;
  const styles: Record<string, string> = {};
  if (primary && !primary.startsWith("var(")) {
    styles["--color-brand-primary"] = primary;
  }
  if (accent && !accent.startsWith("var(")) {
    styles["--color-brand-accent"] = accent;
  }
  return styles;
});
const configuredModules = computed<WebsiteHomepageModule[]>(() => {
  const raw = settings.value?.homepageModules ?? [];
  if (raw.length === 0) {
    return [
      { moduleKey: "intro", label: "Giới thiệu phòng khám", order: 1, isEnabled: true },
      { moduleKey: "services", label: "Dịch vụ nổi bật", order: 2, isEnabled: true },
      { moduleKey: "doctors", label: "Bác sĩ phụ trách", order: 3, isEnabled: true }
    ];
  }
  return [...raw].sort((left, right) => left.order - right.order);
});
const configuredModuleKeySet = computed(() => new Set(configuredModules.value.map((mod) => mod.moduleKey)));
const enabledModules = computed(() => configuredModules.value.filter((mod) => mod.isEnabled));
const showFooterModule = computed(() => {
  const footerMod = configuredModules.value.find((mod) => mod.moduleKey === "footer");
  return footerMod ? footerMod.isEnabled : true;
});
const showStandaloneTestimonials = computed(() => !configuredModuleKeySet.value.has("testimonials"));
const showStandaloneFaq = computed(() => !configuredModuleKeySet.value.has("faq"));
const brandName = computed(() => settings.value?.seoMeta.title || mockTenant.clinicName);
const heroTitle = computed(
  () => homeHeroSection.value?.content.title
    || heroSlide.value?.title
    || `Cham soc suc khoe phong kham cua ban, chuyen nghiep & hien dai`
);
const heroDescription = computed(
  () => homeHeroSection.value?.content.subtitle
    || heroSlide.value?.subtitle
    || settings.value?.seoMeta.description
    || "Dat lich online, chon bac si va nhan xac nhan ro rang cho tung lan kham."
);
const heroCtaLabel = computed(() => homeHeroSection.value?.content.ctaLabel || "Dat lich ngay");
const heroCtaUrl = computed(() => homeHeroSection.value?.content.ctaUrl || "/booking");
const heroBadgeText = computed(() => homeHeroSection.value?.content.badgeText || "Som nhat hom nay 14:30");
const heroImageAlt = computed(
  () => homeHeroSection.value?.content.imageAlt || "Bac si tu van cho benh nhan tai phong kham"
);
const heroImageUrl = computed(
  () => heroSlide.value?.imageUrl || "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80"
);
const contactPhone = computed(() => settings.value?.contactInfo.phone || "1900 6688");
const contactEmail = computed(() => settings.value?.contactInfo.email || mockTenant.contactEmail);
const contactAddress = computed(() => settings.value?.contactInfo.address || "123 Le Loi, Q1, TP.HCM");
const sourceLabel = computed(() =>
  websiteSource.value === "api" && servicesSource.value === "api" && staffSource.value === "api"
    ? "API-backed"
    : "Mock fallback"
);
const sourceTone = computed(() => (sourceLabel.value === "API-backed" ? "success" : "info"));
const specialtyCards = computed(() => buildHomepageSpecialtyCards(services.value));
const doctorCards = computed(() => buildHomepageDoctorCards(staff.value, settings.value));
const activeDoctorCount = computed(() => staff.value.filter((member) => member.status === "active" && member.role === "doctor").length || 4);
const activeServiceCount = computed(() => services.value.filter((service) => service.status === "active").length || 6);
const heroStats = computed(() => [
  { value: "1.200+", label: "benh nhan moi thang" },
  { value: `${activeServiceCount.value}`, label: "chuyen khoa phuc vu" },
  { value: `${activeDoctorCount.value}`, label: "bac si tiep nhan" }
]);

onMounted(async () => {
  try {
    const [websiteResult, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);

    snapshot.value = websiteResult.data;
    services.value = serviceResult.items;
    staff.value = staffResult.items;
    websiteSource.value = websiteResult.source;
    servicesSource.value = serviceResult.source;
    staffSource.value = staffResult.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc du lieu website.";
  } finally {
    isLoading.value = false;
  }
});

function sectionContent(moduleKey: string) {
  return homeSectionMap.value.get(moduleKey)?.content ?? {};
}

function isHeroModule(moduleKey: string): boolean {
  if (moduleKey === "hero") {
    return true;
  }
  return moduleKey === "intro" && !configuredModuleKeySet.value.has("hero");
}

function isServicesModule(moduleKey: string): boolean {
  if (moduleKey === "services") {
    return !configuredModuleKeySet.value.has("specialties");
  }
  return moduleKey === "specialties";
}

function toggleFaq(question: string) {
  const willCollapse = expandedFaq.value === question;
  expandedFaq.value = willCollapse ? "" : question;
  faqActionDraft.value = {
    title: willCollapse ? "FAQ collapsed" : "FAQ expanded",
    detail: `${question}: da ${willCollapse ? "dong" : "mo"} trong UI local cua public website.`,
    backendScope:
      "Website CMS FAQ block persistence, public FAQ analytics va search-index feedback van la backend/CMS slice sau."
  };
}

function recordHomeBookingIntent(surface: "topbar" | "hero" | "footer" | "fab") {
  homeBookingActionDraft.value = {
    label: "Local home booking intent",
    title: `${surface} booking CTA`,
    detail: `${brandName.value}: ${activeServiceCount.value} dich vu, ${activeDoctorCount.value} bac si public dang hien thi.`,
    backendScope:
      "Booking intent analytics, landing-page attribution, availability precheck va conversion audit van la Booking/Website CMS backend slice sau."
  };
}

function recordHomeDoctorBookingIntent(doctor: HomepageDoctorCard) {
  homeBookingActionDraft.value = {
    label: "Local home doctor booking intent",
    title: doctor.name,
    detail: `${doctor.specialty}, availability ${doctor.availability}; CTA dieu huong den Booking voi doctor context hien co.`,
    backendScope:
      "Doctor booking attribution, public-profile ranking feedback, availability precheck va conflict audit van la Booking/Catalog backend slice sau."
  };
}
</script>

<template>
  <main class="public-home" :style="brandThemeStyle">
    <nav class="topbar" aria-label="Website navigation">
      <RouterLink to="/" class="brand-mark" aria-label="Trang chu">
        <span aria-hidden="true">+</span>
        <strong>{{ brandName }}</strong>
      </RouterLink>
      <div class="nav-links">
        <RouterLink to="/">Trang chu</RouterLink>
        <RouterLink to="/search">Tim kiem</RouterLink>
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <a href="#clinic">Phong kham</a>
        <RouterLink to="/contact">Lien he</RouterLink>
      </div>
      <div class="topbar-actions">
        <span class="language-pill">VN · EN</span>
        <RouterLink to="/booking" class="button-link button-link-primary" @click="recordHomeBookingIntent('topbar')">Dat lich</RouterLink>
      </div>
    </nav>

    <template v-for="mod in enabledModules" :key="mod.moduleKey">
      <template v-if="isHeroModule(mod.moduleKey)">
        <section class="hero" aria-labelledby="public-home-title">
          <div class="hero-copy">
            <div class="status-row">
              <span class="slot-pill">{{ heroBadgeText }}</span>
              <StatusPill :label="sourceLabel" :tone="sourceTone" />
            </div>
            <p v-if="isLoading" class="load-state">Dang tai du lieu website...</p>
            <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
            <h1 id="public-home-title">{{ heroTitle }}</h1>
            <p>{{ heroDescription }}</p>
            <div class="hero-actions">
              <RouterLink :to="heroCtaUrl" class="button-link button-link-primary" @click="recordHomeBookingIntent('hero')">{{ heroCtaLabel }}</RouterLink>
              <RouterLink to="/search?tab=Bac%20si" class="button-link button-link-secondary">Tim bac si</RouterLink>
            </div>
            <span class="proof-line">Bac si chung chi Bo Y Te · ISO 9001 · BHYT supported</span>
          </div>

          <div class="hero-panel">
            <img :src="heroImageUrl" :alt="heroImageAlt" />
            <aside class="rating-card" aria-label="Danh gia phong kham">
              <strong>4.9</strong>
              <span>1.200+ danh gia tich cuc</span>
            </aside>
          </div>
        </section>

        <section v-if="homeBookingActionDraft" class="home-booking-action-draft-card" aria-labelledby="home-booking-action-draft-title">
          <p>{{ homeBookingActionDraft.label }}</p>
          <h2 id="home-booking-action-draft-title">{{ homeBookingActionDraft.title }}</h2>
          <span>{{ homeBookingActionDraft.detail }}</span>
          <small>{{ homeBookingActionDraft.backendScope }}</small>
        </section>

        <section class="trust-strip" aria-label="Doi tac va chung nhan">
          <p>Tin dung boi benh nhan va doi tac</p>
          <div>
            <span v-for="partner in homepageTrustPartners" :key="partner">{{ partner }}</span>
          </div>
        </section>

        <section class="stats-strip" aria-label="Chi so phong kham">
          <article v-for="item in heroStats" :key="item.label">
            <strong>{{ item.value }}</strong>
            <span>{{ item.label }}</span>
          </article>
        </section>
      </template>

      <section v-else-if="mod.moduleKey === 'intro'" class="trust-strip" aria-label="Gioi thieu phong kham">
        <p>{{ sectionContent('intro').title || mod.label }}</p>
        <div>
          <span v-for="partner in homepageTrustPartners" :key="partner">{{ partner }}</span>
        </div>
      </section>

      <section v-else-if="isServicesModule(mod.moduleKey)" id="clinic" class="content-section" aria-labelledby="specialty-title">
        <div class="section-heading">
          <h2 id="specialty-title">{{ sectionContent(mod.moduleKey).title || "Chuyen khoa phuc vu" }}</h2>
          <p>{{ sectionContent(mod.moduleKey).subtitle || `${activeServiceCount} chuyen khoa voi ${activeDoctorCount}+ bac si chung chi Bo Y Te.` }}</p>
        </div>
        <div class="specialty-grid">
          <RouterLink
            v-for="card in specialtyCards"
            :key="card.id"
            :to="card.href"
            class="specialty-card"
            :class="card.tone"
          >
            <span aria-hidden="true">{{ card.icon }}</span>
            <strong>{{ card.title }}</strong>
            <p>{{ card.description }}</p>
            <small>Xem chuyen khoa</small>
          </RouterLink>
        </div>
      </section>

      <template v-else-if="mod.moduleKey === 'doctors'">
        <section class="content-section doctors-section" aria-labelledby="featured-doctors-title">
          <div class="section-heading row-heading">
            <div>
              <h2 id="featured-doctors-title">{{ sectionContent('doctors').title || "Bac si tieu bieu" }}</h2>
              <p>{{ sectionContent('doctors').subtitle || "Doi ngu dang tiep nhan lich tu he thong public." }}</p>
            </div>
            <RouterLink :to="sectionContent('doctors').ctaUrl || '/doctors'">
              {{ sectionContent('doctors').ctaLabel || "Xem tat ca bac si" }}
            </RouterLink>
          </div>
          <div class="doctor-grid">
            <article v-for="doctor in doctorCards" :key="doctor.id" class="doctor-card">
              <div class="doctor-avatar" aria-hidden="true">{{ doctor.name.slice(0, 2).toUpperCase() }}</div>
              <h3>{{ doctor.name }}</h3>
              <p>{{ doctor.specialty }}</p>
              <span>{{ doctor.availability }}</span>
              <RouterLink :to="doctor.bookingHref" @click="recordHomeDoctorBookingIntent(doctor)">Dat voi bac si nay</RouterLink>
            </article>
            <p v-if="!isLoading && doctorCards.length === 0" class="empty-state">
              Chua co bac si cong khai cho tenant nay.
            </p>
          </div>
        </section>

        <section class="booking-steps" aria-labelledby="booking-steps-title">
          <div class="section-heading centered-heading">
            <h2 id="booking-steps-title">Dat lich trong 3 buoc</h2>
          </div>
          <div class="steps-grid">
            <article v-for="step in homepageBookingSteps" :key="step.number" class="step-card">
              <div>
                <strong>{{ step.number }}</strong>
                <span aria-hidden="true">{{ step.icon }}</span>
              </div>
              <h3>{{ step.title }}</h3>
              <p>{{ step.description }}</p>
            </article>
          </div>
        </section>
      </template>

      <section v-else-if="mod.moduleKey === 'testimonials'" class="content-section" aria-labelledby="testimonials-title">
        <div class="section-heading">
          <h2 id="testimonials-title">{{ sectionContent('testimonials').title || "Benh nhan noi gi ve chung toi" }}</h2>
        </div>
        <div class="testimonial-grid">
          <article v-for="testimonial in homepageTestimonials" :key="testimonial.author" class="testimonial-card">
            <strong>5.0</strong>
            <p>"{{ testimonial.quote }}"</p>
            <span>{{ testimonial.author }} · {{ testimonial.context }}</span>
          </article>
        </div>
      </section>

      <section v-else-if="mod.moduleKey === 'faq'" class="content-section faq-section" aria-labelledby="faq-title">
        <div class="section-heading">
          <h2 id="faq-title">{{ sectionContent('faq').title || "Cau hoi thuong gap" }}</h2>
        </div>
        <div class="faq-list">
          <article v-for="item in homepageFaqItems" :key="item.question" class="faq-item">
            <button
              type="button"
              :aria-expanded="expandedFaq === item.question"
              @click="toggleFaq(item.question)"
            >
              <span>{{ item.question }}</span>
              <strong aria-hidden="true">{{ expandedFaq === item.question ? "-" : "+" }}</strong>
            </button>
            <p v-if="expandedFaq === item.question">{{ item.answer }}</p>
          </article>
        </div>
      </section>

      <section v-else-if="mod.moduleKey === 'articles'" class="content-section" aria-labelledby="articles-title">
        <div class="section-heading row-heading">
          <div>
            <h2 id="articles-title">{{ sectionContent('articles').title || "Bai viet suc khoe" }}</h2>
            <p>{{ sectionContent('articles').subtitle || "Kien thuc y khoa chinh thong tu doi ngu bac si phong kham." }}</p>
          </div>
          <RouterLink :to="sectionContent('articles').ctaUrl || '/blog'">
            {{ sectionContent('articles').ctaLabel || "Xem bai viet" }}
          </RouterLink>
        </div>
      </section>

      <section v-else-if="mod.moduleKey !== 'footer' && mod.moduleKey !== 'services' && mod.moduleKey !== 'slider'" class="content-section">
        <div class="section-heading row-heading">
          <div>
            <h2>{{ sectionContent(mod.moduleKey).title || mod.label }}</h2>
            <p>{{ sectionContent(mod.moduleKey).subtitle || "" }}</p>
          </div>
          <RouterLink v-if="sectionContent(mod.moduleKey).ctaLabel" :to="sectionContent(mod.moduleKey).ctaUrl || '/booking'">
            {{ sectionContent(mod.moduleKey).ctaLabel }}
          </RouterLink>
        </div>
      </section>
    </template>

    <section v-if="showStandaloneTestimonials" class="content-section" aria-labelledby="testimonials-title">
      <div class="section-heading">
        <h2 id="testimonials-title">Benh nhan noi gi ve chung toi</h2>
      </div>
      <div class="testimonial-grid">
        <article v-for="testimonial in homepageTestimonials" :key="testimonial.author" class="testimonial-card">
          <strong>5.0</strong>
          <p>"{{ testimonial.quote }}"</p>
          <span>{{ testimonial.author }} · {{ testimonial.context }}</span>
        </article>
      </div>
    </section>

    <section class="payment-strip" aria-labelledby="payment-title">
      <h2 id="payment-title">Ho tro thanh toan da kenh</h2>
      <div>
        <span v-for="partner in homepagePaymentPartners" :key="partner">{{ partner }}</span>
      </div>
    </section>

    <section v-if="showStandaloneFaq" class="content-section faq-section" aria-labelledby="faq-title">
      <div class="section-heading">
        <h2 id="faq-title">Cau hoi thuong gap</h2>
      </div>
      <div class="faq-list">
        <article v-for="item in homepageFaqItems" :key="item.question" class="faq-item">
          <button
            type="button"
            :aria-expanded="expandedFaq === item.question"
            @click="toggleFaq(item.question)"
          >
            <span>{{ item.question }}</span>
            <strong aria-hidden="true">{{ expandedFaq === item.question ? "-" : "+" }}</strong>
          </button>
          <p v-if="expandedFaq === item.question">{{ item.answer }}</p>
        </article>
      </div>
      <section v-if="faqActionDraft" class="faq-action-draft-card" aria-labelledby="faq-action-draft-title">
        <p>Local FAQ draft</p>
        <h3 id="faq-action-draft-title">{{ faqActionDraft.title }}</h3>
        <span>{{ faqActionDraft.detail }}</span>
        <small>{{ faqActionDraft.backendScope }}</small>
      </section>
    </section>

    <footer v-if="showFooterModule" id="contact" class="footer-main">
      <div>
        <strong>{{ brandName }}</strong>
        <p>He thong dat lich online cho phong kham hien dai.</p>
      </div>
      <div>
        <strong>Dich vu</strong>
        <RouterLink to="/services">Danh sach dich vu</RouterLink>
        <RouterLink to="/doctors">Bac si</RouterLink>
        <RouterLink to="/booking" @click="recordHomeBookingIntent('footer')">Dat lich</RouterLink>
      </div>
      <div>
        <strong>Lien he</strong>
        <a :href="`tel:${contactPhone}`">{{ contactPhone }}</a>
        <a :href="`mailto:${contactEmail}`">{{ contactEmail }}</a>
        <span>{{ contactAddress }}</span>
      </div>
      <p class="copyright">© 2026 ClinicOS · Multi-tenant Healthcare SaaS</p>
    </footer>

    <RouterLink to="/booking" class="booking-fab" aria-label="Dat lich nhanh" @click="recordHomeBookingIntent('fab')">DL</RouterLink>
  </main>
</template>

<style scoped>
.public-home {
  min-height: 100vh;
  background: var(--color-surface-page);
  color: var(--color-text-primary);
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.topbar,
.brand-mark,
.nav-links,
.topbar-actions,
.status-row,
.hero-actions,
.trust-strip div,
.stats-strip,
.row-heading,
.steps-grid .step-card div,
.payment-strip div {
  display: flex;
  align-items: center;
}

.topbar {
  min-height: 80px;
  justify-content: space-between;
  gap: 24px;
  border-bottom: 1px solid var(--color-border-subtle);
  padding: 0 clamp(16px, 5vw, 64px);
  background: var(--color-surface-elevated);
}

.brand-mark,
.nav-links a,
.button-link,
.specialty-card,
.doctor-card a,
.row-heading a,
.footer-main a,
.booking-fab {
  text-decoration: none;
}

.brand-mark {
  gap: 8px;
  color: var(--color-text-primary);
}

.brand-mark span {
  width: 32px;
  height: 32px;
  display: inline-grid;
  place-items: center;
  border-radius: 8px;
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  font-weight: 900;
}

.brand-mark strong {
  font-size: 22px;
  font-weight: 900;
}

.nav-links {
  gap: 32px;
}

.nav-links a {
  color: var(--color-text-secondary);
  font-size: 15px;
  font-weight: 700;
}

.nav-links a.router-link-active,
.nav-links a:hover {
  color: var(--color-text-primary);
}

.topbar-actions,
.status-row,
.hero-actions {
  gap: 12px;
}

.language-pill,
.slot-pill {
  border-radius: var(--radius-pill);
  background: var(--color-surface-muted);
  color: var(--color-text-primary);
  font-size: 12px;
  font-weight: 800;
}

.language-pill {
  padding: 7px 10px;
}

.slot-pill {
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-elevated));
  color: var(--color-brand-accent);
  padding: 6px 12px;
}

.button-link {
  min-height: 44px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 1px solid transparent;
  border-radius: var(--radius-button);
  padding: 0 22px;
  font-size: 14px;
  font-weight: 850;
}

.button-link-primary {
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-button);
}

.button-link-secondary {
  border-color: var(--color-border-subtle);
  background: var(--color-surface-elevated);
  color: var(--color-text-primary);
}

.hero {
  min-height: 720px;
  display: grid;
  grid-template-columns: minmax(0, 0.95fr) minmax(360px, 0.85fr);
  align-items: center;
  gap: clamp(28px, 6vw, 72px);
  padding: 64px clamp(16px, 5vw, 64px);
  background:
    radial-gradient(circle at 90% 5%, color-mix(in srgb, var(--color-brand-accent) 18%, transparent), transparent 34%),
    linear-gradient(90deg, var(--color-surface-muted), var(--color-surface-elevated));
}

.hero-copy {
  display: grid;
  justify-items: start;
  gap: 24px;
}

.hero-copy h1,
.hero-copy p,
.proof-line,
.section-heading h2,
.section-heading p,
.specialty-card p,
.specialty-card strong,
.doctor-card h3,
.doctor-card p,
.step-card h3,
.step-card p,
.testimonial-card p,
.payment-strip h2,
.faq-item p,
.footer-main p {
  margin: 0;
}

.hero-copy h1 {
  max-width: 760px;
  font-size: clamp(42px, 5.5vw, 64px);
  line-height: 1.08;
  letter-spacing: 0;
}

.hero-copy > p {
  max-width: 660px;
  color: var(--color-text-secondary);
  font-size: 18px;
  line-height: 28px;
}

.load-state,
.empty-state {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 800;
}

.error-state {
  color: var(--color-status-danger);
}

.proof-line {
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 750;
}

.hero-panel {
  position: relative;
  min-width: 0;
  border-radius: 24px;
}

.hero-panel img {
  width: 100%;
  aspect-ratio: 4 / 3;
  display: block;
  border-radius: 24px;
  object-fit: cover;
  box-shadow: var(--shadow-elevation-3);
}

.rating-card {
  position: absolute;
  left: -48px;
  bottom: 36px;
  width: 220px;
  display: grid;
  gap: 4px;
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  padding: 14px 16px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-3);
}

.rating-card strong {
  color: var(--color-status-warning);
  font-size: 26px;
}

.rating-card span {
  color: var(--color-text-secondary);
  font-size: 12px;
  font-weight: 750;
}

.trust-strip {
  display: grid;
  gap: 12px;
  padding: 22px clamp(16px, 5vw, 64px);
  background: var(--color-surface-muted);
}

.home-booking-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-brand-primary) 24%, var(--color-border-subtle));
  border-radius: 12px;
  margin: 0 clamp(16px, 5vw, 64px) 18px;
  padding: 14px 16px;
  background: color-mix(in srgb, var(--color-brand-primary) 8%, var(--color-surface-elevated));
}

.home-booking-action-draft-card p,
.home-booking-action-draft-card h2,
.home-booking-action-draft-card span,
.home-booking-action-draft-card small {
  margin: 0;
}

.home-booking-action-draft-card p {
  color: var(--color-brand-primary);
  font-size: 11px;
  font-weight: 900;
  text-transform: uppercase;
}

.home-booking-action-draft-card h2 {
  color: var(--color-text-primary);
  font-size: 17px;
  line-height: 24px;
}

.home-booking-action-draft-card span,
.home-booking-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.trust-strip p {
  margin: 0;
  color: var(--color-text-muted);
  font-size: 12px;
  font-weight: 800;
  text-align: center;
  text-transform: uppercase;
}

.trust-strip div,
.payment-strip div {
  justify-content: center;
  flex-wrap: wrap;
  gap: 28px;
}

.trust-strip span,
.payment-strip span {
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 900;
}

.stats-strip {
  justify-content: center;
  gap: 1px;
  background: var(--color-border-subtle);
}

.stats-strip article {
  min-height: 112px;
  min-width: min(33vw, 280px);
  display: grid;
  place-items: center;
  align-content: center;
  gap: 6px;
  background: var(--color-surface-elevated);
  padding: 18px;
}

.stats-strip strong {
  color: var(--color-brand-primary);
  font-size: 30px;
}

.stats-strip span {
  color: var(--color-text-secondary);
  font-size: 13px;
  font-weight: 750;
}

.content-section,
.booking-steps,
.payment-strip {
  padding: 56px clamp(16px, 5vw, 64px);
}

.section-heading {
  display: grid;
  gap: 6px;
  margin-bottom: 22px;
}

.section-heading h2,
.payment-strip h2 {
  font-size: 32px;
  line-height: 40px;
}

.section-heading p {
  color: var(--color-text-secondary);
  font-size: 15px;
}

.row-heading {
  justify-content: space-between;
  gap: 20px;
}

.row-heading a {
  color: var(--color-brand-primary);
  font-size: 14px;
  font-weight: 850;
}

.centered-heading {
  justify-items: center;
  text-align: center;
}

.specialty-grid,
.doctor-grid,
.steps-grid,
.testimonial-grid {
  display: grid;
  gap: 16px;
}

.specialty-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.specialty-card,
.doctor-card,
.step-card,
.testimonial-card,
.faq-item {
  border: 1px solid var(--color-border-subtle);
  border-radius: 16px;
  background: var(--color-surface-elevated);
  box-shadow: var(--shadow-elevation-1);
}

.specialty-card {
  min-height: 220px;
  display: grid;
  align-content: start;
  gap: 12px;
  padding: 24px;
  color: var(--color-text-primary);
}

.specialty-card > span,
.doctor-avatar,
.step-card strong {
  width: 56px;
  height: 56px;
  display: inline-grid;
  place-items: center;
  border-radius: 14px;
  font-weight: 900;
}

.specialty-card > span {
  background: color-mix(in srgb, var(--card-tone) 12%, var(--color-surface-muted));
  color: var(--card-tone);
}

.specialty-card strong,
.doctor-card h3,
.step-card h3 {
  font-size: 21px;
  line-height: 28px;
}

.specialty-card p,
.doctor-card p,
.step-card p,
.testimonial-card p,
.faq-item p,
.footer-main p,
.footer-main span {
  color: var(--color-text-secondary);
  font-size: 14px;
  line-height: 22px;
}

.specialty-card small,
.doctor-card a {
  color: var(--card-tone, var(--color-brand-primary));
  font-size: 14px;
  font-weight: 850;
}

.tone-violet {
  --card-tone: var(--color-status-specialty);
}

.tone-blue {
  --card-tone: var(--color-brand-primary);
}

.tone-peach {
  --card-tone: var(--color-brand-secondary);
}

.tone-mint,
.tone-green {
  --card-tone: var(--color-brand-accent);
}

.tone-danger {
  --card-tone: var(--color-status-danger);
}

.doctors-section,
.booking-steps {
  background: var(--color-surface-muted);
}

.doctor-grid {
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.doctor-card {
  display: grid;
  gap: 10px;
  padding: 24px;
}

.doctor-avatar {
  background: color-mix(in srgb, var(--color-brand-accent) 14%, var(--color-surface-muted));
  color: var(--color-brand-primary);
}

.doctor-card span {
  width: fit-content;
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 9%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
  padding: 6px 10px;
  font-size: 12px;
  font-weight: 850;
}

.steps-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.step-card {
  display: grid;
  gap: 16px;
  padding: 28px;
}

.step-card div {
  justify-content: space-between;
}

.step-card strong {
  border-radius: var(--radius-pill);
  background: color-mix(in srgb, var(--color-brand-primary) 10%, var(--color-surface-elevated));
  color: var(--color-brand-primary);
}

.step-card span {
  color: var(--color-text-muted);
  font-size: 28px;
  font-weight: 900;
}

.testimonial-grid {
  grid-template-columns: repeat(3, minmax(0, 1fr));
}

.testimonial-card {
  display: grid;
  gap: 12px;
  padding: 24px;
}

.testimonial-card strong {
  color: var(--color-status-warning);
}

.testimonial-card span {
  color: var(--color-text-muted);
  font-size: 13px;
  font-weight: 800;
}

.payment-strip {
  display: grid;
  gap: 20px;
  background: var(--color-surface-muted);
}

.faq-list {
  display: grid;
  gap: 8px;
}

.faq-action-draft-card {
  display: grid;
  gap: 6px;
  border: 1px solid color-mix(in srgb, var(--color-status-info) 36%, var(--color-border-subtle));
  border-radius: 12px;
  margin-top: 12px;
  padding: 12px 14px;
  background: color-mix(in srgb, var(--color-status-info) 8%, var(--color-surface-elevated));
}

.faq-action-draft-card p,
.faq-action-draft-card h3,
.faq-action-draft-card span,
.faq-action-draft-card small {
  margin: 0;
}

.faq-action-draft-card p {
  color: var(--color-status-info);
  font-size: 10px;
  font-weight: 900;
  letter-spacing: 0;
  text-transform: uppercase;
}

.faq-action-draft-card h3 {
  color: var(--color-text-primary);
  font-size: 14px;
  line-height: 18px;
}

.faq-action-draft-card span,
.faq-action-draft-card small {
  color: var(--color-text-secondary);
  font-size: 12px;
  line-height: 18px;
}

.faq-item {
  overflow: hidden;
}

.faq-item button {
  width: 100%;
  min-height: 62px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  border: 0;
  background: transparent;
  color: var(--color-text-primary);
  padding: 18px 24px;
  font: inherit;
  font-weight: 850;
  text-align: left;
  cursor: pointer;
}

.faq-item p {
  padding: 0 24px 20px;
}

.footer-main {
  display: grid;
  grid-template-columns: 1.2fr 1fr 1fr;
  gap: 48px;
  background: var(--color-text-primary);
  color: var(--color-on-brand);
  padding: 64px clamp(16px, 5vw, 64px) 32px;
}

.footer-main div {
  display: grid;
  align-content: start;
  gap: 12px;
}

.footer-main strong {
  color: var(--color-on-brand);
}

.footer-main a,
.footer-main span,
.footer-main p {
  color: color-mix(in srgb, var(--color-on-brand) 72%, transparent);
}

.copyright {
  grid-column: 1 / -1;
  padding-top: 24px;
  border-top: 1px solid color-mix(in srgb, var(--color-on-brand) 18%, transparent);
}

.booking-fab {
  position: fixed;
  right: 24px;
  bottom: 24px;
  width: 64px;
  height: 64px;
  display: grid;
  place-items: center;
  border-radius: var(--radius-pill);
  background: var(--color-brand-primary);
  color: var(--color-on-brand);
  box-shadow: var(--shadow-elevation-3);
  font-weight: 900;
  transition: transform 160ms ease;
  z-index: 10;
}

.booking-fab:hover {
  transform: scale(1.05);
}

@media (prefers-reduced-motion: reduce) {
  .booking-fab {
    transition: none;
  }

  .booking-fab:hover {
    transform: none;
  }
}

@media (max-width: 1100px) {
  .topbar {
    align-items: flex-start;
    flex-wrap: wrap;
    padding-top: 16px;
    padding-bottom: 16px;
  }

  .nav-links {
    order: 3;
    width: 100%;
    justify-content: flex-start;
    overflow-x: auto;
  }

  .hero,
  .footer-main {
    grid-template-columns: 1fr;
  }

  .rating-card {
    left: 18px;
  }

  .specialty-grid,
  .doctor-grid,
  .steps-grid,
  .testimonial-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }
}

@media (max-width: 680px) {
  .topbar-actions .language-pill,
  .nav-links {
    display: none;
  }

  .hero {
    min-height: auto;
    padding-top: 36px;
  }

  .hero-copy h1 {
    font-size: 40px;
    line-height: 46px;
  }

  .hero-actions,
  .hero-actions .button-link,
  .topbar-actions .button-link {
    width: 100%;
  }

  .specialty-grid,
  .doctor-grid,
  .steps-grid,
  .testimonial-grid,
  .stats-strip {
    grid-template-columns: 1fr;
  }

  .stats-strip {
    display: grid;
  }

  .stats-strip article {
    min-width: 0;
  }

  .row-heading {
    align-items: flex-start;
    flex-direction: column;
  }

  .booking-fab {
    right: 16px;
    bottom: 16px;
  }
}
</style>
