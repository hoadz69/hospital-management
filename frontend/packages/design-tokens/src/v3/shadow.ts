export const v3Shadow = {
  elevation1: "0 1px 2px rgba(15, 23, 42, 0.04), 0 1px 3px rgba(15, 23, 42, 0.03)",
  elevation2: "0 8px 24px -4px rgba(15, 23, 42, 0.07), 0 2px 6px -1px rgba(15, 23, 42, 0.04)",
  elevation3: "0 20px 44px -10px rgba(15, 23, 42, 0.14), 0 6px 16px -4px rgba(15, 23, 42, 0.06)",
  cardHover: "0 12px 28px -6px rgba(15, 23, 42, 0.08), 0 4px 10px -2px rgba(13, 148, 136, 0.06)",
  brandButton: "0 2px 6px rgba(13, 148, 136, 0.22), 0 1px 2px rgba(15, 118, 110, 0.16)",
  brandButtonHover: "0 8px 20px -4px rgba(13, 148, 136, 0.36), 0 2px 6px -1px rgba(15, 118, 110, 0.22)",
  focusRing: "0 0 0 3px rgba(13, 148, 136, 0.22)",
  focusRingOffset: "0 0 0 2px #FFFFFF, 0 0 0 4px rgba(13, 148, 136, 0.52)",
  focusRingDanger: "0 0 0 2px #FFFFFF, 0 0 0 4px rgba(220, 38, 38, 0.45)"
} as const;

export type V3Shadow = typeof v3Shadow;
