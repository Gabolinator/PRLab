using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;
using PRLab.API.Mapper.Shared;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.API.DTO.Shared.Serialization;

public static class PRLabJson
{
    public static void Configure(JsonSerializerOptions options)
    {
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.Converters.Add(new UtcTimestampConverter());
        options.Converters.Add(new DurationConverter());
        options.Converters.Add(new EstimatedDurationJsonConverter());
        options.Converters.Add(new MeasurementTargetJsonConverter());

        // Prescription value objects retain their domain factories and use UUIDs on the wire.
        options.Converters.Add(new IdentifierConverter<EquipmentId>(IdentifierMapper.ToEquipmentId, IdentifierMapper.ToGuid));
        options.Converters.Add(new IdentifierConverter<ExerciseId>(IdentifierMapper.ToExerciseId, IdentifierMapper.ToGuid));
        options.Converters.Add(new IdentifierConverter<ExerciseStepsId>(IdentifierMapper.ToExerciseStepsId, IdentifierMapper.ToGuid));
        options.Converters.Add(new IdentifierConverter<MovementId>(IdentifierMapper.ToMovementId, IdentifierMapper.ToGuid));
        options.Converters.Add(new IdentifierConverter<MovementExecutionPositionId>(
            IdentifierMapper.ToMovementExecutionPositionId,
            IdentifierMapper.ToGuid));
    }

    private sealed class IdentifierConverter<T>(Func<Guid, T> fromGuid, Func<T, Guid> toGuid) : JsonConverter<T>
        where T : struct
    {
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String || !reader.TryGetGuid(out var id))
            {
                throw new JsonException("Expected a UUID string.");
            }

            return fromGuid(id);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            writer.WriteStringValue(toGuid(value));
    }

    private sealed class UtcTimestampConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDateTimeOffset().ToUniversalTime();

        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.UtcDateTime);
    }

    private sealed class DurationConverter : JsonConverter<TimeSpan>
    {
        public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("Expected an ISO 8601 duration string.");
            }

            try
            {
                return XmlConvert.ToTimeSpan(reader.GetString()!);
            }
            catch (Exception exception) when (exception is FormatException or OverflowException)
            {
                throw new JsonException("Expected an ISO 8601 duration string.", exception);
            }
        }

        public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options) =>
            writer.WriteStringValue(XmlConvert.ToString(value));
    }
}
