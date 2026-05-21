# Ke Hoach Backend/DevOps - Living Active Plan

Ngay cap nhat: 2026-05-21

File nay la active plan ngan. Khong append full history/log/diff vao day. History cu: `temp/archive/plan.backend.history.md`; dashboard lane: `docs/current-task.backend.md`.

## Current Active Slice

**No active implementation slice approved.**

Next backend decision:
- ACME staging can resume only after real gitignored operator values exist: ACME account email, non-placeholder tenant GUID, public HTTP-01 host/header, issuer/store env.
- Otherwise choose the next approved Customer/Clinic Admin API slice and write scope/files/acceptance/verify here before coding.

## Completed Runtime Slice

**BE-CUS-DP-KEYRING-01**: persist Customer Service ASP.NET Data Protection key ring when configured, so patient PII encrypted before service restart remains decryptable after restart.

Status:
- Implemented `CustomerService:DataProtection:KeyRingPath` / `CustomerService__DataProtection__KeyRingPath` opt-in filesystem key-ring persistence.
- Empty/null key-ring path keeps the previous Data Protection registration behavior.
- Invalid whitespace/placeholder/relative paths fail fast with explicit `CustomerService:DataProtection:KeyRingPath` error text.
- Local verify PASS: targeted Customer data-protection tests 10/10; backend restore/build/test PASS 308/308; `git diff --check` PASS with LF/CRLF warnings only; `gitnexus detect-changes --scope all` risk LOW.
- Server-test restart smoke PASS: publish Customer Service, configure runtime key-ring outside repo, restart Customer Service, Gateway list 200, create patient 201, insurance update 200, raw DB encrypted YES, key files 1, restart Customer Service again, get 200, read-back YES, audit rows 1, cleanup PASS.

Scope:
- Backend only, Customer Service infrastructure/security config.
- Add opt-in key-ring persistence through env/config; default local/dev behavior remains current ephemeral/in-memory host defaults.
- Do not store keys, secrets, host paths, or server values in repo.

Agents:
- Lead + Backend + QA + Documentation.
- Database Agent not required: no schema/migration/persistence query change.
- DevOps Agent only needed later for server-test operator path/runtime mount values.

Allowed files:
- Modify: `backend/services/customer-service/src/CustomerService.Api/Program.cs`
- Modify: `backend/services/customer-service/src/CustomerService.Infrastructure/DependencyInjection.cs`
- Create: `backend/services/customer-service/src/CustomerService.Infrastructure/Security/CustomerDataProtectionOptions.cs`
- Create: `backend/services/customer-service/tests/CustomerService.Tests/CustomerDataProtectionOptionsTests.cs`
- Optional docs after verify: `docs/current-task.backend.md`, `temp/plan.backend.md`, `docs/current-task.md`

Out of scope:
- No database migration.
- No real key material, server path, host, connection string, token, or SSH value in repo/docs/log.
- No production ACME/certificate work.
- No frontend change unless a later UI/API contract explicitly requires it.

Implementation contract:
- Change `AddCustomerInfrastructure(this IServiceCollection services)` to `AddCustomerInfrastructure(this IServiceCollection services, IConfiguration configuration)`.
- Update `CustomerService.Api/Program.cs` to call `builder.Services.AddCustomerInfrastructure(builder.Configuration);`.
- Add options section `CustomerService:DataProtection` with env binding through `CustomerService__DataProtection__KeyRingPath`.
- `CustomerDataProtectionOptions.SectionName = "CustomerService:DataProtection"`.
- `KeyRingPath` empty/null keeps current Data Protection registration with `.SetApplicationName("ClinicSaaS.CustomerService")`.
- Non-empty `KeyRingPath` must:
  - reject whitespace-only values;
  - reject unresolved placeholders containing `<`, `>`, `${`, or `}`;
  - resolve via `Path.GetFullPath`;
  - reject relative paths after resolution guard if the configured value is not rooted;
  - create the directory;
  - call `PersistKeysToFileSystem(new DirectoryInfo(resolvedPath))`;
  - keep `.SetApplicationName("ClinicSaaS.CustomerService")`.
- Fail fast with `InvalidOperationException` and an explicit message when configured value is invalid or the directory cannot be created.

TDD plan:

