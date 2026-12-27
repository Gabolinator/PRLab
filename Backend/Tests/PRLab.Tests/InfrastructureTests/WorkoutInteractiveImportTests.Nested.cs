using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Application.Models.Import;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Structure;
using PRLab.ImportExport.Import;
using PRLab.Infrastructure.DB.Query;

namespace PRLab.Tests.InfrastructureTests;

public sealed partial class WorkoutInteractiveImportTests
{
    [Theory]
    [InlineData("BlockType")]
    [InlineData("BlockRepeat")]
    [InlineData("BlockRest")]
    [InlineData("BlockRepeatRest")]
    [InlineData("SegmentName")]
    [InlineData("SegmentIntent")]
    [InlineData("SegmentIntensity")]
    [InlineData("SegmentScore")]
    [InlineData("SegmentDuration")]
    [InlineData("SegmentRest")]
    [InlineData("Interval")]
    [InlineData("StepNotes")]
    [InlineData("Target")]
    [InlineData("Cadence")]
    [InlineData("Load")]
    [InlineData("Rest")]
    [InlineData("Time")]
    [InlineData("Duration")]
    [InlineData("Intent")]
    [InlineData("Partition")]
    [InlineData("PartitionDetails")]
    [InlineData("PrescriptionNotes")]
    [InlineData("WorkoutDuration")]
    public async Task EveryHierarchyLevelDetectsChangesAndThenBecomesUnchanged(string field)
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Nested"));
        var original = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Nested")) with { Action = ImportOperation.CreateOrUpdate };
        var updated = field switch
        {
            "BlockType" => ChangeBlock(original, block => block with { BlockType = WorkoutBlockType.Conditioning }),
            "BlockRepeat" => ChangeBlock(original, block => block with { BlockRepeatPrescription = block.BlockRepeatPrescription with { RepeatCount = 3 } }),
            "BlockRest" => ChangeBlock(original, block => block with { BlockRepeatPrescription = block.BlockRepeatPrescription with { RestAfterBlock = new() { Policy = RestPolicy.Fixed, Seconds = 90 } } }),
            "BlockRepeatRest" => ChangeBlock(original, block => block with { BlockRepeatPrescription = block.BlockRepeatPrescription with { RepeatCount = 5, RestBetweenRepeats = new() { Policy = RestPolicy.Fixed, Seconds = 240 } } }),
            "SegmentName" => ChangeSegment(original, segment => segment with { Name = "New name" }),
            "SegmentIntent" => ChangeSegment(original, segment => segment with { Intent = new() { WorkIntent = WorkIntent.ForQuality } }),
            "SegmentIntensity" => ChangeSegment(original, segment => segment with { Intent = segment.Intent with { MeasurementTargets = [new() { Type = MeasurementType.Rpe, Range = new() { MinValue = 6, MaxValue = 8 } }] } }),
            "SegmentScore" => ChangeSegment(original, segment => segment with { ScoreType = WorkoutScoreType.TotalReps }),
            "SegmentDuration" => ChangeSegment(original, segment => segment with { EstimatedSegmentDuration = new() { Expected = TimeSpan.FromMinutes(5) } }),
            "SegmentRest" => ChangeSegment(original, segment => segment with { RestAfterStep = new() { Policy = RestPolicy.AsNeeded }, RestAfterSegment = new() { Policy = RestPolicy.Fixed, Seconds = 30 } }),
            "Interval" => ChangeSegment(original, segment => segment with { WorkMode = WorkMode.Intervals, IntervalPrescription = new() { Duration = TimeSpan.FromMinutes(1), Scope = IntervalScope.PerStep, StartsOnClock = true } }),
            "StepNotes" => ChangeStep(original, step => step with { Notes = "Different notes" }),
            "Target" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { WorkTarget = new() { Value = 12, TargetType = WorkTargetType.Repetitions } } }),
            "Cadence" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { MeasurementOverrides = [new(MeasurementType.CyclingCadence, MeasurementAggregation.Unspecified, PRLab.ImportExport.FromJson.Dtos.WorkoutJsons.Prescription.MeasurementTargetImportJsonDto.FromTarget(MeasurementTarget.New(MeasurementType.CyclingCadence, 50)))] } }),
            "Load" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { LoadTarget = new() { Type = LoadTargetType.ExternalLoad, Value = 25, Unit = LoadUnit.Kilogram } } }),
            "Rest" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { RestAfterStep = new() { Policy = RestPolicy.Range, MinimumSeconds = 15, MaximumSeconds = 30 } } }),
            "Time" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { TimeConstraint = new() { Kind = TimeConstraintKind.Cap, Duration = TimeSpan.FromMinutes(3) } } }),
            "Duration" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { EstimatedStepDuration = new() { Expected = TimeSpan.FromMinutes(2), Minimum = TimeSpan.FromMinutes(1), Maximum = TimeSpan.FromMinutes(3) } } }),
            "Intent" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { IntentOverride = new() { WorkIntent = WorkIntent.Practice }, MeasurementOverrides = [new(MeasurementType.HeartRate, MeasurementAggregation.Unspecified, new() { Type = MeasurementType.HeartRate, Value = 120 })] } }),
            "Partition" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { Partition = new() { Strategy = WorkPartitionStrategy.Repeated, RepeatCount = 3, RestBetweenRepeats = new() { Policy = RestPolicy.Fixed, Seconds = 10 } } } }),
            "PartitionDetails" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { Partition = new() { Strategy = WorkPartitionStrategy.VariableRepeats, RepeatDetails = [new() { Sequence = 1, WorkTarget = new() { Value = 5, TargetType = WorkTargetType.Repetitions }, Notes = "First", MeasurementOverrides = [new(MeasurementType.Rpe, MeasurementAggregation.Unspecified, new() { Type = MeasurementType.Rpe, Value = 7 })] }, new() { Sequence = 2, WorkTarget = new() { Value = 10, TargetType = WorkTargetType.Repetitions }, LoadTarget = new() { Type = LoadTargetType.ExternalLoad, Value = 20, Unit = LoadUnit.Kilogram }, RestAfterRepeat = new() { Policy = RestPolicy.Fixed, Seconds = 30 } }] } } }),
            "PrescriptionNotes" => ChangeStep(original, step => step with { Prescription = step.Prescription! with { Notes = "Control the descent" } }),
            "WorkoutDuration" => original with { EstimatedDuration = new() { Expected = TimeSpan.FromMinutes(15) } },
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };
        var json = Serialize(updated);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        preview.Items.Single().ChangedFields.Should().Contain(field == "WorkoutDuration" ? "EstimatedDuration" : "Blocks");
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var same = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        same.Items.Single().Errors.Should().BeEmpty();
        same.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        var exported = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Nested")) with { Action = ImportOperation.CreateOrUpdate };
        (await importer.PreviewAsync(Serialize(exported), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }

    [Fact]
    public async Task OverridesRoundTripOmissionPreservesAndEmptyCollectionsClear()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var exercise = await AddExerciseAsync(database);
        var movement = await database.Db.Movements.ForFullWrite().SingleAsync();
        movement.AddExecutionPosition("Bottom", MovementPositionType.End, true, true);
        var equipment = Equipment.NewBuiltIn("Rack", "Fixture");
        database.Db.Equipments.Add(equipment);
        await database.Db.SaveChangesAsync();
        var importer = CreateImporter(database);
        var seed = ChangeStep(Seed("Overrides"), step => step with { Prescription = step.Prescription! with
        {
            EquipmentConfigurationOverrides = [new() { EquipmentId = equipment.Id.Value, ExerciseStepSequence = 1, Quantity = 1 }],
            ExecutionOverrides = [new(1, new() { PositionExecutions = [new(movement.ExecutionPositions.Single().Id.Value, RepPositionExecutionIntent.Pause, 2)] })],
            AssistanceOverrides = [new(1, [new(AssistanceMechanism.Partner, AssistanceEffect.Stability)])]
        } });
        await ImportAsync(importer, seed);
        var exported = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Overrides")) with { Action = ImportOperation.CreateOrUpdate };
        (await importer.PreviewAsync(Serialize(exported), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        var omitted = ChangeStep(exported, step => step with { Prescription = step.Prescription! with
        { EquipmentConfigurationOverrides = null, ExecutionOverrides = null, AssistanceOverrides = null } });
        (await importer.PreviewAsync(Serialize(omitted), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        var cleared = ChangeStep(exported, step => step with { Prescription = step.Prescription! with
        { EquipmentConfigurationOverrides = [], ExecutionOverrides = [], AssistanceOverrides = [] } });
        var json = Serialize(cleared);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Update);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var prescription = (await ReadAsync(database, "Overrides")).Blocks.Single().WorkoutBlock.Segments.Single().Steps.Single().Prescription!;
        prescription.EquipmentConfigurationOverrides.Should().BeEmpty();
        prescription.ExecutionOverrides.Should().BeEmpty();
        prescription.AssistanceOverrides.Should().BeEmpty();
    }

    [Fact]
    public async Task MissingLoadDependenciesAndInvalidOverridesAreRejectedDuringPreview()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var load = ChangeStep(Seed("Missing load"), step => step with { Prescription = step.Prescription! with
        { LoadTarget = new() { Type = LoadTargetType.PercentageOfOneRepMax, Value = 75, Unit = LoadUnit.Percent, LoadReference = new() { Kind = LoadReferenceKind.Exercise, ExerciseId = Guid.NewGuid() } } } });
        var preview = await importer.PreviewAsync(Serialize(load), SeedExecutionOptions.Default);
        preview.Items.Single().Status.Should().Be(EntityImportStatus.Conflict);
        var invalid = ChangeStep(Seed("Invalid override"), step => step with { Prescription = step.Prescription! with
        { ExecutionOverrides = [new(2, new() { PositionExecutions = [] })] } });
        (await importer.PreviewAsync(Serialize(invalid), SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Invalid);
    }

    [Fact]
    public async Task BlockAndSegmentOrderingChangesPreserveAllNestedIdentities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var seed = Seed("Ordering");
        var block = seed.Blocks.Single().Block;
        var segment = block.Segments.Single();
        var extraSegment = segment with { Id = Guid.NewGuid(), Name = "Second", Sequence = 2,
            Steps = [segment.Steps.Single() with { Id = Guid.NewGuid() }] };
        var extraBlock = block with { Id = Guid.NewGuid(), Name = "Other", Segments = [segment with
            { Id = Guid.NewGuid(), Steps = [segment.Steps.Single() with { Id = Guid.NewGuid() }] }] };
        seed = seed with { Blocks = [seed.Blocks.Single() with { Block = block with { Segments = [segment, extraSegment] } },
            new() { Id = Guid.NewGuid(), Sequence = 2, Block = extraBlock }] };
        await ImportAsync(importer, seed);
        var exported = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Ordering")) with { Action = ImportOperation.CreateOrUpdate };
        var changed = exported with { Blocks = [exported.Blocks[1] with { Sequence = 1 },
            exported.Blocks[0] with { Sequence = 2, Block = exported.Blocks[0].Block with
            { Segments = [exported.Blocks[0].Block.Segments[1] with { Sequence = 1 }, exported.Blocks[0].Block.Segments[0] with { Sequence = 2 }] } }] };
        var json = Serialize(changed);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var saved = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Ordering"));
        saved.Blocks.Select(assignment => assignment.Id).Should().Equal(exported.Blocks.Reverse().Select(assignment => assignment.Id));
        saved.Blocks[1].Block.Segments.Select(entry => entry.Id).Should().Equal(exported.Blocks[0].Block.Segments.Reverse().Select(entry => entry.Id));
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }

    [Fact]
    public async Task ExistingOwnershipAndVisibilityArePreservedThroughNestedUpdates()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Template"));
        var template = await database.Db.Workouts.ForFullWrite().SingleAsync();
        var owner = User.New("Owner");
        var workout = Workout.NewUserCreated("Owned", (string?)null, owner, PRLab.Domain.Model.Value.Enum.System.VisibilityScope.Private);
        var ownedBlock = PRLab.Domain.Model.Value.WorkoutStructure.WorkoutBlock.NewUserCreated("Owned block", WorkoutBlockType.Strength, owner,
            visibilityScope: PRLab.Domain.Model.Value.Enum.System.VisibilityScope.Private);
        ownedBlock = ownedBlock.CloneWithContent(template.Blocks.Single().WorkoutBlock, owner);
        workout.AddBlock(PRLab.Domain.Model.Join.WorkoutBlockAssignment.New(workout.Id, ownedBlock, 1));
        database.Db.AddRange(owner, workout);
        await database.Db.SaveChangesAsync();
        var seed = Seed("Owned") with { Id = workout.Id.Value, NameKey = workout.NameKey, Description = new() { Content = "Updated" } };
        // A seed without nested IDs matches the owned hierarchy by sequence.
        seed = ChangeBlock(seed, block => block with { Id = null, Name = "New block name", Segments = block.Segments.Select(segment => segment with
            { Id = null, Steps = segment.Steps.Select(step => step with { Id = null }).ToArray() }).ToArray() });
        seed = seed with { Blocks = [seed.Blocks.Single() with { Id = null }] };
        var preview = await importer.PreviewAsync(Serialize(seed), SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        var result = await importer.ExecuteAsync(Serialize(seed), SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var saved = await ReadAsync(database, "Owned");
        saved.Ownership.Should().Be(workout.Ownership);
        saved.Visibility.Should().Be(workout.Visibility);
        saved.Blocks.Single().WorkoutBlock.Ownership.Should().Be(ownedBlock.Ownership);
        saved.Blocks.Single().WorkoutBlock.Visibility.Should().Be(ownedBlock.Visibility);
        saved.Blocks.Single().WorkoutBlock.Name.Should().Be("New block name");
    }

    [Fact]
    public async Task RepeatedSharedAssignmentsRoundTripWithoutChanges()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Repeated"));
        var workout = await database.Db.Workouts.ForFullWrite().SingleAsync();
        var block = workout.Blocks.Single().WorkoutBlock;
        workout.AddBlock(PRLab.Domain.Model.Join.WorkoutBlockAssignment.New(workout.Id, block, 2));
        await database.Db.SaveChangesAsync();
        var exported = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Repeated")) with { Action = ImportOperation.CreateOrUpdate };
        var same = await importer.PreviewAsync(Serialize(exported), SeedExecutionOptions.Default);
        same.Items.Single().Errors.Should().BeEmpty();
        same.Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
        var result = await importer.ExecuteAsync(Serialize(exported), SeedExecutionOptions.Default, Ids(same));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var saved = await ReadAsync(database, "Repeated");
        saved.Blocks.Should().HaveCount(2);
        saved.Blocks.Should().OnlyContain(assignment => assignment.WorkoutBlockId == block.Id);
    }

    [Fact]
    public async Task NestedAdditionsAndRemovalsPersistAndReportTheActualIdentities()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        await ImportAsync(importer, Seed("Replacement"));
        var exported = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Replacement")) with { Action = ImportOperation.CreateOrUpdate };
        var original = exported.Blocks.Single().Block.Segments.Single();
        var newStepId = Guid.NewGuid();
        var updated = ChangeSegment(exported, segment => segment with { Steps =
            [segment.Steps.Single(), new() { Id = newStepId, Sequence = 2, StepKind = WorkoutStepKind.Rest,
                Rest = new() { Policy = RestPolicy.Fixed, Seconds = 60 } },
             new() { Id = Guid.NewGuid(), Sequence = 3, StepKind = WorkoutStepKind.Instruction, Notes = "Recover" }] });
        var extraBlock = Seed("Unused").Blocks.Single() with { Id = null, Sequence = 2 };
        updated = updated with { Blocks = [updated.Blocks.Single(), extraBlock] };
        var json = Serialize(updated);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        preview.Items.Single().Errors.Should().BeEmpty();
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        var saved = WorkoutImportJsonDto.FromWorkout(await ReadAsync(database, "Replacement"));
        saved.Blocks.Should().HaveCount(2);
        saved.Blocks[0].Block.Segments.Single().Steps[1].Id.Should().Be(newStepId);
        result.Items.Single().Resolved!.Entity.Blocks.Should().BeEquivalentTo(saved.Blocks);
        var removed = saved with { Action = ImportOperation.CreateOrUpdate,
            Blocks = [saved.Blocks[0] with { Block = saved.Blocks[0].Block with { Segments = [original with
            { Steps = [original.Steps.Single() with { Sequence = 1 }] }] } }] };
        json = Serialize(removed);
        preview = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        (await importer.ExecuteAsync(json, SeedExecutionOptions.Default, Ids(preview))).Committed.Should().BeTrue();
        var final = await ReadAsync(database, "Replacement");
        final.Blocks.Should().ContainSingle();
        final.Blocks.Single().WorkoutBlock.Segments.Single().Steps.Should().ContainSingle();
        (await importer.PreviewAsync(json, SeedExecutionOptions.Default)).Items.Single().Status.Should().Be(EntityImportStatus.Unchanged);
    }

    [Fact]
    public async Task FullReseedIgnoresDuplicateSourceIdentitiesAcrossTheBatch()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        await AddExerciseAsync(database);
        var importer = CreateImporter(database);
        var first = Seed("First");
        var second = first with { Name = "Second" };
        var json = Serialize(first, second);
        var conflict = await importer.PreviewAsync(json, SeedExecutionOptions.Default);
        conflict.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Create);
        var preview = await importer.PreviewAsync(json, SeedExecutionOptions.FullReseed);
        preview.Items.Should().OnlyContain(item => item.Status == EntityImportStatus.Create);
        var result = await importer.ExecuteAsync(json, SeedExecutionOptions.FullReseed, Ids(preview));
        result.Errors.Should().BeEmpty();
        result.Committed.Should().BeTrue();
        result.Items.Select(item => item.Resolved!.Entity.Id).Distinct().Should().HaveCount(2);
    }

    private static WorkoutImportJsonDto ChangeBlock(WorkoutImportJsonDto workout, Func<WorkoutBlockImportJsonDto, WorkoutBlockImportJsonDto> change) =>
        workout with { Blocks = [workout.Blocks.Single() with { Block = change(workout.Blocks.Single().Block) }] };

    private static WorkoutImportJsonDto ChangeSegment(WorkoutImportJsonDto workout, Func<WorkoutBlockSegmentImportJsonDto, WorkoutBlockSegmentImportJsonDto> change) =>
        ChangeBlock(workout, block => block with { Segments = [change(block.Segments.Single())] });

    private static WorkoutImportJsonDto ChangeStep(WorkoutImportJsonDto workout, Func<WorkoutBlockSegmentStepImportJsonDto, WorkoutBlockSegmentStepImportJsonDto> change) =>
        ChangeSegment(workout, segment => segment with { Steps = [change(segment.Steps.Single())] });
}
