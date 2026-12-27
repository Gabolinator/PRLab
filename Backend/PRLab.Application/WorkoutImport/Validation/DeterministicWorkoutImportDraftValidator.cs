using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using static PRLab.Application.WorkoutImport.Model.Validation.WorkoutImportValidationCodes;

namespace PRLab.Application.WorkoutImport.Validation;

public sealed class DeterministicWorkoutImportDraftValidator : IWorkoutImportDraftValidator
{
    public Task<WorkoutImportValidationResult> ValidateAsync(
        IReadOnlyList<WorkoutImportDraft> drafts,
        WorkoutImportContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(drafts);
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var validation = new ValidationRun(context);
        foreach (var draft in drafts)
        {
            ct.ThrowIfCancellationRequested();
            validation.ValidateDraft(draft, ct);
        }

        return Task.FromResult(new WorkoutImportValidationResult { Issues = validation.Issues.ToArray() });
    }

    private sealed class ValidationRun(WorkoutImportContext context)
    {
        private readonly IReadOnlyDictionary<ExerciseId, WorkoutImportExerciseReference> exercises =
            context.Exercises.ToDictionary(exercise => exercise.Id);
        private readonly IReadOnlyDictionary<EquipmentId, WorkoutImportEquipmentReference> equipment =
            context.Equipment.ToDictionary(reference => reference.Id);
        private readonly HashSet<(WorkoutImportValidationIssue Issue, int? TargetOffset)> reportedInScope = [];
        private WorkoutImportValidationLocation location = new();
        private int? targetOffset;

        public List<WorkoutImportValidationIssue> Issues { get; } = [];

        public void ValidateDraft(WorkoutImportDraft draft, CancellationToken ct)
        {
            var draftLocation = new WorkoutImportValidationLocation
            {
                WorkoutDate = draft.Date == default ? null : DateOnly.FromDateTime(draft.Date),
                SourceReference = draft.SourceReference
            };
            foreach (var row in draft.Rows)
            {
                ct.ThrowIfCancellationRequested();
                reportedInScope.Clear();
                var rowLocation = draftLocation with
                {
                    Order = row.Order,
                    SourceReference = row.SourceReference,
                    SourceText = row.OriginalSourceText ?? row.SourceText
                };
                ValidateRow(row, rowLocation);
            }

            reportedInScope.Clear();
            ValidateIntervalStructure(draft, draftLocation, ct);
            ValidateBlocks(draft, draftLocation, ct);
        }

        private void ValidateIntervalStructure(
            WorkoutImportDraft draft,
            WorkoutImportValidationLocation draftLocation,
            CancellationToken ct)
        {
            targetOffset = null;
            foreach (var row in draft.Rows.Where(WorkoutImportStructureResolver.HasFixedIntervalInformation))
            {
                ct.ThrowIfCancellationRequested();
                location = draftLocation with { Order = row.Order, SourceText = row.OriginalSourceText ?? row.SourceText };
                var matchingBlocks = draft.Blocks.Where(block => block.IsFromRow(row)).ToArray();
                if (matchingBlocks.Length == 0)
                {
                    var (code, message) = WorkoutImportStructureResolver.GetIntervalIssue(row) ??
                        (InvalidIntervalScheduling, "Fixed interval scheduling was recognized but could not be assigned to a dedicated block.");
                    Report(code, message, row.SourceReference);
                }
                else if (!matchingBlocks.Any(block => block.Segments.Any(segment => segment.WorkMode == WorkMode.Intervals ||
                    segment.Steps.Any(step => step.Cadence?.HasFixedIntervalInformation == true))))
                {
                    Report(UnsupportedIntervalScheduling,
                        "Fixed interval scheduling conflicts with the existing block structure.", row.SourceReference);
                }
            }

            foreach (var block in draft.Blocks)
            {
                ct.ThrowIfCancellationRequested();
                location = draftLocation with { Order = block.Order, SourceText = block.Name };
                var source = block.SourceRowReference;
                if (WorkoutImportIntervalValidation.GetBlockIssue(block) is { } blockIssue)
                {
                    Report(InvalidIntervalScheduling, blockIssue, source);
                }

                if (block.Segments.Any(segment => segment.WorkMode == WorkMode.Intervals) &&
                    draft.Rows.Any(row => block.IsFromRow(row) &&
                        (draft.Rows.Count(block.IsFromRow) > 1 ||
                         draft.Blocks.Count(candidate => candidate.IsFromRow(row)) > 1)))
                {
                    Report(InvalidIntervalScheduling, "An interval block requires an unambiguous source row association.", source);
                }

                foreach (var segment in block.Segments)
                {
                    if (WorkoutImportIntervalValidation.GetSegmentIssue(segment) is { } segmentIssue)
                    {
                        Report(InvalidIntervalScheduling, segmentIssue, source);
                    }
                    else if (segment.WorkMode == WorkMode.Intervals && segment.IntervalScope != IntervalScope.PerBlockRepeat)
                    {
                        Report(UnsupportedIntervalScheduling, $"Interval scope '{segment.IntervalScope}' is unsupported by the importer.", source);
                    }
                }
            }
        }

