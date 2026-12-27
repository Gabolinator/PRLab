using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Workout;

namespace PRLab.Application.WorkoutImport.Normalization;

internal static class WorkoutImportStepResolver
{
    public static IReadOnlyList<WorkoutStepImportDraft> Resolve(WorkoutImportRowDraft row)
    {
        var fragments = row.Prescriptions.Select((draft, index) => new Fragment(draft, index)).ToArray();
        var exercises = row.ExerciseParts.Where(part => part.ExerciseId.HasValue).ToArray();
        var consumed = new HashSet<int>();
        var steps = new List<PositionedStep>();

        foreach (var exercise in exercises)
        {
            var associated =
                fragments
                    .Where(fragment => IsForExercise(fragment.Draft, exercise) ||
                        (exercises.Length == 1 && fragment.Draft.ExerciseId is null && fragment.Draft.Step.Partition is not null))
                    .ToArray();
            var interpretation =
                row.ExerciseInterpretations
                    .FirstOrDefault(item => item.Exercise.Id == exercise.ExerciseId &&
                        item.Source.Reference == exercise.SourceReference &&
                        item.Source.Offset == exercise.SourceOffset);
            var column = interpretation?.Source.ColumnIndex;
            var equipment = ResolveEquipment(interpretation?.SemanticItems ?? []);
            var techniques = interpretation?.SemanticItems.OfType<WorkoutTechniqueSemantic>().ToArray() ?? [];
            var assistance = interpretation?.SemanticItems.OfType<WorkoutAssistanceSemantic>().ToArray() ?? [];
            var executionCues = interpretation?.SemanticItems.OfType<WorkoutExecutionCueSemantic>().ToArray() ?? [];
            var position = (column ?? associated.FirstOrDefault()?.Draft.SourceColumnIndex ?? 0, exercise.SourceOffset ?? 0);
            foreach (var step in ResolveExerciseSteps(row, exercise, associated, fragments, consumed))
            {
                var stepPosition = step.SourceReference == exercise.SourceReference && step.SourceOffset is { } offset
                    ? (position.Item1, offset)
                    : position;
                steps.Add(new PositionedStep(
                    step with
                    {
                        EquipmentConfigurations = equipment,
                        TechniqueRequirements = techniques,
                        AssistanceRequirements = assistance.Length == 0 ? step.AssistanceRequirements : assistance,
                        Execution = executionCues.Length == 0
                            ? step.Execution
                            : (step.Execution ?? new WorkoutExecutionImportDraft()) with
                            {
                                Cues = ResolveExecutionCues((step.Execution?.Cues ?? []).Concat(executionCues))
                            }
                    },
                    stepPosition));
            }
        }

        steps.AddRange(
            fragments
                .Where(fragment => !consumed.Contains(fragment.Index))
                .Select(fragment => new PositionedStep(fragment.Draft.Step, (
                    fragment.Draft.SourceColumnIndex ?? 0,
                    fragment.Draft.Step.SourceOffset ?? fragment.Index))));

        return steps
            .OrderBy(entry => entry.Position)
            .Select(entry => entry.Step)
            .ToArray();
    }

    private static WorkoutExecutionCueSemantic[] ResolveExecutionCues(IEnumerable<WorkoutExecutionCueSemantic> cues)
    {
        var sources = cues.ToArray();
        var phases = sources
            .OfType<WorkoutDynamicExecutionSemantic>()
            .DistinctBy(cue => (cue.Phase, cue.Scope, cue.Intent, cue.DurationSeconds, cue.HasExplicitDuration));
        return phases
            .Cast<WorkoutExecutionCueSemantic>()
            .Concat(sources.OfType<WorkoutStationaryExecutionSemantic>())
            .ToArray();
    }

