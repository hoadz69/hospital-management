using System.Data;
using System.Data.Common;
using System.Reflection;
using BookingService.Application.Appointments;
using BookingService.Domain.Entities;
using BookingService.Infrastructure.Persistence;
using Xunit;

namespace BookingService.Tests;

#pragma warning disable CS8764, CS8765

public class DapperAppointmentRepositoryTests
{
    [Fact]
    public async Task InsertAsync_ConvertsDateAndTimesBeforeSendingDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var appointment = CreateAppointment();

        await repository.InsertAsync(appointment);

        var parameters = connection.CapturedParameters;
        Assert.IsType<DateTime>(parameters["Date"]);
        Assert.Equal(new DateTime(2026, 5, 18, 0, 0, 0), parameters["Date"]);
        Assert.IsType<TimeSpan>(parameters["StartTime"]);
        Assert.Equal(new TimeSpan(8, 30, 0), parameters["StartTime"]);
        Assert.IsType<TimeSpan>(parameters["EndTime"]);
        Assert.Equal(new TimeSpan(9, 0, 0), parameters["EndTime"]);
    }

    [Fact]
    public async Task ListByDateAsync_ConvertsDateBeforeSendingDapperParameter()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);

        await repository.ListByDateAsync(Guid.NewGuid(), new DateOnly(2026, 5, 18));

        var parameters = connection.CapturedParameters;
        Assert.IsType<DateTime>(parameters["Date"]);
        Assert.Equal(new DateTime(2026, 5, 18, 0, 0, 0), parameters["Date"]);
    }

    [Fact]
    public async Task ListByDateRangeAsync_ConvertsRangeBeforeSendingDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);

        await repository.ListByDateRangeAsync(Guid.NewGuid(), new DateOnly(2026, 5, 12), new DateOnly(2026, 5, 18));

        var parameters = connection.CapturedParameters;
        Assert.IsType<DateTime>(parameters["From"]);
        Assert.Equal(new DateTime(2026, 5, 12, 0, 0, 0), parameters["From"]);
        Assert.IsType<DateTime>(parameters["To"]);
        Assert.Equal(new DateTime(2026, 5, 18, 0, 0, 0), parameters["To"]);
    }

    [Fact]
    public async Task ListByDateRangeAsync_WithFilters_SendsFilterParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var staffId = Guid.NewGuid();
        var serviceId = Guid.NewGuid();

        await repository.ListByDateRangeAsync(
            Guid.NewGuid(),
            new DateOnly(2026, 5, 12),
            new DateOnly(2026, 5, 18),
            new AppointmentListFilter(staffId, serviceId, "confirmed"));

        var parameters = connection.CapturedParameters;
        Assert.Equal(staffId, parameters["StaffId"]);
        Assert.Equal(serviceId, parameters["ServiceId"]);
        Assert.Equal("confirmed", parameters["Status"]);
    }

    [Fact]
    public async Task HasStaffTimeConflictAsync_SendsTenantStaffDateAndTimeParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();
        var staffId = Guid.NewGuid();

        await repository.HasStaffTimeConflictAsync(
            tenantId,
            staffId,
            new DateOnly(2026, 5, 18),
            new TimeOnly(8, 45),
            new TimeOnly(9, 15));

        var parameters = connection.CapturedParameters;
        Assert.Equal(tenantId, parameters["TenantId"]);
        Assert.Equal(staffId, parameters["StaffId"]);
        Assert.Equal(new DateTime(2026, 5, 18, 0, 0, 0), parameters["Date"]);
        Assert.Equal(new TimeSpan(8, 45, 0), parameters["StartTime"]);
        Assert.Equal(new TimeSpan(9, 15, 0), parameters["EndTime"]);
    }

    [Fact]
    public async Task UpdateStatusAsync_SendsAuditParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var appointment = CreateAppointment();
        appointment.Status = "completed";
        var audit = new AppointmentStatusAuditEntry(
            Guid.NewGuid(),
            appointment.TenantId,
            appointment.Id,
            "confirmed",
            "completed",
            "clinic-admin",
            "clinic-admin.status-update",
            DateTime.UtcNow);

        await repository.UpdateStatusAsync(appointment, audit);

        var parameters = connection.CapturedParameters;
        Assert.Equal(audit.AppointmentId, parameters["AppointmentId"]);
        Assert.Equal("confirmed", parameters["PreviousStatus"]);
        Assert.Equal("completed", parameters["NewStatus"]);
        Assert.Equal("clinic-admin", parameters["RequestedBy"]);
        Assert.Equal("clinic-admin.status-update", parameters["AuditReason"]);
        Assert.True(connection.TransactionCommitted);
    }

    [Fact]
    public async Task ListAppointmentStatusAuditAsync_SendsTenantAppointmentAndLimitParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();

        await repository.ListAppointmentStatusAuditAsync(tenantId, appointmentId, 25);

        var parameters = connection.CapturedParameters;
        Assert.Equal(tenantId, parameters["TenantId"]);
        Assert.Equal(appointmentId, parameters["AppointmentId"]);
        Assert.Equal(25, parameters["Limit"]);
    }

    private static DapperAppointmentRepository CreateRepository(CapturingDbConnection connection)
    {
        var constructor = typeof(DapperAppointmentRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: new[] { typeof(Func<IDbConnection>) },
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperAppointmentRepository>(constructor.Invoke(new object[] { () => connection }));
    }

    private static AppointmentEntity CreateAppointment() => new()
    {
        Id = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        PatientName = "Runtime Patient",
        PatientPhone = "0911111111",
        ServiceId = Guid.NewGuid(),
        ServiceName = "Runtime Service",
        StaffId = Guid.NewGuid(),
        StaffName = "Runtime Doctor",
        Date = new DateOnly(2026, 5, 18),
        StartTime = new TimeOnly(8, 30),
        EndTime = new TimeOnly(9, 0),
        Status = "confirmed",
        Source = "online",
        Notes = "runtime smoke",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private sealed class CapturingDbConnection : DbConnection
    {
        private ConnectionState _state = ConnectionState.Closed;

        public IReadOnlyDictionary<string, object?> CapturedParameters { get; private set; } =
            new Dictionary<string, object?>();

        public bool TransactionCommitted { get; private set; }

        public override string? ConnectionString { get; set; } = string.Empty;

        public override string Database => "test";

        public override string DataSource => "test";

        public override string ServerVersion => "test";

        public override ConnectionState State => _state;

        public override void ChangeDatabase(string databaseName)
        {
        }

        public override void Close() => _state = ConnectionState.Closed;

        public override void Open() => _state = ConnectionState.Open;

        protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
            new CapturingDbTransaction(this, isolationLevel);

        protected override DbCommand CreateDbCommand() => new CapturingDbCommand(this);

        internal void Capture(CapturingDbParameterCollection parameters)
        {
            CapturedParameters = parameters.Items
                .OfType<DbParameter>()
                .ToDictionary(
                    parameter => parameter.ParameterName.TrimStart('@'),
                    parameter => parameter.Value);
        }

        internal void MarkCommitted() => TransactionCommitted = true;
    }

    private sealed class CapturingDbTransaction(
        CapturingDbConnection connection,
        IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel { get; } = isolationLevel;

        protected override DbConnection DbConnection { get; } = connection;

        public override void Commit() => connection.MarkCommitted();

        public override void Rollback()
        {
        }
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

        public override void Cancel()
        {
        }

        public override int ExecuteNonQuery()
        {
            connection.Capture(_parameters);
            return 1;
        }

        public override object? ExecuteScalar()
        {
            connection.Capture(_parameters);
            return false;
        }

        public override void Prepare()
        {
        }

        protected override DbParameter CreateDbParameter() => new CapturingDbParameter();

        protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
        {
            connection.Capture(_parameters);
            return new EmptyDbDataReader();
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

        public override void ResetDbType()
        {
        }
    }

    private sealed class CapturingDbParameterCollection : DbParameterCollection
    {
        public List<object> Items { get; } = [];

        public override int Count => Items.Count;

        public override object SyncRoot => this;

        public override int Add(object value)
        {
            Items.Add(value);
            return Items.Count - 1;
        }

        public override void AddRange(Array values)
        {
            foreach (var value in values)
            {
                Add(value!);
            }
        }

        public override void Clear() => Items.Clear();

        public override bool Contains(object value) => Items.Contains(value);

        public override bool Contains(string value) => Items.OfType<DbParameter>()
            .Any(parameter => parameter.ParameterName == value);

        public override void CopyTo(Array array, int index) => Items.ToArray().CopyTo(array, index);

        public override IEnumerator<object> GetEnumerator() => Items.GetEnumerator();

        public override int IndexOf(object value) => Items.IndexOf(value);

        public override int IndexOf(string parameterName) => Items.FindIndex(item =>
            item is DbParameter parameter && parameter.ParameterName == parameterName);

        public override void Insert(int index, object value) => Items.Insert(index, value);

        public override void Remove(object value) => Items.Remove(value);

        public override void RemoveAt(int index) => Items.RemoveAt(index);

        public override void RemoveAt(string parameterName)
        {
            var index = IndexOf(parameterName);
            if (index >= 0)
            {
                RemoveAt(index);
            }
        }

        protected override DbParameter GetParameter(int index) => (DbParameter)Items[index];

        protected override DbParameter GetParameter(string parameterName) =>
            Items.OfType<DbParameter>().Single(parameter => parameter.ParameterName == parameterName);

        protected override void SetParameter(int index, DbParameter value) => Items[index] = value;

        protected override void SetParameter(string parameterName, DbParameter value)
        {
            var index = IndexOf(parameterName);
            if (index >= 0)
            {
                Items[index] = value;
                return;
            }

            Add(value);
        }
    }

    private sealed class EmptyDbDataReader : DbDataReader
    {
        public override object this[int ordinal] => throw new IndexOutOfRangeException();

        public override object this[string name] => throw new IndexOutOfRangeException();

        public override int Depth => 0;

        public override int FieldCount => 0;

        public override bool HasRows => false;

        public override bool IsClosed => false;

        public override int RecordsAffected => 0;

        public override bool GetBoolean(int ordinal) => throw new IndexOutOfRangeException();

        public override byte GetByte(int ordinal) => throw new IndexOutOfRangeException();

        public override long GetBytes(int ordinal, long dataOffset, byte[]? buffer, int bufferOffset, int length) => 0;

        public override char GetChar(int ordinal) => throw new IndexOutOfRangeException();

        public override long GetChars(int ordinal, long dataOffset, char[]? buffer, int bufferOffset, int length) => 0;

        public override string GetDataTypeName(int ordinal) => throw new IndexOutOfRangeException();

        public override DateTime GetDateTime(int ordinal) => throw new IndexOutOfRangeException();

        public override decimal GetDecimal(int ordinal) => throw new IndexOutOfRangeException();

        public override double GetDouble(int ordinal) => throw new IndexOutOfRangeException();

        public override Type GetFieldType(int ordinal) => throw new IndexOutOfRangeException();

        public override float GetFloat(int ordinal) => throw new IndexOutOfRangeException();

        public override Guid GetGuid(int ordinal) => throw new IndexOutOfRangeException();

        public override short GetInt16(int ordinal) => throw new IndexOutOfRangeException();

        public override int GetInt32(int ordinal) => throw new IndexOutOfRangeException();

        public override long GetInt64(int ordinal) => throw new IndexOutOfRangeException();

        public override string GetName(int ordinal) => throw new IndexOutOfRangeException();

        public override int GetOrdinal(string name) => throw new IndexOutOfRangeException();

        public override string GetString(int ordinal) => throw new IndexOutOfRangeException();

        public override object GetValue(int ordinal) => throw new IndexOutOfRangeException();

        public override int GetValues(object[] values) => 0;

        public override bool IsDBNull(int ordinal) => throw new IndexOutOfRangeException();

        public override bool NextResult() => false;

        public override bool Read() => false;

        public override IEnumerator<object> GetEnumerator() => Enumerable.Empty<object>().GetEnumerator();
    }
}