        private static ExerciseId? GetExerciseId(WorkoutImportPrescriptionDraft prescription) =>
            prescription.ExerciseId ?? prescription.Step.ExerciseId;

        private static bool NeedsWorkTarget(WorkoutStepImportDraft step) =>
            step.StepKind == WorkoutStepKind.Exercise && (step.Load is not null || step.MeasurementTargets.Count > 0);

        private static IEnumerable<(ExerciseId Id, string? Reference, int? Offset)> GetExerciseClaims(
            WorkoutImportRowDraft row)
        {
            var parts =
                row.ExerciseParts
                    .Where(part => part.ExerciseId.HasValue)
                    .Select(part => (part.ExerciseId!.Value, part.SourceReference, part.SourceOffset));
            var interpretations = row.ExerciseInterpretations.Select(interpretation =>
                (interpretation.Exercise.Id, interpretation.Source.Reference, (int?)interpretation.Source.Offset));
            var prescriptions =
                row.Prescriptions
                    .Where(prescription => GetExerciseId(prescription).HasValue)
                    .Select(prescription => (
                        GetExerciseId(prescription)!.Value,
                        prescription.ExerciseSourceReference ?? prescription.SourceReference,
                        prescription.ExerciseSourceOffset));
            var semanticTargets =
                GetSemanticItems(row)
                    .Select(item => item.Origin.Target)
                    .OfType<WorkoutExerciseSemanticTarget>()
                    .Select(target => (target.ExerciseId, target.SourceReference, (int?)target.SourceOffset));

            return parts
                .Concat(interpretations)
                .Concat(prescriptions)
                .Concat(semanticTargets);
        }

        private static IEnumerable<WorkoutImportSemanticItem> GetSemanticItems(WorkoutImportRowDraft row) =>
            row.ExerciseInterpretations
                .SelectMany(exercise => exercise.SemanticItems)
                .Concat(row.RowSemanticItems);

