using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using IdentityService.Infrastructure.Persistence;
using Xunit;

namespace IdentityService.Tests;

/// <summary>
/// Regression tests xác minh Dapper trong <see cref="DapperPatientAuthRepository"/> materialize được
/// cột `timestamptz` dưới dạng <see cref="DateTime"/> thành `DateTimeOffset` trong record.
/// </summary>
public sealed class DapperPatientAuthRepositoryTests
{
    [Fact]
    public async Task GetAccountByEmailAsync_TimestamptzAsDateTimeAndNullLastLogin_MaterializesUtcRecord()
    {
        var accountId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 6, 6, 30, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 12, 6, 6, 45, 0, DateTimeKind.Unspecified);

        var connection = new StubDbConnection(
            columns:
            [
                ("Id", typeof(Guid), accountId),
                ("TenantId", typeof(Guid), tenantId),
                ("PatientId", typeof(Guid), patientId),
                ("FullName", typeof(string), "Nguyen Van An"),
                ("Email", typeof(string), "an@clinic.vn"),
                ("Phone", typeof(string), "0901234567"),
                ("PasswordHash", typeof(string), "pbkdf2:hash"),
                ("IsVerified", typeof(bool), true),
                ("Status", typeof(string), "active"),
                ("LastLoginAtUtc", typeof(DateTime), DBNull.Value),
                ("CreatedAtUtc", typeof(DateTime), createdAt),
                ("UpdatedAtUtc", typeof(DateTime), updatedAt)
            ]);

        var repository = CreateRepository(connection);

        var account = await repository.GetAccountByEmailAsync(tenantId, "an@clinic.vn", CancellationToken.None);

