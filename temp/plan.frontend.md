# Ke Hoach Frontend - Living Active Plan

Ngay cap nhat: 2026-05-20

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.frontend.history.md`; dashboard lane: `docs/current-task.frontend.md`.

## Current Active Slice

**FE-PUB-08 - Public Service Detail V3.** Done/Verified 2026-05-20.

Goal:
- Implement public-web service detail route from Figma `106:179` without opening a new backend contract.
- Reuse existing `publicWebsiteClient.listServices()` and `listStaff()` data; keep detail slug UI derived client-side until backend exposes a dedicated slug/detail API.
- Keep booking as the only mutation path by linking detail CTA to `/booking?service={id}`.

Implemented scope:
- Added `serviceDetailRoutePath = "/services/:slug"` and `ServiceDetailPage.vue`.
- Added `publicServiceDetailModel.ts` for slug matching, service detail sections, pricing rows, doctor-count label, visual image selection, and related service cards.
- Added slug support to `publicServicesV3Model.ts` and changed `/services` card links from booking preselect to service detail.
- Added `publicServiceDetailRoute.type-test.ts` as RED/GREEN compile guard for route/model shape.

Out of scope:
- No backend service detail endpoint, slug lookup API, public search, insurance/availability filters, doctor assignment mutation, or persistence change.
- No real resolver/API smoke because existing API client wiring was unchanged; previous API-backed public services/booking smoke remains runtime evidence.

Acceptance criteria:
- Figma `106:179` layout structure is represented: topbar, breadcrumb, hero image, metadata cards, sticky booking CTA, side nav, content sections, pricing rows, and related services.
- `/services` links to `/services/{slug}` and detail CTA links to `/booking?service={id}`.
- Missing/unknown slug surfaces a clear not-found state instead of mock success.
- Touched files contain no raw hex/rgba or production handoff text.
- Public-web typecheck, full frontend typecheck/build, and desktop/mobile route smoke pass.

Verify snapshot:
```txt
GitNexus status up-to-date.
GitNexus impact: createPublicWebsiteClient LOW; servicesRoutePath/ServicesPage/toPublicServiceCard/filterPublicServiceCards UNKNOWN/not indexed, fallback file scope used.
RED: npm --workspace @clinic-saas/public-web run typecheck failed on missing publicServiceDetailModel and serviceDetailRoutePath.
GREEN: npm --workspace @clinic-saas/public-web run typecheck PASS.
Touched-file raw hex/rgba/handoff scan PASS no matches.
Scoped git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Playwright mock smoke Vite 5174 PASS: /services desktop 1440 has 3 cards and first detail link /services/kham-tong-quat; /services/kham-tong-quat desktop 1440 and mobile 390 render title, loaded image, booking CTA /booking?service=svc-001, related services, no horizontal overflow.
Temporary Vite/log/screenshot artifacts cleaned; local Vite 5174 stopped.
gitnexus detect-changes --scope all risk CRITICAL because full dirty worktree spans existing backend/frontend/docs slices.
```

Current stopping point:
- FE-PUB-08 is complete. Next public-web candidate is homepage/contact V3, or public search once a Figma/source frame exists.
- Backend/domain caveat remains: generated default-domain public resolver can still return `403` while domain is `Pending`.

Latest completed slice:

**FE-FIGMA-V3-SYNC-01 - Clinic Admin V3 Figma sync + Website Builder cluster.** Active 2026-05-20.

Goal:
- Đồng bộ Clinic Admin frontend theo Figma V3, lấy page `UI Redesign V3 - 2026-05-10` (`65:2`) làm source-of-truth thay cho các frame legacy trong page `Clinic Website UI Kit`.
- Ưu tiên Website Builder cluster vì code hiện tại `/website` là bản Website CMS tổng hợp cũ, không khớp V3 `Brand & Logo`, `Slider`, `Template`, `Domain`.
- Nếu Figma có lỗi tổ chức canvas/layout rõ ràng thì sửa trực tiếp trong Figma; không sửa nội dung nghiệp vụ khi chưa audit từng frame.

Figma audit 2026-05-19:
- File key: `1nbJ5XkrlDgQ3BmzpXzhCC`.
- Có 4 page trong file. Source canonical cho sync này là `UI Redesign V3 - 2026-05-10`; page `Clinic Website UI Kit` là legacy/historical.
- V3 page có 77 top-level frame. Trước cleanup có 14 cặp top-level frame overlap trên canvas, gồm `V3 - Clinic Admin Website Builder` đè `V3 - Clinic Admin Builder · Publish dialog` 250px và nhiều public frames chồng ngang.
- Đã dùng Figma Plugin API sắp lại 77 top-level frame thành lane không chồng: overview, public, booking, clinic-admin, owner-admin, design-system, handoff, other.
- Verify Figma sau cleanup: `overlapCount: 0` cho top-level frames trên page V3.

Clinic Admin V3 frame map:

| Area | Figma frame | Frontend status |
|---|---|---|
| Website Builder shell | `83:2` V3 - Clinic Admin Website Builder | Implemented UI-only at `/website/builder` with alias `/builder` |
| Website Builder handoff annotation | `84:40` | Audited; keyboard Move up/down alternative implemented UI-local in `/website/builder`; remaining motion/conflict/persistence notes are handoff |
| Menu/Content Builder | `121:167` | Implemented UI-only at `/website/menu-content` |
| Publish History | `121:340` | Implemented UI-only at `/website/publish-history` |
| Publish dialog | `84:2` | Implemented UI-only on `/website/brand-logo` |
| Conflict state | `84:28` | Implemented UI-only on `/website/brand-logo` |
| Brand & Logo | `113:2` | First slice implemented at `/website/brand-logo` |
| Slider editor | `113:157` | Implemented at `/website/sliders` |
| Template library | `116:2` | Implemented at `/website/templates` |
| Template apply dialog | `116:207` | Implemented as UI-only dialog from Template Library Apply |
| Domain settings | `117:2` | Implemented at `/website/domains` |
| DNS verify state | `117:176` | Implemented inside `/website/domains` |
| Services pricing | `119:2` | Implemented at `/services` |
| Dashboard | `121:2` | Implemented at `/dashboard` |
| Appointments | `121:433`, `122:2` | Implemented at `/appointments` |
| Patients | `122:81`, `122:279`, `189:2` | Implemented at `/patients` |
| Doctors/Staff | `122:377`, `123:2` | Implemented at `/staff`; Figma label Doctors |
| Records | `123:171` | Implemented at `/records` |
| Payments | `123:251` | Implemented at `/billing`; Figma label Payments |
| Reports | `123:398` | Implemented at `/reports` |
| Notifications | `123:490` | Implemented at `/notifications` |
| Settings | `123:594` | Implemented at `/settings` |

Current source findings:
- `frontend/apps/clinic-admin/src/router/index.ts` now maps `/website/builder` to `WebsiteBuilderShellPage.vue`, aliases `/builder`, keeps `/website` redirecting to `/website/brand-logo`, and exports Website Builder route constants. Production route meta titles no longer render `(wireframe)` handoff suffixes. `WebsiteSettingsPage.vue` is retained at `/website/settings-legacy` as temporary reference.
- `frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue` now uses V3-style 240px sidebar/topbar and sends Website Builder nav to `/website/builder`. Brand & Logo, Sliders, Templates, and Domains are enabled.
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue` implements Figma `83:2` shell: builder topbar, breakpoint switcher with preview width changes, 120ms transform-only canvas zoom, collapsible section/property panels, section list with Figma-aligned kebab `⋮` action menu, keyboard Move up/down alternative from annotation `84:40`, canvas preview with `role=document`, property tabs/fields including Brand color swatches backed by V3 CSS variables, autosave footer with `aria-live=polite`, conflict chip, local topbar/add-section/tenant/preview/inspector handoff status, local section reorder status, and local `ConflictRefreshBanner` audit notes. `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts` owns static shell data, conflict handoff state, tab-specific inspector fields without raw hex color literals, and local section reorder helper until builder draft/autosave/section drag persistence/SignalR contracts exist.
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderMenuContentPage.vue` implements Figma `121:167` Menu/Content Builder with pages rail, navigation tree, nested level-2 rows, UI-local page selection/add-page handoff status, and UI-local 3-state visibility controls with `aria-live` autosave note. `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue` implements Figma `121:340` Publish History with version snapshot rows plus UI-local `View diff`, `Rollback`, and `Export log` handoff actions, side-by-side diff preview, retention note, and `aria-live` status. `frontend/apps/clinic-admin/src/components/websiteBuilderContentModel.ts` owns static content/history rows, diff preview rows, visibility count helpers, and UI-only visibility/action state helpers until Website CMS nav autosave/version snapshot/diff/export/rollback contracts exist.
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue` implements the first V3 Brand & Logo screen from Figma `113:2`; its conflict banner `Refresh`/`Override` buttons and asset/color/font/preview controls now write local `aria-live` audit/handoff notes only and do not call Website CMS conflict/brand/media/typography APIs. Fallback brand color swatches use semantic V3 CSS variables and show token names while preserving real API-provided color strings when present.
- `frontend/apps/clinic-admin/src/components/WebsiteBuilderPublishDialog.vue` implements V3 Website Builder publish confirm dialog `84:2`; `frontend/apps/clinic-admin/src/components/websiteBuilderPublishModel.ts` owns static publish/conflict state from `84:2`/`84:28`.
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue` implements V3 Slider Editor Standalone from Figma `113:157`, reads the existing Website CMS slider list, navigates preview slides locally, and surfaces UI-only handoff status for unwired slider create/media actions.
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue` implements V3 Template Library from Figma `116:2` with local filter/search/tab UI, explicit empty/status states for unwired Custom/My template contracts, and no fake persistence for Apply.
- `frontend/apps/clinic-admin/src/components/TemplateApplyModesDialog.vue` implements V3 Template Apply Modes Dialog from Figma `116:207` with 3-mode apply selection, diff preview, and no fake persistence.
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue` implements V3 Domain Settings `117:2` and DNS Verify State `117:176` at `/website/domains` with static UI data, local action handoff status, clipboard copy for DNS records, and no fake DNS/provider persistence.
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue` implements V3 Services & Pricing Editor `119:2` at `/services` with grouped services, editor form, doctor chips, online-booking status toggle, and public preview.
- `frontend/apps/clinic-admin/src/components/servicesPricingEditorModel.ts` owns Services/Pricing grouping, initial selection, draft mapping, and doctor chip formatting for the page/type guard.
- `frontend/apps/clinic-admin/src/pages/DashboardPage.vue` implements V3 Dashboard Overview wireframe `121:2` at `/dashboard` with KPI cards, appointment timeline, recent patients, quick actions, and UI-local quick-action handoff status.
- `frontend/apps/clinic-admin/src/components/dashboardOverviewModel.ts` owns static Dashboard wireframe rows until a real dashboard aggregate/realtime contract exists.
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue` implements V3 Appointments Calendar `121:433` and Appointment Detail Drawer `122:2` at `/appointments` with Week calendar, filters, legend, status transition drawer, and Day/Month handoff status until their range/layout contracts exist.
- `frontend/apps/clinic-admin/src/components/appointmentCalendarModel.ts` owns calendar row building, filter mapping, status legend/detail drawer sections, and action state machine derived from the current appointment contract.
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue` implements V3 Patients List/Detail/API Handoff frames `122:81`/`122:279`/`189:2` at `/patients` with search/filter, masked phone table, detail tabs/history, PII guard copy, and a UI-local create CTA handoff status.
- `frontend/apps/clinic-admin/src/components/patientDirectoryModel.ts` owns Patient table rows, PII phone masking, tag derivation, filters, and detail timeline derived from the current read/list contract.
- `frontend/apps/clinic-admin/src/pages/RecordsPage.vue` implements V3 Records APSO frame `123:171` at `/records` with visit context, Assessment/Plan scan-first cards, e-Prescribe action surface, attachments, collapsed S/O cards, and UI-local action handoff status for unwired EMR/e-prescribe/detail APIs.
- `frontend/apps/clinic-admin/src/components/recordsApsoModel.ts` owns static Records APSO visit/section/attachment data until EMR/e-prescribe/attachment/audit contracts exist.
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue` implements V3 Doctors List and Doctor Schedule Grid frames `122:377`/`123:2` at `/staff` with doctor card grid, selected doctor weekly schedule grid, One-off handoff status until availability exception contract exists, conflict/holiday state, and local `aria-live` status for unwired Add doctor / Save schedule actions.
- `frontend/apps/clinic-admin/src/components/doctorDirectoryModel.ts` owns Staff list to doctor card mapping, initial doctor selection, and schedule grid rows derived from the current read/list contract.
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue` implements V3 Payments & Invoices frame `123:251` at `/billing` with Invoices/Payments tabs, revenue chart range toggle, invoice table, refund/overdue statuses, and View/Export PDF actions that record local `aria-live` handoff status only.
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts` owns static Payments wireframe rows and chart bars until a real billing/refund/export/insurance reconciliation client contract exists.
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue` implements V3 Reports Analytics frame `123:398` at `/reports` with analytics tabs, date range presets, KPI cards, Export CSV action that records local `aria-live` handoff status only, and chart placeholders.
- `frontend/apps/clinic-admin/src/components/reportsAnalyticsModel.ts` owns static Reports wireframe tabs/ranges/KPI/chart placeholders until reporting DB/nightly aggregate/export contracts exist.
- `frontend/apps/clinic-admin/src/pages/NotificationsPage.vue` implements V3 Notifications frame `123:490` at `/notifications` with inbox rows, unread/all/type filters, and Mark all read surface that records local `aria-live` handoff status only.
- `frontend/apps/clinic-admin/src/components/notificationsInboxModel.ts` owns static Notifications rows/filter counts and filters unread rows locally until notification-service/realtime/channel-routing/mark-read contracts exist.
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue` implements V3 System Settings wireframe `123:594` at `/settings` with settings section rail, Clinic info fields, Working hours weekly rows, local section selection, and UI-only edit handoff status.
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts` owns static Settings wireframe sections/fields/working-hours rows until tenant settings edit contracts exist.
- Website CMS contract currently has `logoUrl`, `faviconUrl`, `brandColors`, `seoMeta`, `customDomain`; Figma Brand & Logo additionally shows dark logo, OG image, secondary color, typography controls. Unsupported fields must be local draft/display only until backend contract is extended.
- V3 token values are exposed through semantic CSS variables (`--color-brand-primary`, `--color-brand-accent`, `--color-brand-secondary`); active V3 Clinic Admin screens and mock Website settings should prefer these variables over raw hex fallbacks. Legacy `/website/settings-legacy` still contains old hex CSS and is intentionally excluded from V3 Done.

