
## BE-BOOK-DIRECT-01 Booking Service direct route guard parity - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Harden Booking Service direct HTTP boundary cho `/api/tenants/{tenantId}/appointments/*`.
- Them tenant-scoped + `ClinicAdmin` metadata cho appointment direct routes: list/get/create/update status.
- Them tenant context pipeline trong Booking Service API va route/header tenant guard: thieu `X-Tenant-Id` tra `400`, route/header tenant mismatch tra `403`, khong vao repository.
- Them role guard placeholder: sai `X-Clinic-Role` tra `403`; request noi bo/gateway co tenant header hop le va khong co role header van duoc chap nhan de khong pha forward-only runtime hien tai.
- Khong sua Booking persistence/schema.

Verify:
- `npx gitnexus analyze`: PASS, index refreshed.
- GitNexus impact `MapBookingEndpoints`: LOW, 0 upstream/process affected.
- RED target: `C:\Program Files\dotnet\dotnet.exe test backend\services\booking-service\tests\BookingService.Tests\BookingService.Tests.csproj --filter BookingEndpointTests` FAIL 4/5 dung ly do missing tenant metadata/guard va request van vao repository.
- GREEN target: cung command tren PASS 5/5.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error sau khi rerun rieng.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 180/180.
- Re-verify sau lock cleanup: `C:\Program Files\dotnet\dotnet.exe build-server shutdown` cleared stale MSBuild/Roslyn servers; `git diff --check` PASS; restore PASS; build PASS 0 warning/error; test PASS 180/180.
- `gitnexus detect-changes --scope all`: PASS, risk HIGH do `MapBookingEndpoints` anh huong 8 Booking direct persistence/list/get/create/update/date-time conversion flows.

Blockers/caveats:
- Runtime Booking Gateway real smoke van pending vi session hien thieu runtime URL/env an toan.

Next:
- Commit slice backend/docs bang pathspec ro.
- Sau Booking direct guard, nhom direct guard Catalog/Booking/Customer het actionable local hardening da duoc plan neu runtime env van thieu.

## BE-CAT-DIRECT-01 Catalog Service direct route guard parity - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Harden Catalog Service direct HTTP boundary cho `/api/tenants/{tenantId}/catalog/*`.
- Them tenant-scoped + `ClinicAdmin` metadata cho services/staff direct routes.
- Them tenant context pipeline trong Catalog Service API va route/header tenant guard: thieu `X-Tenant-Id` tra `400`, route/header tenant mismatch tra `403`, khong vao repository.
- Them role guard placeholder: sai `X-Clinic-Role` tra `403`; request noi bo/gateway co tenant header hop le va khong co role header van duoc chap nhan de khong pha forward-only runtime hien tai.
- Khong sua Catalog persistence/schema.

Verify:
- `npx gitnexus analyze`: PASS, index refreshed.
- GitNexus impact `MapCatalogEndpoints`: LOW, 0 upstream/process affected.
- GitNexus impact `CatalogEndpointTests`: LOW, 0 upstream/process affected.
- RED target: `C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter CatalogEndpointTests` FAIL 4/6 dung ly do missing tenant metadata/guard va request van vao repository.
- GREEN target: cung command tren PASS 6/6.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error sau khi rerun rieng.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 175/175.
- `gitnexus detect-changes --scope all`: PASS, risk HIGH do `MapCatalogEndpoints` anh huong 6 Catalog direct persistence/list/get/create/update flows.

Blockers/caveats:
- Runtime Catalog Gateway real create/update smoke van pending vi session hien thieu `VITE_API_BASE_URL`/`VITE_CLINIC_TENANT_ID` va backend runtime URL an toan.
- Direct Booking service route guard parity van la slice rieng neu tiep tuc hardening.

Next:
- Commit slice backend/docs bang pathspec ro.
- Neu env du, runtime smoke Catalog Gateway create/update.
- Neu env van thieu va tiep tuc hardening, chon Booking direct route guard parity theo TDD.

## BE-CUST-DIRECT-01 Customer Service direct route guard parity - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Harden Customer Service direct HTTP boundary cho `/api/tenants/{tenantId}/patients/*`.
- Them tenant-scoped + `ClinicAdmin` metadata cho 3 direct routes: list/get/create patients.
- Them tenant context pipeline trong Customer Service API va route/header tenant guard: thieu `X-Tenant-Id` tra `400`, route/header tenant mismatch tra `403`, khong vao repository.
- Them role guard placeholder: sai `X-Clinic-Role` tra `403`; request noi bo/gateway co tenant header hop le va khong co role header van duoc chap nhan de khong pha forward-only runtime hien tai.
- Khong sua Customer persistence/schema.

Verify:
- `npx gitnexus analyze`: PASS, index refreshed.
- GitNexus impact `MapCustomerEndpoints`: LOW, 0 upstream/process affected.
- GitNexus impact `CustomerEndpoints`: LOW, 0 upstream/process affected.
- RED target: `C:\Program Files\dotnet\dotnet.exe test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerEndpointTests` FAIL 4/5 dung ly do missing tenant metadata/guard va request van vao repository.
- GREEN target: cung command tren PASS 5/5.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 170/170.
- `gitnexus detect-changes --scope all`: PASS, risk HIGH do `MapCustomerEndpoints` anh huong 6 Customer direct persistence/list/get/create flows.

Blockers/caveats:
- Runtime Customer Gateway `/patients` smoke van pending vi session hien thieu `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL`.
- `deploy.local.ps1` chi cung cap `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH`; khong suy luan runtime URL/secret.
- Direct Catalog/Booking service route guard parity van la slice rieng neu tiep tuc hardening.

Next:
- Commit slice backend/docs bang pathspec ro.
- Neu env du, runtime smoke Customer Gateway `/patients`.
- Neu env van thieu va tiep tuc hardening, chon Catalog/Booking direct route guard parity theo TDD.

## BE-WCMS-15 WebsiteCmsService direct route role guard parity - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them HTTP-layer guard coverage cho WebsiteCmsService direct non-settings routes: sliders list/create/update/delete, pages list/get/upsert, publish va publish-history.
- RED: wrong `X-Clinic-Role` tren non-settings routes van forward vao handler/repository va fake repo throw `NotSupportedException`.
- GREEN: them endpoint filter hẹp vao `MapWebsiteCmsEndpoints` de chan request co role header/user role khac `ClinicAdmin`, giu behavior khong role header nhu smoke placeholder hien tai.
- Khong sua persistence/schema.

