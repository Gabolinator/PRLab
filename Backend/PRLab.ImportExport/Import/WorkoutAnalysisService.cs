using System.Text.Json;
using Microsoft.Extensions.Options;
using PRLab.Application.Features.Workout;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.Import;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Utilities;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.ImportExport.FromJson;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Helpers;
using PRLab.Infrastructure.WorkoutImport.Context;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Infrastructure.WorkoutImport.Profile;
using Analyzer = PRLab.Application.WorkoutImport.Interfaces.IWorkoutImportService;

namespace PRLab.ImportExport.Import;

public sealed class WorkoutAnalysisService(
    JsonWorkoutImportProfileProvider profiles, WorkoutImportContextFactory contexts,
    Analyzer analyzer, WorkoutReviewProjector projector,
    PRLabPgDBContext db, WorkoutInteractiveImport importer, IOptions<WorkoutImportOptions> config)
    : IWorkoutAnalysisService
{
    public async Task<WorkoutAnalysisProfiles> GetProfilesAsync(CancellationToken ct)
    {
        var available = new List<WorkoutAnalysisProfileOption>();
        foreach (var id in profiles.Discover())
        {
            try
            {
                var profile = await profiles.LoadAsync(id, ct);
                available.Add(new(id, profile.Profile.Name, null));
            }
            catch (PRLab.Application.WorkoutImport.Exceptions.WorkoutImportInterpretationException exception)
            {
                available.Add(new(id, id, exception.Message));
            }
        }

        return new WorkoutAnalysisProfiles(available, profiles.DefaultProfile, config.Value.MaxWorkbookBytes,
            config.Value.MaxProfileBytes, PRLab.Infrastructure.WorkoutImport.Extraction.Excel.ExcelWorkoutSourceExtractor.SupportedExtensions);
    }

    public async Task<WorkoutAnalysisResult> AnalyzeAsync(AnalyzeWorkoutSourceQuery query, User user, CancellationToken ct)
    {
        if (query.Source.Content is not { Length: > 0 } source || source.LongLength > config.Value.MaxWorkbookBytes)
            throw new ArgumentException("The workout source is empty or exceeds the configured upload limit.");
        if ((query.ProfileContent is null) == string.IsNullOrWhiteSpace(query.ProfileId))
            throw new ArgumentException("Choose exactly one analyzer profile source.");
        if (query.ProfileContent is { } content && (content.Length == 0 || content.LongLength > config.Value.MaxProfileBytes))
            throw new ArgumentException("The profile is empty or exceeds the configured upload limit.");

        var profile = query.ProfileContent is { } uploaded
            ? JsonWorkoutImportProfileProvider.Parse(uploaded)
            : await profiles.LoadAsync(query.ProfileId!, ct);
        var context = await contexts.CreateAsync(profile.Profile, ct, allowUnresolvedMappings: true);
        var analyzed = await analyzer.ExtractAndInterpretAsync(query.Source, context, ct);
        var previous = analyzed.ImportProvenance;
        analyzed = analyzed with
        {
            ImportProvenance = ImportProvenance.New(previous.SourceType, previous.ImportedAt,
                previous.SourceName, previous.SourceIdentifier, profile.Identifier).WithProfileFingerprint(profile.Fingerprint)
        };
        var projected = await projector.ProjectAsync(analyzed, context.Catalogs, user, ct);
        return projected with
        {
            HistoricalDiagnostics = projected.HistoricalDiagnostics.Concat(projected.Review.Workouts.SelectMany(item =>
                context.UnresolvedCatalogMappings.Select(message => new WorkoutReviewDiagnostic(item.Id, null, "profile", message, false)))).ToArray()
        };
    }

    public async Task<WorkoutReviewValidation> ValidateAsync(WorkoutAnalysisReview review, User user, CancellationToken ct)
    {
        var preparation = await PrepareAsync(review, user, ct);
        return preparation.Validation;
    }

    public async Task<WorkoutReviewGeneration> GenerateAsync(GenerateWorkoutReviewQuery query, User user, CancellationToken ct)
    {
        var preparation = await PrepareAsync(query.Review, user, ct);
        var validation = preparation.Validation;
        if (query.Digest != validation.Digest)
            throw new ArgumentException("The review changed. Validate it again before generating Import JSON.");
        var selected = query.SelectedIds.ToHashSet();
        if (selected.Count == 0 || selected.Any(id => !preparation.Entries.ContainsKey(id)) ||
            validation.Diagnostics.Any(issue => issue.IsError && selected.Contains(issue.WorkoutId)))
            throw new ArgumentException("Select only validated workouts.");
        var entries = query.Review.Workouts.Where(item => selected.Contains(item.Id))
            .Select(item => preparation.Entries[item.Id] with
            { Data = preparation.Entries[item.Id].Data with { CheckForEquivalentContent = true } }).ToArray();
        var document = CreateDocument(entries);
        var json = EntityImportJson.Write(document);
        WorkoutImportPreviewResult? preview = null;
        if (query.Preview)
        {
            var result = await importer.PreviewAsync(document,
                ImportExecutionOptions.Default with { Actor = user }, ct);
            preview = new WorkoutImportPreviewResult(result.Items.Select(WorkoutImportService.Map).ToArray(), result.Errors);
        }
        return new WorkoutReviewGeneration(validation, json, preview);
    }

    private async Task<(WorkoutReviewValidation Validation, Dictionary<Guid, EntityImportEntry<WorkoutImportJsonDto>> Entries)> PrepareAsync(
        WorkoutAnalysisReview review, User user, CancellationToken ct)
    {
        if (review.SessionId == Guid.Empty || review.Revision < 0 ||
            review.Workouts.Any(item => item.Id == Guid.Empty) ||
            review.Workouts.Select(item => item.Id).Distinct().Count() != review.Workouts.Count)
            throw new ArgumentException("Invalid review session or duplicate workout identifiers.");

        var exercises = await SeedCatalogBuilder.CreateExerciseCatalog(db, ct);
        var equipment = await SeedCatalogBuilder.CreateEquipmentCatalog(db, ct, track: false);
        var references = new LoadReferenceCatalogs(exercises, await SeedCatalogBuilder.CreateMovementCatalog(db, ct));
        var issues = new List<WorkoutReviewDiagnostic>();
        var exerciseLookup = exercises.GetAll().ToDictionary(exercise => exercise.Id);
        var equipmentIds = equipment.GetAll().Select(entity => entity.Id).ToHashSet();
        var entries = new Dictionary<Guid, EntityImportEntry<WorkoutImportJsonDto>>();
        foreach (var item in review.Workouts)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                if (item.MappingError is { } mappingError)
                {
                    issues.Add(new(item.Id, null, "", mappingError, true));
                    continue;
                }
                issues.AddRange((item.PendingCorrections ?? []).Where(issue => issue is not null && issue.WorkoutId == item.Id));
                if (item.Blocks.Count == 0) throw new ArgumentException("A workout requires at least one block.");
                foreach (var assignment in item.Blocks)
                {
                    if (assignment.Block?.Segments is not { Count: > 0 })
                        issues.Add(new(item.Id, assignment.Id?.Value, "segments", "A block requires at least one segment.", true));
                    foreach (var segment in assignment.Block?.Segments ?? [])
                    {
                        if (segment.Steps is not { Count: > 0 })
                            issues.Add(new(item.Id, segment.Id?.Value, "steps", "A segment requires at least one step.", true));
                        foreach (var step in segment.Steps ?? [])
                        {
                            if (step.StepKind != PRLab.Domain.Model.Value.Enum.Workout.WorkoutStepKind.Exercise) continue;
                            if (step.ExerciseId is not { } exerciseId || !exerciseLookup.TryGetValue(exerciseId, out var exercise))
                            {
                                issues.Add(new(item.Id, step.Id?.Value, "exercise", "Select an available exercise.", true));
                                continue;
                            }
                            ValidateReferences(item, step, exercise, equipmentIds, issues);
                        }
                    }
                }
                if (issues.Any(issue => issue.WorkoutId == item.Id && issue.IsError)) continue;
                var workout = Workout.NewImported(item.Name, Description.New(item.Description), user, item.Provenance);
                if (item.EstimatedDuration is { } duration) workout.ChangeEstimatedDuration(duration);
                foreach (var assignment in item.Blocks.OrderBy(block => block.Sequence))
                {
                    var block = assignment.Block ?? throw new ArgumentException("Provide an inline block.");
                    var clean = block with { Segments = block.Segments?.Select(segment => segment with
                    { Id = null, Steps = segment.Steps?.Select(step => step with { Id = null }).ToArray() }).ToArray() };
                    try
                    {
                        var entity = WorkoutStructureFactory.BuildBlock(clean, user,
                            id => exercises.GetAll().FirstOrDefault(exercise => exercise.Id == id));
                        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, entity, assignment.Sequence ?? workout.Blocks.Count + 1));
                    }
                    catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
                    {
                        issues.Add(new(item.Id, assignment.Id?.Value, "block", exception.Message, true));
                    }
                }
                if (issues.Any(issue => issue.WorkoutId == item.Id && issue.IsError)) continue;
                var dto = PortableLoadReferences.AddNames(WorkoutImportJsonDto.FromWorkout(workout, equipment), references);
                dto = dto with
                {
                    Id = null, NameKey = string.Empty, Origin = DataOrigin.BuiltIn,
                    OwnerUserId = null, VisibilityScope = null, Action = ImportOperation.Ignore,
                    Provenance = item.Origin == DataOrigin.Imported ? dto.Provenance : null,
                    Blocks = dto.Blocks.Select(assignment => ClearReviewIdentities(assignment,
                        item.Blocks.Single(input => input.Sequence == assignment.Sequence))).ToArray()
                };
                var entry = new EntityImportEntry<WorkoutImportJsonDto>(dto, Operation: item.UpdateTargetId is null ? ImportOperation.Create : ImportOperation.Update,
                    Creation: new EntityCreationPreferences(item.Origin, item.OwnerUserId, item.Visibility),
                    UpdateTargetId: item.UpdateTargetId);
                var preview = await importer.PreviewAsync(CreateDocument([entry]), ImportExecutionOptions.Default with { Actor = user }, ct);
                issues.AddRange(preview.Errors.Select(error => new WorkoutReviewDiagnostic(item.Id, null, "", error, true)));
                foreach (var row in preview.Items)
                {
                    issues.AddRange(row.Errors.Select(error => new WorkoutReviewDiagnostic(item.Id, null, "", error, true)));
                    issues.AddRange(row.Warnings.Select(warning => new WorkoutReviewDiagnostic(item.Id, null, "", warning, false)));
                }
                entries.Add(item.Id, entry);
            }
            catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or NotSupportedException)
            {
                issues.Add(new(item.Id, null, "", exception.Message, true));
            }
        }
        var digest = ContentFingerprintCalculator.Calculate(JsonSerializer.Serialize(review) + user.Id.Value);
        return (new WorkoutReviewValidation(review.SessionId, review.Revision, digest, issues), entries);
    }

    private static void ValidateReferences(WorkoutReviewItem item, WorkoutStepInput step, Exercise exercise,
        HashSet<PRLab.Domain.Model.Value.Identifier.EquipmentId> equipmentIds, List<WorkoutReviewDiagnostic> issues)
    {
        if (step.Prescription is not { } prescription)
        {
            issues.Add(new(item.Id, step.Id?.Value, "prescription", "Configure the exercise prescription.", true));
            return;
        }
        var steps = exercise.Steps.ToDictionary(component => component.Id);
        for (var index = 0; index < prescription.EquipmentConfigurationOverrides.Count; index++)
        {
            var equipment = prescription.EquipmentConfigurationOverrides[index];
            if (!equipmentIds.Contains(equipment.Configuration.EquipmentId) ||
                equipment.ExerciseStepId is { } componentId && !steps.ContainsKey(componentId))
                issues.Add(new(item.Id, ElementId(item, step, "equipmentOverrides", index), "equipmentOverrides",
                    "Resolve the equipment and its exercise step.", true));
        }

        for (var index = 0; index < prescription.ExecutionOverrides.Count; index++)
        {
            var execution = prescription.ExecutionOverrides[index];
            if (!steps.TryGetValue(execution.ExerciseStepId, out var component) ||
                execution.ExecutionDetails.PositionExecutions.Any(position => component.Movement?.ExecutionPositions.All(candidate => candidate.Id != position.PositionId) != false))
                issues.Add(new(item.Id, ElementId(item, step, "executionOverrides", index), "executionOverrides",
                    "Resolve the exercise step and execution positions.", true));
        }

        for (var index = 0; index < prescription.AssistanceOverrides.Count; index++)
        {
            var assistance = prescription.AssistanceOverrides[index];
            if (!steps.ContainsKey(assistance.ExerciseStepId) || assistance.Configurations.Any(configuration =>
                configuration.EquipmentId is { } id && !equipmentIds.Contains(id)))
                issues.Add(new(item.Id, ElementId(item, step, "assistanceOverrides", index), "assistanceOverrides",
                    "Resolve the exercise step and assistance equipment.", true));
        }
    }

    private static Guid? ElementId(WorkoutReviewItem item, WorkoutStepInput step, string field, int index) =>
        item.ElementIdentities?.FirstOrDefault(identity => identity.ParentId == step.Id?.Value &&
            identity.Field == field && identity.Index == index)?.Id ?? step.Id?.Value;
    private static WorkoutBlockAssignmentImportJsonDto ClearReviewIdentities(WorkoutBlockAssignmentImportJsonDto assignment,
        WorkoutBlockAssignmentInput input) => assignment with
    {
        Id = null,
        Block = assignment.Block with
        {
            Id = null,
            Segments = assignment.Block.Segments.Select(segment =>
            {
                var segmentInput = input.Block!.Segments!.Single(candidate => candidate.Sequence == segment.Sequence);
                return segment with
                {
                    Id = null,
                    Intent = segment.Intent with
                    {
                        MeasurementTargets = segmentInput.Intent?.MeasurementTargetsSpecified == true
                            ? segment.Intent.MeasurementTargets : null
                    },
                    Steps = segment.Steps.Select(step => ClearReviewIdentity(step,
                        segmentInput.Steps!.Single(candidate => candidate.Sequence == step.Sequence))).ToArray()
                };
            }).ToArray()
        }
    };

    private static WorkoutBlockSegmentStepImportJsonDto ClearReviewIdentity(WorkoutBlockSegmentStepImportJsonDto step,
        WorkoutStepInput input) => step with
    {
        Id = null,
        Prescription = step.Prescription is not { } prescription ? null : prescription with
        {
            EquipmentConfigurationOverrides = input.PreserveEquipmentOverrides ? null : prescription.EquipmentConfigurationOverrides ?? [],
            ExecutionOverrides = input.PreserveExecutionOverrides ? null : prescription.ExecutionOverrides ?? [],
            AssistanceOverrides = input.PreserveAssistanceOverrides ? null : prescription.AssistanceOverrides ?? [],
            MeasurementOverrides = input.PreserveMeasurementOverrides ? null : prescription.MeasurementOverrides ?? [],
            Partition = prescription.Partition is { } partition ? partition with
            {
                RepeatDetails = partition.RepeatDetails.Select(repeat => repeat with
                {
                    MeasurementOverrides = input.Prescription?.Partition?.RepeatDetails
                        .SingleOrDefault(candidate => candidate.Sequence == repeat.Sequence)?.MeasurementOverridesSpecified == true
                        ? repeat.MeasurementOverrides : null
                }).ToArray()
            } : null
        }
    };
    private static EntityImportDocument<WorkoutImportJsonDto> CreateDocument(IReadOnlyList<EntityImportEntry<WorkoutImportJsonDto>> entries) =>
        new(EntityImportJson.Format, EntityImportJson.Version, EntityType.Workout, entries);
}










