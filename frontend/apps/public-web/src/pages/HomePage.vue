<script setup lang="ts">
import {
  Activity,
  Apple,
  ArrowRight,
  Award,
  BookHeart,
  Calendar,
  CalendarCheck,
  CheckCircle2,
  ChevronDown,
  ClipboardList,
  Clock,
  FlaskConical,
  HeartPulse,
  Phone,
  ScanLine,
  Search,
  ShieldCheck,
  Smile,
  Sparkles,
  Star,
  Stethoscope
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onMounted, ref } from "vue";
import type { ClinicService, StaffMember, WebsiteHomepageModule, WebsitePage, WebsitePageSection } from "@clinic-saas/shared-types";
import { RouterLink } from "vue-router";
import PublicSiteFooter from "../components/PublicSiteFooter.vue";
import PublicSiteHeader from "../components/PublicSiteHeader.vue";
import {
  buildHomepageDoctorCards,
  buildHomepageSpecialtyCards,
  homepageBookingSteps,
  homepageFaqItems,
  homepagePaymentPartners,
  homepageTestimonials,
  homepageTrustPartners
} from "../components/publicHomepageV3Model";
import type { PublicServiceIconKey } from "../components/publicServicesV3Model";
import {
  authLoginRoutePath,
  bookingRoutePath,
  doctorsRoutePath,
  searchRoutePath,
  servicesRoutePath
} from "../router/paths";
import { publicWebsiteClient, selectPublicHomePageSection } from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const isLoading = ref(true);
const loadError = ref("");
const heroImageFailed = ref(false);
const expandedFaq = ref(homepageFaqItems[0]?.question ?? "");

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

const stepIconMap: Record<"clipboard" | "calendar" | "check", Component> = {
  clipboard: ClipboardList,
  calendar: CalendarCheck,
  check: CheckCircle2
};

function isPlaceholderCopy(value: string | undefined | null): boolean {
  if (!value) return true;
  const lower = value.trim().toLowerCase();
  return (
    lower === ""
    || lower === "demo clinic"
    || lower.includes("smoke clinic")
    || lower.includes("website cms default settings")
    || lower.includes("123 clinic street")
  );
}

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

