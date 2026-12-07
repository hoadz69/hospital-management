import {
  createOwnerOperationsClient,
  type OwnerOperationsClient as RealOwnerOperationsClient,
  type OwnerTemplatesQuery
} from "@clinic-saas/api-client";
import type {
  OwnerAuditLogEntry,
  OwnerAuditLogListResponse,
  OwnerAuditLogQuery,
  OwnerInfrastructureNodeHealth,
  OwnerMicroserviceHealth,
  OwnerMonitoringHealthQuery,
  OwnerMonitoringHealthResponse,
  OwnerPlatformSettings,
  OwnerTemplateLibraryItem,
  OwnerTemplateListResponse,
  UpdateOwnerPlatformSettingsRequest
} from "@clinic-saas/shared-types";
import { buildOwnerAuthHeaders, ownerApiContext, refreshOwnerAccessToken } from "./ownerApiContext";

export type OwnerOperationsClientMode = "auto" | "real" | "mock";

export type OwnerDataSource = "api" | "mock";

export type OwnerOperationsResult<T> =
  | {
      data: T;
      source: "api";
      errorMessage?: undefined;
    }
  | {
      data: T;
      source: "mock";
      errorMessage?: string;
    };

export type OwnerOperationsService = {
  listTemplates(query?: OwnerTemplatesQuery): Promise<OwnerOperationsResult<OwnerTemplateListResponse>>;
  listAuditLogs(query?: OwnerAuditLogQuery): Promise<OwnerOperationsResult<OwnerAuditLogListResponse>>;
  getMonitoringHealth(
    query?: OwnerMonitoringHealthQuery
  ): Promise<OwnerOperationsResult<OwnerMonitoringHealthResponse>>;
  getPlatformSettings(): Promise<OwnerOperationsResult<OwnerPlatformSettings>>;
  updatePlatformSettings(
    payload: UpdateOwnerPlatformSettingsRequest
  ): Promise<OwnerOperationsResult<OwnerPlatformSettings>>;
};

export type CreateAppOwnerOperationsClientOptions = {
  baseUrl?: string;
  mode?: OwnerOperationsClientMode;
  fallbackToMock?: boolean;
  ownerRole: string;
};