        private void ValidateRow(WorkoutImportRowDraft row, WorkoutImportValidationLocation rowLocation)
        {
            var exerciseClaims = GetExerciseClaims(row).Distinct();
            foreach (var claim in exerciseClaims)
            {
                location = rowLocation with
                {
                    ExerciseName = exercises.GetValueOrDefault(claim.Id)?.Name ??
                        row.ExerciseParts.FirstOrDefault(part => part.ExerciseId == claim.Id)?.ExerciseName ??
                        row.ExerciseInterpretations.FirstOrDefault(item => item.Exercise.Id == claim.Id)?.Exercise.Name
                };
                targetOffset = claim.Offset;
                ValidateExercise(claim.Id, claim.Reference ?? row.SourceReference);
            }

            var prescriptionsByTarget = row.Prescriptions.ToLookup(prescription => (
                Id: GetExerciseId(prescription),
                Reference: prescription.ExerciseSourceReference,
                Offset: prescription.ExerciseSourceOffset));
            foreach (var target in prescriptionsByTarget)
            {
                var exercise = target.Key.Id is { } id ? exercises.GetValueOrDefault(id) : null;
                location = rowLocation with
                {
                    ExerciseName = exercise?.Name ?? target.Select(prescription => prescription.Step.ExerciseName).FirstOrDefault(name => name is not null)
                };
                targetOffset = target.Key.Offset;
                var hasWork = target.Any(prescription => prescription.Step.Work is not null);
                var needsWork = target.FirstOrDefault(prescription => NeedsWorkTarget(prescription.Step));
                foreach (var prescription in target)
                {
                    var source = prescription.SourceReference ?? row.SourceReference;
                    if (prescription.ExerciseId is { } prescriptionId &&
                        prescription.Step.ExerciseId is { } stepId && prescriptionId != stepId)
                    {
                        Report(MissingRequiredData, "The prescription and its step refer to different exercise IDs.", source);
                    }

                    ValidatePrescription(prescription.Step, target.Key.Id, exercise, source);
                }

                if (exercise is not null && !hasWork && needsWork is not null)
                {
                    ReportMissingWork(needsWork.SourceReference ?? row.SourceReference);
                }

                if (target.Key.Id.HasValue)
                {
                    var externalLoad = target.FirstOrDefault(prescription => IsExternalLoad(prescription.Step.Load));
                    if (externalLoad is not null)
                    {
                        ValidateExternalLoad(exercise, target.Key.Reference ?? externalLoad.SourceReference ?? row.SourceReference);
                    }

                    ValidateLoadConflicts(target, target.Key.Reference ?? row.SourceReference);
                    if (target.SelectMany(item => item.Step.MeasurementTargets).Distinct()
                        .GroupBy(measurement => (measurement.Type, measurement.Aggregation)).Any(group => group.Count() > 1))
                    {
                        Report(MissingRequiredData, "Conflicting measurement targets require review.", target.Key.Reference ?? row.SourceReference);
                    }
                }
            }

            var semanticItems = GetSemanticItems(row).ToList();
            ValidateLoadSemantics(semanticItems, rowLocation);
            ValidateEquipment(semanticItems, rowLocation);
        }

        private void ValidateExercise(ExerciseId id, string? source)
        {
            if (!exercises.ContainsKey(id))
            {
                Report(UnknownExercise, $"Exercise ID '{id.Value}' is missing from the import catalog.", source);
            }
        }

        private void ValidatePrescription(
            WorkoutStepImportDraft step,
            ExerciseId? id,
            WorkoutImportExerciseReference? exercise,
            string? source)
        {
            if (!id.HasValue)
            {
                ValidateMissingExercise(step, source);
            }

            if (step.Work is { } work)
            {
                ValidateWork(work, exercise, source);
            }

            if (step.Load is { } load)
            {
                ValidateLoad(load, source);
            }
        }

        private void ValidateMissingExercise(WorkoutStepImportDraft step, string? source)
        {
            if (step.Work is not null || step.MeasurementTargets.Count > 0)
            {
                Report(MissingExercise, "A work or measurement prescription has no resolved exercise.", source);
            }
            else if (step.Load is not null)
            {
                Report(MissingRequiredData, "A load prescription has no resolved exercise target.", source);
            }
        }

