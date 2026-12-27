using PRLab.Application.Models.Import;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Context;

namespace PRLab.ImportExport.EntitySeeders;

// Management imports deliberately keep PRTool's factory and seeder behavior independent.
internal static class WorkoutImportUpsert
{
    public static EntityImportStatus DetermineAndApply(EntityImportCandidate<Workout> item, Workout? existing,
        WorkoutImportJsonDto input, ImportExecutionOptions options,
        Func<WorkoutImportJsonDto, ImportExecutionOptions, Workout> materialize,
        ExerciseSeedCatalog exercises, EquipmentSeedCatalog equipment, HashSet<WorkoutBlockId> sharedBlocks, Func<User> seedUser)
    {
        if (item.Action == ImportOperation.Ignore) return EntityImportStatus.Ignored;
        if (existing is null) return EntityImportStatus.Create;
        if (item.Action == ImportOperation.CreateIfMissing) return EntityImportStatus.Ignored;

        var previous = WorkoutImportJsonDto.FromWorkout(existing, equipment);
        var normalized = Normalize(input, previous, options.IgnoreTopLevelIds) with { Origin = previous.Origin, OwnerUserId = previous.OwnerUserId, VisibilityScope = input.VisibilityScope ?? previous.VisibilityScope, Provenance = previous.Provenance };
        var candidate = materialize(normalized, options with { IgnoreTopLevelIds = false });
        SetNestedIdentities(candidate, normalized, false, exercises);
        var resolved = WorkoutImportJsonDto.FromWorkout(candidate, equipment);
        resolved = resolved with { Blocks = resolved.Blocks.Select(assignment =>
        {
            var original = previous.Blocks.FirstOrDefault(entry => entry.Block.Id == assignment.Block.Id)?.Block;
            return original is null ? assignment : assignment with
            {
                Block = assignment.Block with { Origin = original.Origin, OwnerUserId = original.OwnerUserId, VisibilityScope = original.VisibilityScope }
            };
        }).ToArray() };
        var blocksChanged = !WorkoutImportComparison.Same(previous.Blocks, resolved.Blocks);
        var description = DescriptionUpdate.FromDescription(candidate.Description, (PRLab.Domain.Utilities.LocalizationHelper.Language?)null, seedUser());
        var descriptionChanged = existing.Description.WouldChangeContent(description.Content, description.Language) &&
            (!string.IsNullOrWhiteSpace(description.Content) || !string.IsNullOrWhiteSpace(existing.Description.GetContent(description.Language)));
        var durationChanged = existing.EstimatedDuration != candidate.EstimatedDuration;
        if (!blocksChanged && !descriptionChanged && !durationChanged && existing.Name == candidate.Name)
            return EntityImportStatus.Unchanged;

        var assignments = new List<WorkoutBlockAssignmentUpdate>();
        if (blocksChanged)
        {
            foreach (var assignment in candidate.Blocks)
            {
                var original = existing.Blocks.SingleOrDefault(current => current.Id == assignment.Id);
                var block = assignment.WorkoutBlock;
                if (original is not null && original.WorkoutBlockId == block.Id)
                {
                    var before = WorkoutBlockImportJsonDto.FromWorkoutBlock(original.WorkoutBlock, equipment);
                    var after = WorkoutBlockImportJsonDto.FromWorkoutBlock(block, equipment) with
                    { Origin = before.Origin, OwnerUserId = before.OwnerUserId, VisibilityScope = before.VisibilityScope };
                    if (WorkoutImportComparison.Same(before, after))
                    {
                        block = original.WorkoutBlock;
                    }
                    else if (sharedBlocks.Contains(block.Id))
                    {
                        block = original.WorkoutBlock.CloneWithContent(block, seedUser());
                    }
                    else
                    {
                        original.WorkoutBlock.ApplyContent(block, seedUser(), preserveVisibility: true);
                        block = original.WorkoutBlock;
                    }
                }
                assignments.Add(new WorkoutBlockAssignmentUpdate
                {
                    Id = original?.Id, Sequence = assignment.Sequence, WorkoutBlock = block
                });
            }
        }

        existing.Update(new WorkoutUpdate
        {
            Name = candidate.Name,
            Description = descriptionChanged ? description : null,
            EstimatedDuration = candidate.EstimatedDuration,
            WasEstimatedDurationProvided = durationChanged,
            Blocks = blocksChanged ? assignments : null,
            UpdatedBy = seedUser()
        });
        return EntityImportStatus.Update;
    }