    private static IReadOnlyList<WorkoutEquipmentConfigurationDraft> ResolveEquipment(
        IReadOnlyList<WorkoutImportSemanticItem> semantics)
    {
        var equipment = semantics.OfType<WorkoutEquipmentSemantic>().ToLookup(item => item.Origin);
        var settings = semantics
            .Where(item => item is WorkoutEquipmentQuantitySemantic or WorkoutEquipmentHeightSemantic or WorkoutEquipmentUnitSemantic)
            .ToLookup(item => item.Origin);
        var configurations = new List<WorkoutEquipmentConfigurationDraft>();

        foreach (var origin in equipment.Select(group => group.Key).Concat(settings.Select(group => group.Key)).Distinct())
        {
            var occurrences = equipment[origin].DistinctBy(item => (item.EquipmentId, item.Name, item.Quantity, item.HeightCentimeters, item.Relation)).ToArray();
            var qualifiers = settings[origin];
            var quantities = qualifiers.OfType<WorkoutEquipmentQuantitySemantic>().Select(item => (int?)item.Quantity).ToArray();
            var heights = qualifiers.OfType<WorkoutEquipmentHeightSemantic>().Select(item => (decimal?)item.Height).ToArray();
            var units = qualifiers.OfType<WorkoutEquipmentUnitSemantic>().Select(item => item.Unit)
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

            if (occurrences.Length != 1)
            {
                if (qualifiers.Any())
                {
                    configurations.Add(new(null, origin.Source.Text, origin,
                        AssociationIssue: "Equipment settings do not identify a single equipment occurrence."));
                    continue;
                }

                configurations.AddRange(occurrences.Select(item => new WorkoutEquipmentConfigurationDraft(
                    item.EquipmentId, item.Name, origin, item.Quantity, item.HeightCentimeters,
                    item.HeightCentimeters.HasValue ? EquipmentMeasurementUnit.Centimeters : null, item.Relation)));
                continue;
            }

            var equipmentItem = occurrences[0];
            var distinctQuantities = quantities.Append(equipmentItem.Quantity).OfType<int>().Distinct().ToArray();
            var distinctHeights = heights.Append(equipmentItem.HeightCentimeters).OfType<decimal>().Distinct().ToArray();
            if (distinctQuantities.Length > 1 || distinctHeights.Length > 1 || units.Length > 1 ||
                equipmentItem.HeightCentimeters.HasValue && units.Any(unit => !unit.Equals("cm", StringComparison.OrdinalIgnoreCase)))
            {
                configurations.Add(new(equipmentItem.EquipmentId, equipmentItem.Name, origin,
                    AssociationIssue: "Conflicting equipment settings in the same occurrence."));
                continue;
            }

            var unit = (units.SingleOrDefault()?.ToLowerInvariant(), equipmentItem.HeightCentimeters.HasValue) switch
            {
                ("cm", _) or (null, true) => EquipmentMeasurementUnit.Centimeters,
                ("in", _) => EquipmentMeasurementUnit.Inches,
                _ => (EquipmentMeasurementUnit?)null
            };
            if (distinctHeights.Length == 1 && unit is null || distinctHeights.Length == 0 && units.Length != 0)
            {
                configurations.Add(new(equipmentItem.EquipmentId, equipmentItem.Name, origin,
                    AssociationIssue: "Equipment height requires a supported unit and a measurement."));
                continue;
            }

            configurations.Add(new(
                equipmentItem.EquipmentId,
                equipmentItem.Name,
                origin,
                distinctQuantities.Length == 1 ? distinctQuantities[0] : null,
                distinctHeights.Length == 1 ? distinctHeights[0] : null,
                unit,
                equipmentItem.Relation));
        }

        return configurations;
    }

    private static bool IsForExercise(WorkoutImportPrescriptionDraft fragment, WorkoutImportExercisePart exercise) =>
        fragment.ExerciseId == exercise.ExerciseId &&
        fragment.ExerciseSourceReference == exercise.SourceReference &&
        fragment.ExerciseSourceOffset == exercise.SourceOffset;

