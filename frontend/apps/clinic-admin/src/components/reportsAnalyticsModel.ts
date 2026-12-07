export type ReportsAnalyticsTabValue = "overview" | "appointments" | "services" | "doctors" | "revenue" | "customers";

export type ReportsAnalyticsTab = {
  value: ReportsAnalyticsTabValue;
  label: string;
};

export type ReportsAnalyticsRange = {
  value: "week" | "month" | "quarter" | "custom";
  label: string;
};

export type ReportsMetricTone = "primary" | "success" | "warning" | "secondary";

export type ReportsAnalyticsMetric = {
  label: string;
  value: string;
  meta: string;
  tone: ReportsMetricTone;
};

export type ReportsAnalyticsCsvInput = {
  tabLabel: string;
  rangeLabel: string;
  metrics: readonly ReportsAnalyticsMetric[];
};

export type ReportsChartPlaceholder = {
  id: string;
  title: string;
  label: string;
};

export type ServiceShareItem = {
  id: string;
  label: string;
  count: number;
  percentage: number;
  color: string;
};

export type MonthlyTrendPoint = {
  month: string;
  fullLabel: string;
  visits: number;
  revenueMillions: number;
};

export const reportsAnalyticsTabs: ReportsAnalyticsTab[] = [
  { value: "overview", label: "Tổng quan" },
  { value: "appointments", label: "Lịch hẹn" },
  { value: "services", label: "Dịch vụ" },
  { value: "doctors", label: "Bác sĩ" },
  { value: "revenue", label: "Doanh thu" },
  { value: "customers", label: "Bệnh nhân" }
];

export const reportsAnalyticsRanges: ReportsAnalyticsRange[] = [
  { value: "week", label: "Tuần này" },
  { value: "month", label: "Tháng này" },
  { value: "quarter", label: "Quý này" },
  { value: "custom", label: "12 tháng" }
];

export const reportsChartPlaceholders: ReportsChartPlaceholder[] = [
  {
    id: "appointments-by-service",
    title: "Tỷ trọng lịch hẹn theo dịch vụ",
    label: "Biểu đồ cơ cấu lịch hẹn theo nhóm dịch vụ khám"
  },
  {
    id: "appointment-trend",
    title: "Xu hướng lượt khám 12 tháng gần nhất",
    label: "Biểu đồ xu hướng lượt đặt hẹn theo tháng"
  }
];

const RANGE_MULTIPLIER: Record<ReportsAnalyticsRange["value"], number> = {
  week: 0.25,
  month: 1,
  quarter: 2.95,
  custom: 11.6
};

const RANGE_COMPARISON: Record<ReportsAnalyticsRange["value"], string> = {
  week: "so với tuần trước",
  month: "so với tháng trước",
  quarter: "so với quý trước",
  custom: "so với cùng kỳ năm trước"
};

function formatIntegerVi(value: number): string {
  return new Intl.NumberFormat("vi-VN").format(Math.round(value));
}

function formatMillionsVi(value: number): string {
  if (value >= 1000) {
    const billions = (value / 1000).toFixed(2).replace(".", ",");
    return `${billions} tỷ ₫`;
  }
  return `${formatIntegerVi(value)} tr ₫`;
}

