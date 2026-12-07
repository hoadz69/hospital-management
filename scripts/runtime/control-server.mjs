import { execFile, spawn } from "node:child_process";
import crypto from "node:crypto";
import fs from "node:fs";
import http from "node:http";
import net from "node:net";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
export const DEFAULT_REPO_ROOT = path.resolve(__dirname, "..", "..");

export const MAX_LOG_LINES = 400;
const HEALTH_PROBE_TIMEOUT_MS = 1500;
const DEFAULT_CONTROL_PORT = 5199;

const SECRET_ENV_KEY_PATTERN =
  /(USER|DEPLOY_|HOST|SSH|KEY|PASS|SECRET|CONN|POSTGRES|MONGODB|REDIS|TOKEN)/i;

const NON_SECRET_LITERALS = new Set(["127.0.0.1", "0.0.0.0", "localhost", "true", "false"]);

function escapeRegExp(value) {
  return value.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

function isValidIpv4(ip) {
  const parts = ip.split(".");
  if (parts.length !== 4) {
    return false;
  }
  return parts.every((part) => {
    if (!/^\d{1,3}$/.test(part)) {
      return false;
    }
    const num = Number(part);
    return num >= 0 && num <= 255;
  });
}

function collectSecretValues(envMap) {
  if (!envMap) {
    return [];
  }

  const entries = envMap instanceof Map ? Array.from(envMap.entries()) : Object.entries(envMap);
  const secrets = new Set();

  for (const [key, rawValue] of entries) {
    if (!SECRET_ENV_KEY_PATTERN.test(String(key))) {
      continue;
    }
    if (typeof rawValue !== "string") {
      continue;
    }
    const trimmed = rawValue.trim();
    if (trimmed.length < 4 || NON_SECRET_LITERALS.has(trimmed.toLowerCase())) {
      continue;
    }
    secrets.add(trimmed);
  }

  return Array.from(secrets).sort((a, b) => b.length - a.length);
}

/**
 * Redacts secrets, credentials, SSH key arguments, connection string properties,
 * and non-loopback IPv4 addresses from arbitrary text.
 */
export function redactSecrets(text, envMap = {}) {
  if (text === null || text === undefined) {
    return "";
  }

  let output = typeof text === "string" ? text : String(text);
  if (output.length === 0) {
    return output;
  }

  // 1. Replace explicit secret values from envMap (longest first).
  for (const secretValue of collectSecretValues(envMap)) {
    const pattern = new RegExp(escapeRegExp(secretValue), "g");
    output = output.replace(pattern, "[REDACTED]");
  }

  // 2. Replace credentials embedded in URLs.
  output = output.replace(
    /(https?|postgres(?:ql)?|mongodb(?:\+srv)?|redis|rediss):\/\/[^:@\s/]+:[^@\s]+@/gi,
    "$1://[REDACTED]:[REDACTED]@"
  );

  // 3. Replace connection string Host=... / Password=... pairs.
  output = output.replace(/\b(Host|Server)\s*=\s*([^;\s"']+)/gi, "$1=[REDACTED]");
  output = output.replace(/\b(Password|Pwd)\s*=\s*([^;\s"']+)/gi, "$1=[REDACTED]");

  // 4. Replace ssh -i <key_path> and ssh user@host targets.
  output = output.replace(
    /(\bssh(?:\.exe)?\b[^\r\n]*?\s-i\s+)(?:"[^"]+"|'[^']+'|\S+)/gi,
    "$1[REDACTED]"
  );
  output = output.replace(
    /(\bssh(?:\.exe)?\b[^\r\n]*?\s)([^\s@"']+@(?!127\.0\.0\.1\b)[^\s"']+)/gi,
    "$1[REDACTED]@[REDACTED]"
  );

  // 5. Replace non-loopback IPv4 addresses (preserving 127.0.0.1 and 0.0.0.0).
  output = output.replace(/\b(\d{1,3}(?:\.\d{1,3}){3})\b/g, (match) => {
    if (!isValidIpv4(match) || match === "127.0.0.1" || match === "0.0.0.0") {
      return match;
    }
    return "[REDACTED]";
  });

  return output;
}

export function redactValue(value, envMap = {}) {
  if (typeof value === "string") {
    return redactSecrets(value, envMap);
  }
  if (Array.isArray(value)) {
    return value.map((item) => redactValue(item, envMap));
  }
  if (value && typeof value === "object") {
    const out = {};
    for (const [k, v] of Object.entries(value)) {
      out[k] = redactValue(v, envMap);
    }
    return out;
  }
  return value;
}

/**
 * Loads environment variables from deploy.local.ps1 via a single PowerShell invocation
 * into an in-memory object without writing any secret file to disk.
 */
export async function loadDeployEnvAsync({
  repoRoot = DEFAULT_REPO_ROOT,
  dryRun = process.env.CONTROL_DRY_RUN === "1",
  baseEnv = process.env,
} = {}) {
  const envMap = { ...baseEnv };
  const deployLocalPath = path.join(repoRoot, "deploy.local.ps1");
  const deployLocalPresent = fs.existsSync(deployLocalPath);

  if (dryRun || !deployLocalPresent) {
    return {
      envMap,
      envLoaded: Boolean(envMap.VITE_CLINIC_TENANT_ID) || (dryRun && true),
      deployLocalPresent,
    };
  }

  const psExe = process.platform === "win32" ? "powershell.exe" : "pwsh";
  const psCommand =
    ". .\\deploy.local.ps1; [Environment]::GetEnvironmentVariables('Process') | ConvertTo-Json -Compress -Depth 2";

  const stdout = await new Promise((resolve, reject) => {
    execFile(
      psExe,
      ["-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", psCommand],
      {
        cwd: repoRoot,
        windowsHide: true,
        timeout: 15000,
        maxBuffer: 4 * 1024 * 1024,
      },
      (error, out, err) => {
        if (error) {
          reject(new Error(`Failed to load deploy.local.ps1: ${err || error.message}`));
          return;
        }
        resolve(out);
      }
    );
  });

  const parsed = JSON.parse(stdout.trim() || "{}");
  for (const [key, value] of Object.entries(parsed)) {
    if (value !== null && value !== undefined) {
      envMap[key] = String(value);
    }
  }

  // Preserve explicit Control Server runtime overrides from parent process.
  for (const overrideKey of ["CONTROL_SERVER_PORT", "CONTROL_DRY_RUN"]) {
    if (baseEnv[overrideKey] !== undefined) {
      envMap[overrideKey] = baseEnv[overrideKey];
    }
  }

  return {
    envMap,
    envLoaded: true,
    deployLocalPresent,
  };
}

export function createRegistry() {
  const backendUnits = [
    {
      id: "tenant-service",
      name: "Tenant Service",
      category: "backend",
      port: 5006,
      csproj: "backend/services/tenant-service/src/TenantService.Api/TenantService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "website-cms-service",
      name: "Website CMS Service",
      category: "backend",
      port: 5010,
      csproj:
        "backend/services/website-cms-service/src/WebsiteCmsService.Api/WebsiteCmsService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "template-service",
      name: "Template Service",
      category: "backend",
      port: 5011,
      csproj:
        "backend/services/template-service/src/TemplateService.Api/TemplateService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "domain-service",
      name: "Domain Service",
      category: "backend",
      port: 5020,
      csproj: "backend/services/domain-service/src/DomainService.Api/DomainService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "catalog-service",
      name: "Catalog Service",
      category: "backend",
      port: 5030,
      csproj: "backend/services/catalog-service/src/CatalogService.Api/CatalogService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "booking-service",
      name: "Booking Service",
      category: "backend",
      port: 5031,
      csproj: "backend/services/booking-service/src/BookingService.Api/BookingService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "customer-service",
      name: "Customer Service",
      category: "backend",
      port: 5032,
      csproj:
        "backend/services/customer-service/src/CustomerService.Api/CustomerService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "billing-service",
      name: "Billing Service",
      category: "backend",
      port: 5033,
      csproj: "backend/services/billing-service/src/BillingService.Api/BillingService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "notification-service",
      name: "Notification Service",
      category: "backend",
      port: 5034,
      csproj:
        "backend/services/notification-service/src/NotificationService.Api/NotificationService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "realtime-gateway",
      name: "Realtime Gateway",
      category: "backend",
      port: 5035,
      csproj:
        "backend/services/realtime-gateway/src/RealtimeGateway.Api/RealtimeGateway.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "report-service",
      name: "Report Service",
      category: "backend",
      port: 5037,
      csproj: "backend/services/report-service/src/ReportService.Api/ReportService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "identity-service",
      name: "Identity Service",
      category: "backend",
      port: 5283,
      csproj:
        "backend/services/identity-service/src/IdentityService.Api/IdentityService.Api.csproj",
      healthPath: "/health",
      order: 1,
    },
    {
      id: "api-gateway",
      name: "API Gateway",
      category: "backend",
      port: 5018,
      csproj: "backend/services/api-gateway/src/ApiGateway.Api/ApiGateway.Api.csproj",
      healthPath: "/health",
      order: 2,
    },
  ].map((unit) => ({
    ...unit,
    healthUrl: `http://127.0.0.1:${unit.port}${unit.healthPath}`,
    appUrl: `http://127.0.0.1:${unit.port}`,
  }));

  const frontendUnits = [
    {
      id: "public-web",
      name: "Public Web",
      category: "frontend",
      port: 5173,
      npmScript: "dev:public",
      healthUrl: "http://127.0.0.1:5173/",
      appUrl: "http://localhost:5173",
      order: 3,
    },
    {
      id: "clinic-admin",
      name: "Clinic Admin",
      category: "frontend",
      port: 5174,
      npmScript: "dev:clinic",
      healthUrl: "http://127.0.0.1:5174/admin/",
      appUrl: "http://localhost:5174/admin",
      order: 3,
    },
    {
      id: "owner-admin",
      name: "Owner Admin",
      category: "frontend",
      port: 5175,
      npmScript: "dev:owner",
      healthUrl: "http://127.0.0.1:5175/management/",
      appUrl: "http://localhost:5175/management",
      order: 3,
    },
  ];

  const infraUnits = [
    {
      id: "db-tunnel",
      name: "SSH DB Tunnel",
      category: "infra",
      port: 5432,
      ports: [5432, 27017, 6379],
      healthUrl: null,
      appUrl: null,
      order: 0,
    },
  ];

  return [...infraUnits, ...backendUnits, ...frontendUnits];
}

export function probeTcpPort(port, host = "127.0.0.1", timeoutMs = HEALTH_PROBE_TIMEOUT_MS) {
  return new Promise((resolve) => {
    const start = Date.now();
    const socket = new net.Socket();
    let settled = false;

    const finish = (open) => {
      if (settled) {
        return;
      }
      settled = true;
      socket.destroy();
      resolve({ open, latencyMs: open ? Date.now() - start : null });
    };

    socket.setTimeout(timeoutMs);
    socket.once("connect", () => finish(true));
    socket.once("timeout", () => finish(false));
    socket.once("error", () => finish(false));
    socket.connect(port, host);
  });
}

export async function probeHttpUrl(url, timeoutMs = HEALTH_PROBE_TIMEOUT_MS) {
  const start = Date.now();
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(url, {
      method: "GET",
      signal: controller.signal,
    });
    const latencyMs = Date.now() - start;
    return {
      ok: response.status >= 200 && response.status < 400,
      statusCode: response.status,
      latencyMs,
      error: response.ok ? null : `HTTP ${response.status}`,
    };
  } catch (error) {
    return {
      ok: false,
      statusCode: null,
      latencyMs: null,
      error: error?.name === "AbortError" ? "Timeout" : error?.message || "Connection failed",
    };
  } finally {
    clearTimeout(timer);
  }
}

export function extractCollectionCount(payload) {
  if (payload === null || payload === undefined) {
    return null;
  }
  if (Array.isArray(payload)) {
    return payload.length;
  }
  if (typeof payload !== "object") {
    return null;
  }

  for (const numericKey of ["totalCount", "count", "total"]) {
    if (typeof payload[numericKey] === "number" && Number.isFinite(payload[numericKey])) {
      return payload[numericKey];
    }
  }

  for (const listKey of [
    "items",
    "tenants",
    "services",
    "staff",
    "appointments",
    "patients",
    "clinicalRecords",
    "records",
    "invoices",
    "data",
    "results",
  ]) {
    if (Array.isArray(payload[listKey])) {
      return payload[listKey].length;
    }
  }

  return null;
}

function base64UrlEncode(input) {
  return Buffer.from(input)
    .toString("base64")
    .replace(/\+/g, "-")
    .replace(/\//g, "_")
    .replace(/=+$/g, "");
}

function tryMintDevJwt(envMap, { role, tenantId = null }) {
  const jwtEnabled =
    String(envMap.JwtValidation__Enabled || "").toLowerCase() === "true" ||
    String(envMap.IdentityService__ClinicAdminJwt__Enabled || "").toLowerCase() === "true";

  const signingKey = envMap.IdentityService__ClinicAdminJwt__SigningKey;
  if (!jwtEnabled || !signingKey) {
    return null;
  }

  const now = Math.floor(Date.now() / 1000);
  const header = base64UrlEncode(JSON.stringify({ alg: "HS256", typ: "JWT" }));
  const claims = {
    sub: "00000000-0000-0000-0000-000000005199",
    role,
    iss: envMap.IdentityService__ClinicAdminJwt__Issuer || "clinic-saas-identity",
    aud: envMap.IdentityService__ClinicAdminJwt__Audience || "clinic-saas-api",
    nbf: now - 5,
    iat: now,
    exp: now + 300,
  };
  if (tenantId) {
    claims.tenant_id = tenantId;
  }

  const payload = base64UrlEncode(JSON.stringify(claims));
  const signature = base64UrlEncode(
    crypto.createHmac("sha256", signingKey).update(`${header}.${payload}`).digest()
  );

  return `${header}.${payload}.${signature}`;
}

async function fetchGatewayCount(url, headers, timeoutMs = 2000) {
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(url, {
      method: "GET",
      headers,
      signal: controller.signal,
    });
    if (!response.ok) {
      return null;
    }
    const text = await response.text();
    if (!text) {
      return 0;
    }
    const parsed = JSON.parse(text);
    return extractCollectionCount(parsed);
  } catch {
    return null;
  } finally {
    clearTimeout(timer);
  }
}

export function resolveDotnetExecutable(
  envMap = {},
  { platform = process.platform, existsSync = fs.existsSync } = {}
) {
  const explicitExe = typeof envMap.DOTNET_EXE === "string" ? envMap.DOTNET_EXE.trim() : "";
  if (explicitExe) {
    return explicitExe;
  }

  const dotnetRoot = typeof envMap.DOTNET_ROOT === "string" ? envMap.DOTNET_ROOT.trim() : "";
  if (dotnetRoot) {
    const exeName = platform === "win32" ? "dotnet.exe" : "dotnet";
    const candidate = path.join(dotnetRoot, exeName);
    if (existsSync(candidate)) {
      return candidate;
    }
  }

  if (platform === "win32") {
    const programFiles64 = envMap.ProgramW6432 || envMap.ProgramFiles || "C:\\Program Files";
    const candidate = path.win32.join(programFiles64, "dotnet", "dotnet.exe");
    if (existsSync(candidate)) {
      return candidate;
    }
  }

  return "dotnet";
}

export function applyDotnetEnv(envObj, dotnetExe) {
  if (!dotnetExe || !path.isAbsolute(dotnetExe)) {
    return envObj;
  }

  const dotnetDir = path.dirname(dotnetExe);
  const existingPath = envObj.PATH ?? envObj.Path ?? "";
  if ("Path" in envObj) {
    delete envObj.Path;
  }

  const parts = existingPath ? existingPath.split(path.delimiter).filter(Boolean) : [];
  if (parts[0]?.toLowerCase() !== dotnetDir.toLowerCase()) {
    envObj.PATH = existingPath ? `${dotnetDir}${path.delimiter}${existingPath}` : dotnetDir;
  } else {
    envObj.PATH = existingPath;
  }

  envObj.DOTNET_ROOT = dotnetDir;
  return envObj;
}

export function buildBackendEnv(unit, envMap) {
  const dotnetExe = resolveDotnetExecutable(envMap);
  const childEnv = {
    ...envMap,
    ASPNETCORE_ENVIRONMENT: envMap.ASPNETCORE_ENVIRONMENT || "Development",
    ASPNETCORE_URLS: `http://127.0.0.1:${unit.port}`,
    PostgreSql__Enabled: envMap.PostgreSql__Enabled || "true",
    Cors__AllowNullOrigin: envMap.Cors__AllowNullOrigin || "true",
    CLINICSAAS_TENANT_SERVICE_BASE_URL:
      envMap.CLINICSAAS_TENANT_SERVICE_BASE_URL || "http://127.0.0.1:5006",
    CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL:
      envMap.CLINICSAAS_WEBSITE_CMS_SERVICE_BASE_URL || "http://127.0.0.1:5010",
    WEBSITE_CMS_URL: envMap.WEBSITE_CMS_URL || "http://127.0.0.1:5010",
    TEMPLATE_SERVICE_URL: envMap.TEMPLATE_SERVICE_URL || "http://127.0.0.1:5011",
    DOMAIN_SERVICE_URL: envMap.DOMAIN_SERVICE_URL || "http://127.0.0.1:5020",
    CATALOG_SERVICE_URL: envMap.CATALOG_SERVICE_URL || "http://127.0.0.1:5030",
    BOOKING_SERVICE_URL: envMap.BOOKING_SERVICE_URL || "http://127.0.0.1:5031",
    CUSTOMER_SERVICE_URL: envMap.CUSTOMER_SERVICE_URL || "http://127.0.0.1:5032",
    BILLING_SERVICE_URL: envMap.BILLING_SERVICE_URL || "http://127.0.0.1:5033",
    NOTIFICATION_SERVICE_URL: envMap.NOTIFICATION_SERVICE_URL || "http://127.0.0.1:5034",
    REALTIME_GATEWAY_URL: envMap.REALTIME_GATEWAY_URL || "http://127.0.0.1:5035",
    REPORT_SERVICE_URL: envMap.REPORT_SERVICE_URL || "http://127.0.0.1:5037",
    IDENTITY_SERVICE_URL: envMap.IDENTITY_SERVICE_URL || "http://127.0.0.1:5283",
    API_GATEWAY_URL: envMap.API_GATEWAY_URL || "http://127.0.0.1:5018",
    REDIS_CONNECTION_STRING: envMap.REDIS_CONNECTION_STRING || "127.0.0.1:6379",
  };
  return applyDotnetEnv(childEnv, dotnetExe);
}

export function buildFrontendEnv(unit, envMap) {
  const apiBaseUrl = envMap.VITE_API_BASE_URL || envMap.API_GATEWAY_URL || "http://127.0.0.1:5018";
  const clinicTenantId = envMap.VITE_CLINIC_TENANT_ID || "";
  const publicTenantId = envMap.VITE_PUBLIC_TENANT_ID || clinicTenantId;
  const proxyTarget = envMap.VITE_DEV_PROXY_TARGET || "http://127.0.0.1:5018";

  const childEnv = {
    ...envMap,
    VITE_API_BASE_URL: apiBaseUrl,
    VITE_CLINIC_TENANT_ID: clinicTenantId,
    VITE_DEV_PROXY_TARGET: proxyTarget,
  };

  if (unit.id === "public-web") {
    childEnv.VITE_PUBLIC_TENANT_ID = publicTenantId;
  }

  if (unit.id === "clinic-admin") {
    childEnv.VITE_REALTIME_HUB_URL = envMap.VITE_REALTIME_HUB_URL || "http://localhost:5035";
  }

  return childEnv;
}

export function resolveCorsOrigin(originHeader) {
  if (originHeader === undefined || originHeader === null) {
    return null;
  }
  if (originHeader === "null") {
    return "null";
  }
  if (/^https?:\/\/(localhost|127\.0\.0\.1)(:\d+)?$/i.test(originHeader)) {
    return originHeader;
  }
  return null;
}

function getBuildDllPath(repoRoot, csprojRelativePath) {
  const csprojAbs = path.join(repoRoot, csprojRelativePath);
  const projectDir = path.dirname(csprojAbs);
  const projectName = path.basename(csprojAbs, ".csproj");
  return path.join(projectDir, "bin", "Debug", "net9.0", `${projectName}.dll`);
}

function killProcessTree(pid) {
  if (!pid || pid <= 0) {
    return Promise.resolve();
  }

  if (process.platform === "win32") {
    return new Promise((resolve) => {
      execFile(
        "taskkill",
        ["/PID", String(pid), "/T", "/F"],
        { windowsHide: true, timeout: 10000 },
        () => resolve()
      );
    });
  }

  return new Promise((resolve) => {
    try {
      process.kill(pid, "SIGTERM");
    } catch {
      // Ignore if already exited.
    }
    resolve();
  });
}

function findListeningPidOnWindows(port) {
  if (process.platform !== "win32") {
    return Promise.resolve(null);
  }
  return new Promise((resolve) => {
    execFile(
      "powershell.exe",
      [
        "-NoProfile",
        "-Command",
        `(Get-NetTCPConnection -LocalPort ${Number(port)} -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty OwningProcess)`,
      ],
      { windowsHide: true, timeout: 4000 },
      (err, stdout) => {
        if (err) {
          resolve(null);
          return;
        }
        const parsed = Number.parseInt((stdout || "").trim(), 10);
        resolve(Number.isFinite(parsed) && parsed > 0 ? parsed : null);
      }
    );
  });
}

function delay(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

export function createControlRuntime(options = {}) {
  const repoRoot = options.repoRoot || DEFAULT_REPO_ROOT;
  const dryRun = options.dryRun ?? process.env.CONTROL_DRY_RUN === "1";
  let envMap = { ...(options.envMap || {}) };
  let envLoaded = Boolean(options.envLoaded ?? Object.keys(envMap).length > 0);
  const registry = createRegistry();
  const unitMap = new Map(registry.map((unit) => [unit.id, unit]));

  const stateMap = new Map();
  for (const unit of registry) {
    stateMap.set(unit.id, {
      pid: null,
      child: null,
      desiredRunning: false,
      status: "stopped",
      lastError: null,
      logs: [],
      lineRemainder: "",
    });
  }

  let buildPromise = null;
  let batchOperation = null; // "start-all" | "stop-all" | null
  let dryRunPidSeed = 40000;

  function appendLog(unitId, streamTag, rawText) {
    const state = stateMap.get(unitId);
    if (!state || !rawText) {
      return;
    }

    const combined = state.lineRemainder + String(rawText);
    const parts = combined.split(/\r?\n/);
    state.lineRemainder = parts.pop() ?? "";

    for (const part of parts) {
      if (part.trim().length === 0) {
        continue;
      }
      const redacted = redactSecrets(`[${streamTag}] ${part}`, envMap);
      state.logs.push(redacted);
      if (state.logs.length > MAX_LOG_LINES) {
        state.logs.splice(0, state.logs.length - MAX_LOG_LINES);
      }
    }
  }

  function flushLogRemainder(unitId, streamTag) {
    const state = stateMap.get(unitId);
    if (!state || !state.lineRemainder) {
      return;
    }
    const redacted = redactSecrets(`[${streamTag}] ${state.lineRemainder}`, envMap);
    state.lineRemainder = "";
    state.logs.push(redacted);
    if (state.logs.length > MAX_LOG_LINES) {
      state.logs.splice(0, state.logs.length - MAX_LOG_LINES);
    }
  }

  function setLastError(unitId, errText) {
    const state = stateMap.get(unitId);
    if (!state) {
      return;
    }
    state.lastError = errText ? redactSecrets(errText, envMap) : null;
  }

  async function refreshEnv() {
    if (options.envMap) {
      return;
    }
    const loaded = await loadDeployEnvAsync({ repoRoot, dryRun });
    envMap = loaded.envMap;
    envLoaded = loaded.envLoaded;
  }

  async function probeUnit(unit) {
    const state = stateMap.get(unit.id);

    if (dryRun) {
      const running = state.desiredRunning || state.status === "running";
      return {
        id: unit.id,
        name: unit.name,
        category: unit.category,
        port: unit.port,
        pid: running ? state.pid : null,
        status: running ? "running" : state.status === "error" ? "error" : "stopped",
        latencyMs: running ? 1 : null,
        healthUrl: unit.healthUrl,
        appUrl: unit.appUrl,
        lastError: state.lastError ? redactSecrets(state.lastError, envMap) : null,
      };
    }

    if (unit.id === "db-tunnel") {
      const results = await Promise.all(unit.ports.map((p) => probeTcpPort(p)));
      const openCount = results.filter((r) => r.open).length;
      const latencies = results.map((r) => r.latencyMs).filter((v) => v !== null);
      const latencyMs = latencies.length > 0 ? Math.max(...latencies) : null;

      let status = "stopped";
      if (openCount === unit.ports.length) {
        status = "running";
      } else if (openCount > 0) {
        status = state.status === "starting" ? "starting" : "degraded";
      } else if (state.status === "starting") {
        status = "starting";
      } else if (state.status === "error") {
        status = "error";
      }

      let pid = state.pid;
      if (!pid && status === "running") {
        const tunnelPidPath = path.join(
          envMap.TEMP || process.env.TEMP || "/tmp",
          "clinic-saas-ssh-tunnel.pid"
        );
        if (fs.existsSync(tunnelPidPath)) {
          const parsed = Number.parseInt(fs.readFileSync(tunnelPidPath, "utf8").trim(), 10);
          if (Number.isFinite(parsed) && parsed > 0) {
            pid = parsed;
          }
        }
      }

      return {
        id: unit.id,
        name: unit.name,
        category: unit.category,
        port: unit.port,
        pid,
        status,
        latencyMs,
        healthUrl: unit.healthUrl,
        appUrl: unit.appUrl,
        lastError: state.lastError ? redactSecrets(state.lastError, envMap) : null,
      };
    }

    const probe = await probeHttpUrl(unit.healthUrl);
    let status = "stopped";
    if (probe.ok) {
      status = "running";
    } else if (state.status === "starting") {
      status = "starting";
    } else if (state.status === "error") {
      status = "error";
    }

    return {
      id: unit.id,
      name: unit.name,
      category: unit.category,
      port: unit.port,
      pid: status === "running" || state.status === "starting" ? state.pid : null,
      status,
      latencyMs: probe.latencyMs,
      healthUrl: unit.healthUrl,
      appUrl: unit.appUrl,
      lastError: state.lastError ? redactSecrets(state.lastError, envMap) : null,
    };
  }

  async function fetchDbSummary(gatewayRunning) {
    const checkedAtUtc = new Date().toISOString();
    const activeTenantId = envMap.VITE_CLINIC_TENANT_ID || null;

    if (typeof options.fetchDbSummary === "function") {
      return options.fetchDbSummary({ gatewayRunning, activeTenantId, envMap, checkedAtUtc });
    }

    if (!gatewayRunning || dryRun) {
      return {
        available: Boolean(gatewayRunning && dryRun),
        tenantCount: null,
        activeTenantId,
        servicesCount: null,
        staffCount: null,
        appointmentsCount: null,
        patientsCount: null,
        clinicalRecordsCount: null,
        clinicInvoicesCount: null,
        checkedAtUtc,
      };
    }

    const gatewayBase = (envMap.API_GATEWAY_URL || "http://127.0.0.1:5018").replace(/\/+$/, "");

    const ownerHeaders = {
      "X-Owner-Role": "owner.super_admin",
    };
    const ownerJwt =
      envMap.VITE_OWNER_ACCESS_TOKEN || tryMintDevJwt(envMap, { role: "owner.super_admin" });
    if (ownerJwt) {
      ownerHeaders.Authorization = `Bearer ${ownerJwt}`;
    }

    const tenantCountPromise = fetchGatewayCount(`${gatewayBase}/api/tenants`, ownerHeaders);

    let tenantQueries = Promise.resolve([null, null, null, null, null, null]);
    if (activeTenantId) {
      const clinicHeaders = {
        "X-Tenant-Id": activeTenantId,
        "X-Clinic-Role": "clinic.admin",
      };
      const clinicJwt =
        envMap.VITE_CLINIC_ACCESS_TOKEN ||
        tryMintDevJwt(envMap, { role: "clinic.admin", tenantId: activeTenantId });
      if (clinicJwt) {
        clinicHeaders.Authorization = `Bearer ${clinicJwt}`;
      }

      const encodedTenant = encodeURIComponent(activeTenantId);
      tenantQueries = Promise.all([
        fetchGatewayCount(`${gatewayBase}/api/tenants/${encodedTenant}/catalog/services`, clinicHeaders),
        fetchGatewayCount(`${gatewayBase}/api/tenants/${encodedTenant}/catalog/staff`, clinicHeaders),
        fetchGatewayCount(`${gatewayBase}/api/tenants/${encodedTenant}/appointments`, clinicHeaders),
        fetchGatewayCount(`${gatewayBase}/api/tenants/${encodedTenant}/patients`, clinicHeaders),
        fetchGatewayCount(
          `${gatewayBase}/api/tenants/${encodedTenant}/clinical-records`,
          clinicHeaders
        ),
        fetchGatewayCount(
          `${gatewayBase}/api/tenants/${encodedTenant}/clinic-billing/invoices`,
          clinicHeaders
        ),
      ]);
    }

    const [
      tenantCount,
      [
        servicesCount,
        staffCount,
        appointmentsCount,
        patientsCount,
        clinicalRecordsCount,
        clinicInvoicesCount,
      ],
    ] = await Promise.all([tenantCountPromise, tenantQueries]);

    return {
      available: tenantCount !== null || servicesCount !== null,
      tenantCount,
      activeTenantId,
      servicesCount,
      staffCount,
      appointmentsCount,
      patientsCount,
      clinicalRecordsCount,
      clinicInvoicesCount,
      checkedAtUtc,
    };
  }

  async function getStatus() {
    const units = await Promise.all(registry.map((unit) => probeUnit(unit)));
    const gatewayUnit = units.find((u) => u.id === "api-gateway");
    const dbSummary = await fetchDbSummary(gatewayUnit?.status === "running");

    return redactValue(
      {
        ok: true,
        controlServerPort: Number(
          envMap.CONTROL_SERVER_PORT || process.env.CONTROL_SERVER_PORT || DEFAULT_CONTROL_PORT
        ),
        dryRun,
        envLoaded,
        activeTenantId: envMap.VITE_CLINIC_TENANT_ID || null,
        operationInProgress: batchOperation,
        checkedAtUtc: new Date().toISOString(),
        units,
        dbSummary,
      },
      envMap
    );
  }

  async function ensureSolutionBuilt({ force = false } = {}) {
    if (dryRun) {
      appendLog("api-gateway", "build", "Dry-run: skipped dotnet build ClinicSaaS.Backend.sln\n");
      return;
    }

    if (buildPromise) {
      return buildPromise;
    }

    const slnPath = path.join(repoRoot, "backend", "ClinicSaaS.Backend.sln");
    const dotnetExe = resolveDotnetExecutable(envMap);
    const buildEnv = applyDotnetEnv({ ...envMap }, dotnetExe);
    buildPromise = new Promise((resolve, reject) => {
      const child = spawn(dotnetExe, ["build", slnPath, "--nologo"], {
        cwd: repoRoot,
        env: buildEnv,
        windowsHide: true,
        stdio: ["ignore", "pipe", "pipe"],
      });

      child.stdout?.on("data", (chunk) => appendLog("api-gateway", "build", chunk.toString()));
      child.stderr?.on("data", (chunk) => appendLog("api-gateway", "build-err", chunk.toString()));

      child.once("error", (error) => reject(error));
      child.once("close", (code) => {
        flushLogRemainder("api-gateway", "build");
        if (code === 0) {
          resolve();
        } else {
          reject(new Error(`dotnet build failed with exit code ${code}`));
        }
      });
    }).finally(() => {
      buildPromise = null;
    });

    return buildPromise;
  }

  async function startUnit(unitId, { skipBuild = false } = {}) {
    const unit = unitMap.get(unitId);
    if (!unit) {
      const err = new Error(`Unknown unit: ${unitId}`);
      err.statusCode = 404;
      throw err;
    }

    const state = stateMap.get(unit.id);

    if (dryRun) {
      if (!state.desiredRunning) {
        state.desiredRunning = true;
        state.pid = ++dryRunPidSeed;
        state.status = "running";
        setLastError(unit.id, null);
        appendLog(
          unit.id,
          "system",
          `Dry-run started ${unit.id} on port ${unit.port} (pid ${state.pid})\n`
        );
      }
      return probeUnit(unit);
    }

    const current = await probeUnit(unit);
    if (current.status === "running") {
      state.status = "running";
      setLastError(unit.id, null);
      return current;
    }

    state.status = "starting";
    setLastError(unit.id, null);

    if (unit.id === "db-tunnel") {
      const scriptPath = path.join(repoRoot, "infrastructure", "scripts", "ssh-db-tunnel.ps1");
      try {
        await new Promise((resolve, reject) => {
          const child = spawn(
            "powershell.exe",
            ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", scriptPath, "-Action", "Start"],
            {
              cwd: repoRoot,
              env: envMap,
              windowsHide: true,
              stdio: ["ignore", "pipe", "pipe"],
            }
          );

          child.stdout?.on("data", (chunk) => appendLog(unit.id, "stdout", chunk.toString()));
          child.stderr?.on("data", (chunk) => appendLog(unit.id, "stderr", chunk.toString()));
          child.once("error", reject);
          child.once("close", (code) => {
            flushLogRemainder(unit.id, "stdout");
            if (code === 0) {
              resolve();
            } else {
              reject(new Error(`ssh-db-tunnel.ps1 exited with code ${code}`));
            }
          });
        });

        const probed = await probeUnit(unit);
        state.status = probed.status;
        if (probed.status !== "running") {
          setLastError(unit.id, "Tunnel started but not all DB ports (5432/27017/6379) opened.");
        }
        return probed;
      } catch (error) {
        state.status = "error";
        setLastError(unit.id, error.message);
        throw error;
      }
    }

    if (unit.category === "backend") {
      if (!skipBuild) {
        const dllPath = getBuildDllPath(repoRoot, unit.csproj);
        if (!fs.existsSync(dllPath)) {
          await ensureSolutionBuilt();
        }
      }

      const csprojAbs = path.join(repoRoot, unit.csproj);
      const dotnetExe = resolveDotnetExecutable(envMap);
      const childEnv = buildBackendEnv(unit, envMap);
      const child = spawn(dotnetExe, ["run", "--no-build", "--project", csprojAbs], {
        cwd: repoRoot,
        env: childEnv,
        windowsHide: true,
        stdio: ["ignore", "pipe", "pipe"],
      });

      state.child = child;
      state.pid = child.pid ?? null;
      appendLog(unit.id, "system", `Starting ${unit.id} on 127.0.0.1:${unit.port}\n`);

      child.stdout?.on("data", (chunk) => appendLog(unit.id, "stdout", chunk.toString()));
      child.stderr?.on("data", (chunk) => appendLog(unit.id, "stderr", chunk.toString()));
      child.once("error", (error) => {
        state.status = "error";
        setLastError(unit.id, error.message);
      });
      child.once("close", (code, signal) => {
        flushLogRemainder(unit.id, "stdout");
        flushLogRemainder(unit.id, "stderr");
        state.child = null;
        state.pid = null;
        if (state.status !== "stopped" && code !== 0 && code !== null) {
          state.status = "error";
          setLastError(unit.id, `Process exited with code ${code} (${signal || "exit"})`);
        } else if (state.status !== "error") {
          state.status = "stopped";
        }
      });

      const deadline = Date.now() + 30000;
      while (Date.now() < deadline) {
        if (state.status === "error" || state.child === null) {
          break;
        }
        const probe = await probeHttpUrl(unit.healthUrl, 1200);
        if (probe.ok) {
          state.status = "running";
          setLastError(unit.id, null);
          return probeUnit(unit);
        }
        await delay(400);
      }

      if (state.status !== "running") {
        if (state.status !== "error") {
          state.status = "error";
          setLastError(unit.id, `Timed out waiting for ${unit.healthUrl}`);
        }
      }
      return probeUnit(unit);
    }

    // Frontend Vite app
    const childEnv = buildFrontendEnv(unit, envMap);
    const command = process.platform === "win32" ? "cmd.exe" : "npm";
    const args =
      process.platform === "win32"
        ? ["/c", "npm", "--prefix", "frontend", "run", unit.npmScript]
        : ["--prefix", "frontend", "run", unit.npmScript];

    const child = spawn(command, args, {
      cwd: repoRoot,
      env: childEnv,
      windowsHide: true,
      stdio: ["ignore", "pipe", "pipe"],
    });

    state.child = child;
    state.pid = child.pid ?? null;
    appendLog(unit.id, "system", `Starting ${unit.id} on port ${unit.port}\n`);

    child.stdout?.on("data", (chunk) => appendLog(unit.id, "stdout", chunk.toString()));
    child.stderr?.on("data", (chunk) => appendLog(unit.id, "stderr", chunk.toString()));
    child.once("error", (error) => {
      state.status = "error";
      setLastError(unit.id, error.message);
    });
    child.once("close", (code, signal) => {
      flushLogRemainder(unit.id, "stdout");
      flushLogRemainder(unit.id, "stderr");
      state.child = null;
      state.pid = null;
      if (state.status !== "stopped" && code !== 0 && code !== null) {
        state.status = "error";
        setLastError(unit.id, `Process exited with code ${code} (${signal || "exit"})`);
      } else if (state.status !== "error") {
        state.status = "stopped";
      }
    });

    const deadline = Date.now() + 30000;
    while (Date.now() < deadline) {
      if (state.status === "error" || state.child === null) {
        break;
      }
      const probe = await probeHttpUrl(unit.healthUrl, 1200);
      if (probe.ok) {
        state.status = "running";
        setLastError(unit.id, null);
        return probeUnit(unit);
      }
      await delay(400);
    }

    if (state.status !== "running" && state.status !== "error") {
      state.status = "error";
      setLastError(unit.id, `Timed out waiting for ${unit.healthUrl}`);
    }
    return probeUnit(unit);
  }

  async function stopUnit(unitId) {
    const unit = unitMap.get(unitId);
    if (!unit) {
      const err = new Error(`Unknown unit: ${unitId}`);
      err.statusCode = 404;
      throw err;
    }

    const state = stateMap.get(unit.id);

    if (dryRun) {
      state.desiredRunning = false;
      state.pid = null;
      state.status = "stopped";
      setLastError(unit.id, null);
      appendLog(unit.id, "system", `Dry-run stopped ${unit.id}\n`);
      return probeUnit(unit);
    }

    state.status = "stopped";
    setLastError(unit.id, null);

    if (unit.id === "db-tunnel") {
      const scriptPath = path.join(repoRoot, "infrastructure", "scripts", "ssh-db-tunnel.ps1");
      await new Promise((resolve) => {
        const child = spawn(
          "powershell.exe",
          ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", scriptPath, "-Action", "Stop"],
          {
            cwd: repoRoot,
            env: envMap,
            windowsHide: true,
            stdio: ["ignore", "pipe", "pipe"],
          }
        );
        child.stdout?.on("data", (chunk) => appendLog(unit.id, "stdout", chunk.toString()));
        child.stderr?.on("data", (chunk) => appendLog(unit.id, "stderr", chunk.toString()));
        child.once("error", () => resolve());
        child.once("close", () => {
          flushLogRemainder(unit.id, "stdout");
          resolve();
        });
      });
      state.pid = null;
      return probeUnit(unit);
    }

    let pidToKill = state.pid || state.child?.pid || null;
    if (!pidToKill) {
      const probe = await probeHttpUrl(unit.healthUrl, 800);
      if (probe.ok) {
        pidToKill = await findListeningPidOnWindows(unit.port);
      }
    }

    if (pidToKill && pidToKill !== process.pid) {
      appendLog(unit.id, "system", `Stopping ${unit.id} (pid ${pidToKill})\n`);
      await killProcessTree(pidToKill);
    }

    state.child = null;
    state.pid = null;
    state.status = "stopped";
    return probeUnit(unit);
  }

  async function restartUnit(unitId) {
    await stopUnit(unitId);
    return startUnit(unitId);
  }

  async function startAll() {
    if (batchOperation) {
      return {
        statusCode: 202,
        body: redactValue(
          {
            ok: true,
            accepted: true,
            operationInProgress: batchOperation,
            message: `Operation '${batchOperation}' is already in progress.`,
          },
          envMap
        ),
      };
    }

    batchOperation = "start-all";
    try {
      await refreshEnv();

      // 1. Start SSH DB tunnel first.
      const tunnelResult = await startUnit("db-tunnel");
      if (tunnelResult.status !== "running") {
        const err = new Error(
          tunnelResult.lastError || "SSH DB Tunnel failed to reach running state."
        );
        err.statusCode = 500;
        throw err;
      }

      // 2. Single preflight solution build to prevent MSBuild contention.
      await ensureSolutionBuilt();

      // 3. Start 12 domain backend services (concurrency 4 to keep CPU smooth without MSBuild lock).
      const domainServices = registry.filter(
        (u) => u.category === "backend" && u.id !== "api-gateway"
      );
      const batchSize = 4;
      for (let i = 0; i < domainServices.length; i += batchSize) {
        const slice = domainServices.slice(i, i + batchSize);
        await Promise.all(slice.map((u) => startUnit(u.id, { skipBuild: true })));
      }

      // 4. Start API Gateway after downstream services.
      await startUnit("api-gateway", { skipBuild: true });

      // 5. Start 3 Vite frontend apps.
      const frontendApps = registry.filter((u) => u.category === "frontend");
      await Promise.all(frontendApps.map((u) => startUnit(u.id)));

      const statusPayload = await getStatus();
      return {
        statusCode: 200,
        body: statusPayload,
      };
    } finally {
      batchOperation = null;
    }
  }

  async function stopAll() {
    if (batchOperation) {
      return {
        statusCode: 202,
        body: redactValue(
          {
            ok: true,
            accepted: true,
            operationInProgress: batchOperation,
            message: `Operation '${batchOperation}' is already in progress.`,
          },
          envMap
        ),
      };
    }

    batchOperation = "stop-all";
    try {
      // 1. Stop 3 frontend apps.
      const frontendApps = registry.filter((u) => u.category === "frontend");
      await Promise.all(frontendApps.map((u) => stopUnit(u.id)));

      // 2. Stop API Gateway, then 12 backend services.
      await stopUnit("api-gateway");
      const domainServices = registry.filter(
        (u) => u.category === "backend" && u.id !== "api-gateway"
      );
      await Promise.all(domainServices.map((u) => stopUnit(u.id)));

      // 3. Stop SSH DB tunnel.
      await stopUnit("db-tunnel");

      const statusPayload = await getStatus();
      return {
        statusCode: 200,
        body: statusPayload,
      };
    } finally {
      batchOperation = null;
    }
  }

  async function getLogs(unitId, tailRaw) {
    const unit = unitMap.get(unitId);
    if (!unit) {
      const err = new Error(`Unknown unit: ${unitId}`);
      err.statusCode = 404;
      throw err;
    }

    const parsedTail = Number.parseInt(String(tailRaw ?? "200"), 10);
    const tail = Number.isFinite(parsedTail)
      ? Math.max(1, Math.min(MAX_LOG_LINES, parsedTail))
      : 200;

    const probed = await probeUnit(unit);
    const state = stateMap.get(unit.id);
    const lines = state.logs.slice(-tail).map((line) => redactSecrets(line, envMap));

    return redactValue(
      {
        id: unit.id,
        status: probed.status,
        lines,
      },
      envMap
    );
  }

  return {
    getEnvMap: () => envMap,
    refreshEnv,
    getStatus,
    startUnit,
    stopUnit,
    restartUnit,
    startAll,
    stopAll,
    getLogs,
    appendLog,
  };
}

function writeJson(res, statusCode, payload, corsOrigin, envMap) {
  const safePayload = redactValue(payload, envMap);
  const headers = {
    "Content-Type": "application/json; charset=utf-8",
    "Cache-Control": "no-store",
    "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type, Authorization",
  };
  if (corsOrigin !== null) {
    headers["Access-Control-Allow-Origin"] = corsOrigin;
    if (corsOrigin !== "null") {
      headers.Vary = "Origin";
    }
  }
  res.writeHead(statusCode, headers);
  res.end(JSON.stringify(safePayload));
}

export function createControlServer(runtimeOrOptions = {}) {
  const runtime =
    typeof runtimeOrOptions.getStatus === "function"
      ? runtimeOrOptions
      : createControlRuntime(runtimeOrOptions);

  const server = http.createServer(async (req, res) => {
    const corsOrigin = resolveCorsOrigin(req.headers.origin);
    const envMap = runtime.getEnvMap();

    if (req.method === "OPTIONS") {
      const headers = {
        "Access-Control-Allow-Methods": "GET, POST, OPTIONS",
        "Access-Control-Allow-Headers": "Content-Type, Authorization",
      };
      if (corsOrigin !== null) {
        headers["Access-Control-Allow-Origin"] = corsOrigin;
        if (corsOrigin !== "null") {
          headers.Vary = "Origin";
        }
      }
      res.writeHead(204, headers);
      res.end();
      return;
    }

    try {
      const requestUrl = new URL(req.url || "/", "http://127.0.0.1");
      const pathname = requestUrl.pathname;

      if (req.method === "GET" && pathname === "/api/control/status") {
        const status = await runtime.getStatus();
        writeJson(res, 200, status, corsOrigin, envMap);
        return;
      }

      if (req.method === "POST" && pathname === "/api/control/start-all") {
        const result = await runtime.startAll();
        writeJson(res, result.statusCode, result.body, corsOrigin, envMap);
        return;
      }

      if (req.method === "POST" && pathname === "/api/control/stop-all") {
        const result = await runtime.stopAll();
        writeJson(res, result.statusCode, result.body, corsOrigin, envMap);
        return;
      }

      const serviceActionMatch = pathname.match(
        /^\/api\/control\/service\/([a-z0-9-]+)\/(start|stop|restart)$/
      );
      if (req.method === "POST" && serviceActionMatch) {
        const [, unitId, action] = serviceActionMatch;
        let unitStatus;
        if (action === "start") {
          unitStatus = await runtime.startUnit(unitId);
        } else if (action === "stop") {
          unitStatus = await runtime.stopUnit(unitId);
        } else {
          unitStatus = await runtime.restartUnit(unitId);
        }
        writeJson(res, 200, { ok: true, unit: unitStatus }, corsOrigin, envMap);
        return;
      }

      const logsMatch = pathname.match(/^\/api\/control\/service\/([a-z0-9-]+)\/logs$/);
      if (req.method === "GET" && logsMatch) {
        const [, unitId] = logsMatch;
        const tail = requestUrl.searchParams.get("tail");
        const logs = await runtime.getLogs(unitId, tail);
        writeJson(res, 200, logs, corsOrigin, envMap);
        return;
      }

      writeJson(res, 404, { ok: false, error: "Not found" }, corsOrigin, envMap);
    } catch (error) {
      const statusCode = error?.statusCode || 500;
      writeJson(
        res,
        statusCode,
        {
          ok: false,
          error: redactSecrets(error?.message || "Internal server error", envMap),
        },
        corsOrigin,
        envMap
      );
    }
  });

  return { server, runtime };
}

async function main() {
  const repoRoot = DEFAULT_REPO_ROOT;
  const dryRun = process.env.CONTROL_DRY_RUN === "1";
  const loaded = await loadDeployEnvAsync({ repoRoot, dryRun });
  const portRaw = loaded.envMap.CONTROL_SERVER_PORT || process.env.CONTROL_SERVER_PORT || "5199";
  const port = Number.parseInt(portRaw, 10) || DEFAULT_CONTROL_PORT;

  const runtime = createControlRuntime({
    repoRoot,
    dryRun,
    envMap: loaded.envMap,
    envLoaded: loaded.envLoaded,
  });

  const { server } = createControlServer(runtime);

  server.listen(port, "127.0.0.1", () => {
    const address = server.address();
    const boundPort = typeof address === "object" && address ? address.port : port;
    console.log(
      redactSecrets(
        `Clinic SaaS Control Server listening on http://127.0.0.1:${boundPort} (envLoaded=${loaded.envLoaded}, dryRun=${dryRun})`,
        loaded.envMap
      )
    );
  });

  const shutdown = async () => {
    server.close(() => process.exit(0));
  };

  process.on("SIGINT", shutdown);
  process.on("SIGTERM", shutdown);
}

const isEntrypoint =
  process.argv[1] && path.resolve(process.argv[1]) === path.resolve(__filename);

if (isEntrypoint) {
  main().catch((error) => {
    console.error(redactSecrets(error?.stack || error?.message || String(error), process.env));
    process.exit(1);
  });
}
