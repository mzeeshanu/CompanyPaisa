using System.Text.Json;
using System.Text.Json.Serialization;

namespace CompanyPaisa.Audit;

/// <summary>How companies are frozen for the golden test (the auditor's fixture command writes them, the test reads them).</summary>
public static class AuditFixture
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
