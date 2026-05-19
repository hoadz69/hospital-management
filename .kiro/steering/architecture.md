---
inclusion: manual
---

# Architecture — Clinic SaaS Multi Tenant

Đọc file này khi cần context architecture đầy đủ, đổi hướng kỹ thuật, hoặc task cross-service.

## Product Overview

Clinic SaaS là nền tảng multi-tenant, không phải website phòng khám đơn lẻ.

**3 bề mặt chính:**

1. **Owner Super Admin** — Chủ platform. Quản lý tenants/plans/modules/domains/templates/billing/monitoring. Cross-tenant scope.
2. **Clinic Admin** — Admin riêng từng clinic tenant. Quản lý website settings, brand, sliders, services, doctors, appointments, customers, payments, reports. Tenant-scoped.
3. **Public Website** — Website public cho từng phòng khám. Render động theo tenant domain/subdomain.

## Figma Sources

- UI Design: `https://www.figma.com/design/1nbJ5XkrlDgQ3BmzpXzhCC`
- Architecture Source of Truth: `https://www.figma.com/board/zVIS2cgoNqwC21lZbpApjp/`
- Technical Architecture: `https://www.figma.com/board/j4vDRWSIRSckcAYvXHocMc/`

## Backend Services

```txt
identity-service      → Auth, JWT, user management
tenant-service        → Tenant lifecycle, plan, module, domain (Dapper + Npgsql)
website-cms-service   → CMS content, page JSON, template config (MongoDB)
template-service      → Template library
domain-service        → Domain verification, SSL
booking-service       → Appointment booking
catalog-service       → Services/doctors catalog
customer-service      → Customer management
billing-service       → Billing, invoices
report-service        → Reports, analytics
notification-service  → Email/SMS/Zalo
realtime-gateway      → SignalR/WebSocket
api-gateway           → API Gateway/BFF
```

## Data Strategy

| Store | Dùng cho |
|-------|---------|
| PostgreSQL | Relational/transactional data (tenants, users, bookings, billing) |
| MongoDB | CMS content, page JSON, template config, layout data |
| Redis | Cache, tenant config, domain mapping, rate limit, temporary locks |
| Kafka/Event Bus | Async domain events khi cần scale |

## Shared Projects

```txt
backend/shared/
  building-blocks/    → ClinicSaaS.BuildingBlocks
  contracts/          → ClinicSaaS.Contracts
  observability/      → ClinicSaaS.Observability
```

## Security Invariants

- Multi-tenant là bắt buộc — không có single-tenant fallback.
- Tenant-owned data phải có `tenant_id` và tenant context hợp lệ.
- Clinic Admin chỉ thao tác trong tenant của họ.
- Owner Super Admin là role cross-tenant duy nhất.
- Public Website resolve tenant qua domain/subdomain.
- Thiếu tenant context → fail rõ ràng, không fallback hardcoded.
- PostgreSQL không publish port 5432 ra public.

## Frontend Apps

```txt
frontend/apps/
  public-web/     → Public Website (tenant-aware)
  clinic-admin/   → Clinic Admin dashboard
  owner-admin/    → Owner Super Admin dashboard

frontend/packages/
  ui/             → Shared UI components
  design-tokens/  → Design tokens
```

## V3 UI Baseline (Active)

- Page V3: `65:2` — 76 frames, active source of truth Phase 4+.
- Token: clinical-blue `#1E5BD6`, mint `#14B8A6`, peach `#FFB7A0`.
- V1 (page `0:1`) và V2 (page `36:2`): historical, không sửa.

## Docs Architecture

- `docs/architecture/overview.md` — overview chi tiết
- `docs/architecture/service-boundaries.md` — service boundaries
- `docs/architecture/tenant-isolation.md` — tenant isolation patterns
- `docs/roadmap/clinic-saas-roadmap.md` — roadmap và phase status
