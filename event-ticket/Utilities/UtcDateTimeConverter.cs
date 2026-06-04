using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace event_ticket.Utilities
{
    public class UtcDateTimeConverter : JsonConverter<DateTime>
    {
        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var dt = reader.GetDateTime();
            return dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            var utcValue = value.Kind == DateTimeKind.Utc 
                ? value 
                : (value.Kind == DateTimeKind.Unspecified 
                    ? DateTime.SpecifyKind(value, DateTimeKind.Utc) 
                    : value.ToUniversalTime());
            writer.WriteStringValue(utcValue.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
        }
    }
}
