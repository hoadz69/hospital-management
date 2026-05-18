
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

Ngay cap nhat: 2026-05-18

## Vai tro file

File nay chi giu trang thai active cua Backend/DevOps lane. Lich su chi tiet o `docs/archive/backend-history-2026-05.md` la cold storage, chi doc khi owner yeu cau ro hoac active file tro toi section archive cu the.

## Active State

- BE-WCMS-12 API Gateway Website CMS `X-Clinic-Role` guard hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-11 WebsiteCmsService endpoint metadata + HTTP tenant guard hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-10 API Gateway Website CMS route security hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-09 Website CMS null request/body validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-08 Website CMS gateway client route coverage hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-07 Website CMS slider negative `order` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-06 Website CMS page null `sections` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-05 Website CMS settings null `seoMeta` validation hardening: **Done/Verified** ngay 2026-05-18.
- BE-WCMS-01 Website CMS persistence + gateway forward: **Implementation Done / local verified, runtime smoke pending env** ngay 2026-05-18.
- WebsiteCmsService so huu MongoDB persistence cho settings/sliders/pages/publish history; API Gateway forward-only sang WebsiteCmsService, khong truy DB.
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
- Template/Public dynamic API ngoai scope nay van thieu spec/source-of-truth that; Website CMS backend persistence da co local build/test PASS nhung chua runtime smoke qua server test.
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

1. Neu can Domain DNS/SSL re-smoke moi: set `API_GATEWAY_URL` trong shell/session hoac `deploy.local.ps1`, sau do chay lai gateway smoke.
2. Neu tiep tuc BE-WCMS: set `API_GATEWAY_URL`, `WEBSITE_CMS_URL`, `CLINICSAAS_WEBSITE_CMS_MONGODB` trong shell/session hoac `deploy.local.ps1`, sau do chay API/runtime smoke Website CMS qua gateway/server test truoc khi danh dau runtime Done.
3. Neu env runtime van thieu va owner tiep tuc cho code, chon slice hardening hep tiep theo co TDD ro: Mongo repository integration/testcontainers khi Docker kha dung, hoac HTTP-layer coverage them cho slider/page/publish routes.
4. Neu owner yeu cau commit, split backend/database/gateway/docs hop ly, khong stage generated artifacts.

## Archive Index

- Full backend current-task history truoc cleanup: `docs/archive/backend-history-2026-05.md`.
- Full backend plan history truoc cleanup: `temp/archive/plan.backend.history.md`.
