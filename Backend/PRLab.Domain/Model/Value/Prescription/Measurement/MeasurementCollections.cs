namespace PRLab.Domain.Model.Value.Prescription.Measurement;

public static class MeasurementCollections
{
    public static List<MeasurementTarget> Normalize(IEnumerable<MeasurementTarget>? targets)
    {
        var items = targets?.ToList() ?? [];
        if (items.Any(target => target is null) ||
            items.DistinctBy(target => (target.Type, target.Aggregation)).Count() != items.Count)
        {
            throw new ArgumentException("Measurement targets must have unique types and aggregations within their scope.");
        }

        return items.OrderBy(target => target.Type).ThenBy(target => target.Aggregation).Select(target => target.Copy()).ToList();
    }

    public static List<MeasurementOverride> NormalizeOverrides(IEnumerable<MeasurementOverride>? overrides)
    {
        var items = overrides?.ToList() ?? [];
        if (items.Any(item => item is null) ||
            items.DistinctBy(item => (item.ExerciseStepId, item.Type, item.Aggregation)).Count() != items.Count)
        {
            throw new ArgumentException("Measurement overrides must be unique within each measurement scope.");
        }

        return items.OrderBy(item => item.ExerciseStepId?.Value).ThenBy(item => item.Type).ThenBy(item => item.Aggregation)
            .Select(item => item.Target is { } target ? MeasurementOverride.Replace(target.Copy(), item.ExerciseStepId)
                : MeasurementOverride.Suppress(item.Type, item.Aggregation, item.ExerciseStepId)).ToList();
    }
}