const MOCK_TEMPLATES: OwnerTemplateLibraryItem[] = [
  {
    templateKey: "dental-smile",
    name: "Nha khoa",
    specialty: "Răng Hàm Mặt & Thẩm mỹ",
    tagline: "Tối ưu cho bảng giá bọc sứ, niềng răng, thư viện trước-sau và đặt lịch nha sĩ nhanh.",
    primaryColor: "#0D9488",
    accentColor: "#14B8A6",
    surfaceTint: "#F0FDFA",
    defaultModules: ["website", "booking", "catalog", "payments", "notifications"],
    activeTenantCount: 6,
    version: "3.2",
    featured: true,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Khu vực đầu trang: đặt lịch nhanh", "Bảng giá dịch vụ nha khoa", "Đội ngũ bác sĩ", "Thư viện ca lâm sàng"],
    previewImageUrl: "/assets/templates/dental-smile-preview.webp"
  },
  {
    templateKey: "optic-care",
    name: "Nhãn khoa",
    specialty: "Khám mắt & Phẫu thuật khúc xạ",
    tagline: "Bố cục tương phản cao dễ đọc, nhấn mạnh quy trình đo khúc xạ, Lasik và lịch tái khám.",
    primaryColor: "#0284C7",
    accentColor: "#0EA5E9",
    surfaceTint: "#F0F9FF",
    defaultModules: ["website", "booking", "catalog", "reports", "notifications"],
    activeTenantCount: 4,
    version: "3.2",
    featured: false,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Khu vực đầu trang: tầm soát thị lực", "Gói khám khúc xạ", "Thiết bị chẩn đoán", "Hỏi đáp phẫu thuật"],
    previewImageUrl: "/assets/templates/optic-care-preview.webp"
  },
  {
    templateKey: "happy-kids",
    name: "Nhi khoa",
    specialty: "Chăm sóc trẻ em & Tiêm chủng",
    tagline: "Tông màu thân thiện gia đình, nổi bật lịch tiêm vắc-xin, khám hô hấp và khung giờ bác sĩ nhi.",
    primaryColor: "#0D9488",
    accentColor: "#F59E0B",
    surfaceTint: "#F0FDFA",
    defaultModules: ["website", "booking", "catalog", "notifications"],
    activeTenantCount: 5,
    version: "3.1",
    featured: true,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Khu vực đầu trang: lịch tiêm chủng", "Gói khám định kỳ bé", "Bác sĩ nhi tận tâm", "Cẩm nang phụ huynh"],
    previewImageUrl: "/assets/templates/happy-kids-preview.webp"
  },
  {
    templateKey: "medicore-general",
    name: "Đa khoa",
    specialty: "Phòng khám Đa khoa tiêu chuẩn",
    tagline: "Cấu trúc đa chuyên khoa linh hoạt, hỗ trợ tìm bác sĩ theo khoa, gói khám sức khỏe doanh nghiệp.",
    primaryColor: "#0F766E",
    accentColor: "#10B981",
    surfaceTint: "#F8FAFC",
    defaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
    activeTenantCount: 8,
    version: "3.2",
    featured: true,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Khu vực đầu trang: tìm chuyên khoa", "Danh mục 8 chuyên khoa", "Gói khám tổng quát", "Hướng dẫn bảo hiểm"],
    previewImageUrl: "/assets/templates/medicore-general-preview.webp"
  },
  {
    templateKey: "derma-glow",
    name: "Da liễu",
    specialty: "Da liễu điều trị & Thẩm mỹ nội khoa",
    tagline: "Thiết kế tinh giản hiện đại cho liệu trình trị mụn, laser, chăm sóc da chuẩn y khoa.",
    primaryColor: "#0891B2",
    accentColor: "#14B8A6",
    surfaceTint: "#ECFEFF",
    defaultModules: ["website", "booking", "catalog", "payments"],
    activeTenantCount: 3,
    version: "3.1",
    featured: false,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Khu vực đầu trang: phác đồ da liễu", "Liệu trình chuyên sâu", "Công nghệ Laser", "Đánh giá khách hàng"],
    previewImageUrl: "/assets/templates/derma-glow-preview.webp"
  },
  {
    templateKey: "custom-canvas",
    name: "Tùy chỉnh",
    specialty: "Khung trắng mở rộng cho chuỗi phòng khám",
    tagline: "Cho phép đội ngũ thiết kế hoặc chuỗi phòng khám quy mô lớn tự lắp ghép khối nội dung theo bộ nhận diện thương hiệu riêng.",
    primaryColor: "#0F172A",
    accentColor: "#0D9488",
    surfaceTint: "#F1F5F9",
    defaultModules: ["website", "booking", "catalog", "payments", "reports", "notifications"],
    activeTenantCount: 1,
    version: "3.2",
    featured: false,
    supportedModes: ["full", "style-only", "content-only"],
    sections: ["Bố cục kéo-thả tự do", "Bộ nhận diện thương hiệu riêng", "Đầu trang & Chân trang tùy biến", "Quản trị nội dung đa trang"],
    previewImageUrl: "/assets/templates/custom-canvas-preview.webp"
  }
];