export function buildReportsAnalyticsMetrics(
  range: ReportsAnalyticsRange["value"] = "month",
  tab: ReportsAnalyticsTabValue = "overview"
): ReportsAnalyticsMetric[] {
  const m = RANGE_MULTIPLIER[range];
  const cmp = RANGE_COMPARISON[range];

  if (tab === "appointments") {
    return [
      {
        label: "Lịch hẹn xác nhận",
        value: formatIntegerVi(1184 * m),
        meta: `+14% ${cmp}`,
        tone: "primary"
      },
      {
        label: "Tỷ lệ đến khám đúng giờ",
        value: range === "week" ? "95,8%" : range === "quarter" ? "94,2%" : "94,9%",
        meta: `+1,6% ${cmp}`,
        tone: "success"
      },
      {
        label: "Lịch hủy / đổi giờ",
        value: formatIntegerVi(64 * m),
        meta: `-8% ${cmp}`,
        tone: "warning"
      },
      {
        label: "Thời gian chờ trung bình",
        value: range === "week" ? "11 phút" : "13 phút",
        meta: `-2 phút ${cmp}`,
        tone: "secondary"
      }
    ];
  }

  if (tab === "services") {
    return [
      {
        label: "Dịch vụ đang hoạt động",
        value: "28",
        meta: "6 nhóm chuyên khoa chính",
        tone: "primary"
      },
      {
        label: "Lượt sử dụng gói khám",
        value: formatIntegerVi(432 * m),
        meta: `+21% ${cmp}`,
        tone: "success"
      },
      {
        label: "Giá trị đơn trung bình",
        value: range === "custom" ? "495.000 ₫" : "468.000 ₫",
        meta: `+6,4% ${cmp}`,
        tone: "secondary"
      },
      {
        label: "Tỷ lệ chỉ định cận lâm sàng",
        value: "38,5%",
        meta: `+2,1% ${cmp}`,
        tone: "warning"
      }
    ];
  }

  if (tab === "doctors") {
    return [
      {
        label: "Bác sĩ trực khám",
        value: "14",
        meta: "100% đúng lịch phân ca",
        tone: "primary"
      },
      {
        label: "Hiệu suất lấp đầy lịch",
        value: range === "week" ? "86,4%" : range === "quarter" ? "89,1%" : "88,2%",
        meta: `+4,5% ${cmp}`,
        tone: "success"
      },
      {
        label: "Ca khám / bác sĩ",
        value: formatIntegerVi(89 * m),
        meta: `Trung bình trong kỳ`,
        tone: "secondary"
      },
      {
        label: "Đánh giá chuyên môn",
        value: "4,92/5",
        meta: `${formatIntegerVi(162 * m)} phản hồi xác thực`,
        tone: "warning"
      }
    ];
  }

  if (tab === "revenue") {
    return [
      {
        label: "Tổng doanh thu phát hành",
        value: formatMillionsVi(584 * m),
        meta: `+18% ${cmp}`,
        tone: "primary"
      },
      {
        label: "Thực thu tại phòng khám",
        value: formatMillionsVi(546 * m),
        meta: "Tỷ lệ thu hồi 93,5%",
        tone: "success"
      },
      {
        label: "Công nợ chưa tất toán",
        value: formatMillionsVi(38 * m),
        meta: `-11% ${cmp}`,
        tone: "warning"
      },
      {
        label: "Thanh toán không tiền mặt",
        value: "68,4%",
        meta: "VietQR, VNPay & Thẻ",
        tone: "secondary"
      }
    ];
  }

  if (tab === "customers") {
    return [
      {
        label: "Bệnh nhân mới đăng ký",
        value: formatIntegerVi(318 * m),
        meta: `+15% ${cmp}`,
        tone: "primary"
      },
      {
        label: "Tỷ lệ bệnh nhân tái khám",
        value: range === "custom" ? "64,8%" : "61,5%",
        meta: `+3,2% ${cmp}`,
        tone: "success"
      },
      {
        label: "Đặt lịch qua Website",
        value: "58,2%",
        meta: "Tăng mạnh kênh đặt nhanh",
        tone: "secondary"
      },
      {
        label: "Điểm hài lòng NPS",
        value: "4,89/5",
        meta: `${formatIntegerVi(184 * m)} lượt đánh giá`,
        tone: "warning"
      }
    ];
  }

  // Default: overview
  return [
    {
      label: "Tổng lịch hẹn",
      value: formatIntegerVi(1248 * m),
      meta: `+12% ${cmp}`,
      tone: "primary"
    },
    {
      label: "Doanh thu",
      value: formatMillionsVi(584 * m),
      meta: `+18% ${cmp}`,
      tone: "success"
    },
    {
      label: "Tỷ lệ vắng mặt",
      value: range === "week" ? "2,8%" : range === "quarter" ? "3,5%" : range === "custom" ? "3,4%" : "3,2%",
      meta: `-0,4% ${cmp}`,
      tone: "warning"
    },
    {
      label: "Mức độ hài lòng",
      value: range === "custom" ? "4,89/5" : "4,87/5",
      meta: `${formatIntegerVi(184 * m)} lượt đánh giá`,
      tone: "secondary"
    }
  ];
}

