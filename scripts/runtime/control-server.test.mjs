import assert from "node:assert/strict";
import path from "node:path";
import test from "node:test";
import {
  buildBackendEnv,
  createControlRuntime,
  createControlServer,
  extractCollectionCount,
  redactSecrets,
  resolveCorsOrigin,
  resolveDotnetExecutable,
} from "./control-server.mjs";

function listenEphemeral(server) {
  return new Promise((resolve, reject) => {
    server.once("error", reject);
    server.listen(0, "127.0.0.1", () => {
      const addr = server.address();
      resolve(typeof addr === "object" && addr ? addr.port : 0);
    });
  });
}

function closeServer(server) {
  return new Promise((resolve) => server.close(() => resolve()));
}

test("redactSecrets masks env secrets, URL credentials, connection strings, ssh keys, and non-loopback IPs", () => {
  const envMap = {
    DEPLOY_HOST: "203.0.113.45",
    DEPLOY_USER: "deploy_admin",
    SSH_KEY_PATH: "C:\\Users\\tester\\.ssh\\clinic_prod_ed25519",
    CLINICSAAS_TENANT_SERVICE_POSTGRES:
      "Host=203.0.113.45;Port=5432;Database=clinic_saas_dev;Username=clinic_u;Password=SuperSecretPgPass123",
    CLINICSAAS_WEBSITE_CMS_MONGODB:
      "mongodb://cms_user:MongoPass456@203.0.113.45:27017/clinic_saas_cms_dev?authSource=admin",
    REDIS_CONNECTION_STRING: "redis://default:RedisSecret789@203.0.113.45:6379",
    IdentityService__ClinicAdminJwt__SigningKey: "JwtSigningKeyMustNeverLeakInLogsOrResponses",
    VITE_CLINIC_TENANT_ID: "11111111-2222-3333-4444-555555555555",
  };

  const sample = [
    "ssh -p 2222 -i C:\\Users\\tester\\.ssh\\clinic_prod_ed25519 deploy_admin@203.0.113.45",
    "postgres://clinic_u:SuperSecretPgPass123@198.51.100.12:5432/clinic_saas_dev",
    "mongodb+srv://admin:AnotherSecret99@db.example.com/clinic",
    "redis://default:RedisSecret789@198.51.100.12:6379",
    "Host=198.51.100.88;Port=5432;Password=InlinePass!99;Database=clinic",
    "JwtSigningKeyMustNeverLeakInLogsOrResponses",
    "Loopback stays visible: http://127.0.0.1:5018/health and 0.0.0.0:5173",
    "Tenant UUID stays visible: 11111111-2222-3333-4444-555555555555",
  ].join("\n");

  const redacted = redactSecrets(sample, envMap);

  assert.equal(redacted.includes("203.0.113.45"), false);
  assert.equal(redacted.includes("198.51.100.12"), false);
  assert.equal(redacted.includes("198.51.100.88"), false);
  assert.equal(redacted.includes("deploy_admin"), false);
  assert.equal(redacted.includes("clinic_prod_ed25519"), false);
  assert.equal(redacted.includes("SuperSecretPgPass123"), false);
  assert.equal(redacted.includes("MongoPass456"), false);
  assert.equal(redacted.includes("RedisSecret789"), false);
  assert.equal(redacted.includes("AnotherSecret99"), false);
  assert.equal(redacted.includes("InlinePass!99"), false);
  assert.equal(redacted.includes("JwtSigningKeyMustNeverLeakInLogsOrResponses"), false);

  assert.equal(redacted.includes("http://127.0.0.1:5018/health"), true);
  assert.equal(redacted.includes("0.0.0.0:5173"), true);
  assert.equal(redacted.includes("11111111-2222-3333-4444-555555555555"), true);
  assert.equal(redacted.includes("[REDACTED]"), true);
});

test("resolveCorsOrigin allows localhost, 127.0.0.1, and Origin: null only", () => {
  assert.equal(resolveCorsOrigin("http://localhost:5173"), "http://localhost:5173");
  assert.equal(resolveCorsOrigin("http://127.0.0.1:5174"), "http://127.0.0.1:5174");
  assert.equal(resolveCorsOrigin("null"), "null");
  assert.equal(resolveCorsOrigin("https://evil.example.com"), null);
});

test("extractCollectionCount handles arrays, totalCount, and named list properties", () => {
  assert.equal(extractCollectionCount([1, 2, 3]), 3);
  assert.equal(extractCollectionCount({ totalCount: 27, items: [1, 2] }), 27);
  assert.equal(extractCollectionCount({ tenants: [{ id: 1 }, { id: 2 }] }), 2);
  assert.equal(extractCollectionCount(null), null);
});

test("resolveDotnetExecutable and buildBackendEnv prefer 64-bit dotnet and configure PATH + DOTNET_ROOT", () => {
  assert.equal(
    resolveDotnetExecutable({ DOTNET_EXE: "D:\\custom\\dotnet\\dotnet.exe" }),
    "D:\\custom\\dotnet\\dotnet.exe"
  );

  const rootCandidate = path.join("D:\\sdk\\dotnet9", "dotnet.exe");
  assert.equal(
    resolveDotnetExecutable(
      { DOTNET_ROOT: "D:\\sdk\\dotnet9" },
      { platform: "win32", existsSync: (p) => p === rootCandidate }
    ),
    rootCandidate
  );

  const win64Candidate = "C:\\Program Files\\dotnet\\dotnet.exe";
  assert.equal(
    resolveDotnetExecutable(
      { ProgramW6432: "C:\\Program Files" },
      { platform: "win32", existsSync: (p) => p === win64Candidate }
    ),
    win64Candidate
  );

  assert.equal(
    resolveDotnetExecutable({}, { platform: "linux", existsSync: () => false }),
    "dotnet"
  );

  const backendEnv = buildBackendEnv(
    { port: 5018 },
    {
      DOTNET_EXE: "C:\\Program Files\\dotnet\\dotnet.exe",
      Path: "C:\\Program Files (x86)\\dotnet;C:\\Windows\\System32",
    }
  );
  assert.equal(backendEnv.DOTNET_ROOT, "C:\\Program Files\\dotnet");
  assert.equal(backendEnv.Path, undefined);
  assert.equal(
    backendEnv.PATH,
    `C:\\Program Files\\dotnet${path.delimiter}C:\\Program Files (x86)\\dotnet;C:\\Windows\\System32`
  );
});

