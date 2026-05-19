# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-19

## Vai Tro File

File nay la active plan de agent moi resume Backend/DevOps ma khong phai doc archive. Khong dung file nay lam lich su append-only; sau moi luot chi cap nhat trang thai hien tai, diem dung, buoc tiep theo, verify va blocker.

Archive chi tiet: `temp/archive/plan.backend.history.md`. Chi doc archive khi owner yeu cau ro, active plan tro toi section cu the, hoac can bang chung debug cu.

## Current Active Slice

**BE-BOOK-DIRECT-01 - Booking Service direct route guard parity (Done/Verified 2026-05-19).**

Goal:
- Harden Booking Service direct HTTP boundary cho appointment routes vi booking data tenant-owned va gateway chi la mot boundary.
- Giu forward-only gateway hien tai khong bi pha: direct service chap nhan request noi bo co `X-Tenant-Id` hop le, role header co the thieu trong placeholder phase, nhung role header sai/user role sai phai fail `403`.
- Khong sua Booking persistence/schema.

Scope:
- `backend/services/booking-service/src/BookingService.Api/Endpoints/BookingEndpoints.cs`
- `backend/services/booking-service/src/BookingService.Api/Program.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingEndpointTests.cs`
- `backend/services/booking-service/tests/BookingService.Tests/BookingService.Tests.csproj`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`
- `docs/current-task.md`

TDD:
- RED: them `BookingEndpointTests`; target FAIL 4/5 vi missing tenant metadata/guard, missing tenant header/mismatch/wrong role van tra `200`.
- GREEN: them tenant/role metadata, tenant context middleware pipeline va endpoint filters cho route/header tenant mismatch + role header sai.

Verify snapshot 2026-05-19:
```txt
npx gitnexus analyze: PASS, index refreshed.
GitNexus impact MapBookingEndpoints: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\booking-service\tests\BookingService.Tests\BookingService.Tests.csproj --filter BookingEndpointTests: RED FAIL 4/5 before guard, GREEN PASS 5/5 after.
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error after separate rerun.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 180/180 tests.
Re-verify sau lock cleanup: dotnet build-server shutdown cleared stale MSBuild/Roslyn servers; git diff --check PASS; restore PASS; build PASS 0 warning/error; test PASS 180/180.
gitnexus detect-changes --scope all: PASS, risk HIGH do MapBookingEndpoints affects 8 Booking direct persistence/list/get/create/update/date-time conversion flows.
```

Blockers/caveats:
- Runtime Booking Gateway real smoke van blocked do thieu env URL an toan.

Next step:
1. Commit slice backend/docs bang pathspec ro.
2. Sau Booking direct guard, direct guard hardening cho Customer/Catalog/Booking da het actionable local scope tu plan; runtime smoke tiep tuc blocked neu env URL van thieu.

## Previous Active Slice

**BE-CAT-DIRECT-01 - Catalog Service direct route guard parity (Done/Verified 2026-05-19).**

Goal:
- Harden Catalog Service direct HTTP boundary cho service/staff routes vi catalog data tenant-owned va gateway chi la mot boundary.
- Giu forward-only gateway hien tai khong bi pha: direct service chap nhan request noi bo co `X-Tenant-Id` hop le, role header co the thieu trong placeholder phase, nhung role header sai/user role sai phai fail `403`.
- Khong sua Catalog persistence/schema.

Scope:
- `backend/services/catalog-service/src/CatalogService.Api/Endpoints/CatalogEndpoints.cs`
- `backend/services/catalog-service/src/CatalogService.Api/Program.cs`
- `backend/services/catalog-service/tests/CatalogService.Tests/CatalogEndpointTests.cs`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`
- `docs/current-task.md`

TDD:
- RED: mo rong `CatalogEndpointTests`; target FAIL 4/6 vi missing tenant metadata/guard, missing tenant header/mismatch/wrong role van tra `200`.
- GREEN: them tenant/role metadata, tenant context middleware pipeline va endpoint filters cho route/header tenant mismatch + role header sai.

Verify snapshot 2026-05-19:
```txt
npx gitnexus analyze: PASS, index refreshed.
GitNexus impact MapCatalogEndpoints: LOW, 0 upstream/process affected.
GitNexus impact CatalogEndpointTests: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter CatalogEndpointTests: RED FAIL 4/6 before guard, GREEN PASS 6/6 after.
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error after separate rerun.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 175/175 tests.
gitnexus detect-changes --scope all: PASS, risk HIGH do MapCatalogEndpoints affects 6 Catalog direct persistence/list/get/create/update flows.
```

Blockers/caveats:
- Runtime Catalog Gateway real create/update smoke van blocked do thieu env URL/tenant GUID an toan.
- Direct Booking route guard parity chua lam trong slice nay.

Next step:
1. Commit slice backend/docs bang pathspec ro.
2. Khi env du: runtime smoke Catalog Gateway create/update.
3. Neu env van thieu va tiep tuc hardening: Booking Service direct route guard parity theo TDD.

## Previous Active Slice

**BE-CUST-DIRECT-01 - Customer Service direct route guard parity (Done/Verified 2026-05-19).**

Goal:
- Harden Customer Service direct HTTP boundary cho patient routes vi patients la tenant-owned/PII data.
- Giu forward-only gateway hien tai khong bi pha: direct service chap nhan request noi bo co `X-Tenant-Id` hop le, role header co the thieu trong placeholder phase, nhung role header sai/user role sai phai fail `403`.
- Khong sua Customer persistence/schema.

Scope:
- `backend/services/customer-service/src/CustomerService.Api/Endpoints/CustomerEndpoints.cs`
- `backend/services/customer-service/src/CustomerService.Api/Program.cs`
- `backend/services/customer-service/tests/CustomerService.Tests/CustomerEndpointTests.cs`
- `backend/services/customer-service/tests/CustomerService.Tests/CustomerService.Tests.csproj`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`
- `docs/current-task.md`

TDD:
- RED: them `CustomerEndpointTests`; target FAIL 4/5 vi missing tenant metadata/guard, missing tenant header/mismatch/wrong role van tra `200`.
- GREEN: them tenant/role metadata, tenant context middleware pipeline va endpoint filters cho route/header tenant mismatch + role header sai.

Verify snapshot 2026-05-19:
```txt
npx gitnexus analyze: PASS, index refreshed.
GitNexus impact MapCustomerEndpoints: LOW, 0 upstream/process affected.
GitNexus impact CustomerEndpoints: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerEndpointTests: RED FAIL 4/5 before guard, GREEN PASS 5/5 after.
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 170/170 tests.
gitnexus detect-changes --scope all: PASS, risk HIGH do MapCustomerEndpoints affects 6 Customer direct persistence/list/get/create flows.
```

Blockers/caveats:
- Runtime Customer Gateway `/patients` smoke van blocked do thieu `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL`.
- `deploy.local.ps1` hien chi co `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH`; khong ghi/suy luan secret hoac runtime URL.
- Direct Catalog/Booking route guard parity chua lam trong slice nay.

Next step:
1. Commit slice backend/docs bang pathspec ro.
2. Khi env du: runtime smoke Customer Gateway `/patients`.
3. Neu env van thieu va tiep tuc hardening: Catalog Service hoac Booking Service direct route guard parity theo TDD.

## Previous Active Slice

**BE-WCMS-15 - WebsiteCmsService direct route role guard parity (Done/Verified 2026-05-19).**

Goal:
- Harden WebsiteCmsService direct HTTP boundary cho cac route ngoai settings.
- Chung minh thieu tenant header, tenant mismatch va sai `X-Clinic-Role` khong vao handler/repository.
- Giu placeholder behavior hien tai: khong bat buoc role header neu user context chua co role, nhung header/user role sai thi fail `403`.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

TDD:
- RED: them `WebsiteCmsNonSettingsRoute_WrongClinicRoleHeader_ReturnsForbidden`; target FAIL 9/27 vi request wrong role van forward vao handler/repository.
- GREEN: them `RequireClinicAdminWhenRoleIsPresentAsync` endpoint filter vao WebsiteCmsService route group, tuong thich behavior Phase4 gateway.

Verify snapshot 2026-05-19:
```txt
GitNexus impact WebsiteCmsEndpointMetadataTests: LOW, 0 upstream/process affected.
GitNexus impact MapWebsiteCmsEndpoints: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsNonSettingsRoute: RED FAIL 9/27 before filter, GREEN PASS 27/27 after.
C:\Program Files\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsEndpointMetadataTests: PASS 31/31.
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 165/165 tests.
gitnexus detect-changes --scope all: PASS, risk HIGH do MapWebsiteCmsEndpoints route group affects 13 Website CMS direct flows.
```

Blockers/caveats:
- Runtime Website CMS re-smoke van blocked do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB` sau khi nap `deploy.local.ps1`.
- `D:\tools\dotnet\dotnet.exe` khong ton tai trong shell nay; verify dung `C:\Program Files\dotnet\dotnet.exe`.

