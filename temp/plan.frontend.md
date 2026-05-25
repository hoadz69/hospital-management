# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-25

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01 — Implemented/no-test per owner override.**

Goal:
- Clinic Admin Publish History `View diff`/`Rollback` thao tac duoc bang local draft thay vi chi ghi status handoff.

Scope:
- Frontend clinic-admin only: `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`.
- Khong them Website CMS diff API, rollback API, atomic restore, backend call, Figma change, hoac browser/API smoke.

Files touched in latest frontend stack:
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/RecordsPage.vue`
- `frontend/apps/clinic-admin/src/components/recordsApsoModel.ts`
- `frontend/apps/clinic-admin/src/type-tests/recordsApsoModel.type-test.ts`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Acceptance criteria:
- `View diff`/`Rollback` tao local draft co action, version, published time, actor, diff-row count.
- Status/panel noi ro Website CMS diff/rollback API va atomic restore van la backend scope sau.
- Existing publish-history load va export CSV khong doi; export clear local diff/rollback draft.
- No backend/provider side effect.

Verify:
```txt
GitNexus impact LOW for selectHistoryAction; affected processes 0.
FE/BE test/build skipped by owner instruction on 2026-05-25.
```

Current stopping point:
- Source implemented. FE/BE test/build intentionally skipped per owner no-test override.
- Active docs were re-compressed again per `temp/codex-token-workflow-audit.md` because `temp/plan.frontend.md`, `docs/current-task.frontend.md`, and `docs/current-task.md` had grown back into append-heavy files.

## Recent No-Test Stack

| Slice | State | Files |
|---|---|---|
| `FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01` | Implemented/no-test | `PublishHistoryPage.vue` |
| `FE-WCMS-SLIDER-PREVIEW-DRAFT-LOCAL-01` | Implemented/no-test | `SliderEditorPage.vue` |
| `FE-WCMS-BRAND-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `BrandLogoSettingsPage.vue` |
| `FE-BUILDER-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `WebsiteBuilderShellPage.vue` |
| `FE-DOMAIN-STATE-ACTION-DRAFT-LOCAL-01` | Implemented/no-test | `DomainSettingsPage.vue` |
| `FE-DOMAIN-SLUG-DRAFT-LOCAL-01` | Implemented/no-test | `DomainSettingsPage.vue` |
| `FE-CAD-RECORDS-ATTACHMENT-PREVIEW-LOCAL-01` | Done/verified before override | Records APSO model/page/type-test |
| `FE-CAD-RECORDS-EPRESCRIBE-LOCAL-01` | Done/verified | Records APSO model/page/type-test |

## Implementation Rules

- Owner override: continue coding without FE/BE test/build unless owner explicitly asks again.
- Still run lightweight guards when useful: GitNexus impact before symbol edits; `git diff --check` before report/cleanup.
- Do not add backend calls/provider side effects for local-draft slices.
- Do not stage/commit/push unless owner asks.
- Do not stage logs, screenshots, generated artifacts, or `temp/runtime-logs/**`.

## Next Decision

Pick the next low-blast-radius UI/API cleanup from current source, preferably one file:
- Clinic Admin `BillingPage.vue` invoice/payment local status cleanup if still status-only.
- Clinic Admin `NotificationPreferencesPage.vue` local preference/probe actions if still status-only.
- Clinic Admin `SystemSettingsPage.vue` remaining handoff/status-only sections if they can become local drafts without backend calls.
- Public-web narrow local action slice if Clinic Admin placeholders are exhausted.

## Blockers / Caveats

- Runtime publish/register/template-apply smoke should wait for safe cleanup/rollback/delete routes.
- Provider/backend future scopes remain: SMTP invite delivery, production auth/OIDC, ACME/DNS, billing provider/webhook/PDF/email, Website CMS diff/rollback/order/autoplay/media/typography, builder draft/version/publish worker/audit.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
