using System.Text;
using PRLab.Application.Features.Workout;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Mapping.Domain;
using PRLab.Formatting.Presentation.Workout;

namespace PRLab.ImportExport.Import;

public sealed class WorkoutReviewFormattingService(IFormattingService<WorkoutPresentation> formatting,
    WorkoutPresentationBuilder builder, IExerciseRepository exercises, IEquipmentRepository equipment,
    IMovementRepository movements) : IWorkoutReviewFormattingService
{
    public async Task<WorkoutReviewFormattedContent> FormatAsync(WorkoutReviewItem workout, string format, CancellationToken ct)
    {
        if (workout.MappingError is { } error)
            throw new ArgumentException(error);
        var definition = formatting.Formats.SingleOrDefault(item => item.Id == format &&
            item.ContentType is "text/plain" or "text/markdown")
            ?? throw new ArgumentException("Choose a supported workout document format.", nameof(format));

        var exerciseCatalog = (await exercises.ListAsync(ct)).ToDictionary(item => item.Id);
        var exerciseNames = exerciseCatalog.ToDictionary(item => item.Key, item => item.Value.Name);
        var equipmentNames = (await equipment.ListAsync(ct)).ToDictionary(item => item.Id, item => item.Name);
        var movementNames = (await movements.ListAsync(ct)).ToDictionary(item => item.Id, item => item.Name);

        var diagnostics = (workout.PendingCorrections ?? [])
            .Select(issue => string.Join(" ", new[] { issue.Message, issue.SourceReference, issue.SourceText }
                .Where(value => !string.IsNullOrWhiteSpace(value)))).ToList();
        var blocks = new List<WorkoutBlockAssignmentPresentation>();
        foreach (var assignment in workout.Blocks)
        {
            ct.ThrowIfCancellationRequested();
            var sequence = assignment.Sequence ?? blocks.Count + 1;
            if (assignment.Block is not { } block)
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

        var presentation = new WorkoutPresentation(new WorkoutId(workout.Id), workout.Name, workout.Description,
            workout.EstimatedDuration, blocks, diagnostics);
        var document = formatting.FormatDocument([presentation], definition.Format);
        return new(Encoding.UTF8.GetString(document.Content.Span));
    }
}
