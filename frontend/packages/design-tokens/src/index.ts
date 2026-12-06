/**
 * Bộ token cơ bản dùng chung cho hệ thống Clinic SaaS theo ngôn ngữ Medical Teal (Figma 0:1).
 */
export const colors = {
  primary: "#0D9488",
  primaryStrong: "#0F766E",
  accent: "#14B8A6",
  secondary: "#0284C7",
  heroMint: "#F0FDFA",
  heroSky: "#EFF8FF",
  tealSoft: "#CCFBF1",
  surface: "#FFFFFF",
  canvas: "#F8FAFC",
  text: "#0F172A",
  muted: "#64748B",
  border: "#E2E8F0"
} as const;

export const spacing = {
  xs: "4px",
  sm: "8px",
  md: "16px",
  lg: "24px",
  xl: "32px"
} as const;

export const radii = {
  sm: "6px",
  md: "12px",
  lg: "16px",
  xl: "20px",
  pill: "999px"
} as const;

export * from "./ownerAdminTokens";
export * as v3 from "./v3";
export * from "./v3";