const MOCK_AUDIT_ENTRIES: OwnerAuditLogEntry[] = [
  {
    id: "aud-2026-9001",
    occurredAtUtc: "2026-05-10T07:28:11.000Z",
    action: "tenant.created",
    actionLabel: "Tạo tenant",
    severity: "info",
    tenantId: "11111111-1111-1111-1111-111111111001",
    tenantSlug: "nhakhoa-anhduong",
    tenantName: "Nha khoa Ánh Dương",
    actor: "owner.linh@clinicos.vn",
    actorRole: "OwnerSuperAdmin",
    correlationId: "corr-9b42e10a",
    retentionPolicy: "90d-linear",
    summary: "Khởi tạo phòng khám mới gói Growth và cấp subdomain mặc định.",
    payload: {
      eventType: "tenant.created",
      tenantSlug: "nhakhoa-anhduong",
      planCode: "growth",
      defaultDomain: "nhakhoa-anhduong.clinicos.vn",
      enabledModules: ["website", "booking", "catalog", "notifications"],
      ownerEmail: "o***@anhduongdental.vn"
    }
  },
  {
    id: "aud-2026-9002",
    occurredAtUtc: "2026-05-10T07:15:40.000Z",
    action: "plan.changed",
    actionLabel: "Đổi gói dịch vụ",
    severity: "warning",
    tenantId: "11111111-1111-1111-1111-111111111002",
    tenantSlug: "mat-saigon",
    tenantName: "Bệnh viện Mắt Sài Gòn Clinic",
    actor: "owner.hoang@clinicos.vn",
    actorRole: "OwnerSuperAdmin",
    correlationId: "corr-7d81c402",
    retentionPolicy: "90d-linear",
    summary: "Nâng cấp từ Growth lên Premium, hiệu lực chu kỳ gia hạn kế tiếp.",
    payload: {
      eventType: "plan.changed",
      tenantSlug: "mat-saigon",
      fromPlan: "growth",
      toPlan: "premium",
      mrrDeltaUsd: 70,
      effectiveAtUtc: "2026-06-01T00:00:00Z",
      auditReason: "Yêu cầu bổ sung module báo cáo & thanh toán nâng cao"
    }
  },
  {
    id: "aud-2026-9003",
    occurredAtUtc: "2026-05-10T06:52:09.000Z",
    action: "domain.dns_verified",
    actionLabel: "Xác minh DNS",
    severity: "warning",
    tenantId: "11111111-1111-1111-1111-111111111003",
    tenantSlug: "clinic-an-khang",
    tenantName: "Phòng khám Đa khoa An Khang",
    actor: "owner-super-admin",
    actorRole: "OwnerSuperAdmin",
    correlationId: "corr-5a19f911",
    retentionPolicy: "90d-linear",
    summary: "Kiểm tra lại bản ghi xác minh cho tên miền riêng của phòng khám và tự động lên lịch kiểm tra lại.",
    payload: {
      eventType: "domain.dns_verified",
      domainName: "ankhang.clinicos.vn",
      recordType: "TXT",
      host: "_clinicos.ankhang.clinicos.vn",
      result: "pending",
      retryCount: 1,
      nextRetryMinutes: 15
    }
  },
  {
    id: "aud-2026-9004",
    occurredAtUtc: "2026-05-10T06:20:33.000Z",
    action: "billing.refund_intent",
    actionLabel: "Yêu cầu hoàn tiền",
    severity: "critical",
    tenantId: "11111111-1111-1111-1111-111111111004",
    tenantSlug: "dalieu-minhtam",
    tenantName: "Phòng khám Da liễu Minh Tâm",
    actor: "finance.owner@clinicos.vn",
    actorRole: "OwnerBillingAdmin",
    correlationId: "corr-3c08a650",
    retentionPolicy: "6y-hipaa",
    summary: "Tạo yêu cầu hoàn tiền 725.000 ₫ cho hóa đơn INV-2026-05-005 vào hàng đợi phê duyệt.",
    payload: {
      eventType: "billing.refund_intent",
      invoiceCode: "INV-2026-05-005",
      refundAmountVnd: 725000,
      providerMode: "controlled-outbox",
      outboxStatus: "queued-for-approval",
      maskedCardLast4: "****"
    }
  },
  {
    id: "aud-2026-9005",
    occurredAtUtc: "2026-05-10T05:47:18.000Z",
    action: "patient.pii_access",
    actionLabel: "Truy cập dữ liệu PII",
    severity: "critical",
    tenantId: "11111111-1111-1111-1111-111111111005",
    tenantSlug: "medicare-demo",
    tenantName: "Phòng khám Đa khoa MediCare+",
    actor: "dr.minhtam@medicare-demo.vn",
    actorRole: "ClinicDoctor",
    correlationId: "corr-1e74d209",
    retentionPolicy: "6y-hipaa",
    summary: "Xem hồ sơ tiền sử bệnh lý & bảo hiểm bệnh nhân pat-001 (đã tự động che thông tin nhạy cảm trong log).",
    payload: {
      eventType: "patient.pii_access",
      tenantSlug: "medicare-demo",
      patientId: "pat-001",
      accessedFields: ["insuranceNumber", "medicalBackground", "emergencyContact"],
      redactedNationalId: "***-***-849",
      hipaaArchiveTier: "6-year-worm-encrypted"
    }
  }
];

