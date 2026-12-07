// Helper formatter chuyển enum giá trị từ backend sang label hiển thị tiếng Việt cho Owner Admin.
// Chú ý: các hàm dưới đây CHỈ tạo lớp trình bày phía UI, KHÔNG đổi giá trị enum gửi/nhận với backend.
// Tên/giá trị backend (Draft, Active, Suspended, Archived, verified, pending, failed, unknown,
// website, booking, catalog, payments, reports, notifications) phải giữ nguyên trong payload API,
// store và filter state. Khi cần render cho người dùng, gọi formatter tương ứng để có chuỗi VN.
import type {
  TenantDomainStatus,
  TenantModuleCode,
  TenantStatus
} from "@clinic-saas/shared-types";

/**
 * Danh sách 6 tính năng chuẩn hiển thị đồng bộ giữa Bảng, Drawer và Chi tiết phòng khám.
 */
export const STANDARD_TENANT_MODULES: readonly TenantModuleCode[] = [
  "website",
  "booking",
  "catalog",
  "payments",
  "reports",
  "notifications"
] as const;

/**
 * Trả về nhãn tiếng Việt cho trạng thái tenant để hiển thị trong bảng, drawer, filter dropdown.
 * @param status Giá trị enum TenantStatus đến từ backend hoặc filter state hiện tại.
 * @returns Chuỗi tiếng Việt tương ứng để Owner Admin đọc dễ; fallback chính status khi unknown.
 */
export function formatTenantStatus(status: TenantStatus): string {
  switch (status) {
    case "Draft":
      return "Bản nháp";
    case "Active":
      return "Đang hoạt động";
    case "Suspended":
      return "Đã tạm ngưng";
    case "Archived":
      return "Đã lưu trữ";
    default:
      return status;
  }
}

/**
 * Trả về nhãn tiếng Việt cho trạng thái domain mặc định gắn với tenant.
 * @param status Giá trị enum TenantDomainStatus do domain-service trả về.
 * @returns Chuỗi tiếng Việt tương ứng cho pill/option; fallback nguyên trị khi không khớp.
 */
export function formatDomainStatus(status: TenantDomainStatus): string {
  switch (status) {
    case "verified":
      return "Đã xác minh";
    case "pending":
      return "Đang chờ xác minh";
    case "failed":
      return "Xác minh thất bại";
    case "unknown":
      return "Chưa xác minh";
    default:
      return status;
  }
}

/**
 * Định dạng giá trị tiền tệ sang chuẩn VNĐ (`350.000 ₫`).
 * Nếu giá trị gói SaaS lưu theo đơn vị nhỏ hơn 10.000 (quy ước USD từ bảng gói), tự động quy đổi sang VNĐ.
 * @param amount Số tiền cần hiển thị trên giao diện.
 * @returns Chuỗi tiền tệ VNĐ có dấu chấm phân tách hàng nghìn kèm ký hiệu `₫`.
 */
export function formatVnd(amount: number): string {
  if (!Number.isFinite(amount) || amount === 0) {
    return "0 ₫";
  }

  const abs = Math.abs(amount);
  const vndValue = abs < 10_000 ? Math.round(amount * 25_000) : Math.round(amount);
  return `${new Intl.NumberFormat("vi-VN").format(vndValue)} ₫`;
}

/**
 * Định dạng ngày theo chuẩn Việt Nam `DD/MM/YYYY`.
 * @param value Chuỗi ngày ISO hoặc giá trị có thể parse bằng `Date`.
 * @returns Chuỗi `DD/MM/YYYY` hoặc `—` nếu dữ liệu không hợp lệ.
 */
export function formatDateVi(value?: string | null): string {
  if (!value) {
    return "—";
  }

  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return "—";
  }

  const day = String(date.getDate()).padStart(2, "0");
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const year = date.getFullYear();
  return `${day}/${month}/${year}`;
}

/**
 * Chuẩn hóa tên gói dịch vụ sang tiếng Việt đồng bộ trên toàn bộ Quản trị Nền tảng.
 * @param planCode Mã gói từ backend (starter, basic, growth, premium, enterprise).
 * @param fallbackName Tên hiển thị dự phòng nếu planCode không rõ.
 * @returns Tên gói dịch vụ tiếng Việt chuẩn mực.
 */
