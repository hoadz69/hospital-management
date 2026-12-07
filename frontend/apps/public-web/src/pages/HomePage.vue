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
  CreditCard,
  FlaskConical,
  HeartPulse,
  Phone,
  QrCode,
  Quote,
  RefreshCw,
  ScanLine,
  Search,
  ShieldCheck,
  Smile,
  Sparkles,
  Star,
  Stethoscope,
  Users,
  Wallet
} from "lucide-vue-next";
import type { Component } from "vue";
import { computed, onBeforeUnmount, onMounted, ref } from "vue";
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
  homepageQuickSpecialties,
  homepageTestimonials,
  homepageTrustPartners
} from "../components/publicHomepageV3Model";
import type { PublicServiceIconKey } from "../components/publicServicesV3Model";
import {
  authLoginRoutePath,
  bookingRoutePath,
  doctorsRoutePath,
  faqRoutePath,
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
const failedDoctorAvatars = ref<Record<string, boolean>>({});
const expandedFaq = ref(homepageFaqItems[0]?.question ?? "");
const showMobileStickyBar = ref(false);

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

const bookingBenefits = [
  "Chọn đúng bác sĩ chuyên khoa & khung giờ trống thực tế",
  "Chi phí khám niêm yết công khai, không cần đặt cọc trước",
  "Nhận mã hẹn tức thì và ưu tiên tiếp nhận tại quầy"
] as const;

const portalBenefits = [
  "Xem kết quả xét nghiệm, chẩn đoán & đơn thuốc mọi lúc",
  "Theo dõi, đổi giờ hoặc hủy lịch hẹn chỉ với một chạm",
  "Nhắn tin hỏi bác sĩ tư vấn sau khám & lưu hồ sơ trọn đời"
] as const;

const trustMetrics = [
  { icon: Stethoscope, value: "25+", label: "Chuyên khoa & Gói khám" },
  { icon: Users, value: "18.000+", label: "Lượt khám an toàn" },
  { icon: Star, value: "4.9/5", label: "Đánh giá hài lòng" },
  { icon: Clock, value: "24/7", label: "Hỗ trợ điều phối y tế" }
] as const;

function resolvePaymentIcon(partner: string): Component {
  const lower = partner.toLowerCase();
  if (lower.includes("qr")) return QrCode;
  if (lower.includes("momo")) return Wallet;
  if (lower.includes("bhyt")) return ShieldCheck;
  return CreditCard;
}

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
  return isPlaceholderCopy(title) ? "Phòng Khám Chuyên Khoa Mắt Ánh Sáng" : title!.trim();
});

const heroTitle = computed(() => {
  const candidate = homeHeroSection.value?.content.title || heroSlide.value?.title;
  return isPlaceholderCopy(candidate)
    ? "Chăm sóc thị lực toàn diện, sáng rõ mỗi ngày"
    : candidate!.trim();
});