    public static void SetNestedIdentities(Workout workout, WorkoutImportJsonDto input, bool ignoreIds, ExerciseSeedCatalog exercises)
    {
        var replacements = new List<WorkoutBlockAssignment>();
        var blocksById = new Dictionary<WorkoutBlockId, WorkoutBlock>();
        foreach (var assignment in workout.Blocks)
        {
            var source = input.Blocks.OrderBy(entry => entry.Sequence).ElementAt(replacements.Count);
            var block = assignment.WorkoutBlock;
            var replacement = block.EmptyContentCopy();
            foreach (var segment in block.Segments)
            {
                var segmentDto = source.Block.Segments.Single(entry => entry.Sequence == segment.Sequence);
                var copy = WorkoutBlockSegment.NewWithId(segment.Id, block.Id, segment.Name, segment.Sequence,
                    segment.WorkMode, segment.Intent, segment.ScoreType, segment.TimeConstraint, segment.IntervalPrescription,
                    segment.EstimatedSegmentDuration, segment.RestAfterStep, segment.RestAfterSegment);
                foreach (var step in segment.Steps)
                {
                    var stepDto = segmentDto.Steps.Single(entry => entry.Sequence == step.Sequence);
                    copy.AddStep(step with
                    {
                        Id = !ignoreIds && stepDto.Id is { } id ? WorkoutBlockSegmentStepId.FromGuid(id) : step.Id,
                        Exercise = step.ExerciseId is { } exerciseId ? exercises.GetRequiredById(exerciseId) : null
                    });
                }
                replacement.AddSegment(copy);
            }
            var identity = !ignoreIds && source.Id is { } assignmentId
                ? WorkoutBlockAssignmentId.FromGuid(assignmentId) : assignment.Id;
            block.ApplyContent(replacement, null);
            if (!blocksById.TryGetValue(block.Id, out var resolvedBlock))
            {
                resolvedBlock = block;
                blocksById.Add(block.Id, block);
            }
            replacements.Add(WorkoutBlockAssignment.New(workout.Id, resolvedBlock, source.Sequence) with { Id = identity });
        }
        foreach (var assignment in workout.Blocks) workout.RemoveBlock(assignment.Id);
        foreach (var replacement in replacements) workout.AddBlock(replacement);
    }

    public static void ValidateContents(WorkoutImportJsonDto input)
    {
        foreach (var step in input.Blocks.SelectMany(assignment => assignment.Block.Segments).SelectMany(segment => segment.Steps))
        {
            var prescription = step.Prescription;
            if (prescription is null) continue;
            if (prescription.Partition is { } partition && (partition.RepeatDetails is null || partition.RepeatDetails.Any(repeat => repeat is null)) ||
                prescription.EquipmentConfigurationOverrides?.Any(configuration => configuration is null) == true ||
                prescription.ExecutionOverrides?.Any(execution => execution is null || execution.ExecutionDetails is null ||
                    execution.ExecutionDetails.PositionExecutions is null || execution.ExecutionDetails.PositionExecutions.Any(position => position is null)) == true ||
                prescription.AssistanceOverrides?.Any(assistance => assistance is null || assistance.Configurations is null ||
                    assistance.Configurations.Any(configuration => configuration is null)) == true)
                throw new ArgumentException("Workout prescriptions and override collections must contain valid entries, not null values.");
        }
    }

    public static void ValidateIdentities(WorkoutImportJsonDto input)
    {
        Check(input.Blocks.Select(assignment => assignment.Id), "assignment");
        var blockGroups = input.Blocks.Select(assignment => assignment.Block).Where(block => block.Id.HasValue).GroupBy(block => block.Id);
        if (blockGroups.Any(group => group.Key == Guid.Empty || group.Any(block => !WorkoutImportComparison.Same(group.First(), block))))
            throw new ArgumentException("Repeated workout block identifiers must have identical content.");
        var blocks = input.Blocks.Select(assignment => assignment.Block).ToArray();
        var uniqueBlocks = blocks.Where(block => block.Id is null)
            .Concat(blocks.Where(block => block.Id.HasValue).DistinctBy(block => block.Id)).ToArray();
        Check(uniqueBlocks.SelectMany(block => block.Segments).Select(segment => segment.Id), "segment");
        Check(uniqueBlocks.SelectMany(block => block.Segments).SelectMany(segment => segment.Steps).Select(step => step.Id), "step");
    }

