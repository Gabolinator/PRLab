using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Prescription.Common;

namespace PRLab.API.DTO.Shared.Serialization;

internal sealed class EstimatedDurationJsonConverter : JsonConverter<EstimatedDuration>
{
    public override EstimatedDuration Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var duration = JsonSerializer.Deserialize<DurationJson>(ref reader, options)
            ?? throw new JsonException("Expected an estimated duration object.");

        try
        {
            return EstimatedDuration.New(duration.Expected, duration.Minimum, duration.Maximum);
        }
        catch (ArgumentException exception)
        {
            throw new JsonException("Invalid estimated duration.", exception);
        }
    }

    public override void Write(Utf8JsonWriter writer, EstimatedDuration value, JsonSerializerOptions options) =>
        JsonSerializer.Serialize(writer, new DurationJson(value.Expected, value.Minimum, value.Maximum), options);

    private sealed record DurationJson(TimeSpan? Expected, TimeSpan? Minimum, TimeSpan? Maximum);
}