1. Write failing options tests in `CustomerDataProtectionOptionsTests.cs`:
   ```csharp
   using CustomerService.Infrastructure.Security;
   using Xunit;

   namespace CustomerService.Tests;

   /// <summary>
   /// Unit test cho cấu hình Data Protection key ring của Customer Service.
   /// </summary>
   public sealed class CustomerDataProtectionOptionsTests
   {
       [Fact]
       public void Defaults_KeepKeyRingPathDisabled()
       {
           var options = new CustomerDataProtectionOptions();

           Assert.Equal("CustomerService:DataProtection", CustomerDataProtectionOptions.SectionName);
           Assert.Null(options.KeyRingPath);
           Assert.False(options.HasConfiguredKeyRingPath);
       }

       [Fact]
       public void EmptyPath_KeepKeyRingPathDisabled()
       {
           var options = new CustomerDataProtectionOptions { KeyRingPath = string.Empty };

           Assert.False(options.HasConfiguredKeyRingPath);
       }

       [Theory]
       [InlineData("   ")]
       [InlineData("<SET_KEY_RING_PATH>")]
       [InlineData("${CUSTOMER_KEY_RING_PATH}")]
       [InlineData("relative/key-ring")]
       public void Validate_RejectsUnsafeConfiguredPath(string keyRingPath)
       {
           var options = new CustomerDataProtectionOptions { KeyRingPath = keyRingPath };

           InvalidOperationException error = Assert.Throws<InvalidOperationException>(
               (Action)(() => options.ResolveKeyRingDirectory()));
           Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
       }

       [Fact]
       public void ResolveKeyRingDirectory_AcceptsAbsolutePath()
       {
           var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
           var options = new CustomerDataProtectionOptions { KeyRingPath = root };

           var directory = options.ResolveKeyRingDirectory();

           Assert.Equal(Path.GetFullPath(root), directory.FullName);
       }
   }
   ```

2. Run targeted tests and verify RED:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: FAIL because `CustomerDataProtectionOptions` does not exist.

3. Implement `CustomerDataProtectionOptions.cs`:
   ```csharp
   namespace CustomerService.Infrastructure.Security;

   /// <summary>
   /// Cấu hình key ring cho ASP.NET Data Protection của Customer Service.
   /// </summary>
   public sealed class CustomerDataProtectionOptions
   {
       /// <summary>
       /// Tên section cấu hình dùng để bind từ appsettings hoặc biến môi trường.
       /// </summary>
       public const string SectionName = "CustomerService:DataProtection";

       /// <summary>
       /// Đường dẫn absolute tới thư mục key ring được mount ngoài repo khi runtime muốn persist key.
       /// </summary>
       public string? KeyRingPath { get; init; }

       /// <summary>
       /// Cho biết runtime đã cấu hình explicit key ring path hay chưa.
       /// </summary>
       public bool HasConfiguredKeyRingPath => KeyRingPath is not null && KeyRingPath.Length > 0;

       /// <summary>
       /// Resolve và validate thư mục key ring trước khi đăng ký Data Protection.
       /// </summary>
       /// <returns>Thông tin thư mục key ring đã resolve absolute path.</returns>
       public DirectoryInfo ResolveKeyRingDirectory()
       {
           if (KeyRingPath is null)
           {
               throw new InvalidOperationException(
                   "CustomerService:DataProtection:KeyRingPath is not configured.");
           }

           if (string.IsNullOrWhiteSpace(KeyRingPath)
               || KeyRingPath.Contains('<', StringComparison.Ordinal)
               || KeyRingPath.Contains('>', StringComparison.Ordinal)
               || KeyRingPath.Contains("${", StringComparison.Ordinal)
               || KeyRingPath.Contains('}', StringComparison.Ordinal)
               || !Path.IsPathRooted(KeyRingPath))
           {
               throw new InvalidOperationException(
                   "CustomerService:DataProtection:KeyRingPath must be an absolute runtime-mounted directory path.");
           }

           return new DirectoryInfo(Path.GetFullPath(KeyRingPath));
       }
   }
   ```

4. Run targeted tests and verify GREEN:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: PASS.

