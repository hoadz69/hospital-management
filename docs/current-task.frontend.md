# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-05-19

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`; khong doc archive mac dinh.

## Active State

- **FE-PUB-04 Public-web server-test resolver smoke**: Done/Verified 2026-05-19. Public-web real mode fallback-disabled was smoked against server-test API Gateway after BE-DOM-ROLLOUT-01. `/`, `/services`, `/booking` all showed `API-backed`; network proved resolver `200`, Website CMS `200`, Catalog services/staff `200` using the resolved tenant GUID.
- **FE-PUB-03 Public tenant resolver wiring**: Done/Verified 2026-05-19. Public-web real mode resolves tenant via `GET /api/public/tenants/resolve?domain=...` when no env tenant override is present, then uses the resolved tenant id for Website CMS, Catalog/Staff, and Booking clients. Env tenant override and mock fallback remain available.
- **FE-PUB-02 Public Booking submit real API**: Done/Verified 2026-05-19. Public-web `/booking` real mode fallback-disabled loads Catalog service/staff via API, submits `POST /api/tenants/{tenantId}/appointments/` through gateway, and success panel confirms Booking API created the appointment.
- **FE-PUB-01 Public Web dynamic read-only handoff**: Done/Verified 2026-05-19. Public-web `/`, `/services`, `/booking` load Website CMS + Catalog/Staff read APIs through app client, show `API-backed` in real mode, and show API-backed empty states when generated smoke tenant has no catalog rows.
- **FE-CBC-02 Catalog service create/update handoff**: Done/Verified 2026-05-19. BE ports da bat truoc qua SSH tunnel tu `deploy.local.ps1`; `/services` real FE smoke fallback-disabled PASS qua Vite dev proxy -> gateway `5018`: UI `API-backed`, create/update/reload read-back PASS.
- **FE-PAT-01 Patients real API handoff**: Done/Verified 2026-05-19. `/patients` real FE smoke fallback-disabled PASS qua Vite dev proxy -> gateway `5018`: UI `API-backed`, GET patients `200`, empty state API-backed PASS.
- **FE-CBC-01 Catalog/Booking real API handoff**: Done/Verified qua gateway server test lich su cho `/services`, `/staff`, `/appointments`.
- **FE-WA-13 Website Settings real smoke**: PASS lich su qua backend Website CMS runtime; `/website` render `API-backed`, khong render `Mock fallback`.
- **Clinic Admin mock-first modules**: Services/Staff, Appointments, Patients, Reports, Billing Done/Verified.
- **Public Web router + booking mock-first**: Done/Verified; commit range review fixes Done.
- **Owner Admin Domain/Website/Admin slices**: Domain DNS/SSL, API context hardening, lifecycle confirm, audit drawer mock-first co history trong archive.

## Verify Snapshot

- Branch verify 2026-05-19 after commit split: `cd frontend && npm run typecheck` PASS across clinic-admin/owner-admin/public-web; `cd frontend && npm run build` PASS across all three apps. Worktree stayed clean after build.
- Latest FE-PUB-04: BE ports enabled from `deploy.local.ps1`; preflight ports PASS including Domain Service `5020`. Local `5018` was occupied by a stale/pre-existing process that returned resolver `500`, while remote server-test gateway `5005` returned resolver `200`; smoke used an explicit SSH tunnel `5518 -> server-test gateway 5005` to avoid touching the unknown local process. Direct resolver via `5518` PASS `200` tenant match. Playwright public-web real mode fallback-disabled with `VITE_DEV_PROXY_TARGET=http://127.0.0.1:5518`, no tenant env override, and `VITE_PUBLIC_TENANT_DOMAIN=<GUID>.clinicos.local`: `/`, `/services`, `/booking` showed `API-backed`; network showed resolver `200`, Website CMS settings/sliders `200`, Catalog services/staff `200` with resolved tenant GUID. `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS. Temp Vite/tunnels/logs/Playwright artifacts cleaned.
- Latest FE-PUB-03: GitNexus impact `createPublicWebsiteClient` UNKNOWN/not indexed, fallback `rg`/file read. RED typecheck failed for missing `resolvePublicTenantId` and `tenantDomain`; GREEN public-web typecheck PASS. `git diff --check` PASS; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS. Runtime smoke used local Domain Service `5520`, local API Gateway `5518`, public-web Vite `5173`, direct SSH tunnels for service ports `5010/5030/5031/5032`; `/`, `/services`, `/booking` real mode fallback-disabled showed `API-backed`; network on `/booking` showed resolver `200` then Catalog services/staff `200` with resolved tenant GUID. Temporary processes/tunnels stopped.
- Latest FE-PUB-02: GitNexus impact `createClinicOperationsApiClient` LOW, `submitBooking` LOW; `createPublicWebsiteClient` not indexed so checked by `rg`/file read. `git diff --check` PASS; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS. BE ports enabled via `deploy.local.ps1`, gateway local `5018` tunneled to server gateway port, direct Booking API create/get/list PASS, Playwright `/booking` real mode fallback-disabled submit PASS and showed `API-backed`.
- Latest FE-CBC-02: `cd frontend && git diff --check` PASS; `npm run typecheck` PASS; `npm run build` PASS; `/services` real FE smoke fallback-disabled PASS create/update/reload read-back via `VITE_DEV_PROXY_TARGET=http://127.0.0.1:5018`.
- Latest FE-PAT-01: `cd frontend && git diff --check` PASS; `npm run typecheck` PASS; `npm run build` PASS; `/patients` real FE smoke fallback-disabled PASS with GET `200` via `VITE_DEV_PROXY_TARGET=http://127.0.0.1:5018`.
- Re-smoke 2026-05-19: BE ports 5018/5006/5010/5030/5031/5032 enabled before client smoke; direct+gateway route checks PASS `200`; Clinic Admin Vite proxy `/api` -> gateway `5018`; `/services` GET `200`, `/patients` GET `200`, UI `API-backed`.
- FE-PUB-01 latest: GitNexus impact LOW; `git diff --check` PASS; `cd frontend && npm run typecheck` PASS; `cd frontend && npm run build` PASS; BE ports enabled first; gateway Website CMS settings GET `200`, Catalog services GET `200`; Playwright `/`, `/services`, `/booking` real mode fallback-disabled all showed `API-backed`.
- Historical FE-WA-13 real smoke: `/website` real mode PASS via SSH tunnel + local CORS proxy.
- Docs token cleanup verify da chay trong scope 5 active files: PASS, chi co LF/CRLF warnings tren Windows.

