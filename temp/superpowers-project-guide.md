# Huong dan dung Superpowers cho hospital-management

File nay la cheat sheet ngan de prompt Codex dung Superpowers dung cach trong repo `hospital-management`.

## Nguyen tac uu tien

Thu tu uu tien khi lam viec:

1. Yeu cau truc tiep cua owner.
2. `AGENTS.md` cua repo.
3. Superpowers skills.
4. Hanh vi mac dinh cua Codex.

Superpowers giup Codex lam viec co quy trinh. `AGENTS.md` van la luat repo: tra loi tieng Viet, doc dung lane, khong code khi chi hoi/plan/review, khong stage/commit neu owner chua yeu cau ro, va dung GitNexus khi can impact/risk.

## Keywords nen dung

| Keyword | Y nghia |
| --- | --- |
| `Dung Superpowers` | Nhac Codex kiem tra skill phu hop truoc khi lam. |
| `Dung brainstorming` | Thiet ke feature/UX/behavior, hoi ro yeu cau, chua code. |
| `Dung writing-plans` | Viet hoac cap nhat plan truoc khi implement. |
| `Dung executing-plans` | Lam theo plan da duyet. |
| `Dung systematic-debugging` | Debug theo root cause, khong doan mo. |
| `Dung verification-before-completion` | Chay verify truoc khi bao xong/pass/fixed. |
| `Dung requesting-code-review` | Review diff/code, uu tien bug/risk/test gap. |
| `Dung receiving-code-review` | Xu ly feedback review trong scope da duyet. |
| `Dung test-driven-development` | Viet test truoc cho logic quan trong hoac bug can regression test. |

## Keywords rieng cua repo

| Keyword | Y nghia |
| --- | --- |
| `Frontend lane` | Task thuoc frontend. |
| `Backend lane` | Task thuoc backend. |
| `Cross-lane` | Task cham nhieu lane hoac workflow/docs. |
| `Current Active Slice` | Chi lam slice hien tai trong active plan. |
| `Khong implement` | Chi phan tich/plan, khong sua source. |
| `Chua code` | Khong sua source. |
| `Chi review` | Review, khong sua file. |
| `Chi phan tich` | Phan tich, khong sua file. |
| `Plan da duyet` | Cho phep bat dau implement theo plan. |
| `Lam luon` | Cho phep code trong scope. |
| `Khong stage/commit` | Khong chay `git add` hoac `git commit`. |
| `Cap nhat temp/plan.frontend.md` | Plan frontend lane. |
| `Cap nhat temp/plan.backend.md` | Plan backend lane. |
| `Report theo AGENTS.md` | Ket thuc bang lane/action/files/verify/skipped/dirty/next. |

## Lo trinh cho feature moi

### 1. Brainstorm

```txt
Dung Superpowers + brainstorming. Frontend lane. Thiet ke task: <mo ta>. Chua code.
```

Ket qua mong doi: Codex doc context lien quan, hoi ro yeu cau, de xuat 2-3 cach lam, va cho owner duyet design.

### 2. Viet plan

```txt
Dung Superpowers + writing-plans. Cap nhat temp/plan.frontend.md cho Current Active Slice. Khong implement.
```

Ket qua mong doi: plan co goal, checklist, file/area lien quan, acceptance criteria, verify plan, blocker/caveat.

### 3. Implement

```txt
Plan da duyet. Dung Superpowers + executing-plans. Lam luon Current Active Slice trong temp/plan.frontend.md. Khong stage/commit.
```

Ket qua mong doi: Codex doc plan, lam dung scope, khong lan sang viec ngoai slice.

### 4. Verify

```txt
Dung verification-before-completion. Chay verify phu hop roi report theo AGENTS.md.
```

Ket qua mong doi: Codex chi bao pass/fixed khi da chay command verify va doc ket qua.

## Lo trinh cho bug

### 1. Tim root cause

```txt
Dung Superpowers + systematic-debugging. Debug loi nay: <log/mo ta>. Chua fix cho den khi co root cause.
```

Ket qua mong doi: Codex doc loi, reproduce neu co the, check recent changes, trace data flow, so sanh voi pattern dang hoat dong.

### 2. Plan fix neu scope khong nho

```txt
Dung writing-plans. Cap nhat plan fix vao temp/plan.frontend.md. Khong implement.
```

### 3. Fix khi da duyet

```txt
Plan fix da duyet. Lam luon Current Active Slice. Khong stage/commit.
```

### 4. Verify regression

```txt
Dung verification-before-completion. Verify loi goc va regression lien quan.
```

## Lo trinh cho backend/API/DB

Backend thuong can them GitNexus vi blast radius va tenant-security quan trong.

### 1. Phan tich impact

```txt
Backend lane. Dung Superpowers + GitNexus impact analysis. Kiem tra blast radius cua <symbol/API/route>. Khong code.
```

### 2. Viet plan

```txt
Dung writing-plans. Cap nhat temp/plan.backend.md cho Current Active Slice. Khong implement.
```

### 3. Implement

```txt
Plan da duyet. Lam luon Current Active Slice backend. Khong stage/commit.
```

### 4. Verify

```txt
Dung verification-before-completion. Chay test/build backend phu hop va report theo AGENTS.md.
```

## Lo trinh cho review

```txt
Chi review, khong code. Dung Superpowers + requesting-code-review. Review diff hien tai theo AGENTS.md.
```

Neu xu ly feedback:

```txt
Dung receiving-code-review. Xu ly feedback trong scope da duyet. Khong stage/commit.
```

## Prompt mau dung nhieu nhat

### Plan frontend

```txt
Dung Superpowers + writing-plans. Frontend lane. Cap nhat temp/plan.frontend.md cho Current Active Slice. Khong implement.
```

### Lam frontend

```txt
Plan da duyet. Dung Superpowers + executing-plans. Lam luon Current Active Slice trong temp/plan.frontend.md. Khong stage/commit.
```

### Plan backend

```txt
Dung Superpowers + writing-plans. Backend lane. Cap nhat temp/plan.backend.md cho Current Active Slice. Khong implement.
```

### Lam backend

```txt
Plan da duyet. Dung Superpowers + executing-plans. Lam luon Current Active Slice backend. Khong stage/commit.
```

### Debug

```txt
Dung Superpowers + systematic-debugging. Tim root cause truoc, chua fix voi.
```

### Verify

```txt
Dung verification-before-completion. Chay verify phu hop va report theo AGENTS.md.
```

## Skill nen dung nhieu nhat

Nen dung hang ngay:

- `brainstorming`
- `writing-plans`
- `executing-plans`
- `systematic-debugging`
- `verification-before-completion`

Dung khi can:

- `test-driven-development`
- `requesting-code-review`
- `receiving-code-review`

Can can than:

- `subagent-driven-development`: chi dung khi owner yeu cau ro dung subagent.
- `dispatching-parallel-agents`: chi dung task lon va co scope tach doc lap.
- `using-git-worktrees`: chi dung khi owner muon workspace/branch rieng.
- `finishing-a-development-branch`: khong dung mac dinh vi repo cam stage/commit neu owner chua yeu cau ro.

## Cong thuc ngan gon

```txt
Y tuong moi -> brainstorming
Can plan -> writing-plans
Lam theo plan -> executing-plans
Gap loi -> systematic-debugging
Truoc khi bao xong -> verification-before-completion
```

Voi repo nay, cong thuc day du nen la:

```txt
AGENTS.md kiem soat luat repo.
Superpowers kiem soat quy trinh lam viec.
Current Active Slice kiem soat scope.
Plan da duyet / Lam luon kiem soat quyen implement.
Khong stage/commit giu an toan git.
```