Verify:
- GitNexus impact `WebsiteCmsEndpointMetadataTests`: LOW, 0 upstream/process affected.
- GitNexus impact `MapWebsiteCmsEndpoints`: LOW, 0 upstream/process affected.
- RED target: `C:\Program Files\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsNonSettingsRoute` FAIL 9/27 dung ly do wrong role van forward.
- GREEN target: cung command tren PASS 27/27.
- Endpoint metadata tests: `C:\Program Files\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsEndpointMetadataTests` PASS 31/31.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 165/165.
- `gitnexus detect-changes --scope all`: PASS, risk HIGH do `MapWebsiteCmsEndpoints` route group anh huong 13 Website CMS direct flows.

Blockers/caveats:
- Runtime Website CMS re-smoke khong chay vi env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- `D:\tools\dotnet\dotnet.exe` khong ton tai trong shell nay; verify dung `C:\Program Files\dotnet\dotnet.exe`.
- Khong push.

Next:
- Khi env du, runtime smoke Website CMS/gateway.
- Neu env van thieu va tiep tuc hardening, chon Mongo repository integration khi Docker kha dung hoac Customer/Catalog runtime smoke khi URL du.

## BE-WCMS-14 Website CMS gateway non-settings guard parity - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them HTTP-layer guard coverage cho tat ca API Gateway Website CMS non-settings routes: sliders list/create/update/delete, pages list/get/upsert, publish va publish-history.
- Cac route non-settings nay nay verify parity voi settings route: thieu `X-Tenant-Id` tra `400` khong forward, tenant header mismatch tra `403` khong forward, `X-Clinic-Role` sai tra `403` khong forward.
- Slice test-only, khong sua production route/source.

Verify:
- `npx gitnexus analyze`: PASS, index refreshed.
- GitNexus impact `WebsiteCmsGatewayEndpointMetadataTests`: LOW, 0 upstream/process affected.
- GitNexus impact `RecordingWebsiteCmsServiceClient`: LOW, 0 upstream/process affected.
- Target test: `C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsNonSettingsRoute` PASS 36/36.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 138/138.
- `gitnexus detect-changes --scope all`: PASS, risk LOW, 0 affected processes.

Blockers/caveats:
- `D:\tools\dotnet\dotnet.exe` khong ton tai trong shell nay; verify dung `C:\Program Files\dotnet\dotnet.exe` co san.
- Runtime Website CMS re-smoke khong chay trong slice test-only; sau khi nap `deploy.local.ps1` van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- `npx gitnexus analyze` cap nhat count trong `AGENTS.md`/`CLAUDE.md`; khong stage trong slice nay.
- Khong push.

Next:
- Khi env du, uu tien runtime smoke Website CMS/gateway hoac Customer Gateway `/patients`.
- Neu env van thieu va tiep tuc hardening, chon WebsiteCmsService route parity theo tung route hoac Mongo repository integration khi Docker kha dung.

## BE-WCMS-13 Website CMS gateway non-settings HTTP coverage - 2026-05-19

Trang thai: **Done/Verified**.

Ket qua ngan:
- Them HTTP-layer coverage cho API Gateway Website CMS non-settings routes: sliders list/create/update/delete, pages list/get/upsert, publish va publish-history.
- RED dung TDD: target test FAIL 9/9 do `RecordingWebsiteCmsServiceClient` chi support settings read va throw `NotSupportedException` cho non-settings routes.
- GREEN test-only: mo rong `RecordingWebsiteCmsServiceClient` de tra response toi thieu cho sliders/pages/publish va ghi nhan tenant/correlation; khong sua production route/source.
- Route create slider verify gateway propagate status `201 Created`; cac route con lai verify status `200`, tenant id va correlation id.

Verify:
- GitNexus impact `MapWebsiteCmsContract`: LOW, 1 direct caller/process `MapPhase4ContractEndpoints`.
- GitNexus impact `WebsiteCmsGatewayEndpointMetadataTests`: LOW, 0 upstream/process affected.
- Target RED: `C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsNonSettingsRoute_ValidTenantHeader_ForwardsToWebsiteCmsService` FAIL 9/9 dung ly do fake client `NotSupportedException`.
- Target GREEN: cung command tren PASS 9/9.
- Gateway Website CMS endpoint tests: `C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests` PASS 14/14.
- Full backend: `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore` PASS 106/106.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `gitnexus detect-changes --scope all`: ran, risk medium do worktree co san diff frontend/docs; affected BE-WCMS slice test-only quanh `WebsiteCmsGatewayEndpointMetadataTests`.
- Commit: `701cdaa feat: harden backend tenant boundaries` (squashed backend slice).

Blockers/caveats:
- Runtime smoke moi khong chay trong slice test-only nay; Website CMS runtime/server env blocker cu van giu neu can re-smoke.
- Khong push.

## BE-CUST-GW-01 Customer Gateway route - 2026-05-19

Trang thai: **Local verified / runtime smoke pending env**.

Ket qua ngan:
- Them API Gateway forward-only cho Customer Service:
  - `GET /api/tenants/{tenantId}/patients/`
  - `GET /api/tenants/{tenantId}/patients/{patientId}`
  - `POST /api/tenants/{tenantId}/patients/`
- Gateway dung `RequireTenantContext`, `ClinicAdmin` metadata, route tenant guard va `X-Clinic-Role` guard nhu Catalog/Booking.
- Tenant gateway role guard da siết: thieu role header/claims hoac role sai deu tra `403`, khong forward.
- Them `ICustomerServiceClient`, `CustomerServiceClient`, options `CUSTOMER_SERVICE_URL`, DI va appsettings gateway.
- Khong sua Customer Service persistence/schema; Customer Service da runtime smoke direct PASS trong BE-CBC-RUNTIME-01.