const MOCK_SERVICES: OwnerMicroserviceHealth[] = [
  {
    id: "api-gateway",
    name: "api-gateway",
    displayName: "YARP API Gateway",
    group: "gateway",
    groupLabel: "Cổng & Realtime",
    runtime: ".NET 9",
    port: 5018,
    status: "healthy",
    latencyMs: 42,
    errorRatePercent: 0.02,
    uptimePercent: 99.98,
    note: "Định tuyến đa tenant, rate limit & X-Tenant-Id guard",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "realtime-gateway",
    name: "realtime-gateway",
    displayName: "SignalR Realtime Gateway",
    group: "gateway",
    groupLabel: "Cổng & Realtime",
    runtime: ".NET 9",
    port: 5035,
    status: "healthy",
    latencyMs: 28,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "WebSocket / SignalR đẩy lịch hẹn & thông báo trực tiếp",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "identity-service",
    name: "identity-service",
    displayName: "Identity & RBAC Service",
    group: "core",
    groupLabel: "Nền tảng lõi",
    runtime: ".NET 9",
    port: 5283,
    status: "healthy",
    latencyMs: 36,
    errorRatePercent: 0.01,
    uptimePercent: 99.99,
    note: "JWT phát hành theo tenant, RBAC Owner/Clinic Admin",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "tenant-service",
    name: "tenant-service",
    displayName: "Tenant & Plan Service",
    group: "core",
    groupLabel: "Nền tảng lõi",
    runtime: ".NET 9",
    port: 5006,
    status: "healthy",
    latencyMs: 39,
    errorRatePercent: 0.0,
    uptimePercent: 99.99,
    note: "Vòng đời phòng khám, entitlement module & onboarding",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "domain-service",
    name: "domain-service",
    displayName: "Domain & SSL Service",
    group: "core",
    groupLabel: "Nền tảng lõi",
    runtime: ".NET 9",
    port: 5020,
    status: "degraded",
    latencyMs: 118,
    errorRatePercent: 0.14,
    uptimePercent: 99.84,
    note: "Đang xử lý 2 tên miền retry DNS & 3 ACME SSL pending",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "website-cms-service",
    name: "website-cms-service",
    displayName: "Website CMS Service",
    group: "core",
    groupLabel: "Nền tảng lõi",
    runtime: ".NET 9",
    port: 5010,
    status: "healthy",
    latencyMs: 54,
    errorRatePercent: 0.02,
    uptimePercent: 99.96,
    note: "MongoDB snapshot, Website Builder & publish history",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "template-service",
    name: "template-service",
    displayName: "Template Service",
    group: "core",
    groupLabel: "Nền tảng lõi",
    runtime: ".NET 9",
    port: 5011,
    status: "healthy",
    latencyMs: 31,
    errorRatePercent: 0.0,
    uptimePercent: 99.98,
    note: "Thư viện giao diện mẫu & xem trước thay đổi áp dụng",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "catalog-service",
    name: "catalog-service",
    displayName: "Service & Doctor Catalog",
    group: "clinical",
    groupLabel: "Lâm sàng",
    runtime: ".NET 9",
    port: 5030,
    status: "healthy",
    latencyMs: 33,
    errorRatePercent: 0.0,
    uptimePercent: 99.98,
    note: "Danh mục dịch vụ khám, chuyên khoa & lịch làm việc bác sĩ",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "booking-service",
    name: "booking-service",
    displayName: "Appointment Booking Service",
    group: "clinical",
    groupLabel: "Lâm sàng",
    runtime: ".NET 9",
    port: 5031,
    status: "healthy",
    latencyMs: 49,
    errorRatePercent: 0.03,
    uptimePercent: 99.96,
    note: "Khóa slot nguyên tử, xác nhận lịch khám & audit trail",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "customer-service",
    name: "customer-service",
    displayName: "Patient & CRM Service",
    group: "clinical",
    groupLabel: "Lâm sàng",
    runtime: ".NET 9",
    port: 5032,
    status: "healthy",
    latencyMs: 44,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "Hồ sơ bệnh nhân, BHYT, liên hệ khẩn & kiểm toán PII",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "billing-service",
    name: "billing-service",
    displayName: "SaaS Billing & Ledger Service",
    group: "commerce",
    groupLabel: "Thương mại & Báo cáo",
    runtime: ".NET 9",
    port: 5033,
    status: "healthy",
    latencyMs: 47,
    errorRatePercent: 0.01,
    uptimePercent: 99.97,
    note: "Hóa đơn gói SaaS, refund ledger & provider outbox",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "notification-service",
    name: "notification-service",
    displayName: "Notification Worker Service",
    group: "commerce",
    groupLabel: "Thương mại & Báo cáo",
    runtime: ".NET 9",
    port: 5034,
    status: "healthy",
    latencyMs: 61,
    errorRatePercent: 0.04,
    uptimePercent: 99.94,
    note: "Dịch vụ gửi thông báo nhắc lịch & hóa đơn tự động",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  },
  {
    id: "report-service",
    name: "report-service",
    displayName: "Analytics & Reporting Service",
    group: "commerce",
    groupLabel: "Thương mại & Báo cáo",
    runtime: ".NET 9",
    port: 5037,
    status: "healthy",
    latencyMs: 74,
    errorRatePercent: 0.02,
    uptimePercent: 99.95,
    note: "Tổng hợp KPI cross-tenant, MRR & xuất báo cáo CSV",
    checkedAtUtc: "2026-05-10T07:30:00.000Z"
  }
];

