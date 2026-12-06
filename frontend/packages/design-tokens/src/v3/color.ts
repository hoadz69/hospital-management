/**
 * Bảng màu Design System chuẩn Medical Teal (Figma 0:1) — giữ nguyên key cũ để tương thích 100% TypeScript.
 */
export const v3Colors = {
  brand: {
    teal700: "#0F766E",
    teal600: "#0D9488",
    teal500: "#14B8A6",
    teal100: "#CCFBF1",
    teal50: "#F0FDFA",
    sky50: "#EFF8FF",
    clinicalBlue500: "#0D9488",
    mint500: "#14B8A6",
    peach300: "#FFB7A0"
  },
  surface: {
    ivory: "#F8FAFC",
    elevated: "#FFFFFF",
    muted: "#F1F5F9",
    heroMint: "#F0FDFA",
    heroSky: "#EFF8FF",
    tealSoft: "#CCFBF1",
    input: "#FFFFFF",
    inputHover: "#F8FAFC",
    borderSubtle: "#E2E8F0",
    borderInput: "#CBD5E1"
  },
  text: {
    primary: "#0F172A",
    secondary: "#475569",
    muted: "#64748B"
  },
  status: {
    success: "#059669",
    warning: "#D97706",
    danger: "#DC2626",
    info: "#0284C7",
    draft: "#64748B",
    specialty: "#0F766E"
  },
  admin: {
    sidebar: "#0F172A",
    sidebarHover: "#1E293B",
    sidebarBorder: "#1E293B",
    sidebarActiveBg: "rgba(13, 148, 136, 0.18)",
    sidebarActiveText: "#2DD4BF"
  }
} as const;

export type V3Colors = typeof v3Colors;
