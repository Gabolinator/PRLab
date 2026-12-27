using PRLab.ImportExport.FromJson;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PRLab.Application.Interface.DB.Seeding;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.Models.DB.Seeding.Catalog.Movement;
using PRLab.Application.WorkoutImport;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Infrastructure.DB.Repositories.Entity;
using PRLab.ImportExport.EntitySeeders;
using PRLab.ImportExport.Export.Exporter;
using PRLab.ImportExport.FromJson.Factory;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Infrastructure.WorkoutImport.Context;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;
using PRLab.Infrastructure.WorkoutImport.Profile;
using PRLab.Infrastructure.WorkoutImport.Profile.Excel;
using PRLab.Tests.WorkoutImport;

namespace PRLab.Tests.InfrastructureTests;

public sealed class CatalogAliasTests
{
    [Fact]
    public async Task SharedAliasPersistsAndResolvesAcrossAllFourAggregateTypes()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn("Dumbbell", Description.None());
        var movement = CreateMovement();
        var exercise = Exercise.FromMovementBuiltIn(movement);
        var muscle = Muscle.New("Quadriceps", null, BodySection.LowerBody, Description.None());
        var sharedAlias = Alias.New(" QD ");
        equipment.AddAlias(sharedAlias);
        movement.AddAlias(sharedAlias);
        exercise.AddAlias(sharedAlias);
        muscle.AddAlias(sharedAlias);

        Assert.Throws<InvalidOperationException>(() => equipment.AddAlias("qd"));
        Assert.Throws<InvalidOperationException>(() => movement.AddAlias(" q-d "));
        Assert.Throws<InvalidOperationException>(() => exercise.AddAlias("QD"));
        Assert.Throws<InvalidOperationException>(() => muscle.AddAlias(" q_d "));
        Assert.Throws<ArgumentException>(() => equipment.AddAlias(" -- "));

        database.Db.AddRange(equipment, movement, exercise, muscle);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var equipmentRepository = new EquipmentRepository(database.Db);
        var equipmentMatch = await equipmentRepository.GetByNameAsync(" q-d ", default);
        Assert.Equal(equipment.Id, equipmentMatch?.Id);
        Assert.Equal("QD", Assert.Single(equipmentMatch!.Aliases).Alias.Value);
        Assert.Equal(movement.Id, (await new MovementRepository(database.Db).GetByNameAsync("qd", default))?.Id);
        Assert.Equal(exercise.Id, (await new ExerciseRepository(database.Db).GetByNameAsync("QD", default))?.Id);
        Assert.Equal(muscle.Id, (await new MuscleRepository(database.Db).GetByNameAsync("qd", default))?.Id);
        Assert.Equal(1, await database.Db.Aliases.CountAsync());

        var trackedEquipment = await equipmentRepository.GetTrackedByIdAsync(equipment.Id, default);
        Assert.True(trackedEquipment!.RemoveAlias("qd"));
        await equipmentRepository.UpdateAsync(trackedEquipment, default);
        database.Db.ChangeTracker.Clear();

