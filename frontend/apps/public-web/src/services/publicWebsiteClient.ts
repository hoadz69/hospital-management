import { createHttpClient, type HttpClient } from "@clinic-saas/api-client";
import { mockTenant } from "@clinic-saas/shared-types";
import type {
  Appointment,
  AppointmentStatus,
  BookingSource,
  ClinicService,
  CreateAppointmentRequest,
  PublicTenantStatusResponse,
  ServiceCategory,
  ServiceStatus,
  StaffMember,
  StaffRole,
  StaffStatus,
  WebsiteHomepageModule,
  WebsiteNavigationItem,
  WebsitePage,
  WebsitePageSection,
  WebsiteSettings,
  WebsiteSlider
} from "@clinic-saas/shared-types";
import {
  createMockPublicWebsiteSnapshot,
  listMockPublicServices,
  listMockPublicStaff,
  type PublicWebsiteSnapshot
} from "./publicWebsiteMock";

export type PublicWebsiteApiMode = "auto" | "real" | "mock";
export type PublicWebsiteSource = "api" | "mock";

export type PublicWebsiteResult<T> = {
  data: T;
  source: PublicWebsiteSource;
};

export type PublicWebsiteListResult<T> = {
  items: T[];
  source: PublicWebsiteSource;
};

export type PublicWebsiteClientOptions = {
  baseUrl?: string;
  tenantId?: string;
  tenantDomain?: string | (() => string | undefined | null);
  mode: PublicWebsiteApiMode;
  fallbackToMock?: boolean;
};

export type PublicWebsiteClient = {
  getTenantStatus(): Promise<PublicWebsiteResult<PublicTenantStatusResponse>>;
  getWebsiteSnapshot(): Promise<PublicWebsiteResult<PublicWebsiteSnapshot>>;
  getWebsitePage(pageKey: string): Promise<PublicWebsiteResult<WebsitePage | null>>;
  listServices(): Promise<PublicWebsiteListResult<ClinicService>>;
  listStaff(): Promise<PublicWebsiteListResult<StaffMember>>;
  createAppointment(request: CreateAppointmentRequest): Promise<PublicWebsiteResult<Appointment>>;
};

type ResolvePublicTenantResponse = {
  tenantId: string;
  domainName: string;
  normalizedDomainName: string;
  status: string;
  isPrimary: boolean;
};

type PublicWebsiteRealContext = {
  tenantId: string;
  http: HttpClient;
};

function resolveConfiguredBaseUrl(value: string | undefined): string {
  return typeof value === "string" ? value.trim().replace(/\/$/, "") : "";
}

function resolveMode(value: string | undefined): PublicWebsiteApiMode {
  return value === "real" || value === "mock" || value === "auto" ? value : "auto";
}

function resolveTenantDomain(source: PublicWebsiteClientOptions["tenantDomain"]): string | undefined {
  const tenantDomain = typeof source === "function" ? source() : source;
  if (!tenantDomain || tenantDomain.trim() === "") {
    return undefined;
  }

  return tenantDomain.trim();
}

export async function resolvePublicTenantId(options: PublicWebsiteClientOptions): Promise<string | null> {
  const explicitTenantId = options.tenantId?.trim();
  if (explicitTenantId) {
    return explicitTenantId;
  }

  const tenantDomain = resolveTenantDomain(options.tenantDomain);
  if (!tenantDomain) {
    if (options.mode === "real") {
      throw new Error("Public website real mode requires either VITE_PUBLIC_TENANT_ID or a public domain.");
    }

    return null;
  }

  const resolverClient = createHttpClient({ baseUrl: resolveConfiguredBaseUrl(options.baseUrl) });
  const response = await resolverClient.request<ResolvePublicTenantResponse>(
    `/api/public/tenants/resolve?domain=${encodeURIComponent(tenantDomain)}`
  );

  return response.tenantId;
}

function createRealContext(options: PublicWebsiteClientOptions, tenantId: string): PublicWebsiteRealContext {
  return {
    tenantId,
    http: createHttpClient({
      baseUrl: resolveConfiguredBaseUrl(options.baseUrl)
    })
  };
}