5. Write failing DI tests in `CustomerDataProtectionOptionsTests.cs`:
   ```csharp
   using CustomerService.Application.Patients;
   using CustomerService.Infrastructure;
   using Microsoft.Extensions.Configuration;
   using Microsoft.Extensions.DependencyInjection;

   [Fact]
   public void AddCustomerInfrastructure_EmptyKeyRingPath_RegistersFieldProtector()
   {
       var configuration = new ConfigurationBuilder().Build();
       var services = new ServiceCollection();

       services.AddCustomerInfrastructure(configuration);
       using var provider = services.BuildServiceProvider();

       Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
   }

   [Fact]
   public void AddCustomerInfrastructure_ConfiguredKeyRingPath_CreatesDirectoryAndRegistersFieldProtector()
   {
       var root = Path.Combine(Path.GetTempPath(), $"clinic-saas-customer-dp-{Guid.NewGuid():N}");
       var configuration = new ConfigurationBuilder()
           .AddInMemoryCollection(new Dictionary<string, string?>
           {
               ["CustomerService:DataProtection:KeyRingPath"] = root
           })
           .Build();
       var services = new ServiceCollection();

       services.AddCustomerInfrastructure(configuration);
       using var provider = services.BuildServiceProvider();

       Assert.True(Directory.Exists(root));
       Assert.NotNull(provider.GetRequiredService<IPatientFieldProtector>());
   }

   [Fact]
   public void AddCustomerInfrastructure_InvalidKeyRingPath_FailsFast()
   {
       var configuration = new ConfigurationBuilder()
           .AddInMemoryCollection(new Dictionary<string, string?>
           {
               ["CustomerService:DataProtection:KeyRingPath"] = "<SET_KEY_RING_PATH>"
           })
           .Build();
       var services = new ServiceCollection();

       InvalidOperationException error = Assert.Throws<InvalidOperationException>(
           (Action)(() => services.AddCustomerInfrastructure(configuration)));
       Assert.Contains("CustomerService:DataProtection:KeyRingPath", error.Message);
   }
   ```

6. Run targeted tests and verify RED:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: FAIL because `AddCustomerInfrastructure` still has no `IConfiguration` parameter and does not bind key-ring options.

7. Implement DI:
   - Add `using Microsoft.Extensions.Configuration;`
   - Add `using Microsoft.AspNetCore.DataProtection;`
   - Bind `KeyRingPath` from `configuration[$"{CustomerDataProtectionOptions.SectionName}:KeyRingPath"]` into a new `CustomerDataProtectionOptions` instance.
   - Build `var builder = services.AddDataProtection().SetApplicationName("ClinicSaaS.CustomerService");`
   - If `options.HasConfiguredKeyRingPath`, call `var directory = options.ResolveKeyRingDirectory(); Directory.CreateDirectory(directory.FullName); builder.PersistKeysToFileSystem(directory);`
   - Keep `AddScoped<IPatientFieldProtector, DataProtectionPatientFieldProtector>();`
   - Keep `AddScoped<IPatientRepository, DapperPatientRepository>();`

8. Update API startup:
   ```csharp
   builder.Services.AddCustomerInfrastructure(builder.Configuration);
   ```

9. Run targeted tests and verify GREEN:
   ```powershell
   & 'C:\Program Files\dotnet\dotnet.exe' test backend\services\customer-service\tests\CustomerService.Tests\CustomerService.Tests.csproj --filter CustomerDataProtectionOptionsTests
   ```
   Expected: PASS.

10. Run full local backend verify:
    ```powershell
    git diff --check
    & 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
    & 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
    & 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
    gitnexus detect-changes --scope all
    ```
    Expected: PASS; GitNexus may report expected Customer Service infrastructure/security flow changes.

11. Server-test smoke only after operator provides a real gitignored key-ring path:
    ```powershell
    . .\deploy.local.ps1
    # publish/restart Customer Service with CustomerService__DataProtection__KeyRingPath set outside repo
    # create patient -> sensitive update -> restart Customer Service -> get patient -> read-back YES
    ```
    Expected: read-back remains YES after Customer Service restart; key files stay on server/runtime volume and are never committed or pasted into docs.

Acceptance criteria:
- Empty key-ring path keeps current behavior and service registration succeeds.
- Configured valid path registers Data Protection with file-system key persistence and creates the directory.
- Invalid path such as whitespace-only or path containing unresolved placeholder is rejected with explicit error.
- Backend restore/build/test PASS.
- Server-test smoke: create patient, sensitive update, restart Customer Service, get patient, read-back still YES.

