/**
 * Hệ thống Typography chuẩn Be Vietnam Pro tối ưu dấu tiếng Việt và số liệu y khoa.
 */
export const v3Typography = {
  fontFamily: {
    sans: "\"Be Vietnam Pro\", ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, \"Segoe UI\", sans-serif",
    mono: "\"JetBrains Mono\", \"SFMono-Regular\", Consolas, \"Liberation Mono\", monospace"
  },
  numeric: {
    tabular: "tabular-nums"
  },
  text: {
    display: {
      fontSize: "44px",
      lineHeight: "54px",
      fontWeight: "800"
    },
    headline: {
      fontSize: "30px",
      lineHeight: "38px",
      fontWeight: "700"
    },
    kpi: {
      fontSize: "28px",
      lineHeight: "36px",
      fontWeight: "700"
    },
    title: {
      fontSize: "22px",
      lineHeight: "30px",
      fontWeight: "700"
    },
    subtitle: {
      fontSize: "16px",
      lineHeight: "24px",
      fontWeight: "600"
    },
    body: {
      fontSize: "15px",
      lineHeight: "24px",
      fontWeight: "400"
    },
    caption: {
      fontSize: "12px",
      lineHeight: "18px",
      fontWeight: "500"
    },
    mono: {
      fontSize: "13px",
      lineHeight: "20px",
      fontWeight: "500"
    }
  }
} as const;

export type V3Typography = typeof v3Typography;
