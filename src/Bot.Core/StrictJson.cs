using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bot.Core;

internal static class StrictJson
{
    // Strict rejects unknown fields, duplicate fields, missing fields and nulls.
    public static readonly JsonSerializerOptions Options = new(JsonSerializerOptions.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };
}
