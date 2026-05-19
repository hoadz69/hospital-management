<script setup lang="ts">
import { ref, computed } from "vue";
import { useRoute } from "vue-router";
import { mockTenant } from "@clinic-saas/shared-types";
import { AppButton, StatusPill, StatePanel } from "@clinic-saas/ui";
import { RouterLink } from "vue-router";

const route = useRoute();

const services = [
  { id: "svc-001", name: "Kham tong quat", duration: 30 },
  { id: "svc-002", name: "Nha khoa - Lay cao rang", duration: 45 },
  { id: "svc-003", name: "Tu van dinh duong", duration: 40 },
  { id: "svc-004", name: "Tu van chuyen khoa tim mach", duration: 45 },
  { id: "svc-005", name: "Vat ly tri lieu", duration: 60 },
  { id: "svc-006", name: "Xet nghiem mau", duration: 15 }
];

const doctors = [
  { id: "staff-001", name: "BS. Nguyen Thanh Lan", specialty: "Noi tong quat" },
  { id: "staff-002", name: "BS. Tran Quoc Huy", specialty: "Tim mach" },
  { id: "staff-003", name: "CN. Le Thi Mai", specialty: "Dinh duong" }
];

const timeSlots = [
  "08:00", "08:30", "09:00", "09:30", "10:00", "10:30",
  "11:00", "14:00", "14:30", "15:00", "15:30", "16:00"
];

const routeService = Array.isArray(route.query.service) ? route.query.service[0] : route.query.service;
const initialService = services.some((service) => service.id === routeService) ? routeService : "";

const step = ref(1);
const selectedService = ref(initialService);
const selectedDoctor = ref("");
const selectedDate = ref("");
const selectedTime = ref("");
const patientName = ref("");
const patientPhone = ref("");
const patientNote = ref("");
const submitted = ref(false);

const canProceedStep1 = computed(() => services.some((service) => service.id === selectedService.value) && selectedDoctor.value);
const canProceedStep2 = computed(() => selectedDate.value && selectedTime.value);
const canSubmit = computed(() => patientName.value.trim() && patientPhone.value.trim());

function nextStep() {
  if (step.value < 3) step.value++;
}

function prevStep() {
  if (step.value > 1) step.value--;
}

function submitBooking() {
  submitted.value = true;
}

function resetBooking() {
  step.value = 1;
  selectedService.value = "";
  selectedDoctor.value = "";
  selectedDate.value = "";
  selectedTime.value = "";
  patientName.value = "";
  patientPhone.value = "";
  patientNote.value = "";
  submitted.value = false;
}
</script>

<template>
  <main class="booking-public">
    <nav class="site-nav" aria-label="Website navigation">
      <RouterLink to="/" class="nav-brand">{{ mockTenant.clinicName }}</RouterLink>
      <div class="nav-links">
        <RouterLink to="/services">Dich vu</RouterLink>
        <RouterLink to="/booking">Dat lich</RouterLink>
        <RouterLink to="/">Trang chu</RouterLink>
      </div>
    </nav>

    <section class="booking-container">
      <div class="page-header">
        <p class="section-tag">Dat lich kham</p>
        <h1>Dat lich hen tai {{ mockTenant.clinicName }}</h1>
        <p class="header-desc">Chon dich vu, bac si va thoi gian phu hop. Xac nhan chi mat vai phut.</p>
      </div>

      <div v-if="submitted" class="success-panel">
        <StatePanel title="Yeu cau dat lich da duoc ghi nhan" description="Day la booking mock-first; phong kham se chi xac nhan that khi backend Booking API duoc wire." tone="info" />
        <div class="success-summary">
          <p><strong>Dich vu:</strong> {{ services.find(s => s.id === selectedService)?.name }}</p>
          <p><strong>Bac si:</strong> {{ doctors.find(d => d.id === selectedDoctor)?.name }}</p>
          <p><strong>Ngay:</strong> {{ selectedDate }}</p>
          <p><strong>Gio:</strong> {{ selectedTime }}</p>
          <p><strong>Benh nhan:</strong> {{ patientName }} - {{ patientPhone }}</p>
        </div>
        <AppButton label="Dat lich moi" @click="resetBooking" />
      </div>

      <div v-else class="booking-form">
        <div class="steps-indicator" aria-label="Buoc hien tai">
          <span :class="{ active: step >= 1 }">1. Dich vu</span>
          <span :class="{ active: step >= 2 }">2. Thoi gian</span>
          <span :class="{ active: step >= 3 }">3. Thong tin</span>
        </div>

        <div v-if="step === 1" class="step-content">
          <h2>Chon dich vu va bac si</h2>
          <label class="field-label">Dich vu</label>
          <select v-model="selectedService" class="form-select" aria-label="Chon dich vu">
            <option value="" disabled>-- Chon dich vu --</option>
            <option v-for="svc in services" :key="svc.id" :value="svc.id">
              {{ svc.name }} ({{ svc.duration }} phut)
            </option>
          </select>

          <label class="field-label">Bac si</label>
          <select v-model="selectedDoctor" class="form-select" aria-label="Chon bac si">
            <option value="" disabled>-- Chon bac si --</option>
            <option v-for="doc in doctors" :key="doc.id" :value="doc.id">
              {{ doc.name }} - {{ doc.specialty }}
            </option>
          </select>

          <div class="step-actions">
            <AppButton label="Tiep tuc" :disabled="!canProceedStep1" @click="nextStep" />
          </div>
        </div>

        <div v-if="step === 2" class="step-content">
          <h2>Chon ngay va gio</h2>
          <label class="field-label">Ngay kham</label>
          <input v-model="selectedDate" type="date" class="form-input" aria-label="Chon ngay kham" />

          <label class="field-label">Gio kham</label>
          <div class="time-grid">
            <button
              v-for="slot in timeSlots"
              :key="slot"
              type="button"
              class="time-slot"
              :class="{ selected: selectedTime === slot }"
              @click="selectedTime = slot"
            >
              {{ slot }}
            </button>
          </div>

          <div class="step-actions">
            <AppButton label="Quay lai" @click="prevStep" />
            <AppButton label="Tiep tuc" :disabled="!canProceedStep2" @click="nextStep" />
          </div>
        </div>

        <div v-if="step === 3" class="step-content">
          <h2>Thong tin benh nhan</h2>
          <label class="field-label">Ho va ten</label>
          <input v-model="patientName" type="text" class="form-input" placeholder="Nhap ho ten" aria-label="Ho va ten" />

          <label class="field-label">So dien thoai</label>
          <input v-model="patientPhone" type="tel" class="form-input" placeholder="0901234567" aria-label="So dien thoai" />

          <label class="field-label">Ghi chu (tuy chon)</label>
          <textarea v-model="patientNote" class="form-textarea" placeholder="Trieu chung, yeu cau dac biet..." aria-label="Ghi chu"></textarea>

          <div class="step-actions">
            <AppButton label="Quay lai" @click="prevStep" />
            <AppButton label="Xac nhan dat lich" :disabled="!canSubmit" @click="submitBooking" />
          </div>
        </div>
      </div>
    </section>
  </main>