Verify:
- GitNexus status up-to-date; impact `MapCustomerEndpoints`, `MapCatalogGatewayEndpoints`, `MapBookingGatewayEndpoints`, `createClinicOperationsApiClient`: LOW.
- TDD RED backend: ApiGateway target tests FAIL dung ly do thieu `ApiGateway.Application.Customer`/`CustomerServiceClient`.
- Target backend GREEN: ApiGateway `ClinicOperationsGatewayEndpointTests|CustomerServiceClientTests` PASS 11/11.
- Full backend: restore PASS, build PASS 0 warning/error, test PASS 97/97.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `gitnexus detect-changes --scope all`: ran, risk HIGH do diff full-stack + docs prompt; affected flows chinh quanh gateway/clinic operations.
- Re-verify 2026-05-19:
  - `npx gitnexus analyze`: PASS, index up-to-date tai commit hien tai.
  - `git diff --check`: PASS, chi co LF/CRLF warnings.
  - `C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln`: PASS.
  - `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
  - `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 97/97.
  - `gitnexus detect-changes --scope all`: PASS, risk LOW cho diff docs/prompt hien tai.

Blockers/caveats:
- Runtime smoke qua gateway cho `/patients` chua chay trong session nay vi chua co `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` runtime an toan trong shell.
- Re-check 2026-05-19 sau khi nap `deploy.local.ps1`: `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` present va key file ton tai; `API_GATEWAY_URL`/`CUSTOMER_SERVICE_URL` van missing, nen khong redeploy/smoke de tranh suy luan runtime URL/secret.
- `Services:CustomerService:BaseUrl` trong base appsettings de rong de gateway fail-fast neu runtime khong set `CUSTOMER_SERVICE_URL`; Development config van co localhost default cho local dev.
- Direct Customer Service endpoint hardening ngoai gateway van la slice rieng neu service expose truc tiep.

Next:
- Khi env runtime du, redeploy/restart API Gateway voi `CUSTOMER_SERVICE_URL` va smoke `/api/tenants/{tenantId}/patients/` qua gateway: happy path `200`, tenant mismatch `403`, wrong clinic role `403`.
- Sau gateway runtime PASS, FE `/patients` real API handoff co the smoke real mode qua gateway/server test.

## BE-WCMS-RUNTIME-01 Website CMS runtime smoke - 2026-05-18

Trang thai: **DB/runtime smoke PASS qua server test**.

Ket qua ngan:
- SSH server test PASS qua `deploy.local.ps1`; khong ghi host/key/secret vao repo/docs.
- Runtime hien co: PostgreSQL, Tenant Service, API Gateway; da them MongoDB va WebsiteCmsService smoke container noi bo tren `clinic-saas-network`.
- Redeploy API Gateway smoke tu publish hien tai de forward Website CMS sang service noi bo; backup runtime cu da tao tren server.
- Website CMS qua gateway that PASS:
  - health WebsiteCmsService `200`, API Gateway `200`.
  - `GET /api/tenants/{tenantId}/website/settings` `200`.
  - `PUT /api/tenants/{tenantId}/website/settings` `200`, GET sau PUT thay data persisted trong MongoDB.
  - `POST /api/tenants/{tenantId}/website/publish` `200`, `GET /publish-history` `200` co item `published`.
  - tenant mismatch `403`, wrong clinic role `403`.
- Domain DNS/SSL re-smoke cung PASS qua gateway that: list `200`, dns retry `200` persisted, ssl status `200`, tenant mismatch `403`, wrong role `403`, missing domain `404`.

Verify:
- Local publish bang `C:\Program Files\dotnet\dotnet.exe` cho `WebsiteCmsService.Api` va `ApiGateway.Api`: PASS.
- Runtime smoke server test: PASS nhu tren.
- FE real route smoke lien quan: Clinic Admin `/website` real mode qua SSH tunnel + local CORS proxy HTTP `200`, render `API-backed`, domain `runtime-smoke.clinicos.local`, khong render `Mock fallback`; console chi co favicon 404.

Blockers/caveats:
- `CatalogService`, `BookingService`, `CustomerService` runtime containers da chay va da smoke PASS trong BE-CBC-RUNTIME-01; dong nay la caveat cu cua Website CMS slice.
- Local Docker tren Windows van khong duoc dung trong luot nay; runtime smoke chay tren server test.
- CORS proxy chi la artifact smoke local, da cleanup; production/dev proxy strategy can slice rieng neu muon browser hit gateway cross-origin truc tiep.

## BE-REVIEW-01 Commit range audit fixes - 2026-05-18

Trang thai: **Local verified / commit pending**.

Ket qua ngan:
- Sua quote SQL migration trong `catalog-service`, `booking-service`, `customer-service` de migration apply PostgreSQL khong fail do literal `''active''`/`COMMENT ... IS ''...''`.
- Harden API Gateway Catalog/Booking group: bat buoc tenant context, `ClinicAdmin` metadata, route `tenantId` phai khop `X-Tenant-Id`/tenant context, va `X-Clinic-Role` sai tra `403` khong forward.
- Them `TenantRouteGuardFilters` dung chung cho gateway tenant-scoped routes.
- Them `ClinicOperationsGatewayEndpointTests`: metadata, tenant mismatch, wrong role, valid forwarding.
- Them config `Services:CatalogService` va `Services:BookingService` trong API Gateway appsettings.

Verify:
- `git diff --check`: PASS, chi co LF/CRLF warnings.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS.
- `C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter ClinicOperationsGatewayEndpointTests`: PASS 5/5.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 87/87.
- `docker compose -f infrastructure/docker/docker-compose.dev.yml config`: PASS.

Blockers/caveats:
- Migration apply smoke tren PostgreSQL chua chay lai trong session hien tai. Local `docker compose config` PASS nhung khong phai runtime DB smoke; server-test preflight sau khi nap `deploy.local.ps1` co `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` va key local hop le nhung SSH bi tu choi xac thuc, dong thoi thieu `API_GATEWAY_URL`/Catalog/Booking service URL de smoke API an toan.
- Direct Catalog/Booking/Customer service endpoints van can internal auth/tenant guard rieng neu cac service duoc expose truc tiep ngoai gateway; hien fix nay harden gateway boundary.
- GitNexus impact/detect-changes bi loi query noi bo `Cannot find property id for n`, da fallback source/test review.