Next step:
1. Khi env du: runtime smoke Website CMS/gateway.
2. Neu env van thieu: tiep tuc hardening chi khi co slice ro, uu tien Mongo repository integration khi Docker kha dung hoac route/security gap co RED ro.

## Previous Active Slice

**BE-WCMS-14 - Website CMS gateway non-settings guard parity (Done/Verified 2026-05-19).**

Goal:
- Harden API Gateway Website CMS HTTP-layer guard parity cho cac route ngoai settings khi runtime env chua du.
- Chung minh non-settings routes deu khong forward khi thieu tenant header, tenant route/header mismatch, hoac sai `X-Clinic-Role`.
- Khong sua production route/source trong slice nay.

Scope:
- `backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs`
- `docs/current-task.backend.md`
- `temp/plan.backend.md`

Acceptance/verify:
- Tat ca cases trong `WebsiteCmsNonSettingsForwardingCases` co guard coverage:
  - missing `X-Tenant-Id` => `400 BadRequest`, `InvocationCount == 0`
  - tenant mismatch => `403 Forbidden`, `InvocationCount == 0`
  - wrong clinic role => `403 Forbidden`, `InvocationCount == 0`
- Valid forwarding coverage tu BE-WCMS-13 van pass.
- Full backend build/test PASS.

Verify snapshot 2026-05-19:
```txt
npx gitnexus analyze: PASS, index refreshed.
GitNexus impact WebsiteCmsGatewayEndpointMetadataTests: LOW, 0 upstream/process affected.
GitNexus impact RecordingWebsiteCmsServiceClient: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsNonSettingsRoute: PASS 36/36.
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 138/138 tests.
gitnexus detect-changes --scope all: PASS, risk LOW, 0 affected processes.
```

Blockers/caveats:
- `D:\tools\dotnet\dotnet.exe` khong ton tai trong shell nay; verify dung `C:\Program Files\dotnet\dotnet.exe` co san.
- Runtime Website CMS re-smoke van blocked do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB` sau khi nap `deploy.local.ps1`.
- `npx gitnexus analyze` cap nhat GitNexus counts trong `AGENTS.md`/`CLAUDE.md`; khong stage vao slice test-hardening.

Next step:
1. Khi env du: runtime smoke Website CMS/gateway hoac Customer Gateway `/patients`.
2. Neu env van thieu va tiep tuc hardening: WebsiteCmsService route parity theo tung route hoac Mongo repository integration khi Docker kha dung.

## Previous Active Slice

**BE-CAT-UPD-01 - Catalog service update route (Local verified / runtime smoke pending env 2026-05-19).**

Goal:
- Hoan thien Catalog service update path de Clinic Admin co the update service qua gateway.
- Giu boundary: Catalog Service so huu persistence; API Gateway chi forward-only, khong truy DB.
- Reuse repository `UpdateAsync` san co; khong sua schema/migration.

Scope:
- `backend/services/catalog-service/src/CatalogService.Application/CatalogHandler.cs`
- `backend/services/catalog-service/src/CatalogService.Api/Endpoints/CatalogEndpoints.cs`
- `backend/services/catalog-service/tests/CatalogService.Tests/CatalogHandlerTests.cs`
- `backend/services/catalog-service/tests/CatalogService.Tests/CatalogEndpointTests.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/Catalog/ICatalogServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Catalog/CatalogServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CatalogGatewayEndpoints.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`
- Docs checkpoint backend/dashboard/plan.

Acceptance/verify:
- Catalog Service direct route `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}` returns updated entity, returns `404` when service is missing.
- Catalog Service direct route maps application validation for blank `name` to `400 ValidationProblem` and does not call repository update.
- Gateway route `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}` is registered with Clinic Admin + tenant metadata and forwards JSON body to Catalog Service.
- Tenant guard stays on gateway group; gateway propagates `X-Tenant-Id` and correlation id.
- Full backend build/test PASS.

Verify snapshot 2026-05-19:
```txt
GitNexus impact CatalogHandler/MapCatalogEndpoints/ICatalogServiceClient/CatalogServiceClient/MapCatalogGatewayEndpoints: LOW.
C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter "UpdateService": RED FAIL before code, GREEN PASS 2/2 after.
C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter "CatalogUpdateServiceRoute_ValidTenantHeader_ForwardsToCatalogService|MapClinicOperationRoutes_RegistersClinicAdminTenantMetadata": RED FAIL before route/client, GREEN PASS 2/2 after.
C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter UpdateService_BlankName_ReturnsBadRequest: RED FAIL before HTTP boundary mapping, GREEN PASS 1/1 after.
Catalog Service tests: PASS 10/10.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 111/111 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL because current dirty worktree includes existing frontend/docs changes outside this slice; Catalog affected flows are MapCatalogEndpoints/MapCatalogGatewayEndpoints.
Commit: 701cdaa feat: harden backend tenant boundaries (squashed backend slice).
```

Blockers/caveats:
- Runtime smoke qua gateway chua chay vi thieu `API_GATEWAY_URL`/`CATALOG_SERVICE_URL` an toan trong shell/session.
- Worktree sau commit code chi con docs/tooling checkpoint; khong push.

Next step:
1. Khi env runtime du, smoke `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}` qua gateway: happy path `200`, missing service `404`, tenant mismatch `403`, wrong clinic role `403`.
2. Neu owner yeu cau commit, split backend Catalog/Gateway/test/docs hop ly, khong stage generated artifacts.

## Previous Active Slice

**BE-WCMS-13 - Website CMS gateway non-settings HTTP coverage (Done/Verified 2026-05-19).**

Goal:
- Harden API Gateway Website CMS HTTP-layer tests cho cac route ngoai settings khi runtime env khong can dung cho slice test-only.
- Chung minh tenant header hop le forward qua Website CMS client va propagate correlation id cho sliders/pages/publish/publish-history.
- Khong sua production route/source trong slice nay.

Scope:
- `backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs`
- Docs checkpoint backend/dashboard/plan.

TDD:
- RED: them `WebsiteCmsNonSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService` voi 9 cases. Target test FAIL 9/9 dung ly do `RecordingWebsiteCmsServiceClient` throw `NotSupportedException` cho non-settings routes.
- GREEN: mo rong `RecordingWebsiteCmsServiceClient` test-only de return contract response toi thieu cho sliders/pages/publish va ghi nhan tenant/correlation.

Verify snapshot 2026-05-19:
```txt
GitNexus impact MapWebsiteCmsContract: LOW, 1 direct caller/process MapPhase4ContractEndpoints.
GitNexus impact WebsiteCmsGatewayEndpointMetadataTests: LOW, 0 upstream/process affected.
C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsNonSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService: RED FAIL 9/9 before fake-client update, GREEN PASS 9/9 after.
C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests: PASS 14/14.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 106/106 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk medium do current dirty worktree includes existing frontend/docs changes; BE-WCMS change is test-only.
Commit: 701cdaa feat: harden backend tenant boundaries (squashed backend slice).
```

Blockers/caveats:
- Runtime Website CMS re-smoke khong chay trong slice nay; neu can E2E moi van can env an toan `API_GATEWAY_URL`/`WEBSITE_CMS_URL`/Mongo runtime nhu blocker cu.
- Worktree co san diff frontend/docs khong thuoc slice nay va duoc giu nguyen.

Next step:
1. Neu tiep tuc hardening khi env runtime van thieu: them HTTP-layer forbidden-path parity cho non-settings routes hoac WebsiteCmsService route parity theo tung route.
2. Neu env du: uu tien runtime smoke Website CMS/gateway hoac Customer Gateway `/patients` theo blocker hien tai.

## Previous Active Slice

**BE-CUST-GW-01 - Customer Gateway route (Local verified / runtime smoke pending env 2026-05-19).**

Goal:
- Them API Gateway forward-only cho Customer Service de Clinic Admin `/patients` co the goi qua gateway tenant-scoped.
- Giu boundary: API Gateway khong truy DB, Customer Service tiep tuc so huu PostgreSQL `customer.patients`.
- Enforce tenant route/header match va Clinic Admin role guard giong Catalog/Booking.
- Thieu Clinic Admin role header/claims phai fail `403`; khong forward ngam request tenant-owned.

Scope:
- `backend/services/api-gateway/src/ApiGateway.Application/Customer/ICustomerServiceClient.cs`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/Customer/*`
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CustomerGatewayEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/Program.cs`
- `backend/services/api-gateway/src/ApiGateway.Api/appsettings*.json`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/*Customer*`
- Docs checkpoint backend/dashboard/plan.

Acceptance/verify:
- Gateway routes:
  - `GET /api/tenants/{tenantId}/patients/`
  - `GET /api/tenants/{tenantId}/patients/{patientId}`
  - `POST /api/tenants/{tenantId}/patients/`
