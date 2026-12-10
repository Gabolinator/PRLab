using Microsoft.EntityFrameworkCore;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.Infrastructure.DB.Context;
using PRLab.Infrastructure.DB.Seeding.EntitySeeders;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MovementExecutionPositionTests
{
    [Fact]
    public void ValidatesPositionIdentityNamesRolesAndIndependentCapabilities()
    {
        var movement = CreateMovement("Squat", MovementCategoryId.New());
        var id = MovementExecutionPositionId.New();
        Assert.Throws<ArgumentException>(() => movement.AddExecutionPosition(default(MovementExecutionPositionId),
            "Bottom", MovementPositionType.Intermediate, true, true));
        Assert.Throws<ArgumentException>(() => movement.AddExecutionPosition(" ", MovementPositionType.None, false, false));
        Assert.Throws<ArgumentOutOfRangeException>(() => movement.AddExecutionPosition("Bottom", (MovementPositionType)8, true, true));

        var standing = movement.AddExecutionPosition(id, "Standing", MovementPositionType.Start | MovementPositionType.End, false, false);
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, false);
        var midpoint = movement.AddExecutionPosition("Midpoint", MovementPositionType.None, false, true);
        Assert.Equal(movement.Id, standing.MovementId);
        Assert.Equal(id, standing.Id);
        Assert.Throws<ArgumentException>(() => movement.AddExecutionPosition(id, "Duplicate ID", MovementPositionType.None, false, false));
        Assert.Throws<ArgumentException>(() => movement.AddExecutionPosition(" BOTTOM ", MovementPositionType.None, true, true));
        Assert.Throws<ArgumentException>(() => movement.UpdateExecutionPosition(id, "BOTTOM", MovementPositionType.None, false, false));
        Assert.True(movement.SupportsPause);
        Assert.True(movement.SupportsIsometricHold);

        movement.UpdateExecutionPosition(bottom.Id, "Lowest", MovementPositionType.Intermediate, false, false);
        Assert.Same(bottom, movement.GetExecutionPosition(bottom.Id));
        Assert.False(movement.SupportsPause);
        movement.RemoveExecutionPosition(midpoint.Id);
        Assert.False(movement.SupportsIsometricHold);
    }

    [Fact]
    public void DefaultPauseMustRemainAnEligiblePositionOnTheSameMovement()
    {
        var parent = CreateMovement("Squat", MovementCategoryId.New());
        var position = parent.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        var variant = CreateMovement("Pause Squat", parent.MovementCategoryId);
        variant.MakeVariantOf(parent.Id);
        var variantPosition = variant.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, false, true);

        parent.SetDefaultPausePosition(position.Id);
        Assert.Same(position, parent.DefaultPausePosition);
        Assert.NotEqual(position.Id, variantPosition.Id);
        Assert.Null(variant.DefaultPausePosition);
        Assert.Throws<ArgumentException>(() => variant.SetDefaultPausePosition(position.Id));
        Assert.Throws<ArgumentException>(() => variant.SetDefaultPausePosition(variantPosition.Id));
        Assert.Throws<ArgumentException>(() => parent.SetDefaultPausePosition(MovementExecutionPositionId.New()));
        Assert.Throws<InvalidOperationException>(() => parent.RemoveExecutionPosition(position.Id));
        Assert.Throws<InvalidOperationException>(() => parent.UpdateExecutionPosition(
            position.Id, "Bottom", MovementPositionType.Intermediate, false, true));

        var standing = parent.AddExecutionPosition("Standing", MovementPositionType.Start | MovementPositionType.End, true, false);
        parent.SetDefaultPausePosition(standing.Id);
        parent.RemoveExecutionPosition(position.Id);
        Assert.Same(standing, parent.DefaultPausePosition);
        Assert.True(parent.ClearDefaultPausePosition());
        Assert.Null(parent.DefaultPausePositionId);
    }

    [Fact]
    public async Task PersistsPositionsAndDefaultThroughMovementAndExerciseRepositories()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.BodyWeight);
        var movement = CreateMovement("Squat", category.Id);
        var standing = movement.AddExecutionPosition("Standing", MovementPositionType.Start | MovementPositionType.End, true, false);
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        movement.SetDefaultPausePosition(bottom.Id);
        database.Db.Add(category);
        var repository = new MovementRepository(database.Db);
        await repository.CreateAsync(movement, default);

        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1));
        database.Db.Add(exercise);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var initial = Assert.IsType<Movement>(await repository.GetByNameAsync("Squat", default));
        Assert.Equal(bottom.Id, initial.DefaultPausePositionId);
        Assert.Equal(MovementPositionType.Start | MovementPositionType.End, initial.GetExecutionPosition(standing.Id)!.PositionType);
        Assert.Equal(2, Assert.Single(await repository.ListAsync(default)).ExecutionPositions.Count);
        var loadedExercise = Assert.IsType<Exercise>(await new ExerciseRepository(database.Db).GetByIdAsync(exercise.Id, default));
        Assert.Equal(bottom.Id, Assert.Single(loadedExercise.Steps).Movement!.DefaultPausePosition!.Id);

        var tracked = Assert.IsType<Movement>(await repository.GetTrackedByIdAsync(movement.Id, default));
        var trackedStanding = tracked.GetExecutionPosition(standing.Id);
        tracked.UpdateExecutionPosition(standing.Id, "Standing lockout", MovementPositionType.End, true, false);
        Assert.Same(trackedStanding, tracked.GetExecutionPosition(standing.Id));
        tracked.SetDefaultPausePosition(standing.Id);
        tracked.RemoveExecutionPosition(bottom.Id);
        await repository.UpdateAsync(tracked, default);
        database.Db.ChangeTracker.Clear();

        var reloaded = Assert.IsType<Movement>(await repository.GetTrackedByIdAsync(movement.Id, default));
        Assert.Equal(standing.Id, reloaded.DefaultPausePosition!.Id);
        Assert.Equal("Standing lockout", Assert.Single(reloaded.ExecutionPositions).Name);
        Assert.False(reloaded.SupportsIsometricHold);
        reloaded.ClearDefaultPausePosition();
        reloaded.RemoveExecutionPosition(standing.Id);
        await repository.UpdateAsync(reloaded, default);
        database.Db.ChangeTracker.Clear();

        var cleared = Assert.IsType<Movement>(await repository.GetByIdAsync(movement.Id, default));
        Assert.Empty(cleared.ExecutionPositions);
        Assert.Null(cleared.DefaultPausePositionId);
    }

    [Fact]
    public async Task ModelUsesSameMovementForeignKeyAndScopedUniqueNames()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var position = database.Db.Model.FindEntityType(typeof(MovementExecutionPosition))!;
        var defaultPause = database.Db.Model.GetEntityTypes().Single(entity => entity.ClrType.Name == "MovementDefaultPause");
        Assert.Contains(position.GetIndexes(), index => index.IsUnique &&
            index.Properties.Select(property => property.Name).SequenceEqual(new[] { "MovementId", "NameKey" }));
        Assert.Equal(typeof(Guid), position.FindProperty(nameof(MovementExecutionPosition.Id))!.GetTypeMapping().Converter!.ProviderClrType);
        Assert.Equal(DeleteBehavior.Cascade, Assert.Single(position.GetForeignKeys()).DeleteBehavior);
        var reference = Assert.Single(defaultPause.GetForeignKeys(), key => key.PrincipalEntityType == position);
        Assert.Equal(new[] { "MovementId", "PositionId" }, reference.Properties.Select(property => property.Name));
        Assert.Equal(DeleteBehavior.NoAction, reference.DeleteBehavior);
    }

    [Fact]
    public async Task ForcedSeedCanReplaceADefaultAndRemoveItsOldPositionInOneSave()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Strength", "Fixture", BaseMovementCategory.Resistance);
        var movement = CreateMovement("Squat", category.Id);
        var prior = movement.AddExecutionPosition("Parallel", MovementPositionType.Intermediate, true, true);
        movement.SetDefaultPausePosition(prior.Id);
        database.Db.Add(category);
        var repository = new MovementRepository(database.Db);
        await repository.CreateAsync(movement, default);
        database.Db.ChangeTracker.Clear();

        var tracked = (await repository.GetTrackedByIdAsync(movement.Id, default))!;
        var seed = CreateMovement("Squat", category.Id);
        var bottom = seed.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        seed.SetDefaultPausePosition(bottom.Id);
        Assert.True(MovementSeeder.ApplyExecutionPositions(tracked, seed, User.Admin()));
        await repository.UpdateAsync(tracked, default);
        database.Db.ChangeTracker.Clear();

        var reloaded = (await repository.GetByIdAsync(movement.Id, default))!;
        Assert.Equal(bottom.Id, reloaded.DefaultPausePositionId);
        Assert.Equal(bottom.Id, Assert.Single(reloaded.ExecutionPositions).Id);
    }

    [Fact]
    public void PostgreSqlCanGenerateThePositionSchemaWithoutOpeningAConnection()
    {
        var options = new DbContextOptionsBuilder<PRLabPgDBContext>().UseNpgsql().Options;
        using var db = new PRLabPgDBContext(options);
        var sql = db.Database.GenerateCreateScript();

        Assert.Contains("CREATE TABLE public.\"MovementExecutionPosition\"", sql);
        Assert.Contains("CREATE TABLE public.\"MovementDefaultPause\"", sql);
        Assert.Contains("REFERENCES public.\"MovementExecutionPosition\" (\"MovementId\", \"Id\")", sql);
    }

    private static Movement CreateMovement(string name, MovementCategoryId categoryId) =>
        Movement.NewBuiltIn(name, categoryId, "Fixture", WorkTargetType.Repetitions, MovementLaterality.Bilateral);
}
