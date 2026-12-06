using System.Data;
using System.Data.Common;
using System.Reflection;
using BillingService.Application.ClinicBilling;
using BillingService.Infrastructure.Persistence;
using ClinicSaaS.Contracts.Billing;
using Xunit;

namespace BillingService.Tests;

#pragma warning disable CS8764, CS8765

/// <summary>
/// Regression tests xac nhan <see cref="DapperClinicBillingRepository"/> convert DateOnly sang DateTime cho Dapper parameters.
/// </summary>
public sealed class DapperClinicBillingRepositoryTests
{
    [Fact]
    public async Task GetRevenueSummaryAsync_ConvertsStartDateFromDateOnlyToDateTime()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();

        var summary = await repository.GetRevenueSummaryAsync(tenantId, ClinicRevenueRangeCodes.Range30d, CancellationToken.None);

        Assert.Equal(tenantId, summary.TenantId);
        Assert.Equal(ClinicRevenueRangeCodes.Range30d, summary.Range);
        Assert.True(connection.CapturedParameters.TryGetValue("StartDate", out var startDate));
        Assert.IsType<DateTime>(startDate);
        Assert.True(connection.CapturedParameters.TryGetValue("StartUtc", out var startUtc));
        Assert.IsType<DateTime>(startUtc);
    }

    [Fact]
    public async Task CreateInvoiceAsync_ConvertsIssuedDateAndDueDateFromDateOnlyToDateTime()
    {
        var tenantId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var issuedDate = new DateOnly(2026, 5, 20);
        var dueDate = new DateOnly(2026, 5, 27);
        var now = new DateTimeOffset(2026, 5, 20, 8, 0, 0, TimeSpan.Zero);

        var connection = new CapturingDbConnection(() => CreateSingleInvoiceReader(invoiceId, tenantId, issuedDate, dueDate, now.UtcDateTime));
        var repository = CreateRepository(connection);

        var created = await repository.CreateInvoiceAsync(
            new CreateClinicInvoiceModel(
                invoiceId,
                tenantId,
                "INV-2026-0001",
                null,
                "Nguyen Minh Anh",
                null,
                issuedDate,
                dueDate,
                500_000,
                0,
                500_000,
                [new ClinicInvoiceLineItemDto("Kham Noi", 1, 500_000, 500_000)],
                "Ghi chu",
                now),
            CancellationToken.None);

        Assert.Equal(invoiceId, created.Id);
        Assert.Equal(issuedDate, created.IssuedDate);
        Assert.Equal(dueDate, created.DueDate);
        Assert.IsType<DateTime>(connection.CapturedParameters["IssuedDate"]);
        Assert.Equal(new DateTime(2026, 5, 20, 0, 0, 0), connection.CapturedParameters["IssuedDate"]);
        Assert.IsType<DateTime>(connection.CapturedParameters["DueDate"]);
        Assert.Equal(new DateTime(2026, 5, 27, 0, 0, 0), connection.CapturedParameters["DueDate"]);
        Assert.IsType<DateTime>(connection.CapturedParameters["NowUtc"]);
    }

    [Fact]
    public async Task ListInvoicesAndPaymentsAsync_ExecuteWithValidDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();

        var invoices = await repository.ListInvoicesAsync(tenantId, "pending", "INV", 20, CancellationToken.None);
        var payments = await repository.ListPaymentsAsync(tenantId, "matched", 20, CancellationToken.None);

        Assert.Empty(invoices);
        Assert.Empty(payments);
        Assert.Equal(tenantId, connection.CapturedParameters["TenantId"]);
        Assert.Equal(20, connection.CapturedParameters["Limit"]);
    }

    private static DapperClinicBillingRepository CreateRepository(CapturingDbConnection connection)
    {
        var constructor = typeof(DapperClinicBillingRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: [typeof(Func<IDbConnection>)],
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperClinicBillingRepository>(constructor.Invoke([(Func<IDbConnection>)(() => connection)]));
    }

    private static DbDataReader CreateSingleInvoiceReader(
        Guid invoiceId,
        Guid tenantId,
        DateOnly issuedDate,
        DateOnly? dueDate,
        DateTime nowUtc)
    {
        var table = new DataTable();
        table.Columns.Add("Id", typeof(Guid));
        table.Columns.Add("TenantId", typeof(Guid));
        table.Columns.Add("InvoiceNumber", typeof(string));
        table.Columns.Add("PatientId", typeof(Guid));
        table.Columns.Add("PatientName", typeof(string));
        table.Columns.Add("AppointmentId", typeof(Guid));
        table.Columns.Add("IssuedDate", typeof(DateOnly));
        table.Columns.Add("DueDate", typeof(DateOnly));
        table.Columns.Add("SubtotalVnd", typeof(long));
        table.Columns.Add("DiscountVnd", typeof(long));
        table.Columns.Add("TotalVnd", typeof(long));
        table.Columns.Add("PaidVnd", typeof(long));
        table.Columns.Add("Status", typeof(string));
        table.Columns.Add("LineItemsJson", typeof(string));
        table.Columns.Add("Notes", typeof(string));
        table.Columns.Add("CreatedAtUtc", typeof(DateTime));
        table.Columns.Add("UpdatedAtUtc", typeof(DateTime));

        table.Rows.Add(
            invoiceId,
            tenantId,
            "INV-2026-0001",
            DBNull.Value,
            "Nguyen Minh Anh",
            DBNull.Value,
            issuedDate,
            dueDate.HasValue ? dueDate.Value : DBNull.Value,
            500_000L,
            0L,
            500_000L,
            0L,
            ClinicInvoiceStatusCodes.Pending,
            "[]",
            "Ghi chu",
            nowUtc,
            nowUtc);

        return table.CreateDataReader();
    }

    private sealed class CapturingDbConnection(Func<DbDataReader>? readerFactory = null) : DbConnection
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

        protected override DbCommand CreateDbCommand() => new CapturingDbCommand(this, readerFactory);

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

    private sealed class CapturingDbCommand(CapturingDbConnection connection, Func<DbDataReader>? readerFactory) : DbCommand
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
            return 1;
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
            return readerFactory?.Invoke() ?? new DataTable().CreateDataReader();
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