Current Active Slice scope:
- This pass updated Figma canvas organization, docs/plan, Website Builder code slices, and Clinic Admin Services/Pricing/Dashboard/Appointments/Patients/Records/Doctors/Payments/Reports/Notifications/Settings plus Website Builder publish/conflict frames `84:2`/`84:28`.
- Completed:
  1. Route/layout: added Website Builder route constants and mapped `/website` to `/website/brand-logo`.
  2. Screen: created `BrandLogoSettingsPage.vue` from Figma `113:2`.
  3. Shell: updated Clinic Admin layout toward the V3 sidebar/topbar.
  4. Data: preserved Website CMS real/mock loading for supported settings and changed mock brand colors to V3 defaults.
  5. Route/page: added `/website/sliders` and `SliderEditorPage.vue` from Figma `113:157`, using existing slider read data and no fake write persistence.
  6. Route/page: added `/website/templates` and `TemplateLibraryPage.vue` from Figma `116:2`; Templates nav is enabled, filters/search are local UI state, and Apply persistence/dialog is left for `116:207`.
  7. Dialog: added `TemplateApplyModesDialog.vue` and model contract from Figma `116:207`; Template Library Apply opens dialog, default mode is Style Only, confirm closes with an explicit non-persisted status.
  8. Route/page: added `/website/domains` and `DomainSettingsPage.vue` from Figma `117:2` + `117:176`; Domains nav is enabled, DNS/domain data is static UI until real domain management client contract is wired.
  9. Page/model: restyled `/services` into V3 Services & Pricing Editor from Figma `119:2`; added `servicesPricingEditorModel.ts`; current service create/update contract is preserved, doctor assignments are read-only, and online booking maps to current `status`.
  10. Page/model: restyled `/dashboard` into V3 Dashboard Overview wireframe from Figma `121:2`; added `dashboardOverviewModel.ts`; Figma `ANNOTATION` is documented but not rendered in production UI.
  11. Page/model: restyled `/appointments` into V3 Appointments Calendar + Detail Drawer from Figma `121:433`/`122:2`; added `appointmentCalendarModel.ts`; current appointment list/status-update contract is preserved, and drag/reschedule/insurance/fee/birth-year are not faked.
  12. Page/model: restyled `/patients` into V3 Patients List + Detail Tabs + API handoff states from Figma `122:81`/`122:279`/`189:2`; added `patientDirectoryModel.ts`; current read/list contract is preserved, and create/edit/full PII audit persistence is not faked.
  13. Page/model: added `/records` and restyled it into V3 Records APSO from Figma `123:171`; added `recordsApsoModel.ts`; no EMR/e-prescribe/attachment/audit persistence is faked.
  14. Page/model: restyled `/staff` into V3 Doctors List + Doctor Schedule Grid from Figma `122:377`/`123:2`; added `doctorDirectoryModel.ts`; current staff read/list contract is preserved, and invite/create/save/drag schedule persistence is not faked.
  15. Page/model: restyled `/billing` into V3 Payments & Invoices from Figma `123:251`; added `paymentInvoicesModel.ts`; no billing/refund/export/insurance persistence is faked.
  16. Page/model: restyled `/reports` into V3 Reports Analytics from Figma `123:398`; added `reportsAnalyticsModel.ts`; no reporting DB/nightly aggregate/export persistence is faked.
  17. Page/model: added `/notifications` as V3 Notifications inbox from Figma `123:490`; added `notificationsInboxModel.ts`; no notification-service/realtime/channel-routing/mark-read persistence is faked.
  18. Page/model: added `/settings` as V3 System Settings from Figma `123:594`; added `systemSettingsModel.ts`; no tenant settings edit/working-hours/holiday/integration/security persistence is faked.
  19. Dialog/banner: added Website Builder publish confirm dialog `84:2` and conflict banner `84:28` on `/website/brand-logo`; added `websiteBuilderPublishModel.ts` and `WebsiteBuilderPublishDialog.vue`; `Refresh`/`Override` write local audit notes only; no Website CMS publish API or real conflict resolution is faked.
  20. Shell/page/model: added `WebsiteBuilderShellPage.vue` and `websiteBuilderShellModel.ts` from Figma `83:2`; `/website/builder` and alias `/builder` render the dedicated Website Builder shell; `Website Builder` nav now targets the shell. Follow-up shell audit added an amber conflict 409 banner with `Refresh`/`Override` local audit notes from Figma `83:2` handoff + annotation `84:40`; builder draft API, autosave persistence, undo/redo persistence, iframe data, and SignalR conflict handling are not faked.
  21. Page/model: added `/website/menu-content` from Figma `121:167` with page rail, navigation tree, nested specialty rows, visibility counts/tags, and no fake nav autosave persistence. Follow-up visibility audit made the 3-state visibility chips UI-local controls that update counts and an `aria-live` autosave note without calling Website CMS nav API.
  22. Page/model: added `/website/publish-history` from Figma `121:340` with publish version rows, LIVE badge, View diff/Rollback actions, and no fake version snapshot/diff/rollback persistence. Follow-up action audit wires `View diff`, `Rollback`, and `Export log` to UI-local selected state, side-by-side diff preview, retention note, and `aria-live` status while keeping real diff/export/rollback persistence blocked on Website CMS contracts.
  23. Audit/fix: read Figma annotation `84:40`; added local keyboard Move up/down section reorder controls and `getMovedBuilderSectionIds` helper to satisfy the a11y alternative. Follow-up nested builder audit aligned these controls into the section kebab `⋮` menu, added UI-local section/property panel collapse with 180ms grid transition plus reduced-motion disable, wired breakpoint preview width + zoom as 120ms transform-only, added preview/autosave a11y attributes, made Brand/Content/Layout/Advanced property tabs render tab-specific inspector fields from handoff, and replaced Brand color text/hex fields with V3 token swatches. Real drag library, conflict 409 override audit persistence, and backend persistence remain backend/client handoff gaps.
