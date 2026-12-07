using System.Data;
using System.Data.Common;
using System.Reflection;
using BillingService.Infrastructure.Persistence;
using Xunit;

namespace BillingService.Tests;

#pragma warning disable CS8764, CS8765

/// <summary>
/// Regression tests xác nhận <see cref="DapperTenantBillingOperationRequestRepository"/> materialize các summary
/// aggregate có cột <c>timestamptz</c> (Npgsql trả về <see cref="DateTime"/>) sang <see cref="DateTimeOffset"/> UTC.
/// </summary>
public sealed class DapperTenantBillingOperationRequestRepositoryTests
{
    /// <summary>
    /// Xác nhận GetSummaryAsync materialize được cả khi các mốc thời gian aggregate là DBNull hoặc DateTime.
    /// </summary>
    /// <param name="hasTimestamps">True khi bảng có dữ liệu timestamp; false khi bảng rỗng.</param>
    /// <returns>Task hoàn tất sau khi xác minh summary operation requests.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetSummaryAsync_MaterializesNullableDateTimeColumns(bool hasTimestamps)
    {
        var tenantId = Guid.NewGuid();
        var queuedAt = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc);
        var failedAt = new DateTime(2026, 12, 6, 9, 0, 0, DateTimeKind.Utc);
        var completedAt = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        var repository = CreateRepository(() =>
        {
            var table = new DataTable();
            table.Columns.Add("TenantId", typeof(Guid));
            table.Columns.Add("Total", typeof(int));
            table.Columns.Add("Queued", typeof(int));
            table.Columns.Add("Processing", typeof(int));
            table.Columns.Add("Completed", typeof(int));
            table.Columns.Add("Failed", typeof(int));
            table.Columns.Add("Cancelled", typeof(int));
            table.Columns.Add("OldestQueuedAtUtc", typeof(DateTime));
            table.Columns.Add("LatestFailedAtUtc", typeof(DateTime));
            table.Columns.Add("LatestCompletedAtUtc", typeof(DateTime));
            table.Columns.Add("Source", typeof(string));

            table.Rows.Add(
                tenantId,
                hasTimestamps ? 3 : 0,
                hasTimestamps ? 1 : 0,
                0,
                hasTimestamps ? 1 : 0,
                hasTimestamps ? 1 : 0,
                0,
                hasTimestamps ? queuedAt : DBNull.Value,
                hasTimestamps ? failedAt : DBNull.Value,
                hasTimestamps ? completedAt : DBNull.Value,
                "read-model");

            return table.CreateDataReader();
        });

        var summary = await repository.GetSummaryAsync(tenantId, CancellationToken.None);

