<script setup lang="ts">
import { BadgeCheck } from "lucide-vue-next";
import { computed, ref, watch } from "vue";

export type DoctorPortraitTone = "teal" | "sky" | "emerald" | "violet" | "amber" | "rose";
export type DoctorPortraitSize = "sm" | "md" | "lg" | "hero";

const props = withDefaults(
  defineProps<{
    name: string;
    avatarUrl?: string | null;
    tone?: string;
    size?: DoctorPortraitSize;
    verified?: boolean;
  }>(),
  {
    avatarUrl: null,
    tone: "teal",
    size: "md",
    verified: false
  }
);

const imageFailed = ref(false);

watch(
  () => props.avatarUrl,
  () => {
    imageFailed.value = false;
  }
);

const validTones = new Set<DoctorPortraitTone>(["teal", "sky", "emerald", "violet", "amber", "rose"]);

const resolvedTone = computed<DoctorPortraitTone>(() => {
  const candidate = (props.tone ?? "teal").toLowerCase() as DoctorPortraitTone;
  return validTones.has(candidate) ? candidate : "teal";
});

const tonePaletteMap: Record<
  DoctorPortraitTone,
  { bgStart: string; bgEnd: string; scrub: string; accent: string; halo: string; pillBg: string; pillText: string }
> = {
  teal: {
    bgStart: "#CCFBF1",
    bgEnd: "#F0FDFA",
    scrub: "#0D9488",
    accent: "#0F766E",
    halo: "#99F6E4",
    pillBg: "rgba(15, 118, 110, 0.92)",
    pillText: "#FFFFFF"
  },
  sky: {
    bgStart: "#DBEAFE",
    bgEnd: "#F0F9FF",
    scrub: "#0284C7",
    accent: "#0369A1",
    halo: "#BAE6FD",
    pillBg: "rgba(3, 105, 161, 0.92)",
    pillText: "#FFFFFF"
  },
  emerald: {
    bgStart: "#D1FAE5",
    bgEnd: "#ECFDF5",
    scrub: "#059669",
    accent: "#047857",
    halo: "#A7F3D0",
    pillBg: "rgba(4, 120, 87, 0.92)",
    pillText: "#FFFFFF"
  },
  violet: {
    bgStart: "#EDE9FE",
    bgEnd: "#F5F3FF",
    scrub: "#6D28D9",
    accent: "#5B21B6",
    halo: "#DDD6FE",
    pillBg: "rgba(91, 33, 182, 0.92)",
    pillText: "#FFFFFF"
  },
  amber: {
    bgStart: "#FEF3C7",
    bgEnd: "#FFFBEB",
    scrub: "#D97706",
    accent: "#B45309",
    halo: "#FDE68A",
    pillBg: "rgba(180, 83, 9, 0.92)",
    pillText: "#FFFFFF"
  },
  rose: {
    bgStart: "#FFE4E6",
    bgEnd: "#FFF1F2",
    scrub: "#E11D48",
    accent: "#BE123C",
    halo: "#FECDD3",
    pillBg: "rgba(190, 18, 60, 0.92)",
    pillText: "#FFFFFF"
  }
};

const palette = computed(() => tonePaletteMap[resolvedTone.value]);

const showImage = computed(() => Boolean(props.avatarUrl && props.avatarUrl.trim().length > 0 && !imageFailed.value));

const initials = computed(() => {
  const cleaned = props.name
    .replace(/^(PGS\.?|GS\.?|TS\.?|ThS\.?|BS\.?CKII\.?|BS\.?CKI\.?|BS\.?)\s*/gi, "")
    .trim();
  const parts = (cleaned || props.name)
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2);
  return parts.map((part) => part[0]?.toUpperCase() ?? "").join("") || "BS";
});

const verifiedIconSize = computed(() => {
  if (props.size === "sm") return 14;
  if (props.size === "hero") return 20;
  return 16;
});

function handleImageError() {
  imageFailed.value = true;
}
</script>

