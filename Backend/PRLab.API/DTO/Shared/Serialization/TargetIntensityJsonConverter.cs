using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Intensity;

namespace PRLab.API.DTO.Shared.Serialization;

public sealed class TargetIntensityJsonConverter : JsonConverter<TargetIntensity>
{
    public override TargetIntensity Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options)
    {
        var payload = JsonSerializer.Deserialize<IntensityJson>(ref reader, options)
            ?? throw new JsonException("Expected an intensity object.");

        try
        {
            var range = payload.Range is { } rangeJson
                ? TargetIntensityRange.New(rangeJson.MinValue, rangeJson.MaxValue)
                : null;
            var pace = payload.PaceTarget is { } paceJson
                ? PaceTarget.New(paceJson.Unit, paceJson.Duration)
                : null;

            return TargetIntensity.New(
                payload.Type,
                payload.Value,
                range,
                pace,
                payload.Level);
        }
        catch (ArgumentException exception)
        {
            throw new JsonException(exception.Message, exception);
        }
    }

    public override void Write(
        Utf8JsonWriter writer,
        TargetIntensity value,
        JsonSerializerOptions options)
    {
        var range = value.Range is { } intensityRange
            ? new RangeJson(intensityRange.MinValue, intensityRange.MaxValue)
            : null;
        var pace = value.PaceTarget is { } paceTarget
            ? new PaceJson(paceTarget.Unit, paceTarget.Duration)
            : null;
        var payload = new IntensityJson(value.Type, value.Value, range, pace, value.Level);

        JsonSerializer.Serialize(writer, payload, options);
    }

    private sealed record IntensityJson(
        IntensityMeasureType Type,
        decimal? Value,
        RangeJson? Range,
        PaceJson? PaceTarget,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IntensityLevel? Level);

    private sealed record RangeJson(
        [property: JsonRequired] decimal MinValue,
        [property: JsonRequired] decimal MaxValue);

    private sealed record PaceJson(
        [property: JsonRequired] PaceUnit Unit,
        [property: JsonRequired] TimeSpan Duration);
}