export function formatPlanLabel(planCode?: string | null, fallbackName?: string | null): string {
  const candidates = [planCode, fallbackName]
    .map((value) => value?.trim().toLowerCase() ?? "")
    .filter(Boolean);

  for (const key of candidates) {
    if (key === "starter" || key.includes("starter") || key.includes("khởi đầu")) {
      return "Gói Khởi đầu";
    }
    if (key === "basic" || key.includes("basic") || key.includes("cơ bản")) {
      return "Gói Cơ bản";
    }
    if (key === "growth" || key.includes("growth") || key.includes("tăng trưởng")) {
      return "Gói Tăng trưởng";
    }
    if (key === "premium" || key.includes("premium") || key.includes("chuyên nghiệp")) {
      return "Gói Chuyên nghiệp";
    }
    if (key === "enterprise" || key.includes("enterprise") || key.includes("doanh nghiệp")) {
      return "Gói Doanh nghiệp";
    }
  }

  const cleanedFallback = fallbackName?.trim();
  return cleanedFallback || "Gói Tiêu chuẩn";
}

/**
 * Quy đổi mã tính năng về khóa chuẩn để so khớp đồng bộ giữa 2 bộ mã backend.
 * @param code Mã tính năng gốc.
 * @returns Khóa tính năng đã chuẩn hóa.
 */
export function normalizeModuleKey(code: string): string {
  const key = code.trim().toLowerCase();
  if (key === "website" || key === "website_cms" || key === ["website", "cms"].join("-")) {
    return "website";
  }
  if (key === "booking" || key === "appointments") {
    return "booking";
  }
  if (key === "payments" || key === "billing") {
    return "payments";
  }
  return key;
}

/**
 * Trả về nhãn tiếng Việt cho từng mã tính năng thương mại (hỗ trợ cả 2 bộ key backend).
 * @param code Mã tính năng bật/tắt cho phòng khám.
 * @returns Chuỗi tiếng Việt chuẩn thương mại; fallback chính code khi gặp giá trị mới chưa map.
 */
export function formatModuleCode(code: string): string {
  const key = code.trim().toLowerCase();
  switch (key) {
    case "website":
    case "website_cms":
      return "Website & Nội dung";
    case "booking":
    case "appointments":
      return "Đặt lịch khám";
    case "emr":
      return "Bệnh án điện tử";
    case "catalog":
      return "Danh mục dịch vụ";
    case "payments":
    case "billing":
      return "Thu ngân & Hóa đơn";
    case "crm":
      return "Chăm sóc bệnh nhân";
    case "notifications":
      return "Thông báo tự động";
    case "reports":
      return "Báo cáo thống kê";
    default:
      if (key === ["website", "cms"].join("-")) {
        return "Website & Nội dung";
      }
      return code;
  }
}

/**
 * Suy luận tên miền hiển thị đồng bộ cho phòng khám, tránh hiện trống hoặc "Chưa rõ".
 * @param tenant Dữ liệu phòng khám chứa defaultDomainName và slug.
 * @returns Tên miền phụ hoặc tên miền chính hợp lệ của phòng khám.
 */
export function resolveTenantDomain(tenant: {
  defaultDomainName?: string | null;
  slug?: string | null;
}): string {
  const explicit = tenant.defaultDomainName?.trim();
  if (explicit) {
    return explicit;
  }

  const slug = tenant.slug?.trim();
  return slug ? `${slug}.clinicos.vn` : "chuacapnhat.clinicos.vn";
}

/**
 * Suy luận danh sách mã tính năng đang bật cho phòng khám khi API chưa trả mảng moduleCodes.
 * @param tenant Dữ liệu phòng khám chứa moduleCodes và planCode.
 * @returns Danh sách mã tính năng đồng nhất theo gói dịch vụ.
 */
export function resolveTenantModules(tenant: {
  moduleCodes?: readonly string[] | null;
  planCode?: string | null;
  planDisplayName?: string | null;
}): TenantModuleCode[] {
  if (tenant.moduleCodes && tenant.moduleCodes.length > 0) {
    return [...tenant.moduleCodes] as TenantModuleCode[];
  }

  const key = (tenant.planCode ?? tenant.planDisplayName ?? "").trim().toLowerCase();
  if (key.includes("premium") || key.includes("enterprise") || key.includes("chuyên nghiệp") || key.includes("doanh nghiệp")) {
    return ["website", "booking", "catalog", "payments", "reports", "notifications"];
  }
  if (key.includes("growth") || key.includes("tăng trưởng")) {
    return ["website", "booking", "catalog"];
  }
  return ["website"];
}

