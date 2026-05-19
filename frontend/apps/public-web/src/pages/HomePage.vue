<script setup lang="ts">
import { mockTenant } from "@clinic-saas/shared-types";
import { RouterLink } from "vue-router";
import { StatusPill } from "@clinic-saas/ui";

const services = [
  {
    title: "Khám tổng quát",
    description: "Sàng lọc sức khỏe định kỳ, tư vấn phòng bệnh và theo dõi hồ sơ sau khám."
  },
  {
    title: "Tư vấn chuyên khoa",
    description: "Kết nối bác sĩ phù hợp theo triệu chứng, lịch sử điều trị và nhu cầu hiện tại."
  },
  {
    title: "Xét nghiệm nhanh",
    description: "Quy trình lấy mẫu gọn, trả kết quả rõ ràng và nhắc lịch tái khám khi cần."
  }
];

const doctors = [
  { name: "BS. Nguyễn Thu Lan", role: "Nội tổng quát", schedule: "Thứ 2 - Thứ 6" },
  { name: "BS. Trần Minh Huy", role: "Tim mạch", schedule: "Thứ 3, Thứ 5" },
  { name: "CN. Lê Hoàng Mai", role: "Dinh dưỡng", schedule: "Thứ 4, Thứ 7" }
];

const stats = [
  { value: "24/7", label: "Đặt lịch online" },
  { value: "15+", label: "Dịch vụ nổi bật" },
  { value: "98%", label: "Lịch hẹn đúng giờ" }
];
</script>

<template>
  <main class="public-page">
    <section class="hero-section" aria-labelledby="public-home-title">
      <nav class="site-nav" aria-label="Website navigation">
        <strong>{{ mockTenant.clinicName }}</strong>
        <div>
          <RouterLink to="/services">Dịch vụ</RouterLink>
          <RouterLink to="/#doctors">Bác sĩ</RouterLink>
          <RouterLink to="/#contact">Liên hệ</RouterLink>
        </div>
      </nav>

      <div class="hero-content">
        <div class="hero-copy">
          <StatusPill label="Đang nhận lịch hôm nay" tone="success" />
          <h1 id="public-home-title">{{ mockTenant.displayName }}</h1>
          <p>
            Đặt lịch khám nhanh, theo dõi hồ sơ và nhận nhắc hẹn từ website chính thức của
            {{ mockTenant.clinicName }}.
          </p>
          <div class="hero-actions">
            <RouterLink to="/booking" class="button-link button-link-primary">Đặt lịch khám</RouterLink>
            <a class="button-link button-link-secondary" href="tel:19006688">Gọi phòng khám</a>
          </div>
          <span class="tenant-line">{{ mockTenant.defaultDomainName }} · {{ mockTenant.specialty }}</span>
        </div>

        <figure class="hero-media">
          <img
            src="https://images.unsplash.com/photo-1581056771107-24ca5f033842?auto=format&fit=crop&w=1200&q=80"
            alt="Bác sĩ tư vấn cho bệnh nhân tại phòng khám"
          />
        </figure>
      </div>
    </section>

    <section class="stats-band" aria-label="Chỉ số phòng khám">
      <article v-for="item in stats" :key="item.label">
        <strong>{{ item.value }}</strong>
        <span>{{ item.label }}</span>
      </article>
    </section>

    <section id="services" class="content-section" aria-labelledby="services-title">
      <div class="section-heading">
        <p>Dịch vụ</p>
        <h2 id="services-title">Chăm sóc theo từng nhu cầu</h2>
      </div>
      <div class="service-grid">
        <article v-for="service in services" :key="service.title" class="info-card">
          <h3>{{ service.title }}</h3>
          <p>{{ service.description }}</p>
        </article>
      </div>
    </section>

    <section id="doctors" class="content-section split-section" aria-labelledby="doctors-title">
      <div class="section-heading">
        <p>Đội ngũ</p>
        <h2 id="doctors-title">Bác sĩ đang tiếp nhận lịch</h2>
      </div>
      <div class="doctor-list">
        <article v-for="doctor in doctors" :key="doctor.name" class="doctor-row">
          <div>
            <strong>{{ doctor.name }}</strong>
            <span>{{ doctor.role }}</span>
          </div>
          <StatusPill :label="doctor.schedule" tone="info" />
        </article>
      </div>
    </section>

    <section id="contact" class="contact-band" aria-labelledby="contact-title">
      <div>
        <p>Liên hệ</p>
        <h2 id="contact-title">Sẵn sàng tiếp nhận lịch khám mới</h2>
        <span>08:00 - 20:00 hằng ngày · 1900 6688 · {{ mockTenant.contactEmail }}</span>
      </div>
      <RouterLink to="/booking" class="button-link button-link-primary">Đặt lịch ngay</RouterLink>
    </section>
  </main>
</template>

<style scoped>
.public-page {
  min-height: 100vh;
  background: #f8fafc;
  color: #102a43;
  font-family:
    Inter,
    ui-sans-serif,
    system-ui,
    sans-serif;
}

.hero-section {
  min-height: min(720px, 94vh);
  display: grid;
  grid-template-rows: auto minmax(0, 1fr);
  padding: 18px clamp(16px, 4vw, 56px) 34px;
  background: #ffffff;
}

.site-nav {
  height: 58px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 18px;
}

.site-nav strong {
  color: #102a43;
  font-size: 16px;
  font-weight: 900;
  overflow-wrap: anywhere;
}

.site-nav div {
  display: flex;
  flex-wrap: wrap;
  justify-content: flex-end;
  gap: 14px;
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

.hero-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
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
  box-shadow: var(--shadow-button, 0 1px 2px rgba(16, 42, 67, 0.08));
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