- Route metadata co `ClinicAdmin` + tenant scope.
- Tenant mismatch, thieu role va wrong `X-Clinic-Role` tra `403`, khong forward.
- Valid request forward sang `ICustomerServiceClient`, propagate `X-Tenant-Id` va correlation id.
- Full backend restore/build/test PASS.

Verify snapshot 2026-05-19:
```txt
GitNexus status: up-to-date.
GitNexus impact MapCustomerEndpoints: LOW, 0 direct/process affected.
GitNexus impact MapCatalogGatewayEndpoints/MapBookingGatewayEndpoints/createClinicOperationsApiClient: LOW.
TDD RED: ApiGateway tests FAIL vi thieu ApiGateway.Application.Customer/CustomerServiceClient.
Target ApiGateway tests: PASS 11/11.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln: PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS, 97/97 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk HIGH do full-stack + docs prompt diff; affected flows chinh quanh gateway/clinic operations.
Re-verify 2026-05-19: npx gitnexus analyze PASS/up-to-date; git diff --check PASS; backend restore/build/test PASS 97/97; gitnexus detect-changes --scope all PASS risk LOW cho diff docs/prompt hien tai.
```

Blockers/caveats:
- Runtime gateway smoke cho Customer chua chay vi session hien chua co `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` an toan.
- Re-check env 2026-05-19 sau khi nap `deploy.local.ps1`: `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` present va key file ton tai; `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` missing. Khong redeploy/smoke khi thieu runtime URL/service URL an toan.
- Customer Service direct smoke da PASS trong BE-CBC-RUNTIME-01, nhung gateway runtime can re-smoke sau khi gateway co env moi.
- Base appsettings khong dat localhost default cho Customer Service; runtime phai set `CUSTOMER_SERVICE_URL` hoac config service URL ro rang. Development appsettings van giu localhost default cho local dev.

Next step:
1. Khi env du, redeploy/restart API Gateway voi `CUSTOMER_SERVICE_URL` va smoke `/api/tenants/{tenantId}/patients/` qua gateway/server test: happy `200`, tenant mismatch `403`, wrong clinic role `403`.
2. Sau runtime PASS, FE `/patients` real-mode smoke voi `VITE_CLINIC_OPERATIONS_API_FALLBACK=false`.
3. Direct Customer Service auth/tenant guard la slice rieng neu service expose ngoai gateway.

## Previous Active Slice

**BE-CBC-RUNTIME-01 - Catalog/Booking/Customer runtime smoke (Done/Verified 2026-05-18).**

Goal:
- Dung server test da SSH duoc de runtime smoke Catalog/Booking/Customer PostgreSQL persistence va gateway forwarding lien quan.
- Sua runtime compatibility neu Dapper/Npgsql khong nhan `DateOnly`/`TimeOnly` parameter.
- Khong ghi host/key/token/connection string that vao repo/docs/log.

Scope:
- `backend/services/booking-service/src/BookingService.Infrastructure/Persistence/DapperAppointmentRepository.cs`
- `backend/services/customer-service/src/CustomerService.Infrastructure/Persistence/DapperPatientRepository.cs`
- Repository tests cho Booking/Customer Dapper parameter conversion.
- Docs checkpoint backend/dashboard/plan.

Acceptance/verify:
- Catalog qua API Gateway: create service `201`, list services `200`, create staff `201`.
- Booking qua API Gateway: create appointment `201`, list appointments by date `200`.
- Gateway negative: route/header tenant mismatch `403`, wrong clinic role `403`.
- Customer Service direct smoke: create patient `201`, list patients `200`.
- Local backend restore/build/test PASS.
- GitNexus impact truoc code va detect-changes truoc commit/review.

Verify snapshot 2026-05-18:
```txt
GitNexus impact DapperAppointmentRepository: LOW, 0 direct upstream/process affected.
GitNexus impact DapperPatientRepository: LOW, 0 direct upstream/process affected.
TDD RED Customer ban dau ToDbWriteParameters_DateOfBirth_ReturnsDateTimeAtMidnight: FAIL vi helper chua ton tai.
Code review hardening: repository tests da doi sang public-path, goi InsertAsync/ListByDateAsync/UpdateAsync bang fake DbConnection va assert tham so Dapper nhan la DateTime/TimeSpan.
Target Booking repository tests: PASS 2/2.
Target Customer repository tests: PASS 2/2.
C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln: PASS.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS, 91/91 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: PASS tool run, risk medium; affected flows MapBookingEndpoints/MapCustomerEndpoints.
Runtime smoke server test:
  Catalog create service 201, list services 200, create staff 201.
  Booking create appointment 201, list by date 200.
  Gateway tenant mismatch 403, wrong clinic role 403.
  Customer create patient 201, list patients 200 after CustomerService redeploy.
```

Blockers/caveats:
- Customer Service direct smoke trong slice nay chay truc tiep qua service container; gateway route moi local verified trong BE-CUST-GW-01, runtime gateway smoke pending env.
- Direct service auth/tenant guard cho Catalog/Booking/Customer la slice rieng neu service expose ngoai gateway.
- Server runtime backup da tao truoc CustomerService redeploy; local publish artifact da cleanup.

Next step:
1. Commit rieng backend runtime fix neu owner/prompt yeu cau commit.
2. Sau commit, FE co the wire real API Catalog/Booking theo gateway contract da PASS runtime; Customer patients API can gateway route rieng neu FE can goi qua gateway.

## Previous Active Slice

**BE-WCMS-RUNTIME-01 - Website CMS runtime smoke (Done/Verified 2026-05-18).**

Goal:
- Dung server test da SSH duoc de chay runtime smoke that cho Website CMS persistence + API Gateway forward-only.
- Khong ghi host/key/token/connection string that vao repo/docs/log.

Actions:
- Publish local `WebsiteCmsService.Api` va `ApiGateway.Api` bang `C:\Program Files\dotnet\dotnet.exe`.
- Upload publish artifact len server test, backup runtime smoke cu, chay MongoDB + WebsiteCmsService smoke container trong `clinic-saas-network`.
- Restart API Gateway smoke container voi Website CMS service URL noi bo.

Acceptance/verify:
- WebsiteCmsService health `200`, API Gateway health `200`.
- Gateway `GET /website/settings` `200`.
- Gateway `PUT /website/settings` `200`, GET sau PUT tra data persisted.
- Gateway `POST /website/publish` `200`, `GET /website/publish-history` `200` co item `published`.
- Tenant mismatch `403`, wrong clinic role `403`.
- Domain DNS/SSL re-smoke qua gateway: list/retry/ssl `200`, tenant mismatch/wrong role `403`, missing domain `404`.
- FE Clinic Admin `/website` real-mode smoke qua SSH tunnel + local CORS proxy: route `200`, render `API-backed`, khong render `Mock fallback`.

Blockers/caveats:
- Catalog/Booking/Customer runtime containers chua chay, nen gateway smoke cho cac service nay van pending.
- CORS proxy la smoke-only local artifact da cleanup; khong stage/commit.

**BE-REVIEW-01 - Commit range audit fixes (Local verified / commit pending 2026-05-18).**

Goal:
- Sua cac loi review tu range `9406cc25002987a54ac5fba8b7ec7572d110835b..HEAD` truoc khi tiep tuc feature moi.
- Uu tien blocker co kha nang gay fail runtime/DB: SQL migration quote sai va gateway tenant mismatch cho Catalog/Booking.

Scope:
- `backend/services/*/Migrations/0001_*` cua Catalog/Booking/Customer.
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/*Catalog*/*Booking*/TenantRouteGuardFilters.cs`.
- `backend/services/api-gateway/tests/ApiGateway.Tests/ClinicOperationsGatewayEndpointTests.cs`.
- API Gateway `appsettings*.json`.
- Docs checkpoint lien quan.

Acceptance:
- Ba migration SQL khong con quote literal sai kieu `''active''`/`COMMENT ... IS ''...''`.
- Gateway Catalog/Booking tra `403` khi route tenant khong khop tenant context.
- Gateway Catalog/Booking tra `403` khi `X-Clinic-Role` sai, khong forward sang service.
- Valid tenant request van forward sang client typed service.
- Backend build/test PASS; frontend fix rieng PASS trong frontend lane.

Verify snapshot 2026-05-18:
```txt
git diff --check: PASS, LF/CRLF warnings only.
C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS.
C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter ClinicOperationsGatewayEndpointTests: PASS 5/5.
C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS 87/87.
docker compose -f infrastructure/docker/docker-compose.dev.yml config: PASS.
Migration apply smoke: BLOCKED, not re-run. Local docker compose config PASS is not a PostgreSQL runtime smoke; server-test preflight after loading deploy.local.ps1 has DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH and a locally valid key, but SSH authentication is rejected and API_GATEWAY_URL/service URLs are missing.
GitNexus impact/detect-changes: BLOCKED/UNRELIABLE, internal query error `Cannot find property id for n`; fallback source/test review used.
```

Next step:
1. Khi SSH credential hoac runtime URL/service URL du, apply smoke 3 migration Catalog/Booking/Customer tren PostgreSQL runtime va chay gateway smoke tu server test; khong coi local Docker offline la blocker neu server test dung duoc.
2. Neu expose service truc tiep ngoai gateway, mo slice hardening rieng cho direct Catalog/Booking/Customer service tenant/auth middleware.

## Previous Active Slice

**BE-WCMS-12 - API Gateway Website CMS `X-Clinic-Role` guard hardening (Done/Verified 2026-05-18).**

Goal:
- Harden API Gateway Website CMS HTTP boundary khi runtime smoke van blocked.
- `X-Clinic-Role` sai khong duoc forward sang WebsiteCmsService; request phai tra `403`.
- Giu placeholder behavior hien tai: neu chua co role header/claims thi metadata-only middleware van khong enforce auth that.

Scope:
- `backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong implement JWT/RBAC production auth.
- Khong sua WebsiteCmsService behavior.
- Khong mark BE-WCMS runtime Done.
- Khong sua frontend/database/Figma.