        Assert.Equal(tenantId, summary.TenantId);
        Assert.Equal("read-model", summary.Source);
        if (hasTimestamps)
        {
            Assert.Equal(3, summary.Total);
            Assert.Equal(new DateTimeOffset(queuedAt, TimeSpan.Zero), summary.OldestQueuedAtUtc);
            Assert.Equal(new DateTimeOffset(failedAt, TimeSpan.Zero), summary.LatestFailedAtUtc);
            Assert.Equal(new DateTimeOffset(completedAt, TimeSpan.Zero), summary.LatestCompletedAtUtc);
        }
        else
        {
            Assert.Equal(0, summary.Total);
            Assert.Null(summary.OldestQueuedAtUtc);
            Assert.Null(summary.LatestFailedAtUtc);
            Assert.Null(summary.LatestCompletedAtUtc);
        }
    }

    /// <summary>
    /// Xác nhận GetRefundLedgerSummaryAsync materialize được cả khi bảng refund ledger rỗng hoặc có dữ liệu DateTime.
    /// </summary>
    /// <param name="hasTimestamps">True khi bảng có dữ liệu; false khi bảng rỗng.</param>
    /// <returns>Task hoàn tất sau khi xác minh summary refund ledger.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetRefundLedgerSummaryAsync_MaterializesNullableDateTimeColumns(bool hasTimestamps)
    {
        var tenantId = Guid.NewGuid();
        var requestedAt = new DateTime(2026, 12, 5, 11, 0, 0, DateTimeKind.Utc);
        var failedAt = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
        var settledAt = new DateTime(2026, 12, 7, 13, 0, 0, DateTimeKind.Utc);

        var repository = CreateRepository(() =>
        {
            var table = new DataTable();
            table.Columns.Add("TenantId", typeof(Guid));
            table.Columns.Add("Total", typeof(int));
            table.Columns.Add("Requested", typeof(int));
            table.Columns.Add("Processing", typeof(int));
            table.Columns.Add("Settled", typeof(int));
            table.Columns.Add("Failed", typeof(int));
            table.Columns.Add("Cancelled", typeof(int));
            table.Columns.Add("RequestedAmountTotal", typeof(decimal));
            table.Columns.Add("SettledAmountTotal", typeof(decimal));
            table.Columns.Add("FailedAmountTotal", typeof(decimal));
            table.Columns.Add("OldestRequestedAtUtc", typeof(DateTime));
            table.Columns.Add("LatestFailedAtUtc", typeof(DateTime));
            table.Columns.Add("LatestSettledAtUtc", typeof(DateTime));
            table.Columns.Add("Source", typeof(string));

            table.Rows.Add(
                tenantId,
                hasTimestamps ? 3 : 0,
                hasTimestamps ? 1 : 0,
                0,
                hasTimestamps ? 1 : 0,
                hasTimestamps ? 1 : 0,
                0,
                hasTimestamps ? 1_500_000m : 0m,
                hasTimestamps ? 500_000m : 0m,
                hasTimestamps ? 200_000m : 0m,
                hasTimestamps ? requestedAt : DBNull.Value,
                hasTimestamps ? failedAt : DBNull.Value,
                hasTimestamps ? settledAt : DBNull.Value,
                "read-model");

            return table.CreateDataReader();
        });

        var summary = await repository.GetRefundLedgerSummaryAsync(tenantId, CancellationToken.None);

        Assert.Equal(tenantId, summary.TenantId);
        Assert.Equal("read-model", summary.Source);
        if (hasTimestamps)
        {
            Assert.Equal(1_500_000m, summary.RequestedAmountTotal);
            Assert.Equal(new DateTimeOffset(requestedAt, TimeSpan.Zero), summary.OldestRequestedAtUtc);
            Assert.Equal(new DateTimeOffset(failedAt, TimeSpan.Zero), summary.LatestFailedAtUtc);
            Assert.Equal(new DateTimeOffset(settledAt, TimeSpan.Zero), summary.LatestSettledAtUtc);
        }
        else
        {
            Assert.Equal(0m, summary.RequestedAmountTotal);
            Assert.Null(summary.OldestRequestedAtUtc);
            Assert.Null(summary.LatestFailedAtUtc);
            Assert.Null(summary.LatestSettledAtUtc);
        }
    }

    /// <summary>
    /// Xác nhận GetRefundProviderOutboxSummaryAsync materialize được cả khi bảng outbox rỗng hoặc có dữ liệu DateTime.
    /// </summary>
    /// <param name="hasTimestamps">True khi bảng có dữ liệu; false khi bảng rỗng.</param>
    /// <returns>Task hoàn tất sau khi xác minh summary refund provider outbox.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetRefundProviderOutboxSummaryAsync_MaterializesNullableDateTimeColumns(bool hasTimestamps)
    {
        var tenantId = Guid.NewGuid();
        var oldestQueued = new DateTime(2026, 12, 6, 7, 0, 0, DateTimeKind.Utc);
        var latestFailed = new DateTime(2026, 12, 7, 7, 30, 0, DateTimeKind.Utc);

        var repository = CreateRepository(() =>
        {
            var table = new DataTable();
            table.Columns.Add("TenantId", typeof(Guid));
            table.Columns.Add("Total", typeof(int));
            table.Columns.Add("QueuedProviderFree", typeof(int));
            table.Columns.Add("Claimed", typeof(int));
            table.Columns.Add("Failed", typeof(int));
            table.Columns.Add("Sent", typeof(int));
            table.Columns.Add("Cancelled", typeof(int));
            table.Columns.Add("OldestQueuedAtUtc", typeof(DateTime));
            table.Columns.Add("LatestFailedAtUtc", typeof(DateTime));
            table.Columns.Add("Source", typeof(string));

            table.Rows.Add(
                tenantId,
                hasTimestamps ? 2 : 0,
                hasTimestamps ? 1 : 0,
                0,
                hasTimestamps ? 1 : 0,
                0,
                0,
                hasTimestamps ? oldestQueued : DBNull.Value,
                hasTimestamps ? latestFailed : DBNull.Value,
                "read-model");

            return table.CreateDataReader();
        });

        var summary = await repository.GetRefundProviderOutboxSummaryAsync(tenantId, CancellationToken.None);

        Assert.Equal(tenantId, summary.TenantId);
        Assert.Equal("read-model", summary.Source);
        if (hasTimestamps)
        {
            Assert.Equal(new DateTimeOffset(oldestQueued, TimeSpan.Zero), summary.OldestQueuedAtUtc);
            Assert.Equal(new DateTimeOffset(latestFailed, TimeSpan.Zero), summary.LatestFailedAtUtc);
        }
        else
        {
            Assert.Null(summary.OldestQueuedAtUtc);
            Assert.Null(summary.LatestFailedAtUtc);
        }
    }

    private static DapperTenantBillingOperationRequestRepository CreateRepository(Func<DbDataReader> readerFactory)
    {
        var constructor = typeof(DapperTenantBillingOperationRequestRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperTenantBillingOperationRequestRepository>(
            constructor.Invoke([(Func<IDbConnection>)(() => new StubDbConnection(readerFactory))]));
    }

    private sealed class StubDbConnection(Func<DbDataReader> readerFactory) : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public override string? ConnectionString { get; set; } = string.Empty;
        public override string Database => "test";
        public override string DataSource => "test";
        public override string ServerVersion => "test";
        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName) { }
        public override void Close() => _state = ConnectionState.Closed;
        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            new StubDbTransaction(this, isolationLevel);

        protected override DbCommand CreateDbCommand() => new StubDbCommand(this, readerFactory);
    }

    private sealed class StubDbTransaction(StubDbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel { get; } = isolationLevel;
        protected override DbConnection DbConnection { get; } = connection;
        public override void Commit() { }
        public override void Rollback() { }
    }

    private sealed class StubDbCommand(StubDbConnection connection, Func<DbDataReader> readerFactory) : DbCommand
    {
        private readonly StubDbParameterCollection _parameters = new();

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
        public override int ExecuteNonQuery() => 1;
        public override object? ExecuteScalar() => null;
        protected override DbParameter CreateDbParameter() => new StubDbParameter();
        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => readerFactory();
    }

    private sealed class StubDbParameter : DbParameter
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

    private sealed class StubDbParameterCollection : DbParameterCollection
    {
        private readonly List<object> _items = [];
        public override int Count => _items.Count;
        public override object SyncRoot => this;
        public override int Add(object value) { _items.Add(value); return _items.Count - 1; }
        public override void AddRange(Array values) { foreach (var value in values) Add(value!); }
        public override void Clear() => _items.Clear();
        public override bool Contains(object value) => _items.Contains(value);
        public override bool Contains(string value) => _items.OfType<DbParameter>().Any(p => p.ParameterName == value);
        public override void CopyTo(Array array, int index) => _items.ToArray().CopyTo(array, index);
        public override System.Collections.IEnumerator GetEnumerator() => _items.GetEnumerator();
        public override int IndexOf(object value) => _items.IndexOf(value);
        public override int IndexOf(string parameterName) => _items.FindIndex(i => i is DbParameter p && p.ParameterName == parameterName);
        public override void Insert(int index, object value) => _items.Insert(index, value);
        public override void Remove(object value) => _items.Remove(value);
        public override void RemoveAt(int index) => _items.RemoveAt(index);
        public override void RemoveAt(string parameterName) { var idx = IndexOf(parameterName); if (idx >= 0) RemoveAt(idx); }
        protected override DbParameter GetParameter(int index) => (DbParameter)_items[index];
        protected override DbParameter GetParameter(string parameterName) => _items.OfType<DbParameter>().Single(p => p.ParameterName == parameterName);
        protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
        protected override void SetParameter(string parameterName, DbParameter value)
        {
            var idx = IndexOf(parameterName);
            if (idx >= 0) { _items[idx] = value; return; }
            Add(value);
        }
    }
}
