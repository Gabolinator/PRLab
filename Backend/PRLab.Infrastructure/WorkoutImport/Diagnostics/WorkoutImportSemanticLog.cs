using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;

namespace PRLab.Infrastructure.WorkoutImport.Diagnostics;

internal static class WorkoutImportSemanticLog
{
    public static string DescribeSemanticItem(WorkoutImportSemanticItem item) =>
        item switch
        {
            WorkoutTechniqueSemantic technique => $"Technique: {technique.Technique}",
            WorkoutMovementQualitySemantic quality => $"Movement quality: {quality.Quality}",
            WorkoutPauseSemantic pause => FormatPause(WorkoutPauseImportDraft.FromSemantic(pause)),
            WorkoutDynamicExecutionSemantic dynamicExecution => string.Join(" · ", new[]
            {
                dynamicExecution.Phase.ToString(),
                dynamicExecution.Intent?.ToString(),
                dynamicExecution.DurationSeconds is { } duration ? FormatDuration(duration) : null
            }.OfType<string>()),
            WorkoutStationaryExecutionSemantic stationary => string.Join(" · ", new[]
            {
                stationary.Intent.ToString(),
                stationary.Position ?? "Unspecified position",
                stationary.DurationSeconds is { } duration ? FormatDuration(duration) : null
            }.OfType<string>()),
            WorkoutEquipmentSemantic equipment => $"Equipment: {FormatEquipment(equipment)}",
            WorkoutEquipmentQuantitySemantic quantity => $"Equipment quantity: {quantity.Quantity}",
            WorkoutEquipmentHeightSemantic height => $"Equipment height: {height.Height}",
            WorkoutEquipmentUnitSemantic unit => $"Equipment unit: {unit.Unit}",
            WorkoutAddedLoadSemantic load => $"Added load: {(load.AddedLoad ? "yes" : "no")}",
            WorkoutDistanceUnitSemantic unit => $"Distance unit: {unit.Unit}",
            WorkoutWorkSemantic work => $"Work: {FormatWork(WorkoutWorkImportDraft.FromSemantic(work))}",
            WorkoutLoadSemantic load => $"Load: {FormatLoad(WorkoutLoadImportDraft.FromSemantic(load))}",
            WorkoutSetCadenceSemantic cadence => FormatCadence(WorkoutCadenceImportDraft.Create(cadence.Seconds, false)),
            WorkoutHoldSemantic hold => FormatHold(WorkoutHoldImportDraft.FromSemantic(hold)),
            WorkoutSelfPacedSemantic => FormatCadence(WorkoutCadenceImportDraft.Create(null, true)),
            WorkoutBlockTypeSemantic block => $"Block type: {block.Type}",
            WorkoutIntensitySemantic intensity => $"Intensity: {intensity.Intensity}",
            WorkoutCalorieRateSemantic rate => $"Pace: {FormatRate(WorkoutRateImportDraft.FromSemantic(rate))}",
            WorkoutRestSemantic rest => FormatRest(WorkoutRestImportDraft.FromSemantic(rest)),
            WorkoutTimeCapSemantic cap => $"Time cap: {FormatDuration(cap.Seconds)}",
            WorkoutWorkWindowSemantic window => $"Work window: {FormatWorkMode(window.Mode)} {FormatDuration(window.DurationSeconds)}",
            WorkoutPartitionSemantic partition => $"Partition: {partition.Strategy}",
            _ => item.Origin.Source.Text
        };

    private static string FormatEquipment(WorkoutEquipmentSemantic equipment)
    {
        var quantity = equipment.Quantity is { } count ? $"{count} × " : string.Empty;
        var relation = equipment.Relation is WorkoutEquipmentRelation.On ? "on " : string.Empty;
        var height = equipment.HeightCentimeters is { } centimeters ? $" ({centimeters} cm)" : string.Empty;
        var hint = equipment.WorkTargetHint is { } workTarget ? $" · Work hint: {workTarget}" : string.Empty;

        return $"{relation}{quantity}{equipment.Name}{height} · Matched: \"{equipment.Origin.Source.Text}\"{hint}";
    }

