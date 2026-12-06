using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using ClinicSaaS.BuildingBlocks.Authorization;
using ClinicSaaS.BuildingBlocks.Security;
using ClinicSaaS.BuildingBlocks.Tenancy;
using ClinicSaaS.Contracts.Authorization;
using ClinicSaaS.Contracts.Identity;
using ClinicSaaS.Observability.Correlation;
using IdentityService.Api.Endpoints;
using IdentityService.Application.Auth;
using IdentityService.Application.PatientAuth;
using IdentityService.Infrastructure.Auth;
using IdentityService.Infrastructure.PatientAuth;
using IdentityService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Kiểm thử phát hành refresh token khi login, rotation nguyên tử, Dapper materialization và endpoint `/api/identity/token/refresh`.
/// </summary>
public sealed class RefreshTokenTests
{
    private const string SigningKey = "clinic-saas-refresh-test-signing-key-32bytes!";
    private const string Issuer = "clinic-saas-identity";
    private const string Audience = "clinic-saas-api";

    [Fact]
    public async Task ClinicAdminLoginHandler_WithJwtEnabledAndRefreshService_IssuesAccessAndRefreshTokens()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repo = new InMemoryRefreshTokenRepository();
        var jwtOptions = CreateJwtOptions(enabled: true);
        var refreshService = new RefreshTokenService(repo, jwtOptions);
        var tokenIssuer = new ClinicAdminJwtTokenIssuer(jwtOptions);
        var loginRepo = new StubClinicAdminLoginRepository(new ClinicAdminLoginResponse(
            tenantId,
            userId,
            "admin@clinic.local",
            RoleNames.ClinicAdmin,
            "active",
            "read-model",
            "placeholder-rbac",
            null,
            null,
            null,
            "none"));

        var handler = new ClinicAdminLoginHandler(loginRepo, tokenIssuer, refreshService);
        var result = await handler.LoginAsync(
            new ClinicAdminLoginRequest(tenantId, "admin@clinic.local", "StrongPass!2026"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("jwt-internal", result.Value!.AuthMode);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.Value.RefreshToken));