const MEDICAL_CHART_COLORS = ["#0D9488", "#0284C7", "#10B981", "#6366F1", "#F59E0B"] as const;

export function buildServiceShareData(
  range: ReportsAnalyticsRange["value"] = "month",
  tab: ReportsAnalyticsTabValue = "overview"
): ServiceShareItem[] {
  const m = RANGE_MULTIPLIER[range];

  const presets: Record<ReportsAnalyticsTabValue, ReadonlyArray<{ id: string; label: string; baseCount: number }>> = {
    overview: [
      { id: "general", label: "Khám tổng quát & Nội khoa", baseCount: 412 },
      { id: "cardio", label: "Tim mạch & Huyết áp", baseCount: 276 },
      { id: "lab", label: "Xét nghiệm & Chẩn đoán hình ảnh", baseCount: 248 },
      { id: "pediatrics", label: "Nhi khoa & Tiêm chủng", baseCount: 186 },
      { id: "dental", label: "Răng Hàm Mặt & Tai Mũi Họng", baseCount: 126 }
    ],
    appointments: [
      { id: "web", label: "Đặt lịch trực tuyến (Website)", baseCount: 540 },
      { id: "walkin", label: "Tiếp đón trực tiếp tại quầy", baseCount: 330 },
      { id: "hotline", label: "Đặt qua tổng đài 1900 8668", baseCount: 218 },
      { id: "followup", label: "Tái khám theo hẹn bác sĩ", baseCount: 112 },
      { id: "zalo", label: "Đặt qua Zalo OA", baseCount: 48 }
    ],
    services: [
      { id: "pkg-basic", label: "Gói khám sức khỏe tổng quát", baseCount: 368 },
      { id: "ultrasound", label: "Siêu âm 4D & Điện tâm đồ", baseCount: 284 },
      { id: "blood-panel", label: "Xét nghiệm sinh hóa máu", baseCount: 256 },
      { id: "ent", label: "Nội soi Tai Mũi Họng", baseCount: 194 },
      { id: "derma", label: "Khám Da liễu chuyên sâu", baseCount: 146 }
    ],
    doctors: [
      { id: "doc-nhi", label: "BS. CKI Lê Thảo Nhi (Nội tổng quát)", baseCount: 318 },
      { id: "doc-tung", label: "BS. CKI Võ Thanh Tùng (Tim mạch)", baseCount: 286 },
      { id: "doc-hanh", label: "BS. CKII Trần Minh Hạnh (Nhi khoa)", baseCount: 242 },
      { id: "doc-minh", label: "ThS. BS Nguyễn Quang Minh (Tai Mũi Họng)", baseCount: 214 },
      { id: "doc-lan", label: "BS. CKI Đỗ Phương Lan (Da liễu)", baseCount: 188 }
    ],
    revenue: [
      { id: "rev-pkg", label: "Gói khám định kỳ & Doanh nghiệp", baseCount: 215 },
      { id: "rev-diag", label: "Xét nghiệm & Chẩn đoán hình ảnh", baseCount: 152 },
      { id: "rev-spec", label: "Khám chuyên khoa", baseCount: 108 },
      { id: "rev-proc", label: "Thủ thuật ngoại trú", baseCount: 68 },
      { id: "rev-med", label: "Nhà thuốc & Vật tư y tế", baseCount: 41 }
    ],
    customers: [
      { id: "age-25-40", label: "Nhóm tuổi 25 – 40 (Văn phòng)", baseCount: 462 },
      { id: "age-41-60", label: "Nhóm tuổi 41 – 60 (Tầm soát)", baseCount: 334 },
      { id: "age-0-14", label: "Trẻ em 0 – 14 tuổi (Nhi khoa)", baseCount: 226 },
      { id: "age-60-plus", label: "Người cao tuổi trên 60", baseCount: 148 },
      { id: "age-15-24", label: "Học sinh, sinh viên 15 – 24", baseCount: 78 }
    ]
  };

  const rows = presets[tab].map((row) => ({
    ...row,
    count: Math.max(1, Math.round(row.baseCount * m))
  }));
  const total = rows.reduce((sum, item) => sum + item.count, 0) || 1;

  return rows.map((row, idx) => ({
    id: row.id,
    label: row.label,
    count: row.count,
    percentage: Math.round((row.count / total) * 1000) / 10,
    color: MEDICAL_CHART_COLORS[idx % MEDICAL_CHART_COLORS.length]
  }));
}

