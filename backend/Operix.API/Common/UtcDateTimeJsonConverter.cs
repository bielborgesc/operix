using System.Text.Json;
using System.Text.Json.Serialization;

namespace Operix.API.Common;

/// <summary>
/// Every DateTime the API stores is UTC, but values read back from PostgreSQL come without a kind
/// and were written without the "Z". This writes all of them as UTC with "Z", so a moment means
/// the same thing whether it was just created or loaded. Reading is unchanged.
/// </summary>
public class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTime();

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Local => value.ToUniversalTime(),
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => value
        };
        writer.WriteStringValue(utc);
    }
}