    public static async Task ValidatePersistedIdentitiesAsync(PRLabPgDBContext db, WorkoutImportJsonDto resolved,
        WorkoutImportJsonDto? existing, CancellationToken ct)
    {
        var assignments = resolved.Blocks.Select(entry => entry.Id).OfType<Guid>().Select(WorkoutBlockAssignmentId.FromGuid).ToArray();
        var blocks = resolved.Blocks.Select(entry => entry.Block.Id).OfType<Guid>().Select(WorkoutBlockId.FromGuid).ToArray();
        var segments = resolved.Blocks.SelectMany(entry => entry.Block.Segments).Select(entry => entry.Id).OfType<Guid>().Select(WorkoutBlockSegmentId.FromGuid).ToArray();
        var steps = resolved.Blocks.SelectMany(entry => entry.Block.Segments).SelectMany(entry => entry.Steps)
            .Select(entry => entry.Id).OfType<Guid>().Select(WorkoutBlockSegmentStepId.FromGuid).ToArray();
        var persistedAssignments = await db.WorkoutBlockAssignments.AsNoTracking().Where(entry => assignments.Contains(entry.Id)).Select(entry => entry.Id.Value).ToArrayAsync(ct);
        var persistedBlocks = await db.WorkoutBlocks.AsNoTracking().Where(entry => blocks.Contains(entry.Id)).Select(entry => entry.Id.Value).ToArrayAsync(ct);
        var persistedSegments = await db.WorkoutBlockSegments.AsNoTracking().Where(entry => segments.Contains(entry.Id))
            .Select(entry => new { entry.Id, entry.WorkoutBlockId }).ToArrayAsync(ct);
        var persistedSteps = await db.WorkoutBlockSegmentSteps.AsNoTracking().Where(entry => steps.Contains(entry.Id))
            .Select(entry => new { entry.Id, entry.SegmentId }).ToArrayAsync(ct);
        foreach (var assignment in resolved.Blocks)
        {
            foreach (var segment in assignment.Block.Segments)
            {
                if (persistedSegments.Any(entry => entry.Id.Value == segment.Id && entry.WorkoutBlockId.Value != assignment.Block.Id))
                    throw new ArgumentException("Segment identifiers must retain their existing block parent.");
                if (segment.Steps.Any(step => persistedSteps.Any(entry => entry.Id.Value == step.Id && entry.SegmentId.Value != segment.Id)))
                    throw new ArgumentException("Step identifiers must retain their existing segment parent.");
            }
        }
        EnsureOwned(persistedAssignments, existing?.Blocks.Select(entry => entry.Id!.Value) ?? [], "assignment");
        EnsureOwned(persistedBlocks, existing?.Blocks.Select(entry => entry.Block.Id!.Value) ?? [], "block");
        EnsureOwned(persistedSegments.Select(entry => entry.Id.Value), existing?.Blocks.SelectMany(entry => entry.Block.Segments).Select(entry => entry.Id!.Value) ?? [], "segment");
        EnsureOwned(persistedSteps.Select(entry => entry.Id.Value), existing?.Blocks.SelectMany(entry => entry.Block.Segments).SelectMany(entry => entry.Steps).Select(entry => entry.Id!.Value) ?? [], "step");
    }

    public static void ValidateBatchIdentities(
        IReadOnlyList<(WorkoutImportJsonDto Resolved, WorkoutImportJsonDto? Existing)> entries, Action<Guid?, string> conflict)
    {
        var identities = entries.SelectMany(entry => NestedIdentities(entry.Resolved)
            .Except(entry.Existing is null ? [] : NestedIdentities(entry.Existing))
            .Select(identity => (WorkoutId: entry.Resolved.Id, identity.Kind, identity.Id)));
        foreach (var group in identities.GroupBy(identity => (identity.Kind, identity.Id)).Where(group => group.Count() > 1))
        {
            foreach (var id in group.Select(identity => identity.WorkoutId).Distinct())
                conflict(id, $"Workout {group.Key.Kind} ID '{group.Key.Id}' is used by multiple import entries.");
        }
    }

    public static WorkoutImportJsonDto Normalize(WorkoutImportJsonDto input, WorkoutImportJsonDto existing, bool ignoreIds) => input with
    {
        Id = existing.Id,
        Blocks = input.Blocks.OrderBy(assignment => assignment.Sequence)
            .Select(assignment => NormalizeAssignment(assignment, existing, ignoreIds)).ToArray()
    };

    private static IEnumerable<(string Kind, Guid? Id)> NestedIdentities(WorkoutImportJsonDto workout) =>
        workout.Blocks.SelectMany(assignment =>
            new[] { (Kind: "assignment", Id: assignment.Id), (Kind: "block", Id: assignment.Block.Id) }
                .Concat(assignment.Block.Segments.SelectMany(segment =>
                    new[] { (Kind: "segment", Id: segment.Id) }.Concat(segment.Steps.Select(step => (Kind: "step", Id: step.Id)))))).Distinct();