        Assert.NotNull(account);
        Assert.Equal(accountId, account!.Id);
        Assert.Equal(tenantId, account.TenantId);
        Assert.Equal(patientId, account.PatientId);
        Assert.Equal("Nguyen Van An", account.FullName);
        Assert.Equal("an@clinic.vn", account.Email);
        Assert.Equal("0901234567", account.Phone);
        Assert.Equal("pbkdf2:hash", account.PasswordHash);
        Assert.True(account.IsVerified);
        Assert.Equal("active", account.Status);
        Assert.Null(account.LastLoginAtUtc);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), account.CreatedAtUtc);
        Assert.Equal(new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)), account.UpdatedAtUtc);
    }

    [Fact]
    public async Task GetAccountByIdAsync_TimestamptzAsDateTimeWithNonNullLastLogin_MaterializesUtcRecord()
    {
        var accountId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var lastLoginAt = new DateTime(2026, 12, 6, 7, 15, 0, DateTimeKind.Utc);
        var createdAt = new DateTime(2026, 12, 6, 6, 0, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 12, 6, 7, 15, 0, DateTimeKind.Utc);

        var connection = new StubDbConnection(
            columns:
            [
                ("Id", typeof(Guid), accountId),
                ("TenantId", typeof(Guid), tenantId),
                ("PatientId", typeof(Guid), DBNull.Value),
                ("FullName", typeof(string), "Tran Binh"),
                ("Email", typeof(string), "binh@clinic.vn"),
                ("Phone", typeof(string), ""),
                ("PasswordHash", typeof(string), "pbkdf2:hash2"),
                ("IsVerified", typeof(bool), false),
                ("Status", typeof(string), "pending_verification"),
                ("LastLoginAtUtc", typeof(DateTime), lastLoginAt),
                ("CreatedAtUtc", typeof(DateTime), createdAt),
                ("UpdatedAtUtc", typeof(DateTime), updatedAt)
            ]);

        var repository = CreateRepository(connection);

        var account = await repository.GetAccountByIdAsync(tenantId, accountId, CancellationToken.None);

        Assert.NotNull(account);
        Assert.Equal(accountId, account!.Id);
        Assert.Null(account.PatientId);
        Assert.Equal(new DateTimeOffset(lastLoginAt, TimeSpan.Zero), account.LastLoginAtUtc);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), account.CreatedAtUtc);
        Assert.Equal(new DateTimeOffset(updatedAt, TimeSpan.Zero), account.UpdatedAtUtc);
        Assert.Contains("id = @AccountId", connection.LastCommandText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetLatestActiveOtpChallengeAsync_TimestamptzAsDateTime_MaterializesUtcRecord()
    {
        var challengeId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var expiresAt = new DateTime(2026, 12, 6, 8, 0, 0, DateTimeKind.Utc);
        var createdAt = new DateTime(2026, 12, 6, 7, 45, 0, DateTimeKind.Unspecified);

        var connection = new StubDbConnection(
            columns:
            [
                ("Id", typeof(Guid), challengeId),
                ("TenantId", typeof(Guid), tenantId),
                ("AccountId", typeof(Guid), accountId),
                ("Recipient", typeof(string), "an@clinic.vn"),
                ("Purpose", typeof(string), "register_verify"),
                ("OtpHash", typeof(string), "sha256:otp"),
                ("ExpiresAtUtc", typeof(DateTime), expiresAt),
                ("ConsumedAtUtc", typeof(DateTime), DBNull.Value),
                ("AttemptCount", typeof(int), 2),
                ("DeliveryChannel", typeof(string), "dev-sandbox"),
                ("OutboxStatus", typeof(string), "dev-sandbox"),
                ("CreatedAtUtc", typeof(DateTime), createdAt)
            ]);

        var repository = CreateRepository(connection);

        var challenge = await repository.GetLatestActiveOtpChallengeAsync(
            tenantId,
            "an@clinic.vn",
            "register_verify",
            CancellationToken.None);

        Assert.NotNull(challenge);
        Assert.Equal(challengeId, challenge!.Id);
        Assert.Equal(tenantId, challenge.TenantId);
        Assert.Equal(accountId, challenge.AccountId);
        Assert.Equal("an@clinic.vn", challenge.Recipient);
        Assert.Equal("register_verify", challenge.Purpose);
        Assert.Equal("sha256:otp", challenge.OtpHash);
        Assert.Equal(new DateTimeOffset(expiresAt, TimeSpan.Zero), challenge.ExpiresAtUtc);
        Assert.Null(challenge.ConsumedAtUtc);
        Assert.Equal(2, challenge.AttemptCount);
        Assert.Equal("dev-sandbox", challenge.DeliveryChannel);
        Assert.Equal("dev-sandbox", challenge.OutboxStatus);
        Assert.Equal(new DateTimeOffset(DateTime.SpecifyKind(createdAt, DateTimeKind.Utc)), challenge.CreatedAtUtc);
    }

    private static DapperPatientAuthRepository CreateRepository(StubDbConnection connection)
    {
        var ctor = typeof(DapperPatientAuthRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(ctor);
        return Assert.IsType<DapperPatientAuthRepository>(ctor!.Invoke([() => connection]));
    }

    private sealed class StubDbConnection((string Name, Type Type, object Value)[] columns) : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public string LastCommandText { get; private set; } = string.Empty;

        [AllowNull]
        public override string ConnectionString { get; set; } = string.Empty;
        public override string Database => "identity_test";
        public override string DataSource => "stub";
        public override string ServerVersion => "16.0";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName)
        {
        }

        public override void Close() => _state = ConnectionState.Closed;

        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            throw new NotSupportedException();

        protected override DbCommand CreateDbCommand() => new StubDbCommand(this, columns);

        internal void RecordCommandText(string? commandText) =>
            LastCommandText = commandText ?? string.Empty;
    }

    private sealed class StubDbCommand(
        StubDbConnection connection,
        (string Name, Type Type, object Value)[] columns) : DbCommand
    {
        private readonly StubDbParameterCollection _parameters = new();

        [AllowNull]
        public override string CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; } = connection;
        protected override DbParameterCollection DbParameterCollection => _parameters;
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery() => 1;

        public override object? ExecuteScalar() => null;

        public override void Prepare()
        {
        }

        protected override DbParameter CreateDbParameter() => new StubDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            connection.RecordCommandText(CommandText);
            return new SingleRowDbDataReader(columns);
        }
    }

    private sealed class StubDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public override bool IsNullable { get; set; }
        [AllowNull]
        public override string ParameterName { get; set; } = string.Empty;
        [AllowNull]
        public override string SourceColumn { get; set; } = string.Empty;
        public override object? Value { get; set; }
        public override bool SourceColumnNullMapping { get; set; }
        public override int Size { get; set; }

        public override void ResetDbType()
        {
        }
    }

    private sealed class StubDbParameterCollection : DbParameterCollection
    {
        private readonly List<object> _items = [];

        public override int Count => _items.Count;
        public override object SyncRoot => ((ICollection)_items).SyncRoot;

        public override int Add(object value)
        {
            _items.Add(value);
            return _items.Count - 1;
        }

        public override void AddRange(Array values)
        {
            foreach (var value in values)
            {
                if (value is not null)
                {
                    _items.Add(value);
                }
            }
        }

        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains(value);
        public override bool Contains(string value) => false;
        public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
        public override IEnumerator GetEnumerator() => _items.GetEnumerator();
        public override int IndexOf(object value) => _items.IndexOf(value);
        public override int IndexOf(string parameterName) => -1;
        public override void Insert(int index, object value) => _items.Insert(index, value);
        public override void Remove(object value) => _items.Remove(value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName)
        {
        }
        protected override DbParameter GetParameter(int index) => (DbParameter)_items[index];
        protected override DbParameter GetParameter(string parameterName) => throw new NotSupportedException();
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value)
        {
        }
    }

    private sealed class SingleRowDbDataReader((string Name, Type Type, object Value)[] columns) : DbDataReader
    {
        private int _rowIndex = -1;

        public override int FieldCount => columns.Length;
        public override int Depth => 0;
        public override bool HasRows => true;
        public override bool IsClosed => false;
        public override int RecordsAffected => 0;

        public override object this[int ordinal] => columns[ordinal].Value;
        public override object this[string name] => columns[GetOrdinal(name)].Value;

        public override bool GetBoolean(int ordinal) => (bool)columns[ordinal].Value;
        public override byte GetByte(int ordinal) => (byte)columns[ordinal].Value;
        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;
        public override char GetChar(int ordinal) => (char)columns[ordinal].Value;
        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;
        public override string GetDataTypeName(int ordinal) => columns[ordinal].Type.Name;
        public override DateTime GetDateTime(int ordinal) => (DateTime)columns[ordinal].Value;
        public override decimal GetDecimal(int ordinal) => (decimal)columns[ordinal].Value;
        public override double GetDouble(int ordinal) => (double)columns[ordinal].Value;
        public override IEnumerator GetEnumerator() => new DbEnumerator(this);
        public override Type GetFieldType(int ordinal) => columns[ordinal].Type;
        public override float GetFloat(int ordinal) => (float)columns[ordinal].Value;
        public override Guid GetGuid(int ordinal) => (Guid)columns[ordinal].Value;
        public override short GetInt16(int ordinal) => (short)columns[ordinal].Value;
        public override int GetInt32(int ordinal) => (int)columns[ordinal].Value;
        public override long GetInt64(int ordinal) => (long)columns[ordinal].Value;
        public override string GetName(int ordinal) => columns[ordinal].Name;
        public override int GetOrdinal(string name)
        {
            for (var i = 0; i < columns.Length; i++)
            {
                if (string.Equals(columns[i].Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            throw new IndexOutOfRangeException($"Column '{name}' not found.");
        }
        public override string GetString(int ordinal) => (string)columns[ordinal].Value;
        public override object GetValue(int ordinal) => columns[ordinal].Value;
        public override int GetValues(object[] values)
        {
            var count = Math.Min(values.Length, columns.Length);
            for (var i = 0; i < count; i++)
            {
                values[i] = columns[i].Value;
            }
            return count;
        }
        public override bool IsDBNull(int ordinal) => columns[ordinal].Value is null or DBNull;
        public override bool NextResult() => false;
        public override bool Read()
        {
            _rowIndex++;
            return _rowIndex == 0;
        }
    }
}
