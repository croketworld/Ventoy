using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ventoy2026.SupportIso;

/// <summary>Writes the report without reflection, which the trimmed program does not have.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(SupportReport))]
internal sealed partial class SupportJsonContext : JsonSerializerContext;