const configuredModules = computed<WebsiteHomepageModule[]>(() => {
  const raw = settings.value?.homepageModules ?? [];
  if (raw.length === 0) {
    return [
      { moduleKey: "intro", label: "Giới thiệu phòng khám", order: 1, isEnabled: true },
      { moduleKey: "services", label: "Dịch vụ nổi bật", order: 2, isEnabled: true },
      { moduleKey: "doctors", label: "Đội ngũ bác sĩ", order: 3, isEnabled: true }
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

const brandName = computed(() => {
  const title = settings.value?.seoMeta.title;
  return isPlaceholderCopy(title) ? "Phòng khám Đa khoa An Tâm" : title!.trim();
});

const heroTitle = computed(() => {
  const candidate = homeHeroSection.value?.content.title || heroSlide.value?.title;
  return isPlaceholderCopy(candidate)
    ? "Chăm sóc sức khỏe nhanh hơn, an tâm hơn"
    : candidate!.trim();
});

const heroDescription = computed(() => {
  const candidate =
    homeHeroSection.value?.content.subtitle
    || heroSlide.value?.subtitle
    || settings.value?.seoMeta.description;
  return isPlaceholderCopy(candidate)
    ? "Đặt lịch khám trực tuyến trong 60 giây không cần tài khoản — Chọn đúng bác sĩ chuyên khoa, bảng giá công khai và nhận kết quả ngay trên Sổ khám bệnh."
    : candidate!.trim();
});

const heroCtaLabel = computed(() => {
  const candidate = homeHeroSection.value?.content.ctaLabel;
  return isPlaceholderCopy(candidate) ? "Đặt lịch khám ngay" : candidate!.trim();
});
const heroCtaUrl = computed(() => homeHeroSection.value?.content.ctaUrl || bookingRoutePath);
const heroBadgeText = computed(() => {
  const candidate = homeHeroSection.value?.content.badgeText;
  return isPlaceholderCopy(candidate) ? "Không cần đăng nhập · Xác nhận lịch tức thì" : candidate!.trim();
});
const heroImageAlt = computed(() =>
  homeHeroSection.value?.content.imageAlt || "Bác sĩ tư vấn tận tâm cho người bệnh tại phòng khám"
);
const heroImageUrl = computed(
  () => heroSlide.value?.imageUrl || "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80"
);

const contactPhone = computed(() => settings.value?.contactInfo.phone || "1900 6868");
const contactEmail = computed(() => settings.value?.contactInfo.email || "lienhe@antamclinic.vn");
const contactAddress = computed(() => {
  const addr = settings.value?.contactInfo.address;
  return isPlaceholderCopy(addr)
    ? "128 Nguyễn Thị Minh Khai, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
    : addr!.trim();
});

const specialtyCards = computed(() => buildHomepageSpecialtyCards(services.value));
const doctorCards = computed(() => buildHomepageDoctorCards(staff.value, settings.value));
const activeDoctorCount = computed(
  () => staff.value.filter((member) => member.status === "active" && member.role === "doctor").length || 6
);
const activeServiceCount = computed(
  () => services.value.filter((service) => service.status === "active").length || 8
);

const trustMetrics = [
  { value: "25+", label: "Chuyên khoa & Gói khám" },
  { value: "18.000+", label: "Lượt khám an toàn" },
  { value: "4.9/5", label: "Đánh giá hài lòng" },
  { value: "24/7", label: "Hỗ trợ điều phối y tế" }
] as const;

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
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Không thể tải dữ liệu phòng khám lúc này.";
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
  expandedFaq.value = expandedFaq.value === question ? "" : question;
}
</script>

<template>
  <main class="public-home">
    <PublicSiteHeader
      :brand-name="brandName"
      :logo-url="settings?.logoUrl ?? null"
    />

    <template v-for="mod in enabledModules" :key="mod.moduleKey">
      <template v-if="isHeroModule(mod.moduleKey)">
        <!-- Hero Section theo ngôn ngữ Medical Teal Figma 0:1 -->
        <section class="hero-band" aria-labelledby="public-home-title">
          <div class="container hero-grid">
            <div class="hero-copy">
              <div class="hero-eyebrow">
                <span class="pulse-dot" aria-hidden="true"></span>
                <span>{{ heroBadgeText }}</span>
              </div>

              <h1 id="public-home-title">{{ heroTitle }}</h1>
              <p class="hero-subtitle">{{ heroDescription }}</p>

              <p v-if="isLoading" class="load-note">Đang đồng bộ danh mục dịch vụ & lịch khám mới nhất...</p>
              <p v-if="loadError" class="load-note error-note">{{ loadError }}</p>

              <div class="hero-actions">
                <RouterLink :to="heroCtaUrl" class="btn-primary-pill">
                  <Calendar :size="18" :stroke-width="2" aria-hidden="true" />
                  <span>{{ heroCtaLabel }}</span>
                </RouterLink>
                <RouterLink :to="`${searchRoutePath}?tab=Bác%20sĩ`" class="btn-secondary-pill">
                  <Search :size="17" :stroke-width="2" aria-hidden="true" />
                  <span>Tìm bác sĩ chuyên khoa</span>
                </RouterLink>
              </div>

              <div class="hero-proof-list">
                <span>
                  <ShieldCheck :size="16" :stroke-width="2" aria-hidden="true" />
                  Bác sĩ chứng chỉ Bộ Y Tế
                </span>
                <span>
                  <Award :size="16" :stroke-width="2" aria-hidden="true" />
                  Chuẩn ISO 9001
                </span>
                <span>
                  <CheckCircle2 :size="16" :stroke-width="2" aria-hidden="true" />
                  Hỗ trợ BHYT & Bảo lãnh viện phí
                </span>
              </div>
            </div>

            <div class="hero-visual">
              <div v-if="!heroImageFailed" class="hero-image-frame">
                <img
                  :src="heroImageUrl"
                  :alt="heroImageAlt"
                  @error="heroImageFailed = true"
                />
              </div>
              <div v-else class="hero-fallback-visual">
                <HeartPulse :size="56" :stroke-width="1.6" aria-hidden="true" />
                <strong>{{ brandName }}</strong>
                <span>Đặt lịch khám không chờ đợi · Hồ sơ sức khỏe số hóa</span>
              </div>

              <aside class="floating-rating-card" aria-label="Đánh giá từ người bệnh">
                <div class="rating-icon" aria-hidden="true">
                  <Star :size="20" :stroke-width="2" fill="currentColor" />
                </div>
                <div>
                  <strong>4.9 / 5.0</strong>
                  <span>Từ hơn 18.000 lượt khám thực tế</span>
                </div>
              </aside>
            </div>
          </div>
        </section>

        <!-- Thanh chỉ số uy tín -->
        <section class="metrics-band" aria-label="Chỉ số uy tín phòng khám">
          <div class="container metrics-grid">
            <article v-for="metric in trustMetrics" :key="metric.label" class="metric-item">
              <strong>{{ metric.value }}</strong>
              <span>{{ metric.label }}</span>
            </article>
          </div>
        </section>

        <!-- Thanh phân tách nhanh Đặt lịch nhanh vs Sổ khám bệnh -->
        <section class="dual-journey-band" aria-label="Lựa chọn nhanh cho người bệnh">
          <div class="container dual-journey-grid">
            <article class="journey-card journey-booking">
              <div class="journey-icon" aria-hidden="true">
                <CalendarCheck :size="22" :stroke-width="2" />
              </div>
              <div class="journey-body">
                <span class="journey-tag">Không cần đăng nhập</span>
                <h2>Đặt lịch khám mới trong 60 giây</h2>
                <p>Chọn chuyên khoa, bác sĩ và khung giờ trống thực tế. Nhận mã lịch hẹn ngay không cần tạo tài khoản.</p>
              </div>
              <RouterLink :to="bookingRoutePath" class="journey-cta">
                <span>Đặt lịch ngay</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </article>

            <article class="journey-card journey-portal">
              <div class="journey-icon portal-icon" aria-hidden="true">
                <BookHeart :size="22" :stroke-width="2" />
              </div>
              <div class="journey-body">
                <span class="journey-tag portal-tag">Dành cho bệnh nhân đã khám</span>
                <h2>Sổ khám bệnh điện tử</h2>
                <p>Xem kết quả xét nghiệm, đơn thuốc bác sĩ kê, đổi/hủy lịch hẹn hoặc nhắn tin trao đổi sau khám.</p>
              </div>
              <RouterLink :to="`${authLoginRoutePath}?tab=patient`" class="journey-cta secondary-cta">
                <span>Mở Sổ khám bệnh</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </article>
          </div>
        </section>
      </template>

      <section v-else-if="mod.moduleKey === 'intro'" class="trust-band" aria-label="Đối tác & chứng nhận">
        <div class="container trust-inner">
          <p>Được tin cậy bởi người bệnh và đối tác bảo hiểm</p>
          <div class="trust-chips">
            <span v-for="partner in homepageTrustPartners" :key="partner">{{ partner }}</span>
          </div>
        </div>
      </section>

      <!-- Lưới Dịch vụ nổi bật -->
      <section v-else-if="isServicesModule(mod.moduleKey)" id="services-overview" class="section-band" aria-labelledby="specialty-title">
        <div class="container">
          <div class="section-header-row">
            <div>
              <span class="section-eyebrow">DỊCH VỤ CHUYÊN KHOA</span>
              <h2 id="specialty-title">{{ sectionContent(mod.moduleKey).title || "Dịch vụ nổi bật & Chi phí minh bạch" }}</h2>
              <p>{{ sectionContent(mod.moduleKey).subtitle || `${activeServiceCount} dịch vụ chuyên khoa cùng ${activeDoctorCount}+ bác sĩ giàu kinh nghiệm trực tiếp thăm khám.` }}</p>
            </div>
            <RouterLink :to="servicesRoutePath" class="section-link">
              <span>Xem tất cả dịch vụ</span>
              <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>

          <div class="specialty-grid">
            <article v-for="card in specialtyCards" :key="card.id" class="specialty-card">
              <div class="specialty-top">
                <span class="specialty-icon" :class="card.tone" aria-hidden="true">
                  <component :is="serviceIconMap[card.icon]" :size="22" :stroke-width="1.9" />
                </span>
                <span class="specialty-duration">
                  <Clock :size="13" :stroke-width="2" aria-hidden="true" />
                  {{ card.durationLabel }}
                </span>
              </div>

              <h3>{{ card.title }}</h3>
              <p>{{ card.description }}</p>

              <div class="specialty-footer">
                <strong class="price-value">{{ card.priceLabel }}</strong>
                <div class="specialty-links">
                  <RouterLink :to="card.href" class="detail-link">Chi tiết</RouterLink>
                  <RouterLink :to="`${bookingRoutePath}?service=${encodeURIComponent(card.id)}`" class="quick-book-link">
                    Đặt lịch
                  </RouterLink>
                </div>
              </div>
            </article>
          </div>
        </div>
      </section>

      <!-- Khối Đặt lịch trong 3 bước + Đội ngũ Bác sĩ nổi bật -->
      <template v-else-if="mod.moduleKey === 'doctors'">
        <section class="steps-band" aria-labelledby="booking-steps-title">
          <div class="container">
            <div class="section-header-center">
              <span class="section-eyebrow">QUY TRÌNH NHANH GỌN</span>
              <h2 id="booking-steps-title">Đặt lịch đơn giản chỉ trong 3 bước</h2>
              <p>Không cần đăng ký tài khoản rườm rà — Hoàn tất trong 60 giây và đến khám đúng giờ hẹn.</p>
            </div>

            <div class="steps-grid">
              <article v-for="step in homepageBookingSteps" :key="step.number" class="step-card">
                <div class="step-head">
                  <span class="step-number">Bước {{ step.number }}</span>
                  <span class="step-icon" aria-hidden="true">
                    <component :is="stepIconMap[step.icon]" :size="20" :stroke-width="2" />
                  </span>
                </div>
                <h3>{{ step.title }}</h3>
                <p>{{ step.description }}</p>
              </article>
            </div>
          </div>
        </section>

        <section class="section-band doctors-band" aria-labelledby="featured-doctors-title">
          <div class="container">
            <div class="section-header-row">
              <div>
                <span class="section-eyebrow">ĐỘI NGŨ CHUYÊN MÔN</span>
                <h2 id="featured-doctors-title">{{ sectionContent('doctors').title || "Đội ngũ bác sĩ nổi bật" }}</h2>
                <p>{{ sectionContent('doctors').subtitle || "100% bác sĩ có chứng chỉ hành nghề, trực tiếp thăm khám và theo dõi sát sao sau điều trị." }}</p>
              </div>
              <RouterLink :to="sectionContent('doctors').ctaUrl || doctorsRoutePath" class="section-link">
                <span>{{ sectionContent('doctors').ctaLabel || "Xem tất cả bác sĩ" }}</span>
                <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
            </div>

            <div class="doctor-grid">
              <article v-for="doctor in doctorCards" :key="doctor.id" class="doctor-card">
                <div class="doctor-header">
                  <div class="doctor-avatar" aria-hidden="true">{{ doctor.initials }}</div>
                  <div class="doctor-rating-pill">
                    <Star :size="13" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                    <span>4.9</span>
                  </div>
                </div>
                <h3>{{ doctor.name }}</h3>
                <p class="doctor-spec">{{ doctor.specialty }}</p>
                <span class="doctor-slot">
                  <Clock :size="14" :stroke-width="2" aria-hidden="true" />
                  Khám sớm nhất: {{ doctor.availability }}
                </span>
                <div class="doctor-actions">
                  <RouterLink :to="doctor.href" class="doctor-profile-btn">Xem hồ sơ</RouterLink>
                  <RouterLink :to="doctor.bookingHref" class="doctor-book-btn">Đặt lịch khám</RouterLink>
                </div>
              </article>

              <p v-if="!isLoading && doctorCards.length === 0" class="empty-note">
                Đội ngũ bác sĩ đang được cập nhật lịch tiếp nhận mới nhất.
              </p>
            </div>
          </div>
        </section>
      </template>

      <section v-else-if="mod.moduleKey === 'testimonials'" class="section-band" aria-labelledby="testimonials-title">
        <div class="container">
          <div class="section-header-center">
            <span class="section-eyebrow">CẢM NHẬN NGƯỜI BỆNH</span>
            <h2 id="testimonials-title">{{ sectionContent('testimonials').title || "Bệnh nhân nói gì về chúng tôi" }}</h2>
          </div>
          <div class="testimonial-grid">
            <article v-for="testimonial in homepageTestimonials" :key="testimonial.author" class="testimonial-card">
              <div class="stars-row" aria-label="Đánh giá 5 sao">
                <Star v-for="idx in 5" :key="idx" :size="15" :stroke-width="2" fill="currentColor" aria-hidden="true" />
              </div>
              <p>“{{ testimonial.quote }}”</p>
              <div class="testimonial-author">
                <strong>{{ testimonial.author }}</strong>
                <span>{{ testimonial.context }}</span>
              </div>
            </article>
          </div>
        </div>
      </section>

      <section v-else-if="mod.moduleKey === 'faq'" class="section-band faq-band" aria-labelledby="faq-title">
        <div class="container faq-container">
          <div class="section-header-center">
            <span class="section-eyebrow">GIẢI ĐÁP NHANH</span>
            <h2 id="faq-title">{{ sectionContent('faq').title || "Câu hỏi thường gặp" }}</h2>
          </div>
          <div class="faq-list">
            <article
              v-for="item in homepageFaqItems"
              :key="item.question"
              class="faq-item"
              :class="{ open: expandedFaq === item.question }"
            >
              <button
                type="button"
                class="faq-trigger"
                :aria-expanded="expandedFaq === item.question"
                @click="toggleFaq(item.question)"
              >
                <span>{{ item.question }}</span>
                <ChevronDown :size="18" :stroke-width="2" class="faq-chevron" aria-hidden="true" />
              </button>
              <p v-if="expandedFaq === item.question" class="faq-answer">{{ item.answer }}</p>
            </article>
          </div>
        </div>
      </section>

      <section v-else-if="mod.moduleKey === 'articles'" class="section-band" aria-labelledby="articles-title">
        <div class="container">
          <div class="section-header-row">
            <div>
              <span class="section-eyebrow">CẨM NANG Y KHOA</span>
              <h2 id="articles-title">{{ sectionContent('articles').title || "Bài viết kiến thức sức khỏe" }}</h2>
              <p>{{ sectionContent('articles').subtitle || "Hướng dẫn tầm soát và chăm sóc sức khỏe được kiểm duyệt trực tiếp bởi bác sĩ chuyên khoa." }}</p>
            </div>
            <RouterLink :to="sectionContent('articles').ctaUrl || '/blog'" class="section-link">
              <span>{{ sectionContent('articles').ctaLabel || "Đọc cẩm nang" }}</span>
              <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
          </div>
        </div>
      </section>
    </template>

    <!-- Cảm nhận bệnh nhân nếu CMS chưa khai báo riêng -->
    <section v-if="showStandaloneTestimonials" class="section-band" aria-labelledby="testimonials-standalone-title">
      <div class="container">
        <div class="section-header-center">
          <span class="section-eyebrow">CẢM NHẬN NGƯỜI BỆNH</span>
          <h2 id="testimonials-standalone-title">Bệnh nhân nói gì về chúng tôi</h2>
        </div>
        <div class="testimonial-grid">
          <article v-for="testimonial in homepageTestimonials" :key="testimonial.author" class="testimonial-card">
            <div class="stars-row" aria-label="Đánh giá 5 sao">
              <Star v-for="idx in 5" :key="idx" :size="15" :stroke-width="2" fill="currentColor" aria-hidden="true" />
            </div>
            <p>“{{ testimonial.quote }}”</p>
            <div class="testimonial-author">
              <strong>{{ testimonial.author }}</strong>
              <span>{{ testimonial.context }}</span>
            </div>
          </article>
        </div>
      </div>
    </section>

    <!-- Đối tác thanh toán & bảo hiểm -->
    <section class="payment-band" aria-labelledby="payment-title">
      <div class="container payment-inner">
        <h2 id="payment-title">Hỗ trợ thanh toán đa kênh & Bảo lãnh viện phí</h2>
        <div class="payment-chips">
          <span v-for="partner in homepagePaymentPartners" :key="partner">{{ partner }}</span>
        </div>
      </div>
    </section>

    <!-- Câu hỏi thường gặp nếu CMS chưa khai báo riêng -->
    <section v-if="showStandaloneFaq" class="section-band faq-band" aria-labelledby="faq-standalone-title">
      <div class="container faq-container">
        <div class="section-header-center">
          <span class="section-eyebrow">GIẢI ĐÁP NHANH</span>
          <h2 id="faq-standalone-title">Câu hỏi thường gặp</h2>
        </div>
        <div class="faq-list">
          <article
            v-for="item in homepageFaqItems"
            :key="item.question"
            class="faq-item"
            :class="{ open: expandedFaq === item.question }"
          >
            <button
              type="button"
              class="faq-trigger"
              :aria-expanded="expandedFaq === item.question"
              @click="toggleFaq(item.question)"
            >
              <span>{{ item.question }}</span>
              <ChevronDown :size="18" :stroke-width="2" class="faq-chevron" aria-hidden="true" />
            </button>
            <p v-if="expandedFaq === item.question" class="faq-answer">{{ item.answer }}</p>
          </article>
        </div>
      </div>
    </section>

    <!-- Banner CTA xanh Medical Teal đậm cuối trang -->
    <section class="cta-teal-band" aria-labelledby="final-cta-title">
      <div class="container cta-teal-card">
        <div class="cta-teal-copy">
          <span class="cta-teal-eyebrow">CHỦ ĐỘNG CHĂM SÓC SỨC KHỎE</span>
          <h2 id="final-cta-title">Sẵn sàng đặt lịch khám cùng bác sĩ chuyên khoa?</h2>
          <p>Không cần đăng nhập tài khoản — Chọn khung giờ phù hợp và nhận xác nhận lịch hẹn ngay trong 60 giây.</p>
        </div>
        <div class="cta-teal-actions">
          <RouterLink :to="bookingRoutePath" class="btn-white-pill">
            <Calendar :size="18" :stroke-width="2" aria-hidden="true" />
            <span>Đặt lịch khám ngay</span>
          </RouterLink>
          <a :href="`tel:${contactPhone}`" class="btn-outline-white-pill">
            <Phone :size="17" :stroke-width="2" aria-hidden="true" />
            <span>Gọi {{ contactPhone }}</span>
          </a>
        </div>
      </div>
    </section>

    <PublicSiteFooter
      v-if="showFooterModule"
      :brand-name="brandName"
      :phone="contactPhone"
      :email="contactEmail"
      :address="contactAddress"
    />

    <!-- Nút nổi đặt lịch nhanh dạng pill rõ nghĩa -->
    <RouterLink :to="bookingRoutePath" class="booking-fab-pill" aria-label="Đặt lịch khám nhanh">
      <Calendar :size="18" :stroke-width="2" aria-hidden="true" />
      <span>Đặt lịch ngay</span>
    </RouterLink>
  </main>
</template>

<style scoped>
.public-home {
  min-height: 100vh;
  background: var(--color-surface-page, #F8FAFC);
  color: var(--color-text-primary, #0F172A);
  font-family: var(--font-family-sans, "Be Vietnam Pro", ui-sans-serif, system-ui, sans-serif);
}

.container {
  width: min(1240px, calc(100% - 32px));
  margin: 0 auto;
}

/* Hero Section */
.hero-band {
  padding: clamp(44px, 6vw, 80px) 0;
  background: var(--gradient-hero-medical, linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 52%, #FFFFFF 100%));
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
}

.hero-grid {
  display: grid;
  grid-template-columns: minmax(0, 1.08fr) minmax(320px, 0.92fr);
  align-items: center;
  gap: clamp(32px, 5vw, 64px);
}

.hero-copy {
  display: grid;
  justify-items: start;
  gap: 20px;
}

.hero-eyebrow {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 6px 14px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.pulse-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: #0D9488;
}

.hero-copy h1 {
  margin: 0;
  font-size: clamp(34px, 4.4vw, 48px);
  line-height: 1.2;
  font-weight: 800;
  color: #0F172A;
}

.hero-subtitle {
  margin: 0;
  max-width: 580px;
  color: #475569;
  font-size: 16.5px;
  line-height: 1.65;
}

.load-note {
  margin: 0;
  font-size: 13.5px;
  font-weight: 600;
  color: #0F766E;
}

.error-note {
  color: #DC2626;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 4px;
}

.btn-primary-pill,
.btn-secondary-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  padding: 0 24px;
  border-radius: 999px;
  font-size: 15px;
  font-weight: 700;
  text-decoration: none;
  transition: transform 150ms ease, filter 150ms ease, border-color 150ms ease;
}

.btn-primary-pill {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.28);
}

.btn-primary-pill:hover {
  filter: brightness(0.95);
  transform: translateY(-1px);
}

.btn-secondary-pill {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F172A;
}

.btn-secondary-pill:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
}

.hero-proof-list {
  display: flex;
  flex-wrap: wrap;
  gap: 16px;
  padding-top: 4px;
}

.hero-proof-list span {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 13.5px;
  font-weight: 600;
  color: #475569;
}

.hero-proof-list svg {
  color: #0D9488;
  flex-shrink: 0;
}

.hero-visual {
  position: relative;
}

.hero-image-frame {
  border-radius: 24px;
  overflow: hidden;
  border: 4px solid #FFFFFF;
  box-shadow: 0 24px 48px rgba(15, 23, 42, 0.12);
  background: #E2E8F0;
}

.hero-image-frame img {
  width: 100%;
  aspect-ratio: 4 / 3;
  object-fit: cover;
  display: block;
}

.hero-fallback-visual {
  aspect-ratio: 4 / 3;
  border-radius: 24px;
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  align-content: center;
  gap: 12px;
  text-align: center;
  padding: 32px;
  box-shadow: 0 24px 48px rgba(15, 118, 110, 0.24);
}

.hero-fallback-visual strong {
  font-size: 22px;
}

.hero-fallback-visual span {
  color: #CCFBF1;
  font-size: 14.5px;
}

.floating-rating-card {
  position: absolute;
  left: -20px;
  bottom: 24px;
  display: flex;
  align-items: center;
  gap: 12px;
  padding: 14px 18px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 16px 32px rgba(15, 23, 42, 0.12);
}

.rating-icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: #FEF3C7;
  color: #D97706;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.floating-rating-card strong {
  display: block;
  font-size: 17px;
  font-weight: 800;
  color: #0F172A;
  font-variant-numeric: tabular-nums;
}

.floating-rating-card span {
  font-size: 12.5px;
  color: #64748B;
}

/* Metrics Strip */
.metrics-band {
  background: #FFFFFF;
  border-bottom: 1px solid #E2E8F0;
  padding: 28px 0;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 20px;
}

.metric-item {
  text-align: center;
  display: grid;
  gap: 4px;
  padding: 8px;
}

.metric-item strong {
  font-size: clamp(26px, 3vw, 34px);
  font-weight: 800;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.metric-item span {
  font-size: 14px;
  font-weight: 500;
  color: #475569;
}

/* Dual Journey Strip */
.dual-journey-band {
  padding: 40px 0 8px;
}

.dual-journey-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 20px;
}

.journey-card {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  padding: 24px;
  border-radius: 20px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.04);
}

.journey-booking {
  border-color: #99F6E4;
  background: linear-gradient(135deg, #F0FDFA 0%, #FFFFFF 100%);
}

.journey-icon {
  width: 50px;
  height: 50px;
  border-radius: 14px;
  background: #0D9488;
  color: #FFFFFF;
  display: grid;
  place-items: center;
  flex-shrink: 0;
}

.portal-icon {
  background: #EFF8FF;
  color: #0284C7;
}

.journey-body {
  display: grid;
  gap: 4px;
}

.journey-tag {
  width: fit-content;
  padding: 3px 10px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 11.5px;
  font-weight: 700;
}

.portal-tag {
  background: #E0F2FE;
  color: #0369A1;
}

.journey-body h2 {
  margin: 2px 0 0;
  font-size: 18px;
  font-weight: 700;
  color: #0F172A;
}

.journey-body p {
  margin: 0;
  font-size: 13.5px;
  line-height: 1.55;
  color: #475569;
}

.journey-cta {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  min-height: 42px;
  padding: 0 18px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  font-size: 13.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
}

.journey-cta:hover {
  background: #0F766E;
}

.journey-cta.secondary-cta {
  background: #FFFFFF;
  color: #0F766E;
  border: 1px solid #0D9488;
}

.journey-cta.secondary-cta:hover {
  background: #F0FDFA;
}

/* Trust & Payment Bands */
.trust-band,
.payment-band {
  padding: 28px 0;
  background: #FFFFFF;
  border-top: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
}

.trust-inner,
.payment-inner {
  display: grid;
  justify-items: center;
  gap: 16px;
  text-align: center;
}

.trust-inner p,
.payment-inner h2 {
  margin: 0;
  font-size: 13.5px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.05em;
}

.trust-chips,
.payment-chips {
  display: flex;
  flex-wrap: wrap;
  justify-content: center;
  gap: 10px;
}

.trust-chips span,
.payment-chips span {
  padding: 8px 16px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
}

/* Common Sections */
.section-band {
  padding: clamp(48px, 6vw, 72px) 0;
}

.section-header-row {
  display: flex;
  flex-wrap: wrap;
  align-items: flex-end;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 32px;
}

.section-header-center {
  text-align: center;
  max-width: 660px;
  margin: 0 auto 36px;
  display: grid;
  gap: 10px;
}

.section-eyebrow {
  display: inline-block;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
  margin-bottom: 6px;
}

.section-header-row h2,
.section-header-center h2 {
  margin: 0;
  font-size: clamp(26px, 3.2vw, 34px);
  line-height: 1.3;
  font-weight: 800;
  color: #0F172A;
}

.section-header-row p,
.section-header-center p {
  margin: 6px 0 0;
  color: #475569;
  font-size: 15.5px;
  line-height: 1.6;
}

.section-link {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 10px 16px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #0F766E;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
}

.section-link:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

/* Specialty / Service Cards */
.specialty-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.specialty-card {
  display: grid;
  grid-template-rows: auto auto 1fr auto;
  gap: 12px;
  padding: 24px;
  border-radius: 18px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  transition: transform 160ms ease, box-shadow 160ms ease, border-color 160ms ease;
}

.specialty-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 28px rgba(13, 148, 136, 0.1);
}

.specialty-top {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.specialty-icon {
  width: 46px;
  height: 46px;
  border-radius: 14px;
  display: grid;
  place-items: center;
}

.specialty-icon.tone-teal { background: #CCFBF1; color: #0F766E; }
.specialty-icon.tone-rose { background: #FFE4E6; color: #BE123C; }
.specialty-icon.tone-emerald { background: #D1FAE5; color: #047857; }
.specialty-icon.tone-amber { background: #FEF3C7; color: #B45309; }
.specialty-icon.tone-violet { background: #EDE9FE; color: #6D28D9; }
.specialty-icon.tone-sky { background: #E0F2FE; color: #0369A1; }

.specialty-duration {
  display: inline-flex;
  align-items: center;
  gap: 5px;
  padding: 4px 10px;
  border-radius: 999px;
  background: #F1F5F9;
  color: #475569;
  font-size: 12px;
  font-weight: 600;
}

.specialty-card h3 {
  margin: 0;
  font-size: 17.5px;
  line-height: 1.4;
  font-weight: 700;
  color: #0F172A;
}

.specialty-card p {
  margin: 0;
  font-size: 14px;
  line-height: 1.6;
  color: #475569;
}

.specialty-footer {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 10px;
  padding-top: 14px;
  border-top: 1px solid #F1F5F9;
}

.price-value {
  font-size: 17px;
  font-weight: 800;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.specialty-links {
  display: inline-flex;
  align-items: center;
  gap: 8px;
}

.detail-link {
  color: #475569;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  padding: 6px 10px;
}

.detail-link:hover {
  color: #0F766E;
}

.quick-book-link {
  display: inline-flex;
  align-items: center;
  padding: 7px 14px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.quick-book-link:hover {
  background: #0D9488;
  border-color: #0D9488;
  color: #FFFFFF;
}

/* 3 Steps Section */
.steps-band {
  padding: clamp(48px, 6vw, 72px) 0;
  background: linear-gradient(180deg, #F0FDFA 0%, #F8FAFC 100%);
  border-top: 1px solid #E2E8F0;
  border-bottom: 1px solid #E2E8F0;
}

.steps-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.step-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 28px;
  display: grid;
  gap: 12px;
  box-shadow: 0 6px 20px rgba(15, 23, 42, 0.04);
}

.step-head {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.step-number {
  padding: 5px 12px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12.5px;
  font-weight: 700;
}

.step-icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: #F0FDFA;
  color: #0D9488;
  display: grid;
  place-items: center;
}

.step-card h3 {
  margin: 0;
  font-size: 18px;
  font-weight: 700;
}

.step-card p {
  margin: 0;
  font-size: 14.5px;
  line-height: 1.6;
  color: #475569;
}

/* Doctors Grid */
.doctor-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
  gap: 20px;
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

.doctor-header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}

.doctor-avatar {
  width: 54px;
  height: 54px;
  border-radius: 16px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  font-size: 18px;
  font-weight: 800;
}

.doctor-rating-pill {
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

.doctor-card h3 {
  margin: 4px 0 0;
  font-size: 16.5px;
  line-height: 1.35;
  font-weight: 700;
  color: #0F172A;
}

.doctor-spec {
  margin: 0;
  font-size: 13.5px;
  font-weight: 600;
  color: #0F766E;
}

.doctor-slot {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  font-size: 12.5px;
  color: #475569;
  padding: 6px 10px;
  border-radius: 10px;
  background: #F8FAFC;
}

.doctor-actions {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 8px;
  margin-top: 6px;
}

.doctor-profile-btn,
.doctor-book-btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 38px;
  border-radius: 10px;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
}

.doctor-profile-btn {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.doctor-profile-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
}

.doctor-book-btn {
  background: #0D9488;
  color: #FFFFFF;
}

.doctor-book-btn:hover {
  background: #0F766E;
}

/* Testimonials */
.testimonial-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.testimonial-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 26px;
  display: grid;
  gap: 14px;
  align-content: space-between;
}

.stars-row {
  display: inline-flex;
  gap: 3px;
  color: #F59E0B;
}

.testimonial-card p {
  margin: 0;
  font-size: 15px;
  line-height: 1.65;
  color: #334155;
}

.testimonial-author strong {
  display: block;
  font-size: 14.5px;
  color: #0F172A;
}

.testimonial-author span {
  font-size: 13px;
  color: #64748B;
}

/* FAQ */
.faq-container {
  max-width: 820px;
}

.faq-list {
  display: grid;
  gap: 12px;
}

.faq-item {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 16px;
  overflow: hidden;
  transition: border-color 150ms ease;
}

.faq-item.open {
  border-color: #0D9488;
  box-shadow: 0 8px 24px rgba(13, 148, 136, 0.08);
}

.faq-trigger {
  width: 100%;
  padding: 20px 22px;
  border: 0;
  background: transparent;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  text-align: left;
  font: inherit;
  font-size: 15.5px;
  font-weight: 700;
  color: #0F172A;
  cursor: pointer;
}

.faq-chevron {
  color: #0D9488;
  flex-shrink: 0;
  transition: transform 180ms ease;
}

.faq-item.open .faq-chevron {
  transform: rotate(180deg);
}

.faq-answer {
  margin: 0;
  padding: 0 22px 20px;
  color: #475569;
  font-size: 14.5px;
  line-height: 1.65;
}

/* Deep Medical Teal CTA Banner */
.cta-teal-band {
  padding: 20px 0 64px;
}

.cta-teal-card {
  background: linear-gradient(135deg, #0F766E 0%, #0D9488 60%, #115E59 100%);
  color: #FFFFFF;
  border-radius: 24px;
  padding: clamp(28px, 5vw, 48px);
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 24px;
  box-shadow: 0 20px 44px rgba(15, 118, 110, 0.24);
}

.cta-teal-copy {
  max-width: 640px;
  display: grid;
  gap: 8px;
}

.cta-teal-eyebrow {
  color: #99F6E4;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
}

.cta-teal-copy h2 {
  margin: 0;
  font-size: clamp(24px, 3vw, 32px);
  line-height: 1.3;
  font-weight: 800;
}

.cta-teal-copy p {
  margin: 0;
  color: #CCFBF1;
  font-size: 15px;
  line-height: 1.6;
}

.cta-teal-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
}

.btn-white-pill,
.btn-outline-white-pill {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 48px;
  padding: 0 22px;
  border-radius: 999px;
  font-size: 15px;
  font-weight: 700;
  text-decoration: none;
}

.btn-white-pill {
  background: #FFFFFF;
  color: #0F766E;
}

.btn-outline-white-pill {
  border: 1.5px solid rgba(255, 255, 255, 0.55);
  color: #FFFFFF;
}

/* Floating Quick Book Pill */
.booking-fab-pill {
  position: fixed;
  right: 20px;
  bottom: 20px;
  z-index: 35;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  min-height: 48px;
  padding: 0 20px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  box-shadow: 0 12px 28px rgba(13, 148, 136, 0.34);
}

.booking-fab-pill:hover {
  filter: brightness(0.95);
}

.empty-note {
  grid-column: 1 / -1;
  color: #64748B;
  font-size: 14px;
}

@media (max-width: 1080px) {
  .hero-grid,
  .dual-journey-grid {
    grid-template-columns: 1fr;
  }

  .specialty-grid,
  .steps-grid,
  .testimonial-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .floating-rating-card {
    left: 16px;
    bottom: 16px;
  }
}

@media (max-width: 720px) {
  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .journey-card {
    grid-template-columns: 1fr;
    justify-items: start;
  }

  .specialty-grid,
  .steps-grid,
  .doctor-grid,
  .testimonial-grid {
    grid-template-columns: 1fr;
  }

  .booking-fab-pill {
    right: 14px;
    bottom: 14px;
  }
}
</style>