    private static IEnumerable<WorkoutStepImportDraft> ResolveExerciseSteps(
        WorkoutImportRowDraft row,
        WorkoutImportExercisePart exercise,
        IReadOnlyList<Fragment> associated,
        IReadOnlyList<Fragment> fragments,
        HashSet<int> consumed)
    {
        var work = associated.Where(fragment => fragment.Draft.Step.Work is not null).ToArray();
        var loads = associated.Where(fragment => fragment.Draft.Step is { Work: null, Load: not null }).ToArray();
        var modifiers =
            associated
                .Where(fragment => fragment.Draft.Step is { Work: null, Load: null, Partition: null, Rest: null } &&
                    fragment.Draft.TimeCapSeconds is null &&
                    (fragment.Draft.Step.Cadence is not null || fragment.Draft.Step.Execution is not null ||
                        fragment.Draft.Step.MeasurementTargets.Count > 0))
                .ToArray();
        var partitions = associated.Where(fragment => fragment.Draft.Step.Partition is not null).ToArray();
        var sharedLoad = SingleValue(loads.Select(fragment => fragment.Draft.Step.Load));
        var sharedMeasurements = modifiers.SelectMany(fragment => fragment.Draft.Step.MeasurementTargets).Distinct().ToArray();
        var positionedPauses =
            modifiers
                .Select(fragment => fragment.Draft.Step.Execution?.Pause)
                .OfType<WorkoutPauseImportDraft>()
                .ToArray();
        var sharedPause = SingleValue(positionedPauses.Where(pause => pause.Position.HasValue)) ??
            SingleValue(positionedPauses);
        var sharedHold = SingleValue(modifiers.Select(fragment => fragment.Draft.Step.Execution?.Hold));
        var selfPaced = modifiers.Any(fragment => IsSelfPaced(fragment.Draft.Step.Cadence));
        var anchors = work.Length > 0 ? work : loads;
        var explicitPartition = partitions.Length == 1 && work.Length == 1 ? partitions[0] : null;

        foreach (var anchor in anchors.DefaultIfEmpty())
        {
            var step = anchor?.Draft.Step;
            if (anchor is not null)
            {
                consumed.Add(anchor.Index);
            }

            var load = step?.Load;
            if (sharedLoad is not null && work.Length == 1 && (load is null || load == sharedLoad))
            {
                load = sharedLoad;
                foreach (var fragment in loads)
                {
                    consumed.Add(fragment.Index);
                }
            }

            var measurements = (step?.MeasurementTargets ?? []).Concat(sharedMeasurements).Distinct().ToArray();
            var pause = step?.Execution?.Pause ?? sharedPause;
            var hold = step?.Execution?.Hold ?? sharedHold;
            var execution = step?.Execution;
            if (pause is not null || hold is not null)
            {
                execution = (execution ?? new WorkoutExecutionImportDraft()) with { Pause = pause, Hold = hold };
            }

            var cadence = step?.Cadence;
            if (selfPaced)
            {
                cadence = cadence is null
                    ? WorkoutCadenceImportDraft.Create(null, true)
                    : cadence with { Type = cadence.Type | WorkoutCadenceType.SelfPaced };
            }

            var hasFixedInterval = cadence?.HasFixedIntervalInformation == true;
            var partition = step?.Partition;
            var resolvedWork = step?.Work;

            if (explicitPartition is not null && resolvedWork is { SetCount: null or 1 } &&
                !hasFixedInterval)
            {
                partition = explicitPartition.Draft.Step.Partition;
                consumed.Add(explicitPartition.Index);
            }
            else if (partition is null && resolvedWork?.SetCount > 1 && !hasFixedInterval)
            {
                partition = new WorkoutWorkPartitionImportDraft
                {
                    Strategy = WorkPartitionStrategy.Repeated,
                    RepeatCount = resolvedWork.SetCount
                };
            }

            if (!hasFixedInterval && resolvedWork is not null &&
                (resolvedWork.SetCount == 1 || partition is not null))
            {
                resolvedWork = resolvedWork with { SetCount = null };
            }

            var notes = new List<string?> { step?.Notes };
            if (partition is { RestBetweenRepeats: null, Strategy: WorkPartitionStrategy.SplitAnyhow or WorkPartitionStrategy.Repeated } &&
                anchor is not null && anchors.Length == 1)
            {
                var restAnchor = explicitPartition is not null && explicitPartition.Index > anchor.Index
                    ? explicitPartition
                    : anchor;
                var rest = FindPartitionRest(row, exercise, restAnchor, fragments, consumed);
                if (rest is not null)
                {
                    partition = partition with { RestBetweenRepeats = rest.Draft.Step.Rest };
                    consumed.Add(rest.Index);
                    if (partition.Strategy == WorkPartitionStrategy.SplitAnyhow)
                    {
                        notes.AddRange(GetTextBetween(row, restAnchor, rest));
                    }
                }
            }

            foreach (var modifier in modifiers)
            {
                var cue = modifier.Draft.Step;
                var cuePause = cue.Execution?.Pause;
                if (cue.MeasurementTargets.All(measurements.Contains) &&
                    (cuePause is null || cuePause == pause || cuePause.Position is null && pause is not null) &&
                    (cue.Execution?.Hold is null || cue.Execution.Hold == hold) &&
                    (cue.Cadence?.IntervalSeconds is null || cue.Cadence.IntervalSeconds == cadence?.IntervalSeconds))
                {
                    consumed.Add(modifier.Index);
                    notes.Add(cue.Notes);
                }
            }

            yield return new WorkoutStepImportDraft
            {
                SourceText = step?.SourceText ?? exercise.SourceText,
                SourceReference = step?.SourceReference ?? exercise.SourceReference,
                SourceOffset = step?.SourceOffset ?? exercise.SourceOffset,
                ExerciseName = exercise.ExerciseName,
                ExerciseId = exercise.ExerciseId,
                StepKind = WorkoutStepKind.Exercise,
                Work = resolvedWork,
                Load = load,
                Rest = step?.Rest,
                Partition = partition,
                Cadence = cadence,
                Execution = execution,
                MeasurementTargets = measurements,
                Order = step?.Order,
                Attributes = exercise.Attributes,
                Notes = CombineNotes(notes),
                Confidence = step?.Confidence ?? 1
            };
        }

        foreach (var fragment in loads.Where(fragment => !consumed.Contains(fragment.Index)))
        {
            consumed.Add(fragment.Index);
            yield return fragment.Draft.Step with { Attributes = exercise.Attributes };
        }
    }

