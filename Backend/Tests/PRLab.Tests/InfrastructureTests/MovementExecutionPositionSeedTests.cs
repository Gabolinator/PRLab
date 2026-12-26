using PRLab.ImportExport.FromJson;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.ImportExport.EntitySeeders;
using PRLab.Infrastructure.DB.Query;
using PRLab.ImportExport.FromJson.Dtos.Movement;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.ImportExport.Validation;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.InfrastructureTests;

public sealed class MovementExecutionPositionSeedTests
{
    [Fact]
    public async Task ActualCatalogValidatesAndStablePositionIdsSurviveSeedImportAndExport()
    {
        var source = new PositionSeedConfig(Path.Combine(AppContext.BaseDirectory, "SeedData"));
        var users = new DevSystemUserProvider();
        var factory = new JsonMovementImportFactory(users, new DirectorySeedJsonSource(source), new MovementImportRelationResolver());
        var options = SeedExecutionOptions.Default;
        var equipment = new JsonEquipmentImportFactory(users, new DirectorySeedJsonSource(source)).CreateSeedItems(options).Select(item => item.Entity).ToArray();
        var muscles = new JsonMuscleImportFactory(users, new DirectorySeedJsonSource(source), new MuscleAntagonistImportRelationResolver())
            .CreateSeedItems(options).Select(item => item.Entity).ToArray();
        var categories = new JsonMovementCategoryImportFactory(users, new DirectorySeedJsonSource(source)).CreateSeedItems(options).Select(item => item.Entity).ToArray();
        var catalogs = new MovementSeedCatalogs(
            new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>(equipment, item => item.Id, item => item.NameKey)),
            new MuscleSeedCatalog(new EntityCatalog<MuscleId, Muscle>(muscles, item => item.Id, item => item.NameKey)),
            new MovementCategorySeedCatalog(new EntityCatalog<MovementCategoryId, MovementCategory>(categories, item => item.Id, item => item.NameKey)));
        var input = factory.LoadSeedDtos().ToDictionary(seed => seed.Name);
        var movements = factory.CreateInitialData(options, catalogs).Select(item => item.Entity).ToArray();
        var movementCatalog = new MovementSeedCatalog(
            new EntityCatalog<MovementId, Movement>(movements, item => item.Id, item => item.NameKey));
        var dragonSeed = movementCatalog.GetRequiredByName("Dragon Squat");
        var dragonVariant = Assert.Single(factory.CreateVariantInitialData(options, movementCatalog),
            relation => relation.SourceId == dragonSeed.Id);
        dragonSeed.MakeVariantOf(dragonVariant.TargetId);
        await using var database = await RepositoryTestDatabase.CreateAsync();
        database.Db.AddRange(equipment);
        database.Db.AddRange(muscles);
        database.Db.AddRange(categories);
        database.Db.AddRange(movements);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();
        var loaded = await database.Db.Movements.ForFullRead().WithAliases().ToArrayAsync();
        var exported = loaded.Select(MovementImportJsonDto.FromMovement).ToArray();

        Assert.Equal(70, input.Count);
        Assert.Equal(24, exported.Count(item => item.ExecutionPositions.Count > 0));
        Assert.Equal(76, exported.Sum(item => item.ExecutionPositions.Count));
        var defaults = exported.SelectMany(item => item.DefaultExecutionPositions).ToArray();
        Assert.Equal(11, defaults.Count(item => item.Intent == RepPositionExecutionIntent.Pause));
        Assert.Single(defaults, item => item.Intent == RepPositionExecutionIntent.IsometricHold);
        Assert.Equal(76, exported.SelectMany(item => item.ExecutionPositions).Select(position => position.Id).Distinct().Count());

        var dragon = Assert.Single(loaded, movement => movement.Name == "Dragon Squat");
        Assert.Equal("Squat", dragon.VariantOf?.Name);
        Assert.Equal(MovementLaterality.Unilateral, dragon.Laterality);
        Assert.Equal(MovementPattern.Squat, dragon.PrimaryPattern);
        Assert.Empty(dragon.EquipmentRequirements);
        Assert.Equal("Bottom", dragon.DefaultPausePosition?.Name);
        Assert.Same(dragon.DefaultPausePosition, dragon.GetDefaultExecutionPosition(RepPositionExecutionIntent.IsometricHold));
        Assert.Equal(new[] { "Bottom", "Mid-range", "Standing" },
            dragon.ExecutionPositions.Select(position => position.Name).OrderBy(name => name));
        Assert.All(dragon.ExecutionPositions, position => Assert.True(position.SupportsPause && position.SupportsIsometricHold));
        var catalog = new MovementSeedCatalog(new EntityCatalog<MovementId, Movement>(loaded, item => item.Id, item => item.NameKey));
        var exerciseFactory = new JsonExerciseImportFactory(users, new DirectorySeedJsonSource(source), new ExerciseImportRelationResolver());
        var dragonExercise = Assert.Single(exerciseFactory.CreateInitialData(options, catalog, catalogs.Equipment),
            item => item.Entity.Name == "Dragon Squat").Entity;
        var dragonStep = Assert.Single(dragonExercise.Steps);
        Assert.Equal(dragon.Id, dragonStep.MovementId);
        Assert.Empty(dragonStep.AssistanceConfigurations);
        Assert.Empty(dragonStep.EquipmentConfigurations);
        Assert.True(dragonStep.ExecutionDetails.IsEmpty());
        foreach (var movement in exported)
        {
            var expected = input[movement.Name];
            Assert.Equal(expected.Id, movement.Id);
            Assert.Equal(expected.DefaultExecutionPositions.OrderBy(entry => entry.Intent), movement.DefaultExecutionPositions);
            Assert.Equal(expected.ExecutionPositions.OrderBy(position => position.Id),
                movement.ExecutionPositions.OrderBy(position => position.Id));
            MovementImportValidator.Validate(movement);
        }

