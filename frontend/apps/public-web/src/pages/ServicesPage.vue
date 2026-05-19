<script setup lang="ts">
import { mockTenant } from "@clinic-saas/shared-types";
import { StatusPill } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";

const services = [
  {
    id: "svc-001",
    title: "Kham tong quat",
    description: "Sang loc suc khoe dinh ky, do huyet ap, xet nghiem co ban va tu van phong benh.",
    duration: "30 phut",
    price: "350.000d"
  },
  {
    id: "svc-002",
    title: "Nha khoa - Lay cao rang",
    description: "Lay cao rang sieu am, danh bong men rang, kiem tra suc khoe rang mieng.",
    duration: "45 phut",
    price: "250.000d"
  },
  {
    id: "svc-003",
    title: "Tu van dinh duong",
    description: "Tu van che do an, lap thuc don theo tinh trang suc khoe va muc tieu ca nhan.",
    duration: "40 phut",
    price: "200.000d"
  },
  {
    id: "svc-004",
    title: "Tu van chuyen khoa tim mach",
    description: "Ket noi bac si chuyen khoa, do dien tim, sieu am tim va tu van dieu tri.",
    duration: "45 phut",
    price: "500.000d"
  },
  {
    id: "svc-005",
    title: "Vat ly tri lieu",
    description: "Phuc hoi chuc nang, tri lieu van dong, dien xung va cham soc sau phau thuat.",
    duration: "60 phut",
    price: "450.000d"
  },
  {
    id: "svc-006",
    title: "Xet nghiem mau",
    description: "Xet nghiem cong thuc mau, duong huyet, mo mau, chuc nang gan than.",
    duration: "15 phut",
    price: "180.000d"
  }
];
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
      <p class="section-tag">Dich vu</p>
      <h1>Danh muc dich vu phong kham</h1>
      <p class="header-desc">Chon dich vu phu hop va dat lich kham truc tuyen tai {{ mockTenant.clinicName }}.</p>
    </section>

    <section class="services-grid" aria-label="Danh sach dich vu">
      <article v-for="svc in services" :key="svc.id" class="service-card">
        <h2>{{ svc.title }}</h2>
        <p>{{ svc.description }}</p>
        <div class="card-footer">
          <div class="card-meta">
            <StatusPill :label="svc.duration" tone="info" />
            <StatusPill :label="svc.price" tone="success" />
          </div>
          <RouterLink :to="`/booking?service=${svc.id}`" class="booking-link">Dat lich</RouterLink>
        </div>
      </article>
    </section>
  </main>
</template>

<style scoped>
.services-public {
  min-height: 100vh;
  background: #f8fafc;
  color: #102a43;
}

.site-nav {
  display: flex;
  align-items: center;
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

.nav-links {
  display: flex;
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

.header-desc {
  margin: 10px 0 0;
  color: #486581;
  font-size: 15px;
  font-weight: 650;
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
  border-radius: 10px;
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
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 12px;
  flex-wrap: wrap;
}

.card-meta {
  display: flex;
  gap: 8px;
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