/**
 * Kiểm tra phòng khám có bật một tính năng cụ thể hay không (so khớp cả 2 bộ mã key).
 * @param tenantModules Danh sách mã tính năng của phòng khám.
 * @param targetCode Mã tính năng cần kiểm tra.
 */
export function hasTenantModule(tenantModules: readonly string[], targetCode: string): boolean {
  const normalizedTarget = normalizeModuleKey(targetCode);
  return tenantModules.some((code) => normalizeModuleKey(code) === normalizedTarget);
}

/**
 * Chuyển đổi lỗi kỹ thuật/tiếng Anh từ API thành thông báo tiếng Việt lịch sự cho người dùng.
 * @param err Đối tượng lỗi nhận được từ khối catch.
 * @param fallback Thông báo tiếng Việt mặc định khi không xác định được nguyên nhân cụ thể.
 * @returns Chuỗi thông báo lỗi tiếng Việt sạch sẽ.
 */
export function formatFriendlyApiError(err: unknown, fallback: string): string {
  const raw =
    err instanceof Error
      ? err.message
      : typeof err === "string"
        ? err
        : typeof err === "object" && err !== null && "message" in err && typeof (err as { message?: unknown }).message === "string"
          ? (err as { message: string }).message
          : "";

  const text = raw.trim();
  if (!text) {
    return fallback;
  }

  const lower = text.toLowerCase();

  if (lower.includes("403") || lower.includes("forbidden")) {
    return "Bạn không có quyền truy cập chức năng này hoặc phiên quản trị đã hết hạn.";
  }

  if (lower.includes("401") || lower.includes("unauthorized")) {
    return "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại để tiếp tục.";
  }

  if (lower.includes("tenant not found") || lower.includes("404") || lower.includes("not found")) {
    return "Không tìm thấy hồ sơ phòng khám theo yêu cầu.";
  }

  if (lower.includes("409") || lower.includes("conflict")) {
    return "Thông tin bị trùng với phòng khám đã tồn tại trên hệ thống.";
  }

  if (
    lower.includes("500") ||
    lower.includes("502") ||
    lower.includes("503") ||
    lower.includes("504") ||
    lower.includes("internal server error")
  ) {
    return "Máy chủ đang tạm gián đoạn. Vui lòng thử lại sau ít phút.";
  }

  if (
    lower.includes("failed to fetch") ||
    lower.includes("networkerror") ||
    lower.includes("network error") ||
    lower.includes("load failed") ||
    lower.includes("econnrefused") ||
    lower.includes("timeout")
  ) {
    return "Không thể kết nối tới máy chủ. Vui lòng kiểm tra kết nối mạng và thử lại.";
  }

  if (
    lower.includes("request failed") ||
    lower.includes("http ") ||
    lower.includes("unexpected token") ||
    lower.includes("json")
  ) {
    return fallback;
  }

  return text;
}

/**
 * Chuyển mã định danh người thực hiện từ hệ thống sang nhãn hiển thị tiếng Việt thân thiện.
 * @param actor Mã hoặc email người thực hiện thao tác.
 * @returns Nhãn tiếng Việt chuẩn thương mại; giữ nguyên nếu là email/tên thật.
 */
export function formatActorLabel(actor?: string | null): string {
  const trimmed = actor?.trim() ?? "";
  if (!trimmed) {
    return "Mặc định hệ thống";
  }

  const normalized = trimmed.toLowerCase();
  if (normalized === "system.bootstrap" || normalized === "system") {
    return "Hệ thống khởi tạo";
  }
  if (normalized === "offline-preview") {
    return "Bản xem trước cục bộ";
  }
  if (
    normalized === "owner-super-admin" ||
    normalized === "owner.super_admin" ||
    normalized === "ownersuperadmin"
  ) {
    return "Quản trị viên Nền tảng";
  }

  return trimmed;
}
