using System.Data;
using System.Data.Common;
using System.Reflection;
using ReportService.Infrastructure.Persistence;
using Xunit;

namespace ReportService.Tests;

#pragma warning disable CS8764, CS8765

/// <summary>
/// Regression tests xác nhận <see cref="DapperReportExportRepository"/> materialize cột <c>timestamptz</c>
/// (Npgsql trả về <see cref="DateTime"/>) sang <see cref="DateTimeOffset"/> UTC qua row DTO nội bộ.
/// </summary>
public sealed class DapperReportExportRepositoryTests
{
    /// <summary>
    /// Xác nhận ListExportRequestsAsync materialize nhiều dòng có CreatedAtUtc kiểu DateTime sang DateTimeOffset UTC.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra kết quả danh sách export request.</returns>
    [Fact]
    public async Task ListExportRequestsAsync_MaterializesDateTimeColumnsToUtcDateTimeOffset()
    {
        var tenantId = Guid.NewGuid();
        var exportId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 3, 15, 0, DateTimeKind.Utc);
        var connection = new StubDbConnection(() => CreateListExportReader(exportId, tenantId, createdAt));
        var repository = CreateRepository(connection);

        var result = await repository.ListExportRequestsAsync(tenantId, 10, CancellationToken.None);

        Assert.Equal(1, result.Total);
        var item = Assert.Single(result.Items);
        Assert.Equal(exportId, item.Id);
        Assert.Equal(tenantId, item.TenantId);
        Assert.Equal("overview", item.ReportKey);
        Assert.Equal("month", item.RangeKey);
        Assert.Equal("csv", item.Format);
        Assert.Equal("eye-clinic-overview.csv", item.FileName);
        Assert.Equal(12, item.MetricCount);
        Assert.Equal("recorded-provider-free", item.Status);
        Assert.Equal("admin@thucphamthuytrang.site", item.RequestedBy);
        Assert.Equal("Báo cáo định kỳ", item.AuditReason);
        Assert.Equal(new DateTimeOffset(createdAt, TimeSpan.Zero), item.CreatedAtUtc);
        Assert.Equal("read-model", item.Source);
    }

    /// <summary>
    /// Xác nhận GetExportRequestAsync materialize một dòng có CreatedAtUtc kiểu DateTime (Unspecified) sang UTC.
    /// </summary>
    /// <returns>Task hoàn tất sau khi kiểm tra chi tiết export request.</returns>
    [Fact]
    public async Task GetExportRequestAsync_MaterializesDateTimeColumnToUtcDateTimeOffset()
    {
        var tenantId = Guid.NewGuid();
        var exportId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 12, 7, 4, 30, 0, DateTimeKind.Unspecified);
        var connection = new StubDbConnection(() => CreateSingleExportTable(exportId, tenantId, createdAt).CreateDataReader());
        var repository = CreateRepository(connection);

        var item = await repository.GetExportRequestAsync(tenantId, exportId, CancellationToken.None);

        Assert.NotNull(item);
        Assert.Equal(exportId, item!.Id);
        Assert.Equal(tenantId, item.TenantId);
        Assert.Equal(new DateTimeOffset(DateTime.SpecifyKind(createdAt, DateTimeKind.Utc)), item.CreatedAtUtc);
    }

    private static DapperReportExportRepository CreateRepository(StubDbConnection connection)
    {
        var constructor = typeof(DapperReportExportRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperReportExportRepository>(constructor.Invoke([(Func<IDbConnection>)(() => connection)]));
    }

    private static DbDataReader CreateListExportReader(Guid exportId, Guid tenantId, DateTime createdAt)
    {
        var dataSet = new DataSet();
        dataSet.Tables.Add(CreateSingleExportTable(exportId, tenantId, createdAt));

        var countTable = new DataTable("Total");
        countTable.Columns.Add("count", typeof(int));
        countTable.Rows.Add(1);
        dataSet.Tables.Add(countTable);

        return dataSet.CreateDataReader();
    }

    private static DataTable CreateSingleExportTable(Guid exportId, Guid tenantId, DateTime createdAt)
    {
        var table = new DataTable("Exports");
        table.Columns.Add("Id", typeof(Guid));
        table.Columns.Add("TenantId", typeof(Guid));
        table.Columns.Add("ReportKey", typeof(string));
        table.Columns.Add("RangeKey", typeof(string));
        table.Columns.Add("Format", typeof(string));
        table.Columns.Add("FileName", typeof(string));
        table.Columns.Add("MetricCount", typeof(int));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("RequestedBy", typeof(string));
        table.Columns.Add("AuditReason", typeof(string));
        table.Columns.Add("CreatedAtUtc", typeof(DateTime));
        table.Columns.Add("Source", typeof(string));

        table.Rows.Add(
            exportId,
            tenantId,
            "overview",
            "month",
            "csv",
            "eye-clinic-overview.csv",
            12,
            "recorded-provider-free",
            "admin@thucphamthuytrang.site",
            "Báo cáo định kỳ",
            createdAt,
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
