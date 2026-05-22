import {
  createClinicOperationsApiClient,
  createHttpClient,
  createWebsiteCmsClient,
  type WebsiteCmsClient
} from "@clinic-saas/api-client";
import { mockTenant } from "@clinic-saas/shared-types";
import type {
  Appointment,
  ClinicService,
  CreateAppointmentRequest,
  StaffMember,
  WebsitePage,
  WebsitePageSection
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
  clinicRole?: string;
  mode: PublicWebsiteApiMode;
  fallbackToMock?: boolean;
};

export type PublicWebsiteClient = {
  getWebsiteSnapshot(): Promise<PublicWebsiteResult<PublicWebsiteSnapshot>>;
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

type PublicWebsiteRealClients = {
  website: WebsiteCmsClient;
  operations: ReturnType<typeof createClinicOperationsApiClient>;
};

function hasConfiguredBaseUrl(value: string | undefined) {
  return typeof value === "string";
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
  if (!hasConfiguredBaseUrl(options.baseUrl) || !tenantDomain) {
    if (options.mode === "real") {
      throw new Error("Public website real mode requires VITE_API_BASE_URL and either VITE_PUBLIC_TENANT_ID or a public domain.");
    }

    return null;
  }

  const resolverClient = createHttpClient({ baseUrl: options.baseUrl! });
  const response = await resolverClient.request<ResolvePublicTenantResponse>(
    `/api/public/tenants/resolve?domain=${encodeURIComponent(tenantDomain)}`
  );

  return response.tenantId;
}

function createTenantClients(options: PublicWebsiteClientOptions, tenantId: string): PublicWebsiteRealClients {
  if (!hasConfiguredBaseUrl(options.baseUrl)) {
    throw new Error("Public website real mode requires VITE_API_BASE_URL.");
  }

  const headers = {
    "X-Clinic-Role": options.clinicRole
  };

  return {
    website: createWebsiteCmsClient({
      baseUrl: options.baseUrl!,
      tenantId,
      mode: "real",
      headers
    }),
    operations: createClinicOperationsApiClient({
      baseUrl: options.baseUrl!,
      tenantId,
      headers
    })
  };
}

async function createRealClients(options: PublicWebsiteClientOptions): Promise<PublicWebsiteRealClients | null> {
  if (options.mode === "mock") {
    return null;
  }

  const tenantId = await resolvePublicTenantId(options);
  if (!tenantId) {
    return null;
  }

  return createTenantClients(options, tenantId);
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

async function loadWebsiteSnapshot(client: WebsiteCmsClient): Promise<PublicWebsiteSnapshot> {
  const [settings, sliders, pages] = await Promise.all([
    client.getSettings(),
    client.listSliders(),
    client.listPages()
  ]);
  return { settings, sliders, pages };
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

export function createPublicWebsiteClient(options: PublicWebsiteClientOptions): PublicWebsiteClient {
  const fallbackEnabled = options.fallbackToMock !== false;
  let realClientsPromise: Promise<PublicWebsiteRealClients | null> | null = null;

  function getRealClients() {
    if (!realClientsPromise) {
      realClientsPromise = createRealClients(options);
    }

    return realClientsPromise;
  }

  async function runWithRealFallback<T>(
    action: (clients: PublicWebsiteRealClients) => Promise<T>,
    fallback: () => T
  ): Promise<PublicWebsiteResult<T>> {
    try {
      const realClients = await getRealClients();
      if (!realClients) {
        return { data: fallback(), source: "mock" };
      }

      return withFallback(() => action(realClients), fallback, fallbackEnabled);
    } catch (error) {
      if (!fallbackEnabled) {
        throw error;
      }

      return { data: fallback(), source: "mock" };
    }
  }

  async function runListWithRealFallback<T>(
    action: (clients: PublicWebsiteRealClients) => Promise<T[]>,
    fallback: () => T[]
  ): Promise<PublicWebsiteListResult<T>> {
    const result = await runWithRealFallback(action, fallback);
    return { items: result.data, source: result.source };
  }

  return {
    getWebsiteSnapshot() {
      return runWithRealFallback(
        (realClients) => loadWebsiteSnapshot(realClients.website),
        createMockPublicWebsiteSnapshot
      );
    },

    listServices() {
      return runListWithRealFallback(
        async (realClients) => (await realClients.operations.listServices()).items,
        listMockPublicServices
      );
    },

    listStaff() {
      return runListWithRealFallback(
        async (realClients) => (await realClients.operations.listStaff()).items,
        listMockPublicStaff
      );
    },

    createAppointment(request) {
      return runWithRealFallback(
        (realClients) => realClients.operations.createAppointment(request),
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
  baseUrl: import.meta.env.VITE_API_BASE_URL,
  tenantId: publicTenantOverride,
  tenantDomain: publicTenantDomain,
  clinicRole: import.meta.env.VITE_PUBLIC_CLINIC_ROLE ?? import.meta.env.VITE_CLINIC_API_ROLE ?? "clinic.admin",
  mode: publicWebsiteMode,
  fallbackToMock: import.meta.env.VITE_PUBLIC_WEBSITE_API_FALLBACK !== "false"
});