    private static Fragment? FindPartitionRest(
        WorkoutImportRowDraft row,
        WorkoutImportExercisePart exercise,
        Fragment partitionAnchor,
        IReadOnlyList<Fragment> fragments,
        HashSet<int> consumed)
    {
        var candidates =
            fragments
                .Skip(partitionAnchor.Index + 1)
                .TakeWhile(fragment => fragment.Draft.SourceReference == partitionAnchor.Draft.SourceReference &&
                    fragment.Draft.Step.Work is null && fragment.Draft.Step.Partition is null &&
                    fragment.Draft.TimeCapSeconds is null)
                .Where(fragment => fragment.Draft.Step.Rest is not null && !consumed.Contains(fragment.Index) &&
                    !row.ExerciseParts.Any(next => next != exercise &&
                        next.SourceReference == fragment.Draft.SourceReference &&
                        next.SourceOffset > partitionAnchor.Draft.Step.SourceOffset &&
                        next.SourceOffset < fragment.Draft.Step.SourceOffset) &&
                    !GetTextBetween(row, partitionAnchor, fragment).Any(text => text.Contains('|')))
                .Take(2)
                .ToArray();

        return candidates.Length == 1 ? candidates[0] : null;
    }

    private static IEnumerable<string> GetTextBetween(WorkoutImportRowDraft row, Fragment start, Fragment end) =>
        row.UnconsumedText
            .Where(fragment => fragment.SourceReference == start.Draft.SourceReference &&
                fragment.SourceOffset > start.Draft.Step.SourceOffset &&
                fragment.SourceOffset < end.Draft.Step.SourceOffset)
            .Select(fragment => fragment.Text.Trim(' ', ',', '\t'))
            .Where(text => text.Length > 0);

    private static bool IsSelfPaced(WorkoutCadenceImportDraft? cadence) =>
        cadence?.Type.HasFlag(WorkoutCadenceType.SelfPaced) == true;

    private static T? SingleValue<T>(IEnumerable<T?> values) where T : class
    {
        var distinct = values.OfType<T>().Distinct().Take(2).ToArray();
        return distinct.Length == 1 ? distinct[0] : null;
    }

    private static string? CombineNotes(IEnumerable<string?> notes)
    {
        var text = string.Join("\n", notes.Where(note => !string.IsNullOrWhiteSpace(note)).Distinct());
        return text.Length == 0 ? null : text;
    }

    private sealed record Fragment(WorkoutImportPrescriptionDraft Draft, int Index);

    private sealed record PositionedStep(WorkoutStepImportDraft Step, (int Column, int Offset) Position);
}
