using System.Data;
using System.Data.Common;
using System.Reflection;
using CustomerService.Application.ClinicalRecords;
using CustomerService.Infrastructure.Persistence;
using Xunit;

namespace CustomerService.Tests;

#pragma warning disable CS8764, CS8765

/// <summary>
/// Regression tests xac nhan <see cref="DapperClinicalRecordRepository"/> dung kieu tham so hop le cho Dapper.
/// </summary>
public sealed class DapperClinicalRecordRepositoryTests
{
    [Fact]
    public async Task ListAndGetRecordAsync_ExecuteWithSupportedDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var recordId = Guid.NewGuid();

        var list = await repository.ListRecordsAsync(tenantId, patientId, 20, CancellationToken.None);
        var detail = await repository.GetRecordDetailAsync(tenantId, recordId, CancellationToken.None);

        Assert.Empty(list);
        Assert.Null(detail);
        Assert.Equal(tenantId, connection.CapturedParameters["TenantId"]);
        Assert.Equal(recordId, connection.CapturedParameters["RecordId"]);
    }

    [Fact]
    public async Task UpdateAndSignRecordAsync_ConvertTimestampsToUtcDateTime()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();
        var recordId = Guid.NewGuid();
        var now = new DateTimeOffset(2026, 5, 25, 9, 30, 0, TimeSpan.Zero);

        await repository.UpdateRecordAsync(
            new UpdateClinicalRecordModel(
                tenantId,
                recordId,
                "Kham Noi",
                "BS. Nam",
                now,
                "A",
                "P",
                "S",
                "O",
                "draft",
                now),
            CancellationToken.None);

        Assert.IsType<DateTime>(connection.CapturedParameters["VisitDate"]);
        Assert.IsType<DateTime>(connection.CapturedParameters["NowUtc"]);

        await repository.SignRecordAsync(
            new SignClinicalRecordModel(tenantId, recordId, "BS. Nam", now),
            CancellationToken.None);

        Assert.IsType<DateTime>(connection.CapturedParameters["SignedAtUtc"]);
    }

    private static DapperClinicalRecordRepository CreateRepository(CapturingDbConnection connection)
    {
        var constructor = typeof(DapperClinicalRecordRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperClinicalRecordRepository>(constructor.Invoke([(Func<IDbConnection>)(() => connection)]));
    }

    private sealed class CapturingDbConnection : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public IReadOnlyDictionary<string, object?> CapturedParameters { get; private set; } =
            new Dictionary<string, object?>();

        public override string? ConnectionString { get; set; } = string.Empty;
        public override string Database => "test";
        public override string DataSource => "test";
        public override string ServerVersion => "test";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            new CapturingDbTransaction(this, isolationLevel);

        protected override DbCommand CreateDbCommand() => new CapturingDbCommand(this);

        internal void Capture(CapturingDbParameterCollection parameters)
        {
            var merged = CapturedParameters.ToDictionary(item => item.Key, item => item.Value, StringComparer.Ordinal);
            foreach (var item in parameters.Items.OfType<DbParameter>())
            {
                merged[item.ParameterName.TrimStart('@')] = item.Value;
            }

            CapturedParameters = merged;
        }
    }

    private sealed class CapturingDbTransaction(CapturingDbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel { get; } = isolationLevel;
        protected override DbConnection DbConnection { get; } = connection;
        public override void Commit() { }
        public override void Rollback() { }
    }

    private sealed class CapturingDbCommand(CapturingDbConnection connection) : DbCommand
    {
        private readonly CapturingDbParameterCollection _parameters = new();

        public override string? CommandText { get; set; } = string.Empty;
        public override int CommandTimeout { get; set; }
        public override CommandType CommandType { get; set; }
        public override bool DesignTimeVisible { get; set; }
        public override UpdateRowSource UpdatedRowSource { get; set; }
        protected override DbConnection? DbConnection { get; set; } = connection;
        protected override DbParameterCollection DbParameterCollection => _parameters;
        protected override DbTransaction? DbTransaction { get; set; }

        public override void Cancel() { }
        public override void Prepare() { }

        public override int ExecuteNonQuery()
        {
            connection.Capture(_parameters);
            return 0;
        }

        public override object? ExecuteScalar()
        {
            connection.Capture(_parameters);
            return null;
        }

        protected override DbParameter CreateDbParameter() => new CapturingDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            connection.Capture(_parameters);
            return new DataTable().CreateDataReader();
        }
    }

    private sealed class CapturingDbParameter : DbParameter
    {
        public override DbType DbType { get; set; }
        public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;
        public override bool IsNullable { get; set; }
        public override string? ParameterName { get; set; } = string.Empty;
        public override string? SourceColumn { get; set; } = string.Empty;
        public override object? Value { get; set; }
        public override bool SourceColumnNullMapping { get; set; }
        public override int Size { get; set; }
        public override void ResetDbType() { }
    }

    private sealed class CapturingDbParameterCollection : DbParameterCollection
    {
        public List<object> Items { get; } = [];
        public override int Count => Items.Count;
        public override object SyncRoot => this;
        public override int Add(object value) { Items.Add(value); return Items.Count - 1; }
        public override void AddRange(Array values) { foreach (var value in values) Add(value!); }
        public override void Clear() => Items.Clear();
        public override bool Contains(object value) => Items.Contains(value);
        public override bool Contains(string value) => Items.OfType<DbParameter>().Any(p => p.ParameterName == value);
        public override void CopyTo(Array array, int index) => Items.ToArray().CopyTo(array, index);
        public override System.Collections.IEnumerator GetEnumerator() => Items.GetEnumerator();
        public override int IndexOf(object value) => Items.IndexOf(value);
        public override int IndexOf(string parameterName) => Items.FindIndex(i => i is DbParameter p && p.ParameterName == parameterName);
        public override void Insert(int index, object value) => Items.Insert(index, value);
        public override void Remove(object value) => Items.Remove(value);
        public override void RemoveAt(int index) => Items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { var idx = IndexOf(parameterName); if (idx >= 0) RemoveAt(idx); }
        protected override DbParameter GetParameter(int index) => (DbParameter)Items[index];
        protected override DbParameter GetParameter(string parameterName) => Items.OfType<DbParameter>().Single(p => p.ParameterName == parameterName);
        protected override void SetParameter(int index, DbParameter value) => Items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value)
        {
            var idx = IndexOf(parameterName);
            if (idx >= 0) { Items[idx] = value; return; }
            Add(value);
        }
    }
}
