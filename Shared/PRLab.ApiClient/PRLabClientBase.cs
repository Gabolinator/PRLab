using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Xml;
using PRLab.ApiClient.Management;

namespace PRLab.ApiClient;

public abstract class PRLabClientBase
{
    protected static void UpdateJsonSerializerSettings(JsonSerializerOptions options)
    {
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.Converters.Add(new IsoDurationConverter());
        options.Converters.Add(new UtcTimestampConverter());
        options.TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers = { ConfigureOptionalUpdates }
        };
    }

    private static void ConfigureOptionalUpdates(JsonTypeInfo type)
    {
        if (type.Type == typeof(MovementPutDTO))
        {
            var technique = type.Properties.Single(property => property.Name == "technique");
            technique.ShouldSerialize = (instance, value) =>
                value is not null || ((MovementPutDTO)instance).ClearsTechnique;
            var primaryPattern = type.Properties.Single(property => property.Name == "primaryPattern");
            primaryPattern.ShouldSerialize = (instance, value) =>
                value is not null || ((MovementPutDTO)instance).ClearsPrimaryPattern;
        }
        else if (type.Type == typeof(WorkoutPutDTO))
        {
            var description = type.Properties.Single(property => property.Name == "description");
            description.ShouldSerialize = (instance, value) =>
                value is not null || ((WorkoutPutDTO)instance).ClearsDescription;
            var duration = type.Properties.Single(property => property.Name == "estimatedDuration");
            duration.ShouldSerialize = (instance, value) =>
                value is not null || ((WorkoutPutDTO)instance).ClearsEstimatedDuration;
        }
        else if (type.Type == typeof(ExerciseStepPutDTO))
        {
            var details = type.Properties.Single(property => property.Name == "executionDetails");
            details.ShouldSerialize = (instance, value) =>
                value is not null || ((ExerciseStepPutDTO)instance).ClearsExecutionDetails;
            var sideExecution = type.Properties.Single(property => property.Name == "sideExecution");
            sideExecution.ShouldSerialize = (instance, value) =>
                value is not null || ((ExerciseStepPutDTO)instance).ClearsSideExecution;
        }
    }

    private sealed class IsoDurationConverter : JsonConverter<TimeSpan>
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

    private sealed class UtcTimestampConverter : JsonConverter<DateTimeOffset>
    {
        public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.GetDateTimeOffset().ToUniversalTime();

        public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.UtcDateTime);
    }
}