export function buildMonthlyTrendData(
  range: ReportsAnalyticsRange["value"] = "month",
  tab: ReportsAnalyticsTabValue = "overview"
): MonthlyTrendPoint[] {
  const baseVisits = [780, 845, 920, 890, 965, 1040, 1015, 1110, 1085, 1160, 1210, 1248];
  const tabFactor: Record<ReportsAnalyticsTabValue, number> = {
    overview: 1,
    appointments: 1.04,
    services: 0.92,
    doctors: 0.88,
    revenue: 1.12,
    customers: 0.78
  };
  const rangeShift: Record<ReportsAnalyticsRange["value"], number> = {
    week: 0.94,
    month: 1,
    quarter: 1.06,
    custom: 1.1
  };
  const factor = tabFactor[tab] * rangeShift[range];

  return baseVisits.map((base, idx) => {
    const visits = Math.round(base * factor);
    const revenueMillions = Math.round(visits * 0.468);
    return {
      month: `T${idx + 1}`,
      fullLabel: `Tháng ${idx + 1}/2026`,
      visits,
      revenueMillions
    };
  });
}

export function formatReportScopeLabel(reportKey: string): string {
  const found = reportsAnalyticsTabs.find((item) => item.value === reportKey);
  return found?.label ?? "Tổng quan";
}

export function formatReportRangeLabel(rangeKey: string): string {
  const found = reportsAnalyticsRanges.find((item) => item.value === rangeKey);
  return found?.label ?? "Tháng này";
}

function escapeCsvCell(value: string): string {
  const normalized = value.replace(/\r?\n/g, " ").trim();
  if (!/[",]/.test(normalized)) {
    return normalized;
  }

  return `"${normalized.replace(/"/g, '""')}"`;
}

const METRIC_TONE_LABELS: Record<ReportsMetricTone, string> = {
  primary: "Chỉ số chính",
  success: "Tăng trưởng",
  warning: "Cần theo dõi",
  secondary: "Chất lượng"
};

export function buildReportsAnalyticsCsv(input: ReportsAnalyticsCsvInput): string {
  const rows = [
    ["Phân mục báo cáo", input.tabLabel],
    ["Kỳ thống kê", input.rangeLabel],
    [],
    ["Chỉ số", "Giá trị", "So sánh / Ghi chú", "Nhóm"],
    ...input.metrics.map((metric) => [
      metric.label,
      metric.value,
      metric.meta,
      METRIC_TONE_LABELS[metric.tone] ?? metric.tone
    ])
  ];

  return rows.map((row) => row.map(escapeCsvCell).join(",")).join("\n");
}

export function buildReportsAnalyticsExportFileName(
  tab: ReportsAnalyticsTabValue,
  range: ReportsAnalyticsRange["value"]
): string {
  return `clinic-reports-${tab}-${range}.csv`;
}
