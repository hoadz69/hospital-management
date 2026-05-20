<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService, StaffMember } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";
import type { PublicWebsiteSnapshot } from "../services/publicWebsiteMock";

const snapshot = ref<PublicWebsiteSnapshot | null>(null);
const services = ref<ClinicService[]>([]);
const staff = ref<StaffMember[]>([]);
const websiteSource = ref<PublicWebsiteSource>("mock");
const servicesSource = ref<PublicWebsiteSource>("mock");
const staffSource = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");

const heroSlide = computed(() => snapshot.value?.sliders.find((slider) => slider.isEnabled) ?? snapshot.value?.sliders[0]);
const settings = computed(() => snapshot.value?.settings);
const brandName = computed(() => settings.value?.seoMeta.title || mockTenant.clinicName);
const heroTitle = computed(() => heroSlide.value?.title || brandName.value);
const heroDescription = computed(
  () => heroSlide.value?.subtitle || settings.value?.seoMeta.description || `Website chinh thuc cua ${brandName.value}.`
);
const heroImageUrl = computed(
  () => heroSlide.value?.imageUrl || "https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80"
);
const contactPhone = computed(() => settings.value?.contactInfo.phone || "1900 6688");
const contactEmail = computed(() => settings.value?.contactInfo.email || mockTenant.contactEmail);
const publicDomain = computed(() => settings.value?.customDomain || mockTenant.defaultDomainName);
const visibleServices = computed(() => services.value.filter((service) => service.status === "active").slice(0, 3));
const visibleStaff = computed(() => staff.value.filter((member) => member.status === "active").slice(0, 3));
const sourceLabel = computed(() =>
  websiteSource.value === "api" && servicesSource.value === "api" && staffSource.value === "api"
    ? "API-backed"
    : "Mock fallback"
);
const sourceTone = computed(() => (sourceLabel.value === "API-backed" ? "success" : "info"));
const stats = computed(() => [
  { value: "24/7", label: "Dat lich online" },
  { value: `${services.value.length || 3}+`, label: "Dich vu noi bat" },
  { value: `${staff.value.length || 2}+`, label: "Nhan su tiep nhan" }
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
</script>

<template>
  <main class="public-page">
    <section class="hero-section" aria-labelledby="public-home-title">
      <nav class="site-nav" aria-label="Website navigation">
        <strong>{{ brandName }}</strong>
        <div>
          <RouterLink to="/services">Dich vu</RouterLink>
          <RouterLink to="/doctors">Bac si</RouterLink>
          <RouterLink to="/#contact">Lien he</RouterLink>
        </div>
      </nav>

      <div class="hero-content">
        <div class="hero-copy">
          <div class="status-row">
            <StatusPill label="Dang nhan lich hom nay" tone="success" />
            <StatusPill :label="sourceLabel" :tone="sourceTone" />
          </div>
          <p v-if="isLoading" class="load-state">Dang tai du lieu website...</p>
          <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
          <h1 id="public-home-title">{{ heroTitle }}</h1>
          <p>{{ heroDescription }}</p>
          <div class="hero-actions">
            <RouterLink to="/booking" class="button-link button-link-primary">Dat lich kham</RouterLink>
            <a class="button-link button-link-secondary" :href="`tel:${contactPhone}`">Goi phong kham</a>
          </div>
          <span class="tenant-line">{{ publicDomain }} · {{ mockTenant.specialty }}</span>
        </div>

        <figure class="hero-media">
          <img :src="heroImageUrl" alt="Bac si tu van cho benh nhan tai phong kham" />
        </figure>
      </div>
    </section>

    <section class="stats-band" aria-label="Chi so phong kham">
      <article v-for="item in stats" :key="item.label">
        <strong>{{ item.value }}</strong>
        <span>{{ item.label }}</span>
      </article>
    </section>

    <section id="services" class="content-section" aria-labelledby="services-title">
      <div class="section-heading">
        <p>Dich vu</p>
        <h2 id="services-title">Cham soc theo tung nhu cau</h2>
      </div>
      <div class="service-grid">
        <article v-for="service in visibleServices" :key="service.id" class="info-card">
          <h3>{{ service.name }}</h3>
          <p>{{ service.description }}</p>
        </article>
      </div>
      <p v-if="!isLoading && visibleServices.length === 0" class="empty-state">
        Chua co dich vu cong khai cho tenant nay.
      </p>
    </section>

    <section id="doctors" class="content-section split-section" aria-labelledby="doctors-title">
      <div class="section-heading">
        <p>Doi ngu</p>
        <h2 id="doctors-title">Bac si dang tiep nhan lich</h2>
      </div>
      <div class="doctor-list">
        <article v-for="doctor in visibleStaff" :key="doctor.id" class="doctor-row">
          <div>
            <strong>{{ doctor.fullName }}</strong>
            <span>{{ doctor.specialization }}</span>
          </div>
          <StatusPill label="Dang nhan lich" tone="info" />
        </article>
        <p v-if="!isLoading && visibleStaff.length === 0" class="empty-state">
          Chua co nhan su cong khai cho tenant nay.
        </p>
      </div>
      <RouterLink to="/doctors" class="inline-route-link">Xem tat ca bac si</RouterLink>
    </section>

    <section id="contact" class="contact-band" aria-labelledby="contact-title">
      <div>
        <p>Lien he</p>
        <h2 id="contact-title">San sang tiep nhan lich kham moi</h2>
        <span>08:00 - 20:00 hang ngay · {{ contactPhone }} · {{ contactEmail }}</span>
      </div>
      <RouterLink to="/booking" class="button-link button-link-primary">Dat lich ngay</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.public-page {
  min-height: 100vh;
  background: #f8fafc;
  color: #102a43;
  font-family: Inter, ui-sans-serif, system-ui, sans-serif;
}

.hero-section {
  min-height: min(720px, 94vh);
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
  padding: 18px clamp(16px, 4vw, 56px) 34px;
  background: #ffffff;
}

.site-nav,
.site-nav div,
.status-row,
.hero-actions {
  display: flex;
  align-items: center;
}

.site-nav {
  height: 58px;
  justify-content: space-between;
  gap: 18px;
}

.site-nav strong {
  color: #102a43;
  font-size: 16px;
  font-weight: 900;
  overflow-wrap: anywhere;
}

.site-nav div,
.status-row,
.hero-actions {
  flex-wrap: wrap;
  gap: 12px;
}

.site-nav a {
  color: #486581;
  font-size: 13px;
  font-weight: 800;
}

.hero-content {
  min-height: 0;
  display: grid;
  grid-template-columns: minmax(0, 0.92fr) minmax(360px, 1.08fr);
  align-items: center;
  gap: clamp(24px, 4vw, 56px);
}

.hero-copy {
  display: grid;
  justify-items: start;
  gap: 18px;
}

.hero-copy h1,
.hero-copy p,
.tenant-line,
.section-heading p,
.section-heading h2,
.info-card h3,
.info-card p,
.doctor-row strong,
.doctor-row span,
.contact-band p,
.contact-band h2,
.contact-band span,
.stats-band strong,
.stats-band span {
  margin: 0;
}

.hero-copy h1 {
  max-width: 720px;
  color: #102a43;
  font-size: clamp(40px, 6vw, 76px);
  line-height: 0.98;
  letter-spacing: 0;
}

.hero-copy p {
  max-width: 620px;
  color: #486581;
  font-size: 18px;
  font-weight: 650;
  line-height: 30px;
}

.load-state {
  font-size: 13px;
  font-weight: 800;
}

.error-state {
  color: #b42318;
}

.empty-state {
  margin: 12px 0 0;
  color: #627d98;
  font-size: 13px;
  font-weight: 750;
}

.button-link {
  box-sizing: border-box;
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border: 1px solid transparent;
  border-radius: var(--radius-button, 14px);
  padding: 0 18px;
  color: #ffffff;
  font-size: 13px;
  font-weight: 800;
  line-height: 18px;
  text-decoration: none;
}

.button-link-primary {
  background: var(--color-brand-primary, #0e7c86);
}

.button-link-secondary {
  border-color: var(--color-border-subtle, #d8d2c5);
  background: var(--color-surface-elevated, #fffdf8);
  color: var(--color-text-primary, #102a43);
}

.tenant-line {
  color: #627d98;
  font-size: 13px;
  font-weight: 800;
  overflow-wrap: anywhere;
}

.hero-media {
  min-width: 0;
  margin: 0;
  aspect-ratio: 4 / 3;
  overflow: hidden;
  border-radius: 8px;
  background: #d9e2ec;
}

.hero-media img {
  width: 100%;
  height: 100%;
  display: block;
  object-fit: cover;
}

.stats-band {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 1px;
  border-top: 1px solid #d9e2ec;
  border-bottom: 1px solid #d9e2ec;
  background: #d9e2ec;
}

.stats-band article {
  min-height: 112px;
  display: grid;
  align-content: center;
  justify-items: center;
  gap: 8px;
  padding: 18px;
  background: #ffffff;
}

.stats-band strong {
  color: #0e7c86;
  font-size: 30px;
  line-height: 36px;
}

.stats-band span,
.info-card p,
.doctor-row span,
.contact-band span {
  color: #627d98;
  font-size: 13px;
  font-weight: 750;
  line-height: 20px;
}

.content-section {
  padding: 56px clamp(16px, 4vw, 56px);
}

.section-heading {
  display: grid;
  gap: 8px;
  margin-bottom: 20px;
}

.section-heading p,
.contact-band p {
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.section-heading h2,
.contact-band h2 {
  color: #102a43;
  font-size: 30px;
  line-height: 38px;
}

.service-grid {
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  gap: 14px;
}

.info-card {
  min-height: 176px;
  display: grid;
  align-content: start;
  gap: 12px;
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  padding: 18px;
  background: #ffffff;
}

.info-card h3 {
  color: #102a43;
  font-size: 19px;
  line-height: 25px;
}

.split-section {
  display: grid;
  grid-template-columns: minmax(0, 0.7fr) minmax(360px, 1fr);
  gap: 24px;
  background: #ffffff;
}

.doctor-list {
  display: grid;
  gap: 10px;
}

.inline-route-link {
  width: fit-content;
  display: inline-flex;
  align-items: center;
  color: var(--color-brand-primary);
  font-size: 13px;
  font-weight: 850;
  text-decoration: none;
}

.doctor-row {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 12px;
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  padding: 14px;
  background: #f8fafc;
}

.doctor-row strong {
  display: block;
  color: #102a43;
  font-size: 15px;
  font-weight: 900;
}

.contact-band {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  align-items: center;
  gap: 18px;
  margin: 0 clamp(16px, 4vw, 56px) 42px;
  border: 1px solid #0e7c86;
  border-radius: 8px;
  padding: 22px;
  background: #ecfeff;
}

.contact-band span {
  display: block;
  margin-top: 8px;
  overflow-wrap: anywhere;
}

@media (max-width: 980px) {
  .hero-section {
    min-height: auto;
  }

  .hero-content,
  .split-section {
    grid-template-columns: 1fr;
  }

  .hero-media {
    max-height: 420px;
  }

  .service-grid {
    grid-template-columns: 1fr;
  }
}

@media (max-width: 680px) {
  .site-nav {
    height: auto;
    align-items: flex-start;
    padding: 8px 0 22px;
  }

  .site-nav div {
    display: none;
  }

  .hero-copy h1 {
    font-size: 40px;
    line-height: 44px;
  }

  .hero-actions,
  .hero-actions .button-link,
  .contact-band .button-link {
    width: 100%;
  }

  .stats-band {
    grid-template-columns: 1fr;
  }

  .doctor-row,
  .contact-band {
    grid-template-columns: 1fr;
    justify-items: start;
  }
}
</style>