        private void ValidateWork(
            WorkoutWorkImportDraft work,
            WorkoutImportExerciseReference? exercise,
            string? source)
        {
            if (work.Value <= 0 || work.SetCount is <= 0)
            {
                var setCount = work.SetCount is { } sets ? $" with {sets} sets" : string.Empty;
                Report(InvalidWorkValue, $"Work value '{work.Value}'{setCount} requires a positive value and set count.", source);
            }

            var allowedTypes = exercise?.AllowedWorkTargetTypes;
            var supportedByExercise = allowedTypes is { Count: > 0 }
                ? allowedTypes.Contains(work.TargetType)
                : exercise?.DefaultWorkTargetType is { } defaultType
                    ? defaultType == work.TargetType
                    : allowedTypes is null;
            if (work.TargetType == WorkTargetType.Unspecified || !Enum.IsDefined(work.TargetType) || !supportedByExercise)
            {
                var message = exercise is null
                    ? $"'{work.TargetType}' is not a valid work target type."
                    : $"'{exercise.Name}' does not support the '{work.TargetType}' work target.";
                Report(UnsupportedWorkTarget, message, source);
            }
        }

        private static bool IsExternalLoad(WorkoutLoadImportDraft? load) =>
            load is { Value: > 0 } && Enum.IsDefined(load.Unit);

        private void ValidateLoad(WorkoutLoadImportDraft load, string? source)
        {
            if (load.Value < 0 || !Enum.IsDefined(load.Unit))
            {
                Report(InvalidLoad, $"Load '{load.Value} {load.Unit}' requires a nonnegative value and a valid unit.", source);
            }
        }

        private void ValidateExternalLoad(WorkoutImportExerciseReference? exercise, string? source)
        {
            if (exercise?.AllowedLoadTargetTypes is { } allowedTypes &&
                !allowedTypes.Contains(LoadTargetType.ExternalLoad))
            {
                Report(UnsupportedExternalLoad, $"'{exercise.Name}' does not support external load.", source);
            }
        }

        private void ValidateLoadConflicts(IEnumerable<WorkoutImportPrescriptionDraft> prescriptions, string? source)
        {
            var stepsWithLoad =
                prescriptions
                    .Select(prescription => prescription.Step)
                    .Where(step => step.Load is not null)
                    .ToList();
            // Loads attached to individual work entries can form a progressive series.
            if (stepsWithLoad.Any(step => step.Work is null) &&
                stepsWithLoad.Select(step => step.Load).Distinct().Skip(1).Any())
            {
                Report(ConflictingLoad, "Different loads apply to the same exercise without a per-set assignment.", source);
            }
        }

        private void ValidateLoadSemantics(IReadOnlyList<WorkoutImportSemanticItem> semantics, WorkoutImportValidationLocation rowLocation)
        {
            var conflictingTargets =
                semantics
                    .OfType<WorkoutLoadSemantic>()
                    .GroupBy(load => load.Origin)
                    .Where(group => group.Select(load => (load.Value, load.Unit)).Distinct().Skip(1).Any());
            foreach (var target in conflictingTargets)
            {
                SetSemanticLocation(rowLocation, target.Key);
                Report(ConflictingLoad, "Different loads apply to the same work entry.", target.Key.Source.Reference);
            }
        }

