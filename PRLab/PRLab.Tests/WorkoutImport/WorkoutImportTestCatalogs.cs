using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Provenance;
using PRLab.Domain.Utilities.Interface;

using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.WorkoutImport;

internal sealed class WorkoutImportTestClock : IClock
{
    public DateTimeOffset UtcNow { get; } = new(2026, 12, 11, 9, 0, 0, TimeSpan.Zero);
}

internal static class WorkoutImportTestCatalogs
{
    public static ImportProvenance CreateProvenance() =>
        ImportProvenance.New(ImportSourceType.File, new WorkoutImportTestClock().UtcNow, "fixture.xlsx");

    public static WorkoutImportCatalogs CreateEmpty() => Create();

    public static async Task<Exercise> CreateExerciseWithTechnique(string name, MovementTechnique? technique)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Pull", "Fixture", BaseMovementCategory.BodyWeight);
        var movement = Movement.NewBuiltIn(name, category.Id, "Fixture", WorkTargetType.Repetitions,
            MovementLaterality.Bilateral, technique: technique);
        var exercise = Exercise.NewBuiltIn(name, "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1));
        database.Db.AddRange(category, movement, exercise);
        await database.Db.SaveChangesAsync();
        return exercise;
    }

    public static WorkoutImportCatalogs Create(
        IReadOnlyCollection<Exercise>? exercises = null,
        IReadOnlyCollection<Equipment>? equipment = null) =>
        new(
            new ExerciseSeedCatalog(new EntityCatalog<ExerciseId, Exercise>(
                exercises ?? [],
                exercise => exercise.Id,
                exercise => exercise.NameKey)),
            new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>(
                equipment ?? [],
                item => item.Id,
                item => item.NameKey)));
}
