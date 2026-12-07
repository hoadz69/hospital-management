using System.Data;
using System.Data.Common;
using System.Reflection;
using NotificationService.Infrastructure.Persistence;
using Xunit;

namespace NotificationService.Tests;

#pragma warning disable CS8764, CS8765

/// <summary>
/// Regression tests xác nhận <see cref="DapperTenantNotificationRepository"/> materialize mọi cột <c>timestamptz</c>
/// (Npgsql trả về <see cref="DateTime"/>) sang <see cref="DateTimeOffset"/> UTC qua private parameterless Row DTOs.
/// </summary>
public sealed class DapperTenantNotificationRepositoryTests
{
    /// <summary>
    /// Xác nhận ListInboxAsync materialize cả dòng đã đọc (ReadAtUtc có giá trị) và chưa đọc (DBNull).
    /// </summary>
    /// <returns>Task hoàn tất sau khi xác minh inbox materialization.</returns>
    [Fact]
    public async Task ListInboxAsync_MaterializesDateTimeColumnsWithNullableReadAt()
    {
        var tenantId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc);
        var readAt = new DateTime(2026, 12, 7, 2, 30, 0, DateTimeKind.Utc);
        var repository = CreateRepository(() => CreateInboxReader(tenantId, createdAt, readAt));

        var result = await repository.ListInboxAsync(tenantId, null, false, 20, CancellationToken.None);