const MOCK_INFRASTRUCTURE: OwnerInfrastructureNodeHealth[] = [
  {
    name: "Cơ sở dữ liệu chính",
    engine: "Hệ quản trị dữ liệu trung tâm",
    status: "unprobed",
    metricLabel: "Trạng thái kiểm tra",
    metricValue: "Chờ kiểm tra chuyên sâu",
    detail: "Lưu trữ hồ sơ phòng khám, bệnh nhân, lịch hẹn và giao dịch vận hành."
  },
  {
    name: "Kho nội dung Website",
    engine: "Hệ thống lưu trữ nội dung trang",
    status: "unprobed",
    metricLabel: "Trạng thái kiểm tra",
    metricValue: "Chờ kiểm tra chuyên sâu",
    detail: "Lưu trữ giao diện website, banner, bài viết và lịch sử xuất bản của phòng khám."
  },
  {
    name: "Bộ nhớ đệm phiên",
    engine: "Tầng tăng tốc phản hồi & phiên",
    status: "unprobed",
    metricLabel: "Trạng thái kiểm tra",
    metricValue: "Chờ kiểm tra chuyên sâu",
    detail: "Tăng tốc độ tải trang và đồng bộ thông báo thời gian thực cho các quầy tiếp đón."
  },
  {
    name: "Hàng đợi sự kiện",
    engine: "Tầng xử lý sự kiện nền",
    status: "unprobed",
    metricLabel: "Trạng thái kiểm tra",
    metricValue: "Chờ kiểm tra chuyên sâu",
    detail: "Điều phối đồng bộ sự kiện đặt lịch, hóa đơn và thông báo giữa các dịch vụ."
  }
];

