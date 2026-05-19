<script setup lang="ts">
import { computed, onMounted, ref } from "vue";
import { mockTenant } from "@clinic-saas/shared-types";
import type { ClinicService } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";
import { publicWebsiteClient, type PublicWebsiteSource } from "../services/publicWebsiteClient";

const services = ref<ClinicService[]>([]);
const source = ref<PublicWebsiteSource>("mock");
const isLoading = ref(true);
const loadError = ref("");

const sourceLabel = computed(() => (source.value === "api" ? "API-backed" : "Mock fallback"));
const sourceTone = computed(() => (source.value === "api" ? "success" : "info"));

function formatPrice(service: ClinicService) {
  return new Intl.NumberFormat("vi-VN").format(service.price) + service.currency.replace("VND", "d");
}

onMounted(async () => {
  try {
    const result = await publicWebsiteClient.listServices();
    services.value = result.items.filter((service) => service.status === "active");
    source.value = result.source;
  } catch (error) {
    loadError.value = error instanceof Error ? error.message : "Khong tai duoc danh sach dich vu.";
  } finally {
    isLoading.value = false;
  }
});
</script>

<template>
  <main class="services-public">
    <nav class="site-nav" aria-label="Website navigation">
      <RouterLink to="/" class="nav-brand">{{ mockTenant.clinicName }}</RouterLink>
      <div class="nav-links">
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/booking">Dat lich</RouterLink>
        <RouterLink to="/">Trang chu</RouterLink>
      </div>
    </nav>

    <section class="page-header">
      <div class="header-meta">
        <p class="section-tag">Dich vu</p>
        <StatusPill :label="sourceLabel" :tone="sourceTone" />
      </div>
      <h1>Danh muc dich vu phong kham</h1>
      <p class="header-desc">Chon dich vu phu hop va dat lich kham truc tuyen tai {{ mockTenant.clinicName }}.</p>
      <p v-if="isLoading" class="load-state">Dang tai danh sach dich vu...</p>
      <p v-if="loadError" class="load-state error-state">{{ loadError }}</p>
    </section>

    <section class="services-grid" aria-label="Danh sach dich vu">
      <article v-for="svc in services" :key="svc.id" class="service-card">
        <h2>{{ svc.name }}</h2>
        <p>{{ svc.description }}</p>
        <div class="card-footer">
          <div class="card-meta">
            <StatusPill :label="`${svc.duration} phut`" tone="info" />
            <StatusPill :label="formatPrice(svc)" tone="success" />
          </div>
          <RouterLink :to="`/booking?service=${svc.id}`" class="booking-link">Dat lich</RouterLink>
        </div>
      </article>
      <p v-if="!isLoading && services.length === 0" class="empty-state">
        Chua co dich vu cong khai cho tenant nay.
      </p>
    </section>
  </main>
</template>

<style scoped>
.services-public {
  min-height: 100vh;
  background: #f8fafc;
  color: #102a43;
}

.site-nav,
.nav-links,
.header-meta,
.card-footer,
.card-meta {
  display: flex;
  align-items: center;
}

.site-nav {
  justify-content: space-between;
  gap: 18px;
  padding: 18px clamp(16px, 4vw, 56px);
  background: #ffffff;
  border-bottom: 1px solid #d9e2ec;
}

.nav-brand {
  font-size: 16px;
  font-weight: 900;
  color: #102a43;
  text-decoration: none;
}

.nav-links,
.header-meta,
.card-meta {
  gap: 14px;
}

.nav-links a {
  color: #486581;
  font-size: 13px;
  font-weight: 800;
  text-decoration: none;
}

.nav-links a.router-link-active {
  color: #0e7c86;
}

.page-header {
  padding: 48px clamp(16px, 4vw, 56px) 24px;
}

.section-tag {
  margin: 0;
  color: #0e7c86;
  font-size: 12px;
  font-weight: 900;
  text-transform: uppercase;
}

.page-header h1 {
  margin: 8px 0 0;
  font-size: 32px;
  line-height: 40px;
  color: #102a43;
}

.header-desc,
.load-state {
  margin: 10px 0 0;
  color: #486581;
  font-size: 15px;
  font-weight: 650;
}

.error-state {
  color: #b42318;
}

.empty-state {
  margin: 0;
  color: #627d98;
  font-size: 13px;
  font-weight: 750;
}

.services-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 16px;
  padding: 0 clamp(16px, 4vw, 56px) 56px;
}

.service-card {
  display: grid;
  gap: 12px;
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  padding: 20px;
  background: #ffffff;
}

.service-card h2 {
  margin: 0;
  font-size: 18px;
  color: #102a43;
}

.service-card p {
  margin: 0;
  font-size: 13px;
  color: #627d98;
  line-height: 1.5;
}

.card-footer {
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.booking-link {
  min-height: 40px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  border-radius: var(--radius-button, 14px);
  padding: 0 18px;
  background: var(--color-brand-primary, #0e7c86);
  color: #ffffff;
  font-size: 13px;
  font-weight: 800;
  line-height: 18px;
  text-decoration: none;
}

@media (max-width: 640px) {
  .services-grid {
    grid-template-columns: 1fr;
  }

  .nav-links {
    display: none;
  }
}
</style>