- 24. Audit/fix: reread Figma `83:2`/`84:40`; `/website/builder` breakpoint switcher, canvas zoom, property tabs, and section/property panel collapse now write local footer `aria-live` handoff status instead of silently changing UI state. Builder iframe sandbox, Pinia store, autosave POST, and workspace preference persistence remain explicitly unwired until backend/client contracts exist.
- 25. Audit/fix: reread Figma `123:251`; `/billing` Payments tab no longer reuses invoice rows while payment/refund/reconciliation contracts are unwired. It now renders an explicit Phase 7 handoff panel with local `aria-live` status, and revenue range controls record billing analytics handoff status instead of silently changing static bars.
- Next code slice should continue deeper Website Builder editor-state audit only if new Figma gaps are found, otherwise switch to the next approved Figma route mapping slice.
- Latest stopping point: Brand & Logo V3 fallback swatches, mock Website settings, and app root colors now use semantic V3 CSS variables; `/website/brand-logo` asset/color/font/preview controls surface local brand/media/typography handoff status; `/settings` section rail and Working Hours Edit surface local tenant settings/working-hours handoff status; `/website/builder` Brand inspector color fields render token swatches; desktop preview toolbar label matches the configured 840px canvas; `/website/builder` tenant switcher, section select/move, preview CTAs, inspector upload/color/toggle, Undo/Redo/Preview/Publish/Add section actions surface local footer `aria-live` handoff status; Clinic Admin production route titles and Staff/Reports helper copy no longer render visible `wireframe`/placeholder handoff wording; `/appointments` Day/Month tabs surface local handoff status and keep Week grid until range/layout contracts exist; `/staff` One-off schedule tab surfaces local availability-exception handoff status and keeps Weekly grid; `/staff` Add doctor / Save schedule actions no longer use no-op handlers; `/notifications` Unread filter returns only unread rows and Mark all read surfaces local `aria-live` handoff status; `/billing` View/Export PDF actions, Payments tab, and revenue range controls surface local billing handoff status without reusing invoice rows for unwired payment data; `/reports` Export CSV surfaces local tab/range handoff status; `/patients` create CTA surfaces local Customer mutation/PII audit handoff status; `/records` e-Prescribe and S/O Expand surface local EMR/e-prescribe/detail handoff status; `/website/sliders` add/media actions surface local slider/media handoff status and preview arrows navigate selected slide locally; `/website/domains` domain/DNS/SSL actions surface local handoff status and DNS Copy uses clipboard when available; `/website/menu-content` page selection/add custom page surfaces local Website CMS page/nav handoff status; `/website/templates` Custom/My tabs show empty/status states instead of marketplace rows until saved-template/custom-builder contracts exist; `/dashboard` quick actions surface local route/API workflow handoff status. Client tests/smoke were intentionally skipped per owner instruction for this turn; next Clinic Admin audit can continue deeper Website Builder editor states or switch to the next approved Figma route mapping slice.

Files touched in this pass:
- `frontend/apps/clinic-admin/src/layouts/ClinicAdminLayout.vue`
- `frontend/apps/clinic-admin/src/router/index.ts`
- `frontend/apps/clinic-admin/src/pages/BrandLogoSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/SliderEditorPage.vue`
- `frontend/apps/clinic-admin/src/pages/TemplateLibraryPage.vue`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue`
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderMenuContentPage.vue`
- `frontend/apps/clinic-admin/src/pages/PublishHistoryPage.vue`
- `frontend/apps/clinic-admin/src/pages/DomainSettingsPage.vue`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- `frontend/apps/clinic-admin/src/pages/DashboardPage.vue`
- `frontend/apps/clinic-admin/src/pages/AppointmentsPage.vue`
- `frontend/apps/clinic-admin/src/pages/PatientsPage.vue`
- `frontend/apps/clinic-admin/src/pages/RecordsPage.vue`
- `frontend/apps/clinic-admin/src/pages/StaffPage.vue`
- `frontend/apps/clinic-admin/src/pages/BillingPage.vue`
- `frontend/apps/clinic-admin/src/pages/ReportsPage.vue`
- `frontend/apps/clinic-admin/src/pages/NotificationsPage.vue`
- `frontend/apps/clinic-admin/src/pages/SystemSettingsPage.vue`
- `frontend/apps/clinic-admin/src/components/servicesPricingEditorModel.ts`
- `frontend/apps/clinic-admin/src/components/dashboardOverviewModel.ts`
- `frontend/apps/clinic-admin/src/components/appointmentCalendarModel.ts`
- `frontend/apps/clinic-admin/src/components/patientDirectoryModel.ts`
- `frontend/apps/clinic-admin/src/components/recordsApsoModel.ts`
- `frontend/apps/clinic-admin/src/components/doctorDirectoryModel.ts`
- `frontend/apps/clinic-admin/src/components/paymentInvoicesModel.ts`
- `frontend/apps/clinic-admin/src/components/reportsAnalyticsModel.ts`
- `frontend/apps/clinic-admin/src/components/notificationsInboxModel.ts`
- `frontend/apps/clinic-admin/src/components/systemSettingsModel.ts`
- `frontend/apps/clinic-admin/src/components/TemplateApplyModesDialog.vue`
- `frontend/apps/clinic-admin/src/components/templateApplyModesDialogModel.ts`
- `frontend/apps/clinic-admin/src/components/WebsiteBuilderPublishDialog.vue`
- `frontend/apps/clinic-admin/src/components/websiteBuilderPublishModel.ts`
- `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts`
- `frontend/apps/clinic-admin/src/components/websiteBuilderContentModel.ts`
- `frontend/apps/clinic-admin/src/services/websiteSettingsMock.ts`
- `docs/current-task.md`
- `docs/current-task.frontend.md`
- `temp/plan.frontend.md`

Likely files for next code slice:
- `frontend/apps/clinic-admin/src/pages/WebsiteBuilderShellPage.vue` and `frontend/apps/clinic-admin/src/components/websiteBuilderShellModel.ts` if auditing nested builder interactions/states.
- New page/model files under `frontend/apps/clinic-admin/src/pages/` and `src/components/` for the selected V3 frame. Do not add new FE `src/type-tests/*.type-test.ts` for daily UI slices unless owner explicitly asks for a final test sweep.

Acceptance criteria for completed Clinic Admin V3 slices:
- `/website/builder` renders V3 Website Builder shell matching Figma `83:2`: 56px builder topbar, tenant selector, Mobile/Tablet/Desktop switcher, undo/redo, draft status, Preview/Publish actions, section rail, canvas preview, property tabs/fields, autosave footer, conflict chip, alias `/builder`, and no horizontal body overflow on desktop/mobile.
- Website Builder shell keeps UI-only/static status explicit in handoff; builder draft API, autosave, undo/redo persistence, section drag persistence, sandboxed iframe data, and SignalR conflict handling are not faked until backend/client contracts exist. Annotation `84:40` keyboard alternative is implemented as local Move up/down controls inside the section kebab menu; no fake persistence.
- `/website` or `/website/brand-logo` renders V3 `Brand & Logo Settings` matching Figma `113:2`: dark 240px sidebar, V3 topbar, logo cards, brand color cards, typography controls, right live preview.
- Website Builder nav shows `Brand & Logo`, `Sliders`, `Templates`, `Domains` as production navigation.
- V3 token colors are used; no old teal/orange fallback on V3 screen.
- Desktop and mobile smoke show no text/container overlap.
- Real/mock Website CMS behavior remains explicit; fallback-disabled real smoke must not silently pass via mock.
- `/services` renders V3 `Services & Pricing Editor` matching Figma `119:2`: title, Services/Categories tabs, grouped service list, editor form, doctor chips, online booking status toggle, and public preview.
- Services/Pricing uses existing Catalog service/staff client data; unsupported doctor assignment and distinct online booking persistence are not faked.
- `/dashboard` renders V3 `Dashboard Overview (wireframe)` matching Figma `121:2`: 6 KPI cards, Today appointment timeline, recent patients list, and quick actions.
- Dashboard static wireframe data is explicit; do not fake a real dashboard/realtime backend contract until backend exists.
- `/appointments` renders V3 `Appointments Calendar (wireframe)` matching Figma `121:433`: Day/Week/Month tabs, Week default, 7 day columns, 13 hour rows 08:00-20:00, BS/DV/Status filters, status legend, and no horizontal body overflow.
- Appointment Detail Drawer from Figma `122:2` opens from a calendar event and exposes the status timeline/action state machine using the existing status-update API; unsupported insurance/fee/birth-year and drag/reschedule persistence are explicit contract gaps, not faked.
- `/patients` renders V3 `Patients List (wireframe)` matching Figma `122:81`/`189:2`: search/filter bar, table/list rows, masked phone numbers, tag pills, row View action, detail panel/tabs/history, and no horizontal body overflow.
- Patients keeps current read/list API contract explicit; create/edit mutation and full PII/audit behavior are not faked until backend/client contract exists.
- `/records` renders V3 `Records APSO — BN Trần Thị B (wireframe)` matching Figma `123:171`: visit context/status, Assessment and Plan priority cards, e-Prescribe action surface, ECG/Echo attachment chips, collapsed Subjective/Objective cards, and no horizontal body overflow.
- Records keeps static wireframe data explicit; EMR persistence, e-prescribe, attachment management, and audit log are not faked until backend/client contracts exist.
- `/staff` renders V3 `Doctors List (wireframe)` and `Doctor Schedule Grid (wireframe)` matching Figma `122:377`/`123:2`: doctor card grid, active toggle surface, Add doctor CTA, weekly/one-off tabs, conflict alert, holiday blocks, schedule cells, and no horizontal body overflow.
- Doctors/Staff keeps current staff read/list API contract explicit; invite/create, active toggle persistence, schedule save, drag-created blocks, and real holiday/appointment conflict checks are not faked until backend/client contract exists.
- `/billing` renders V3 `Payments & Invoices (wireframe)` matching Figma `123:251`: Invoices/Payments tabs, revenue chart range toggle 7d/30d/90d/12m, 14 chart bars, invoice table, Paid/Pending/Refunded/Overdue statuses, View/Export PDF actions, and no horizontal body overflow.
- Payments keeps static wireframe data explicit; refund flow, CSV/PDF export, and insurance reconciliation persistence are not faked until backend/client contract exists.
- `/reports` renders V3 `Reports Analytics (wireframe)` matching Figma `123:398`: Overview/Appointments/Services/Doctors/Revenue/Customers tabs, date range presets default This month, 4 KPI cards, Export CSV action, 2 chart placeholders, and no horizontal body overflow.
- Reports keeps static wireframe data explicit; reporting DB nightly aggregate and real export persistence are not faked until backend/client contracts exist.
- `/notifications` renders V3 `Notifications (wireframe)` matching Figma `123:490`: Inbox title, Unread/All/Booking/Payment/Alert filters, Mark all read surface, 6 inbox rows, 4 unread rows, active Notifications nav, and no horizontal body overflow.
- Notifications keeps static wireframe data explicit; notification-service, realtime push, Email/SMS/Zalo routing, and mark-read persistence are not faked until backend/client contracts exist.
- `/settings` renders V3 `System Settings (wireframe)` matching Figma `123:594`: active Settings nav, 9-section settings rail, Clinic info card with 5 fields, Working hours weekly card with 4 rows, and no horizontal body overflow.
- Settings keeps static wireframe data explicit; tenant settings edit, working-hours persistence, holiday calendar, notification preferences, integrations, payment provider, analytics tracker, and security/2FA are not faked until backend/client contracts exist.
- `/website/brand-logo` exposes V3 Website Builder conflict state `84:28`: warning banner with Refresh/Override actions and no horizontal body overflow.
- `/website/brand-logo` exposes V3 Website Builder publish dialog `84:2`: Publish v12 button opens dialog, dialog shows version 12 title, 3 change rows, rollback note, Hủy/Publish actions, and mobile/desktop no horizontal body overflow.
- Website Builder publish/conflict keeps UI-only status explicit; no Website CMS publish API call, version persistence, rollback, refresh, override, or real conflict resolution is faked until backend/client contract exists.