async function resolveRealContext(options: PublicWebsiteClientOptions): Promise<PublicWebsiteRealContext | null> {
  if (options.mode === "mock") {
    return null;
  }

  const tenantId = await resolvePublicTenantId(options);
  if (!tenantId) {
    return null;
  }

  return createRealContext(options, tenantId);
}

async function withFallback<T>(
  action: () => Promise<T>,
  fallback: () => T,
  fallbackEnabled: boolean
): Promise<PublicWebsiteResult<T>> {
  try {
    return { data: await action(), source: "api" };
  } catch (error) {
    if (!fallbackEnabled) {
      throw error;
    }

    return { data: fallback(), source: "mock" };
  }
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null;
}

function toString(value: unknown, fallback: string): string {
  return typeof value === "string" && value.trim() !== "" ? value : fallback;
}

function toNullableString(value: unknown): string | null {
  return typeof value === "string" && value.trim() !== "" ? value : null;
}

function toNumber(value: unknown, fallback = 0): number {
  if (typeof value === "number" && Number.isFinite(value)) {
    return value;
  }
  if (typeof value === "string") {
    const parsed = Number(value);
    return Number.isFinite(parsed) ? parsed : fallback;
  }
  return fallback;
}

function toBoolean(value: unknown, fallback = false): boolean {
  return typeof value === "boolean" ? value : fallback;
}

function toStringRecord(value: unknown): Record<string, string> {
  if (!isRecord(value)) {
    return {};
  }
  return Object.fromEntries(
    Object.entries(value).filter((entry): entry is [string, string] => typeof entry[1] === "string")
  );
}

function toStringList(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === "string") : [];
}

function unwrapItems<T>(payload: { items?: T[] } | T[]): T[] {
  if (Array.isArray(payload)) {
    return payload;
  }
  return Array.isArray(payload.items) ? payload.items : [];
}

function toHomepageModules(value: unknown): WebsiteHomepageModule[] {
  if (!Array.isArray(value)) {
    return [];
  }
  return value
    .filter(isRecord)
    .map((module, index) => ({
      moduleKey: toString(module.moduleKey, toString(module.ModuleKey, `module-${index + 1}`)),
      label: toString(module.label, toString(module.Label, `Module ${index + 1}`)),
      order: toNumber(module.order, toNumber(module.Order, index + 1)),
      isEnabled: toBoolean(module.isEnabled, toBoolean(module.IsEnabled, true))
    }))
    .sort((left, right) => left.order - right.order);
}

function toNavigationItems(value: unknown): WebsiteNavigationItem[] {
  if (!Array.isArray(value)) {
    return [];
  }
  return value
    .filter(isRecord)
    .map((item, index) => ({
      itemKey: toString(item.itemKey, toString(item.ItemKey, `item-${index + 1}`)),
      label: toString(item.label, toString(item.Label, `Item ${index + 1}`)),
      order: toNumber(item.order, toNumber(item.Order, index + 1)),
      level: toNumber(item.level, toNumber(item.Level)),
      showInNav: toBoolean(item.showInNav, toBoolean(item.ShowInNav)),
      showInFooter: toBoolean(item.showInFooter, toBoolean(item.ShowInFooter)),
      isHidden: toBoolean(item.isHidden, toBoolean(item.IsHidden))
    }))
    .sort((left, right) => left.order - right.order);
}

function adaptSettings(raw: Record<string, unknown>): WebsiteSettings {
  const contactInfo = isRecord(raw.contactInfo) ? raw.contactInfo : {};
  const seoMeta = isRecord(raw.seoMeta) ? raw.seoMeta : {};

  return {
    tenantId: toString(raw.tenantId, ""),
    themeKey: toString(raw.themeKey, "default"),
    logoUrl: toNullableString(raw.logoUrl),
    faviconUrl: toNullableString(raw.faviconUrl),
    brandColors: toStringRecord(raw.brandColors),
    contactInfo: {
      phone: toNullableString(contactInfo.phone),
      email: toNullableString(contactInfo.email),
      address: toNullableString(contactInfo.address),
      mapUrl: toNullableString(contactInfo.mapUrl)
    },
    socialLinks: toStringRecord(raw.socialLinks),
    seoMeta: {
      title: toString(seoMeta.title, ""),
      description: toString(seoMeta.description, ""),
      keywords: toStringList(seoMeta.keywords),
      ogImageUrl: toNullableString(seoMeta.ogImageUrl)
    },
    customDomain: toNullableString(raw.customDomain),
    homepageModules: toHomepageModules(raw.homepageModules),
    navigationItems: toNavigationItems(raw.navigationItems),
    updatedAt: toString(raw.updatedAt, toString(raw.updatedAtUtc, ""))
  };
}

