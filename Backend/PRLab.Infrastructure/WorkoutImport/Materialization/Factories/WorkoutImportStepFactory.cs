using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Materialization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutValue;

namespace PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

internal sealed class WorkoutImportStepFactory(
    WorkoutImportCatalogs catalogs,
    List<WorkoutImportMaterializationIssue> warnings)
{
    public WorkoutBlockSegmentStep CreateStepFromDraft(
        WorkoutBlockSegment segment,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        return draftStep.StepKind switch
        {
            WorkoutStepKind.Exercise =>
                CreateExerciseStep(
                    segment,
                    sequence,
                    draftStep),

            WorkoutStepKind.Rest =>
                CreateRestStep(
                    segment.Id,
                    sequence,
                    draftStep),

            WorkoutStepKind.Instruction =>
                CreateInstructionStep(
                    segment.Id,
                    sequence,
                    draftStep),

            _ =>
                throw WorkoutImportMaterializationException.InvalidStep(
                    $"Step '{draftStep.SourceText}' has unsupported kind '{draftStep.StepKind}'.")
        };
    }

    private static WorkoutBlockSegmentStep CreateRestStep(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        var rest = draftStep.Rest ?? throw WorkoutImportMaterializationException.InvalidPrescription(
            $"Rest step '{draftStep.SourceText}' requires a rest prescription.");
        var restTarget = WorkoutImportTargetFactory.CreateRestTarget(rest, draftStep.SourceText);

        return WorkoutBlockSegmentStep.NewRestStep(
            segmentId,
            restTarget,
            sequence,
            notes: draftStep.Notes);
    }

    private static WorkoutBlockSegmentStep CreateInstructionStep(
        WorkoutBlockSegmentId segmentId,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        ValidateInstructionPrescription(draftStep);

        if (string.IsNullOrWhiteSpace(draftStep.Notes))
        {
            throw WorkoutImportMaterializationException.InvalidStep(
                $"Instruction step '{draftStep.SourceText}' requires instruction text.");
        }

        return WorkoutBlockSegmentStep.NewInstructionStep(
            segmentId,
            draftStep.Notes,
            sequence);
    }

    private static void ValidateInstructionPrescription(WorkoutStepImportDraft draftStep)
    {
        if (draftStep.Partition is not null || draftStep.Execution is not null || draftStep.Cadence is not null || draftStep.MeasurementTargets.Count > 0 ||
            draftStep.AssistanceRequirements.Count > 0)
        {
            throw WorkoutImportMaterializationException.NotImplemented(
                $"Instruction '{draftStep.SourceText}' has structured work or execution information with no resolved exercise assignment.");
        }
    }

    private WorkoutBlockSegmentStep CreateExerciseStep(
        WorkoutBlockSegment segment,
        int sequence,
        WorkoutStepImportDraft draftStep)
    {
        if (draftStep.ExerciseId is not { } exerciseId || exerciseId.Value == Guid.Empty)
        {
            throw WorkoutImportMaterializationException.InvalidDraft(
                $"Exercise step '{draftStep.ExerciseName ?? draftStep.SourceText}' requires a valid ExerciseId.");
        }

        var exercise = ResolveExercise(exerciseId, draftStep);

        WorkoutImportExerciseConfiguration.Validate(draftStep, exercise, catalogs.Equipment);
        var equipment = WorkoutImportEquipmentMapper.Resolve(draftStep, exercise, catalogs.Equipment);
        var assistance = WorkoutImportAssistanceMapper.Resolve(draftStep, exercise, catalogs.Equipment, equipment);
        var execution = WorkoutImportExecutionMapper.Resolve(draftStep, exercise, catalogs);
        var prescription = WorkoutImportStepPrescriptionFactory.CreateWorkoutStepPrescriptionFromDraft(
            draftStep, segment.Intent.WorkIntent, equipment, execution, assistance);
        if (draftStep.Cadence?.Type.HasFlag(WorkoutCadenceType.SelfPaced) == true)
        {
            var warning = new WorkoutImportMaterializationIssue(
                WorkoutImportMaterializationIssueCode.NotImplemented,
                WorkoutImportMaterializationSeverity.Warning,
                $"'{exercise.Name}': the domain uses unscheduled timing and cannot store explicit self-paced intent.");
            if (!warnings.Contains(warning))
            {
                warnings.Add(warning);
            }
        }

        return WorkoutBlockSegmentStep.NewExerciseStep(
            segment.Id,
            exercise,
            sequence,
            prescription,
            notes: draftStep.Notes);
    }

    private Exercise ResolveExercise(ExerciseId exerciseId, WorkoutStepImportDraft draftStep)
    {
        try
        {
            return catalogs.Exercises.GetRequiredById(exerciseId);
        }
        catch (InvalidOperationException exception)
        {
            throw WorkoutImportMaterializationException.ExerciseNotFound(
                $"Exercise '{draftStep.ExerciseName ?? draftStep.SourceText}' ({exerciseId}) could not be resolved.",
                exception);
        }
    }
}