## BE-BOOK-01~02 Booking Service scaffold + Migration + Gateway - 2026-05-18

Trang thai: **Done/Verified (build/test PASS 77/77, runtime smoke pending env)**.

Ket qua ngan:
- Scaffold Clean Architecture cho booking-service: Domain, Application, Infrastructure, Api, Tests.
- Domain entity: `AppointmentEntity` (lich hen kham benh, lien ket Catalog qua serviceId/staffId).
- Application: `BookingHandler` (list by date, get, create, update status), `IAppointmentRepository`.
- Infrastructure: `DapperAppointmentRepository` (PostgreSQL schema `booking`).
- API: 4 endpoints tai `/api/tenants/{tenantId:guid}/appointments`.
- Migration: `0001_create_appointments_table.sql` (schema booking, indexes tenant/date/staff).
- Tests: 8 unit tests cho BookingHandler.
- API Gateway: `IBookingServiceClient`, `BookingServiceClient`, `BookingGatewayEndpoints` (4 forward-only routes).
- Them vao solution, DI gateway dang ky `BOOKING_SERVICE_URL`.

Verify:
- `dotnet build --no-restore`: PASS 0 warning/error.
- `dotnet test --no-build`: PASS 77/77.

Next: Khi co env (BOOKING_SERVICE_URL), chay runtime smoke. Sau do FE wire real API booking.

## BE-CAT-03 API Gateway forward-only cho Catalog - 2026-05-18

Trang thai: **Done/Verified (build/test PASS, runtime smoke pending env)**.

Ket qua ngan:
- Them `ICatalogServiceClient` interface trong ApiGateway.Application/Catalog.
- Them `CatalogServiceClient` HTTP forward implementation trong ApiGateway.Infrastructure/Catalog.
- Them `CatalogServiceClientOptions` voi env var `CATALOG_SERVICE_URL`.
- Dang ky trong `DependencyInjection.cs` cua gateway.
- Them `CatalogGatewayEndpoints.cs`: 6 forward-only routes (list/get/create services + staff).
- Dang ky `app.MapCatalogGatewayEndpoints()` trong gateway Program.cs.
- Gateway khong truy DB, chi relay request/response sang CatalogService.

Verify:
- `dotnet build --no-restore`: PASS 0 warning/error.
- `dotnet test --no-build`: PASS 69/69.

Files touched:
- backend/services/api-gateway/src/ApiGateway.Application/Catalog/ICatalogServiceClient.cs (new)
- backend/services/api-gateway/src/ApiGateway.Infrastructure/Catalog/CatalogServiceClient.cs (new)
- backend/services/api-gateway/src/ApiGateway.Infrastructure/Catalog/CatalogServiceClientOptions.cs (new)
- backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs
- backend/services/api-gateway/src/ApiGateway.Api/Endpoints/CatalogGatewayEndpoints.cs (new)
- backend/services/api-gateway/src/ApiGateway.Api/Program.cs

Next: Khi co env (CATALOG_SERVICE_URL), chay runtime smoke qua gateway. Sau do FE wire real API catalog.

## BE-CAT-01 Catalog Service scaffold + domain + API - 2026-05-18

Trang thai: **Done/Verified (local build/test PASS, runtime smoke pending env)**.

Ket qua ngan:
- Scaffold Clean Architecture cho catalog-service: Domain, Application, Infrastructure, Api, Tests.
- Domain entities: `ClinicServiceEntity`, `StaffMemberEntity`.
- Application: `CatalogHandler` (CRUD use cases), `IClinicServiceRepository`, `IStaffRepository`.
- Infrastructure: `DapperClinicServiceRepository`, `DapperStaffRepository` (PostgreSQL/Dapper).
- API: 6 endpoints tai `/api/tenants/{tenantId:guid}/catalog/services` va `/api/tenants/{tenantId:guid}/catalog/staff`.
- Tests: 7 unit tests cho CatalogHandler (list, create, validation, tenant guard).
- Them vao solution `ClinicSaaS.Backend.sln`.

Verify:
- `dotnet restore`: PASS.
- `dotnet build --no-restore`: PASS 0 warning/error.
- `dotnet test --no-build`: PASS 69/69 (7 moi CatalogService).