Verify plan:
```txt
Clinic Admin route audit sweep latest: Vite `http://127.0.0.1:5174` checked 19 route requests on desktop 1440 and mobile 390. Routes: `/website`, `/website/builder`, `/builder`, `/website/menu-content`, `/website/publish-history`, `/website/brand-logo`, `/website/sliders`, `/website/templates`, `/website/domains`, `/services`, `/dashboard`, `/appointments`, `/patients`, `/staff`, `/records`, `/billing`, `/reports`, `/notifications`, `/settings`. PASS: no body/document horizontal overflow, no rendered `ANNOTATION`, no non-favicon console errors. `/website` redirects to `/website/brand-logo`; all ClinicAdminLayout routes have expected active nav. `/website/builder` and `/builder` intentionally have no ClinicAdmin sidebar active nav because Figma `83:2` is the dedicated full-screen builder shell.
2026-05-20 cleanup note: FE `src/type-tests/*.type-test.ts` files created during this UI sync were removed from the active worktree because daily Figma UI slices should not create compile-guard/type-test files. Future verification for this slice should use focused diff checks and UI smoke; type-test/contract-test work is deferred to a final FE test sweep only if owner asks.
Website Builder annotation/a11y RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `getMovedBuilderSectionIds`.
Website Builder annotation/a11y GREEN: clinic-admin typecheck PASS after adding `getMovedBuilderSectionIds` and local keyboard Move up/down controls to `/website/builder`.
Website Builder annotation/a11y latest verify: shell files hex/rgba scan PASS no matches, `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Website Builder annotation/a11y visual smoke PASS: `/website/builder` desktop 1440 has 8 section rows, 16 move buttons, 2 disabled edge buttons, `Move Hero up/down` aria labels, no horizontal overflow; clicking `Move Hero down` reorders first rows to Slider/Hero and keeps Hero selected. Mobile 390 has 16 move buttons and no horizontal overflow; console only favicon 404.
RED: npm --workspace @clinic-saas/clinic-admin run typecheck failed for missing route exports.
GREEN: npm --workspace @clinic-saas/clinic-admin run typecheck PASS.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Visual smoke PASS: clinic-admin Vite `/website` redirects to `/website/brand-logo`; desktop 1440 and mobile 390 snapshots show V3 Brand & Logo shell/page without horizontal overflow. Browser console only had favicon.ico 404.
Slider RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `sliderEditorRoutePath`.
Slider GREEN: clinic-admin typecheck PASS after adding `/website/sliders` and `SliderEditorPage.vue`.
Slider visual smoke PASS: `/website/sliders` desktop 1440 and mobile 390 show V3 slider list/editor/preview without horizontal overflow; browser console only had favicon.ico 404.
Latest full verify: `git diff --check` PASS, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS. `gitnexus detect-changes --scope all` PASS with risk medium due full dirty worktree and changed mock Website Settings flows.
Template RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `templateLibraryRoutePath`.
Template GREEN: clinic-admin typecheck PASS after adding `/website/templates`, `TemplateLibraryPage.vue`, and enabling Templates nav.
Template visual smoke PASS: `/website/templates` desktop 1440 and mobile 390 show V3 filter rail/tabs/search/template grid without horizontal overflow; browser console only had favicon.ico 404.
Template latest full verify: `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Template Apply RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `templateApplyModesDialogModel`.
Template Apply GREEN: clinic-admin typecheck PASS after adding `TemplateApplyModesDialog.vue`, model contract, and wiring Apply buttons from `TemplateLibraryPage.vue`.
Template Apply latest full verify: `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS, new dialog/template hex/rgba scan PASS.
Template Apply visual smoke PASS: `/website/templates` desktop 1440 opens Apply Dialog, default selected mode `Apply Style Only`, switching `Apply Content Only` updates CTA, confirm closes dialog and shows non-persisted status; mobile 390 opens stacked dialog without horizontal overflow; browser console only had favicon.ico 404.
Domain RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `domainSettingsRoutePath`.
Domain GREEN: clinic-admin typecheck PASS after adding `/website/domains`, `DomainSettingsPage.vue`, and enabling Domains nav.
Domain latest full verify: `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS, Domain page hex/rgba scan PASS.
Domain visual smoke PASS: `/website/domains` desktop 1440 shows active nav Domains, 4 domain rows, 3 DNS records, 5 state cards without horizontal overflow; mobile 390 also has no horizontal overflow; browser console only had favicon.ico 404.
Services/Pricing RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `servicesPricingEditorModel`.
Services/Pricing GREEN: clinic-admin typecheck PASS after adding `servicesPricingEditorModel.ts`, route meta title, and V3 `/services` editor layout.
Services/Pricing latest full verify: `git diff --check` PASS with LF/CRLF warnings only, Services page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Services/Pricing visual smoke PASS: `/services` desktop 1440 shows active Services nav, title `Services & Pricing Editor`, Services/Categories tabs, grouped list/editor/preview without horizontal overflow; mobile 390 has no horizontal overflow and Categories tab renders category cards; browser console only had favicon.ico 404.
Services/Pricing GitNexus detect PASS: `gitnexus detect-changes --scope all` risk medium due full dirty frontend/docs worktree and existing Website Settings mock flows.
Dashboard RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `dashboardOverviewModel`.
Dashboard GREEN: clinic-admin typecheck PASS after adding `dashboardOverviewModel.ts`, route meta title, and V3 `/dashboard` overview layout.
Dashboard latest full verify: `git diff --check` PASS with LF/CRLF warnings only, Dashboard page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Dashboard visual smoke PASS: `/dashboard` desktop 1440 shows active Dashboard nav, title `Dashboard Overview (wireframe)`, 6 KPI cards, 12 timeline rows, 6 recent patients, and 6 quick actions without horizontal overflow; mobile 390 has no horizontal overflow; browser console only had favicon.ico 404.
Dashboard GitNexus detect PASS: `gitnexus detect-changes --scope all` risk medium due full dirty frontend/docs worktree and existing Website Settings mock flows.
Appointments RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `appointmentCalendarModel`.
Appointments GREEN: clinic-admin typecheck PASS after adding `appointmentCalendarModel.ts`, route meta title, and V3 `/appointments` calendar/drawer layout.
Appointments latest full verify: `git diff --check` PASS with LF/CRLF warnings only, Appointments page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Appointments visual smoke PASS: `/appointments` mock-mode desktop 1440 shows active Appointments nav, title `Appointments Calendar (wireframe)`, 13 hour rows `08:00`-`20:00`, 6 legend states, 2 mock events, and detail drawer with 6 actions without horizontal body overflow; mobile 390 has no horizontal body overflow and drawer opens; browser console only had favicon.ico 404.
Appointments GitNexus detect PASS: `gitnexus detect-changes --scope all` risk medium due full dirty frontend/docs worktree and existing Website Settings mock flows.
Patients RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `patientDirectoryModel`.
Patients GREEN: clinic-admin typecheck PASS after adding `patientDirectoryModel.ts`, route meta title, and V3 `/patients` table/detail layout.
Patients latest full verify: `git diff --check` PASS with LF/CRLF warnings only, Patients page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Patients visual smoke PASS: `/patients` mock-mode desktop 1440 shows active Patients nav, title `Patients List (wireframe)`, table with 4 active rows, masked phone `0901 *** 567`, 5 detail tabs, and row selection updates detail panel without horizontal body overflow; mobile 390 has no horizontal body overflow. Current page console only had favicon.ico 404; old 5184 HMR errors were from previous stopped smoke tab in the same Playwright session.
Patients GitNexus detect PASS: `gitnexus detect-changes --scope all` risk medium due full dirty frontend/docs worktree and existing Website Settings mock flows.
Doctors/Staff RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `doctorDirectoryModel`.
Doctors/Staff GREEN: clinic-admin typecheck PASS after adding `doctorDirectoryModel.ts`, route meta title, and V3 `/staff` doctors/schedule layout.
Doctors/Staff latest full verify: `git diff --check` PASS with LF/CRLF warnings only, Staff page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Doctors/Staff visual smoke PASS: `/staff` mock-mode desktop 1440 shows active `/staff` route, title `Doctors List (wireframe)`, 2 doctor cards from current mock staff API, 7 schedule days, 7 time rows, conflict alert, and no horizontal body overflow; mobile 390 has no horizontal body overflow; browser console only had favicon.ico 404.
Payments RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `paymentInvoicesModel`.
Payments GREEN: clinic-admin typecheck PASS after adding `paymentInvoicesModel.ts`, route meta title, and V3 `/billing` Payments & Invoices layout.
Payments latest full verify: Payments page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Payments visual smoke PASS: `/billing` mock-mode desktop 1440 shows active `/billing` route, title `Payments & Invoices (wireframe)`, Invoices/Payments tabs, 7d/30d/90d/12m range toggle, 14 chart bars, 5 invoice rows, statuses Paid/Pending/Refunded/Overdue, View/Export PDF actions, and no horizontal body overflow; mobile 390 has no horizontal body overflow; browser console errors 0.
Reports RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `reportsAnalyticsModel`.
Reports GREEN: clinic-admin typecheck PASS after adding `reportsAnalyticsModel.ts`, route meta title, and V3 `/reports` Reports Analytics layout.
Reports latest full verify: Reports page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Reports visual smoke PASS: `/reports` mock-mode desktop 1440 shows active `/reports` route, title `Reports Analytics (wireframe)`, 6 tabs, active range `This month`, 4 KPI cards, 2 chart placeholders, Export CSV action, and no horizontal body overflow; mobile 390 has no horizontal body overflow; current browser console errors 0.
Notifications RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `notificationsRoutePath` and `notificationsInboxModel`.
Notifications GREEN: clinic-admin typecheck PASS after adding `notificationsInboxModel.ts`, route meta title, and V3 `/notifications` Notifications inbox layout.
Notifications latest full verify: Notifications page/model hex/rgba scan PASS no matches, `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Notifications visual smoke PASS: `/notifications` mock-mode desktop 1440 shows active `/notifications` route, title `Notifications (wireframe)`, `Inbox (12 chưa đọc)`, 5 filters, 6 rows, 4 unread rows, Payment filter narrows to `Payment received`, and no horizontal body overflow; mobile 390 has no horizontal body overflow; browser console only favicon 404.
Settings RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `settingsRoutePath` and `systemSettingsModel`.
Settings GREEN: clinic-admin typecheck PASS after adding `systemSettingsModel.ts`, route meta title, and V3 `/settings` System Settings layout.
Settings latest full verify: Settings page/model hex/rgba scan PASS no matches, `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Settings visual smoke PASS: `/settings` mock-mode desktop 1440 shows active `/settings` route, title `System Settings (wireframe)`, active nav Settings, 9 settings sections, 5 clinic info fields, 4 working-hour rows, and no horizontal body overflow; mobile 390 has no horizontal body overflow; browser console only favicon 404.
Website Builder shell RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `websiteBuilderShellRoutePath`, `websiteBuilderRoutePaths.builder`, and `websiteBuilderShellModel`.
Website Builder shell GREEN: clinic-admin typecheck PASS after adding `WebsiteBuilderShellPage.vue`, `websiteBuilderShellModel.ts`, route `/website/builder` alias `/builder`, and updating Website Builder nav target.
Website Builder shell latest full verify: new shell/model hex/rgba scan PASS no matches, `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Website Builder shell visual smoke PASS: `/website/builder` desktop 1440 shows clinic topbar, Mobile/Tablet/Desktop switcher, draft status, Preview/Publish actions, 8 sections, canvas hero, 4 property tabs, autosave/conflict footer, and no horizontal overflow; mobile 390 has same core regions without horizontal overflow; alias `/builder` renders shell; browser console only favicon 404.
Website Builder nested section-action/panel-collapse follow-up PASS: Figma `83:2`/`84:40` reread; always-visible section move arrows replaced by Figma-aligned kebab `⋮` action menu with keyboard Move up/down; section/property panels now collapse UI-locally with 180ms grid transition and reduced-motion disables transition. Focused verify: `git diff --check` PASS with LF/CRLF warnings only, `npm --workspace @clinic-saas/clinic-admin run typecheck` PASS, Vite `/website/builder` desktop 1440/mobile 390 PASS with 8 kebab triggers, 0 visible move-arrow buttons, no body horizontal overflow, Hero kebab opens Move up/down menu, Move down reorders first rows to Slider/Hero and keeps Hero selected, collapsed desktop grid `48px 1329px 48px`, collapsed labels Sections/Properties visible; console only favicon 404.
Website Builder breakpoint/zoom follow-up PASS: active breakpoint now updates preview width/label and zoom uses transform-only 120ms transition. Focused verify: `git diff --check` PASS with LF/CRLF warnings only, `npm --workspace @clinic-saas/clinic-admin run typecheck` PASS, Vite `/website/builder` desktop 1440/mobile 390 PASS no horizontal overflow; Desktop 75% shows page width `840px`, viewport `630px`, transform `matrix(0.75...)`; Mobile 100% shows label `Mobile · 390 width`, page width `390px`; Mobile 50% shows transform `matrix(0.5...)`; console only favicon 404.
Website Builder a11y follow-up PASS: preview canvas now has `role=document` and `aria-label=Live preview`; autosave footer has `role=status` and `aria-live=polite`. Focused verify: `git diff --check` PASS with LF/CRLF warnings only, `npm --workspace @clinic-saas/clinic-admin run typecheck` PASS, Vite `/website/builder` DOM smoke confirms preview role/label and autosave live region, no body horizontal overflow, console only favicon 404.
Website Builder publish/conflict RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `websiteBuilderPublishModel`.
Website Builder publish/conflict GREEN: clinic-admin typecheck PASS after adding `websiteBuilderPublishModel.ts`, `WebsiteBuilderPublishDialog.vue`, and wiring conflict banner + publish toolbar on `/website/brand-logo`.
Website Builder publish/conflict latest full verify: new publish dialog/model hex/rgba scan PASS no matches, `git diff --check` PASS with LF/CRLF warnings only, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Website Builder publish/conflict visual smoke PASS: `/website/brand-logo` mock-mode desktop 1440 shows conflict banner `Linh đã sửa section Slider 2 phút trước`, Publish v12 button, dialog `Xuất bản phiên bản 12?`, 3 change rows, rollback note, confirm closes dialog and shows non-persisted status, and no horizontal body overflow; mobile 390 has conflict banner/publish button/dialog without horizontal overflow; browser console only favicon 404.
Records RED: `npm --workspace @clinic-saas/clinic-admin run typecheck` failed for missing `recordsApsoModel` and `recordsRoutePath`.
Records GREEN: clinic-admin typecheck PASS after adding `recordsApsoModel.ts`, `RecordsPage.vue`, `/records` route meta, and enabling Records nav.
Records latest full verify: Records page/model hex/rgba scan PASS no matches, `cd frontend && npm run typecheck` PASS, `cd frontend && npm run build` PASS.
Records visual smoke PASS: `/records` mock-mode desktop 1440 shows active `/records` route, title `Records APSO — BN Trần Thị B (wireframe)`, visit context/status, Assessment/Plan, e-Prescribe, ECG/Echo attachments, collapsed S/O cards, and no horizontal body overflow; mobile 390 has no horizontal body overflow; browser console only favicon 404.
```