        var folder = Directory.CreateTempSubdirectory("prlab-movement-positions-");
        try
        {
            var serializer = new JsonSerializerOptions();
            serializer.Converters.Add(new JsonStringEnumConverter());
            File.WriteAllText(Path.Combine(folder.FullName, factory.SeedFileName), EntityImportJson.Write(EntityImportJson.FromEntities(exported.ToArray())));
            var importer = new JsonMovementImportFactory(users, new DirectorySeedJsonSource(new PositionSeedConfig(folder.FullName)), new MovementImportRelationResolver());
            var restored = importer.CreateInitialData(options, catalogs).ToDictionary(item => item.Entity.Name);
            foreach (var movement in exported)
            {
                var roundTripped = restored[movement.Name].Entity;
                Assert.Equal(movement.DefaultExecutionPositions, roundTripped.DefaultExecutionPositions
                    .OrderBy(entry => entry.Intent)
                    .Select(entry => new MovementDefaultExecutionPositionImportJsonDto(entry.Intent, entry.PositionId.Value)));
                Assert.Equal(movement.ExecutionPositions, roundTripped.ExecutionPositions
                    .OrderBy(position => position.NameKey, StringComparer.Ordinal)
                    .Select(MovementExecutionPositionImportJsonDto.FromPosition));
            }
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("duplicate ID")]
    [InlineData("duplicate name")]
    [InlineData("empty ID")]
    [InlineData("undefined flags")]
    [InlineData("default elsewhere")]
    [InlineData("default disallows pause")]
    [InlineData("default disallows hold")]
    [InlineData("duplicate default intent")]
    [InlineData("undefined default intent")]
    public void SeedValidationRejectsInvalidPositionConfigurations(string invalid)
    {
        var position = new MovementExecutionPositionImportJsonDto(Guid.NewGuid(), "Bottom", MovementPositionType.Intermediate, true, true);
        var seed = new MovementImportJsonDto
        {
            Name = "Squat",
            DefaultWorkTargetType = WorkTargetType.Repetitions,
            AllowedWorkTargetTypes = [WorkTargetType.Repetitions],
            ExecutionPositions = [position],
            DefaultExecutionPositions = [new(RepPositionExecutionIntent.Pause, position.Id)]
        };
        seed = invalid switch
        {
            "duplicate ID" => seed with { ExecutionPositions = [position, position with { Name = "Top" }] },
            "duplicate name" => seed with { ExecutionPositions = [position, position with { Id = Guid.NewGuid(), Name = " bottom " }] },
            "empty ID" => seed with { ExecutionPositions = [position with { Id = Guid.Empty }] },
            "undefined flags" => seed with { ExecutionPositions = [position with { PositionType = (MovementPositionType)8 }] },
            "default elsewhere" => seed with { DefaultExecutionPositions = [new(RepPositionExecutionIntent.Pause, Guid.NewGuid())] },
            "default disallows hold" => seed with
            {
                ExecutionPositions = [position with { SupportsIsometricHold = false }],
                DefaultExecutionPositions = [new(RepPositionExecutionIntent.IsometricHold, position.Id)]
            },
            "duplicate default intent" => seed with
            {
                DefaultExecutionPositions = [new(RepPositionExecutionIntent.Pause, position.Id), new(RepPositionExecutionIntent.Pause, position.Id)]
            },
            "undefined default intent" => seed with { DefaultExecutionPositions = [new((RepPositionExecutionIntent)0, position.Id)] },
            _ => seed with { ExecutionPositions = [position with { SupportsPause = false }] }
        };
        Assert.Contains("Movement seed 'Squat' is invalid", Assert.Throws<InvalidOperationException>(
            () => MovementImportValidator.Validate(seed)).Message);
    }

    [Fact]
    public void ForcedSeedUpdateRetainsTrackedPositionIdentity()
    {
        var movement = Movement.NewBuiltIn("Squat", MovementCategoryId.New(), "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var seed = Movement.NewBuiltIn("Squat", movement.MovementCategoryId, "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var position = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, false);
        movement.SetDefaultPausePosition(position.Id);
        seed.AddExecutionPosition(position.Id, "Low", MovementPositionType.Intermediate, false, true);
        var defaultPosition = seed.AddExecutionPosition("Standing", MovementPositionType.Start | MovementPositionType.End, true, true);
        seed.SetDefaultPausePosition(defaultPosition.Id);

        Assert.True(MovementSeeder.ApplyExecutionPositions(movement, seed, User.Admin()));
        Assert.Same(position, movement.GetExecutionPosition(position.Id));
        Assert.Equal("Low", position.Name);
        Assert.Equal(defaultPosition.Id, movement.DefaultPausePositionId);
        Assert.False(MovementSeeder.ApplyExecutionPositions(movement, seed, User.Admin()));
    }

    private sealed record PositionSeedConfig(string SeedFileDirectory) : ISeedingConfig
    {
        public SeedingSource Source => SeedingSource.JsonFiles;
    }
}
