<script setup lang="ts">
import { computed, useId } from "vue";

export type MedicalEditorialArtworkVariant =
  | "clinic-ecosystem"
  | "cardiology"
  | "endocrine"
  | "nutrition"
  | "maternity"
  | "mental"
  | "checkup"
  | "map-location"
  | "status-404"
  | "status-500"
  | "status-503"
  | "status-suspended";

const props = withDefaults(
  defineProps<{
    variant: MedicalEditorialArtworkVariant;
    compact?: boolean;
  }>(),
  {
    compact: false
  }
);

const uid = useId().replace(/[^a-zA-Z0-9_-]/g, "");

const isStatusVariant = computed(() => props.variant.startsWith("status-"));

const viewBox = computed(() => {
  if (props.variant === "map-location") return "0 0 560 320";
  if (isStatusVariant.value) return "0 0 320 180";
  if (props.compact) return "0 0 420 200";
  return "0 0 480 280";
});

const preserveAspect = computed(() =>
  isStatusVariant.value ? "xMidYMid meet" : "xMidYMid slice"
);
</script>

<template>
  <div
    class="medical-artwork"
    :class="[`variant-${variant}`, { 'is-compact': compact, 'is-status': isStatusVariant }]"
    aria-hidden="true"
  >
    <svg
      class="medical-artwork-svg"
      :viewBox="viewBox"
      :preserveAspectRatio="preserveAspect"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
    >
      <defs>
        <linearGradient :id="`tealBg-${uid}`" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stop-color="#F0FDFA" />
          <stop offset="55%" stop-color="#CCFBF1" />
          <stop offset="100%" stop-color="#EFF8FF" />
        </linearGradient>
        <linearGradient :id="`deepTeal-${uid}`" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stop-color="#0D9488" />
          <stop offset="100%" stop-color="#0F766E" />
        </linearGradient>
        <linearGradient :id="`darkSlate-${uid}`" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stop-color="#0F172A" />
          <stop offset="100%" stop-color="#134E4A" />
        </linearGradient>
        <linearGradient :id="`softMint-${uid}`" x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stop-color="#14B8A6" stop-opacity="0.28" />
          <stop offset="100%" stop-color="#0D9488" stop-opacity="0.02" />
        </linearGradient>
        <linearGradient :id="`warmMint-${uid}`" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stop-color="#ECFDF5" />
          <stop offset="100%" stop-color="#E0F2FE" />
        </linearGradient>
      </defs>

      <!-- 1. CLINIC ECOSYSTEM (About Hero) -->
      <template v-if="variant === 'clinic-ecosystem'">
        <rect width="480" height="280" :fill="`url(#tealBg-${uid})`" />
        <circle cx="412" cy="48" r="88" fill="#14B8A6" fill-opacity="0.14" />
        <circle cx="56" cy="242" r="76" fill="#0D9488" fill-opacity="0.12" />

        <!-- Lưới tọa độ y khoa mảnh -->
        <g stroke="#0D9488" stroke-opacity="0.08" stroke-width="1">
          <line x1="0" y1="70" x2="480" y2="70" />
          <line x1="0" y1="140" x2="480" y2="140" />
          <line x1="0" y1="210" x2="480" y2="210" />
          <line x1="120" y1="0" x2="120" y2="280" />
          <line x1="240" y1="0" x2="240" y2="280" />
          <line x1="360" y1="0" x2="360" y2="280" />
        </g>

        <!-- Tòa nhà phòng khám hiện đại -->
        <rect x="132" y="64" width="216" height="168" rx="18" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="1.5" />
        <rect x="132" y="64" width="216" height="44" rx="18" :fill="`url(#deepTeal-${uid})`" />
        <rect x="132" y="92" width="216" height="16" :fill="`url(#deepTeal-${uid})`" />

        <!-- Biểu tượng chữ thập y khoa trên mái -->
        <circle cx="240" cy="64" r="22" fill="#FFFFFF" stroke="#0D9488" stroke-width="2.5" />
        <rect x="236" y="53" width="8" height="22" rx="3" fill="#0D9488" />
        <rect x="229" y="60" width="22" height="8" rx="3" fill="#0D9488" />

        <!-- Các phòng khám & cửa kính -->
        <rect x="154" y="124" width="44" height="32" rx="8" fill="#F0FDFA" stroke="#99F6E4" stroke-width="1.4" />
        <rect x="218" y="124" width="44" height="32" rx="8" fill="#F0FDFA" stroke="#99F6E4" stroke-width="1.4" />
        <rect x="282" y="124" width="44" height="32" rx="8" fill="#F0FDFA" stroke="#99F6E4" stroke-width="1.4" />

        <!-- Cổng tiếp đón trung tâm -->
        <rect x="210" y="172" width="60" height="60" rx="10" fill="#EFF8FF" stroke="#0D9488" stroke-width="1.5" />
        <line x1="240" y1="172" x2="240" y2="232" stroke="#0D9488" stroke-width="1.4" stroke-opacity="0.55" />
        <rect x="154" y="172" width="40" height="38" rx="8" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.4" />
        <rect x="286" y="172" width="40" height="38" rx="8" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.4" />

        <!-- Thẻ nổi bên trái: Sổ khám bệnh điện tử -->
        <rect x="26" y="88" width="128" height="86" rx="14" fill="#FFFFFF" stroke="#99F6E4" stroke-width="1.5" />
        <circle cx="48" cy="112" r="10" fill="#CCFBF1" />
        <path d="M44 112L47 115L53 108.5" stroke="#0F766E" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" />
        <rect x="66" y="105" width="72" height="6" rx="3" fill="#0F172A" fill-opacity="0.82" />
        <rect x="66" y="116" width="52" height="5" rx="2.5" fill="#64748B" fill-opacity="0.55" />
        <path
          d="M38 152H62L69 138L77 160L84 146L91 152H140"
          stroke="#0D9488"
          stroke-width="2.4"
          stroke-linecap="round"
          stroke-linejoin="round"
        />

        <!-- Thẻ nổi bên phải: Đặt lịch 60 giây -->
        <rect x="330" y="130" width="126" height="84" rx="14" :fill="`url(#darkSlate-${uid})`" />
        <rect x="344" y="144" width="56" height="14" rx="7" fill="#14B8A6" fill-opacity="0.25" />
        <rect x="352" y="149" width="40" height="4" rx="2" fill="#5EEAD4" />
        <rect x="344" y="168" width="96" height="7" rx="3.5" fill="#FFFFFF" fill-opacity="0.9" />
        <rect x="344" y="181" width="72" height="5" rx="2.5" fill="#94A3B8" />
        <rect x="344" y="194" width="44" height="10" rx="5" fill="#0D9488" />
        <rect x="394" y="194" width="46" height="10" rx="5" fill="#1E293B" stroke="#334155" stroke-width="1" />

        <!-- Đường nền sạch -->
        <line x1="70" y1="232" x2="410" y2="232" stroke="#0F766E" stroke-width="2" stroke-opacity="0.28" stroke-linecap="round" />
      </template>

      <!-- 2. CARDIOLOGY (Tim mạch) -->
      <template v-else-if="variant === 'cardiology'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#darkSlate-${uid})`" />
        <circle :cx="compact ? 350 : 395" :cy="compact ? 45 : 64" r="96" fill="#14B8A6" fill-opacity="0.16" />
        <circle :cx="compact ? 70 : 88" :cy="compact ? 170 : 230" r="82" fill="#0D9488" fill-opacity="0.2" />

        <!-- Lưới điện tâm đồ ECG -->
        <g stroke="#5EEAD4" stroke-opacity="0.12" stroke-width="1">
          <line x1="0" :y1="compact ? 50 : 70" :x2="compact ? 420 : 480" :y2="compact ? 50 : 70" />
          <line x1="0" :y1="compact ? 100 : 140" :x2="compact ? 420 : 480" :y2="compact ? 100 : 140" />
          <line x1="0" :y1="compact ? 150 : 210" :x2="compact ? 420 : 480" :y2="compact ? 150 : 210" />
          <line x1="90" y1="0" x2="90" :y2="compact ? 200 : 280" />
          <line x1="180" y1="0" x2="180" :y2="compact ? 200 : 280" />
          <line x1="270" y1="0" x2="270" :y2="compact ? 200 : 280" />
          <line x1="360" y1="0" x2="360" :y2="compact ? 200 : 280" />
        </g>

        <!-- Sóng ECG phát sáng -->
        <path
          :d="compact
            ? 'M0 116H88L106 116L120 74L138 148L154 92L168 116H246L262 88L278 138L292 104L306 116H420'
            : 'M0 154H98L116 154L134 94L154 198L172 118L188 154H284L302 112L320 184L338 138L354 154H480'"
          stroke="#2DD4BF"
          stroke-width="3"
          stroke-linecap="round"
          stroke-linejoin="round"
        />

        <!-- Huy hiệu trái tim y khoa -->
        <g :transform="compact ? 'translate(166, 36)' : 'translate(188, 56)'">
          <circle cx="52" cy="52" r="46" fill="#0F766E" fill-opacity="0.45" stroke="#5EEAD4" stroke-opacity="0.45" stroke-width="1.5" />
          <circle cx="52" cy="52" r="34" fill="#CCFBF1" fill-opacity="0.16" />
          <path
            d="M52 72C52 72 30 58.6 30 43.2C30 35.8 35.8 30 43 30C47.4 30 50.6 32.2 52 35.2C53.4 32.2 56.6 30 61 30C68.2 30 74 35.8 74 43.2C74 58.6 52 72 52 72Z"
            fill="#14B8A6"
            stroke="#CCFBF1"
            stroke-width="2"
          />
          <path d="M39 50H46L50 41L55 58L59 47L63 50H67" stroke="#0F172A" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" />
        </g>
      </template>

      <!-- 3. ENDOCRINE (Nội tiết / Đường huyết HbA1c) -->
      <template v-else-if="variant === 'endocrine'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#tealBg-${uid})`" />
        <circle :cx="compact ? 360 : 405" :cy="compact ? 42 : 56" r="78" fill="#14B8A6" fill-opacity="0.16" />

        <!-- Biểu đồ đường huyết ổn định trong vùng an toàn -->
        <rect
          :x="compact ? 26 : 36"
          :y="compact ? 28 : 42"
          :width="compact ? 250 : 286"
          :height="compact ? 144 : 196"
          rx="16"
          fill="#FFFFFF"
          stroke="#CBD5E1"
          stroke-width="1.5"
        />
        <!-- Vùng ngưỡng an toàn -->
        <rect
          :x="compact ? 42 : 54"
          :y="compact ? 74 : 104"
          :width="compact ? 218 : 250"
          :height="compact ? 48 : 62"
          rx="8"
          fill="#CCFBF1"
          fill-opacity="0.55"
        />
        <path
          :d="compact
            ? 'M46 112C76 92 106 86 138 98C170 110 202 84 252 92'
            : 'M58 148C94 120 128 112 164 128C200 144 238 114 298 124'"
          stroke="#0D9488"
          stroke-width="3.2"
          stroke-linecap="round"
        />
        <circle :cx="compact ? 138 : 164" :cy="compact ? 98 : 128" r="5" fill="#0F766E" stroke="#FFFFFF" stroke-width="2" />
        <circle :cx="compact ? 252 : 298" :cy="compact ? 92 : 124" r="5" fill="#0D9488" stroke="#FFFFFF" stroke-width="2" />
        <rect :x="compact ? 44 : 56" :y="compact ? 44 : 62" width="76" height="8" rx="4" fill="#0F172A" fill-opacity="0.82" />
        <rect :x="compact ? 44 : 56" :y="compact ? 57 : 76" width="118" height="5" rx="2.5" fill="#64748B" fill-opacity="0.55" />

        <!-- Giọt chỉ số HbA1c -->
        <g :transform="compact ? 'translate(298, 44)' : 'translate(344, 68)'">
          <rect x="0" y="0" width="96" height="114" rx="16" :fill="`url(#darkSlate-${uid})`" />
          <path
            d="M48 22C48 22 26 49 26 65C26 77.2 35.8 87 48 87C60.2 87 70 77.2 70 65C70 49 48 22 48 22Z"
            fill="#14B8A6"
          />
          <path d="M40 66C40 60 44 55 48 50" stroke="#CCFBF1" stroke-width="2.5" stroke-linecap="round" />
          <rect x="24" y="96" width="48" height="6" rx="3" fill="#5EEAD4" />
        </g>
      </template>

      <!-- 4. NUTRITION (Dinh dưỡng lâm sàng) -->
      <template v-else-if="variant === 'nutrition'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#warmMint-${uid})`" />
        <circle :cx="compact ? 70 : 88" :cy="compact ? 42 : 52" r="76" fill="#14B8A6" fill-opacity="0.14" />

        <!-- Đĩa ăn chuẩn y khoa (1/2 rau, 1/4 đạm, 1/4 tinh bột chậm) -->
        <g :transform="compact ? 'translate(132, 22)' : 'translate(152, 44)'">
          <circle cx="78" cy="78" r="70" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2" />
          <circle cx="78" cy="78" r="56" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.5" />
          <!-- 1/2 Rau xanh -->
          <path d="M78 24A54 54 0 0 0 78 132Z" fill="#CCFBF1" />
          <!-- 1/4 Đạm nạc -->
          <path d="M78 24A54 54 0 0 1 132 78H78Z" fill="#BAE6FD" />
          <!-- 1/4 Tinh bột hấp thu chậm -->
          <path d="M78 78H132A54 54 0 0 1 78 132Z" fill="#FEF3C7" />
          <!-- Đường chia cân đối -->
          <line x1="78" y1="24" x2="78" y2="132" stroke="#FFFFFF" stroke-width="3" />
          <line x1="78" y1="78" x2="132" y2="78" stroke="#FFFFFF" stroke-width="3" />
          <!-- Chiếc lá trung tâm -->
          <path
            d="M46 92C44 74 56 60 70 58C71 72 60 88 46 92Z"
            fill="#0D9488"
          />
          <path d="M46 92L63 68" stroke="#CCFBF1" stroke-width="1.8" stroke-linecap="round" />
        </g>

        <!-- Thẻ vi chất bên phải -->
        <g :transform="compact ? 'translate(296, 46)' : 'translate(332, 74)'">
          <rect x="0" y="0" width="98" height="32" rx="10" fill="#FFFFFF" stroke="#99F6E4" stroke-width="1.4" />
          <circle cx="18" cy="16" r="6" fill="#0D9488" />
          <rect x="30" y="12" width="54" height="8" rx="4" fill="#0F172A" fill-opacity="0.75" />

          <rect x="0" y="42" width="98" height="32" rx="10" fill="#FFFFFF" stroke="#BAE6FD" stroke-width="1.4" />
          <circle cx="18" cy="58" r="6" fill="#0284C7" />
          <rect x="30" y="54" width="46" height="8" rx="4" fill="#0F172A" fill-opacity="0.75" />

          <rect x="0" y="84" width="98" height="32" rx="10" fill="#FFFFFF" stroke="#FDE68A" stroke-width="1.4" />
          <circle cx="18" cy="100" r="6" fill="#D97706" />
          <rect x="30" y="96" width="50" height="8" rx="4" fill="#0F172A" fill-opacity="0.75" />
        </g>
      </template>

      <!-- 5. MATERNITY (Mẹ & Bé) -->
      <template v-else-if="variant === 'maternity'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#tealBg-${uid})`" />
        <circle :cx="compact ? 330 : 374" :cy="compact ? 58 : 74" r="88" fill="#FFFFFF" fill-opacity="0.6" />

        <!-- Lộ trình 8 mốc khám thai -->
        <rect
          :x="compact ? 32 : 44"
          :y="compact ? 32 : 52"
          :width="compact ? 356 : 392"
          :height="compact ? 136 : 176"
          rx="18"
          fill="#FFFFFF"
          stroke="#CBD5E1"
          stroke-width="1.5"
        />
        <!-- Biểu tượng trái tim bảo vệ -->
        <circle :cx="compact ? 98 : 114" :cy="compact ? 100 : 140" r="40" fill="#F0FDFA" stroke="#99F6E4" stroke-width="1.8" />
        <path
          :d="compact
            ? 'M98 118C98 118 76 104 76 90C76 82.8 81.8 77 89 77C93.2 77 96.4 79.2 98 82.2C99.6 79.2 102.8 77 107 77C114.2 77 120 82.8 120 90C120 104 98 118 98 118Z'
            : 'M114 158C114 158 92 144 92 130C92 122.8 97.8 117 105 117C109.2 117 112.4 119.2 114 122.2C115.6 119.2 118.8 117 123 117C130.2 117 136 122.8 136 130C136 144 114 158 114 158Z'"
          fill="#0D9488"
        />
        <circle :cx="compact ? 98 : 114" :cy="compact ? 95 : 135" r="7" fill="#CCFBF1" />

        <!-- Thanh tiến trình các tuần thai -->
        <g :transform="compact ? 'translate(160, 62)' : 'translate(182, 92)'">
          <rect x="0" y="0" width="144" height="10" rx="5" fill="#0F172A" fill-opacity="0.82" />
          <rect x="0" y="18" width="184" height="6" rx="3" fill="#64748B" fill-opacity="0.45" />
          <line x1="8" y1="56" x2="188" y2="56" stroke="#CCFBF1" stroke-width="6" stroke-linecap="round" />
          <line x1="8" y1="56" x2="128" y2="56" stroke="#0D9488" stroke-width="6" stroke-linecap="round" />
          <circle cx="12" cy="56" r="8" fill="#0D9488" stroke="#FFFFFF" stroke-width="2.5" />
          <circle cx="68" cy="56" r="8" fill="#0D9488" stroke="#FFFFFF" stroke-width="2.5" />
          <circle cx="126" cy="56" r="8" fill="#14B8A6" stroke="#FFFFFF" stroke-width="2.5" />
          <circle cx="184" cy="56" r="8" fill="#FFFFFF" stroke="#99F6E4" stroke-width="2.5" />
        </g>
      </template>

      <!-- 6. MENTAL (Tâm lý & Giấc ngủ) -->
      <template v-else-if="variant === 'mental'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#darkSlate-${uid})`" />
        <circle :cx="compact ? 210 : 240" :cy="compact ? 100 : 140" r="88" fill="#14B8A6" fill-opacity="0.14" />
        <circle :cx="compact ? 210 : 240" :cy="compact ? 100 : 140" r="58" fill="#0D9488" fill-opacity="0.2" />

        <!-- Trăng khuyết & sóng ngủ êm dịu -->
        <path
          :d="compact
            ? 'M222 52C202 56 188 74 188 94C188 118 207 136 231 136C244 136 255 130 263 121C258 123 252 124 246 124C224 124 206 106 206 84C206 71 212 59 222 52Z'
            : 'M252 80C228 84 212 104 212 128C212 155 234 176 261 176C276 176 289 169 298 159C292 161 285 162 278 162C253 162 233 142 233 117C233 102 240 88 252 80Z'"
          fill="#5EEAD4"
        />
        <!-- Các ngôi sao yên bình -->
        <circle :cx="compact ? 132 : 148" :cy="compact ? 64 : 84" r="3.5" fill="#CCFBF1" />
        <circle :cx="compact ? 298 : 338" :cy="compact ? 58 : 78" r="4" fill="#99F6E4" />
        <circle :cx="compact ? 328 : 368" :cy="compact ? 114 : 154" r="3" fill="#5EEAD4" />
        <circle :cx="compact ? 98 : 114" :cy="compact ? 124 : 168" r="2.8" fill="#99F6E4" />

        <!-- Sóng thư giãn -->
        <path
          :d="compact
            ? 'M0 162C70 142 140 182 210 162C280 142 350 182 420 162'
            : 'M0 226C80 202 160 250 240 226C320 202 400 250 480 226'"
          stroke="#2DD4BF"
          stroke-opacity="0.65"
          stroke-width="2.5"
          stroke-linecap="round"
        />
        <path
          :d="compact
            ? 'M0 176C70 156 140 196 210 176C280 156 350 196 420 176'
            : 'M0 244C80 220 160 268 240 244C320 220 400 268 480 244'"
          stroke="#5EEAD4"
          stroke-opacity="0.35"
          stroke-width="2"
          stroke-linecap="round"
        />
      </template>

      <!-- 7. CHECKUP (Tầm soát định kỳ) -->
      <template v-else-if="variant === 'checkup'">
        <rect :width="compact ? 420 : 480" :height="compact ? 200 : 280" :fill="`url(#tealBg-${uid})`" />
        <circle :cx="compact ? 356 : 408" :cy="compact ? 168 : 226" r="80" fill="#14B8A6" fill-opacity="0.16" />

        <!-- Hồ sơ tầm soát sức khỏe chuẩn hóa -->
        <g :transform="compact ? 'translate(54, 24)' : 'translate(70, 42)'">
          <rect x="0" y="0" width="214" height="154" rx="16" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="1.5" />
          <rect x="0" y="0" width="214" height="34" rx="16" :fill="`url(#deepTeal-${uid})`" />
          <rect x="0" y="20" width="214" height="14" :fill="`url(#deepTeal-${uid})`" />
          <circle cx="22" cy="17" r="5" fill="#99F6E4" />
          <rect x="34" y="13" width="92" height="8" rx="4" fill="#FFFFFF" fill-opacity="0.92" />

          <!-- 3 dòng chỉ số đạt chuẩn -->
          <g transform="translate(18, 50)">
            <circle cx="10" cy="10" r="9" fill="#CCFBF1" />
            <path d="M6.5 10L9 12.5L14 7.5" stroke="#0F766E" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" />
            <rect x="28" y="4" width="110" height="6" rx="3" fill="#0F172A" fill-opacity="0.82" />
            <rect x="28" y="14" width="76" height="4" rx="2" fill="#94A3B8" />
          </g>
          <g transform="translate(18, 84)">
            <circle cx="10" cy="10" r="9" fill="#CCFBF1" />
            <path d="M6.5 10L9 12.5L14 7.5" stroke="#0F766E" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" />
            <rect x="28" y="4" width="128" height="6" rx="3" fill="#0F172A" fill-opacity="0.82" />
            <rect x="28" y="14" width="90" height="4" rx="2" fill="#94A3B8" />
          </g>
          <g transform="translate(18, 118)">
            <circle cx="10" cy="10" r="9" fill="#CCFBF1" />
            <path d="M6.5 10L9 12.5L14 7.5" stroke="#0F766E" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" />
            <rect x="28" y="4" width="98" height="6" rx="3" fill="#0F172A" fill-opacity="0.82" />
            <rect x="28" y="14" width="66" height="4" rx="2" fill="#94A3B8" />
          </g>
        </g>

        <!-- Huy hiệu Khiên Sức khỏe bên phải -->
        <g :transform="compact ? 'translate(292, 42)' : 'translate(316, 74)'">
          <path
            d="M44 6L80 20V52C80 76 64 95 44 104C24 95 8 76 8 52V20L44 6Z"
            :fill="`url(#darkSlate-${uid})`"
            stroke="#5EEAD4"
            stroke-width="2"
          />
          <rect x="40" y="34" width="8" height="32" rx="3" fill="#14B8A6" />
          <rect x="28" y="46" width="32" height="8" rx="3" fill="#14B8A6" />
        </g>
      </template>

      <!-- 8. MAP LOCATION (Bản đồ chỉ đường Quận 3 — ContactPage) -->
      <template v-else-if="variant === 'map-location'">
        <!-- Nền bản đồ sạch -->
        <rect width="560" height="320" fill="#F1F5F9" />

        <!-- Các khối đô thị mềm -->
        <rect x="18" y="16" width="136" height="88" rx="12" fill="#E2E8F0" fill-opacity="0.55" />
        <rect x="182" y="14" width="174" height="84" rx="12" fill="#E2E8F0" fill-opacity="0.55" />
        <rect x="386" y="16" width="154" height="92" rx="12" fill="#E2E8F0" fill-opacity="0.55" />
        <rect x="20" y="138" width="128" height="106" rx="12" fill="#E2E8F0" fill-opacity="0.55" />
        <rect x="384" y="146" width="156" height="114" rx="12" fill="#E2E8F0" fill-opacity="0.55" />

        <!-- Công viên Tao Đàn xanh dịu -->
        <rect x="184" y="198" width="166" height="96" rx="18" fill="#CCFBF1" stroke="#99F6E4" stroke-width="1.5" />
        <circle cx="222" cy="236" r="16" fill="#14B8A6" fill-opacity="0.28" />
        <circle cx="268" cy="252" r="20" fill="#0D9488" fill-opacity="0.22" />
        <circle cx="314" cy="234" r="14" fill="#14B8A6" fill-opacity="0.28" />
        <text x="267" y="276" text-anchor="middle" fill="#0F766E" font-size="10.5" font-weight="700" font-family="Be Vietnam Pro, sans-serif">
          Công viên cây xanh Quận 3
        </text>

        <!-- Tuyến đường chính (viền + lòng đường trắng) -->
        <!-- Đường Nguyễn Thị Minh Khai (ngang chéo nhẹ) -->
        <path d="M-10 142L570 112" stroke="#CBD5E1" stroke-width="24" stroke-linecap="round" />
        <path d="M-10 142L570 112" stroke="#FFFFFF" stroke-width="18" stroke-linecap="round" />
        <path d="M-10 142L570 112" stroke="#0D9488" stroke-opacity="0.25" stroke-width="2" stroke-dasharray="8 8" />

        <!-- Đường Cách Mạng Tháng 8 (CMT8 - dọc trái) -->
        <path d="M164 -10L154 330" stroke="#CBD5E1" stroke-width="20" stroke-linecap="round" />
        <path d="M164 -10L154 330" stroke="#FFFFFF" stroke-width="14" stroke-linecap="round" />

        <!-- Đường Nam Kỳ Khởi Nghĩa (dọc phải) -->
        <path d="M372 -10L366 330" stroke="#CBD5E1" stroke-width="20" stroke-linecap="round" />
        <path d="M372 -10L366 330" stroke="#FFFFFF" stroke-width="14" stroke-linecap="round" />

        <!-- Đường nhánh phía dưới -->
        <path d="M-10 264L156 258" stroke="#FFFFFF" stroke-width="10" />
        <path d="M368 242L570 236" stroke="#FFFFFF" stroke-width="10" />

        <!-- Vòng xoay giao lộ -->
        <circle cx="160" cy="133" r="14" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2.5" />
        <circle cx="160" cy="133" r="5" fill="#99F6E4" />
        <circle cx="369" cy="122" r="12" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2.5" />

        <!-- Nhãn tên đường rõ nét -->
        <g>
          <rect x="24" y="114" width="120" height="20" rx="10" fill="#0F172A" fill-opacity="0.78" />
          <text x="84" y="128" text-anchor="middle" fill="#FFFFFF" font-size="9.5" font-weight="600" font-family="Be Vietnam Pro, sans-serif">
            Nguyễn Thị Minh Khai
          </text>
        </g>
        <g>
          <rect x="114" y="42" width="54" height="20" rx="10" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="1" />
          <text x="141" y="55" text-anchor="middle" fill="#334155" font-size="9.5" font-weight="700" font-family="Be Vietnam Pro, sans-serif">
            CMT8
          </text>
        </g>
        <g>
          <rect x="382" y="46" width="124" height="20" rx="10" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="1" />
          <text x="444" y="59" text-anchor="middle" fill="#334155" font-size="9.5" font-weight="700" font-family="Be Vietnam Pro, sans-serif">
            Nam Kỳ Khởi Nghĩa
          </text>
        </g>

        <!-- Lối dẫn đường tới phòng khám -->
        <path d="M160 133L268 128" stroke="#0D9488" stroke-width="4" stroke-linecap="round" stroke-dasharray="6 6" />

        <!-- Ghim vị trí phòng khám nổi bật -->
        <g transform="translate(268, 124)">
          <circle cx="0" cy="0" r="38" fill="#0D9488" fill-opacity="0.14" />
          <circle cx="0" cy="0" r="22" fill="#0D9488" fill-opacity="0.26" />
          <path
            d="M0 2C0 2 -20 -18 -20 -34C-20 -45.05 -11.05 -54 0 -54C11.05 -54 20 -45.05 20 -34C20 -18 0 2 0 2Z"
            :fill="`url(#deepTeal-${uid})`"
            stroke="#FFFFFF"
            stroke-width="3"
          />
          <!-- Chữ thập trắng trong ghim -->
          <rect x="-3" y="-43" width="6" height="18" rx="2" fill="#FFFFFF" />
          <rect x="-9" y="-37" width="18" height="6" rx="2" fill="#FFFFFF" />

          <!-- Thẻ nổi tên vị trí -->
          <rect x="-74" y="-86" width="148" height="24" rx="12" fill="#0F172A" />
          <text x="0" y="-70" text-anchor="middle" fill="#FFFFFF" font-size="10.5" font-weight="700" font-family="Be Vietnam Pro, sans-serif">
            128 Nguyễn Thị Minh Khai
          </text>
        </g>

        <!-- Ký hiệu bãi đỗ xe B1-B2 -->
        <g transform="translate(318, 152)">
          <rect x="0" y="0" width="24" height="24" rx="7" fill="#0F766E" />
          <text x="12" y="16" text-anchor="middle" fill="#FFFFFF" font-size="12" font-weight="800" font-family="Be Vietnam Pro, sans-serif">
            P
          </text>
        </g>
      </template>

      <!-- 9. STATUS 404 (Không tìm thấy trang) -->
      <template v-else-if="variant === 'status-404'">
        <circle cx="160" cy="90" r="76" fill="#F0FDFA" />
        <circle cx="160" cy="90" r="56" fill="#CCFBF1" fill-opacity="0.6" />
        <!-- Hồ sơ y tế kèm kính lúp -->
        <rect x="108" y="34" width="84" height="106" rx="14" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2" />
        <rect x="122" y="52" width="44" height="7" rx="3.5" fill="#0D9488" />
        <rect x="122" y="68" width="56" height="5" rx="2.5" fill="#CBD5E1" />
        <rect x="122" y="80" width="42" height="5" rx="2.5" fill="#CBD5E1" />
        <rect x="122" y="92" width="50" height="5" rx="2.5" fill="#E2E8F0" />
        <!-- Kính lúp tìm kiếm -->
        <circle cx="186" cy="110" r="24" fill="#FFFFFF" stroke="#0D9488" stroke-width="4" />
        <circle cx="186" cy="110" r="14" fill="#F0FDFA" />
        <text x="186" y="116" text-anchor="middle" fill="#0F766E" font-size="16" font-weight="800" font-family="Be Vietnam Pro, sans-serif">?</text>
        <line x1="204" y1="128" x2="224" y2="148" stroke="#0F766E" stroke-width="6" stroke-linecap="round" />
      </template>

      <!-- 10. STATUS 500 (Lỗi hệ thống tạm thời) -->
      <template v-else-if="variant === 'status-500'">
        <circle cx="160" cy="90" r="76" fill="#FEF2F2" />
        <circle cx="160" cy="90" r="54" fill="#FEE2E2" fill-opacity="0.7" />
        <!-- Cụm máy chủ -->
        <rect x="104" y="42" width="112" height="36" rx="10" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2" />
        <circle cx="122" cy="60" r="5" fill="#0D9488" />
        <rect x="136" y="56" width="60" height="8" rx="4" fill="#E2E8F0" />

        <rect x="104" y="88" width="112" height="36" rx="10" fill="#FFFFFF" stroke="#FCA5A5" stroke-width="2" />
        <circle cx="122" cy="106" r="5" fill="#DC2626" />
        <rect x="136" y="102" width="46" height="8" rx="4" fill="#FEE2E2" />
        <!-- Tam giác cảnh báo nhẹ -->
        <path d="M214 96L236 134H192L214 96Z" fill="#DC2626" stroke="#FFFFFF" stroke-width="3" stroke-linejoin="round" />
        <rect x="212" y="109" width="4" height="12" rx="2" fill="#FFFFFF" />
        <circle cx="214" cy="126" r="2.2" fill="#FFFFFF" />
      </template>

      <!-- 11. STATUS 503 (Bảo trì định kỳ) -->
      <template v-else-if="variant === 'status-503'">
        <circle cx="160" cy="90" r="76" fill="#F0FDFA" />
        <circle cx="160" cy="90" r="54" fill="#CCFBF1" fill-opacity="0.7" />
        <!-- Đồng hồ nâng cấp hệ thống -->
        <circle cx="160" cy="90" r="44" fill="#FFFFFF" stroke="#0D9488" stroke-width="3.5" />
        <circle cx="160" cy="90" r="34" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.5" />
        <line x1="160" y1="90" x2="160" y2="66" stroke="#0F172A" stroke-width="3.5" stroke-linecap="round" />
        <line x1="160" y1="90" x2="178" y2="98" stroke="#0D9488" stroke-width="3.5" stroke-linecap="round" />
        <circle cx="160" cy="90" r="4.5" fill="#0F766E" />
        <!-- Vòng cung tiến trình -->
        <path d="M160 32A58 58 0 0 1 218 90" stroke="#14B8A6" stroke-width="4" stroke-linecap="round" stroke-dasharray="10 8" />
        <path d="M102 90A58 58 0 0 0 160 148" stroke="#0D9488" stroke-width="4" stroke-linecap="round" stroke-dasharray="10 8" />
      </template>

      <!-- 12. STATUS SUSPENDED (Phòng khám tạm ngưng) -->
      <template v-else>
        <circle cx="160" cy="90" r="76" fill="#FFFBEB" />
        <circle cx="160" cy="90" r="54" fill="#FEF3C7" fill-opacity="0.75" />
        <!-- Tòa nhà phòng khám kèm biểu tượng tạm dừng -->
        <rect x="112" y="48" width="96" height="86" rx="14" fill="#FFFFFF" stroke="#CBD5E1" stroke-width="2" />
        <rect x="128" y="66" width="24" height="20" rx="5" fill="#F1F5F9" />
        <rect x="168" y="66" width="24" height="20" rx="5" fill="#F1F5F9" />
        <rect x="146" y="98" width="28" height="36" rx="6" fill="#F0FDFA" stroke="#99F6E4" stroke-width="1.5" />
        <!-- Huy hiệu tạm dừng -->
        <circle cx="206" cy="54" r="20" fill="#D97706" stroke="#FFFFFF" stroke-width="3" />
        <rect x="199" y="45" width="4.5" height="18" rx="2" fill="#FFFFFF" />
        <rect x="208.5" y="45" width="4.5" height="18" rx="2" fill="#FFFFFF" />
      </template>
    </svg>
  </div>
</template>

<style scoped>
.medical-artwork {
  width: 100%;
  height: 100%;
  display: block;
  overflow: hidden;
  user-select: none;
}

.medical-artwork-svg {
  width: 100%;
  height: 100%;
  display: block;
}
</style>