Blockers/caveats:
- Figma top-level canvas overlap is fixed, but nested frame internals were not exhaustively linted for every text overflow.
- Backend Website CMS contract does not model all V3 Brand & Logo fields yet; frontend must not pretend unsupported fields persist.
- Website Builder shell is UI-only until builder draft API, autosave persistence, undo/redo persistence, iframe preview data, and SignalR `/builder-hub` conflict contract are wired. Website Builder publish/conflict is UI-only until Website CMS publish API conflict resolution contract is wired. Settings is routed as static wireframe data until tenant settings edit/working-hours/holiday/integration/security contracts exist. Notifications is routed as static wireframe data until notification-service/realtime/channel-routing contracts exist. Domain Settings and Template Apply Dialog are Done as UI-only; persistence remains blocked until backend contracts exist. Services/Pricing preserves current Catalog service create/update fields; doctor assignments and a distinct online booking field remain blocked/read-only until backend contract exists. Dashboard remains static wireframe data until a dashboard aggregate/realtime contract exists. Appointments preserves the current date-scoped list/status-update contract; week-range query, drag/reschedule, and drawer insurance/fee/birth-year fields remain blocked until backend contract exists. Patients preserves current read/list contract; create/edit mutation and full PII/audit persistence remain blocked until backend/client contract exists. Records remains static wireframe data until EMR/e-prescribe/attachment/audit contracts exist. Doctors/Staff preserves current staff read/list contract; invite/create, active toggle persistence, schedule save, drag-created blocks, and real holiday/appointment conflict checks remain blocked until backend/client contract exists. Payments remains static wireframe data until billing/refund/export/insurance reconciliation contracts exist. Reports remains static wireframe data until reporting DB/nightly aggregate/export contracts exist.
- No commit/stage/push unless owner explicitly requests.

Previous completed/current context:

**FE-V3-DS-FOUNDATION-01 - Figma V3 design system foundation audit + base normalization.**

Goal:
- Đọc lại Figma V3 Design Tokens `66:2` và Component Inventory `127:2`, đối chiếu với `frontend/packages/design-tokens` và `frontend/packages/ui`.
- Chuẩn hóa base dùng chung để các app áp dụng Figma V3 theo source of truth, không build 38 component inventory một lần ngoài wave/screen cụ thể.

Source of truth đã đọc lại:
- Figma file `1nbJ5XkrlDgQ3BmzpXzhCC`, page V3 `65:2`.
- Figma `66:2` Design Tokens: brand/surface/text/status/admin sidebar, Inter scale, spacing 4-base, radius, elevation, motion.
- Figma `127:2` Component Inventory: 38 components grouped Atoms/Molecules/Organisms/Templates/Public V3v2/Booking+Admin V3v2 và composables.
- Roadmap `docs/roadmap/clinic-saas-roadmap.md` section 7.1.2/7.1.3/7.1.4.