TDD:
- RED: them `WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding`, target test FAIL dung ly do request co `X-Clinic-Role=owner.super_admin` van tra `200 OK`.
- GREEN: them endpoint filter `RequireClinicAdminWhenRoleIsPresentAsync` cho Website CMS gateway group, reject role header/claims sai voi `403`.

Verify snapshot 2026-05-18:
```txt
GitNexus impact MapWebsiteCmsContract: LOW, 1 direct caller MapPhase4ContractEndpoints, 1 affected process.
D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests: PASS 5/5.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 62/62 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff multi-lane; BE-WCMS touched processes centered on MapWebsiteCmsContract/MapWebsiteCmsEndpoints.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- Role guard nay la HTTP-layer/header hardening cho placeholder phase; auth/JWT/RBAC production van can spec rieng.
- Full worktree van dirty multi-lane, khong stage/commit/push khi owner chua yeu cau.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, slice hardening tiep theo nen la Mongo repository integration/testcontainers khi Docker kha dung, hoac HTTP-layer coverage them cho slider/page/publish routes.

## Previous Active Slice

**BE-WCMS-11 - WebsiteCmsService endpoint metadata + HTTP tenant guard hardening (Done/Verified 2026-05-18).**

Goal:
- Harden WebsiteCmsService HTTP boundary khi runtime smoke van blocked.
- Chung minh service route `/api/tenants/{tenantId}/website/*` co metadata `ClinicAdmin`, permission doc/ghi dung, tenant scope bat buoc.
- Chung minh HTTP-layer cho settings route: thieu `X-Tenant-Id` tra `400`, route/header tenant mismatch tra `403`, tenant hop le tra settings dung tenant.

Scope:
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsService.Tests.csproj`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua production WebsiteCmsService behavior trong slice nay.
- Khong implement MongoDB integration/testcontainers trong slice nay.
- Khong implement auth/JWT/RBAC enforcement that; RBAC hien van placeholder metadata-only.
- Khong mark BE-WCMS runtime Done.
- Khong sua frontend/database/Figma.

TDD:
- RED: them endpoint metadata/HTTP tests, target test FAIL `CS0234` vi test project chua reference `WebsiteCmsService.Api` va thieu `Microsoft.AspNetCore.TestHost`.
- GREEN: them project reference `WebsiteCmsService.Api` va package `Microsoft.AspNetCore.TestHost` test-only.

Verify snapshot 2026-05-18:
```txt
GitNexus impact MapWebsiteCmsEndpoints: LOW, 0 upstream dependents in current index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsEndpointMetadataTests: PASS 4/4.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 61/61 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff multi-lane; BE-WCMS touched processes centered on MapWebsiteCmsContract/MapWebsiteCmsEndpoints.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- HTTP-layer tests moi chi cover WebsiteCmsService settings route tenant guard va happy-path; cac route slider/page/publish duoc cover metadata, handler tests va gateway client tests.
- RBAC placeholder middleware hien chi tao context/metadata, khong enforce permission that; test nay khong claim auth enforcement production.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, slice hardening tiep theo nen la Mongo repository integration/testcontainers khi Docker kha dung, hoac HTTP-layer coverage them cho slider/page/publish routes.

## Previous Active Slice

**BE-WCMS-10 - API Gateway Website CMS route security hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS API Gateway route coverage khi runtime smoke van blocked.
- Chung minh route tenant-scoped `/api/tenants/{tenantId}/website/*` co metadata `ClinicAdmin`, permission doc/ghi dung, tenant scope bat buoc.
- Chung minh HTTP-layer cho settings route: thieu `X-Tenant-Id` tra `400`, route/header tenant mismatch tra `403`, tenant hop le forward sang `IWebsiteCmsServiceClient` va propagate correlation id.

Scope:
- `backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/ApiGateway.Tests.csproj`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua production Gateway/WebsiteCmsService behavior trong slice nay.
- Khong implement auth/JWT/RBAC enforcement that; RBAC hien van placeholder metadata-only.
- Khong mark BE-WCMS runtime Done.
- Khong sua frontend/database/Figma.

TDD:
- RED 1: them endpoint metadata test, target test FAIL `CS0234` vi `ApiGateway.Tests` chua reference `ApiGateway.Api`.
- GREEN 1: them project reference `ApiGateway.Api` vao test project.
- RED 2: them HTTP-layer TestHost tests, target test FAIL `CS0234` vi thieu `Microsoft.AspNetCore.TestHost`.
- GREEN 2: them package `Microsoft.AspNetCore.TestHost` test-only va target tests PASS 4/4.

Verify snapshot 2026-05-18:
```txt
GitNexus impact MapWebsiteCmsContract: LOW, 1 direct caller MapPhase4ContractEndpoints, 1 affected process.
D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests: PASS 4/4.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 57/57 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff multi-lane; BE-WCMS touched processes centered on MapWebsiteCmsContract/MapWebsiteCmsEndpoints.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- HTTP-layer tests moi chi cover Gateway settings route tenant guard va forward happy-path; cac route slider/page/publish duoc cover metadata va typed-client route tests, chua cover HTTP-layer tung route.
- RBAC placeholder middleware hien chi tao context/metadata, khong enforce permission that; test nay khong claim auth enforcement production.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, slice hardening tiep theo nen la Mongo repository integration/testcontainers hoac WebsiteCmsService endpoint metadata parity.

## Previous Active Slice

**BE-WCMS-09 - Website CMS null request/body validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS handler request boundary khi runtime smoke van blocked.
- Null request/body cho settings, slider va page khong duoc roi thanh `NullReferenceException`/500; handler phai tra validation error ro rang va khong goi repository.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.
- Khong them HTTP-layer integration test trong cung slice.

TDD:
- RED: them 3 test `UpsertSettings_RequestIsNull_ReturnsValidationError`, `UpsertSlider_RequestIsNull_ReturnsValidationError`, `UpsertPage_RequestIsNull_ReturnsValidationError`, target filter FAIL dung ly do `NullReferenceException`.
- GREEN: them validation `request is null`, tra `WebsiteCmsContractErrors.Validation("request", "Request body is required.")`.
- Target test sau fix: PASS 3/3.

Verify snapshot 2026-05-18:
```txt
Runtime preflight: DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH present; API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB missing; docker missing.
GitNexus impact WebsiteCmsHandler/UpsertSettingsAsync/UpsertSliderAsync/UpsertPageAsync: UNKNOWN, symbol moi chua resolve trong dirty index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter "RequestIsNull": RED FAIL before fix, GREEN PASS 3/3 after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 53/53 tests.
git diff --check: PASS, LF/CRLF warnings only.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop neu can commit/review diff.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission route tests.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, slice hardening tiep theo nen la gateway HTTP-layer tenant/permission route tests cho `/api/tenants/{tenantId}/website/*`.

## Previous Active Slice

**BE-WCMS-08 - Website CMS gateway client route coverage hardening (Done/Verified 2026-05-18).**

Goal:
- Harden API Gateway Website CMS typed client coverage khi runtime smoke van blocked.
- Chung minh client forward dung tenant-scoped routes cho sliders, pages va publish history, kem `X-Tenant-Id`, optional `X-Correlation-Id`, va JSON request bodies.

Scope:
- `backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsServiceClientTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua production gateway/client behavior neu route da dung.
- Khong sua WebsiteCmsService handler/repository.
- Khong sua frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD/coverage note:
- Day la test-only hardening cho behavior da co trong dirty implementation; target tests PASS ngay sau khi them coverage, nen khong co production RED/GREEN fix moi.
- Coverage moi: slider list/create/update/delete, page list/get/upsert voi pageKey URL encoding, va publish-history route.

Verify snapshot 2026-05-18:
```txt
GitNexus impact WebsiteCmsServiceClient/WebsiteCmsServiceClientTests: UNKNOWN, symbol moi chua resolve trong dirty index.
D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsServiceClientTests: PASS 6/6.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS 50/50 tests.
git diff --check: PASS, LF/CRLF warnings only.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop neu can commit/review diff.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, request null/body edge cases.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice hardening hep tiep theo co TDD ro: validation request null/body edge hoac gateway HTTP-layer tenant/permission integration tests.

## Previous Active Slice

**BE-WCMS-07 - Website CMS slider negative order validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS slider input boundary khi runtime smoke van blocked.
- `Order` am trong slider khong duoc di xuong repository/persistence; handler phai tra validation error ro rang.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong doi ordering strategy hop le khac nhu `0`.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD:
- RED: them `UpsertSlider_NegativeOrder_ReturnsValidationError`, chay target test, FAIL vi handler dang success khi `Order=-1`.
- GREEN: them validation `request.Order < 0`, tra `WebsiteCmsContractErrors.Validation("order", ...)`.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
GitNexus impact UpsertSliderAsync/WebsiteCmsHandler: UNKNOWN, symbol moi chua resolve trong dirty index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertSlider_NegativeOrder_ReturnsValidationError: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 47/47 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, slider/page validation edge cases khac neu can.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: gateway client route coverage hoac validation request null/body edge.

## Previous Active Slice

**BE-WCMS-06 - Website CMS page null sections validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS page input boundary khi runtime smoke van blocked.
- Null `sections` tu JSON/client khong duoc gay `NullReferenceException`/500; handler phai tra validation error ro rang.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD:
- RED: them `UpsertPage_SectionsIsNull_ReturnsValidationError`, chay target test, FAIL dung ly do `NullReferenceException` tai `request.Sections.Count`.
- GREEN: them validation null cho `request.Sections`, tra `WebsiteCmsContractErrors.Validation("sections", ...)`.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
GitNexus impact UpsertPageAsync/WebsiteCmsHandler: UNKNOWN, symbol moi chua resolve trong dirty index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertPage_SectionsIsNull_ReturnsValidationError: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 46/46 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, slider/page validation edge cases khac neu can.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: slider validation edge cases hoac gateway client route coverage.

## Previous Active Slice

**BE-WCMS-05 - Website CMS settings null seoMeta validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS settings input boundary khi runtime smoke van blocked.
- Null `seoMeta` tu JSON/client khong duoc di xuong repository/persistence; handler phai tra validation error ro rang.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong mo rong validate tat ca nested object khac trong cung diff.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD:
- RED: them `UpsertSettings_SeoMetaIsNull_ReturnsValidationError`, chay target test, FAIL vi handler dang success khi `SeoMeta` null.
- GREEN: them validation null cho `request.SeoMeta`, tra `WebsiteCmsContractErrors.Validation("seoMeta", ...)`.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
GitNexus impact UpsertSettingsAsync/WebsiteCmsHandler: UNKNOWN, symbol moi chua resolve trong dirty index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertSettings_SeoMetaIsNull_ReturnsValidationError: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 45/45 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, validation cho nested fields khac neu can.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: slider/page validation edge cases hoac gateway client route coverage.

## Previous Active Slice

**BE-WCMS-04 - Website CMS settings null contactInfo validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS settings input boundary khi runtime smoke van blocked.
- Null `contactInfo` tu JSON/client khong duoc di xuong repository/persistence; handler phai tra validation error ro rang.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong mo rong validate tat ca nested object khac trong cung diff.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD:
- RED: them `UpsertSettings_ContactInfoIsNull_ReturnsValidationError`, chay target test, FAIL vi handler dang success khi `ContactInfo` null.
- GREEN: them validation null cho `request.ContactInfo`, tra `WebsiteCmsContractErrors.Validation("contactInfo", ...)`.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
Env preflight after loading deploy.local.ps1: DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH present; API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB missing; docker missing.
gitnexus impact UpsertSettingsAsync: UNKNOWN, symbol moi chua resolve trong index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertSettings_ContactInfoIsNull_ReturnsValidationError: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 44/44 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, validation cho `SeoMeta` hoac nested fields khac neu can.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: validation `SeoMeta` null, slider/page validation edge cases, hoac gateway client route coverage.

## Previous Active Slice

**BE-WCMS-03 - Website CMS settings null brandColors validation hardening (Done/Verified 2026-05-18).**

Goal:
- Harden Website CMS settings input boundary khi runtime smoke van blocked.
- Null `brandColors` tu JSON/client khong duoc di xuong repository/persistence; handler phai tra validation error ro rang.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard.

Out of scope:
- Khong sua contract DTO trong slice nay.
- Khong mo rong validate tat ca nested object khac trong cung diff.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.

TDD:
- RED: them `UpsertSettings_BrandColorsIsNull_ReturnsValidationError`, chay target test, FAIL vi handler dang success khi `BrandColors` null.
- GREEN: them validation null cho `request.BrandColors`, tra `WebsiteCmsContractErrors.Validation("brandColors", ...)`.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
Env preflight after loading deploy.local.ps1: DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH present; API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB missing; docker missing.
gitnexus impact UpsertSettingsAsync: UNKNOWN, symbol moi chua resolve trong index.
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertSettings_BrandColorsIsNull_ReturnsValidationError: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 43/43 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests, validation cho nested settings fields khac neu can.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: validation nested `ContactInfo`/`SeoMeta`, slider/page validation edge cases, hoac gateway client route coverage.

## Previous Active Slice

**BE-WCMS-02 - Website CMS handler page-key normalization hardening (Done/Verified 2026-05-18).**

Goal:
- Tiep tuc Full Team Mode khi runtime smoke dang blocked bang cach harden gap nho trong Website CMS handler.
- Bao dam page key hop le co whitespace bien duoc normalize nhat quan, khong bi reject truoc khi `NormalizePageKey`.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs`
- `backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs`
- Docs checkpoint backend/dashboard khi verify xong.

Out of scope:
- Khong sua Mongo repository runtime/integration khi chua co Mongo env.
- Khong sua API Gateway/Frontend/Figma.
- Khong mark BE-WCMS runtime Done.
- Khong stage/commit/push.

TDD:
- RED: them `UpsertPage_PageKeyHasOuterWhitespace_NormalizesPageKey`, chay target test co build, FAIL vi `result.IsSuccess` false.
- GREEN: sua `IsAllowedPage` check `pageKey.Trim()` truoc khi compare allowed keys.
- Target test sau fix: PASS 1/1.

Verify snapshot 2026-05-18:
```txt
D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter UpsertPage_PageKeyHasOuterWhitespace_NormalizesPageKey: RED FAIL before fix, GREEN PASS after fix.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore: PASS, 42/42 tests.
git diff --check: PASS, LF/CRLF warnings only.
gitnexus impact WebsiteCmsHandler: UNKNOWN, symbol moi chua resolve trong index.
gitnexus impact IsAllowedPage: LOW nhung tro symbol stub cu `WebsiteCmsContractStubHandler`, nen chi dung nhu tin hieu tham khao cho dirty diff hien tai.
gitnexus detect-changes --scope all: ran, risk CRITICAL for full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Runtime smoke Website CMS: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime BE-WCMS smoke van blocked boi env, nen E2E Website CMS chua Done.
- GitNexus index chua resolve symbol moi trong dirty worktree; detect-changes van la nguon risk tong hop.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers, gateway HTTP-layer tenant/permission integration tests.

Next step:
1. Khi env du, uu tien runtime smoke Website CMS qua gateway/server test.
2. Neu env van thieu va owner tiep tuc cho code, chon slice test-hardening tiep theo co TDD ro: gateway Website CMS client full route coverage hoac handler validation/not-found cases.

## Previous Active Slice

**BE-WCMS-01Q - Website CMS Full Team runtime gate checkpoint (Blocked env 2026-05-18).**

Goal:
- Tiep tuc Full Team Mode cho Website CMS end-to-end bang cach xac minh lai local BE/FE build/test va preflight runtime smoke.
- Khong them source code neu blocker la env/runtime, khong suy luan URL/secret, khong stage/commit/push.

Scope:
- Backend/DevOps/QA/Documentation checkpoint cho BE-WCMS-01.
- Allowed docs: `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md`, va frontend dashboard neu can ghi verify FE route smoke.

Acceptance:
- Xac minh GitNexus index, git diff hygiene, backend restore/build/test, frontend typecheck/build va route smoke mock hien tai.
- Xac minh env runtime Website CMS co du hay thieu bien nao theo ten bien, khong ghi gia tri.
- Neu thieu env, checkpoint blocker cu the va giu BE-WCMS runtime smoke pending.

Verify snapshot 2026-05-18:
```txt
gitnexus status: PASS, index up-to-date.
Env preflight after loading deploy.local.ps1: DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH present; API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB missing.
git diff --check: PASS, LF/CRLF warnings only.
D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln: PASS.
D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build: PASS, 41/41 tests.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Route smoke mock: clinic-admin /website HTTP 200; owner-admin /clinics HTTP 200; public-web / HTTP 200.
docker compose -f infrastructure\docker\docker-compose.dev.yml config: BLOCKED, local docker missing.
gitnexus detect-changes --scope all: ran, risk CRITICAL for current full dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Website CMS runtime smoke: SKIPPED/BLOCKED, missing API_GATEWAY_URL/WEBSITE_CMS_URL/CLINICSAAS_WEBSITE_CMS_MONGODB.
```

Blockers/caveats:
- Runtime smoke BE-WCMS-01 chua the chay tu shell hien tai vi thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- Local Docker khong co trong PATH, nen compose config/runtime local bi blocked; server test van la runtime chinh khi env day du.
- GitNexus detect risk CRITICAL vi current dirty diff gom nhieu lane/backend/frontend/docs, khong phai mot slice backend hep.
- QA gap con lai: runtime smoke gateway/server test, Mongo integration/testcontainers cho `MongoWebsiteCmsRepository`, gateway HTTP-layer tenant/permission integration tests.

Next step:
1. Khi env du: chay Website CMS runtime smoke qua gateway/server test: health, settings PUT/GET persisted, slider CRUD, page PUT/GET/list, publish + history, tenant mismatch 403.
2. Neu owner muon tiep tuc code truoc runtime env: lap slice backend test hardening rieng cho Mongo/gateway integration tests, chay GitNexus impact truoc khi sua symbol.
3. Khong mark BE-WCMS runtime Done cho den khi runtime smoke that PASS.

## Previous Active Slice

**BE-WCMS-01R - Website CMS compile recovery (Done/Verified 2026-05-18).**

Goal:
- Lam not backend BE-WCMS dirty worktree de `backend/ClinicSaaS.Backend.sln` restore/build/test xanh lai.
- Fix dung compile/runtime blockers hien tai trong WebsiteCmsService va API Gateway Website CMS forward.
- Giu API Gateway forward-only, WebsiteCmsService so huu CMS persistence, khong sua frontend.

Scope:
- `backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs`
- `backend/services/api-gateway/src/ApiGateway.Application/WebsiteCms/**`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/WebsiteCms/**`
- `backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs`
- `backend/services/api-gateway/tests/ApiGateway.Tests/**`
- Docs lane: `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md` neu cross-lane status doi that.

Out of scope:
- Khong sua frontend.
- Khong them Website CMS feature moi ngoai compile recovery hien tai.
- Khong thay doi DB schema/migration neu khong bat buoc cho compile/test.
- Khong stage/commit/push.
- Khong ghi secret/IP/key/connection string that vao docs/log.

Allowed files:
- Backend Website CMS/API Gateway files trong scope tren.
- `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md`.

Acceptance criteria:
- `WebsiteCmsEndpoints.cs` khong con lambda dung `await` thieu `async`.
- `WebsiteCmsServiceClientTests.cs` resolve duoc `ApiGateway.Infrastructure.WebsiteCms.WebsiteCmsServiceClient`.
- `ApiGateway.Tests` compile va test duoc trong toan solution.
- Backend restore/build/test fresh PASS bang `D:\tools\dotnet\dotnet.exe`.
- GitNexus detect changes da chay va risk/affected flow duoc ghi ro.

Verify commands:
```txt
git diff --check
D:\tools\dotnet\dotnet.exe restore backend/ClinicSaaS.Backend.sln
D:\tools\dotnet\dotnet.exe build backend/ClinicSaaS.Backend.sln --no-restore
D:\tools\dotnet\dotnet.exe test backend/ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Result 2026-05-18:
- Root cause da trace: loi compile cu den tu dirty BE-WCMS chua hoan tat, gom lambda dung `await` thieu `async` trong `WebsiteCmsEndpoints.cs` va Gateway test tham chieu client chua co source/project reference.
- Trang thai source hien tai da co fix trong dirty worktree truoc khi them code moi: cac lambda endpoint da co `async`; `ApiGateway.Infrastructure.WebsiteCms.WebsiteCmsServiceClient` va project reference da ton tai.
- Khong can them production code moi trong luot recovery nay; chi cap nhat plan/docs va verify lai fresh.

Verify snapshot 2026-05-18:
```txt
git diff --check: PASS, LF/CRLF warnings only.
D:\tools\dotnet\dotnet.exe restore backend/ClinicSaaS.Backend.sln: PASS.
D:\tools\dotnet\dotnet.exe build backend/ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error.
D:\tools\dotnet\dotnet.exe test backend/ClinicSaaS.Backend.sln --no-build: PASS, 41/41 tests.
gitnexus impact MapWebsiteCmsEndpoints: LOW, 0 direct dependents.
gitnexus impact MapWebsiteCmsContract: LOW, direct caller MapPhase4ContractEndpoints.
gitnexus detect_changes --scope all: ran, risk CRITICAL for current dirty diff, 93 changed symbols, 30 changed files, 20 affected processes.
Domain DNS/SSL re-smoke: SKIPPED/BLOCKED, API_GATEWAY_URL missing after loading deploy.local.ps1.
```

Blockers/caveats:
- GitNexus impact resolve `MapWebsiteCmsEndpoints` va `MapWebsiteCmsContract` risk LOW; symbol moi `WebsiteCmsServiceClient`/`WebsiteCmsHandler` chua resolve trong index hien tai nen detect-changes la nguon risk tong hop sau verify.
- Build/test backend da xanh lai, nhung GitNexus tong diff van CRITICAL vi worktree con nhieu thay doi backend/frontend ngoai compile recovery.
- Runtime API smoke Website CMS chua chay trong luot compile recovery nay.
- Domain DNS/SSL re-smoke can `API_GATEWAY_URL`; session hien tai thieu bien nay.

## Planned Full Backend Slice

**BE-WCMS-01 - Website CMS persistence + gateway forward (Implementation Done / local verified, runtime smoke pending env).**

Current Backend/DevOps re-smoke note 2026-05-18:
- Owner requested Domain DNS/SSL runtime smoke re-check before frontend work.
- Env preflight in current session loaded `deploy.local.ps1`; `DEPLOY_HOST`, `DEPLOY_USER`, `SSH_KEY_PATH` are present, but `API_GATEWAY_URL` is missing.
- Per execution rule, no migration/restart/API smoke was re-run without `API_GATEWAY_URL`; historical Domain DNS/SSL PASS checkpoint below remains valid as prior verified evidence, not a fresh run from this session.
- BE-WCMS compile recovery 2026-05-18 da lam backend restore/build/test xanh lai; runtime Website CMS smoke van pending env.

Goal:
- Thay Website CMS contract/stub bang persistence that cho settings/sliders/pages/publish history, de FE-WA-13 khong chi dung gateway/service stub.
- Giu boundary dung architecture: WebsiteCmsService so huu MongoDB CMS data; API Gateway chi forward-only, khong truy DB.
- Tenant-owned data bat buoc co tenant context hop le, `X-Tenant-Id` phai khop route tenant.

Agents Full Team:
- Lead Agent: dieu phoi scope, checkpoint, khong stage/commit/push.
- Architect Agent: giu boundary WebsiteCmsService + API Gateway forward-only + tenant isolation.
- Backend Agent: thay handler stub bang Application use case/repository interface va endpoint async.
- Database Agent: thiet ke MongoDB collections/index/init local cho `website_settings`, `website_sliders`, `website_pages`, `website_publish_history`.
- DevOps Agent: cap nhat config env MongoDB va runtime smoke notes neu can.
- QA Agent: test unit/contract, build/test, API smoke happy/negative tenant mismatch.
- Documentation Agent: cap nhat lane plan/current-task/dashboard theo ket qua that.

Scope:
- `backend/services/website-cms-service/**`: persistence MongoDB, handler/use case, DI/config, tests.
- `backend/shared/building-blocks/Options/**`: chi them MongoDB options neu khong co pattern san.
- `backend/services/api-gateway/**`: them Website CMS typed client/options va doi cac route `/api/tenants/{tenantId}/website/*` tu stub sang forward WebsiteCmsService.
- `infrastructure/mongodb/init.js`: them collections/index idempotent cho Website CMS.
- Docs lane: `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md`.

Out of scope:
- Khong sua frontend trong slice backend nay, tru khi sau backend PASS can FE smoke rieng.
- Khong implement template apply/global template persistence.
- Khong render Public Website dynamic trong slice nay.
- Khong lam upload asset/storage/CDN.
- Khong lam queue publish/background worker; publish trong slice nay chi persist version/history sync theo request.

Acceptance:
- `GET/PUT /api/tenants/{tenantId}/website/settings` doc/ghi MongoDB theo tenant, GET sau PUT tra dung data da luu.
- `GET/POST/PUT/DELETE /website/sliders` doc/ghi tenant-scoped; delete la disable/remove an toan theo contract hien tai, khong xoa cross-tenant.
- `GET/PUT /website/pages/{pageKey}` va `GET /website/pages` doc/ghi page content tenant-scoped; page key invalid tra not-found/validation ro.
- `POST /website/publish` tao version va publish history; `GET /website/publish-history` tra history tenant hien tai.
- API Gateway route Website CMS forward sang WebsiteCmsService, propagate `X-Tenant-Id` va `X-Correlation-Id`; gateway khong tao response stub.
- Tenant mismatch/role sai qua gateway tra `403`/`400` theo middleware/handler, khong fallback stub.
- Local/bootstrap MongoDB co index tenant-scoped: `tenant_id`, `tenant_id + page_key`, `tenant_id + order`, `tenant_id + published_at_utc`.

Verify plan:
```txt
gitnexus impact --target WebsiteCmsContractStubHandler --direction upstream
gitnexus impact --target MapWebsiteCmsContract --direction upstream
dotnet restore backend/ClinicSaaS.Backend.sln
dotnet build backend/ClinicSaaS.Backend.sln --no-restore
dotnet test backend/ClinicSaaS.Backend.sln --no-build
docker compose -f infrastructure/docker/docker-compose.dev.yml config
API smoke qua gateway/server test neu env kha dung:
  GET settings 200
  PUT settings 200 then GET persisted 200
  POST publish 200 then GET publish-history includes version
  tenant mismatch 403
gitnexus detect-changes --scope all
```

Verify snapshot 2026-05-18:
- GitNexus impact truoc code: `WebsiteCmsContractStubHandler` MEDIUM, 5 direct dependents; `MapWebsiteCmsContract` LOW, 1 direct caller.
- TDD RED: WebsiteCmsService tests FAIL dung ly do missing `WebsiteCmsHandler`/`IWebsiteCmsRepository`; ApiGateway tests FAIL dung ly do missing `WebsiteCmsServiceClient`.
- GREEN hep: WebsiteCmsService tests PASS 6/6; ApiGateway tests PASS 6/6.
- Full backend: `D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln` PASS.
- Full backend: `D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore` PASS, 0 warning/error.
- Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build` PASS 41/41.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `docker compose -f infrastructure\docker\docker-compose.dev.yml config`: BLOCKED local vi `docker` khong co trong PATH.
- `gitnexus detect_changes --scope all`: PASS tool run, risk `critical` do gom ca dirty frontend/docs slice truoc; affected BE-WCMS chinh la `MapWebsiteCmsEndpoints` va `MapWebsiteCmsContract`.

Blockers/caveats:
- Runtime smoke BE-WCMS-01 chua chay vi shell hien thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL` va `CLINICSAAS_WEBSITE_CMS_MONGODB`; khong suy luan URL/runtime secret.
- Server test runtime hien da dung cho Tenant/API Gateway smoke; neu muon runtime smoke WebsiteCmsService that can redeploy them service va gateway voi Mongo env hop le, khong ghi secret/IP/key vao docs.

Last stopping point:
- Da thay Website CMS service handler stub bang `WebsiteCmsHandler` + `IWebsiteCmsRepository`.
- Da them `MongoWebsiteCmsRepository`, `MongoDbOptions`, WebsiteCmsService Mongo config va `infrastructure/mongodb/init.js` collections/index.
- Da them API Gateway `IWebsiteCmsServiceClient`/`WebsiteCmsServiceClient` va doi `/api/tenants/{tenantId}/website/*` sang forward-only.
- Chua runtime smoke BE-WCMS-01 do thieu env/URL/Mongo runtime trong shell hien tai.

## Previous Completed Slice

**BE-RS-01 - Domain DNS/SSL runtime preflight + smoke qua server test (Done/Verified 2026-05-18).**

Goal:
- Xac minh runtime server test co the dung cho Domain DNS/SSL API smoke that.
- Neu du dieu kien an toan, apply migration `0003_add_tenant_domain_dns_ssl_state.sql`, restart/kiem tra Tenant Service + API Gateway, va smoke 3 endpoint qua gateway.

Scope:
- Backend/DevOps runtime verify cho Domain DNS/SSL API da implemented.
- Khong sua backend source code trong slice nay tru khi preflight chi ra loi code/config cuc bo can fix va Lead cap nhat impact/plan rieng.
- Khong ghi IP/server path/private key/connection string that vao repo/docs/log.

Out of scope:
- DNS resolver, ACME/SSL provisioning, queue/background worker.
- Domain legacy contract stub con lai.
- Template/Website CMS/Public/Clinic Admin API moi.
- Frontend real API wiring cho toi khi backend runtime smoke PASS ro.

Allowed files neu chi checkpoint docs:

```txt
docs/current-task.backend.md
temp/plan.backend.md
docs/current-task.md
```

Allowed runtime action:
- Nap `deploy.local.ps1` neu co.
- SSH/SCP bang `DEPLOY_HOST`, `DEPLOY_USER`, `SSH_KEY_PATH` tu shell/local ignored file.
- Chay command doc/trang thai tren server: Docker/container/network/health/schema.
- Apply migration 0003 chi khi xac nhan dung PostgreSQL smoke container va migration idempotent.

Acceptance criteria:
- Preflight ghi ro PASS/FAIL cho: SSH, Docker server, PostgreSQL container, Tenant Service/API Gateway runtime, migration 0003 state.
- Happy path qua gateway:
  - `GET /api/tenants/{tenantId}/domains` tra `200`.
  - `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry` tra `200`.
  - `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status` tra `200`.
- Negative smoke:
  - wrong/missing role hoac tenant context tra `403`/`400` theo contract hien co.
  - missing tenant/domain tra `400`/`404` theo handler.
- Neu thieu env/runtime/contract, ghi blocker cu the va khong danh dau DB/runtime Done.

Verify commands:

```txt
git diff --check
C:\Program Files\dotnet\dotnet.exe restore backend/ClinicSaaS.Backend.sln
C:\Program Files\dotnet\dotnet.exe build backend/ClinicSaaS.Backend.sln --no-restore
C:\Program Files\dotnet\dotnet.exe test backend/ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all neu co diff code runtime
```

Blockers/caveats:
- Local `docker` khong co trong PATH o session 2026-05-18; runtime phai uu tien server test.
- `deploy.local.ps1` co `DEPLOY_HOST`, `DEPLOY_USER`, `SSH_KEY_PATH`; `API_GATEWAY_URL`/`TENANT_SERVICE_URL` chua set trong shell.
- Re-smoke attempt in current session is blocked before API calls because `API_GATEWAY_URL` is still missing after loading `deploy.local.ps1`.
- Current solution build/test are blocked by BE-WCMS dirty worktree compile errors: `WebsiteCmsEndpoints.cs` has non-async lambdas using `await`, and `WebsiteCmsServiceClientTests.cs` references a gateway Website CMS client/namespace not present in source.
- Neu server runtime khong co container/service hoac khong suy ra duoc gateway URL an toan, dung tai preflight va checkpoint.

Verify snapshot 2026-05-18:
- GitNexus re-index PASS sau khi index stale.
- Server preflight PASS: SSH, Docker server, PostgreSQL container, Tenant Service health `200`, API Gateway health `200`.
- Migration 0003 apply PASS tren DB smoke; 9 cot DNS/SSL va 3 check constraint ton tai.
- Runtime redeploy PASS: publish local bang `D:\tools\dotnet\dotnet.exe`, backup runtime cu tren server, restart Tenant Service + API Gateway smoke containers.
- Gateway smoke PASS:
  - `GET /api/tenants/{tenantId}/domains` -> `200`, body `{ items: [...] }`, item co du field `domainId`, `domainName`, `dnsStatus`, `dnsRecords`, `lastCheckedAt`, `retryCount`, `nextRetryAt`, `sslStatus`, `sslIssuer`, `expiresAt`, `message`.
  - `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry` -> `200`, `dnsStatus=propagating`, `retryCount` tang.
  - `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status` -> `200`, tra SSL state persisted.
  - tenant mismatch -> `403`.
  - wrong owner role -> `403`.
  - missing domain -> `400` theo handler hien tai.
- Local verify PASS: `git diff --check` PASS voi LF/CRLF warnings; `D:\tools\dotnet\dotnet.exe restore/build/test` PASS 35/35.

Next step:
1. Frontend co the quay lai `FE-B1` de thay mock Domain DNS/SSL bang API that tren gateway, giu mock fallback dev/offline.
2. Khi wire FE, gui `X-Tenant-Id` khop route tenant va owner role context dung request-layer factory/config.
3. Khong danh dau DNS resolver/ACME/background worker Done; slice nay chi la persisted operational state.

Domain DNS/SSL API toi thieu implemented backend ngay 2026-05-13 va runtime smoke PASS qua server test ngay 2026-05-18. Owner da go blocker Domain cho scope toi thieu de FE thay mock. Domain Service hien van scaffold/stub, nen implementation dat trong Tenant Service vi da co `platform.tenant_domains`; API Gateway chi forward sang Tenant Service, khong truy DB.

## API Contract FE Dung De Bo Mock

| Method | Path | Guard | Status |
|---|---|---|---|
| GET | `/api/tenants/{tenantId}/domains` | `X-Tenant-Id` khop route + OwnerSuperAdmin | Implemented gateway forward -> Tenant Service. |
| POST | `/api/tenants/{tenantId}/domains/{domainId}/dns-retry` | `X-Tenant-Id` khop route + OwnerSuperAdmin | Implemented: validate tenant/domain, tang `retryCount`, cap nhat `lastCheckedAt`, `nextRetryAt`, `message`. |
| GET | `/api/tenants/{tenantId}/domains/{domainId}/ssl-status` | `X-Tenant-Id` khop route + OwnerSuperAdmin | Implemented: tra SSL state hien tai. |

Response item/list item:

```txt
domainId
domainName
dnsStatus
dnsRecords
lastCheckedAt
retryCount
nextRetryAt
sslStatus
sslIssuer
expiresAt
message
```

## Persistence / Stub Status

- **Persistence implemented, runtime DB smoke PASS qua server test 2026-05-18.**
- Tenant Service migration: `0003_add_tenant_domain_dns_ssl_state.sql`.
- Table extended: `platform.tenant_domains` them `dns_status`, `dns_records`, `last_checked_at_utc`, `retry_count`, `next_retry_at_utc`, `ssl_status`, `ssl_issuer`, `expires_at_utc`, `status_message`.
- Repository: Dapper/Npgsql `DapperTenantDomainOperationsRepository`.
- Local bootstrap: `infrastructure/postgres/init.sql` co 0003 addendum cho domain DNS/SSL.
- Khong co DNS resolver/ACME/background worker that trong slice nay; API ghi state retry de FE bo mock.
- Cac route Domain legacy con lai trong `Phase4ContractEndpoints` (`GET /domains/{domainId}`, register, verify, verify-status, publish) van la contract stub va khong duoc tinh DB Done.

## API Inventory Theo FE Hien Tai

| Nhom | Endpoint FE dang goi/mock | Trang thai backend |
|---|---|---|
| Tenant | `GET/POST /api/tenants`, `GET/PATCH /api/tenants/{id}` | DB that Done/Verified tu Phase 2. |
| Owner Plan | `GET /api/owner/plans`, `GET /api/owner/modules`, `GET /api/owner/tenant-plan-assignments`, `POST /api/owner/tenant-plan-assignments/bulk-change` | DB that PASS ngay 2026-05-13. |
| Domain DNS/SSL | 3 endpoint tren `/api/tenants/{tenantId}/domains...` | Implemented PostgreSQL/Dapper + gateway forward; runtime smoke PASS 2026-05-18. |
| Template | Khong thay FE API client that | Gateway contract stub, thieu FE need/spec that. |
| Website CMS/settings/slider | Clinic Admin `/website` da co FE client tenant-scoped tu FE-WA-13 | BE-WCMS-01 plan ready: WebsiteCmsService MongoDB persistence + gateway forward-only, chua code. |
| Public/Clinic Admin | App placeholder dung `mockTenant`, chi co HTTP client context | Chua co endpoint FE can/spec that. |

## Last Stopping Point

- Phase 2 Tenant API runtime smoke: Done/Verified.
- Owner-plan persistence: Done/Verified ngay 2026-05-13.
- Domain DNS/SSL API: code + migration + tests PASS; runtime smoke PASS qua server test ngay 2026-05-18.
- A.10: Blocked vi thieu spec.

## Known Touched / Resume Files

```txt
backend/shared/contracts/Domains/DomainContracts.cs
backend/services/tenant-service/src/TenantService.Api/Endpoints/TenantDomainOperationsEndpoints.cs
backend/services/tenant-service/src/TenantService.Api/Program.cs
backend/services/tenant-service/src/TenantService.Application/DependencyInjection.cs
backend/services/tenant-service/src/TenantService.Application/Domains/ITenantDomainOperationsRepository.cs
backend/services/tenant-service/src/TenantService.Application/Domains/TenantDomainOperationErrors.cs
backend/services/tenant-service/src/TenantService.Application/Domains/TenantDomainOperationsHandler.cs
backend/services/tenant-service/src/TenantService.Infrastructure/DependencyInjection.cs
backend/services/tenant-service/src/TenantService.Infrastructure/Migrations/0003_add_tenant_domain_dns_ssl_state.sql
backend/services/tenant-service/src/TenantService.Infrastructure/Persistence/DapperTenantDomainOperationsRepository.cs
backend/services/tenant-service/tests/TenantService.Tests/TenantDomainOperationsEndpointMetadataTests.cs
backend/services/tenant-service/tests/TenantService.Tests/TenantDomainOperationsHandlerTests.cs
backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs
backend/services/api-gateway/src/ApiGateway.Application/Tenants/ITenantServiceClient.cs
backend/services/api-gateway/src/ApiGateway.Infrastructure/Tenants/TenantServiceClient.cs
infrastructure/postgres/init.sql
docs/current-task.backend.md
temp/plan.backend.md
docs/current-task.md
```

Owner-plan files from previous dirty slice are still part of worktree and must not be reverted.

## Acceptance / Verify Snapshot

```txt
gitnexus analyze: PASS
git diff --check: PASS (LF/CRLF warnings only)
C:\Program Files\dotnet\dotnet.exe restore backend/ClinicSaaS.Backend.sln: PASS
C:\Program Files\dotnet\dotnet.exe build backend/ClinicSaaS.Backend.sln --no-restore: PASS, 0 warning/error
C:\Program Files\dotnet\dotnet.exe test backend/ClinicSaaS.Backend.sln --no-build: PASS, 35/35 tests
docker compose -f infrastructure/docker/docker-compose.dev.yml config: PASS
docker ps: FAIL trong local session cu; server test runtime da dung thay local Docker.
QA/checkpoint 2026-05-18: GitNexus re-index PASS; restore/build/test PASS 35/35; migration 0003 apply PASS; gateway smoke Domain DNS/SSL happy path va negative PASS.
```

Runtime smoke 2026-05-18:

```txt
GET /api/tenants/{tenantId}/domains via gateway: PASS 200
POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry via gateway: PASS 200
GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status via gateway: PASS 200
Negative tenant mismatch/wrong role: PASS 403
Negative missing domain: PASS 400 theo handler hien tai
```

Current re-smoke attempt 2026-05-18:

```txt
Env preflight after loading deploy.local.ps1: DEPLOY_HOST/DEPLOY_USER/SSH_KEY_PATH present, API_GATEWAY_URL missing.
Migration/restart/API smoke: SKIPPED/BLOCKED by missing API_GATEWAY_URL, per owner instruction.
Local backend restore: PASS via D:\tools\dotnet\dotnet.exe.
Local backend build/test: FAIL due incomplete BE-WCMS dirty worktree compile errors, outside this Domain DNS/SSL re-smoke scope.
gitnexus detect_changes --scope all: ran, risk HIGH for current dirty diff.
```

## Blockers / Caveats

- BE-WCMS-01 Website CMS persistence dang o approval gate; chua sua runtime source cho slice moi.
- Local Docker co the offline; neu smoke backend that thi dung server test theo `deploy.local.ps1`/env ignored.
- Domain DNS/SSL API chua lam DNS resolver/SSL provisioning thật; chi persist state/toi thieu de FE bo mock.
- Template/Public dynamic API van ngoai scope; Website CMS persistence la next planned slice.
- Khong dung stub/mock de danh dau Done neu chua smoke duoc API that.

## Next Step

1. Neu owner duyet BE-WCMS-01/làm luôn: implement WebsiteCmsService MongoDB persistence + API Gateway forward-only cho `/api/tenants/{tenantId}/website/*`.
2. Verify backend Website CMS bang restore/build/test, docker compose config va API smoke gateway/server test neu env kha dung.
3. Neu owner yeu cau commit, split backend/database/gateway/docs hop ly, khong stage generated artifacts.

## Archive Index

- Full backend plan history truoc cleanup: `temp/archive/plan.backend.history.md`.
- Full backend current-task history truoc cleanup: `docs/archive/backend-history-2026-05.md`.
- Owner-plan persistence design cu: archive section `16. Backend Phase 4 Wave B`.