    public static string FormatWork(WorkoutWorkImportDraft work)
    {
        var unit = work.TargetType switch
        {
            WorkTargetType.Repetitions => work.Value == 1 ? "rep" : "reps",
            WorkTargetType.DurationSeconds => "seconds",
            WorkTargetType.DistanceMeters => "meters",
            WorkTargetType.TimeUnderTensionSeconds => "seconds under tension",
            _ => work.TargetType.ToString()
        };
        var sets = work.SetCount is { } count
            ? $"{count} {(count == 1 ? "set" : "sets")} × "
            : string.Empty;
        var scope = work.Scope switch
        {
            WorkTargetScope.Total => string.Empty,
            WorkTargetScope.PerSide => " per side",
            _ => $" ({work.Scope})"
        };

        return $"{sets}{work.Value} {unit}{scope}";
    }

    public static string FormatLoad(WorkoutLoadImportDraft load)
    {
        var unit = load.Unit switch
        {
            LoadUnit.Kilogram => "kg",
            LoadUnit.Pound => "lb",
            _ => load.Unit.ToString()
        };

        return FormattableString.Invariant($"{load.Value} {unit}");
    }

    public static string FormatRest(WorkoutRestImportDraft rest, string label = "Rest") =>
        rest.Policy switch
        {
            RestPolicy.Fixed => $"{label}: {FormatDuration(rest.Seconds!.Value)}",
            RestPolicy.AtLeast => $"{label}: minimum {FormatDuration(rest.MinimumSeconds!.Value)}",
            RestPolicy.NoMoreThan => $"{label}: maximum {FormatDuration(rest.MaximumSeconds!.Value)}",
            RestPolicy.Range => $"{label}: {FormatDuration(rest.MinimumSeconds!.Value)} to {FormatDuration(rest.MaximumSeconds!.Value)}",
            _ => $"{label}: {rest.Policy}"
        };

    private static string FormatCadence(WorkoutCadenceImportDraft? cadence) =>
        cadence?.IntervalSeconds is { } interval ? $"Every: {interval} s" : "Timing: Self-paced";

    public static string FormatHold(WorkoutHoldImportDraft hold)
    {
        var scope = hold.Scope switch
        {
            WorkoutExecutionScope.Rep => " per rep",
            WorkoutExecutionScope.Set => " per set",
            _ => string.Empty
        };

        var selector = hold.GetPositionSelector();
        var position = WorkoutStationaryExecutionQualifier.SelectsDefaultPosition(selector) ? "movement default" : selector;
        return position is null ? $"Hold: {hold.DurationSeconds} s{scope}" : $"Hold: {hold.DurationSeconds} s{scope} at {position}";
    }

    public static string FormatPause(WorkoutPauseImportDraft pause)
    {
        var position = pause.Position is { } knownPosition ? $"Paused at {knownPosition}" : "Paused";
        return pause.DurationSeconds is { } seconds ? $"{position} · {FormatDuration(seconds)}" : position;
    }

    public static string FormatRate(WorkoutRateImportDraft rate)
    {
        var metric = rate.Metric switch
        {
            WorkoutRateMetric.Calories => "cal",
            WorkoutRateMetric.Meters => "m",
            WorkoutRateMetric.Repetitions => "reps",
            WorkoutRateMetric.Watts => "W",
            _ => rate.Metric.ToString()
        };
        var period = rate.Period switch
        {
            WorkoutRatePeriod.Second => "s",
            WorkoutRatePeriod.Minute => "min",
            WorkoutRatePeriod.Hour => "h",
            _ => rate.Period.ToString()
        };

        return $"{rate.Value} {metric}/{period}";
    }

    public static string FormatWorkMode(WorkMode mode) =>
        mode == WorkMode.MaxWorkInTime ? "AMRAP" : mode.ToString();

    private static string FormatDuration(int seconds) =>
        seconds >= 60 && seconds % 60 == 0 ? $"{seconds / 60} min ({seconds} s)" : $"{seconds} s";
}