function adaptSlider(raw: Record<string, unknown>): WebsiteSlider {
  return {
    id: toString(raw.id, "unknown-slide"),
    tenantId: toString(raw.tenantId, ""),
    title: toString(raw.title, "Homepage slide"),
    subtitle: toNullableString(raw.subtitle),
    imageUrl: toString(raw.imageUrl, ""),
    ctaText: toNullableString(raw.ctaText),
    ctaUrl: toNullableString(raw.ctaUrl),
    order: toNumber(raw.order),
    isEnabled: toBoolean(raw.isEnabled)
  };
}

function adaptPageSection(raw: Record<string, unknown>): WebsitePageSection {
  return {
    sectionKey: toString(raw.sectionKey, ""),
    componentType: toString(raw.componentType, "TextBlock"),
    content: toStringRecord(raw.content)
  };
}

function adaptPage(raw: Record<string, unknown>): WebsitePage {
  const sections = Array.isArray(raw.sections) ? raw.sections.filter(isRecord).map(adaptPageSection) : [];
  return {
    tenantId: toString(raw.tenantId, ""),
    pageKey: toString(raw.pageKey, ""),
    sections,
    publishStatus: toString(raw.publishStatus, "draft"),
    lastModifiedAt: toString(raw.lastModifiedAt, toString(raw.lastModifiedAtUtc, ""))
  };
}

function toServiceCategory(value: unknown): ServiceCategory {
  const category = toString(value, "other");
  const allowed: ServiceCategory[] = [
    "general",
    "specialist",
    "dental",
    "dermatology",
    "nutrition",
    "rehabilitation",
    "laboratory",
    "imaging",
    "other"
  ];
  return allowed.includes(category as ServiceCategory) ? (category as ServiceCategory) : "other";
}

function toServiceStatus(value: unknown): ServiceStatus {
  const status = toString(value, "active").toLowerCase();
  return status === "active" || status === "inactive" || status === "draft" ? status : "active";
}