Files touched:
- backend/services/catalog-service/src/CatalogService.Domain/**
- backend/services/catalog-service/src/CatalogService.Application/**
- backend/services/catalog-service/src/CatalogService.Infrastructure/**
- backend/services/catalog-service/src/CatalogService.Api/**
- backend/services/catalog-service/tests/CatalogService.Tests/**
- backend/ClinicSaaS.Backend.sln

Blockers:
- Runtime smoke can PostgreSQL voi schema `clinic_services` va `staff_members` tables.
- Migration SQL chua tao (next slice).

Next: BE-CAT-02 migration SQL cho catalog tables, hoac API Gateway forward-only cho catalog endpoints.
# Current Task Backend/DevOps - Active Dashboard

Ngay cap nhat: 2026-05-19

## Vai tro file

File nay chi giu trang thai active cua Backend/DevOps lane. Lich su chi tiet o `docs/archive/backend-history-2026-05.md` la cold storage, chi doc khi owner yeu cau ro hoac active file tro toi section archive cu the.

## BE-CAT-UPD-01 Catalog service update route - 2026-05-19

Trang thai: **Local verified / runtime smoke pending env**.

Ket qua ngan:
- Them Catalog Service use case `UpdateServiceAsync` va direct route `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}`.
- Them API Gateway forward-only route `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}` sang Catalog Service, propagate `X-Tenant-Id` va `X-Correlation-Id`, giu tenant/Clinic Admin guard san co.
- Hardening HTTP boundary: `PUT` direct Catalog Service voi `name` blank tra `400 ValidationProblem`, khong de `ArgumentException` thoat thanh TestServer/500 va khong goi repository update.
- Repository `UpdateAsync` da co san, khong sua schema/migration.

Verify:
- GitNexus impact truoc code: `CatalogHandler`, `MapCatalogEndpoints`, `ICatalogServiceClient`, `CatalogServiceClient`, `MapCatalogGatewayEndpoints` deu LOW.
- RED Catalog target: `C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter "UpdateService"` FAIL dung ly do thieu `CatalogHandler.UpdateServiceAsync`.
- RED Gateway target: `C:\Program Files\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter "CatalogUpdateServiceRoute_ValidTenantHeader_ForwardsToCatalogService|MapClinicOperationRoutes_RegistersClinicAdminTenantMetadata"` FAIL dung ly do route PUT chua map/body khong JSON.
- GREEN target Catalog PASS 2/2; GREEN target Gateway PASS 2/2.
- RED hardening: `C:\Program Files\dotnet\dotnet.exe test backend\services\catalog-service\tests\CatalogService.Tests\CatalogService.Tests.csproj --filter UpdateService_BlankName_ReturnsBadRequest` FAIL dung ly do `ArgumentException` thoat khoi endpoint.
- GREEN hardening target PASS 1/1; Catalog Service tests PASS 10/10.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 111/111.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty worktree gom frontend/docs ngoai scope; affected Catalog flows co `MapCatalogEndpoints`/`MapCatalogGatewayEndpoints`.
- Commit: `701cdaa feat: harden backend tenant boundaries` (squashed backend slice).

Blockers/caveats:
- Runtime smoke create/update service qua gateway chua chay vi session hien khong co `API_GATEWAY_URL`/`CATALOG_SERVICE_URL` an toan.
- Worktree sau commit code chi con docs/tooling checkpoint; khong push.

## BE-CBC-RUNTIME-01 Catalog/Booking/Customer runtime smoke - 2026-05-18

Trang thai: **DB/runtime smoke PASS qua server test**.

Ket qua ngan:
- Server test SSH PASS qua `deploy.local.ps1`; khong ghi host/key/secret vao repo/docs.
- Runtime hien co Catalog Service, Booking Service, Customer Service va API Gateway smoke containers tren `clinic-saas-network`.
- Catalog qua API Gateway PASS:
  - create service `201`, list services `200`.
  - create staff `201`.
- Booking qua API Gateway PASS:
  - create appointment `201`, list appointments by date `200`.
  - tenant mismatch `403`, wrong clinic role `403`.
- Customer Service direct smoke PASS sau khi redeploy CustomerService smoke container tu publish hien tai:
  - create patient `201`, response co id.
  - list patients `200`.
- Root cause Customer create truoc fix: runtime log bao `DateOnly` khong duoc Dapper dung lam parameter cho `DateOfBirth`. Fix local/redeployed: Customer write params convert `DateOnly` sang `DateTime`; Booking date/time params convert `DateOnly`/`TimeOnly` sang `DateTime`/`TimeSpan`.

Verify:
- GitNexus impact `DapperAppointmentRepository`: LOW, 0 direct upstream/process affected.
- GitNexus impact `DapperPatientRepository`: LOW, 0 direct upstream/process affected.
- TDD RED Customer ban dau: `ToDbWriteParameters_DateOfBirth_ReturnsDateTimeAtMidnight` FAIL dung ly do helper write params chua ton tai.
- Sau code review, repository tests da doi sang public-path: goi `InsertAsync`/`ListByDateAsync`/`UpdateAsync` bang fake `DbConnection` va assert tham so Dapper nhan la DB-safe type.
- Target tests: Booking repository tests PASS 2/2; Customer repository tests PASS 2/2.
- `C:\Program Files\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln`: PASS.
- `C:\Program Files\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS 0 warning/error.
- `C:\Program Files\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 91/91.
- `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- `gitnexus detect-changes --scope all`: PASS tool run, risk medium; affected flows quanh `MapBookingEndpoints` va `MapCustomerEndpoints`.

Blockers/caveats:
- Customer Service direct smoke trong BE-CBC-RUNTIME-01 chay truc tiep qua service smoke container; gateway route moi local verified trong BE-CUST-GW-01, runtime gateway smoke pending env.
- Direct Catalog/Booking/Customer service endpoints van can internal auth/tenant guard rieng neu expose ngoai gateway; gateway Catalog/Booking guard da PASS negative.
- Local publish artifact da upload/redeploy len server va cleanup khoi workspace; server runtime backup da tao trong runtime smoke area.

## Active State

- BE-CAT-UPD-01 Catalog service update route + HTTP validation hardening: **Local verified / runtime smoke pending env** ngay 2026-05-19.
- BE-CUST-GW-01 Customer Gateway route: **Local verified / runtime smoke pending env** ngay 2026-05-19.
- BE-CBC-RUNTIME-01 Catalog/Booking/Customer runtime smoke: **DB/runtime smoke PASS qua server test** ngay 2026-05-18.
- BE-WCMS-12 API Gateway Website CMS `X-Clinic-Role` guard hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-11 WebsiteCmsService endpoint metadata + HTTP tenant guard hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-10 API Gateway Website CMS route security hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-09 Website CMS null request/body validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-08 Website CMS gateway client route coverage hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-07 Website CMS slider negative `order` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-06 Website CMS page null `sections` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-05 Website CMS settings null `seoMeta` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-01 Website CMS persistence + gateway forward: **DB/runtime smoke PASS qua server test** ngay 2026-05-18.
- WebsiteCmsService so huu MongoDB persistence cho settings/sliders/pages/publish history; API Gateway forward-only sang WebsiteCmsService, khong truy DB; runtime smoke settings/publish/history + tenant/role negative PASS qua server test.
- Phase 2 Tenant API: **DB that Done/Verified** qua PostgreSQL: create/list/detail/status/duplicate conflict.
- Owner Plan APIs `/api/owner/*`: **DB that Done/Verified** ngay 2026-05-13. Tenant Service so huu PostgreSQL persistence; API Gateway chi forward, khong truy DB.
- Domain DNS/SSL API toi thieu: **DB/runtime smoke PASS qua server test** ngay 2026-05-18.
- Domain persistence status: **PostgreSQL/Dapper implementation Done/Verified** trong Tenant Service voi migration `0003_add_tenant_domain_dns_ssl_state.sql` da apply tren DB smoke runtime.
- API Gateway forward-only cho 3 endpoint FE dung de bo mock:
  - `GET /api/tenants/{tenantId}/domains`
  - `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry`
  - `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status`
- Response item co field: `domainId`, `domainName`, `dnsStatus`, `dnsRecords`, `lastCheckedAt`, `retryCount`, `nextRetryAt`, `sslStatus`, `sslIssuer`, `expiresAt`, `message`.
- Guard: tenant context bat buoc, route tenant phai khop `X-Tenant-Id`; OwnerSuperAdmin/ClinicAdmin role enforced khi co header/claims role phu hop endpoint; gateway khong truy DB.
- Template/Public dynamic API ngoai scope nay van thieu spec/source-of-truth that; Website CMS backend persistence da runtime smoke PASS qua server test.
- Khong commit/stage/push neu owner chua yeu cau ro.

## Latest Verify Snapshot

- BE-WCMS-12 API Gateway Website CMS clinic role guard checkpoint 2026-05-18:
  - Scope: harden `X-Clinic-Role` sai cho Gateway Website CMS settings route.
  - GitNexus impact `MapWebsiteCmsContract`: LOW, 1 direct caller `MapPhase4ContractEndpoints`, 1 affected process.
  - TDD RED: `WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding` FAIL dung ly do request co `X-Clinic-Role=owner.super_admin` van tra `200 OK`.
  - GREEN: them filter `RequireClinicAdminWhenRoleIsPresentAsync` cho Website CMS gateway group; wrong role tra `403`, khong forward.
  - Target test: `D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsSettingsRoute_WrongClinicRoleHeader_ReturnsForbiddenWithoutForwarding` PASS 1/1.
  - Gateway Website CMS endpoint tests: `D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests` PASS 5/5.
  - Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore` PASS 62/62.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff multi-lane; affected BE-WCMS chinh van quanh `MapWebsiteCmsContract`/`MapWebsiteCmsEndpoints`.
  - Runtime Website CMS smoke: van BLOCKED do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- BE-WCMS-11 WebsiteCmsService endpoint security checkpoint 2026-05-18:
  - Scope: them `WebsiteCmsEndpointMetadataTests` cho WebsiteCmsService route metadata va HTTP-layer tenant guard.
  - GitNexus impact `MapWebsiteCmsEndpoints`: LOW, 0 upstream dependents trong index.
  - TDD RED: target test FAIL `CS0234` do `WebsiteCmsService.Tests` chua reference `WebsiteCmsService.Api` va thieu `Microsoft.AspNetCore.TestHost`.
  - GREEN: them project reference `WebsiteCmsService.Api` va package `Microsoft.AspNetCore.TestHost` test-only.
  - Target tests: `D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter WebsiteCmsEndpointMetadataTests` PASS 4/4.
  - Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore` PASS 61/61.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff multi-lane; affected BE-WCMS chinh van quanh `MapWebsiteCmsContract`/`MapWebsiteCmsEndpoints`.
  - Runtime Website CMS smoke: van BLOCKED do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- BE-WCMS-10 API Gateway route security checkpoint 2026-05-18:
  - Scope: them `WebsiteCmsGatewayEndpointMetadataTests` cho Gateway Website CMS route metadata va HTTP-layer tenant guard.
  - GitNexus impact `MapWebsiteCmsContract`: LOW, 1 direct caller `MapPhase4ContractEndpoints`, 1 affected process.
  - TDD RED 1: target test FAIL `CS0234` do `ApiGateway.Tests` chua reference `ApiGateway.Api`; GREEN sau khi them project reference.
  - TDD RED 2: HTTP-layer test FAIL `CS0234` do thieu `Microsoft.AspNetCore.TestHost`; GREEN sau khi them package test-only.
  - Target tests: `D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsGatewayEndpointMetadataTests` PASS 4/4.
  - Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore` PASS 57/57.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff multi-lane; affected BE-WCMS chinh van quanh `MapWebsiteCmsContract`/`MapWebsiteCmsEndpoints`.
  - Runtime Website CMS smoke: van BLOCKED do thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`.
- `gitnexus analyze`: PASS ngay 2026-05-13, index refreshed.
- `git diff --check`: PASS ngay 2026-05-13, chi co warning LF/CRLF tren Windows.
- Backend restore/build/test bang `C:\Program Files\dotnet\dotnet.exe`:
  - restore PASS.
  - build PASS, 0 warning/error.
  - test PASS 35/35.
- `docker compose -f infrastructure/docker/docker-compose.dev.yml config`: PASS.
- Runtime smoke qua gateway: **PASS 2026-05-18 tren server test**. Local `docker` van khong co trong PATH, nen smoke dung `deploy.local.ps1` env va SSH server test.
- QA/checkpoint 2026-05-18: GitNexus re-index PASS; `git diff --check` PASS voi LF/CRLF warnings; `D:\tools\dotnet\dotnet.exe` restore/build/test PASS 35/35; migration 0003 apply PASS; Tenant Service/API Gateway smoke containers da redeploy tu publish hien tai; Domain DNS/SSL happy path va negative smoke PASS.
- Re-smoke request 2026-05-18 trong session hien tai: env preflight da nap `deploy.local.ps1`, co `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` nhung thieu `API_GATEWAY_URL`; khong chay lai migration/restart/API smoke de tranh suy luan URL runtime. PASS o tren la checkpoint lich su da verify, khong phai ket qua re-run moi.
- BE-WCMS-01R compile recovery verify 2026-05-18:
  - Root cause: dirty BE-WCMS compile blockers den tu lambda dung `await` thieu `async` trong `WebsiteCmsEndpoints.cs` va Gateway test tham chieu client khi source/project reference chua san sang.
  - Source hien tai da co fix trong dirty worktree truoc khi them code moi: endpoint lambdas da co `async`; `ApiGateway.Infrastructure.WebsiteCms.WebsiteCmsServiceClient` va project reference da ton tai.
  - `D:\tools\dotnet\dotnet.exe restore backend/ClinicSaaS.Backend.sln`: PASS.
  - `D:\tools\dotnet\dotnet.exe build backend/ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
  - `D:\tools\dotnet\dotnet.exe test backend/ClinicSaaS.Backend.sln --no-build`: PASS 41/41.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - GitNexus impact: `MapWebsiteCmsEndpoints` LOW; `MapWebsiteCmsContract` LOW voi direct caller `MapPhase4ContractEndpoints`; symbol moi `WebsiteCmsServiceClient`/`WebsiteCmsHandler` chua resolve trong index hien tai.
  - `gitnexus detect_changes --scope all`: ran, risk CRITICAL do current dirty diff gom ca frontend ngoai scope; 93 changed symbols, 30 changed files, 20 affected processes.
  - Domain DNS/SSL re-smoke: SKIPPED/BLOCKED vi sau khi nap `deploy.local.ps1` van thieu `API_GATEWAY_URL`.
- Full Team checkpoint 2026-05-18:
  - Env preflight sau khi nap `deploy.local.ps1`: `DEPLOY_HOST`/`DEPLOY_USER`/`SSH_KEY_PATH` present; `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB` missing.
  - Local Docker: `docker` missing trong PATH, `docker compose ... config` BLOCKED.
  - GitNexus status: up-to-date.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `D:\tools\dotnet\dotnet.exe restore backend\ClinicSaaS.Backend.sln`: PASS.
  - `D:\tools\dotnet\dotnet.exe build backend\ClinicSaaS.Backend.sln --no-restore`: PASS, 0 warning/error.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-build`: PASS 41/41.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
  - Runtime smoke Website CMS: SKIPPED/BLOCKED do thieu env URL/Mongo; khong suy luan secret/runtime URL.
- BE-WCMS-02 test hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - TDD RED added `UpsertPage_PageKeyHasOuterWhitespace_NormalizesPageKey`: FAIL dung ly do page key `" Home "` bi reject truoc khi normalize.
  - Fix hep trong `WebsiteCmsHandler.IsAllowedPage`: check allowed page tren `pageKey.Trim()` de dong bo voi `NormalizePageKey`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 42/42.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-03 settings validation hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `UpsertSettingsAsync`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertSettings_BrandColorsIsNull_ReturnsValidationError`: FAIL dung ly do handler success khi `brandColors` null.
  - Fix hep trong `WebsiteCmsHandler.UpsertSettingsAsync`: validate `BrandColors` null va tra `website_cms.validation`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 43/43.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-04 contact info validation hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `UpsertSettingsAsync`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertSettings_ContactInfoIsNull_ReturnsValidationError`: FAIL dung ly do handler success khi `contactInfo` null.
  - Fix hep trong `WebsiteCmsHandler.UpsertSettingsAsync`: validate `ContactInfo` null va tra `website_cms.validation`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 44/44.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-05 seo meta validation hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `UpsertSettingsAsync`/`WebsiteCmsHandler`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertSettings_SeoMetaIsNull_ReturnsValidationError`: FAIL dung ly do handler success khi `seoMeta` null.
  - Fix hep trong `WebsiteCmsHandler.UpsertSettingsAsync`: validate `SeoMeta` null va tra `website_cms.validation`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 45/45.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-06 page sections validation hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `UpsertPageAsync`/`WebsiteCmsHandler`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertPage_SectionsIsNull_ReturnsValidationError`: FAIL dung ly do `NullReferenceException` tai `request.Sections.Count`.
  - Fix hep trong `WebsiteCmsHandler.UpsertPageAsync`: validate `Sections` null va tra `website_cms.validation`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 46/46.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-07 slider order validation hardening checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `UpsertSliderAsync`/`WebsiteCmsHandler`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertSlider_NegativeOrder_ReturnsValidationError`: FAIL dung ly do handler success khi `Order=-1`.
  - Fix hep trong `WebsiteCmsHandler.UpsertSliderAsync`: validate `Order < 0` va tra `website_cms.validation`.
  - Target test GREEN: PASS 1/1.
  - `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 47/47.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
  - `gitnexus detect-changes --scope all`: ran, risk CRITICAL do full dirty diff; 93 changed symbols, 30 changed files, 20 affected processes.
- BE-WCMS-08 gateway client route coverage checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`, nen chua the smoke gateway/server test.
  - GitNexus impact `WebsiteCmsServiceClient`/`WebsiteCmsServiceClientTests`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - Test-only hardening trong `WebsiteCmsServiceClientTests`: cover slider list/create/update/delete, page list/get/upsert voi pageKey URL encoding, va publish-history route; assert tenant/correlation headers va JSON bodies.
  - Target gateway client tests: `D:\tools\dotnet\dotnet.exe test backend\services\api-gateway\tests\ApiGateway.Tests\ApiGateway.Tests.csproj --filter WebsiteCmsServiceClientTests` PASS 6/6.
  - Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 50/50.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.
- BE-WCMS-09 null request/body validation checkpoint 2026-05-18:
  - Runtime smoke env van thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB`; local `docker` missing, nen chua the smoke gateway/server test.
  - GitNexus impact `WebsiteCmsHandler`/`UpsertSettingsAsync`/`UpsertSliderAsync`/`UpsertPageAsync`: UNKNOWN, symbol moi chua resolve trong dirty index.
  - TDD RED added `UpsertSettings_RequestIsNull_ReturnsValidationError`, `UpsertSlider_RequestIsNull_ReturnsValidationError`, `UpsertPage_RequestIsNull_ReturnsValidationError`: FAIL dung ly do `NullReferenceException`.
  - Fix hep trong `WebsiteCmsHandler`: validate `request is null` va tra `website_cms.validation` key `request`, khong goi repository.
  - Target tests: `D:\tools\dotnet\dotnet.exe test backend\services\website-cms-service\tests\WebsiteCmsService.Tests\WebsiteCmsService.Tests.csproj --filter "RequestIsNull"` RED FAIL truoc fix, GREEN PASS 3/3 sau fix.
  - Full backend: `D:\tools\dotnet\dotnet.exe test backend\ClinicSaaS.Backend.sln --no-restore`: PASS 53/53.
  - `git diff --check`: PASS, chi co LF/CRLF warnings tren Windows.

## API Inventory

| Nhom | Endpoint FE dang goi/mock | Trang thai backend |
|---|---|---|
| Tenant | `GET/POST /api/tenants`, `GET/PATCH /api/tenants/{id}` | DB that Done/Verified. |
| Owner Plan | `GET /api/owner/plans`, `GET /api/owner/modules`, `GET /api/owner/tenant-plan-assignments`, `POST /api/owner/tenant-plan-assignments/bulk-change` | DB that Done/Verified. |
| Domain DNS/SSL | `GET /api/tenants/{tenantId}/domains`, `POST /api/tenants/{tenantId}/domains/{domainId}/dns-retry`, `GET /api/tenants/{tenantId}/domains/{domainId}/ssl-status` | PostgreSQL/Dapper + gateway forward DB/runtime smoke PASS 2026-05-18. |
| Domain legacy contract | `GET /domains/{domainId}`, `POST /domains`, `/verify`, `/verify-status`, `/publish` under tenant route | Con lai contract stub trong `Phase4ContractEndpoints`; khong danh dau DB Done. |
| Template | Khong thay FE API client that | Gateway contract stub, thieu FE need/spec that. |
| Website CMS/settings/slider | Clinic Admin `/website` da co FE client tenant-scoped tu FE-WA-13 | BE-WCMS-01 local verified: WebsiteCmsService MongoDB persistence + gateway forward-only implemented; runtime smoke pending env. |
| Public/Clinic Admin | App placeholder dung `mockTenant`, chi co HTTP client context | Chua co endpoint FE can/spec that. |

## Files Changed/Reviewed

Backend/domain files changed in latest slice:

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
```

BE-WCMS-01 files changed in latest slice:

```txt
backend/shared/building-blocks/Options/MongoDbOptions.cs
backend/shared/building-blocks/Options/OptionsSectionNames.cs
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/IWebsiteCmsRepository.cs
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/src/WebsiteCmsService.Api/Endpoints/WebsiteCmsEndpoints.cs
backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/Persistence/MongoWebsiteCmsRepository.cs
backend/services/website-cms-service/src/WebsiteCmsService.Infrastructure/DependencyInjection.cs
backend/services/website-cms-service/src/WebsiteCmsService.Api/appsettings*.json
backend/services/api-gateway/src/ApiGateway.Application/WebsiteCms/IWebsiteCmsServiceClient.cs
backend/services/api-gateway/src/ApiGateway.Infrastructure/WebsiteCms/*
backend/services/api-gateway/src/ApiGateway.Infrastructure/DependencyInjection.cs
backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs
backend/services/api-gateway/src/ApiGateway.Api/appsettings*.json
backend/services/*/tests/*WebsiteCms*
infrastructure/mongodb/init.js
```

BE-WCMS-02 test hardening files touched:

```txt
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs
```

BE-WCMS-05 test hardening files touched:

```txt
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs
```

BE-WCMS-06 test hardening files touched:

```txt
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs
```

BE-WCMS-07 test hardening files touched:

```txt
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs
```

BE-WCMS-08 test hardening files touched:

```txt
backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsServiceClientTests.cs
```

BE-WCMS-09 test hardening files touched:

```txt
backend/services/website-cms-service/src/WebsiteCmsService.Application/Website/WebsiteCmsHandler.cs
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsHandlerTests.cs
```

BE-WCMS-10 gateway route security hardening files touched:

```txt
backend/services/api-gateway/tests/ApiGateway.Tests/ApiGateway.Tests.csproj
backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs
```

BE-WCMS-11 WebsiteCmsService endpoint security hardening files touched:

```txt
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsService.Tests.csproj
backend/services/website-cms-service/tests/WebsiteCmsService.Tests/WebsiteCmsEndpointMetadataTests.cs
```

BE-WCMS-12 API Gateway Website CMS clinic role guard files touched:

```txt
backend/services/api-gateway/src/ApiGateway.Api/Endpoints/Phase4ContractEndpoints.cs
backend/services/api-gateway/tests/ApiGateway.Tests/WebsiteCmsGatewayEndpointMetadataTests.cs
```

Owner-plan persistence files from previous slice are still dirty/uncommitted and were preserved.

## Active Blockers / Caveats

- Local `docker` khong co trong PATH trong session 2026-05-18; backend runtime smoke da dung server test thay local Docker.
- Re-run Domain DNS/SSL smoke can `API_GATEWAY_URL` trong shell/session hoac `deploy.local.ps1`; session hien tai dang thieu bien nay nen runtime smoke moi bi chan truoc API call.
- BE-WCMS-01 runtime smoke chua chay vi shell hien thieu `API_GATEWAY_URL`, `WEBSITE_CMS_URL` va `CLINICSAAS_WEBSITE_CMS_MONGODB`; Full Team checkpoint 2026-05-18 xac nhan lai blocker nay, khong suy luan URL/runtime secret.
- Server runtime da co backup timestamp cho publish cu trong `/opt/clinic-saas/runtime-smoke`; khong ghi path chi tiet/secret vao docs.
- Domain DNS/SSL implementation stores operational state only; no real DNS resolver, ACME, queue, or background worker is implemented in this slice.
- `infrastructure/postgres/init.sql` has 0003 addendum for local bootstrap; owner-plan 0002 mirror caveat from prior slice remains.

## Next Step

1. Neu can Patients runtime E2E: set `API_GATEWAY_URL` va `CUSTOMER_SERVICE_URL` trong shell/session hoac `deploy.local.ps1`, redeploy gateway neu can, smoke `/api/tenants/{tenantId}/patients/` qua gateway/server test.
2. Neu can Domain DNS/SSL re-smoke moi: set `API_GATEWAY_URL` trong shell/session hoac `deploy.local.ps1`, sau do chay lai gateway smoke.
3. Neu tiep tuc BE-WCMS: set `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB` trong shell/session hoac `deploy.local.ps1`, sau do chay API/runtime smoke Website CMS qua gateway/server test truoc khi danh dau runtime Done.
4. Neu env runtime van thieu va owner tiep tuc cho code, chon slice hardening hep tiep theo co TDD ro: Mongo repository integration/testcontainers khi Docker kha dung, hoac HTTP-layer coverage them cho slider/page/publish routes.
5. Neu owner yeu cau commit, split backend/database/gateway/docs hop ly, khong stage generated artifacts.

## Archive Index

- Full backend current-task history truoc cleanup: `docs/archive/backend-history-2026-05.md`.
- Full backend plan history truoc cleanup: `temp/archive/plan.backend.history.md`.