export function createDefaultPlatformSettings(): OwnerPlatformSettings {
  return {
    defaultSubdomainSuffix: "clinicos.vn",
    cnameTarget: "edge.clinicos.vn",
    txtVerifyPrefix: "_clinicos",
    autoSslEnabled: true,
    linearAuditDays: 90,
    hipaaArchiveYears: 6,
    maskPiiPayload: true,
    requireAuditReason: true,
    paymentProviders: [
      {
        id: "pay-vnpay",
        name: "VNPay QR / Gateway",
        channel: "Thanh toán nội địa VN",
        enabled: false,
        modeNote: "Chế độ kiểm soát an toàn · Chưa nạp khóa kết nối môi trường thật"
      },
      {
        id: "pay-momo",
        name: "Ví MoMo Business",
        channel: "Ví điện tử",
        enabled: false,
        modeNote: "Chế độ kiểm soát an toàn · Chưa nạp khóa kết nối môi trường thật"
      },
      {
        id: "pay-vietqr",
        name: "VietQR Napas 24/7",
        channel: "Chuyển khoản đối soát",
        enabled: true,
        modeNote: "Bật đối soát nội bộ ở chế độ an toàn"
      },
      {
        id: "pay-stripe",
        name: "Stripe Billing (Quốc tế)",
        channel: "Thẻ quốc tế",
        enabled: false,
        modeNote: "Chế độ kiểm soát an toàn · Chỉ kích hoạt khi gắn khóa hạ tầng"
      }
    ],
    notificationWorkers: [
      {
        id: "notif-email",
        name: "Dịch vụ gửi Email",
        channel: "Hóa đơn & xác nhận lịch khám",
        enabled: true,
        modeNote: "Chế độ an toàn · Ghi nhận hàng đợi nội bộ, không gửi thư thật ra ngoài"
      },
      {
        id: "notif-sms",
        name: "Dịch vụ SMS Brandname",
        channel: "Mã OTP & nhắc lịch khám",
        enabled: false,
        modeNote: "Chế độ an toàn · Tắt gửi nhà mạng cho tới khi cấu hình môi trường vận hành"
      },
      {
        id: "notif-zns",
        name: "Dịch vụ Zalo OA ZNS",
        channel: "Chăm sóc khách hàng phòng khám",
        enabled: false,
        modeNote: "Chế độ an toàn · Chờ cấu hình kết nối OA từ từng phòng khám"
      },
      {
        id: "notif-realtime",
        name: "Thông báo thời gian thực (SignalR)",
        channel: "Đẩy thông báo tức thì cho phòng khám",
        enabled: true,
        modeNote: "Hoạt động nội bộ qua Redis, không phụ thuộc nhà cung cấp bên ngoài"
      }
    ],
    updatedAtUtc: "2026-05-10T07:30:00.000Z",
    updatedBy: null,
    lastAuditReason: null,
    source: "offline-mock"
  };
}

function getMode(value: string | undefined): OwnerOperationsClientMode {
  if (value === "real" || value === "mock" || value === "auto") {
    return value;
  }

  return "auto";
}

function hasBaseUrl(value: string | undefined): value is string {
  return typeof value === "string" && value.trim() !== "";
}

function toErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "Không thể kết nối API Owner Operations.";
}

