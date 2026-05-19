---
inclusion: fileMatch
fileMatchPattern: "frontend/**/*.{ts,vue,tsx,js}"
---

# Coding Rules — Frontend (Vue 3 / TypeScript)

## Bắt Buộc Đọc Trước Khi Viết Code

- Đọc `docs/current-task.md` và `temp/plan.frontend.md` trước khi implement.
- Với implementation task, làm việc từ plan đã được owner duyệt.
- Giữ thay đổi đúng phạm vi task.
- Không thêm secret, IP server thật, database password, token hoặc SSH key vào repo.

## Comment Rule

- Comment trong code phải viết bằng tiếng Việt.
- Được giữ nguyên keyword, tên class, tên method, tên tham số, API endpoint, thuật ngữ kỹ thuật chuẩn.
- Không viết comment thừa kiểu nhắc lại đúng tên hàm/biến.
- Ưu tiên comment cho public contract, business rule, security/tenant rule, logic dễ hiểu sai.

## Kiến Trúc

- Ưu tiên composition hơn inheritance.
- Hàm nhỏ, đơn nhiệm.
- Rõ ràng hơn là ẩn ý.
- Không dùng magic number; đặt tên hằng số có nghĩa.
- Không thêm feature ngoài yêu cầu.
- Không thêm abstraction/configurability cho single-use code.

## Frontend Stack

- Dùng Vue 3 + Vite + TypeScript.
- Dùng shared UI components và design tokens từ `frontend/packages/`.
- UI phải bám Figma khi Figma source có sẵn — không tự invent layout.
- Tenant context nằm ở API client/request layer.
- Dùng Pinia cho state management.
- Dùng Vue Router cho routing.

## Multi-Tenant Frontend

- Tenant context phải có trong mọi API call tenant-owned.
- Clinic Admin không được truy cập data tenant khác.
- Public Website resolve tenant từ domain/subdomain.
- Không hardcode tenant ID trong code.

## Figma Source of Truth

- UI Figma: `https://www.figma.com/design/1nbJ5XkrlDgQ3BmzpXzhCC`
- V3 active baseline (page `65:2`) là source of truth Phase 4+.
- Token V3: clinical-blue `#1E5BD6`, mint `#14B8A6`, peach `#FFB7A0`.
- Không sửa V1 (page `0:1`) hoặc V2 (page `36:2`).

## Verification

- Trước khi submit: `npm run typecheck` PASS, `npm run build` PASS.
- Với UI feature: kiểm desktop và mobile.
- Với tenant feature: kiểm cả case được phép và bị cấm.
- Ghi rõ port/environment/mode trong report test.

## Checklist Trước Khi Submit Frontend Code

- [ ] Đúng approved plan và scope.
- [ ] Tenant context có trong API calls tenant-owned.
- [ ] Không hardcode tenant ID.
- [ ] UI bám Figma source (nếu có).
- [ ] Dùng shared UI components và design tokens.
- [ ] `npm run typecheck` PASS.
- [ ] `npm run build` PASS.
- [ ] Đã report lại file sửa, kiểm tra, blocker, bước tiếp theo.
