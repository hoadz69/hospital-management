# Current Task Frontend - Active Dashboard

Ngay cap nhat: 2026-05-25

File nay chi giu trang thai frontend hien tai de resume nhanh. Chi tiet active plan nam trong `temp/plan.frontend.md`. History cu nam trong `docs/archive/frontend-history-2026-05.md` va `temp/archive/plan.frontend.history.md`.

## Active State

- **FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Publish History `View diff`/`Rollback` now open a local draft with action/version/published time/actor/diff-row context; Website CMS diff/rollback API and atomic restore remain out of scope.
- **FE-WCMS-SLIDER-PREVIEW-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Slider Editor previous/next preview actions now open a local preview navigation draft with direction/slide/order context; Website CMS order/autoplay persistence remains out of scope.
- **FE-WCMS-BRAND-ACTION-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Brand & Logo generic media/typography/preview actions now open a local brand action draft with surface/brand/clinic context; Website CMS brand/media/typography API, upload provider, and persistence remain out of scope.
- **FE-BUILDER-ACTION-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Website Builder generic actions open local builder action drafts with section/tab/breakpoint context; builder draft/version API, publish worker, and audit persistence remain out of scope.
- **FE-DOMAIN-STATE-ACTION-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Domain Settings state-machine action buttons open local action drafts; DNS provider, ACME, edge reload, and audit persistence remain out of scope.
- **FE-DOMAIN-SLUG-DRAFT-LOCAL-01**: Implemented/no-test per owner override. Domain Settings `Rename slug` opens a local slug draft with current/proposed slug; tenant domain rename API, DNS rewrite, and SSL reissue remain out of scope.
- **FE-CAD-RECORDS-ATTACHMENT-PREVIEW-LOCAL-01**: Done/Verified source/typecheck/build before owner no-test override. Records APSO attachments open a local preview draft; file download API, audit trail, and attachment persistence remain out of scope.
- **FE-CAD-RECORDS-EPRESCRIBE-LOCAL-01**: Done/Verified source/typecheck/build. Records APSO `e-Prescribe` creates a local prescription draft; EMR/e-prescribe API, audit trail, and persistence remain out of scope.

## Verify Snapshot

```txt
FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01: GitNexus impact LOW for selectHistoryAction; FE/BE test/build skipped by owner instruction.
FE-WCMS-SLIDER-PREVIEW-DRAFT-LOCAL-01: GitNexus impact LOW for selectSlide; FE/BE test/build skipped by owner instruction.
FE-WCMS-BRAND-ACTION-DRAFT-LOCAL-01: GitNexus impact LOW for recordBrandAction; FE/BE test/build skipped by owner instruction.
FE-BUILDER/DOMAIN local-action slices: implemented/no-test per owner override.
FE-CAD-RECORDS-ATTACHMENT-PREVIEW-LOCAL-01: previous full frontend typecheck/build PASS before no-test override.
```

## Blockers / Caveats

- Runtime publish/register/template-apply smoke skipped until safe cleanup/rollback/delete path exists.
- Provider/API persistence future scopes: Website CMS diff/rollback/order/autoplay/media/typography, builder draft/version/publish worker/audit, DNS/ACME/edge/audit, tenant domain rename/DNS rewrite/SSL reissue, EMR/e-prescribe/audit/attachments, notification delivery/provider, billing payment/refund, tenant settings.
- No push. No stage/commit unless owner asks.

## Next

1. Continue next narrow Clinic Admin/public-web UI/API slice with low blast radius.
2. Prefer file-local actions that remove status-only placeholders without adding provider/runtime side effects.
3. If provider env appears later, switch to SMTP/auth/OIDC/ACME/billing provider runtime slices through backend plan.

## Archive Index

- Frontend detailed history: `docs/archive/frontend-history-2026-05.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
