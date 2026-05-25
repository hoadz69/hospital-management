# Current Task - Project Coordination Dashboard

Ngay cap nhat: 2026-05-25

Dashboard tong ngan de resume. Chi tiet active:
- Backend/DevOps: `docs/current-task.backend.md`, `temp/plan.backend.md`
- Frontend: `docs/current-task.frontend.md`, `temp/plan.frontend.md`
- Progress UI/Figma tracked: `docs/project-progress.md`
- Cold archive: `docs/archive/**`, `temp/archive/**`

Khong doc archive trong task thuong ngay, tru khi owner yeu cau ro, active file tro toi section archive cu the, hoac can bang chung debug cu.

## Snapshot

| Lane | Trang thai ngan | Blocker chinh | Next |
|---|---|---|---|
| Backend/DevOps | Latest active backend state van theo `docs/current-task.backend.md`; provider/runtime slices lon da verified truoc do. | SMTP/setup URL, production auth/OIDC, custom-domain DNS/ACME, billing provider/webhook/PDF/email van la future provider/runtime scopes. | Khi co env/provider: SMTP runtime, auth/OIDC, ACME, billing providers; neu khong thi tiep tuc slice hep API/UI. |
| Frontend | Latest no-test override stack: Publish History diff/rollback local draft, Slider preview local draft, Brand action local draft, Builder action local draft, Domain state/slug local drafts. Prior Records attachment/e-Prescribe local drafts da verified truoc override. | Runtime publish/register/template-apply smoke can safe cleanup/rollback/delete path. Provider/API persistence con lai: EMR, attachment, notification, billing payment/refund, tenant settings, builder draft/version, Website CMS diff/rollback/order/autoplay/media typography. | Chon next narrow Clinic Admin/public-web UI/API slice; uu tien file area hep, khong provider side effect. |
| Docs/Workflow | Active docs re-compressed after token audit; runtime logs cleanup in progress. | None. | Giu active current/plan ngan; archive/log artifacts khong dua vao status mac dinh. |

## Verify Gan Nhat

- 2026-05-25 `FE-WCMS-PUBLISH-HISTORY-DIFF-ROLLBACK-DRAFT-LOCAL-01`: Implemented/no-test per owner override. Publish History `View diff`/`Rollback` open local drafts with version/time/actor/diff-row context; Website CMS diff/rollback API and atomic restore out of scope. GitNexus impact LOW for `selectHistoryAction`; FE/BE test/build skipped.
- 2026-05-25 `FE-WCMS-SLIDER-PREVIEW-DRAFT-LOCAL-01`: Implemented/no-test per owner override. Slider Editor previous/next open local preview navigation drafts; Website CMS order/autoplay persistence out of scope. GitNexus impact LOW for `selectSlide`; FE/BE test/build skipped.
- 2026-05-25 `FE-WCMS-BRAND-ACTION-DRAFT-LOCAL-01`: Implemented/no-test per owner override. Brand & Logo generic media/typography/preview actions open local drafts; Website CMS brand/media/typography API, upload provider, persistence out of scope. GitNexus impact LOW for `recordBrandAction`; FE/BE test/build skipped.
- 2026-05-25 `FE-BUILDER-ACTION-DRAFT-LOCAL-01`, `FE-DOMAIN-STATE-ACTION-DRAFT-LOCAL-01`, `FE-DOMAIN-SLUG-DRAFT-LOCAL-01`: Implemented/no-test per owner override.
- 2026-05-25 `FE-CAD-RECORDS-ATTACHMENT-PREVIEW-LOCAL-01`: Done/Verified before no-test override with frontend typecheck/build PASS and GitNexus detect LOW.

## Guardrail

- Khong push. Khong stage/commit tru khi owner yeu cau ro.
- Khong ghi secret, IP server that, connection string, token, SSH key vao repo/docs/log.
- Runtime smoke phai load `deploy.local.ps1` trong cung PowerShell session.
- Tenant-owned data require tenant context; Clinic Admin only within tenant.

## Archive Index

- Backend history: `docs/archive/backend-history-2026-05.md`
- Frontend history: `docs/archive/frontend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
- Frontend plan history: `temp/archive/plan.frontend.history.md`