Verify plan:
```powershell
git diff --check
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
gitnexus detect-changes --scope all
```

Production/staging gate:
- Production/staging still need an operator-owned mounted key-ring path decision before production rollout.

## Completed Runtime Slice - Patient Sensitive Writes

**BE-CUS-PATIENT-SECURITY-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer sensitive write contract now requires `auditReason` on insurance, emergency-contact, and medical-background updates.
- ASP.NET Data Protection field protector encrypts PII fields before repository persistence and unprotects encrypted/legacy plaintext reads.
- Migration `0005_create_patient_sensitive_field_audit_logs.sql` creates tenant-scoped audit log table.
- Repository writes patient update + audit row in one transaction.
- Frontend paired contract sends `auditReason` from Clinic Admin patient edit real API requests.

Verify:
```txt
CustomerService.Tests PASS 35/35.
Backend restore/build/test PASS 298/298.
Frontend typecheck/build PASS.
git diff --check PASS with LF/CRLF warnings only.
GitNexus detect-changes HIGH: expected Customer patient endpoint/repository flows plus GitNexus metadata changed.
Server-test PASS: Customer Service publish/restart; migrations 0001..0005 apply; Gateway smoke create 201, insurance update 200, emergency update 200, medical update 200, get 200, read-back YES, missing auditReason 400, missing tenant 400, tenant mismatch 403, wrong role 403, audit rows 3, raw DB encrypted YES, cleanup PASS.
```

**BE-CUS-PATIENT-MEDICAL-01**: Done/Verified local + server-test 2026-05-21.

Implemented:
- Customer migration `0004_add_patient_medical_background_fields.sql`.
- Patient fields: medical history chronic/surgeries/family and allergy drug/food/environmental.
- Customer `PUT /api/tenants/{tenantId}/patients/{patientId}/medical-background`.
- API Gateway forward-only route/client.

Verify:
```txt
CustomerService.Tests PASS 33/33.
ApiGateway.Tests PASS 79/79.
Backend restore/build/test PASS 296/296.
Docker compose config PASS.
Server-test PASS after runtime publish/restart: migration apply/schema 6, create 201, medical update 200, get 200, read-back YES, missing tenant 400, tenant mismatch 403, wrong role 403, cleanup PASS.
```

## Commit Plan

1. BE-CUS-PATIENT-MEDICAL-01 backend contract.
2. FE-CAD-PAT-MEDICAL-01 frontend wiring for history/allergy tabs.
3. BE-CUS-PATIENT-SECURITY-01 backend + frontend contract follow-up.
4. ACME staging env fill/readiness if real operator values exist.

No push unless owner asks.

## Blockers / Caveats

- Production/staging Data Protection key-ring persistence decision remains pending before production use.
- ACME staging still blocked by missing real gitignored operator values and must not generate account/cert material until readiness is green.
- GitNexus detect-changes can report HIGH/CRITICAL while full worktree is dirty across multiple slices; verify each commit scope before committing.

Latest ACME gate evidence 2026-05-21:
```txt
prepare-acme-staging-env.ps1 -Strict: FAIL because account email missing, VITE_CLINIC_TENANT_ID placeholder, ACME_HTTP01_PUBLIC_HOST missing.
check-acme-staging-readiness.ps1 -Strict: FAIL; runtime mounts/shared challenge probe PASS; preflight/account-key-path/public-reachability fail on missing env. ACME call and certificate generation SKIPPED.
```

## Verify Plan Before Final Report

```powershell
git diff --check
gitnexus detect-changes --scope all
& 'C:\Program Files\dotnet\dotnet.exe' restore backend\ClinicSaaS.Backend.sln
& 'C:\Program Files\dotnet\dotnet.exe' build backend\ClinicSaaS.Backend.sln --no-restore
& 'C:\Program Files\dotnet\dotnet.exe' test backend\ClinicSaaS.Backend.sln --no-build
cd frontend; npm run typecheck; npm run build
```

## Archive Index

- Backend detailed history: `docs/archive/backend-history-2026-05.md`
- Backend plan history: `temp/archive/plan.backend.history.md`