Progress:
- [x] Refresh GitNexus index (`npx gitnexus analyze`) because index was stale.
- [x] GitNexus impact: `v3Motion` LOW, `useReducedMotion` LOW, `useViewTransition` LOW; `CommandPalette` not indexed by symbol, fallback file read/`rg`.
- [x] Shared UI foundation gap identified for missing `useCommandPalette` and `useReveal` exports; temporary FE compile guard from this pass was removed because daily UI slices should not keep new `src/type-tests/*.type-test.ts` files.
- [x] GREEN added `useCommandPalette` and `useReveal` in shared UI composables and exported them through `frontend/packages/ui/src/composables/index.ts`.
- [x] Added missing V3 semantic CSS aliases used by shared UI: `--color-on-brand`, `--color-border-strong`, `--shadow-button`.
- [x] Shared UI component CSS normalized to V3 CSS variables only; `rg "#...|rgba(" frontend/packages/ui/src` has no matches.
- [x] Verify PASS: `git diff --check`, `npm --workspace @clinic-saas/owner-admin run typecheck`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`, `gitnexus detect-changes --scope all` risk low.
- [x] Fresh re-verify 2026-05-19: Figma metadata for `66:2`/`127:2` still confirms Design Tokens Reference and 38-component inventory; `git diff --check`, shared UI hex/rgba scan, alias scan, frontend typecheck/build, and `gitnexus detect-changes --scope all` all PASS; GitNexus risk low.

Foundation status after this slice:
- **Tokens**: V3 token primitives already existed and match Figma `66:2`; CSS custom properties now also cover shared UI semantic aliases. `v3.css` is still handwritten, not style-dictionary generated; keep as current implementation detail unless owner asks token build tooling.
- **Composables**: 6 foundation composables are now available from `@clinic-saas/ui`: `useReducedMotion`, `useViewTransition`, `useFocusTrap`, `useTenantContext`, `useCommandPalette`, `useReveal`.
- **Shared UI**: current base subset covers Owner/Admin foundation components (`AppButton`, `AppCard`, `StatusPill`, `StatePanel`, `MetricCard`, `KPITile`, `PlanBadge`, `ModuleChips`, `DomainStateRow`, `EmptyState`, `TenantSwitcher`, `CommandPalette`). Shared UI component CSS now depends on V3 variables instead of embedded legacy hex/rgba fallbacks. Full Figma `127:2` inventory remains app/wave work, not a single foundation dump.

Plan áp dụng vào các app theo Figma source of truth:
1. **Wave B / Public Website**: `public-web /doctors`, `/services`, và `/booking` visual V3 đã Done; các slice còn lại nên ưu tiên homepage/contact/detail frames `68:2`, `108:132`, `106:179`, `107:180` theo contract hiện có.
2. **Wave C / Booking**: restyle `/booking` theo `110:*`/`111:2`; dùng shared state/loading/error, `useReducedMotion`, sau đó mới thêm các auxiliary composable như `useSlotLock` khi backend contract có.
3. **Wave D / Clinic Admin**: áp dụng shared UI/tokens cho Website Builder, Services/Pricing, Patients/Doctors/Appointments theo frames `113:*`, `119:2`, `122:*`, `123:*`; không dùng form/table tạm nếu frame đã có.
4. **Wave E / Owner Admin polish**: Owner Admin đã có Wave A foundation/restyle lịch sử; các frame plan/module/audit/monitoring/billing `126:*` dùng shared UI hiện có và chỉ thêm component thiếu theo frame cụ thể.

Acceptance criteria cho foundation/app adoption:
- Mọi slice UI phải nêu frame Figma trước code, dùng token V3/CSS var thay vì random hex literal trong component production.
- App smoke/mock-real phải chạy qua UI production bám Figma; API harness tạm không được tính UI Done.
- Khi thêm shared component/composable mới từ `127:2`, có compile/type guard hoặc test phù hợp và không kéo router/API/store/env vào `frontend/packages/ui`.
- Verify tối thiểu: `git diff --check`, `cd frontend && npm run typecheck`, `cd frontend && npm run build`; UI layout slice phải smoke desktop/mobile theo scope.

Current stopping point:
- **FE-PUB-07 Public Booking V3** Done/Verified 2026-05-20. Figma `110:2`, `110:91`, `110:165`, `110:251`, and `111:2` were reread. `public-web /booking` now implements the V3 entry hero, popular services/recent doctors, desktop stepper, mobile 5-step flow with sticky CTA, service/doctor/time/patient+insurance/confirm states, summary masking, and success panel. Existing `publicWebsiteClient.listServices()`, `listStaff()`, and `createAppointment()` wiring is preserved; reschedule/cancel frames are represented as user-facing management panels without fake mutation persistence.
- **FE-PUB-06 Public Services/List V3** Done/Verified 2026-05-20. Figma `106:2` was reread and `public-web /services` now implements the V3 public services list layout with topbar, filter rail, category filter state, service card grid, and existing `publicWebsiteClient.listServices()` data. Production UI no longer renders Figma handoff/mobile annotation text and the touched page/model use V3 design tokens instead of raw hex/rgba. `/services/:slug`, service detail data, insurance filtering, and real price-range filtering stay out of scope until backend/client contracts exist.
- **FE-PUB-05 Public Doctors/List V3** Done/Verified 2026-05-20. `public-web /doctors` now implements Figma `107:2`, uses existing `publicWebsiteClient.listStaff()`, exposes `doctorsRoutePath`, links public nav to `/doctors`, and lets `/booking?doctor=...` preselect a valid doctor after staff load. The 6-dimension filter rail is UI-local until backend exposes separate language/insurance/gender/experience/availability fields. Real smoke used generated runtime tenant GUID override through API Gateway because the generated default domain stayed `Pending` and public resolver returned `403`.
- Next implementation slice should choose `/services/:slug` frame `106:179` after slug/detail contract scope, or public homepage/contact V3 frames.

Previous planning context:

**FE-V3-ROUTE-MAP-01 - Figma route mapping handoff.**

Goal:
- Chốt mapping route hiện có/route cần thêm giữa code frontend và Figma V3 trước khi mở slice UI implementation tiếp theo.
- Sửa sai nghĩa của các slice FE-PUB đã Done: API wiring/runtime smoke đã PASS, nhưng Public Web/Booking chưa được tính Done về visual V3 cho tới khi implement theo frame V3 tương ứng.

Source of truth đã đọc:
- Figma file `1nbJ5XkrlDgQ3BmzpXzhCC`, page V3 `65:2`.
- Figma handoff: `66:2` Tokens, `128:2` Motion Timeline, `128:84` Performance Budget, `128:178` Route Mapping, `129:2` Implementation Waves.
- Roadmap section 7.1 V3 source of truth và Wave B/C/D/E.

Route mapping chính từ Figma `128:178`:

| Surface | Figma route hint | Code app route hiện tại | Frame V3 | Backend service | Scope |
|---|---|---|---|---|---|
| Public | `/` | `public-web /` | `68:2` | cms-service + public-bff | đã có API-backed shell, cần V3 visual |
| Public | `/services` | `public-web /services` | `106:2` | service-catalog | đã có list API-backed shell, cần V3 visual |
| Public | `/services/[slug]` | chưa có | `106:179` | service-catalog | candidate slice nhỏ nếu backend/detail contract đủ |
| Public | `/doctors` | `public-web /doctors` | `107:2` | doctor-service/staff catalog | Done/Verified FE-PUB-05, uses staff list hiện có |
| Public | `/doctors/[slug]` | chưa có | `107:180` | doctor-service/staff catalog | phụ thuộc detail/slug shape |
| Public | `/contact` | chưa có | `108:132` | tenant-service/cms contact | candidate content route |
| Public | `/booking/*` | `public-web /booking` | `110:2`, `110:91`, `110:165`, `110:251`, `111:2` | booking-service + catalog/staff | Done/Verified FE-PUB-07, uses current list/submit clients |
| Clinic Admin | `/admin/services` | `clinic-admin /services` | `119:2` | service-catalog | real create/update đã PASS, cần V3 visual khi mở Wave D |
| Clinic Admin | `/admin/patients` | `clinic-admin /patients` | `122:81`, `122:279` | patient-service | list smoke PASS, detail V3 chưa có |
| Owner Admin | `/owner/plans` | `owner-admin /plans` | `126:2`, `126:173` | billing-service + plan-registry | đã có page mock/API fallback lịch sử, Wave E polish |

Route prefix note:
- Figma dùng route hint `/admin/*` và `/owner/*` như deployment/surface mapping.
- Code hiện tại là từng SPA mount ở root (`clinic-admin /services`, `owner-admin /plans`). Không đổi prefix trong slice planning này; khi implement chỉ map logical Figma route sang app route hiện có trừ khi owner duyệt thay đổi deployment/router.

Recommended next FE implementation options:
1. **Public Service Detail narrow slice**: thêm `public-web /services/:slug` theo frame `106:179`; cần chốt slug/detail contract vì shared client hiện chỉ chắc chắn có list services.
2. **Public homepage/contact V3 slice**: restyle `public-web /` hoặc thêm contact route theo frames `68:2`/`108:132` nếu muốn hoàn thiện public marketing shell.
3. **Public doctor detail slice**: thêm `public-web /doctors/:slug` theo frame `107:180` nếu staff detail/slug contract được mở.

Recommendation:
- Chọn service detail hoặc homepage/contact nếu tiếp tục public-web, vì `/services`, `/doctors`, và `/booking` V3 list/flow frames đã Done.

FE-PUB-07 completion evidence:
- Figma `110:2`, `110:91`, `110:165`, `110:251`, and `111:2` read for V3 Public Booking entry, insurance, reschedule/cancel auxiliary states, and mobile 5-step flow.
- RED public-web typecheck failed for missing `publicBookingV3Model`; GREEN added `publicBookingV3Model.ts`, `publicBookingV3Model.type-test.ts`, and V3 `/booking` implementation.
- `BookingPage` symbol was not indexed by GitNexus, so fallback file scope was used; `createPublicWebsiteClient` impact LOW and API client code was not changed.
- `npm --workspace @clinic-saas/public-web run typecheck`, `git diff --check`, full frontend typecheck, and full frontend build PASS.
- Touched Booking page/model/type-test source scan PASS: no raw hex/rgba, no production `Phase 7`/handoff/internal contract text.
- Mock Vite smoke `/booking` desktop 1440 PASS: entry hero visible, 3 service chips, 2 doctor cards, no horizontal overflow, 5-step submit completed, success panel and 2 management cards rendered; console only favicon 404.
- Mock Vite smoke `/booking` mobile 390 PASS: no horizontal overflow, mobile stepper visible, sticky CTA active; console only favicon 404.
- `gitnexus detect-changes --scope all` PASS but risk CRITICAL because the full dirty worktree spans existing backend/frontend/docs slices, not because this narrow visual slice changed backend flows.

FE-PUB-06 completion evidence:
- Figma `106:2` read for V3 Public Services List.
- RED source scan found rendered handoff/mobile annotation text and raw V3 hex/rgba in `ServicesPage.vue`; GREEN scan has no `Pattern:`/`Bottom sheet`/`grab handle`/`Mobile` and no raw hex/rgba in `ServicesPage.vue` or `publicServicesV3Model.ts`.
- `npm --workspace @clinic-saas/public-web run typecheck`, `git diff --check`, full frontend typecheck, and full frontend build PASS.
- Mock Vite smoke `/services` desktop 1440/mobile 390 PASS: title visible, 3 service cards from mock data, no horizontal overflow, no handoff text; current console only favicon 404.
- `gitnexus detect-changes --scope all` PASS but risk CRITICAL because the full dirty worktree spans existing backend/frontend/docs slices, not because this narrow visual slice changed backend flows.

FE-PUB-05 completion evidence:
- RED compile guard `publicDoctorsRoute.type-test.ts` failed on missing `doctorsRoutePath`; GREEN public-web typecheck PASS after route/page implementation.
- `git diff --check`, full frontend typecheck, and full frontend build PASS.
- Mock Vite smoke `/doctors` desktop 1440/mobile 390 PASS no horizontal overflow.
- Real Vite smoke fallback-disabled through API Gateway tunnel PASS: `/doctors` showed `API-backed`, Catalog staff request returned `200`, 2 doctor cards rendered, desktop/mobile no horizontal overflow; only favicon 404 in console.
- Public resolver for the generated fixture remained blocked with `403 Domain is not public` because default domain stayed `Pending`; real smoke used generated tenant GUID override and did not log identifiers.

Likely files nếu chọn Public Services V3 visual slice:
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `frontend/apps/public-web/src/router/index.ts` only if route metadata/constant cleanup is needed
- Optional compile guard only if new route/export/API shape is introduced.
- Docs handoff: `docs/current-task.frontend.md`, `temp/plan.frontend.md`, `docs/current-task.md` if dashboard state changes.

Verify plan nếu chọn next public-web visual slice:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
Optional runtime smoke khi BE ports/tunnel sẵn:
  public-web real mode fallback-disabled
  target route HTTP 200
  UI shows API-backed
  network request 200 for the route's existing API contract
  mobile viewport smoke for layout clipping
```

Current stopping point:
- FE-PUB-07 đã code và verify xong. Chưa code service-detail, homepage/contact, hoặc doctor-detail public V3 slice.

Latest completed slice:
- **FE-PUB-04 Public-web server-test resolver smoke**: Done/Verified 2026-05-19.
- Public-web real mode fallback-disabled was smoked through server-test API Gateway after BE-DOM-ROLLOUT-01, without tenant env override.
- Smoke used `VITE_PUBLIC_TENANT_DOMAIN=<GUID>.clinicos.local`; resolver returned tenant GUID, then Website CMS/Catalog/Staff requests used that resolved tenant.
- Routes `/`, `/services`, `/booking` all showed `API-backed`.
- No frontend source changes were needed in this slice.

FE-PUB-04 verify snapshot 2026-05-19:
```txt
BE ports enabled from deploy.local.ps1; preflight ports PASS including Domain Service 5020.
Local 5018 was occupied by a stale/pre-existing process and returned resolver 500; remote server-test gateway 5005 returned resolver 200.
Used explicit SSH tunnel 5518 -> server-test gateway 5005 to avoid touching the unknown local process.
Direct resolver via 5518 PASS 200 tenant match.
Playwright public-web real mode fallback-disabled PASS: `/`, `/services`, `/booking` showed API-backed.
Network evidence: resolver 200, Website CMS settings/sliders 200, Catalog services/staff 200 with resolved tenant GUID.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Cleanup: Vite 5173 stopped, smoke tunnels stopped, temp logs and Playwright artifacts removed.
```

- **FE-PUB-03 Public tenant resolver wiring**: Done/Verified 2026-05-19.
- Public-web real mode now resolves tenant through `GET /api/public/tenants/resolve?domain=...` when no env tenant override is present, then reuses the resolved tenant id for Website CMS, Catalog/Staff, and Booking API clients.
- `VITE_PUBLIC_TENANT_ID` / `VITE_CLINIC_TENANT_ID` remain explicit dev/test override; mock mode/offline fallback stays available.
- Added a narrow compile guard at `frontend/apps/public-web/src/type-tests/publicWebsiteTenantResolver.type-test.ts` for resolver option/return shape.

FE-PUB-03 verify snapshot 2026-05-19:
```txt
GitNexus impact createPublicWebsiteClient UNKNOWN/not indexed; fallback rg/file read.
RED confirmed: public-web typecheck failed because resolvePublicTenantId export and tenantDomain option were missing.
GREEN: npm --workspace @clinic-saas/public-web run typecheck PASS.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
Runtime smoke topology: Domain Service local 5520, API Gateway local 5518 with resolver code, Vite public-web 5173 proxy -> 5518, direct SSH tunnels for Website CMS 5010, Catalog 5030, Booking 5031, Customer 5032. Existing gateway 5018 stayed as pre-existing runtime/tunnel.
Playwright public-web real mode fallback-disabled PASS: `/`, `/services`, `/booking` showed `API-backed`.
Network evidence on `/booking`: resolver `GET /api/public/tenants/resolve?...` 200, Catalog services 200, Catalog staff 200 using resolved tenant GUID.
Cleanup: temporary Vite/local gateway/domain-service/direct service tunnels on 5173/5518/5520/5010/5030/5031/5032 stopped.
```

Completed plan details kept for handoff:

Goal:
- Public-web real mode resolve tenant theo hostname/domain qua gateway contract `GET /api/public/tenants/resolve?domain=...`, thay vi bat buoc `VITE_PUBLIC_TENANT_ID`.
- Van giu `VITE_PUBLIC_TENANT_ID` / `VITE_CLINIC_TENANT_ID` la explicit dev/test override va mock fallback cho offline mode.

Scope:
- `frontend/apps/public-web/src/services/publicWebsiteClient.ts`
- `frontend/apps/public-web/src/type-tests/publicWebsiteTenantResolver.type-test.ts` neu can compile guard RED/GREEN cho resolver shape
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Out of scope:
- Khong sua backend trong slice FE nay.
- Khong doi UI layout cac page public ngoai source/status/error text can thiet.
- Khong tao domain registry persistence, DNS/SSL automation, hay deployment wiring.
- Khong stage/commit/push.

Acceptance criteria:
- Public-web real mode co the lay tenant id bang resolver endpoint khi khong co tenant env override.
- Env tenant id override van duoc uu tien cho smoke/dev co san.
- Real mode fallback disabled ma thieu ca baseUrl/domain/tenant override thi surface error ro, khong silently render mock.
- Sau khi resolver thanh cong, Website CMS/Catalog/Booking requests dung tenant id resolved va UI giu `API-backed`.
- Mock mode/offline fallback khong doi hanh vi.

Verify plan:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
Optional smoke neu runtime san sang: public-web real mode fallback-disabled voi Vite proxy -> gateway, domain resolver returns tenant id, `/`, `/services`, `/booking` show API-backed.
```

- **FE-PUB-02 Public Booking submit real API**: Done/Verified 2026-05-19.
- Public-web `/booking` now submits Booking API through gateway when real mode is enabled and fallback is disabled. The page keeps mock fallback for offline/dev mode, but real smoke only passed after API-backed create returned an appointment id.
- Files touched in this slice: `frontend/packages/shared-types/src/booking.ts`, `frontend/packages/api-client/src/clinicOperationsClient.ts`, `frontend/apps/public-web/src/services/publicWebsiteClient.ts`, `frontend/apps/public-web/src/pages/BookingPage.vue`, plus handoff docs.
- **FE-PUB-01 Public Web dynamic read-only handoff**: Done/Verified 2026-05-19.
- Public-web `/`, `/services`, `/booking` now load Website CMS + Catalog/Staff read APIs via app client, show `API-backed` when real mode succeeds, and surface API-backed empty states for generated tenants with no catalog rows.
- Prompt update: FE type-test/compile-guard files are no longer required per daily slice; they are deferred to final FE test sweep unless owner asks.

FE-PUB-02 summary:
- Added `createAppointment` to shared FE API client contract and `publicWebsiteClient`.
- `/booking` derives service/staff names from API-backed selectors, calculates end time from selected slot + service duration, submits source `online`, and shows API success text with appointment id.
- No backend source change; Booking API/gateway POST route already existed.
- Mock fallback still returns a local mock appointment when public-web runs in mock/auto fallback mode.

FE-PUB-02 verify snapshot 2026-05-19:
```txt
GitNexus status up-to-date.
Impact createClinicOperationsApiClient LOW; impact submitBooking LOW; createPublicWebsiteClient not indexed, fallback rg/file read.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
deploy.local.ps1 loaded; SSH PASS; BE ports enabled with local 5018 -> server gateway, and 5006/5010/5030/5031/5032 direct tunnels.
Direct gateway Booking API smoke PASS: seed service/staff, POST appointment, GET appointment, list appointments read-back.
Playwright public-web `/booking` real mode fallback-disabled PASS: UI showed `API-backed`, selected seeded service/staff, submitted patient info, success panel said Booking API created appointment.
Cleanup: Vite 5173 stopped, BE tunnels stopped, Playwright/log artifacts removed.
```

FE-PUB-01 summary:
- Noi `frontend/apps/public-web` tu mock-only sang read-only API-backed homepage/services bang Website CMS + Catalog APIs da co.
- Giu mock fallback/offline/dev mode cho public site, nhung real smoke khong duoc pass bang mock fallback.
- Khong implement booking submit real trong slice nay; booking page chi dung service/staff data read-only neu can.

Why this slice:
- Current FE/BE services, patients, Website CMS runtime handoff da Done/Verified.
- Roadmap Phase 5 ke tiep la Public Website Dynamic; slice nay la buoc hep, doc data truoc khi lam booking write flow.

Scope:
- `frontend/apps/public-web/src/services/publicWebsiteClient.ts` (new)
- `frontend/apps/public-web/src/services/publicWebsiteMock.ts` (new)
- `frontend/apps/public-web/src/pages/HomePage.vue`
- `frontend/apps/public-web/src/pages/ServicesPage.vue`
- `frontend/apps/public-web/src/pages/BookingPage.vue` only if reusing API-backed services/staff in selectors
- `frontend/packages/api-client/src/public.ts` only if public domain header client needs extension
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Out of scope:
- Khong sua backend/database/infrastructure/Figma.
- Khong tao booking appointment qua API trong slice nay.
- Khong invent public tenant resolution endpoint moi neu backend chua co contract; dung `VITE_PUBLIC_TENANT_ID` cho real smoke read-only va ghi caveat domain resolution pending.
- Khong commit/stage/push.

Acceptance criteria:
- `/` render clinic brand/contact/hero/slider tu Website CMS settings/sliders khi real mode enabled.
- `/services` render danh sach service tu Catalog API `GET /api/tenants/{tenantId}/catalog/services`.
- UI hien ro `API-backed` khi real data load thanh cong va `Mock fallback` khi dung mock/auto fallback.
- Real mode fallback disabled surface error state, khong silently render mock khi API 4xx/5xx.
- Request tenant-owned gui `X-Tenant-Id` khop route tenant qua existing clinic/public API client layer.
- Khong tao `src/type-tests/*.type-test.ts` trong slice nay; type-test/contract-test FE de den final test sweep khi feature set on dinh.

Verify plan:
```txt
git diff --check
cd frontend && npm run typecheck
cd frontend && npm run build
```

Verify snapshot 2026-05-19:
```txt
GitNexus status up-to-date; impact createWebsiteCmsClient/createClinicOperationsApiClient LOW; impact toServiceStatus/toStaffStatus LOW.
git diff --check PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck PASS.
cd frontend && npm run build PASS.
BE ports enabled before client smoke: local listeners PASS on 5018/5006/5010/5030/5031/5032; gateway tunnel corrected local 5018 -> server smoke gateway; API settings/services GET 200.
Playwright public-web real mode fallback disabled: `/` API-backed PASS, `/services` API-backed PASS with empty state, `/booking` API-backed PASS with empty state.
GitNexus detect-changes --scope all PASS, risk low.
Cleanup: Vite 5173 stopped, BE tunnels stopped, Playwright/log artifacts removed.
```

Real smoke plan neu owner duyet implement:
```txt
Load deploy.local.ps1 and enable all BE ports first: gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032.
Run public-web Vite with VITE_PUBLIC_WEBSITE_API_MODE=real, VITE_PUBLIC_WEBSITE_API_FALLBACK=false, VITE_API_BASE_URL=Vite same-origin or gateway proxy, VITE_PUBLIC_TENANT_ID=<real GUID>.
Smoke `/` and `/services`: HTTP 200, UI `API-backed`, Website CMS GET 200, Catalog services GET 200.
Negative: invalid/mismatched tenant returns 4xx/403 and UI error, not mock fallback.
```

Implementation rules:
- Follow existing Vue 3/Vite/TypeScript patterns in `public-web`.
- Prefer existing `createWebsiteCmsClient` and `createClinicOperationsApiClient`; do not duplicate HTTP adapters unless public domain resolution needs a small wrapper.
- Tenant id must come from env/runtime context for real mode; never use `mockTenant.id = "tenant-demo"` for real gateway smoke.
- Khong bat buoc TDD/RED-GREEN bang FE `type-test.ts` trong Full Team Loop hang ngay; uu tien implement nho + typecheck/build + smoke that. Type-test/contract-test FE se lam o dot final test sweep.
- If touching shared API client symbols, run GitNexus impact first; current index is stale, so refresh with `npx gitnexus analyze` before symbol edits or fallback `rg` if GitNexus unavailable.
- Browser/client smoke must enable BE ports from `deploy.local.ps1` first.
- No commit/stage/push unless owner explicitly asks.

Latest completed slice:
- FE-CBC-02 / FE-PAT-01 runtime handoff Done/Verified 2026-05-19.
- Clinic Admin dev smoke must enable BE ports first, then use Vite same-origin proxy `/api` -> gateway `5018`.

Goal:
- Mo rong FE-CBC-01 tu list/read Catalog sang create/update service qua Catalog API `POST /api/tenants/{tenantId}/catalog/services` va `PUT /api/tenants/{tenantId}/catalog/services/{serviceId}`.
- Giu mock fallback/offline/dev mode, nhung khong dung mock de danh dau E2E real.
- Giu status toggle ngoai form edit cho toi khi co UX/contract rieng.

Scope:
- `frontend/packages/api-client/src/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsClient.ts`
- `frontend/apps/clinic-admin/src/services/clinicOperationsMock.ts`
- `frontend/apps/clinic-admin/src/pages/ServicesPage.vue`
- Docs handoff: `docs/current-task.md`, `docs/current-task.frontend.md`, `temp/plan.frontend.md`

Verify snapshot:
```txt
GitNexus impact createClinicOperationsApiClient/createClinicOperationsClient: LOW.
Clinic-admin typecheck PASS after updateService handoff.
git diff --check: PASS, LF/CRLF warnings only.
cd frontend && npm run typecheck: PASS.
cd frontend && npm run build: PASS.
Route smoke mock mode: Vite clinic-admin /services HTTP 200; ServicesPage.vue transform HTTP 200.
Commit checkpoint: 640eeb0 feat: wire clinic admin operations frontend.
Real FE smoke 2026-05-19: deploy.local.ps1 loaded for runtime defaults; API proxy/tunnel healthy; Vite real mode fallback disabled; /services UI showed API-backed; create service PASS; update service PASS; reload list read-back PASS.
Latest verify 2026-05-19: git diff --check PASS, cd frontend && npm run typecheck PASS, cd frontend && npm run build PASS.
Port-map correction 2026-05-19: local .NET SDK unavailable, so BE ports were enabled first with SSH tunnels from deploy.local.ps1: gateway 5018, tenant 5006, website-cms 5010, catalog 5030, booking 5031, customer 5032. Direct route checks PASS 200. Clinic Admin Vite dev proxy forwards `/api` to gateway 5018; `/services` create/update/reload and `/patients` GET PASS without standalone CORS proxy artifact.
```

Blockers/caveats:
- Real FE smoke used a generated dev tenant GUID for smoke and inserted/updated one dev service row; tenant id/service id not logged.
- Backend Catalog create endpoint creates status `active`; FE does not send status on create.
- Direct browser calls to gateway port 5018 fail CORS; dev client must use same-origin Vite proxy (`VITE_API_BASE_URL` = Vite origin, `VITE_DEV_PROXY_TARGET` = gateway port).

## Next Decision

1. **FE-PUB-04 is Done/Verified**: public-web server-test resolver smoke no longer needs temporary local gateway.
2. **Next FE option**: public staff/detail pages or public booking UX polish, but only after scope/files/acceptance/verify are written.
3. **Backend option**: switch to Domain Service real domain registry persistence if continuing Phase 5 backend.

## Implementation Rules

- Use Vue 3/Vite/TypeScript/Pinia/Vue Router and existing shared UI/API client patterns.
- Tenant context stays in API client/request layer; send `X-Tenant-Id` matching route.
- Real smoke must not silently pass via mock fallback.
- If a screen/slice already has Figma V3 frame or handoff, implement and smoke against the Figma-aligned production UI. Do not replace it with a temporary form/table/card/debug route just to prove API wiring.
- Temporary API harnesses are allowed only as explicit dev/test artifacts with Lead/owner approval; they do not satisfy UI implementation acceptance criteria and must be reported as such.
- For UI changes, verify desktop/mobile when layout changes; avoid Figma/browser unless visual task or large UI commit requires it.
- No commit/stage/push unless owner explicitly asks.

## Acceptance Criteria For Next Real Smoke

- Existing Figma frame/handoff target is named in the slice plan before code when UI exists.
- UI shows `API-backed`, not `Mock fallback`.
- Network path uses configured gateway and tenant GUID.
- Create/update result appears after list reload.
- Failure case with fallback disabled surfaces error instead of mock success.

## Latest Real Smoke

- `/services`: Vite real mode fallback disabled, API proxy/tunnel healthy, UI `API-backed`, create/update/reload read-back PASS.
- `/patients`: Vite real mode fallback disabled, API proxy/tunnel healthy, UI `API-backed`, GET patients `200`, empty state API-backed PASS.
- BE port readiness before client smoke: local listeners PASS on 5018/5006/5010/5030/5031/5032 historically; resolver rollout adds Domain Service `5020` for future public-web resolver smoke. Direct Catalog/Booking/Customer and gateway route checks PASS `200`.
- Latest FE verify: `git diff --check` PASS, `npm run typecheck` PASS, `npm run build` PASS.
- Re-smoke after cleanup 2026-05-19: BE ports enabled first, direct+gateway routes PASS 200, Clinic Admin Vite proxy `/api` -> gateway 5018, `/services` GET 200 API-backed, `/patients` GET 200 API-backed; FE verify and GitNexus detect PASS risk low.

## Archive Index

- Detailed frontend handoff history: `docs/archive/frontend-history-2026-05.md`
- Previous frontend active plan history: `temp/archive/plan.frontend.history.md`