    private static WorkoutBlockAssignmentImportJsonDto NormalizeAssignment(
        WorkoutBlockAssignmentImportJsonDto assignment, WorkoutImportJsonDto existing, bool ignoreIds)
    {
        var original = !ignoreIds && assignment.Id is { } id
            ? existing.Blocks.SingleOrDefault(entry => entry.Id == id)
            : !ignoreIds && assignment.Block.Id is { } blockId
                ? existing.Blocks.FirstOrDefault(entry => entry.Block.Id == blockId && entry.Sequence == assignment.Sequence)
                    ?? existing.Blocks.FirstOrDefault(entry => entry.Block.Id == blockId)
                : existing.Blocks.SingleOrDefault(entry => entry.Sequence == assignment.Sequence);
        if (!ignoreIds && assignment.Id is not null && original is null)
            throw new ArgumentException("Assignment identifiers must belong to the matched workout.");
        if (original is not null && !ignoreIds && assignment.Block.Id is { } requestedBlock && requestedBlock != original.Block.Id)
            throw new ArgumentException("An existing assignment cannot reference a different block directly.");
        return assignment with
        {
            Id = original?.Id ?? (ignoreIds ? null : assignment.Id),
            Block = assignment.Block with
            {
                Id = original?.Block.Id ?? (ignoreIds ? null : assignment.Block.Id),
                Segments = assignment.Block.Segments.Select(segment => NormalizeSegment(segment, original?.Block, ignoreIds)).ToArray()
            }
        };
    }

    private static WorkoutBlockSegmentImportJsonDto NormalizeSegment(
        WorkoutBlockSegmentImportJsonDto segment, WorkoutBlockImportJsonDto? original, bool ignoreIds)
    {
        var previous = !ignoreIds && segment.Id is { } segmentId
            ? original?.Segments.SingleOrDefault(entry => entry.Id == segmentId)
            : original?.Segments.SingleOrDefault(entry => entry.Sequence == segment.Sequence);
        return segment with
        {
            Id = previous?.Id ?? (ignoreIds ? null : segment.Id),
            Intent = segment.Intent with
            {
                MeasurementTargets = segment.Intent.MeasurementTargets ?? previous?.Intent.MeasurementTargets
            },
            Steps = segment.Steps.Select(step => NormalizeStep(step, previous, ignoreIds)).ToArray()
        };
    }

    private static WorkoutBlockSegmentStepImportJsonDto NormalizeStep(
        WorkoutBlockSegmentStepImportJsonDto step, WorkoutBlockSegmentImportJsonDto? previous, bool ignoreIds)
    {
        var original = !ignoreIds && step.Id is { } stepId
            ? previous?.Steps.SingleOrDefault(entry => entry.Id == stepId)
            : previous?.Steps.SingleOrDefault(entry => entry.Sequence == step.Sequence);
        return step with
        {
            Id = original?.Id ?? (ignoreIds ? null : step.Id),
            Prescription = step.Prescription is { } prescription ? prescription with
            {
                EquipmentConfigurationOverrides = prescription.EquipmentConfigurationOverrides ?? original?.Prescription?.EquipmentConfigurationOverrides,
                ExecutionOverrides = prescription.ExecutionOverrides ?? original?.Prescription?.ExecutionOverrides,
                AssistanceOverrides = prescription.AssistanceOverrides ?? original?.Prescription?.AssistanceOverrides,
                MeasurementOverrides = prescription.MeasurementOverrides ?? original?.Prescription?.MeasurementOverrides,
                Partition = prescription.Partition is { } partition ? partition with
                {
                    RepeatDetails = partition.RepeatDetails.Select(repeat => repeat with
                    {
                        MeasurementOverrides = repeat.MeasurementOverrides ??
                            original?.Prescription?.Partition?.RepeatDetails
                                .SingleOrDefault(previousRepeat => previousRepeat.Sequence == repeat.Sequence)?.MeasurementOverrides
                    }).ToArray()
                } : null
            } : null
        };
    }

    private static void Check(IEnumerable<Guid?> ids, string kind)
    {
        var supplied = ids.OfType<Guid>().ToArray();
        if (supplied.Contains(Guid.Empty) || supplied.Distinct().Count() != supplied.Length)
            throw new ArgumentException($"Workout {kind} identifiers must be nonempty and unique.");
    }

    private static void EnsureOwned(IEnumerable<Guid> persisted, IEnumerable<Guid> allowed, string kind)
    {
        if (persisted.Except(allowed).Any())
            throw new ArgumentException($"Workout {kind} identity already belongs to another aggregate.");
    }
}
