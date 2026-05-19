---
inclusion: fileMatch
fileMatchPattern: "backend/**/*.cs"
---

# Backend Rules — .NET Clean Architecture

## Bắt Buộc Đọc Trước Khi Viết Backend

- Đọc `docs/current-task.md`, `docs/current-task.backend.md`, `temp/plan.backend.md` trước khi implement.
- Chỉ implementation khi có plan được owner duyệt, trừ khi owner yêu cầu làm ngay.
- Không dùng connection string/server/token thật nếu owner chưa cung cấp.
- Mỗi thay đổi backend phải giữ tenant isolation.
- Nếu thay đổi liên quan database/schema/SQL/migration/persistence/index/seed, phải đọc thêm `rules/database-rules.md`.

## Service Structure (Clean Architecture)

```txt
backend/services/service-name/
  src/
    ServiceName.Api/          → HTTP endpoints, middleware, auth, OpenAPI
    ServiceName.Application/  → use cases, commands, queries, DTOs, validators
    ServiceName.Domain/       → entities, value objects, domain events, business rules
    ServiceName.Infrastructure/ → PostgreSQL, MongoDB, Redis, Kafka, external providers
  tests/
    ServiceName.UnitTests/
    ServiceName.IntegrationTests/
```

**Layer Boundaries:**
- Controller không chứa business logic.
- Domain không reference ASP.NET, database libraries, Redis, Kafka hoặc HTTP clients.
- Infrastructure implement interface do Application/Domain định nghĩa.
- Cross-service access đi qua contracts/API/events, không inject trực tiếp infrastructure của service khác.

## Shared Projects

```txt
backend/shared/
  building-blocks/    → ClinicSaaS.BuildingBlocks (tenant context, result/error, guard)
  contracts/          → ClinicSaaS.Contracts (DTO/contract/event/role/permission)
  observability/      → ClinicSaaS.Observability (correlation id, trace/logging)
```

Không tự tạo shared project mới nếu chưa có plan được owner duyệt.

## Comment Rule

- Comment trong C# code, XML doc comment phải viết bằng tiếng Việt.
- XML doc cho public type/member phải đủ `summary`, `param` và `returns`:
  - `summary`: nói rõ type/hàm làm gì, thuộc boundary/use case/domain rule nào.
  - `param`: mô tả từng đầu vào dùng để làm gì; không để `param` rỗng.
  - `returns`: bắt buộc với public method có return value.

```csharp
/// <summary>
/// Mô tả yêu cầu role/permission tối thiểu mà endpoint cần để kiểm tra RBAC.
/// </summary>
/// <param name="Role">Role bắt buộc của user khi truy cập endpoint.</param>
/// <param name="Permission">Permission bắt buộc gắn với hành động nghiệp vụ.</param>
/// <param name="RequiresTenant">Cho biết endpoint có cần tenant context hợp lệ hay không.</param>
public sealed record AuthRbacRequirement(string Role, string Permission, bool RequiresTenant);
```

## Tenant Isolation (Bắt Buộc)

- Mọi tenant-owned command/query phải require tenant context.
- Không fallback sang hardcoded tenant id.
- Reject request thiếu hoặc sai tenant context.
- Tenant-owned table/collection phải có `tenant_id`.
- Clinic Admin chỉ truy cập tenant của họ.
- Owner Super Admin cross-tenant phải explicit.
- Public Website tenant resolve bằng domain/subdomain.

## Data Access

- Tenant Service: Dapper + Npgsql — không dùng EF Core, không dùng EF migrations.
- Repository methods phải async và nhận `CancellationToken`.
- Mọi raw SQL phải dùng parameterized query; không nối chuỗi trực tiếp từ input.
- Multi-table write phải dùng transaction boundary rõ ràng.

## Database Naming

- Table name: lowercase `snake_case`, số nhiều khi phù hợp.
- Column name: lowercase `snake_case`.
- Primary key: `pk_<table>`. Foreign key: `fk_<table>_<ref_or_column>`.
- Index: `idx_<table>_<columns>`. Unique index: `ux_<table>_<columns>`.

## Error Handling

- Implement global exception middleware cho tất cả services.
- Không trả stack trace ra API response ngoài môi trường Development.
- Không để endpoint public throw `NotImplementedException`.
- Không catch-all exception nếu global middleware đã xử lý.

## Security

- TenantId/UserId thiếu hoặc invalid phải fail rõ ràng — không fallback hardcoded.
- Startup phải fail-fast nếu thiếu config bắt buộc.
- Không đưa secrets vào repo.

## Anti-Patterns Cần Tránh

- Cross-service Infrastructure/repository injection.
- Fire-and-forget bằng `Task.Run` từ request handler.
- Rethrow sau khi set trạng thái lỗi khiến transaction rollback.
- Command nhiều DB operations nhưng không có transaction boundary.
- Tenant/user/security context thiếu nhưng fallback hardcoded.
- External payload/API response không null-check trước khi đọc property.
- Config thiếu nhưng service vẫn chạy với placeholder.

## Checklist Trước Khi Submit Backend Code

- [ ] Đúng approved plan và scope.
- [ ] Không có cross-service infrastructure injection.
- [ ] Tenant-owned data có tenant context và `tenant_id`.
- [ ] Clinic Admin không thể truy cập tenant khác.
- [ ] Handler không chứa business/data access quá mức.
- [ ] Command ghi nhiều DB operations có transaction boundary.
- [ ] External input/payload đã null-check.
- [ ] Validation error trả 4xx.
- [ ] API không expose stack trace ngoài Development.
- [ ] Không có `NotImplementedException` ở public route.
- [ ] Raw SQL parameterized.
- [ ] Log có correlation/request context, không log secret.
- [ ] Đã report lại file sửa, kiểm tra, blocker, bước tiếp theo.
