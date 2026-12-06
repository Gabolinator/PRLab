using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal static class WorkoutImportTargetFactory
{
    public static TargetIntensity CreateRateIntensity(WorkoutRateImportDraft rate) =>
        (rate.Metric, rate.Period) switch
        {
            (WorkoutRateMetric.Calories, WorkoutRatePeriod.Hour) => rate.ToTargetIntensity(),
            _ => throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                $"No domain intensity mapping exists for {rate.Metric} per {rate.Period}.")
        };

    public static LoadTarget? CreateExerciseLoadTarget(WorkoutStepImportDraft step)
    {
        var flags =
            step.Attributes
                .Where(attribute => attribute.Type == WorkoutImportAttributeType.AddedLoad)
                .Select(attribute => attribute.Value)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        if (flags.Length == 0)
        {
            return CreateLoadTarget(step.Load);
        }

        if (flags.Length != 1 || !bool.TryParse(flags[0], out var addedLoad) || addedLoad && step.Load is null)
        {
            throw new ArgumentException("An added load requires an unambiguous weight and unit.");
        }

        return addedLoad && step.Load is { } load
            ? LoadTarget.AddedBodyWeightLoad(load.Value, RequireWeightUnit(load))
            : CreateLoadTarget(step.Load);
    }

    public static WorkTarget? CreateWorkTarget(WorkoutWorkImportDraft? work) =>
        work switch
        {
            null => null,
            { SetCount: not null and not 1 } => throw new ArgumentException("Set count must be resolved into a partition or schedule."),
            _ => WorkTarget.New(work.Value, work.TargetType, work.Scope)
        };

    public static LoadTarget? CreateLoadTarget(WorkoutLoadImportDraft? load) =>
        load is null ? null : LoadTarget.ExternalLoad(load.Value, RequireWeightUnit(load));

    public static RestTarget CreateRestTarget(WorkoutRestImportDraft draftRest, string sourceText)
    {
        try
        {
            return CreateRestTargetFromDraft(draftRest);
        }
        catch (ArgumentException exception)
        {
            throw new WorkoutImportMaterializationException(
                WorkoutImportMaterializationIssueCode.InvalidPrescription,
                $"Rest step '{sourceText}' has an invalid {draftRest.Policy} prescription: {exception.Message}",
                exception);
        }
    }

    private static LoadUnit RequireWeightUnit(WorkoutLoadImportDraft load) =>
        load.Unit is LoadUnit.Kilogram or LoadUnit.Pound
            ? load.Unit
            : throw new ArgumentException($"Import load unit '{load.Unit}' is not an absolute weight unit.");

    private static RestTarget CreateRestTargetFromDraft(WorkoutRestImportDraft draftRest)
    {
        return draftRest.Policy switch
        {
            RestPolicy.None =>
                RestTarget.None(),

            RestPolicy.Fixed =>
                RestTarget.Fixed(
                    RequireRestValue(
                        draftRest.Seconds,
                        nameof(draftRest.Seconds))),

            RestPolicy.NoMoreThan =>
                RestTarget.NoMoreThan(
                    RequireRestValue(
                        draftRest.MaximumSeconds,
                        nameof(draftRest.MaximumSeconds))),

            RestPolicy.AtLeast =>
                RestTarget.AtLeast(
                    RequireRestValue(
                        draftRest.MinimumSeconds,
                        nameof(draftRest.MinimumSeconds))),

            RestPolicy.Range =>
                RestTarget.Range(
                    RequireRestValue(
                        draftRest.MinimumSeconds,
                        nameof(draftRest.MinimumSeconds)),
                    RequireRestValue(
                        draftRest.MaximumSeconds,
                        nameof(draftRest.MaximumSeconds))),

            RestPolicy.AsNeeded =>
                RestTarget.AsNeeded(),

            RestPolicy.UntilRecovered =>
                RestTarget.UntilRecovered(),

            _ =>
                throw new ArgumentOutOfRangeException(
                    nameof(draftRest.Policy),
                    draftRest.Policy,
                    null)
        };
    }

    private static int RequireRestValue(
        int? value,
        string propertyName)
    {
        return value ?? throw new ArgumentException(
            $"Rest prescription requires {propertyName}.",
            propertyName);
    }
}