        Assert.Equal(2, result.Total);
        Assert.Equal(1, result.Unread);
        Assert.Equal(2, result.Items.Count);
        Assert.Null(result.Items[0].ReadAtUtc);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), result.Items[0].CreatedAtUtc);
        Assert.Equal(new DateTimeOffset(readAt, TimeSpan.Zero), result.Items[1].ReadAtUtc);
    }

    /// <summary>
    /// Xác nhận ListTestProbesAsync materialize CreatedAtUtc kiểu DateTime sang DateTimeOffset UTC.
    /// </summary>
    /// <returns>Task hoàn tất sau khi xác minh test probe materialization.</returns>
    [Fact]
    public async Task ListTestProbesAsync_MaterializesDateTimeCreatedAtUtc()
    {
        var tenantId = Guid.NewGuid();
        var probeId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 3, 0, 0, DateTimeKind.Utc);
        var repository = CreateRepository(() => CreateTestProbeReader(probeId, tenantId, createdAt));

        var result = await repository.ListTestProbesAsync(tenantId, 10, CancellationToken.None);

        Assert.Equal(1, result.Total);
        var probe = Assert.Single(result.Items);
        Assert.Equal(probeId, probe.Id);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), probe.CreatedAtUtc);
        Assert.Equal(["in-app", "email"], probe.Channels);
    }

    /// <summary>
    /// Xác nhận ListDeliveryOutboxAsync, GetDeliveryOutboxAsync, RetryDeliveryOutboxAsync và CancelDeliveryOutboxAsync
    /// đều materialize CreatedAtUtc kiểu DateTime sang DateTimeOffset UTC.
    /// </summary>
    /// <returns>Task hoàn tất sau khi xác minh các query outbox item.</returns>
    [Fact]
    public async Task DeliveryOutboxItemQueries_MaterializeDateTimeColumns()
    {
        var tenantId = Guid.NewGuid();
        var outboxId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 4, 0, 0, DateTimeKind.Utc);

        var listRepo = CreateRepository(() => CreateOutboxListReader(outboxId, tenantId, sourceId, createdAt));
        var listResult = await listRepo.ListDeliveryOutboxAsync(
            tenantId, 10, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, CancellationToken.None);
        Assert.Equal(1, listResult.Total);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), Assert.Single(listResult.Items).CreatedAtUtc);

        var singleRepo = CreateRepository(() => CreateOutboxTable(outboxId, tenantId, sourceId, createdAt).CreateDataReader());
        var fetched = await singleRepo.GetDeliveryOutboxAsync(tenantId, outboxId, CancellationToken.None);
        var retried = await singleRepo.RetryDeliveryOutboxAsync(tenantId, outboxId, "admin", "Retry", CancellationToken.None);
        var cancelled = await singleRepo.CancelDeliveryOutboxAsync(tenantId, outboxId, "admin", "Cancel", CancellationToken.None);

        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), fetched!.CreatedAtUtc);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), retried!.CreatedAtUtc);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), cancelled!.CreatedAtUtc);
    }

    /// <summary>
    /// Xác nhận GetDeliveryOutboxDetailAsync materialize ProviderPayloadJson và CreatedAtUtc kiểu DateTime.
    /// </summary>
    /// <returns>Task hoàn tất sau khi xác minh chi tiết outbox.</returns>
    [Fact]
    public async Task GetDeliveryOutboxDetailAsync_MaterializesDateTimeColumn()
    {
        var tenantId = Guid.NewGuid();
        var outboxId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 5, 0, 0, DateTimeKind.Utc);
        var repository = CreateRepository(() => CreateOutboxDetailTable(outboxId, tenantId, sourceId, createdAt).CreateDataReader());

        var detail = await repository.GetDeliveryOutboxDetailAsync(tenantId, outboxId, CancellationToken.None);

        Assert.NotNull(detail);
        Assert.Equal(outboxId, detail!.Id);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), detail.CreatedAtUtc);
        Assert.Equal("{\"event\":\"booking-created\"}", detail.ProviderPayloadJson);
    }

    /// <summary>
    /// Xác nhận GetDeliveryOutboxSummaryAsync hoạt động với cả timestamp null (bảng rỗng) và non-null kiểu DateTime.
    /// </summary>
    /// <param name="hasTimestamps">True khi cột aggregate trả về DateTime thật; false khi trả DBNull.</param>
    /// <returns>Task hoàn tất sau khi xác minh summary outbox.</returns>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetDeliveryOutboxSummaryAsync_MaterializesNullableDateTimeAggregates(bool hasTimestamps)
    {
        var tenantId = Guid.NewGuid();
        var oldest = new DateTime(2026, 12, 6, 10, 0, 0, DateTimeKind.Utc);
        var failed = new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc);
        var repository = CreateRepository(() => CreateOutboxSummaryTable(
            tenantId,
            hasTimestamps ? oldest : null,
            hasTimestamps ? failed : null).CreateDataReader());

        var summary = await repository.GetDeliveryOutboxSummaryAsync(tenantId, CancellationToken.None);

        Assert.Equal(tenantId, summary.TenantId);
        Assert.Equal("read-model", summary.Source);
        if (hasTimestamps)
        {
            Assert.Equal(new DateTimeOffset(oldest, TimeSpan.Zero), summary.OldestQueuedAtUtc);
            Assert.Equal(new DateTimeOffset(failed, TimeSpan.Zero), summary.LastFailedAtUtc);
        }
        else
        {
            Assert.Null(summary.OldestQueuedAtUtc);
            Assert.Null(summary.LastFailedAtUtc);
        }
    }

    private static DapperTenantNotificationRepository CreateRepository(Func<DbDataReader> readerFactory)
    {
        var constructor = typeof(DapperTenantNotificationRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperTenantNotificationRepository>(
            constructor.Invoke([(Func<IDbConnection>)(() => new StubDbConnection(readerFactory))]));
    }

    private static DbDataReader CreateInboxReader(Guid tenantId, DateTime createdAt, DateTime readAt)
    {
        var dataSet = new DataSet();
        var items = new DataTable("Items");
        items.Columns.Add("Id", typeof(Guid));
        items.Columns.Add("TenantId", typeof(Guid));
        items.Columns.Add("Title", typeof(string));
        items.Columns.Add("Message", typeof(string));
        items.Columns.Add("Type", typeof(string));
        items.Columns.Add("Tone", typeof(string));
        items.Columns.Add("Icon", typeof(string));
        items.Columns.Add("IsRead", typeof(bool));
        items.Columns.Add("CreatedAtUtc", typeof(DateTime));
        items.Columns.Add("ReadAtUtc", typeof(DateTime));
        items.Columns.Add("Source", typeof(string));

        items.Rows.Add(Guid.NewGuid(), tenantId, "Lịch khám mới", "Bệnh nhân đặt khám mắt", "booking", "info", "calendar", false, createdAt, DBNull.Value, "read-model");
        items.Rows.Add(Guid.NewGuid(), tenantId, "Đã thanh toán", "Hóa đơn đã thanh toán", "payment", "success", "credit-card", true, createdAt, readAt, "read-model");
        dataSet.Tables.Add(items);

        var totalTable = new DataTable("Total");
        totalTable.Columns.Add("count", typeof(int));
        totalTable.Rows.Add(2);
        dataSet.Tables.Add(totalTable);

        var unreadTable = new DataTable("Unread");
        unreadTable.Columns.Add("count", typeof(int));
        unreadTable.Rows.Add(1);
        dataSet.Tables.Add(unreadTable);

        return dataSet.CreateDataReader();
    }

    private static DbDataReader CreateTestProbeReader(Guid probeId, Guid tenantId, DateTime createdAt)
    {
        var dataSet = new DataSet();
        var items = new DataTable("Probes");
        items.Columns.Add("Id", typeof(Guid));
        items.Columns.Add("TenantId", typeof(Guid));
        items.Columns.Add("EventId", typeof(string));
        items.Columns.Add("EventLabel", typeof(string));
        items.Columns.Add("Channels", typeof(string[]));
        items.Columns.Add("DigestMode", typeof(string));
        items.Columns.Add("QuietHoursEnabled", typeof(bool));
        items.Columns.Add("Status", typeof(string));
        items.Columns.Add("CreatedAtUtc", typeof(DateTime));
        items.Columns.Add("Source", typeof(string));

        items.Rows.Add(probeId, tenantId, "booking-created", "Đặt lịch khám mới", new[] { "in-app", "email" }, "realtime", true, "queued-provider-free", createdAt, "read-model");
        dataSet.Tables.Add(items);

        var totalTable = new DataTable("Total");
        totalTable.Columns.Add("count", typeof(int));
        totalTable.Rows.Add(1);
        dataSet.Tables.Add(totalTable);

        return dataSet.CreateDataReader();
    }

    private static DbDataReader CreateOutboxListReader(Guid outboxId, Guid tenantId, Guid sourceId, DateTime createdAt)
    {
        var dataSet = new DataSet();
        dataSet.Tables.Add(CreateOutboxTable(outboxId, tenantId, sourceId, createdAt));

        var totalTable = new DataTable("Total");
        totalTable.Columns.Add("count", typeof(int));
        totalTable.Rows.Add(1);
        dataSet.Tables.Add(totalTable);

        return dataSet.CreateDataReader();
    }

    private static DataTable CreateOutboxTable(Guid outboxId, Guid tenantId, Guid sourceId, DateTime createdAt)
    {
        var table = new DataTable("Outbox");
        table.Columns.Add("Id", typeof(Guid));
        table.Columns.Add("TenantId", typeof(Guid));
        table.Columns.Add("SourceType", typeof(string));
        table.Columns.Add("SourceId", typeof(Guid));
        table.Columns.Add("EventId", typeof(string));
        table.Columns.Add("EventLabel", typeof(string));
        table.Columns.Add("Channel", typeof(string));
        table.Columns.Add("DigestMode", typeof(string));
        table.Columns.Add("QuietHoursEnabled", typeof(bool));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("CreatedAtUtc", typeof(DateTime));
        table.Columns.Add("Source", typeof(string));

        table.Rows.Add(outboxId, tenantId, "test-probe", sourceId, "booking-created", "Đặt lịch mới", "email", "realtime", false, "queued-provider-free", createdAt, "read-model");
        return table;
    }

    private static DataTable CreateOutboxDetailTable(Guid outboxId, Guid tenantId, Guid sourceId, DateTime createdAt)
    {
        var table = CreateOutboxTable(outboxId, tenantId, sourceId, createdAt);
        table.Columns.Add("ProviderPayloadJson", typeof(string));
        table.Rows[0]["ProviderPayloadJson"] = "{\"event\":\"booking-created\"}";
        return table;
    }

    private static DataTable CreateOutboxSummaryTable(Guid tenantId, DateTime? oldestQueued, DateTime? lastFailed)
    {
        var table = new DataTable("Summary");
        table.Columns.Add("TenantId", typeof(Guid));
        table.Columns.Add("Total", typeof(int));
        table.Columns.Add("QueuedProviderFree", typeof(int));
        table.Columns.Add("Claimed", typeof(int));
        table.Columns.Add("Failed", typeof(int));
        table.Columns.Add("Sent", typeof(int));
        table.Columns.Add("Cancelled", typeof(int));
        table.Columns.Add("OldestQueuedAtUtc", typeof(DateTime));
        table.Columns.Add("LastFailedAtUtc", typeof(DateTime));
        table.Columns.Add("Source", typeof(string));

        table.Rows.Add(
            tenantId,
            oldestQueued is null ? 0 : 3,
            oldestQueued is null ? 0 : 1,
            0,
            lastFailed is null ? 0 : 1,
            oldestQueued is null ? 0 : 1,
            0,
            oldestQueued.HasValue ? oldestQueued.Value : DBNull.Value,
            lastFailed.HasValue ? lastFailed.Value : DBNull.Value,
            "read-model");

        return table;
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
