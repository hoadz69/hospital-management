using System.Collections;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TenantService.Application.Operations;

/// <summary>
/// Bộ làm sạch payload JSON cho audit log, đảm bảo không rò rỉ secret/credential và hỗ trợ che PII theo cấu hình nền tảng.
/// </summary>
public static partial class AuditPayloadSanitizer
{
    /// <summary>
    /// Giá trị thay thế chuẩn khi một trường nhạy cảm bị che.
    /// </summary>
    public const string RedactedValue = "[REDACTED]";

    private const int MaxDepth = 32;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> AlwaysRedactedExactKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "passwd",
        "pwd",
        "secret",
        "token",
        "apikey",
        "connectionstring",
        "privatekey",
        "accesskey",
        "clientsecret",
        "signingkey",
        "webhooksecret",
        "passphrase",
        "authorization",
        "credential",
        "credentials"
    };

    private static readonly HashSet<string> PiiExactKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "nationalid",
        "cardnumber",
        "cccd",
        "inviteemail",
        "contactemail",
        "email",
        "phonenumber",
        "phone",
        "address",
        "addressline",
        "dateofbirth",
        "dob",
        "ssn",
        "taxid"
    };

    /// <summary>
    /// Làm sạch một dictionary payload trước khi lưu hoặc trước khi trả ra API đọc.
    /// </summary>
    /// <param name="payload">Dictionary dữ liệu nguồn; có thể là <c>null</c>.</param>
    /// <param name="maskPii">Bật che các trường PII (ví dụ email, CCCD, số thẻ); secret luôn bị che kể cả khi tham số này là <c>false</c>.</param>
    /// <returns>Dictionary chỉ đọc mới chứa các trường đã được làm sạch đệ quy.</returns>
    public static IReadOnlyDictionary<string, object?> SanitizeDictionary(
        IReadOnlyDictionary<string, object?>? payload,
        bool maskPii = true)
    {
        if (payload is null || payload.Count == 0)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        return SanitizeKeyValuePairs(payload, maskPii, depth: 0);
    }

    /// <summary>
    /// Parse chuỗi JSONB thô từ database và làm sạch đệ quy theo chính sách che PII hiện hành.
    /// </summary>
    /// <param name="rawJson">Chuỗi JSON lưu trong cột <c>sanitized_payload_json</c>.</param>
    /// <param name="maskPii">Cho biết có che trường PII ở thời điểm đọc hay không.</param>
    /// <returns>Dictionary chỉ đọc đã được làm sạch; trả về dictionary rỗng nếu JSON rỗng hoặc không hợp lệ.</returns>
    public static IReadOnlyDictionary<string, object?> SanitizeJson(
        string? rawJson,
        bool maskPii = true)
    {
        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }

        try
        {
            using var document = JsonDocument.Parse(rawJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return new Dictionary<string, object?>(StringComparer.Ordinal);
            }

            var sanitized = SanitizeJsonElement(document.RootElement, maskPii, depth: 0);
            return sanitized as IReadOnlyDictionary<string, object?>
                ?? new Dictionary<string, object?>(StringComparer.Ordinal);
        }
        catch (JsonException)
        {
            return new Dictionary<string, object?>(StringComparer.Ordinal);
        }
    }

    /// <summary>
    /// Làm sạch và serialize payload thành chuỗi JSON an toàn để lưu vào cột JSONB.
    /// </summary>
    /// <param name="payload">Dictionary dữ liệu nguồn cần ghi nhật ký.</param>
    /// <param name="maskPii">Cho biết có che trường PII ngay tại thời điểm ghi hay không.</param>
    /// <returns>Chuỗi JSON đã loại bỏ secret và che PII theo cấu hình.</returns>
    public static string SerializeSanitized(
        IReadOnlyDictionary<string, object?>? payload,
        bool maskPii = true)
    {
        var sanitized = SanitizeDictionary(payload, maskPii);
        return JsonSerializer.Serialize(sanitized, JsonOptions);
    }

    /// <summary>
    /// Làm sạch đệ quy một giá trị bất kỳ (dictionary, <see cref="JsonElement"/>, collection hoặc chuỗi).
    /// </summary>
    /// <param name="value">Giá trị cần làm sạch.</param>
    /// <param name="maskPii">Cho biết có che trường PII hay không.</param>
    /// <returns>Giá trị đã được làm sạch an toàn.</returns>
    public static object? SanitizeValue(object? value, bool maskPii = true)
    {
        return SanitizeValueInternal(value, maskPii, depth: 0);
    }

    /// <summary>
    /// Kiểm tra chuỗi có chứa dấu hiệu token, khóa bí mật hoặc chuỗi kết nối nhạy cảm hay không.
    /// </summary>
    /// <param name="value">Chuỗi đầu vào cần kiểm tra.</param>
    /// <returns><c>true</c> nếu phát hiện mẫu credential nhạy cảm; ngược lại là <c>false</c>.</returns>
    public static bool ContainsCredentialMarker(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return BearerPattern().IsMatch(value)
            || StripeSecretKeyPattern().IsMatch(value)
            || PemHeaderPattern().IsMatch(value)
            || ConnectionPasswordPattern().IsMatch(value)
            || ConnectionUriPattern().IsMatch(value);
    }

    private static object? SanitizeValueInternal(object? value, bool maskPii, int depth)
    {
        if (value is null)
        {
            return null;
        }

        if (depth >= MaxDepth)
        {
            return RedactedValue;
        }

        if (value is string str)
        {
            return SanitizeStringValue(str);
        }

        if (value is JsonElement jsonElement)
        {
            return SanitizeJsonElement(jsonElement, maskPii, depth);
        }

        if (value is IReadOnlyDictionary<string, object?> readOnlyDict)
        {
            return SanitizeKeyValuePairs(readOnlyDict, maskPii, depth + 1);
        }

        if (value is IDictionary<string, object?> genericDict)
        {
            return SanitizeKeyValuePairs(genericDict, maskPii, depth + 1);
        }

        if (value is IDictionary nonGenericDict)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in nonGenericDict)
            {
                var key = entry.Key?.ToString() ?? string.Empty;
                result[key] = SanitizePropertyValue(key, entry.Value, maskPii, depth + 1);
            }

            return result;
        }

        if (value is IEnumerable enumerable)
        {
            var list = new List<object?>();
            foreach (var item in enumerable)
            {
                list.Add(SanitizeValueInternal(item, maskPii, depth + 1));
            }

            return list.ToArray();
        }

        return value;
    }

    private static Dictionary<string, object?> SanitizeKeyValuePairs(
        IEnumerable<KeyValuePair<string, object?>> pairs,
        bool maskPii,
        int depth)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var pair in pairs)
        {
            var key = pair.Key ?? string.Empty;
            result[key] = SanitizePropertyValue(key, pair.Value, maskPii, depth);
        }

        return result;
    }

    private static object? SanitizeJsonElement(JsonElement element, bool maskPii, int depth)
    {
        if (depth >= MaxDepth)
        {
            return RedactedValue;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
            {
                var result = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    result[property.Name] = IsAlwaysRedactedKey(property.Name)
                        || (maskPii && IsPiiKey(property.Name))
                        ? RedactedValue
                        : SanitizeJsonElement(property.Value, maskPii, depth + 1);
                }

                return result;
            }
            case JsonValueKind.Array:
            {
                var list = new List<object?>();
                foreach (var item in element.EnumerateArray())
                {
                    list.Add(SanitizeJsonElement(item, maskPii, depth + 1));
                }

                return list.ToArray();
            }
            case JsonValueKind.String:
                return SanitizeStringValue(element.GetString());
            case JsonValueKind.Number:
                if (element.TryGetInt64(out var int64Value))
                {
                    return int64Value;
                }

                if (element.TryGetDecimal(out var decimalValue))
                {
                    return decimalValue;
                }

                return element.GetDouble();
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
            default:
                return null;
        }
    }

    private static object? SanitizePropertyValue(string key, object? value, bool maskPii, int depth)
    {
        if (IsAlwaysRedactedKey(key))
        {
            return RedactedValue;
        }

        if (maskPii && IsPiiKey(key))
        {
            return RedactedValue;
        }

        return SanitizeValueInternal(value, maskPii, depth);
    }

    private static string? SanitizeStringValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        if (PemHeaderPattern().IsMatch(value))
        {
            return RedactedValue;
        }

        var sanitized = BearerPattern().Replace(value, "Bearer [REDACTED]");
        sanitized = StripeSecretKeyPattern().Replace(sanitized, RedactedValue);
        sanitized = ConnectionPasswordPattern().Replace(sanitized, "$1=[REDACTED]");
        sanitized = ConnectionUriPattern().Replace(sanitized, RedactedValue);
        return sanitized;
    }

    private static bool IsAlwaysRedactedKey(string key)
    {
        var normalized = NormalizeKey(key);
        if (normalized.Length == 0)
        {
            return false;
        }

        if (AlwaysRedactedExactKeys.Contains(normalized))
        {
            return true;
        }

        return normalized.Contains("password", StringComparison.Ordinal)
            || normalized.Contains("secret", StringComparison.Ordinal)
            || normalized.Contains("apikey", StringComparison.Ordinal)
            || normalized.Contains("connectionstring", StringComparison.Ordinal)
            || normalized.Contains("privatekey", StringComparison.Ordinal)
            || normalized.EndsWith("token", StringComparison.Ordinal);
    }

    private static bool IsPiiKey(string key)
    {
        var normalized = NormalizeKey(key);
        if (normalized.Length == 0)
        {
            return false;
        }

        if (PiiExactKeys.Contains(normalized))
        {
            return true;
        }

        return normalized.EndsWith("email", StringComparison.Ordinal)
            || normalized.EndsWith("phone", StringComparison.Ordinal)
            || normalized.EndsWith("phonenumber", StringComparison.Ordinal);
    }

    private static string NormalizeKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        return key.Replace("_", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal)
            .Trim()
            .ToLowerInvariant();
    }

    [GeneratedRegex(@"Bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BearerPattern();

    [GeneratedRegex(@"\b(?:sk_live|sk_test|rk_live|rk_test|whsec)_[A-Za-z0-9_]+", RegexOptions.CultureInvariant)]
    private static partial Regex StripeSecretKeyPattern();

    [GeneratedRegex(@"-----BEGIN\s+[A-Z0-9 ]+(?:-----)?", RegexOptions.CultureInvariant)]
    private static partial Regex PemHeaderPattern();

    [GeneratedRegex(@"\b(Password|Pwd|Secret|ApiKey|Token)\s*=\s*(?:""[^""]*""|'[^']*'|[^;\s""']+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConnectionPasswordPattern();

    [GeneratedRegex(@"\b(?:postgres(?:ql)?|mongodb(?:\+srv)?|redis|amqp)://[^\s""']+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ConnectionUriPattern();
}