<template>
  <div
    class="doctor-portrait"
    :class="[`size-${size}`, `tone-${resolvedTone}`, { 'has-verified': verified }]"
    :aria-label="name"
  >
    <img
      v-if="showImage"
      :src="avatarUrl!"
      :alt="name"
      class="portrait-img"
      loading="lazy"
      @error="handleImageError"
    />

    <div
      v-else
      class="portrait-svg-wrap"
      :style="{
        background: `linear-gradient(145deg, ${palette.bgStart} 0%, ${palette.bgEnd} 100%)`
      }"
      aria-hidden="true"
    >
      <svg
        class="portrait-svg"
        :viewBox="size === 'hero' ? '0 0 320 210' : '0 0 120 120'"
        fill="none"
        xmlns="http://www.w3.org/2000/svg"
      >
        <template v-if="size === 'hero'">
          <!-- Dải hào quang y khoa dịu -->
          <circle cx="160" cy="108" r="82" :fill="palette.halo" fill-opacity="0.45" />
          <circle cx="160" cy="108" r="60" fill="#FFFFFF" fill-opacity="0.52" />

          <!-- Chữ thập y khoa tinh tế góc trên phải -->
          <g opacity="0.34" :fill="palette.scrub">
            <rect x="268" y="24" width="6" height="22" rx="3" />
            <rect x="260" y="32" width="22" height="6" rx="3" />
          </g>
          <g opacity="0.22" :fill="palette.scrub">
            <circle cx="48" cy="42" r="5" />
            <circle cx="62" cy="54" r="3" />
          </g>

          <!-- Vai & áo blouse trắng -->
          <path
            d="M84 210C87 166 113 144 160 144C207 144 233 166 236 210H84Z"
            fill="#FFFFFF"
            stroke="#E2E8F0"
            stroke-width="2"
          />
          <!-- Áo scrub cổ chữ V bên trong -->
          <path d="M137 144L160 183L183 144H137Z" :fill="palette.scrub" />
          <path d="M148 144L160 166L172 144" fill="#FFFFFF" fill-opacity="0.18" />
          <!-- Ve áo blouse -->
          <path d="M136 144L124 176L155 190L137 144Z" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.5" />
          <path d="M184 144L196 176L165 190L183 144Z" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.5" />

          <!-- Cổ & đầu bác sĩ -->
          <rect x="148" y="124" width="24" height="24" rx="10" fill="#F3D2BD" />
          <circle cx="160" cy="94" r="35" fill="#F7DBC8" />
          <!-- Tóc mềm lịch lãm -->
          <path
            d="M125 90C125 69 140 56 160 56C180 56 195 69 195 90C190 79 179 73 160 73C141 73 130 79 125 90Z"
            fill="#1E293B"
          />
          <!-- Nét mặt thân thiện tối giản -->
          <circle cx="149" cy="95" r="2.6" fill="#334155" />
          <circle cx="171" cy="95" r="2.6" fill="#334155" />
          <path d="M152 108C155.5 112 164.5 112 168 108" stroke="#9A6B54" stroke-width="2.4" stroke-linecap="round" />

          <!-- Ống nghe y khoa đeo cổ -->
          <path
            d="M134 142C130 160 132 178 143 184C151 188 158 184 160 176"
            stroke="#334155"
            stroke-width="3.6"
            stroke-linecap="round"
          />
          <path
            d="M186 142C190 158 188 176 180 184"
            stroke="#334155"
            stroke-width="3.6"
            stroke-linecap="round"
          />
          <circle cx="179" cy="187" r="7.5" fill="#FFFFFF" :stroke="palette.accent" stroke-width="3" />
          <circle cx="179" cy="187" r="2.6" :fill="palette.accent" />

          <!-- Bảng tên áo blouse -->
          <rect x="193" y="170" width="22" height="12" rx="3" :fill="palette.bgStart" :stroke="palette.scrub" stroke-width="1.2" />
          <line x1="197" y1="176" x2="211" y2="176" :stroke="palette.accent" stroke-width="1.8" stroke-linecap="round" />
        </template>

        <template v-else>
          <!-- Nền hào quang y khoa -->
          <circle cx="60" cy="58" r="46" :fill="palette.halo" fill-opacity="0.45" />
          <g opacity="0.3" :fill="palette.scrub">
            <rect x="97" y="14" width="4" height="14" rx="2" />
            <rect x="92" y="19" width="14" height="4" rx="2" />
          </g>

          <!-- Vai & áo blouse trắng -->
          <path
            d="M16 120C19 91 34 78 60 78C86 78 101 91 104 120H16Z"
            fill="#FFFFFF"
            stroke="#E2E8F0"
            stroke-width="1.8"
          />
          <!-- Áo scrub cổ chữ V -->
          <path d="M46 78L60 103L74 78H46Z" :fill="palette.scrub" />
          <!-- Ve áo blouse -->
          <path d="M45 78L38 99L57 108L46 78Z" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.2" />
          <path d="M75 78L82 99L63 108L74 78Z" fill="#F8FAFC" stroke="#E2E8F0" stroke-width="1.2" />

          <!-- Cổ & đầu -->
          <rect x="52" y="65" width="16" height="16" rx="7" fill="#F3D2BD" />
          <circle cx="60" cy="46" r="22" fill="#F7DBC8" />
          <path
            d="M38 43C38 30 47 22 60 22C73 22 82 30 82 43C78 36 71 33 60 33C49 33 42 36 38 43Z"
            fill="#1E293B"
          />
          <circle cx="53" cy="47" r="1.9" fill="#334155" />
          <circle cx="67" cy="47" r="1.9" fill="#334155" />
          <path d="M55 55C57.5 57.5 62.5 57.5 65 55" stroke="#9A6B54" stroke-width="1.8" stroke-linecap="round" />

          <!-- Ống nghe y khoa -->
          <path
            d="M44 77C41 88 43 100 50 104"
            stroke="#334155"
            stroke-width="2.6"
            stroke-linecap="round"
          />
          <path
            d="M76 77C79 88 78 99 73 104"
            stroke="#334155"
            stroke-width="2.6"
            stroke-linecap="round"
          />
          <circle cx="73" cy="106" r="5" fill="#FFFFFF" :stroke="palette.accent" stroke-width="2.2" />
          <circle cx="73" cy="106" r="1.8" :fill="palette.accent" />
        </template>
      </svg>

      <span
        v-if="size !== 'sm'"
        class="portrait-initials-pill"
        :style="{ background: palette.pillBg, color: palette.pillText }"
      >
        {{ initials }}
      </span>
    </div>

    <span
      v-if="verified"
      class="verified-corner-badge"
      title="Bác sĩ đã xác thực chứng chỉ hành nghề"
      aria-label="Đã xác thực chứng chỉ hành nghề"
    >
      <BadgeCheck :size="verifiedIconSize" :stroke-width="2.2" aria-hidden="true" />
    </span>
  </div>
