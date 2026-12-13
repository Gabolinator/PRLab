using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.WorkoutFingerprinting;
using PRLab.Application.WorkoutImport.DuplicateDetection;
using PRLab.Application.WorkoutImport.Persistence;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.WorkoutImport;

public sealed class WorkoutImportDuplicateDetectionTests
{
    private static readonly DateOnly SourceDate = new(2026, 11, 23);
    private readonly WorkoutFingerprintService fingerprints = new();

    [Fact]
    public async Task FingerprintsEffectivePrescriptionsAcrossIndependentWorkoutGraphs()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var fixture = CreateExercise();
        database.Db.AddRange(fixture.Category, fixture.Movement, fixture.Equipment, fixture.Exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var exercise = Assert.IsType<Exercise>(
            await new ExerciseRepository(database.Db).GetByIdAsync(fixture.Exercise.Id, default));
        var owner = User.Admin();
        var provenance = WorkoutImportTestCatalogs.CreateProvenance();
        var inherited = CreateWorkout(exercise, owner, provenance, load: 40m);
        var explicitValues = CreateWorkout(exercise, owner, provenance, load: 40.00m, explicitOverrides: true);
        explicitValues.Rename("Display name changed");
        var fingerprint = fingerprints.CalculateFingerprint(inherited);
        var inheritedBlock = Assert.Single(inherited.Blocks).WorkoutBlock;
        var explicitBlock = Assert.Single(explicitValues.Blocks).WorkoutBlock;
        var blockFingerprint = fingerprints.CalculateFingerprint(inheritedBlock);

        Assert.StartsWith("workout-v1:", fingerprint);
        Assert.NotEqual(inherited.Id, explicitValues.Id);
        Assert.NotEqual(inheritedBlock.Id, explicitBlock.Id);
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(fingerprint, fingerprints.CalculateFingerprint(explicitValues));
            Assert.Equal(blockFingerprint, fingerprints.CalculateFingerprint(explicitBlock));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        var changedLoad = CreateWorkout(exercise, owner, provenance, load: 50);
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(changedLoad));
        Assert.NotEqual(blockFingerprint, fingerprints.CalculateFingerprint(Assert.Single(changedLoad.Blocks).WorkoutBlock));
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(CreateWorkout(exercise, owner, provenance, notes: "Pause longer")));
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(CreateWorkout(exercise, owner, provenance, restFirst: true)));
        Assert.NotEqual(fingerprint, fingerprints.CalculateFingerprint(CreateWorkout(exercise, owner, provenance, clearAssistance: true)));
    }

    [Fact]
    public async Task SkipsMatchesByOwnerDateAndPrescriptionAndSavesDistinctOrUndatedWorkouts()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var db = database.Db;
        var fixture = CreateExercise();
        db.AddRange(fixture.Category, fixture.Movement, fixture.Equipment, fixture.Exercise);
        await db.SaveChangesAsync();
        var repository = new WorkoutRepository(db);
        var detector = new WorkoutImportDuplicateDetector(repository, fingerprints);
        var persistence = new WorkoutImportPersistenceService(detector, repository);
        var owner = User.Admin();
        var firstSource = WorkoutImportTestCatalogs.CreateProvenance().WithSourceItem("opaque-id", "source-a", SourceDate);
        var first = CreateWorkout(fixture.Exercise, owner, firstSource);
        var saved = await persistence.PersistAsync(first, requested: true);
        Assert.Equal(WorkoutImportPersistenceStatus.Persisted, saved.Status);
        Assert.Equal(first.Id, saved.WorkoutId);

        var otherSource = ImportProvenance.New(ImportSourceType.Text, firstSource.ImportedAt,
            sourceName: "Other source", sourceIdentifier: "other-source", importProfile: "Other interpreter")
            .WithSourceItem("different-opaque-id", "source-b", SourceDate);
        var equivalent = CreateWorkout(fixture.Exercise, owner, otherSource, explicitOverrides: true);
        var duplicate = await persistence.PersistAsync(equivalent, requested: true);
        Assert.Equal(WorkoutImportPersistenceStatus.SkippedDuplicate, duplicate.Status);
        Assert.Equal(first.Id, duplicate.WorkoutId);

        var legacy = CreateWorkout(fixture.Exercise, owner, firstSource.WithSourceItem("2026-11-23"));
        await repository.CreateAsync(legacy, default);
        // Simulate older JSON that predates the property entirely.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""UPDATE "Workout" SET "ImportProvenance" = json_remove("ImportProvenance", '$.SourceItemDate') WHERE "Id" = {legacy.Id.Value}""");
        Assert.Null((await repository.GetByIdAsync(legacy.Id, default))!.Provenance!.SourceItemDate);
        var distinct = new[]
        {
            CreateWorkout(fixture.Exercise, owner, firstSource.WithSourceItem("opaque-id", "source-a", SourceDate.AddDays(1))),
            CreateWorkout(fixture.Exercise, User.New("Other owner"), firstSource),
            CreateWorkout(fixture.Exercise, owner, firstSource, load: 41m),
            CreateWorkout(fixture.Exercise, owner, firstSource.WithSourceItem("2026-11-23"))
        };
        foreach (var workout in distinct)
        {
            var result = await persistence.PersistAsync(workout, requested: true);
            Assert.True(result.Status == WorkoutImportPersistenceStatus.Persisted, result.Error);
            Assert.Equal(workout.Id, result.WorkoutId);
        }

        var alreadyDuplicated = CreateWorkout(fixture.Exercise, owner, otherSource);
        await repository.CreateAsync(alreadyDuplicated, default);
        var deleted = CreateWorkout(fixture.Exercise, owner, firstSource);
        deleted.MarkDeleted(owner);
        await repository.CreateAsync(deleted, default);

        Assert.Equal(new[] { first.Id, alreadyDuplicated.Id }.OrderBy(id => id.Value).First(),
            await detector.FindDuplicateAsync(equivalent));
        var candidates = await repository.ListImportedBySourceDateAsync(owner.Id, SourceDate);
        Assert.Equal(3, candidates.Count);
        Assert.DoesNotContain(candidates, workout => workout.Id == legacy.Id || workout.Id == deleted.Id);
        var storedSegment = Assert.Single(Assert.Single(candidates.Single(workout => workout.Id == first.Id).Blocks).WorkoutBlock.Segments);
        var storedExercise = Assert.IsType<Exercise>(storedSegment.Steps.First().Exercise);
        Assert.Equal(fixture.Movement.Id, Assert.Single(storedExercise.Steps).Movement.Id);
        Assert.Equal(8, await db.Workouts.CountAsync());
    }

    [Fact]
    public void PostgreSqlFiltersCandidatesByOwnerDateAndActiveStateInSql()
    {
        using var db = new PRLabPgDBContext(new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options);
        var query = new WorkoutRepository(db).ImportedBySourceDateQuery(User.Admin().Id, SourceDate).ToQueryString();

        Assert.Contains("\"ImportProvenance\" ->> 'SourceItemDate'", query);
        Assert.Contains("OwnerUserId", query);
        Assert.Contains("IsDeleted", query);
        Assert.Contains("Imported", query);
    }

    private static (MovementCategory Category, Movement Movement, Equipment Equipment, Exercise Exercise) CreateExercise()
    {
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Squat", category.Id, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var equipment = Equipment.NewBuiltIn("Box", "Fixture");
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), movement: movement,
            executionDetails: RepExecutionDetails.New(concentric: RepPhaseExecutionDetails.New(RepPhaseExecutionIntent.Explosive)),
            equipmentConfigurations: [EquipmentConfiguration.New(equipment.Id, quantity: 2)],
            assistanceConfigurations: [AssistanceConfiguration.New(AssistanceMechanism.SelfSupport,
                equipmentId: equipment.Id, instructions: "Hand on box")]);
        return (category, movement, equipment, exercise);
    }

    private static Workout CreateWorkout(
        Exercise exercise,
        User owner,
        ImportProvenance provenance,
        decimal load = 40m,
        string? notes = null,
        bool explicitOverrides = false,
        bool restFirst = false,
        bool clearAssistance = false)
    {
        var component = Assert.Single(exercise.Steps);
        var prescription = WorkoutStepPrescription.New(
            workTarget: WorkTarget.ForReps(5),
            loadTarget: LoadTarget.ExternalLoad(load, LoadUnit.Kilogram),
            notes: notes,
            equipmentConfigurationOverrides: explicitOverrides
                ? [new EquipmentConfigurationOverride(Assert.Single(component.EquipmentConfigurations), component.Id)]
                : [],
            executionOverrides: explicitOverrides ? [new RepExecutionOverride(component.Id, component.ExecutionDetails)] : [],
            assistanceOverrides: clearAssistance ? [new WorkoutAssistanceOverride(component.Id, [])]
                : explicitOverrides ? [new WorkoutAssistanceOverride(component.Id, component.AssistanceConfigurations)] : []);
        var itemProvenance = provenance.WithSourceItem(
            provenance.SourceItemIdentifier,
            provenance.ContentFingerprint,
            provenance.SourceItemDate);
        var workout = Workout.NewImported("Training", Description.None(), owner, itemProvenance);
        var block = WorkoutBlock.NewImported("Strength", WorkoutBlockType.Strength, owner, BlockRepeatPrescription.Repeat(2));
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Squat work", 1, WorkIntent.Normal);
        var exerciseStep = WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, restFirst ? 2 : 1, prescription);
        var rest = WorkoutBlockSegmentStep.NewRestStep(segment.Id, RestTarget.Fixed(60), restFirst ? 1 : 2);
        segment.AddStep(restFirst ? rest : exerciseStep);
        segment.AddStep(restFirst ? exerciseStep : rest);
        block.AddSegment(segment);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        return workout;
    }
}