test("HTTP control server exposes status, CORS preflight, 404, logs redaction, and dry-run start/stop", async () => {
  const envMap = {
    DEPLOY_HOST: "203.0.113.77",
    DEPLOY_USER: "secret_ops",
    SSH_KEY_PATH: "C:\\keys\\secret_key",
    CLINICSAAS_TENANT_SERVICE_POSTGRES: "Host=203.0.113.77;Password=DbPass!123;Database=clinic",
    VITE_CLINIC_TENANT_ID: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
  };

  const runtime = createControlRuntime({
    dryRun: true,
    envMap,
    envLoaded: true,
    fetchDbSummary: async ({ gatewayRunning, activeTenantId, checkedAtUtc }) => ({
      available: gatewayRunning,
      tenantCount: gatewayRunning ? 27 : null,
      activeTenantId,
      servicesCount: gatewayRunning ? 6 : null,
      staffCount: gatewayRunning ? 4 : null,
      appointmentsCount: gatewayRunning ? 12 : null,
      patientsCount: gatewayRunning ? 9 : null,
      clinicalRecordsCount: null,
      clinicInvoicesCount: null,
      checkedAtUtc,
    }),
  });

  const { server } = createControlServer(runtime);
  const port = await listenEphemeral(server);
  const baseUrl = `http://127.0.0.1:${port}`;

  try {
    // 1. OPTIONS preflight with Origin: null (file:// overview)
    const preflight = await fetch(`${baseUrl}/api/control/status`, {
      method: "OPTIONS",
      headers: { Origin: "null" },
    });
    assert.equal(preflight.status, 204);
    assert.equal(preflight.headers.get("access-control-allow-origin"), "null");

    // 2. Initial GET /api/control/status (all 17 units stopped, secrets never exposed)
    const statusRes = await fetch(`${baseUrl}/api/control/status`, {
      headers: { Origin: "http://localhost:5175" },
    });
    assert.equal(statusRes.status, 200);
    assert.equal(statusRes.headers.get("access-control-allow-origin"), "http://localhost:5175");
    const statusText = await statusRes.text();
    assert.equal(statusText.includes("203.0.113.77"), false);
    assert.equal(statusText.includes("secret_ops"), false);
    assert.equal(statusText.includes("DbPass!123"), false);

    const statusJson = JSON.parse(statusText);
    assert.equal(statusJson.envLoaded, true);
    assert.equal(statusJson.activeTenantId, "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    assert.equal(statusJson.units.length, 17);
    assert.equal(statusJson.dbSummary.available, false);
    assert.equal(statusJson.dbSummary.tenantCount, null);

    // 3. Unknown service returns 404
    const unknownRes = await fetch(`${baseUrl}/api/control/service/does-not-exist/start`, {
      method: "POST",
    });
    assert.equal(unknownRes.status, 404);

    // 4. Dry-run start-all transitions all 17 units to running
    const startAllRes = await fetch(`${baseUrl}/api/control/start-all`, {
      method: "POST",
    });
    assert.equal(startAllRes.status, 200);
    const startAllJson = await startAllRes.json();
    assert.equal(
      startAllJson.units.every((u) => u.status === "running"),
      true
    );
    assert.equal(startAllJson.dbSummary.available, true);
    assert.equal(startAllJson.dbSummary.tenantCount, 27);

    // 5. Logs endpoint returns redacted lines
    runtime.appendLog(
      "tenant-service",
      "stdout",
      "Connected to Host=203.0.113.77;Password=DbPass!123 via secret_ops\n"
    );
    const logsRes = await fetch(`${baseUrl}/api/control/service/tenant-service/logs?tail=50`);
    assert.equal(logsRes.status, 200);
    const logsJson = await logsRes.json();
    assert.equal(logsJson.id, "tenant-service");
    assert.equal(logsJson.status, "running");
    assert.equal(logsJson.lines.some((line) => line.includes("203.0.113.77")), false);
    assert.equal(logsJson.lines.some((line) => line.includes("DbPass!123")), false);
    assert.equal(logsJson.lines.some((line) => line.includes("secret_ops")), false);
    assert.equal(logsJson.lines.some((line) => line.includes("[REDACTED]")), true);

    // 6. Single service restart + stop-all
    const restartRes = await fetch(`${baseUrl}/api/control/service/public-web/restart`, {
      method: "POST",
    });
    assert.equal(restartRes.status, 200);
    const restartJson = await restartRes.json();
    assert.equal(restartJson.unit.status, "running");

    const stopAllRes = await fetch(`${baseUrl}/api/control/stop-all`, {
      method: "POST",
    });
    assert.equal(stopAllRes.status, 200);
    const stopAllJson = await stopAllRes.json();
    assert.equal(
      stopAllJson.units.every((u) => u.status === "stopped"),
      true
    );
  } finally {
    await closeServer(server);
  }
});
