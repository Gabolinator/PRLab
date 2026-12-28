using System.Text;
using PRLab.Application.Features.Workout;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.ImportExport.Import;

public sealed class WorkoutReviewFormattingService(IFormattingService<WorkoutPresentation> formatting,
    WorkoutPresentationBuilder builder, IExerciseRepository exercises, IEquipmentRepository equipment,
    IMovementRepository movements, IWorkoutBlockRepository workoutBlocks) : IWorkoutReviewFormattingService
{
    public Task<WorkoutReviewFormattedContent> FormatAsync(WorkoutReviewItem workout, string format, CancellationToken ct)
    {
        if (workout.MappingError is { } error)
            throw new ArgumentException(error);
        var diagnostics = (workout.PendingCorrections ?? [])
            .Select(issue => string.Join(" ", new[] { issue.Message, issue.SourceReference, issue.SourceText }
                .Where(value => !string.IsNullOrWhiteSpace(value)))).ToList();
        return FormatAsync(new(workout.Name, workout.Description, workout.EstimatedDuration, workout.Blocks),
            new WorkoutId(workout.Id), format, null, diagnostics, ct);
    }

    public Task<WorkoutReviewFormattedContent> FormatDraftAsync(WorkoutDraftFormattingInput workout, string format, User user, CancellationToken ct) =>
        FormatAsync(workout, default, format, user, [], ct);

    private async Task<WorkoutReviewFormattedContent> FormatAsync(WorkoutDraftFormattingInput workout, WorkoutId id,
        string format, User? user, List<string> diagnostics, CancellationToken ct)
    {
        var definition = formatting.Formats.SingleOrDefault(item => item.Id == format &&
            item.ContentType is "text/plain" or "text/markdown")
            ?? throw new ArgumentException("Choose a supported workout document format.", nameof(format));

        var exerciseCatalog = (await exercises.ListAsync(ct)).Where(item => CanRead(item, user)).ToDictionary(item => item.Id);
        var exerciseNames = exerciseCatalog.ToDictionary(item => item.Key, item => item.Value.Name);
        var equipmentNames = (await equipment.ListAsync(ct)).Where(item => CanRead(item, user)).ToDictionary(item => item.Id, item => item.Name);
        var movementNames = (await movements.ListAsync(ct)).Where(item => CanRead(item, user)).ToDictionary(item => item.Id, item => item.Name);

        var blocks = new List<WorkoutBlockAssignmentPresentation>();
        foreach (var assignment in workout.Blocks)
        {
            ct.ThrowIfCancellationRequested();
            var sequence = assignment.Sequence ?? blocks.Count + 1;
            var block = assignment.Block;
            if (block is null && user is not null && assignment.WorkoutBlockId is { } blockId)
            {
                var existing = await workoutBlocks.GetTrackedByIdAsync(blockId, ct);
                if (existing is not null && CanRead(existing, user)) block = FromBlock(existing);
            }

            if (block is null)
            {
                diagnostics.Add($"Block {sequence}: inline block details are unavailable. Provide the block in Structured view.");
                blocks.Add(new(sequence, assignment.WorkoutBlockId ?? default, null));
                continue;
            }

            var segments = new List<WorkoutSegmentPresentation>();
            foreach (var segment in block.Segments ?? [])
            {
                var steps = new List<WorkoutStepPresentation>();
                foreach (var step in segment.Steps ?? [])
                {
                    ct.ThrowIfCancellationRequested();
                    var exercise = step.ExerciseId is { } exerciseId ? exerciseCatalog.GetValueOrDefault(exerciseId) : null;
                    steps.Add(builder.BuildStep(new(step.Id ?? default, step.ExerciseId, step.Sequence, step.StepKind,
                        step.Rest, step.Notes, step.Prescription, exercise, segment.Intent),
                        equipmentNames, exerciseNames, movementNames));
                }

                segments.Add(new(segment.Id ?? default, segment.Name, segment.Sequence, segment.WorkMode,
                    segment.Intent, segment.ScoreType, segment.TimeConstraint, segment.IntervalPrescription,
                    segment.EstimatedSegmentDuration, segment.RestAfterStep, segment.RestAfterSegment, steps));
            }

            blocks.Add(new(sequence, assignment.WorkoutBlockId ?? default,
                new(block.Name, block.BlockType, block.RepeatPrescription, segments)));
        }

        var presentation = new WorkoutPresentation(id, workout.Name, workout.Description,
            workout.EstimatedDuration, blocks, diagnostics);
        var document = formatting.FormatDocument([presentation], definition.Format);
        return new(Encoding.UTF8.GetString(document.Content.Span));
    }

    private static bool CanRead<T>(T entity, User? user) where T : IOwnedData, IVisibilityScoped =>
        user is null || user.Role == UserRole.Admin || entity.Ownership.IsOwnedBy(user) || entity.Visibility.IsVisibleToUser(user.Id);

    private static WorkoutBlockInput FromBlock(WorkoutBlock block) => new()
    {
        Name = block.Name, BlockType = block.BlockType, RepeatPrescription = block.BlockRepeatPrescription,
        Segments = block.Segments.Select(segment => new WorkoutSegmentInput
        {
            Id = segment.Id, Name = segment.Name, Sequence = segment.Sequence, WorkMode = segment.WorkMode,
            Intent = segment.Intent, ScoreType = segment.ScoreType, TimeConstraint = segment.TimeConstraint,
            IntervalPrescription = segment.IntervalPrescription, EstimatedSegmentDuration = segment.EstimatedSegmentDuration,
            RestAfterStep = segment.RestAfterStep, RestAfterSegment = segment.RestAfterSegment,
            Steps = segment.Steps.Select(step => new WorkoutStepInput
            {
                Id = step.Id, Sequence = step.Sequence, StepKind = step.StepKind, ExerciseId = step.ExerciseId,
                Prescription = step.Prescription, Rest = step.Rest, Notes = step.Notes
            }).ToArray()
        }).ToArray()
    };
}