## Blockers / Caveats

- FE-PUB-03 runtime smoke itself used local gateway, but follow-up BE-DOM-ROLLOUT-01 has now deployed Domain Service + API Gateway resolver on server-test and gateway resolver smoke PASS happy `200`, missing `400`, unknown `404`.
- `/services` real smoke inserted/updated one dev smoke service row; tenant id/service id not logged.
- `/patients` real smoke used a generated dev tenant GUID and did not insert data.
- FE-PUB-01 real smoke used generated tenant GUID because deploy env tenant was absent/placeholder; Catalog returned empty list, so public-web showed API-backed empty states.
- FE-PUB-02 real smoke seeded one dev catalog service, one dev staff member, and booking appointments for a generated smoke tenant; tenant id/record ids are not logged in docs.
- Browser direct call to `localhost:5018` is blocked by CORS; Clinic Admin dev smoke now uses Vite same-origin proxy instead of standalone CORS proxy artifact.
- Local port `5018` may be occupied by a stale/pre-existing process; if server-test gateway resolver smoke returns unexpected result on `5018`, use a fresh explicit tunnel such as `5518 -> server-test gateway 5005` and set `VITE_DEV_PROXY_TARGET` accordingly.
- After smoke, temporary Vite/SSH tunnel processes and Playwright artifacts from Codex were cleaned; unrelated `.kiro/`, `tools/`, prompt file left untouched.
- Do not use mock fallback to mark E2E real Done.

## Next

1. No active FE slice selected after FE-PUB-04.
2. If staying frontend, define a new narrow slice with scope/files/acceptance/verify before code, likely public staff/detail pages or booking UX polish.
3. If continuing backend Phase 5, switch to Domain Service real domain registry persistence.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