        private void ValidateBlocks(WorkoutImportDraft draft, WorkoutImportValidationLocation draftLocation, CancellationToken ct)
        {
            var rowPrescriptions = draft.Rows.SelectMany(row => row.Prescriptions).ToList();
            var rowExerciseIds =
                draft.Rows
                    .SelectMany(GetExerciseClaims)
                    .Select(claim => claim.Id)
                    .ToHashSet();
            var rowWork = rowPrescriptions.Select(prescription => (GetExerciseId(prescription), prescription.Step.Work)).ToHashSet();
            var rowLoads = rowPrescriptions.Select(prescription => (GetExerciseId(prescription), prescription.Step.Load)).ToHashSet();
            var rowMeasurements = rowPrescriptions.SelectMany(prescription => prescription.Step.MeasurementTargets
                .Select(target => (GetExerciseId(prescription), target))).ToHashSet();
            var steps =
                draft.Blocks
                    .SelectMany(block => block.Segments.SelectMany(segment => segment.Steps.Select(step => (Block: block, Segment: segment, Step: step))));
            var checkedLoadTargets = new HashSet<(WorkoutSegmentImportDraft Segment, ExerciseId Id, int? Order, string SourceText)>();

            foreach (var (block, segment, step) in steps)
            {
                ct.ThrowIfCancellationRequested();
                var id = step.ExerciseId;
                var exercise = id is { } exerciseId ? exercises.GetValueOrDefault(exerciseId) : null;
                location = draftLocation with
                {
                    Order = step.Order ?? block.Order,
                    ExerciseName = exercise?.Name ?? step.ExerciseName,
                    SourceText = step.SourceText
                };
                targetOffset = null;
                var hasNewWork = step.Work is not null && !rowWork.Contains((id, step.Work));
                var hasNewLoad = step.Load is not null && !rowLoads.Contains((id, step.Load));
                var hasNewMeasurements = step.MeasurementTargets.Any(target => !rowMeasurements.Contains((id, target)));
                if (id is { } blockExerciseId && rowExerciseIds.Add(blockExerciseId))
                {
                    ValidateExercise(blockExerciseId, draft.SourceReference);
                }
                else if (id is null && (hasNewWork || hasNewLoad || hasNewMeasurements))
                {
                    ValidateMissingExercise(step, draft.SourceReference);
                }

                if (hasNewWork)
                {
                    ValidateWork(step.Work!, exercise, draft.SourceReference);
                }

                if (hasNewLoad)
                {
                    ValidateLoad(step.Load!, draft.SourceReference);
                    if (id is { } loadExerciseId && IsExternalLoad(step.Load) &&
                        checkedLoadTargets.Add((segment, loadExerciseId, location.Order, step.SourceText)))
                    {
                        ValidateExternalLoad(exercise, draft.SourceReference);
                    }
                }

                if (exercise is not null && step.Work is null && NeedsWorkTarget(step) && (hasNewLoad || hasNewMeasurements))
                {
                    ReportMissingWork(draft.SourceReference);
                }
            }
        }

        private void ValidateEquipment(IReadOnlyList<WorkoutImportSemanticItem> semantics, WorkoutImportValidationLocation rowLocation)
        {
            var equipmentItems = semantics.OfType<WorkoutEquipmentSemantic>().ToList();
            foreach (var item in equipmentItems)
            {
                SetSemanticLocation(rowLocation, item.Origin);
                var source = item.Origin.Source.Reference;
                if (item.EquipmentId is { } id && !equipment.ContainsKey(id))
                {
                    Report(UnknownEquipment, $"Equipment ID '{id.Value}' is missing from the import catalog.", source);
                }

                ValidateEquipmentQuantity(item.Quantity, source);
            }

            foreach (var quantity in semantics.OfType<WorkoutEquipmentQuantitySemantic>())
            {
                SetSemanticLocation(rowLocation, quantity.Origin);
                ValidateEquipmentQuantity(quantity.Quantity, quantity.Origin.Source.Reference);
            }

            var separateSettings = WorkoutEquipmentOccurrence.FindSeparateSettingsOrigins(semantics);
            var duplicates =
                equipmentItems
                    .GroupBy(item => WorkoutEquipmentOccurrence.From(item, separateSettings))
                    .Where(group => group.Skip(1).Any());
            foreach (var group in duplicates)
            {
                var duplicate = group.Skip(1).First();
                SetSemanticLocation(rowLocation, duplicate.Origin);
                Report(DuplicateEquipment, $"Normalized draft still contains duplicate equipment '{duplicate.Name}'.",
                    duplicate.Origin.Source.Reference, WorkoutImportValidationSeverity.Warning);
            }

            ValidateEquipmentHeights(semantics, equipmentItems, rowLocation);
        }

        private void ValidateEquipmentQuantity(int? quantity, string? source)
        {
            if (quantity is <= 0)
            {
                Report(InvalidEquipmentQuantity, $"Equipment quantity '{quantity}' must be greater than zero.", source);
            }
        }

