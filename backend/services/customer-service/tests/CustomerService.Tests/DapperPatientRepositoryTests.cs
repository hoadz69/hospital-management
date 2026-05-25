using System.Data;
using System.Data.Common;
using System.Reflection;
using CustomerService.Application.Patients;
using CustomerService.Domain.Entities;
using CustomerService.Infrastructure.Persistence;
using Xunit;

namespace CustomerService.Tests;

#pragma warning disable CS8764, CS8765

public class DapperPatientRepositoryTests
{
    [Fact]
    public async Task InsertAsync_ConvertsDateOfBirthBeforeSendingDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var patient = CreatePatient();

        await repository.InsertAsync(patient);

        var dateOfBirth = connection.CapturedParameters["DateOfBirth"];
        Assert.IsType<DateTime>(dateOfBirth);
        Assert.Equal(new DateTime(1990, 5, 15, 0, 0, 0), dateOfBirth);
    }

    [Fact]
    public async Task UpdateAsync_ConvertsDateOfBirthBeforeSendingDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var patient = CreatePatient();

        await repository.UpdateAsync(patient);

        var dateOfBirth = connection.CapturedParameters["DateOfBirth"];
        Assert.IsType<DateTime>(dateOfBirth);
        Assert.Equal(new DateTime(1990, 5, 15, 0, 0, 0), dateOfBirth);
    }

    [Fact]
    public async Task UpdateInsuranceAsync_ConvertsInsuranceExpiryBeforeSendingDapperParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var patient = CreatePatient();
        patient.InsuranceExpiresAt = new DateOnly(2027, 12, 31);

        await repository.UpdateInsuranceAsync(patient, CreateSensitiveWriteContext("insurance.update", ["insurance_policy_code"]));

        var expiresAt = connection.CapturedParameters["InsuranceExpiresAt"];
        Assert.IsType<DateTime>(expiresAt);
        Assert.Equal(new DateTime(2027, 12, 31, 0, 0, 0), expiresAt);
    }

    [Fact]
    public async Task UpdateEmergencyContactAsync_SendsEmergencyContactParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var patient = CreatePatient();
        patient.EmergencyContactName = "Nguyen Minh Anh";
        patient.EmergencyContactRelationship = "Nguoi than";
        patient.EmergencyContactPhone = "0901000222";

        await repository.UpdateEmergencyContactAsync(patient, CreateSensitiveWriteContext("emergency-contact.update", ["emergency_contact_phone"]));

        Assert.Equal("enc:v1:Nguyen Minh Anh", connection.CapturedParameters["EmergencyContactName"]);
        Assert.Equal("enc:v1:Nguoi than", connection.CapturedParameters["EmergencyContactRelationship"]);
        Assert.Equal("enc:v1:0901000222", connection.CapturedParameters["EmergencyContactPhone"]);
    }

    [Fact]
    public async Task UpdateMedicalBackgroundAsync_SendsHistoryAndAllergyParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var patient = CreatePatient();
        patient.MedicalHistoryChronic = "Tang huyet ap";
        patient.MedicalHistorySurgeries = "Mo ruot thua 2020";
        patient.MedicalHistoryFamily = "Me dai thao duong";
        patient.AllergyDrug = "Penicillin";
        patient.AllergyFood = "Hai san";
        patient.AllergyEnvironmental = "Phan hoa";

        await repository.UpdateMedicalBackgroundAsync(
            patient,
            CreateSensitiveWriteContext("medical-background.update", ["medical_history_chronic", "allergy_drug"]));

        Assert.Equal("enc:v1:Tang huyet ap", connection.CapturedParameters["MedicalHistoryChronic"]);
        Assert.Equal("enc:v1:Mo ruot thua 2020", connection.CapturedParameters["MedicalHistorySurgeries"]);
        Assert.Equal("enc:v1:Me dai thao duong", connection.CapturedParameters["MedicalHistoryFamily"]);
        Assert.Equal("enc:v1:Penicillin", connection.CapturedParameters["AllergyDrug"]);
        Assert.Equal("enc:v1:Hai san", connection.CapturedParameters["AllergyFood"]);
        Assert.Equal("enc:v1:Phan hoa", connection.CapturedParameters["AllergyEnvironmental"]);
        Assert.Equal("medical-background.update", connection.CapturedParameters["AuditOperation"]);
        Assert.Equal("medical_history_chronic,allergy_drug", connection.CapturedParameters["AuditFieldKeys"]);
        Assert.Equal("Cap nhat PII benh nhan", connection.CapturedParameters["AuditReason"]);
    }

    [Fact]
    public async Task InsertPatientPortalActionAuditAsync_SendsTenantPatientAndActionParameters()
    {
        var connection = new CapturingDbConnection();
        var repository = CreateRepository(connection);
        var tenantId = Guid.NewGuid();
        var patientId = Guid.NewGuid();
        var auditId = Guid.NewGuid();
        var createdAt = new DateTime(2026, 5, 25, 10, 30, 0, DateTimeKind.Utc);

        await repository.InsertPatientPortalActionAuditAsync(new PatientPortalActionAuditEntry(
            auditId,
            tenantId,
            patientId,
            "mark-read",
            "lab-results",
            "lab-cbc-20260510",
            "Cong thuc mau",
            "Danh dau da doc tu patient portal",
            "Benh nhan xem ket qua",
            "patient-portal-user",
            "corr-patient-portal",
            createdAt));

        Assert.Equal(auditId, connection.CapturedParameters["Id"]);
        Assert.Equal(tenantId, connection.CapturedParameters["TenantId"]);
        Assert.Equal(patientId, connection.CapturedParameters["PatientId"]);
        Assert.Equal("mark-read", connection.CapturedParameters["ActionType"]);
        Assert.Equal("lab-results", connection.CapturedParameters["Surface"]);
        Assert.Equal("lab-cbc-20260510", connection.CapturedParameters["TargetId"]);
        Assert.Equal("Benh nhan xem ket qua", connection.CapturedParameters["AuditReason"]);
        Assert.Equal("patient-portal-user", connection.CapturedParameters["ActorId"]);
        Assert.Equal("corr-patient-portal", connection.CapturedParameters["CorrelationId"]);
        Assert.Equal(createdAt, connection.CapturedParameters["CreatedAtUtc"]);
    }

    private static DapperPatientRepository CreateRepository(CapturingDbConnection connection)
    {
        var constructor = typeof(DapperPatientRepository).GetConstructor(
            BindingFlags.NonPublic | BindingFlags.Instance,
            binder: null,
            types: new[] { typeof(Func<IDbConnection>), typeof(IPatientFieldProtector) },
            modifiers: null);

        Assert.NotNull(constructor);
        return Assert.IsType<DapperPatientRepository>(constructor.Invoke(new object[] { () => connection, new PrefixPatientFieldProtector() }));
    }

    private static PatientSensitiveWriteContext CreateSensitiveWriteContext(string operation, IReadOnlyCollection<string> fieldKeys) => new(
        operation,
        fieldKeys,
        "Cap nhat PII benh nhan",
        "clinic-admin-1",
        "corr-1");

    private static PatientEntity CreatePatient() => new()
    {
        Id = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        FullName = "Tran B",
        Gender = "female",
        DateOfBirth = new DateOnly(1990, 5, 15),
        Phone = "0900000000",
        Email = "tran.b@example.test",
        Address = "Ha Noi",
        Status = "active",
        TotalVisits = 2,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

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
            var merged = CapturedParameters.ToDictionary(
                item => item.Key,
                item => item.Value,
                StringComparer.Ordinal);
            foreach (var item in parameters.Items
                .OfType<DbParameter>()
                .Select(parameter => new KeyValuePair<string, object?>(
                    parameter.ParameterName.TrimStart('@'),
                    parameter.Value)))
            {
                merged[item.Key] = item.Value;
            }

            CapturedParameters = merged;
        }
    }

    private sealed class CapturingDbTransaction(CapturingDbConnection connection, IsolationLevel isolationLevel) : DbTransaction
    {
        public override IsolationLevel IsolationLevel { get; } = isolationLevel;

        protected override DbConnection DbConnection { get; } = connection;

        public override void Commit()
        {
        }

        public override void Rollback()
        {
        }
    }

    private sealed class PrefixPatientFieldProtector : IPatientFieldProtector
    {
        public string Protect(string value) => string.IsNullOrEmpty(value) ? string.Empty : $"enc:v1:{value}";

        public string Unprotect(string value) => value.StartsWith("enc:v1:", StringComparison.Ordinal)
            ? value["enc:v1:".Length..]
            : value;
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
            return null;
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