function adaptService(raw: Record<string, unknown>): ClinicService {
  return {
    id: toString(raw.id, "unknown-service"),
    tenantId: toString(raw.tenantId, ""),
    name: toString(raw.name, "Dịch vụ"),
    category: toServiceCategory(raw.category),
    description: toString(raw.description, ""),
    duration: toNumber(raw.duration, toNumber(raw.durationMinutes, 30)),
    price: toNumber(raw.price),
    currency: toString(raw.currency, "VND"),
    status: toServiceStatus(raw.status),
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function toStaffRole(value: unknown): StaffRole {
  const role = toString(value, "doctor");
  const allowed: StaffRole[] = ["doctor", "nurse", "technician", "receptionist", "pharmacist", "therapist", "other"];
  return allowed.includes(role as StaffRole) ? (role as StaffRole) : "doctor";
}

function toStaffStatus(value: unknown): StaffStatus {
  const status = toString(value, "active").toLowerCase();
  return status === "active" || status === "on_leave" || status === "inactive" ? status : "active";
}

function adaptStaff(raw: Record<string, unknown>): StaffMember {
  return {
    id: toString(raw.id, "unknown-staff"),
    tenantId: toString(raw.tenantId, ""),
    fullName: toString(raw.fullName, "Bác sĩ"),
    role: toStaffRole(raw.role),
    specialization: toString(raw.specialization, ""),
    phone: toString(raw.phone, ""),
    email: toString(raw.email, ""),
    avatarUrl: toNullableString(raw.avatarUrl),
    status: toStaffStatus(raw.status),
    schedule: Array.isArray(raw.schedule) ? (raw.schedule as StaffMember["schedule"]) : [],
    assignedServices: Array.isArray(raw.assignedServices)
      ? raw.assignedServices.filter((item): item is string => typeof item === "string")
      : [],
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function toAppointmentStatus(value: unknown): AppointmentStatus {
  const status = toString(value, "waiting");
  const allowed: AppointmentStatus[] = ["confirmed", "waiting", "in_progress", "completed", "cancelled", "no_show"];
  return allowed.includes(status as AppointmentStatus) ? (status as AppointmentStatus) : "waiting";
}

function toBookingSource(value: unknown): BookingSource {
  const source = toString(value, "online");
  return source === "online" || source === "phone" || source === "walk_in" || source === "referral" ? source : "online";
}

function adaptAppointment(raw: Record<string, unknown>): Appointment {
  return {
    id: toString(raw.id, "unknown-appointment"),
    tenantId: toString(raw.tenantId, ""),
    patientName: toString(raw.patientName, "Bệnh nhân"),
    patientPhone: toString(raw.patientPhone, ""),
    serviceId: toString(raw.serviceId, ""),
    serviceName: toString(raw.serviceName, ""),
    staffId: toString(raw.staffId, ""),
    staffName: toString(raw.staffName, ""),
    date: toString(raw.date, ""),
    startTime: toString(raw.startTime, ""),
    endTime: toString(raw.endTime, ""),
    status: toAppointmentStatus(raw.status),
    source: toBookingSource(raw.source),
    notes: toString(raw.notes, ""),
    createdAt: toString(raw.createdAt, ""),
    updatedAt: toString(raw.updatedAt, "")
  };
}

function adaptTenantStatus(raw: Record<string, unknown>): PublicTenantStatusResponse {
  const status = toString(raw.status, "Active");
  const isSuspended = typeof raw.isSuspended === "boolean"
    ? raw.isSuspended
    : status.toLowerCase() === "suspended" || status.toLowerCase() === "archived";

  return {
    tenantId: toString(raw.tenantId, mockTenant.id),
    slug: toString(raw.slug, mockTenant.slug),
    name: toString(raw.name, toString(raw.displayName, mockTenant.clinicName)),
    displayName: toString(raw.displayName, toString(raw.name, mockTenant.displayName)),
    status,
    isSuspended
  };
}

async function loadWebsiteSnapshot(ctx: PublicWebsiteRealContext): Promise<PublicWebsiteSnapshot> {
  const [settingsRaw, slidersRaw, pagesRaw] = await Promise.all([
    ctx.http.request<Record<string, unknown>>(`/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/website/settings`),
    ctx.http.request<{ items?: Record<string, unknown>[] } | Record<string, unknown>[]>(
      `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/website/sliders`
    ),
    ctx.http.request<{ items?: Record<string, unknown>[] } | Record<string, unknown>[]>(
      `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/website/pages`
    )
  ]);

  return {
    settings: adaptSettings(isRecord(settingsRaw) ? settingsRaw : {}),
    sliders: unwrapItems(slidersRaw).filter(isRecord).map(adaptSlider),
    pages: unwrapItems(pagesRaw).filter(isRecord).map(adaptPage)
  };
}

export function selectPublicHomePageSection(pages: readonly WebsitePage[]): WebsitePageSection | null {
  return pages.find((page) => page.pageKey === "home" && page.publishStatus === "published")?.sections[0] ?? null;
}

function createMockAppointment(request: CreateAppointmentRequest): Appointment {
  const now = new Date().toISOString();
  return {
    id: `mock-appointment-${Date.now()}`,
    tenantId: mockTenant.id,
    patientName: request.patientName,
    patientPhone: request.patientPhone,
    serviceId: request.serviceId,
    serviceName: request.serviceName ?? "",
    staffId: request.staffId,
    staffName: request.staffName ?? "",
    date: request.date,
    startTime: request.startTime,
    endTime: request.endTime,
    status: "waiting",
    source: request.source,
    notes: request.notes,
    createdAt: now,
    updatedAt: now
  };
}

function createMockTenantStatus(): PublicTenantStatusResponse {
  return {
    tenantId: mockTenant.id,
    slug: mockTenant.slug,
    name: mockTenant.clinicName,
    displayName: mockTenant.displayName,
    status: "Active",
    isSuspended: false
  };
}

export function createPublicWebsiteClient(options: PublicWebsiteClientOptions): PublicWebsiteClient {
  const fallbackEnabled = options.fallbackToMock !== false;
  let realContextPromise: Promise<PublicWebsiteRealContext | null> | null = null;

  function getRealContext() {
    if (!realContextPromise) {
      realContextPromise = resolveRealContext(options);
    }

    return realContextPromise;
  }

  async function runWithRealFallback<T>(
    action: (ctx: PublicWebsiteRealContext) => Promise<T>,
    fallback: () => T
  ): Promise<PublicWebsiteResult<T>> {
    try {
      const ctx = await getRealContext();
      if (!ctx) {
        return { data: fallback(), source: "mock" };
      }

      return withFallback(() => action(ctx), fallback, fallbackEnabled);
    } catch (error) {
      if (!fallbackEnabled) {
        throw error;
      }

      return { data: fallback(), source: "mock" };
    }
  }

  async function runListWithRealFallback<T>(
    action: (ctx: PublicWebsiteRealContext) => Promise<T[]>,
    fallback: () => T[]
  ): Promise<PublicWebsiteListResult<T>> {
    const result = await runWithRealFallback(action, fallback);
    return { items: result.data, source: result.source };
  }

  return {
    getTenantStatus() {
      return runWithRealFallback(
        async (ctx) => {
          const raw = await ctx.http.request<Record<string, unknown>>(
            `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/status`
          );
          return adaptTenantStatus(isRecord(raw) ? raw : {});
        },
        createMockTenantStatus
      );
    },

    getWebsiteSnapshot() {
      return runWithRealFallback(loadWebsiteSnapshot, createMockPublicWebsiteSnapshot);
    },

    getWebsitePage(pageKey) {
      return runWithRealFallback(
        async (ctx) => {
          const raw = await ctx.http.request<Record<string, unknown>>(
            `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/website/pages/${encodeURIComponent(pageKey)}`
          );
          return isRecord(raw) ? adaptPage(raw) : null;
        },
        () => createMockPublicWebsiteSnapshot().pages.find((page) => page.pageKey === pageKey) ?? null
      );
    },

    listServices() {
      return runListWithRealFallback(
        async (ctx) => {
          const raw = await ctx.http.request<{ items?: Record<string, unknown>[] } | Record<string, unknown>[]>(
            `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/catalog/services`
          );
          return unwrapItems(raw).filter(isRecord).map(adaptService);
        },
        listMockPublicServices
      );
    },

    listStaff() {
      return runListWithRealFallback(
        async (ctx) => {
          const raw = await ctx.http.request<{ items?: Record<string, unknown>[] } | Record<string, unknown>[]>(
            `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/catalog/staff`
          );
          return unwrapItems(raw).filter(isRecord).map(adaptStaff);
        },
        listMockPublicStaff
      );
    },

    createAppointment(request) {
      return runWithRealFallback(
        async (ctx) => {
          const raw = await ctx.http.request<Record<string, unknown>>(
            `/api/public/tenants/${encodeURIComponent(ctx.tenantId)}/appointments`,
            {
              method: "POST",
              body: request
            }
          );
          return adaptAppointment(isRecord(raw) ? raw : {});
        },
        () => createMockAppointment(request)
      );
    }
  };
}

const publicWebsiteMode = resolveMode(import.meta.env.VITE_PUBLIC_WEBSITE_API_MODE);
const publicTenantOverride = import.meta.env.VITE_PUBLIC_TENANT_ID ?? import.meta.env.VITE_CLINIC_TENANT_ID ?? "";
const publicTenantDomain = import.meta.env.VITE_PUBLIC_TENANT_DOMAIN
  ?? (typeof window === "undefined" ? "" : window.location.host);

export const publicWebsiteClient = createPublicWebsiteClient({
  baseUrl: import.meta.env.VITE_API_BASE_URL ?? "",
  tenantId: publicTenantOverride,
  tenantDomain: publicTenantDomain,
  mode: publicWebsiteMode,
  fallbackToMock: import.meta.env.VITE_PUBLIC_WEBSITE_API_FALLBACK !== "false"
});