        private void ValidateEquipmentHeights(
            IReadOnlyList<WorkoutImportSemanticItem> semantics,
            IReadOnlyList<WorkoutEquipmentSemantic> equipmentItems,
            WorkoutImportValidationLocation rowLocation)
        {
            var heights =
                equipmentItems
                    .Where(item => item.HeightCentimeters.HasValue)
                    .Select(item => (Item: item, Height: item.HeightCentimeters!.Value, Origin: item.Origin))
                    .ToList();
            var equipmentByOrigin =
                equipmentItems
                    .Where(item => item.EquipmentId.HasValue)
                    .ToLookup(item => item.Origin);
            foreach (var height in semantics.OfType<WorkoutEquipmentHeightSemantic>())
            {
                var source = height.Origin.Source.Reference;
                var candidates = equipmentByOrigin[height.Origin].DistinctBy(item => item.EquipmentId).Take(2).ToList();
                if (candidates.Count == 1)
                {
                    heights.Add((candidates[0], height.Height, height.Origin));
                }
                else
                {
                    SetSemanticLocation(rowLocation, height.Origin);
                    Report(MissingRequiredData, "An equipment height requires one resolved equipment target.", source);
                }
            }

            foreach (var (item, height, origin) in heights)
            {
                SetSemanticLocation(rowLocation, origin);
                ValidateEquipmentHeight(item, height, origin.Source.Reference);
            }

            var conflictingHeights =
                heights
                    .Where(entry => entry.Item.EquipmentId.HasValue)
                    .GroupBy(entry => (
                        entry.Item.Origin.Target, entry.Item.Origin.SeriesIndex, entry.Item.EquipmentId,
                        entry.Item.Quantity, entry.Item.Relation))
                    .Where(group => group.Select(entry => entry.Height).Distinct().Skip(1).Any());
            foreach (var group in conflictingHeights)
            {
                var first = group.First();
                SetSemanticLocation(rowLocation, first.Origin);
                Report(ConflictingEquipment, $"'{first.Item.Name}' has multiple heights for the same use.", first.Origin.Source.Reference);
            }
        }

        private void ValidateEquipmentHeight(WorkoutEquipmentSemantic item, decimal height, string? source)
        {
            if (item.EquipmentId is not { } id || height <= 0)
            {
                Report(MissingRequiredData, "An equipment height requires a resolved equipment ID and a positive measurement.", source);
                return;
            }

            if (equipment.TryGetValue(id, out var reference) &&
                !reference.SupportedConfigurationTypes.Contains(EquipmentConfigurationType.Height))
            {
                Report(UnsupportedEquipmentConfiguration, $"'{reference.Name}' does not support height configuration.", source);
            }
        }

        private void SetSemanticLocation(WorkoutImportValidationLocation rowLocation, WorkoutSemanticOrigin origin)
        {
            var exercise = origin.Target as WorkoutExerciseSemanticTarget;
            location = rowLocation with
            {
                ExerciseName = exercise is null ? null : exercises.GetValueOrDefault(exercise.ExerciseId)?.Name
            };
            targetOffset = exercise?.SourceOffset ?? origin.Source.Offset;
        }

        private void ReportMissingWork(string? source) =>
            Report(MissingWorkTarget, "The exercise has a load or rate prescription without a work target.", source,
                WorkoutImportValidationSeverity.Warning);

        private void Report(
            string code,
            string message,
            string? source,
            WorkoutImportValidationSeverity severity = WorkoutImportValidationSeverity.Error)
        {
            var issue = new WorkoutImportValidationIssue
            {
                Code = code,
                Message = message,
                Location = location with { SourceReference = source ?? location.SourceReference },
                Severity = severity
            };
            if (reportedInScope.Add((issue, targetOffset)))
            {
                Issues.Add(issue);
            }
        }
    }
}