        var stored = Assert.Single(repo.Records.Values);
        Assert.Equal(tenantId, stored.TenantId);
        Assert.Equal(userId, stored.SubjectId);
        Assert.Equal(RefreshTokenSubjectTypes.ClinicAdmin, stored.SubjectType);
        Assert.NotEqual(result.Value.RefreshToken, stored.TokenHash);
    }

    [Fact]
    public async Task RefreshTokenHandler_ValidClinicAdminToken_RotatesTokenAndBlocksReuse()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var repo = new InMemoryRefreshTokenRepository();
        var jwtOptions = CreateJwtOptions(enabled: true);
        var refreshService = new RefreshTokenService(repo, jwtOptions);
        var clinicIssuer = new ClinicAdminJwtTokenIssuer(jwtOptions);
        var patientIssuer = new PatientJwtTokenIssuer(jwtOptions);

        var initialRefresh = await refreshService.IssueAsync(
            tenantId,
            userId,
            RefreshTokenSubjectTypes.ClinicAdmin,
            RoleNames.ClinicAdmin,
            CancellationToken.None);
        repo.SeedEmail(userId, "admin@clinic.local");

        var handler = new RefreshTokenHandler(repo, refreshService, clinicIssuer, patientIssuer);
        var rotated = await handler.RefreshAsync(new RefreshTokenRequest(initialRefresh.RefreshToken), CancellationToken.None);

        Assert.True(rotated.IsSuccess);
        Assert.NotNull(rotated.Value);
        Assert.False(string.IsNullOrWhiteSpace(rotated.Value!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(rotated.Value.RefreshToken));
        Assert.NotEqual(initialRefresh.RefreshToken, rotated.Value.RefreshToken);
        Assert.Equal(tenantId, rotated.Value.TenantId);
        Assert.Equal(userId, rotated.Value.SubjectId);
        Assert.Equal(RoleNames.ClinicAdmin, rotated.Value.Role);

        var principal = ValidateJwt(rotated.Value.AccessToken);
        Assert.Equal(tenantId.ToString("D"), principal.FindFirstValue("tenant_id"));
        Assert.Equal(RoleNames.ClinicAdmin, principal.FindFirstValue("role"));

        // Reusing the rotated/revoked token must fail!
        var replay = await handler.RefreshAsync(new RefreshTokenRequest(initialRefresh.RefreshToken), CancellationToken.None);
        Assert.False(replay.IsSuccess);
        Assert.Equal("identity.refresh_token.revoked", replay.Error.Code);
    }

    [Fact]
    public async Task RefreshTokenHandler_ValidPatientToken_IssuesPatientJwtWithPatientIdClaim()
    {
        var tenantId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var repo = new InMemoryRefreshTokenRepository();
        var jwtOptions = CreateJwtOptions(enabled: true);
        var refreshService = new RefreshTokenService(repo, jwtOptions);
        var clinicIssuer = new ClinicAdminJwtTokenIssuer(jwtOptions);
        var patientIssuer = new PatientJwtTokenIssuer(jwtOptions);

        var issued = await refreshService.IssueAsync(
            tenantId,
            accountId,
            RefreshTokenSubjectTypes.Patient,
            RoleNames.Patient,
            CancellationToken.None);
        repo.SeedPatient(accountId, "patient@clinic.vn", patientId);

        var handler = new RefreshTokenHandler(repo, refreshService, clinicIssuer, patientIssuer);
        var result = await handler.RefreshAsync(new RefreshTokenRequest(issued.RefreshToken), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(patientId, result.Value!.PatientId);
        Assert.Equal(RoleNames.Patient, result.Value.Role);

        var principal = ValidateJwt(result.Value.AccessToken);
        Assert.Equal(patientId.ToString("D"), principal.FindFirstValue("patient_id"));
        Assert.Equal(RoleNames.Patient, principal.FindFirstValue("role"));
    }

    [Fact]
    public async Task RefreshTokenHandler_ExpiredOrUnknownToken_ReturnsFailure()
    {
        var repo = new InMemoryRefreshTokenRepository();
        var jwtOptions = CreateJwtOptions(enabled: true);
        var refreshService = new RefreshTokenService(repo, jwtOptions);
        var handler = new RefreshTokenHandler(
            repo,
            refreshService,
            new ClinicAdminJwtTokenIssuer(jwtOptions),
            new PatientJwtTokenIssuer(jwtOptions));

        var unknown = await handler.RefreshAsync(new RefreshTokenRequest("non-existent-token"), CancellationToken.None);
        Assert.False(unknown.IsSuccess);
        Assert.Equal("identity.refresh_token.invalid", unknown.Error.Code);

        var expiredPlain = refreshService.GeneratePlaintextToken();
        await repo.CreateAsync(new RefreshTokenRecord(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            RefreshTokenSubjectTypes.ClinicAdmin,
            RoleNames.ClinicAdmin,
            refreshService.ComputeTokenHash(expiredPlain),
            DateTimeOffset.UtcNow.AddMinutes(-5),
            RevokedAtUtc: null,
            CreatedAtUtc: DateTimeOffset.UtcNow.AddHours(-1),
            Email: "expired@clinic.local"), CancellationToken.None);

        var expired = await handler.RefreshAsync(new RefreshTokenRequest(expiredPlain), CancellationToken.None);
        Assert.False(expired.IsSuccess);
        Assert.Equal("identity.refresh_token.expired", expired.Error.Code);
    }

    [Fact]
    public async Task DapperRefreshTokenRepository_GetByTokenHashAsync_MaterializesParameterlessRowAndSqlShape()
    {
        var tokenId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var subjectId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var expiresAt = new DateTime(2026, 12, 20, 12, 0, 0, DateTimeKind.Utc);
        var createdAt = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Unspecified);

        var connection = new StubDbConnection(
        [
            ("Id", typeof(Guid), tokenId),
            ("TenantId", typeof(Guid), tenantId),
            ("SubjectId", typeof(Guid), subjectId),
            ("SubjectType", typeof(string), RefreshTokenSubjectTypes.Patient),
            ("Role", typeof(string), RoleNames.Patient),
            ("TokenHash", typeof(string), "sha256-hash"),
            ("ExpiresAtUtc", typeof(DateTime), expiresAt),
            ("RevokedAtUtc", typeof(DateTime), DBNull.Value),
            ("CreatedAtUtc", typeof(DateTime), createdAt),
            ("Email", typeof(string), "patient@clinic.vn"),
            ("PatientId", typeof(Guid), patientId),
            ("SubjectStatus", typeof(string), "active")
        ]);

        var ctor = typeof(DapperRefreshTokenRepository).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [typeof(Func<IDbConnection>)],
            null)!;
        var repository = (DapperRefreshTokenRepository)ctor.Invoke([() => connection]);

        var record = await repository.GetByTokenHashAsync("sha256-hash", CancellationToken.None);

        Assert.NotNull(record);
        Assert.Equal(tokenId, record!.Id);
        Assert.Equal(tenantId, record.TenantId);
        Assert.Equal(subjectId, record.SubjectId);
        Assert.Equal(patientId, record.PatientId);
        Assert.Equal("patient@clinic.vn", record.Email);
        Assert.Null(record.RevokedAtUtc);
        Assert.Equal(new DateTimeOffset(expiresAt, TimeSpan.Zero), record.ExpiresAtUtc);
        Assert.Equal(new DateTimeOffset(DateTime.SpecifyKind(createdAt, DateTimeKind.Utc)), record.CreatedAtUtc);
        Assert.Contains("from identity.refresh_tokens", connection.LastCommandText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RefreshTokenEndpoint_HttpRoundTrip_RotatesAndRejectsReusedTokenWith401()
    {
        var repo = new InMemoryRefreshTokenRepository();
        var jwtOptions = CreateJwtOptions(enabled: true);
        var refreshService = new RefreshTokenService(repo, jwtOptions);
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var issued = await refreshService.IssueAsync(
            tenantId,
            userId,
            RefreshTokenSubjectTypes.ClinicAdmin,
            RoleNames.ClinicAdmin,
            CancellationToken.None);
        repo.SeedEmail(userId, "admin@clinic.local");

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddScoped<ITenantContextAccessor, TenantContextAccessor>();
        builder.Services.AddScoped<IUserContextAccessor, UserContextAccessor>();
        builder.Services.AddSingleton<IRefreshTokenRepository>(repo);
        builder.Services.AddSingleton<IRefreshTokenService>(refreshService);
        builder.Services.AddSingleton<IClinicAdminTokenIssuer>(new ClinicAdminJwtTokenIssuer(jwtOptions));
        builder.Services.AddSingleton<IPatientTokenIssuer>(new PatientJwtTokenIssuer(jwtOptions));
        builder.Services.AddScoped<RefreshTokenHandler>();

        var app = builder.Build();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseRouting();
        app.UseMiddleware<TenantContextMiddleware>();
        app.UseMiddleware<AuthRbacPlaceholderMiddleware>();
        app.MapRefreshTokenEndpoints();
        await app.StartAsync();

        try
        {
            using var client = app.GetTestClient();
            using var okResponse = await client.PostAsJsonAsync(
                "/api/identity/token/refresh",
                new RefreshTokenRequest(issued.RefreshToken));

            Assert.Equal(HttpStatusCode.OK, okResponse.StatusCode);
            var body = await okResponse.Content.ReadFromJsonAsync<RefreshTokenResponse>();
            Assert.NotNull(body);
            Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
            Assert.NotEqual(issued.RefreshToken, body.RefreshToken);

            using var replayResponse = await client.PostAsJsonAsync(
                "/api/identity/token/refresh",
                new RefreshTokenRequest(issued.RefreshToken));
            Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        }
        finally
        {
            await app.DisposeAsync();
        }
    }

    private static ClinicAdminJwtOptions CreateJwtOptions(bool enabled) => new()
    {
        Enabled = enabled,
        Issuer = Issuer,
        Audience = Audience,
        SigningKey = SigningKey,
        AccessTokenTtl = TimeSpan.FromMinutes(30),
        RefreshTokenTtl = TimeSpan.FromDays(14)
    };

    private static ClaimsPrincipal ValidateJwt(string token)
    {
        var handler = new JwtSecurityTokenHandler { MapInboundClaims = false };
        return handler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            },
            out _);
    }

    private sealed class StubClinicAdminLoginRepository(ClinicAdminLoginResponse? response) : IClinicAdminLoginRepository
    {
        public Task<ClinicAdminLoginResponse?> LoginAsync(ClinicAdminLoginModel model, CancellationToken cancellationToken)
            => Task.FromResult(response);
    }

    private sealed class InMemoryRefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly Dictionary<Guid, string> _emails = new();
        private readonly Dictionary<Guid, Guid> _patientIds = new();
        public Dictionary<string, RefreshTokenRecord> Records { get; } = new(StringComparer.Ordinal);

        public void SeedEmail(Guid subjectId, string email) => _emails[subjectId] = email;

        public void SeedPatient(Guid subjectId, string email, Guid patientId)
        {
            _emails[subjectId] = email;
            _patientIds[subjectId] = patientId;
        }

        public Task CreateAsync(RefreshTokenRecord record, CancellationToken cancellationToken)
        {
            Records[record.TokenHash] = Enrich(record);
            return Task.CompletedTask;
        }

        public Task<RefreshTokenRecord?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
        {
            Records.TryGetValue(tokenHash, out var record);
            return Task.FromResult(record is null ? null : Enrich(record));
        }

        public Task<bool> RotateAsync(
            Guid oldTokenId,
            RefreshTokenRecord replacement,
            DateTimeOffset revokedAtUtc,
            CancellationToken cancellationToken)
        {
            var existingEntry = Records.Values.FirstOrDefault(r => r.Id == oldTokenId);
            if (existingEntry is null || existingEntry.RevokedAtUtc is not null)
            {
                return Task.FromResult(false);
            }

            Records[existingEntry.TokenHash] = existingEntry with { RevokedAtUtc = revokedAtUtc };
            Records[replacement.TokenHash] = Enrich(replacement);
            return Task.FromResult(true);
        }

        private RefreshTokenRecord Enrich(RefreshTokenRecord record) => record with
        {
            Email = record.Email ?? (_emails.TryGetValue(record.SubjectId, out var email) ? email : null),
            PatientId = record.PatientId ?? (_patientIds.TryGetValue(record.SubjectId, out var pid) ? pid : null)
        };
    }

    private sealed class StubDbConnection(IReadOnlyList<(string Name, Type Type, object Value)> columns) : DbConnection
    {
        public string? LastCommandText { get; set; }
        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "clinic_saas_test";
        public override string DataSource => "stub";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => ConnectionState.Open;
        public override void ChangeDatabase(string databaseName) { }
        public override void Close() { }
        public override void Open() { }
        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();
        protected override DbCommand CreateDbCommand() => new StubDbCommand(this, columns);
    }

    private sealed class StubDbCommand(StubDbConnection conn, IReadOnlyList<(string Name, Type Type, object Value)> columns) : DbCommand
    {
        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; } = CommandType.Text;
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; } = conn;
        protected override DbParameterCollection DbParameterCollection { get; } = new StubParameterCollection();
        protected override DbTransaction? DbTransaction { get; set; }
        public override void Cancel() { }
        public override int ExecuteNonQuery() => 1;
        public override object? ExecuteScalar() => null;
        public override void Prepare() { }
        protected override DbParameter CreateDbParameter() => new StubParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            conn.LastCommandText = CommandText;
            return new StubDataReader(columns);
        }
    }

    private sealed class StubDataReader(IReadOnlyList<(string Name, Type Type, object Value)> columns) : DbDataReader
    {
        private bool _read;
        public override int FieldCount => columns.Count;
        public override bool HasRows => true;
        public override bool IsClosed => false;
        public override int RecordsAffected => 0;
        public override int Depth => 0;
        public override object this[int ordinal] => columns[ordinal].Value;
        public override object this[string name] => columns[GetOrdinal(name)].Value;
        public override bool Read()
        {
            if (_read) return false;
            _read = true;
            return true;
        }
        public override Task<bool> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(Read());
        public override string GetName(int ordinal) => columns[ordinal].Name;
        public override int GetOrdinal(string name)
        {
            for (var i = 0; i < columns.Count; i++)
                if (string.Equals(columns[i].Name, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            throw new IndexOutOfRangeException(name);
        }
        public override Type GetFieldType(int ordinal) => columns[ordinal].Type;
        public override string GetDataTypeName(int ordinal) => columns[ordinal].Type.Name;
        public override object GetValue(int ordinal) => columns[ordinal].Value;
        public override int GetValues(object[] values)
        {
            var count = Math.Min(values.Length, columns.Count);
            for (var i = 0; i < count; i++) values[i] = columns[i].Value;
            return count;
        }
        public override bool IsDBNull(int ordinal) => columns[ordinal].Value is DBNull;
        public override bool GetBoolean(int ordinal) => (bool)columns[ordinal].Value;
        public override byte GetByte(int ordinal) => (byte)columns[ordinal].Value;
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
        public override char GetChar(int ordinal) => (char)columns[ordinal].Value;
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
        public override DateTime GetDateTime(int ordinal) => (DateTime)columns[ordinal].Value;
        public override decimal GetDecimal(int ordinal) => (decimal)columns[ordinal].Value;
        public override double GetDouble(int ordinal) => (double)columns[ordinal].Value;
        public override float GetFloat(int ordinal) => (float)columns[ordinal].Value;
        public override Guid GetGuid(int ordinal) => (Guid)columns[ordinal].Value;
        public override short GetInt16(int ordinal) => (short)columns[ordinal].Value;
        public override int GetInt32(int ordinal) => (int)columns[ordinal].Value;
        public override long GetInt64(int ordinal) => (long)columns[ordinal].Value;
        public override string GetString(int ordinal) => (string)columns[ordinal].Value;
        public override bool NextResult() => false;
        public override IEnumerator GetEnumerator() => Array.Empty<object>().GetEnumerator();
    }

    private sealed class StubParameter : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; }
        public override bool IsNullable { get; set; }
        [AllowNull]
        public override string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public override string SourceColumn { get; set; } = string.Empty;
        public override object? Value { get; set; }
        public override bool SourceColumnNullMapping { get; set; }
        public override int Size { get; set; }
        public override void ResetDbType() { }
    }

    private sealed class StubParameterCollection : DbParameterCollection
    {
        private readonly List<object> _items = [];
        public override int Count => _items.Count;
        public override object SyncRoot => _items;
        public override int Add(object value) { _items.Add(value); return _items.Count - 1; }
        public override void AddRange(Array values) { foreach (var v in values) _items.Add(v); }
        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains(value);
        public override bool Contains(string value) => false;
        public override void CopyTo(Array array, int index) { }
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        protected override DbParameter GetParameter(int index) => (DbParameter)_items[index];
        protected override DbParameter GetParameter(string parameterName) => throw new NotSupportedException();
        public override int IndexOf(object value) => _items.IndexOf(value);
        public override int IndexOf(string parameterName) => -1;
        public override void Insert(int index, object value) => _items.Insert(index, value);
        public override void Remove(object value) => _items.Remove(value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { }
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value) { }
    }
}