</template>

<style scoped>
.booking-public {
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

.booking-container {
  max-width: 680px;
  margin: 0 auto;
  padding: 48px clamp(16px, 4vw, 56px) 56px;
}

.page-header {
  margin-bottom: 32px;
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
  font-size: 28px;
  line-height: 36px;
  color: #102a43;
}

.header-desc {
  margin: 10px 0 0;
  color: #486581;
  font-size: 14px;
  font-weight: 650;
}

.steps-indicator {
  display: flex;
  gap: 16px;
  margin-bottom: 24px;
}

.steps-indicator span {
  font-size: 12px;
  font-weight: 800;
  color: #9fb3c8;
  padding: 6px 12px;
  border-radius: 6px;
  background: #f0f4f8;
}

.steps-indicator span.active {
  color: #0e7c86;
  background: #e6fffa;
}

.step-content {
  display: grid;
  gap: 16px;
}

.step-content h2 {
  margin: 0;
  font-size: 18px;
  color: #102a43;
}

.field-label {
  font-size: 12px;
  font-weight: 800;
  color: #486581;
  text-transform: uppercase;
}

.form-select,
.form-input,
.form-textarea {
  width: 100%;
  min-height: 42px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  padding: 0 12px;
  font-size: 14px;
  color: #102a43;
  background: #ffffff;
}

.form-textarea {
  min-height: 80px;
  padding: 12px;
  resize: vertical;
}

.form-select:focus,
.form-input:focus,
.form-textarea:focus {
  outline: 2px solid #0e7c86;
  outline-offset: -1px;
}

.time-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(80px, 1fr));
  gap: 8px;
}

.time-slot {
  min-height: 38px;
  border: 1px solid #bcccdc;
  border-radius: 8px;
  background: #ffffff;
  color: #102a43;
  font-size: 13px;
  font-weight: 700;
  cursor: pointer;
}

.time-slot:hover {
  border-color: #0e7c86;
}

.time-slot.selected {
  background: #0e7c86;
  color: #ffffff;
  border-color: #0e7c86;
}

.step-actions {
  display: flex;
  gap: 10px;
  margin-top: 8px;
}

.success-panel {
  display: grid;
  gap: 20px;
}

.success-summary {
  display: grid;
  gap: 6px;
  border: 1px solid #d9e2ec;
  border-radius: 8px;
  padding: 16px;
  background: #ffffff;
}

.success-summary p {
  margin: 0;
  font-size: 13px;
  color: #486581;
}

.success-summary strong {
  color: #102a43;
}

@media (max-width: 640px) {
  .nav-links {
    display: none;
  }

  .time-grid {
    grid-template-columns: repeat(3, 1fr);
  }
}
</style>