</template>

<style scoped>
.doctor-portrait {
  position: relative;
  display: block;
  flex-shrink: 0;
  overflow: visible;
  user-select: none;
}

.size-sm {
  width: 52px;
  height: 52px;
}

.size-md {
  width: 76px;
  height: 76px;
}

.size-lg {
  width: 96px;
  height: 96px;
}

.size-hero {
  width: 100%;
  height: 210px;
}

.portrait-img,
.portrait-svg-wrap {
  width: 100%;
  height: 100%;
  display: block;
  overflow: hidden;
  border: 1px solid rgba(15, 23, 42, 0.08);
}

.size-sm .portrait-img,
.size-sm .portrait-svg-wrap {
  border-radius: 14px;
}

.size-md .portrait-img,
.size-md .portrait-svg-wrap {
  border-radius: 18px;
}

.size-lg .portrait-img,
.size-lg .portrait-svg-wrap {
  border-radius: 20px;
}

.size-hero .portrait-img,
.size-hero .portrait-svg-wrap {
  border-radius: 16px;
}

.portrait-img {
  object-fit: cover;
  background: #F1F5F9;
}

.portrait-svg-wrap {
  position: relative;
}

.portrait-svg {
  width: 100%;
  height: 100%;
  display: block;
}

.portrait-initials-pill {
  position: absolute;
  left: 8px;
  bottom: 8px;
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 11px;
  font-weight: 700;
  letter-spacing: 0.04em;
  line-height: 1.4;
  box-shadow: 0 2px 6px rgba(15, 23, 42, 0.14);
}

.size-hero .portrait-initials-pill {
  left: 14px;
  bottom: 14px;
  padding: 4px 11px;
  font-size: 12px;
}

.verified-corner-badge {
  position: absolute;
  right: -5px;
  bottom: -5px;
  width: 24px;
  height: 24px;
  border-radius: 999px;
  background: #0D9488;
  color: #FFFFFF;
  border: 2.5px solid #FFFFFF;
  display: grid;
  place-items: center;
  box-shadow: 0 3px 8px rgba(13, 148, 136, 0.3);
}

.size-sm .verified-corner-badge {
  width: 20px;
  height: 20px;
  right: -4px;
  bottom: -4px;
  border-width: 2px;
}

.size-hero .verified-corner-badge {
  width: 32px;
  height: 32px;
  right: 12px;
  bottom: 12px;
  border-width: 2.5px;
}
</style>