const heroDescription = computed(() => {
  const candidate =
    homeHeroSection.value?.content.subtitle
    || heroSlide.value?.subtitle
    || settings.value?.seoMeta.description;
  return isPlaceholderCopy(candidate)
    ? "Đặt lịch khám mắt trực tuyến trong 60 giây không cần tài khoản — Chọn đúng bác sĩ nhãn khoa, bảng giá công khai và nhận kết quả ngay trên Sổ khám bệnh."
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

const contactPhone = computed(() => settings.value?.contactInfo.phone || "1900 8668");
const contactPhoneHref = computed(() => `tel:${contactPhone.value.replace(/\s+/g, "")}`);
const contactEmail = computed(() => settings.value?.contactInfo.email || "lienhe@thucphamthuytrang.site");
const contactAddress = computed(() => {
  const addr = settings.value?.contactInfo.address;
  return isPlaceholderCopy(addr)
    ? "268 Điện Biên Phủ, Phường Võ Thị Sáu, Quận 3, TP. Hồ Chí Minh"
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

async function loadHomeData() {
  isLoading.value = true;
  loadError.value = "";
  try {
    const [websiteResult, serviceResult, staffResult] = await Promise.all([
      publicWebsiteClient.getWebsiteSnapshot(),
      publicWebsiteClient.listServices(),
      publicWebsiteClient.listStaff()
    ]);

    snapshot.value = websiteResult.data;
    services.value = serviceResult.items;
    staff.value = staffResult.items;
  } catch {
    loadError.value = "Không thể đồng bộ dữ liệu trực tuyến lúc này. Phòng khám đang hiển thị thông tin tham khảo.";
  } finally {
    isLoading.value = false;
  }
}

function handleScroll() {
  showMobileStickyBar.value = window.scrollY > 420;
}

onMounted(() => {
  void loadHomeData();
  handleScroll();
  window.addEventListener("scroll", handleScroll, { passive: true });
});

onBeforeUnmount(() => {
  window.removeEventListener("scroll", handleScroll);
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

function markDoctorAvatarFailed(doctorId: string) {
  failedDoctorAvatars.value = {
    ...failedDoctorAvatars.value,
    [doctorId]: true
  };
}
</script>

<template>
  <main class="public-home">
    <PublicSiteHeader
      :brand-name="brandName"
      :logo-url="settings?.logoUrl ?? null"
      :phone="contactPhone"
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

              <div v-if="loadError" class="status-banner" role="status">
                <span>{{ loadError }}</span>
                <button type="button" class="retry-inline-btn" @click="loadHomeData">
                  <RefreshCw :size="14" :stroke-width="2" aria-hidden="true" />
                  <span>Thử tải lại</span>
                </button>
              </div>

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

              <!-- Dải chip chọn nhanh chuyên khoa 1 chạm -->
              <div class="quick-specialties" aria-label="Chọn nhanh chuyên khoa phổ biến">
                <span class="quick-spec-label">Phổ biến:</span>
                <div class="quick-spec-chips">
                  <RouterLink
                    v-for="item in homepageQuickSpecialties"
                    :key="item.label"
                    :to="`${servicesRoutePath}?q=${encodeURIComponent(item.query)}`"
                    class="quick-spec-chip"
                  >
                    {{ item.label }}
                  </RouterLink>
                </div>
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
                  Hỗ trợ BHYT &amp; Bảo lãnh viện phí
                </span>
              </div>
            </div>

            <div class="hero-visual">
              <div class="hero-visual-stage">
                <div class="hero-status-chip">
                  <span class="status-live-dot" aria-hidden="true"></span>
                  <span>Đang tiếp nhận · 07:30 – 20:00</span>
                </div>

                <div v-if="!heroImageFailed" class="hero-image-frame">
                  <img
                    :src="heroImageUrl"
                    :alt="heroImageAlt"
                    @error="heroImageFailed = true"
                  />
                </div>
                <div v-else class="hero-fallback-visual" role="img" :aria-label="heroImageAlt">
                  <svg
                    class="hero-fallback-svg"
                    viewBox="0 0 420 196"
                    fill="none"
                    xmlns="http://www.w3.org/2000/svg"
                    aria-hidden="true"
                  >
                    <defs>
                      <linearGradient id="heroCardGlass" x1="20" y1="12" x2="400" y2="184" gradientUnits="userSpaceOnUse">
                        <stop offset="0%" stop-color="#FFFFFF" stop-opacity="0.2" />
                        <stop offset="100%" stop-color="#CCFBF1" stop-opacity="0.08" />
                      </linearGradient>
                      <linearGradient id="heroPulseLine" x1="48" y1="142" x2="372" y2="142" gradientUnits="userSpaceOnUse">
                        <stop offset="0%" stop-color="#99F6E4" stop-opacity="0.35" />
                        <stop offset="48%" stop-color="#5EEAD4" stop-opacity="1" />
                        <stop offset="100%" stop-color="#CCFBF1" stop-opacity="0.45" />
                      </linearGradient>
                    </defs>
                    <rect
                      x="18"
                      y="12"
                      width="384"
                      height="172"
                      rx="22"
                      fill="url(#heroCardGlass)"
                      stroke="rgba(255,255,255,0.28)"
                      stroke-width="1.5"
                    />
                    <circle cx="88" cy="74" r="34" fill="rgba(204,251,241,0.16)" />
                    <circle cx="88" cy="74" r="24" fill="rgba(255,255,255,0.22)" stroke="rgba(255,255,255,0.45)" stroke-width="1.2" />
                    <path d="M88 60V88M74 74H102" stroke="#FFFFFF" stroke-width="5.5" stroke-linecap="round" />

                    <rect x="142" y="44" width="146" height="14" rx="7" fill="rgba(255,255,255,0.92)" />
                    <rect x="300" y="44" width="72" height="14" rx="7" fill="rgba(94,234,212,0.3)" stroke="rgba(204,251,241,0.5)" stroke-width="1" />
                    <circle cx="312" cy="51" r="3.5" fill="#5EEAD4" />
                    <rect x="142" y="68" width="212" height="9" rx="4.5" fill="rgba(204,251,241,0.72)" />
                    <rect x="142" y="86" width="164" height="9" rx="4.5" fill="rgba(204,251,241,0.48)" />

                    <rect x="44" y="116" width="332" height="48" rx="14" fill="rgba(15,118,110,0.34)" stroke="rgba(204,251,241,0.22)" stroke-width="1" />
                    <path
                      d="M60 142H144L162 122L180 158L198 132L214 142H360"
                      stroke="url(#heroPulseLine)"
                      stroke-width="3.5"
                      stroke-linecap="round"
                      stroke-linejoin="round"
                    />
                    <circle cx="198" cy="132" r="4.5" fill="#FFFFFF" />
                    <circle cx="198" cy="132" r="9" fill="rgba(94,234,212,0.28)" />
                  </svg>
                  <div class="hero-fallback-copy">
                    <strong>{{ brandName }}</strong>
                    <span>Đặt lịch khám không chờ đợi · Hồ sơ sức khỏe số hóa</span>
                  </div>
                </div>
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
              <span class="metric-icon" aria-hidden="true">
                <component :is="metric.icon" :size="20" :stroke-width="2" />
              </span>
              <div class="metric-copy">
                <strong>{{ metric.value }}</strong>
                <span>{{ metric.label }}</span>
              </div>
            </article>
          </div>
        </section>

        <!-- Khối phân tách 2 hành trình rõ ràng -->
        <section class="dual-journey-band" aria-label="Lựa chọn nhanh cho người bệnh">
          <div class="container dual-journey-grid">
            <article class="journey-card journey-booking">
              <div class="journey-head">
                <div class="journey-icon" aria-hidden="true">
                  <CalendarCheck :size="22" :stroke-width="2" />
                </div>
                <span class="journey-tag">Không cần đăng nhập · 60 giây</span>
              </div>

              <div class="journey-body">
                <h2>Đặt lịch khám mới tức thì</h2>
                <p>Dành cho khách hàng muốn đặt hẹn nhanh cùng bác sĩ chuyên khoa mà không cần tạo tài khoản.</p>
                <ul class="journey-benefits">
                  <li v-for="item in bookingBenefits" :key="item">
                    <CheckCircle2 :size="16" :stroke-width="2" aria-hidden="true" />
                    <span>{{ item }}</span>
                  </li>
                </ul>
              </div>

              <div class="journey-foot">
                <RouterLink :to="bookingRoutePath" class="journey-cta">
                  <span>Đặt lịch khám ngay</span>
                  <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
                </RouterLink>
              </div>
            </article>

            <article class="journey-card journey-portal">
              <div class="journey-head">
                <div class="journey-icon portal-icon" aria-hidden="true">
                  <BookHeart :size="22" :stroke-width="2" />
                </div>
                <span class="journey-tag portal-tag">Dành cho bệnh nhân đã khám</span>
              </div>

              <div class="journey-body">
                <h2>Sổ khám bệnh điện tử</h2>
                <p>Lưu trữ đồng bộ kết quả xét nghiệm, đơn thuốc và lịch sử điều trị bảo mật theo hồ sơ cá nhân.</p>
                <ul class="journey-benefits">
                  <li v-for="item in portalBenefits" :key="item">
                    <CheckCircle2 :size="16" :stroke-width="2" aria-hidden="true" />
                    <span>{{ item }}</span>
                  </li>
                </ul>
              </div>

              <div class="journey-foot">
                <RouterLink :to="`${authLoginRoutePath}?tab=patient`" class="journey-cta secondary-cta">
                  <span>Mở Sổ khám bệnh</span>
                  <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
                </RouterLink>
              </div>
            </article>
          </div>
        </section>
      </template>

      <section v-else-if="mod.moduleKey === 'intro'" class="trust-band" aria-label="Đối tác & chứng nhận">
        <div class="container trust-inner">
          <p>Được tin cậy bởi người bệnh và đối tác bảo hiểm</p>
          <div class="trust-chips">
            <span v-for="partner in homepageTrustPartners" :key="partner">
              <ShieldCheck :size="14" :stroke-width="2" aria-hidden="true" />
              {{ partner }}
            </span>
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

          <div v-if="isLoading" class="specialty-grid" aria-busy="true" aria-label="Đang tải danh mục dịch vụ">
            <div v-for="n in 6" :key="n" class="skeleton-card">
              <div class="skeleton-row">
                <span class="skeleton-box sk-icon"></span>
                <span class="skeleton-box sk-pill"></span>
              </div>
              <span class="skeleton-box sk-tag"></span>
              <span class="skeleton-box sk-title"></span>
              <span class="skeleton-box sk-line"></span>
              <span class="skeleton-box sk-line short"></span>
              <div class="skeleton-foot">
                <span class="skeleton-box sk-price"></span>
                <span class="skeleton-box sk-btn"></span>
              </div>
            </div>
          </div>

          <div v-else class="specialty-grid">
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

              <span class="specialty-category-tag">{{ card.categoryLabel }}</span>
              <h3>{{ card.title }}</h3>
              <p>{{ card.description }}</p>

              <div class="specialty-footer">
                <strong class="price-value">{{ card.priceLabel }}</strong>
                <div class="specialty-links">
                  <RouterLink :to="card.href" class="detail-link">
                    <span>Chi tiết</span>
                    <ArrowRight :size="14" :stroke-width="2" aria-hidden="true" />
                  </RouterLink>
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

            <div class="steps-cta-wrap">
              <RouterLink :to="bookingRoutePath" class="btn-primary-pill">
                <span>Bắt đầu đặt lịch (Bước 1)</span>
                <ArrowRight :size="17" :stroke-width="2" aria-hidden="true" />
              </RouterLink>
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

            <div v-if="isLoading" class="doctor-grid" aria-busy="true" aria-label="Đang tải danh sách bác sĩ">
              <div v-for="n in 4" :key="n" class="skeleton-card">
                <div class="skeleton-row">
                  <span class="skeleton-box sk-avatar"></span>
                  <span class="skeleton-box sk-pill"></span>
                </div>
                <span class="skeleton-box sk-title"></span>
                <span class="skeleton-box sk-tag"></span>
                <span class="skeleton-box sk-line"></span>
                <div class="skeleton-foot">
                  <span class="skeleton-box sk-btn"></span>
                  <span class="skeleton-box sk-btn"></span>
                </div>
              </div>
            </div>

            <div v-else class="doctor-grid">
              <article v-for="doctor in doctorCards" :key="doctor.id" class="doctor-card">
                <div class="doctor-header">
                  <div class="doctor-portrait-wrap">
                    <img
                      v-if="doctor.avatarUrl && !failedDoctorAvatars[doctor.id]"
                      :src="doctor.avatarUrl"
                      :alt="doctor.name"
                      class="doctor-avatar-img"
                      @error="markDoctorAvatarFailed(doctor.id)"
                    />
                    <div v-else class="doctor-avatar" :class="doctor.tone" aria-hidden="true">
                      <svg class="doctor-avatar-halo" viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">
                        <circle cx="32" cy="22" r="10" fill="rgba(255,255,255,0.22)" />
                        <path d="M16 54C16 44.6 23.2 38 32 38C40.8 38 48 44.6 48 54" fill="rgba(255,255,255,0.18)" />
                      </svg>
                      <span class="doctor-initials">{{ doctor.initials }}</span>
                    </div>
                    <span
                      v-if="doctor.verified"
                      class="doctor-verified-badge"
                      title="Bác sĩ đã xác thực chứng chỉ hành nghề"
                      aria-hidden="true"
                    >
                      <ShieldCheck :size="13" :stroke-width="2.4" />
                    </span>
                  </div>

                  <div class="doctor-rating-pill">
                    <Star :size="13" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                    <span>4.9</span>
                  </div>
                </div>

                <h3>{{ doctor.name }}</h3>
                <p class="doctor-spec">{{ doctor.specialty }}</p>
                <p class="doctor-exp">{{ doctor.experienceLabel }}</p>

                <span class="doctor-slot">
                  <span class="slot-live-dot" aria-hidden="true"></span>
                  <span>Sớm nhất: {{ doctor.availability }}</span>
                </span>

                <div class="doctor-actions">
                  <RouterLink :to="doctor.href" class="doctor-profile-btn">Xem hồ sơ</RouterLink>
                  <RouterLink :to="doctor.bookingHref" class="doctor-book-btn">Đặt lịch khám</RouterLink>
                </div>
              </article>

              <p v-if="doctorCards.length === 0" class="empty-note">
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
              <Quote :size="36" :stroke-width="1.5" class="testimonial-quote-mark" aria-hidden="true" />
              <div class="testimonial-top">
                <div class="stars-row" aria-label="Đánh giá 5 sao">
                  <Star v-for="idx in 5" :key="idx" :size="15" :stroke-width="2" fill="currentColor" aria-hidden="true" />
                </div>
                <span class="verified-visit-badge">
                  <CheckCircle2 :size="12" :stroke-width="2.2" aria-hidden="true" />
                  Đã khám thực tế
                </span>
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
          <div class="faq-more-wrap">
            <RouterLink :to="faqRoutePath" class="section-link">
              <span>Xem tất cả câu hỏi thường gặp</span>
              <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
            </RouterLink>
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
            <Quote :size="36" :stroke-width="1.5" class="testimonial-quote-mark" aria-hidden="true" />
            <div class="testimonial-top">
              <div class="stars-row" aria-label="Đánh giá 5 sao">
                <Star v-for="idx in 5" :key="idx" :size="15" :stroke-width="2" fill="currentColor" aria-hidden="true" />
              </div>
              <span class="verified-visit-badge">
                <CheckCircle2 :size="12" :stroke-width="2.2" aria-hidden="true" />
                Đã khám thực tế
              </span>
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
        <h2 id="payment-title">Hỗ trợ thanh toán đa kênh &amp; Bảo lãnh viện phí</h2>
        <div class="payment-chips">
          <span v-for="partner in homepagePaymentPartners" :key="partner">
            <component :is="resolvePaymentIcon(partner)" :size="15" :stroke-width="2" aria-hidden="true" />
            {{ partner }}
          </span>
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
        <div class="faq-more-wrap">
          <RouterLink :to="faqRoutePath" class="section-link">
            <span>Xem tất cả câu hỏi thường gặp</span>
            <ArrowRight :size="16" :stroke-width="2" aria-hidden="true" />
          </RouterLink>
        </div>
      </div>
    </section>

    <!-- Banner CTA xanh Medical Teal đậm cuối trang -->
    <section class="cta-teal-band" aria-labelledby="final-cta-title">
      <div class="container">
        <div class="cta-teal-card">
          <svg
            class="cta-medical-deco"
            viewBox="0 0 260 220"
            fill="none"
            xmlns="http://www.w3.org/2000/svg"
            aria-hidden="true"
          >
            <circle cx="190" cy="40" r="110" fill="rgba(255,255,255,0.06)" />
            <circle cx="220" cy="175" r="72" fill="rgba(94,234,212,0.1)" />
            <path d="M168 78V122M146 100H190" stroke="rgba(204,251,241,0.22)" stroke-width="10" stroke-linecap="round" />
          </svg>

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
            <a :href="contactPhoneHref" class="btn-outline-white-pill">
              <Phone :size="17" :stroke-width="2" aria-hidden="true" />
              <span>Gọi {{ contactPhone }}</span>
            </a>
          </div>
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

    <!-- Mobile Sticky Bottom Bar — CHỈ hiển thị trên Mobile khi đã cuộn qua Hero (scrollY > 420) -->
    <div
      v-if="showMobileStickyBar"
      class="mobile-sticky-bar"
      role="region"
      aria-label="Thao tác đặt lịch nhanh"
    >
      <a :href="contactPhoneHref" class="mobile-sticky-call">
        <Phone :size="16" :stroke-width="2.1" aria-hidden="true" />
        <span>Gọi {{ contactPhone }}</span>
      </a>
      <RouterLink :to="bookingRoutePath" class="mobile-sticky-book">
        <Calendar :size="16" :stroke-width="2.1" aria-hidden="true" />
        <span>Đặt lịch khám ngay</span>
      </RouterLink>
    </div>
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
  position: relative;
  overflow: clip;
  padding: clamp(40px, 5.5vw, 76px) 0 clamp(44px, 6vw, 80px);
  background:
    radial-gradient(640px circle at 12% 16%, rgba(20, 184, 166, 0.14) 0%, transparent 62%),
    radial-gradient(560px circle at 88% 24%, rgba(56, 189, 248, 0.14) 0%, transparent 60%),
    linear-gradient(135deg, #F0FDFA 0%, #EFF8FF 52%, #FFFFFF 100%);
  border-bottom: 1px solid var(--color-border-subtle, #E2E8F0);
}

.hero-grid {
  position: relative;
  z-index: 1;
  display: grid;
  grid-template-columns: minmax(0, 1.08fr) minmax(320px, 0.92fr);
  align-items: center;
  gap: clamp(32px, 5vw, 60px);
}

.hero-copy {
  display: grid;
  justify-items: start;
  gap: 18px;
  min-width: 0;
}

.hero-eyebrow {
  display: inline-flex;
  align-items: center;
  gap: 9px;
  padding: 6px 14px;
  border-radius: 999px;
  background: #CCFBF1;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 600;
}

.pulse-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: #0D9488;
  box-shadow: 0 0 0 0 rgba(13, 148, 136, 0.45);
  animation: pulse-ring 2.2s infinite;
  flex-shrink: 0;
}

@keyframes pulse-ring {
  0% { box-shadow: 0 0 0 0 rgba(13, 148, 136, 0.45); }
  70% { box-shadow: 0 0 0 7px rgba(13, 148, 136, 0); }
  100% { box-shadow: 0 0 0 0 rgba(13, 148, 136, 0); }
}

.hero-copy h1 {
  margin: 0;
  font-size: clamp(32px, 4.3vw, 48px);
  line-height: 1.2;
  font-weight: 800;
  color: #0F172A;
  letter-spacing: -0.02em;
}

.hero-subtitle {
  margin: 0;
  max-width: 580px;
  color: #475569;
  font-size: 16px;
  line-height: 1.65;
}

.status-banner {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 10px 14px;
  padding: 10px 14px;
  border-radius: 12px;
  background: #FFFBEB;
  border: 1px solid #FDE68A;
  color: #92400E;
  font-size: 13.5px;
  font-weight: 500;
}

.retry-inline-btn {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 5px 12px;
  border: 1px solid #F59E0B;
  border-radius: 999px;
  background: #FFFFFF;
  color: #B45309;
  font: inherit;
  font-size: 12.5px;
  font-weight: 700;
  cursor: pointer;
}

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
  margin-top: 2px;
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
  white-space: nowrap;
  transition: transform 150ms ease, box-shadow 150ms ease, border-color 150ms ease, background-color 150ms ease;
}

.btn-primary-pill {
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  box-shadow: 0 8px 20px rgba(13, 148, 136, 0.28);
}

.btn-primary-pill:hover {
  background: linear-gradient(135deg, #0F766E 0%, #115E59 100%);
  box-shadow: 0 12px 24px rgba(13, 148, 136, 0.34);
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

.quick-specialties {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 8px;
  max-width: 100%;
}

.quick-spec-label {
  font-size: 13px;
  font-weight: 600;
  color: #64748B;
}

.quick-spec-chips {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
}

.quick-spec-chip {
  display: inline-flex;
  align-items: center;
  min-height: 32px;
  padding: 0 12px;
  border-radius: 999px;
  border: 1px solid #CBD5E1;
  background: rgba(255, 255, 255, 0.88);
  color: #334155;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  transition: border-color 140ms ease, background-color 140ms ease, color 140ms ease, transform 140ms ease;
}

.quick-spec-chip:hover {
  border-color: #0D9488;
  background: #F0FDFA;
  color: #0F766E;
  transform: translateY(-1px);
}

.hero-proof-list {
  display: flex;
  flex-wrap: wrap;
  gap: 12px 18px;
  padding-top: 2px;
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
  min-width: 0;
}

.hero-visual-stage {
  position: relative;
}

.hero-status-chip {
  position: absolute;
  top: 16px;
  right: 16px;
  z-index: 3;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  padding: 8px 14px;
  border-radius: 999px;
  background: rgba(255, 255, 255, 0.92);
  border: 1px solid rgba(255, 255, 255, 0.9);
  backdrop-filter: blur(12px);
  -webkit-backdrop-filter: blur(12px);
  box-shadow: 0 8px 20px rgba(15, 23, 42, 0.12);
  color: #0F172A;
  font-size: 12.5px;
  font-weight: 700;
  font-variant-numeric: tabular-nums;
}

.status-live-dot {
  width: 8px;
  height: 8px;
  border-radius: 999px;
  background: #10B981;
  box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.22);
  flex-shrink: 0;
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
  position: relative;
  overflow: hidden;
  min-height: 410px;
  border-radius: 24px;
  border: 4px solid #FFFFFF;
  background:
    radial-gradient(360px circle at 16% 14%, rgba(94, 234, 212, 0.24) 0%, transparent 62%),
    radial-gradient(300px circle at 88% 82%, rgba(56, 189, 248, 0.18) 0%, transparent 62%),
    linear-gradient(145deg, #0F766E 0%, #0D9488 52%, #115E59 100%);
  color: #FFFFFF;
  display: grid;
  align-content: start;
  justify-items: center;
  gap: 14px;
  text-align: center;
  padding: 64px 28px 128px;
  box-shadow: 0 24px 48px rgba(15, 118, 110, 0.22);
}

.hero-fallback-svg {
  width: min(340px, 100%);
  height: auto;
  display: block;
}

.hero-fallback-copy {
  display: grid;
  justify-items: center;
  gap: 6px;
}

.hero-fallback-visual strong {
  font-size: 20px;
  line-height: 1.3;
  font-weight: 800;
  letter-spacing: -0.01em;
}

.hero-fallback-visual span {
  color: #CCFBF1;
  font-size: 13.5px;
  line-height: 1.5;
  max-width: 38ch;
}

.floating-rating-card {
  position: absolute;
  left: -20px;
  bottom: 24px;
  z-index: 3;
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
  padding: 26px 0;
}

.metrics-grid {
  display: grid;
  grid-template-columns: repeat(4, minmax(0, 1fr));
}

.metric-item {
  display: flex;
  align-items: center;
  justify-content: center;
  gap: 14px;
  padding: 10px 16px;
  border-right: 1px solid #E2E8F0;
}

.metric-item:last-child {
  border-right: 0;
}

.metric-icon {
  width: 44px;
  height: 44px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0D9488;
  display: inline-grid;
  place-items: center;
  flex-shrink: 0;
}

.metric-copy {
  display: grid;
  gap: 2px;
}

.metric-copy strong {
  font-size: clamp(22px, 2.5vw, 30px);
  line-height: 1.15;
  font-weight: 800;
  color: #0F766E;
  font-variant-numeric: tabular-nums;
}

.metric-copy span {
  font-size: 13.5px;
  font-weight: 500;
  color: #475569;
}

/* Dual Journey Band */
.dual-journey-band {
  padding: 44px 0 12px;
}

.dual-journey-grid {
  display: grid;
  grid-template-columns: repeat(2, minmax(0, 1fr));
  gap: 22px;
}

.journey-card {
  display: flex;
  flex-direction: column;
  gap: 18px;
  padding: 28px;
  border-radius: 22px;
  border: 1px solid #E2E8F0;
  background: #FFFFFF;
  box-shadow: 0 8px 24px rgba(15, 23, 42, 0.04);
  transition: transform 160ms ease, box-shadow 160ms ease, border-color 160ms ease;
}

.journey-card:hover {
  transform: translateY(-2px);
  box-shadow: 0 16px 32px rgba(15, 23, 42, 0.08);
}

.journey-booking {
  border-color: #99F6E4;
  background: linear-gradient(155deg, #F0FDFA 0%, #FFFFFF 55%);
}

.journey-head {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.journey-icon {
  width: 48px;
  height: 48px;
  border-radius: 14px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  display: grid;
  place-items: center;
  flex-shrink: 0;
  box-shadow: 0 6px 14px rgba(13, 148, 136, 0.24);
}

.portal-icon {
  background: linear-gradient(135deg, #0284C7 0%, #0369A1 100%);
  box-shadow: 0 6px 14px rgba(2, 132, 199, 0.22);
}

.journey-tag {
  display: inline-flex;
  align-items: center;
  padding: 5px 12px;
  border-radius: 999px;
  background: #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
}

.portal-tag {
  background: #E0F2FE;
  color: #0369A1;
}

.journey-body {
  display: grid;
  gap: 10px;
  flex: 1;
}

.journey-body h2 {
  margin: 0;
  font-size: 21px;
  line-height: 1.3;
  font-weight: 800;
  color: #0F172A;
}

.journey-body p {
  margin: 0;
  font-size: 14.5px;
  line-height: 1.6;
  color: #475569;
}

.journey-benefits {
  list-style: none;
  margin: 4px 0 0;
  padding: 0;
  display: grid;
  gap: 9px;
}

.journey-benefits li {
  display: flex;
  align-items: flex-start;
  gap: 9px;
  font-size: 13.5px;
  line-height: 1.5;
  color: #334155;
  font-weight: 500;
}

.journey-benefits svg {
  color: #0D9488;
  flex-shrink: 0;
  margin-top: 2px;
}

.journey-portal .journey-benefits svg {
  color: #0284C7;
}

.journey-foot {
  padding-top: 6px;
}

.journey-cta {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  gap: 8px;
  min-height: 46px;
  padding: 0 22px;
  border-radius: 999px;
  background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
  color: #FFFFFF;
  font-size: 14px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.24);
  transition: transform 150ms ease, box-shadow 150ms ease, background-color 150ms ease;
}

.journey-cta:hover {
  transform: translateY(-1px);
  box-shadow: 0 10px 20px rgba(13, 148, 136, 0.3);
}

.journey-cta.secondary-cta {
  background: #FFFFFF;
  color: #0F766E;
  border: 1.5px solid #0D9488;
  box-shadow: none;
}

.journey-cta.secondary-cta:hover {
  background: #F0FDFA;
}

/* Trust & Payment Bands */
.trust-band,
.payment-band {
  padding: 30px 0;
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
  font-size: 13px;
  font-weight: 700;
  color: #64748B;
  text-transform: uppercase;
  letter-spacing: 0.06em;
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
  display: inline-flex;
  align-items: center;
  gap: 7px;
  padding: 8px 16px;
  border-radius: 999px;
  border: 1px solid #E2E8F0;
  background: #F8FAFC;
  color: #334155;
  font-size: 13.5px;
  font-weight: 600;
}

.trust-chips svg,
.payment-chips svg {
  color: #0D9488;
  flex-shrink: 0;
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
  gap: 8px;
}

.section-eyebrow {
  display: inline-block;
  color: #0D9488;
  font-size: 12px;
  font-weight: 700;
  letter-spacing: 0.08em;
  text-transform: uppercase;
}

.section-header-row h2,
.section-header-center h2 {
  margin: 4px 0 0;
  font-size: clamp(25px, 3.2vw, 34px);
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
  white-space: nowrap;
  transition: border-color 150ms ease, background-color 150ms ease;
}

.section-link:hover {
  border-color: #0D9488;
  background: #F0FDFA;
}

/* Skeleton Loader */
.skeleton-card {
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 18px;
  padding: 24px;
  display: grid;
  gap: 12px;
}

.skeleton-row,
.skeleton-foot {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
}

.skeleton-foot {
  padding-top: 12px;
  border-top: 1px solid #F1F5F9;
}

.skeleton-box {
  display: block;
  border-radius: 10px;
  background: linear-gradient(90deg, #F1F5F9 25%, #E2E8F0 50%, #F1F5F9 75%);
  background-size: 200% 100%;
  animation: shimmer 1.4s ease-in-out infinite;
}

.sk-icon { width: 46px; height: 46px; border-radius: 14px; }
.sk-avatar { width: 64px; height: 64px; border-radius: 18px; }
.sk-pill { width: 76px; height: 24px; border-radius: 999px; }
.sk-tag { width: 96px; height: 18px; border-radius: 999px; }
.sk-title { width: 82%; height: 22px; }
.sk-line { width: 100%; height: 14px; }
.sk-line.short { width: 68%; }
.sk-price { width: 96px; height: 22px; }
.sk-btn { width: 88px; height: 34px; border-radius: 999px; }

@keyframes shimmer {
  0% { background-position: 200% 0; }
  100% { background-position: -200% 0; }
}

/* Specialty / Service Cards */
.specialty-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 20px;
}

.specialty-card {
  display: grid;
  grid-template-rows: auto auto auto 1fr auto;
  gap: 10px;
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
  flex-shrink: 0;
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
  white-space: nowrap;
}

.specialty-category-tag {
  width: fit-content;
  padding: 3px 10px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
  color: #0F766E;
  font-size: 12px;
  font-weight: 700;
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
  display: -webkit-box;
  -webkit-line-clamp: 3;
  -webkit-box-orient: vertical;
  overflow: hidden;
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
  white-space: nowrap;
  flex-shrink: 0;
  font-variant-numeric: tabular-nums;
}

.specialty-links {
  display: inline-flex;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}

.detail-link {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  color: #475569;
  font-size: 13px;
  font-weight: 600;
  text-decoration: none;
  padding: 6px 8px;
  white-space: nowrap;
}

.detail-link:hover {
  color: #0F766E;
}

.quick-book-link {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 7px 14px;
  border-radius: 999px;
  background: #F0FDFA;
  border: 1px solid #99F6E4;
  color: #0F766E;
  font-size: 13px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 140ms ease, color 140ms ease, border-color 140ms ease;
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
  position: relative;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 24px;
}

.steps-grid::before {
  content: "";
  position: absolute;
  top: 48px;
  left: 16%;
  right: 16%;
  border-top: 2px dashed #5EEAD4;
  z-index: 0;
  pointer-events: none;
}

.step-card {
  position: relative;
  z-index: 1;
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
  font-variant-numeric: tabular-nums;
}

.step-icon {
  width: 42px;
  height: 42px;
  border-radius: 12px;
  background: #F0FDFA;
  border: 1px solid #CCFBF1;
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

.steps-cta-wrap {
  display: flex;
  justify-content: center;
  margin-top: 32px;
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
  border-radius: 20px;
  padding: 22px;
  display: flex;
  flex-direction: column;
  gap: 10px;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  transition: transform 160ms ease, box-shadow 160ms ease, border-color 160ms ease;
}

.doctor-card:hover {
  transform: translateY(-2px);
  border-color: #99F6E4;
  box-shadow: 0 12px 26px rgba(13, 148, 136, 0.1);
}

.doctor-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 10px;
}

.doctor-portrait-wrap {
  position: relative;
  width: 64px;
  height: 64px;
  flex-shrink: 0;
}

.doctor-avatar,
.doctor-avatar-img {
  width: 64px;
  height: 64px;
  border-radius: 18px;
  overflow: hidden;
  border: 2px solid #FFFFFF;
  box-shadow: 0 6px 16px rgba(13, 148, 136, 0.16);
}

.doctor-avatar-img {
  object-fit: cover;
  display: block;
}

.doctor-avatar {
  position: relative;
  display: grid;
  place-items: center;
  color: #FFFFFF;
  background: linear-gradient(135deg, #14B8A6 0%, #0F766E 100%);
}

.doctor-avatar.portrait-sky {
  background: linear-gradient(135deg, #0EA5E9 0%, #0F766E 100%);
}

.doctor-avatar.portrait-emerald {
  background: linear-gradient(135deg, #10B981 0%, #047857 100%);
}

.doctor-avatar.portrait-indigo {
  background: linear-gradient(135deg, #0D9488 0%, #0369A1 100%);
}

.doctor-avatar-halo {
  position: absolute;
  inset: 0;
  width: 100%;
  height: 100%;
}

.doctor-initials {
  position: relative;
  z-index: 1;
  font-size: 19px;
  font-weight: 800;
  letter-spacing: 0.02em;
}

.doctor-verified-badge {
  position: absolute;
  right: -4px;
  bottom: -4px;
  width: 24px;
  height: 24px;
  border-radius: 999px;
  background: #059669;
  color: #FFFFFF;
  border: 2px solid #FFFFFF;
  display: grid;
  place-items: center;
  box-shadow: 0 2px 6px rgba(5, 150, 105, 0.35);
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
  font-variant-numeric: tabular-nums;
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
  font-weight: 700;
  color: #0F766E;
}

.doctor-exp {
  margin: 0;
  font-size: 12.5px;
  color: #64748B;
  font-weight: 500;
}

.doctor-slot {
  display: inline-flex;
  align-items: center;
  gap: 7px;
  font-size: 12.5px;
  font-weight: 600;
  color: #334155;
  padding: 7px 10px;
  border-radius: 10px;
  background: #F8FAFC;
  border: 1px solid #E2E8F0;
  margin-top: auto;
}

.slot-live-dot {
  width: 7px;
  height: 7px;
  border-radius: 999px;
  background: #10B981;
  box-shadow: 0 0 0 3px rgba(16, 185, 129, 0.2);
  flex-shrink: 0;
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
  min-height: 40px;
  padding: 0 10px;
  border-radius: 999px;
  font-size: 12.5px;
  font-weight: 700;
  text-decoration: none;
  white-space: nowrap;
  transition: background-color 140ms ease, border-color 140ms ease, color 140ms ease;
}

.doctor-profile-btn {
  border: 1px solid #CBD5E1;
  background: #FFFFFF;
  color: #334155;
}

.doctor-profile-btn:hover {
  border-color: #0D9488;
  color: #0F766E;
  background: #F0FDFA;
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
  position: relative;
  background: #FFFFFF;
  border: 1px solid #E2E8F0;
  border-radius: 20px;
  padding: 26px;
  display: grid;
  gap: 14px;
  align-content: space-between;
  box-shadow: 0 4px 16px rgba(15, 23, 42, 0.04);
  overflow: hidden;
}

.testimonial-quote-mark {
  position: absolute;
  top: 18px;
  right: 18px;
  color: #CCFBF1;
  pointer-events: none;
}

.testimonial-top {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  position: relative;
  z-index: 1;
}

.stars-row {
  display: inline-flex;
  gap: 3px;
  color: #F59E0B;
}

.verified-visit-badge {
  display: inline-flex;
  align-items: center;
  gap: 4px;
  padding: 3px 9px;
  border-radius: 999px;
  background: #ECFDF5;
  border: 1px solid #A7F3D0;
  color: #047857;
  font-size: 11.5px;
  font-weight: 700;
}

.testimonial-card p {
  position: relative;
  z-index: 1;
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
  transition: border-color 150ms ease, box-shadow 150ms ease;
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

.faq-more-wrap {
  display: flex;
  justify-content: center;
  margin-top: 24px;
}

/* Deep Medical Teal CTA Banner */
.cta-teal-band {
  padding: 16px 0 64px;
}

.cta-teal-card {
  position: relative;
  overflow: hidden;
  background:
    radial-gradient(500px circle at 85% 15%, rgba(94, 234, 212, 0.22) 0%, transparent 65%),
    linear-gradient(135deg, #0F766E 0%, #0D9488 58%, #115E59 100%);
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

.cta-medical-deco {
  position: absolute;
  top: 0;
  right: 0;
  height: 100%;
  width: auto;
  pointer-events: none;
}

.cta-teal-copy {
  position: relative;
  z-index: 1;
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
  position: relative;
  z-index: 1;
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
  white-space: nowrap;
  transition: transform 150ms ease, background-color 150ms ease;
}

.btn-white-pill {
  background: #FFFFFF;
  color: #0F766E;
}

.btn-white-pill:hover {
  background: #F0FDFA;
  transform: translateY(-1px);
}

.btn-outline-white-pill {
  border: 1.5px solid rgba(255, 255, 255, 0.62);
  color: #FFFFFF;
  font-variant-numeric: tabular-nums;
}

.btn-outline-white-pill:hover {
  background: rgba(255, 255, 255, 0.12);
}

/* Mobile Sticky Bottom Bar (Desktop ẩn hoàn toàn) */
.mobile-sticky-bar {
  display: none;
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

  .steps-grid::before {
    display: none;
  }

  .doctor-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
  }

  .floating-rating-card {
    left: 16px;
    bottom: 16px;
  }
}

@media (max-width: 768px) {
  .container {
    width: calc(100% - 24px);
  }

  .hero-band {
    padding: 28px 0 36px;
  }

  .hero-actions {
    width: 100%;
  }

  .btn-primary-pill,
  .btn-secondary-pill {
    flex: 1 1 200px;
  }

  .hero-status-chip {
    top: 12px;
    right: 12px;
    padding: 6px 11px;
    font-size: 11.5px;
  }

  .hero-fallback-visual {
    min-height: 0;
    padding: 60px 20px 28px;
    gap: 10px;
  }

  .floating-rating-card {
    position: relative;
    left: auto;
    bottom: auto;
    margin: 12px 0 0;
    z-index: 2;
    padding: 12px 14px;
  }

  .metrics-grid {
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 10px;
  }

  .metric-item {
    border: 1px solid #E2E8F0;
    border-radius: 16px;
    background: #F8FAFC;
    padding: 12px;
    justify-content: flex-start;
    gap: 10px;
  }

  .metric-item:last-child {
    border-right: 1px solid #E2E8F0;
  }

  .metric-icon {
    width: 36px;
    height: 36px;
  }

  .journey-card {
    padding: 22px;
  }

  .specialty-grid,
  .steps-grid,
  .doctor-grid,
  .testimonial-grid {
    grid-template-columns: 1fr;
  }

  .mobile-sticky-bar {
    position: fixed;
    left: 0;
    right: 0;
    bottom: 0;
    z-index: 36;
    height: 64px;
    padding: 8px 12px;
    display: grid;
    grid-template-columns: auto 1fr;
    align-items: center;
    gap: 10px;
    background: rgba(255, 255, 255, 0.95);
    backdrop-filter: blur(14px);
    -webkit-backdrop-filter: blur(14px);
    border-top: 1px solid #E2E8F0;
    box-shadow: 0 -8px 24px rgba(15, 23, 42, 0.08);
  }

  .mobile-sticky-call {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 6px;
    min-height: 44px;
    padding: 0 14px;
    border: 1px solid #CBD5E1;
    border-radius: 999px;
    background: #FFFFFF;
    color: #0F766E;
    font-size: 13px;
    font-weight: 700;
    text-decoration: none;
    white-space: nowrap;
    font-variant-numeric: tabular-nums;
  }

  .mobile-sticky-book {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 7px;
    min-height: 44px;
    padding: 0 16px;
    border-radius: 999px;
    background: linear-gradient(135deg, #0D9488 0%, #0F766E 100%);
    color: #FFFFFF;
    font-size: 14px;
    font-weight: 700;
    text-decoration: none;
    white-space: nowrap;
    box-shadow: 0 6px 16px rgba(13, 148, 136, 0.25);
  }
}

@media (prefers-reduced-motion: reduce) {
  .pulse-dot,
  .skeleton-box {
    animation: none;
  }
}
</style>