        Assert.Null(await equipmentRepository.GetByNameAsync("qd", default));
        Assert.Equal(exercise.Id, (await new ExerciseRepository(database.Db).GetByNameAsync("qd", default))?.Id);
    }

    [Fact]
    public async Task CanonicalMatchWinsAndAmbiguousAliasesDoNotPickAnArbitraryOwner()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var dumbbell = Equipment.NewBuiltIn("Dumbbell", Description.None());
        var barbell = Equipment.NewBuiltIn("Barbell", Description.None());
        var kettlebell = Equipment.NewBuiltIn("Kettlebell", Description.None());
        dumbbell.AddAlias("DB");
        barbell.AddAlias("DB");
        kettlebell.AddAlias("Dumbbell");
        database.Db.AddRange(dumbbell, barbell, kettlebell);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var repository = new EquipmentRepository(database.Db);
        Assert.Equal(dumbbell.Id, (await repository.GetByNameAsync("Dumb Bell", default))?.Id);
        Assert.Null(await repository.GetByNameAsync("DB", default));
        Assert.Equal(3, await database.Db.Aliases.CountAsync());
    }

    [Fact]
    public async Task DatabaseRejectsTwoAliasIdsWithTheSameOwnerAndNormalizedValue()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn("Dumbbell", Description.None());
        equipment.AddAlias("DB");
        var duplicate = Alias.New(" db ");
        database.Db.AddRange(equipment, duplicate);
        await database.Db.SaveChangesAsync();

        var exception = await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
            database.Db.Database.ExecuteSqlInterpolatedAsync(
                $"""INSERT INTO "EquipmentAlias" ("EquipmentId", "AliasId", "AliasValueKey") VALUES ({equipment.Id.Value}, {duplicate.Id.Value}, {duplicate.ValueKey})"""));
        Assert.Equal(2067, exception.SqliteExtendedErrorCode); // SQLITE_CONSTRAINT_UNIQUE
    }

    [Fact]
    public async Task EquipmentExportAndReseedRoundTripAliasesWithoutRemovingExistingOnes()
    {
        await using var source = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn("Dumbbell", Description.None());
        equipment.AddAlias("DB");
        equipment.AddAlias("Dumb Bell");
        source.Db.Equipments.Add(equipment);
        await source.Db.SaveChangesAsync();

        var directory = Directory.CreateTempSubdirectory("prlab-alias-seed-");
        var config = new AliasSeedConfig(directory.FullName);
        var exporter = new EquipmentJsonDataExporter(source.Db);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(directory.FullName, exporter.SeedFileName), await exporter.ExportJsonAsync());
            var users = new TestUserProvider();
            var factory = new JsonEquipmentImportFactory(users, new DirectorySeedJsonSource(config));
            var seed = Assert.Single(factory.CreateInitialData(SeedExecutionOptions.FullReseed));
            Assert.Equal(new[] { "DB", "Dumb Bell" }, seed.Entity.Aliases.Select(relation => relation.Alias.Value));

            await using var destination = await RepositoryTestDatabase.CreateAsync();
            var existing = Equipment.NewBuiltIn("Dumbbell", Description.None());
            existing.AddAlias("Hand Weight");
            destination.Db.Equipments.Add(existing);
            await destination.Db.SaveChangesAsync();

            var seeder = new EquipmentSeeder(destination.Db, users, factory, new PRLabLogger());
            await seeder.SeedAsync(SeedExecutionOptions.FullReseed);
            await seeder.SeedAsync(SeedExecutionOptions.FullReseed);
            destination.Db.ChangeTracker.Clear();

            var repository = new EquipmentRepository(destination.Db);
            var match = await repository.GetByNameAsync("DB", default);
            Assert.Equal(existing.Id, match?.Id);
            Assert.Equal(3, match!.Aliases.Count);
        }
        finally
        {
            File.Delete(Path.Combine(directory.FullName, exporter.SeedFileName));
            directory.Delete();
        }
    }

    [Fact]
    public async Task EquipmentConfigurationTypesPersistAndCanBeReplaced()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var equipment = Equipment.NewBuiltIn(
            "Adjustable Rack",
            Description.None(),
            supportedConfigurationTypes: [EquipmentConfigurationType.Height]);
        var repository = new EquipmentRepository(database.Db);
        await repository.CreateAsync(equipment, default);
        database.Db.ChangeTracker.Clear();

        var tracked = await repository.GetTrackedByIdAsync(equipment.Id, default);
        Assert.NotNull(tracked);
        Assert.Equal(EquipmentConfigurationType.Height, Assert.Single(tracked.SupportedConfigurationTypes));
        tracked.Update(new EquipmentUpdate { SupportedConfigurationTypes = [EquipmentConfigurationType.Angle, EquipmentConfigurationType.Length] });
        await repository.UpdateAsync(tracked, default);
        database.Db.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(equipment.Id, default);
        Assert.NotNull(reloaded);
        Assert.Equal([EquipmentConfigurationType.Length, EquipmentConfigurationType.Angle], reloaded.SupportedConfigurationTypes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ImportLoadsExerciseAndEquipmentAliasesWithoutProfileAliases(bool useExistingContext)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var movement = CreateMovement();
        var exercise = Exercise.FromMovementBuiltIn(movement);
        exercise.AddAlias("Knee Dip");
        var equipment = Equipment.NewBuiltIn("Dumbbell", Description.None());
        equipment.AddAlias("DB");
        var platform = Equipment.NewBuiltIn(
            "Training Platform",
            Description.None(),
            supportedConfigurationTypes: [EquipmentConfigurationType.Height, EquipmentConfigurationType.Angle]);
        movement.AddRequiredEquipmentOption(platform.Id, "standing surface");
        database.Db.AddRange(movement, exercise, equipment, platform);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var profile = new WorkoutImportProfile
        {
            Name = "Test",
            SourceProfiles =
            [
                new ExcelWorkoutImportSourceProfile
                {
                    Columns =
                    [
                        new() { Property = WorkoutImportProperty.Exercise, CellIndex = 1 },
                        new() { Property = WorkoutImportProperty.Details, CellIndex = 2 }
                    ]
                }
            ]
        };
        var logger = new PRLabLogger();
        var catalogProvider = new CountingCatalogProvider(new WorkoutImportCatalogProvider(database.Db));
        var contextFactory = new WorkoutImportContextFactory(
            catalogProvider,
            new TestUserProvider(),
            new TestProfileProvider(profile),
            logger);

        var source = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty,
            Sheets =
            [
                new ExtractedWorkoutSheet
                {
                    Name = "Test",
                    RawText = string.Empty,
                    Rows =
                    [
                        new()
                        {
                            Cells =
                            [
                                new() { Value = "2026-11-28" },
                                new() { ColumnIndex = 1, Value = "knee dip" },
                                new() { ColumnIndex = 2, Value = "2 db | 61cm" }
                            ]
                        }
                    ]
                }
            ]
        };
        var interpreter = new RecordingInterpreter(new CoachExcelWorkoutImportInterpreter(logger));
        var validator = new RecordingValidator(new DeterministicWorkoutImportDraftValidator());
        var service = new WorkoutImportService(
            new ExtractedSourceStub(source),
            interpreter,
            contextFactory,
            new WorkoutImportDraftNormalizer(),
            validator,
            new WorkoutImportTestClock(),
            logger);
        var existingContext = useExistingContext ? await contextFactory.CreateAsync(profile.Name) : null;

        var result = existingContext is null
            ? await service.ExtractAndInterpretAsync("test.xlsx", profile.Name)
            : await service.ExtractAndInterpretAsync("test.xlsx", existingContext);

        var context = Assert.IsType<WorkoutImportContext>(interpreter.Context);
        Assert.Same(context, validator.Context);
        if (existingContext is not null)
        {
            Assert.Same(existingContext, context);
        }

        Assert.Equal(1, catalogProvider.CallCount);
        Assert.Same(catalogProvider.LoadedCatalogs, context.Catalogs);
        Assert.Equal(exercise.Id, Assert.Single(context.Catalogs.Exercises.GetAll()).Id);
        Assert.Equal(equipment.Id, context.Catalogs.Equipment.GetRequiredById(equipment.Id).Id);
        var exerciseReference = Assert.Single(context.Exercises);
        Assert.Equal("Knee Dip", Assert.Single(exerciseReference.Aliases));
        Assert.Equal(platform.Id, Assert.Single(exerciseReference.EquipmentIds));
        Assert.Equal("DB", Assert.Single(Assert.Single(context.Equipment, reference => reference.Id == equipment.Id).Aliases));
        var platformReference = Assert.Single(context.Equipment, reference => reference.Id == platform.Id);
        Assert.Equal([EquipmentConfigurationType.Height, EquipmentConfigurationType.Angle], platformReference.SupportedConfigurationTypes);

        var row = Assert.Single(Assert.Single(result.Drafts).Rows);
        Assert.Equal(exercise.Id, Assert.Single(row.ExerciseParts).ExerciseId);
        var interpretation = Assert.Single(row.ExerciseInterpretations);
        var equipmentItems = interpretation.SemanticItems.OfType<WorkoutEquipmentSemantic>().ToList();
        var matchedEquipment = Assert.Single(equipmentItems, item => item.Quantity.HasValue);
        Assert.Equal(equipment.Id, matchedEquipment.EquipmentId);
        Assert.Equal(2, matchedEquipment.Quantity);
        var height = Assert.Single(equipmentItems, item => item.HeightCentimeters.HasValue);
        Assert.Equal(platform.Id, height.EquipmentId);
        Assert.Equal(61m, height.HeightCentimeters);
    }

    [Fact]
    public async Task CatalogExercisesResolveStretchIdentityAndSeparateWorkoutDetails()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var users = new TestUserProvider();
        var exercises = AddStretchCatalogToTestDatabase(users, database);
        await database.Db.SaveChangesAsync();
        database.Db.ChangeTracker.Clear();

        var logger = new PRLabLogger();
        logger.ToggleLogging(false);
        var profiles = new JsonWorkoutImportProfileProvider(Options.Create(new WorkoutImportOptions()), logger);
        var contextFactory = new WorkoutImportContextFactory(
            new WorkoutImportCatalogProvider(database.Db),
            users,
            profiles,
            logger);
        var context = await contextFactory.CreateAsync("crossfit-coach");
        string[] externallyLoaded = ["Squat", "Back Squat", "Bench Press", "Standing Bent Over Hamstring Stretch"];
        foreach (var exerciseName in externallyLoaded)
        {
            var exercise = Assert.Single(context.Exercises, reference => reference.Name == exerciseName);
            Assert.Contains(LoadTargetType.ExternalLoad, exercise.AllowedLoadTargetTypes!);
        }

        var couchStretch = Assert.Single(context.Exercises, reference => reference.Name == "Couch Stretch");
        Assert.Equal([LoadTargetType.BodyWeight], couchStretch.AllowedLoadTargetTypes);
        var sourceRows = new[]
        {
            "ghd lean back stretch 1x2'",
            "couch stretch 1x2' each side",
            "kneeling bent arm front rack opener on box 1x90s",
            "speed squat 1x20-40-60-70-80",
            "2 db bench press 1x8 15kg",
            "standing bent over hamstring stretch 1x90s 20kg bb"
        };
        var rows =
            sourceRows
                .Select(text => new ExtractedWorkoutRow
                {
                    Cells =
                    [
                        new() { Value = "2026-11-28" },
                        new() { ColumnIndex = 2, Value = text },
                        new() { ColumnIndex = 4, Value = "no vid" }
                    ]
                })
                .ToArray();
        var source = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty,
            Sheets = [new ExtractedWorkoutSheet { Name = "Coach", RawText = string.Empty, Rows = rows }]
        };

        var imported = await new CoachExcelWorkoutImportInterpreter(logger).InterpretAsync(source, context);
        var normalized = new WorkoutImportDraftNormalizer().Normalize(imported, context);
        var validation = await new DeterministicWorkoutImportDraftValidator().ValidateAsync(normalized, context);
        var draft = Assert.Single(normalized);
        Assert.Empty(draft.Warnings);
        Assert.Empty(validation.Issues);
        Assert.Equal(6, draft.Rows.Count);
        Assert.Equal(exercises["Back Stretch"].Id, Assert.Single(draft.Rows[0].ExerciseInterpretations).Exercise.Id);
        Assert.Equal(exercises["Couch Stretch"].Id, Assert.Single(draft.Rows[1].ExerciseInterpretations).Exercise.Id);
        Assert.Equal(exercises["Kneeling Bent Arm Front Rack Opener"].Id, Assert.Single(draft.Rows[2].ExerciseInterpretations).Exercise.Id);
        Assert.Equal(exercises["Back Squat"].Id, Assert.Single(draft.Rows[3].ExerciseInterpretations).Exercise.Id);
        Assert.Equal("Glute Ham Developer", Assert.Single(draft.Rows[0].ExerciseInterpretations)
            .SemanticItems.OfType<WorkoutEquipmentSemantic>().Single().Name);
        Assert.Equal("Plyometric Box", Assert.Single(draft.Rows[2].ExerciseInterpretations)
            .SemanticItems.OfType<WorkoutEquipmentSemantic>().Single().Name);
        Assert.Equal(new decimal?[] { 120, 120, 90 },
            draft.Rows.Take(3).Select(row => Assert.Single(row.Prescriptions).Step.Work?.Value));
        Assert.Equal(WorkTargetScope.PerSide, Assert.Single(draft.Rows[1].Prescriptions).Step.Work?.Scope);
        Assert.Equal(new decimal?[] { 20, 40, 60, 70, 80 }, draft.Rows[3].Prescriptions.Select(prescription => prescription.Step.Load?.Value));
        Assert.Equal(15m, Assert.Single(draft.Rows[4].Prescriptions, prescription => prescription.Step.Load is not null).Step.Load?.Value);
        Assert.Equal(20m, Assert.Single(draft.Rows[5].Prescriptions, prescription => prescription.Step.Load is not null).Step.Load?.Value);
        Assert.All(draft.Rows, row => Assert.Contains(row.UnconsumedText, fragment => fragment.Text == "no vid"));
    }

    private static IReadOnlyDictionary<string, Exercise> AddStretchCatalogToTestDatabase(
        TestUserProvider users,
        RepositoryTestDatabase database)
    {
        var config = new AliasSeedConfig(Path.Combine(AppContext.BaseDirectory, "SeedData"));
        var options = SeedExecutionOptions.Default;
        var equipmentFactory = new JsonEquipmentImportFactory(users, new DirectorySeedJsonSource(config));
        var muscleFactory = new JsonMuscleImportFactory(users, new DirectorySeedJsonSource(config), new MuscleAntagonistImportRelationResolver());
        var categoryFactory = new JsonMovementCategoryImportFactory(users, new DirectorySeedJsonSource(config));
        var equipment =
            equipmentFactory.CreateSeedItems(options)
                .Select(item => item.Entity)
                .ToList();
        var muscles =
            muscleFactory.CreateSeedItems(options)
                .Select(item => item.Entity)
                .ToList();
        var categories =
            categoryFactory.CreateSeedItems(options)
                .Select(item => item.Entity)
                .ToList();

        var catalogs = new MovementSeedCatalogs(
            new EquipmentSeedCatalog(new EntityCatalog<EquipmentId, Equipment>(equipment, item => item.Id, item => item.NameKey)),
            new MuscleSeedCatalog(new EntityCatalog<MuscleId, Muscle>(muscles, item => item.Id, item => item.NameKey)),
            new MovementCategorySeedCatalog(new EntityCatalog<MovementCategoryId, MovementCategory>(categories, item => item.Id, item => item.NameKey)));
        var movementFactory = new JsonMovementImportFactory(users, new DirectorySeedJsonSource(config), new MovementImportRelationResolver());
        var movements =
            movementFactory.CreateInitialData(options, catalogs)
                .Select(item => item.Entity)
                .ToList();
        var movementCatalog = new MovementSeedCatalog(
            new EntityCatalog<MovementId, Movement>(movements, item => item.Id, item => item.NameKey));
        string[] exerciseNames =
        [
            "Back Stretch", "Couch Stretch", "Kneeling Bent Arm Front Rack Opener",
            "Squat", "Back Squat", "Bench Press", "Standing Bent Over Hamstring Stretch"
        ];
        var exerciseFactory = new JsonExerciseImportFactory(users, new DirectorySeedJsonSource(config), new ExerciseImportRelationResolver());
        var exercises =
            exerciseFactory.CreateInitialData(options, movementCatalog, catalogs.Equipment)
                .Where(item => exerciseNames.Contains(item.Entity.Name))
                .ToDictionary(item => item.Entity.Name);

        database.Db.AddRange(equipment);
        database.Db.AddRange(muscles);
        database.Db.AddRange(categories);
        database.Db.AddRange(movements);
        database.Db.AddRange(exercises.Values.Select(item => item.Entity));

        return exercises.ToDictionary(entry => entry.Key, entry => entry.Value.Entity);
    }

    private static Movement CreateMovement() =>
        Movement.NewBuiltIn(
            "Squat",
            MovementCategory.NewBuiltIn("Strength", "Strength movements.", BaseMovementCategory.Resistance),
            Description.None(),
            WorkTargetType.Repetitions,
            MovementLaterality.Bilateral);

    private sealed record AliasSeedConfig(string SeedFileDirectory) : ISeedingConfig
    {
        public SeedingSource Source => SeedingSource.JsonFiles;
    }

    private sealed class TestUserProvider : ISystemUserProvider, ICurrentUserService
    {
        private readonly User user = User.Existing(UserId.New(), "Alias tests", UserRole.Admin);

        public bool IsAuthenticated => true;

        public User GetSystemAdminUser(string? name = null) => user;

        public UserId GetRequiredUserId() => user.Id;

        public Task<User?> GetCurrentUserAsync(CancellationToken ct = default) => Task.FromResult<User?>(user);

        public Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) => Task.FromResult(user);
    }

    private sealed class TestProfileProvider(WorkoutImportProfile profile) : IWorkoutImportProfileProvider
    {
        public Task<WorkoutImportProfile> GetAsync(string? profileName = null, CancellationToken ct = default) =>
            Task.FromResult(profile);
    }

    private sealed class CountingCatalogProvider(IWorkoutImportCatalogProvider provider) : IWorkoutImportCatalogProvider
    {
        public int CallCount { get; private set; }

        public WorkoutImportCatalogs? LoadedCatalogs { get; private set; }

        public async Task<WorkoutImportCatalogs> GetAsync(
            CancellationToken ct = default,
            IReadOnlyCollection<string>? positionMappingMovements = null)
        {
            CallCount++;
            var catalogs = await provider.GetAsync(ct, positionMappingMovements);
            LoadedCatalogs = catalogs;
            return catalogs;
        }
    }

    private sealed class ExtractedSourceStub(IExtractedWorkoutSource source) : IWorkoutImportExtractorCoordinator
    {
        public Task<IExtractedWorkoutSource> ExtractAsync(WorkoutImportSource input, CancellationToken ct = default) => Task.FromResult(source);
        public Task<IExtractedWorkoutSource> ExtractAsync(string? filePath, CancellationToken ct = default) =>
            Task.FromResult(source);
    }

    private sealed class RecordingInterpreter(IWorkoutImportInterpreter interpreter) : IWorkoutImportInterpreterCoordinator
    {
        public WorkoutImportContext? Context { get; private set; }

        public Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
            IExtractedWorkoutSource source,
            WorkoutImportContext context,
            CancellationToken ct = default)
        {
            Context = context;
            return interpreter.InterpretAsync(source, context, ct);
        }
    }

    private sealed class RecordingValidator(IWorkoutImportDraftValidator validator) : IWorkoutImportDraftValidator
    {
        public WorkoutImportContext? Context { get; private set; }

        public Task<WorkoutImportValidationResult> ValidateAsync(
            IReadOnlyList<WorkoutImportDraft> drafts,
            WorkoutImportContext context,
            CancellationToken ct = default)
        {
            Context = context;
            return validator.ValidateAsync(drafts, context, ct);
        }
    }
}