function createMockOperationsHandlers() {
  let mockPlatformSettings = createDefaultPlatformSettings();

  return {
    async listTemplates(query?: OwnerTemplatesQuery): Promise<OwnerTemplateListResponse> {
      const search = query?.search?.trim().toLowerCase() ?? "";
      const specialty = query?.specialty?.trim().toLowerCase() ?? "";

      const items = MOCK_TEMPLATES.filter((item) => {
        if (specialty && specialty !== "all" && item.specialty.toLowerCase() !== specialty) {
          return false;
        }
        if (!search) {
          return true;
        }
        return [item.templateKey, item.name, item.specialty, item.tagline].some((field) =>
          field.toLowerCase().includes(search)
        );
      }).map((item) => ({
        ...item,
        defaultModules: [...item.defaultModules],
        supportedModes: [...item.supportedModes],
        sections: [...item.sections]
      }));

      return {
        items,
        totalTemplates: MOCK_TEMPLATES.length,
        totalActiveTenants: MOCK_TEMPLATES.reduce((sum, item) => sum + item.activeTenantCount, 0),
        source: "offline-mock"
      };
    },

    async listAuditLogs(query?: OwnerAuditLogQuery): Promise<OwnerAuditLogListResponse> {
      const severity = query?.severity;
      const action = query?.action;
      const tenant = query?.tenant?.trim().toLowerCase() ?? "";
      const search = query?.search?.trim().toLowerCase() ?? "";
      const limit = query?.limit ?? 50;
      const offset = query?.offset ?? 0;

      const filtered = MOCK_AUDIT_ENTRIES.filter((entry) => {
        if (severity && severity !== "all" && entry.severity !== severity) {
          return false;
        }
        if (action && action !== "all" && entry.action !== action) {
          return false;
        }
        if (
          tenant &&
          ![entry.tenantId ?? "", entry.tenantSlug, entry.tenantName].some((field) =>
            field.toLowerCase().includes(tenant)
          )
        ) {
          return false;
        }
        if (
          search &&
          ![
            entry.tenantName,
            entry.tenantSlug,
            entry.actor,
            entry.correlationId ?? "",
            entry.summary,
            entry.actionLabel
          ].some((field) => field.toLowerCase().includes(search))
        ) {
          return false;
        }
        return true;
      });

      const paged = filtered.slice(offset, offset + limit).map((entry) => ({
        ...entry,
        payload: { ...entry.payload }
      }));

      return {
        items: paged,
        total: filtered.length,
        limit,
        offset,
        criticalCount: filtered.filter((entry) => entry.severity === "critical").length,
        piiAccessCount: filtered.filter((entry) => entry.action === "patient.pii_access").length,
        source: "offline-mock"
      };
    },

    async getMonitoringHealth(query?: OwnerMonitoringHealthQuery): Promise<OwnerMonitoringHealthResponse> {
      const group = query?.group;
      const status = query?.status;
      const search = query?.search?.trim().toLowerCase() ?? "";

      const filtered = MOCK_SERVICES.filter((svc) => {
        if (group && group !== "all" && svc.group !== group) {
          return false;
        }
        if (status && status !== "all" && svc.status !== status) {
          return false;
        }
        if (
          search &&
          ![svc.name, svc.displayName, svc.note, svc.groupLabel].some((field) =>
            field.toLowerCase().includes(search)
          )
        ) {
          return false;
        }
        return true;
      }).map((svc) => ({ ...svc }));

      const avgErrorRate =
        filtered.length === 0
          ? 0
          : Number(
              (
                filtered.reduce((sum, svc) => sum + svc.errorRatePercent, 0) / filtered.length
              ).toFixed(2)
            );

      return {
        overallStatus: "degraded",
        healthyCount: filtered.filter((svc) => svc.status === "healthy").length,
        degradedCount: filtered.filter((svc) => svc.status === "degraded").length,
        offlineCount: filtered.filter((svc) => svc.status === "offline").length,
        totalCount: filtered.length,
        gatewayLatencyMs: 42,
        averageErrorRatePercent: avgErrorRate,
        checkedAtUtc: new Date().toISOString(),
        services: filtered,
        infrastructure: MOCK_INFRASTRUCTURE.map((node) => ({ ...node })),
        source: "offline-mock"
      };
    },

    async getPlatformSettings(): Promise<OwnerPlatformSettings> {
      return {
        ...mockPlatformSettings,
        paymentProviders: mockPlatformSettings.paymentProviders.map((item) => ({ ...item })),
        notificationWorkers: mockPlatformSettings.notificationWorkers.map((item) => ({ ...item }))
      };
    },

    async updatePlatformSettings(
      payload: UpdateOwnerPlatformSettingsRequest
    ): Promise<OwnerPlatformSettings> {
      mockPlatformSettings = {
        defaultSubdomainSuffix: payload.defaultSubdomainSuffix,
        cnameTarget: payload.cnameTarget,
        txtVerifyPrefix: payload.txtVerifyPrefix,
        autoSslEnabled: payload.autoSslEnabled,
        linearAuditDays: payload.linearAuditDays,
        hipaaArchiveYears: payload.hipaaArchiveYears,
        maskPiiPayload: payload.maskPiiPayload,
        requireAuditReason: payload.requireAuditReason,
        paymentProviders: payload.paymentProviders.map((item) => ({ ...item })),
        notificationWorkers: payload.notificationWorkers.map((item) => ({ ...item })),
        updatedAtUtc: new Date().toISOString(),
        updatedBy: "offline-preview",
        lastAuditReason: payload.auditReason,
        source: "offline-mock"
      };

      return {
        ...mockPlatformSettings,
        paymentProviders: mockPlatformSettings.paymentProviders.map((item) => ({ ...item })),
        notificationWorkers: mockPlatformSettings.notificationWorkers.map((item) => ({ ...item }))
      };
    }
  };
}

