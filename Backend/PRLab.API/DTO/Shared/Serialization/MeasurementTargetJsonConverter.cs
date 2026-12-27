using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;

namespace PRLab.API.DTO.Shared.Serialization;

public sealed class MeasurementTargetJsonConverter : JsonConverter<MeasurementTarget>
{
    public override MeasurementTarget Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        var payload = JsonSerializer.Deserialize<MeasurementJson>(ref reader, options)
            ?? throw new JsonException("Expected a measurement target object.");

        try
        {
            var range = payload.Range is { } rangeJson
                ? MeasurementTargetRange.New(rangeJson.MinValue, rangeJson.MaxValue)
                : null;
            var pace = payload.PaceTarget is { } paceJson
                ? PaceTarget.New(paceJson.Unit, paceJson.Duration)
                : null;

            return MeasurementTarget.New(
                payload.Type,
                payload.Value,
                range,
                pace,
                payload.Level, payload.Aggregation);
        }
        catch (ArgumentException exception)
        {
            throw new JsonException(exception.Message, exception);
        }
    }

    public override void Write(
        Utf8JsonWriter writer,
        MeasurementTarget value,
        JsonSerializerOptions options)
    {
        var range = value.Range is { } measurementRange
            ? new RangeJson(measurementRange.MinValue, measurementRange.MaxValue)
            : null;
        var pace = value.PaceTarget is { } paceTarget
            ? new PaceJson(paceTarget.Unit, paceTarget.Duration)
            : null;
        var payload = new MeasurementJson(value.Type, value.Value, range, pace, value.Level, value.Aggregation);

        JsonSerializer.Serialize(writer, payload, options);
    }

    private sealed record MeasurementJson(
        MeasurementType Type,
        decimal? Value,
        RangeJson? Range,
        PaceJson? PaceTarget,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IntensityLevel? Level, MeasurementAggregation Aggregation = MeasurementAggregation.Unspecified);

    private sealed record RangeJson(
        [property: JsonRequired] decimal MinValue,
        [property: JsonRequired] decimal MaxValue);

    private sealed record PaceJson(
        [property: JsonRequired] PaceUnit Unit,
        [property: JsonRequired] TimeSpan Duration);
}
