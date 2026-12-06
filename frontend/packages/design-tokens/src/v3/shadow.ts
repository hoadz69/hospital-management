export const v3Shadow = {
  elevation1: "0 1px 2px rgba(15, 23, 42, 0.04), 0 1px 3px rgba(15, 23, 42, 0.03)",
  elevation2: "0 6px 20px -2px rgba(15, 23, 42, 0.06), 0 2px 6px -1px rgba(15, 23, 42, 0.04)",
  elevation3: "0 18px 42px -8px rgba(15, 23, 42, 0.12), 0 4px 12px -2px rgba(15, 23, 42, 0.05)",
  brandButton: "0 2px 6px rgba(13, 148, 136, 0.22), 0 1px 2px rgba(15, 118, 110, 0.16)",
  focusRing: "0 0 0 3px rgba(13, 148, 136, 0.22)"
} as const;

export type V3Shadow = typeof v3Shadow;