export function createAppOwnerOperationsClient(
  options: CreateAppOwnerOperationsClientOptions
): OwnerOperationsService {
  const mode = options.mode ?? "auto";
  const mockHandlers = createMockOperationsHandlers();

  if (mode === "mock" || (!hasBaseUrl(options.baseUrl) && mode === "auto")) {
    return {
      async listTemplates(query) {
        return { data: await mockHandlers.listTemplates(query), source: "mock" };
      },
      async listAuditLogs(query) {
        return { data: await mockHandlers.listAuditLogs(query), source: "mock" };
      },
      async getMonitoringHealth(query) {
        return { data: await mockHandlers.getMonitoringHealth(query), source: "mock" };
      },
      async getPlatformSettings() {
        return { data: await mockHandlers.getPlatformSettings(), source: "mock" };
      },
      async updatePlatformSettings(payload) {
        return { data: await mockHandlers.updatePlatformSettings(payload), source: "mock" };
      }
    };
  }

  if (!hasBaseUrl(options.baseUrl)) {
    throw new Error("Owner operations API baseUrl is required in real mode.");
  }

  const realClient: RealOwnerOperationsClient = createOwnerOperationsClient({
    baseUrl: options.baseUrl,
    ownerRole: options.ownerRole,
    headers: () => buildOwnerAuthHeaders(),
    refreshAccessToken: () => refreshOwnerAccessToken(options.baseUrl)
  });
  const fallbackToMock = options.fallbackToMock ?? mode === "auto";

  async function withFallback<T>(
    operation: (client: RealOwnerOperationsClient) => Promise<T>,
    fallback: () => Promise<T>
  ): Promise<OwnerOperationsResult<T>> {
    try {
      const data = await operation(realClient);
      return { data, source: "api" };
    } catch (error) {
      if (fallbackToMock) {
        const data = await fallback();
        return {
          data,
          source: "mock",
          errorMessage: toErrorMessage(error)
        };
      }

      throw error;
    }
  }

  return {
    listTemplates(query) {
      return withFallback(
        (client) => client.listTemplates(query),
        () => mockHandlers.listTemplates(query)
      );
    },

    listAuditLogs(query) {
      return withFallback(
        (client) => client.listAuditLogs(query),
        () => mockHandlers.listAuditLogs(query)
      );
    },

    getMonitoringHealth(query) {
      return withFallback(
        (client) => client.getMonitoringHealth(query),
        () => mockHandlers.getMonitoringHealth(query)
      );
    },

    getPlatformSettings() {
      return withFallback(
        (client) => client.getPlatformSettings(),
        () => mockHandlers.getPlatformSettings()
      );
    },

    updatePlatformSettings(payload) {
      return withFallback(
        (client) => client.updatePlatformSettings(payload),
        () => mockHandlers.updatePlatformSettings(payload)
      );
    }
  };
}

export const ownerOperationsClient = createAppOwnerOperationsClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  mode: getMode(import.meta.env.VITE_OWNER_OPS_API_MODE),
  fallbackToMock: import.meta.env.VITE_OWNER_OPS_API_FALLBACK !== "false",
  ownerRole: ownerApiContext.ownerRole
});
