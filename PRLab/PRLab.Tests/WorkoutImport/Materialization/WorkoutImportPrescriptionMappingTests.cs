using PRLab.Tests.InfrastructureTests;
using System.Text.Json;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.WorkoutStructure;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.WorkoutJsons;
using PRLab.Infrastructure.DB.Seeding.FromJson.Relations;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportPrescriptionMappingTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(120)]
    public async Task MaterializesStructuredSplitRestWithoutDuplicatingRestOrNotes(int? minimum)
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique(
            "Pull Up",
            MovementTechnique.Strict);
        var rest = minimum switch
        {
            null => null,
            0 => new WorkoutRestImportDraft { Policy = RestPolicy.None },
            _ => new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = minimum }
        };
        var step = CreateStep(exercise, 25) with
        {
            Notes = "Note splits",
            Attributes = [Attribute(WorkoutImportAttributeType.Technique, "Strict")],
            Partition = new WorkoutWorkPartitionImportDraft
            {
                Strategy = WorkPartitionStrategy.SplitAnyhow,
                RestBetweenRepeats = rest
            }
        };

        var materialized = Assert.Single(MaterializeRow(exercise, step));
        Assert.Equal(1, materialized.Sequence);
        Assert.Null(materialized.Rest);
        Assert.Equal("Note splits", materialized.Notes);
        var prescription = Assert.IsType<WorkoutStepPrescription>(materialized.Prescription);
        Assert.Equal(WorkTarget.ForReps(25), prescription.WorkTarget);
        Assert.Null(prescription.RestAfterStep);
        Assert.Null(prescription.Notes);
        var partition = Assert.IsType<WorkPartitionPrescription>(prescription.Partition);
        Assert.Equal(WorkPartitionStrategy.SplitAnyhow, partition.Strategy);
        Assert.Null(partition.RepeatCount);
        Assert.Empty(partition.RepeatDetails);
        Assert.Equal(minimum switch { null => null, 0 => RestTarget.None(), _ => RestTarget.AtLeast(minimum.Value) },
            partition.RestBetweenRepeats);
    }

    [Theory]
    [InlineData(null, "Catalog movement technique is unspecified.")]
    [InlineData(MovementTechnique.Kipping, "No compatible exercise variant was resolved.")]
    public async Task RejectsStrictNameWhenMovementTechniqueDoesNotMatch(
        MovementTechnique? technique,
        string expectedDetail)
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Strict Pull Up", technique);
        var step = CreateStep(exercise, 5) with
        {
            Attributes = [Attribute(WorkoutImportAttributeType.Technique, "Strict")]
        };

        var issue = Assert.Throws<WorkoutImportMaterializationException>(() => MaterializeRow(exercise, step));
        Assert.Contains(expectedDetail, issue.Message);
    }

    [Fact]
    public void MaterializesRepeatedWorkPerRepeatAndKeepsRestPlacementSeparate()
    {
        var exercise = Exercise.NewBuiltIn("Strict Toes To Bar", "Hanging exercise");
        var step = CreateStep(exercise, 8) with
        {
            Partition = new WorkoutWorkPartitionImportDraft
            {
                Strategy = WorkPartitionStrategy.Repeated,
                RepeatCount = 4,
                RestBetweenRepeats = new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = 45 }
            },
            Rest = new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = 20 }
        };

        var steps = MaterializeRow(exercise, step, new WorkoutStepImportDraft
        {
            StepKind = WorkoutStepKind.Rest,
            SourceText = "rest until recovered",
            Rest = new WorkoutRestImportDraft { Policy = RestPolicy.UntilRecovered }
        });

        Assert.Equal(new[] { 1, 2 }, steps.Select(item => item.Sequence));
        var prescription = steps[0].Prescription!;
        Assert.Equal(WorkTarget.ForReps(8), prescription.WorkTarget);
        Assert.Equal(WorkPartitionStrategy.Repeated, prescription.Partition!.Strategy);
        Assert.Equal(4, prescription.Partition.RepeatCount);
        Assert.Equal(RestTarget.Fixed(45), prescription.Partition.RestBetweenRepeats);
        Assert.Equal(RestTarget.AtLeast(20), prescription.RestAfterStep);
        Assert.Equal(RestTarget.UntilRecovered(), steps[1].Rest);
    }

    [Theory]
    [InlineData(null, false, null)]
    [InlineData(15, false, LoadTargetType.ExternalLoad)]
    [InlineData(0, false, LoadTargetType.ExternalLoad)]
    [InlineData(15, true, LoadTargetType.AddedBodyWeightLoad)]
    public void PreservesExplicitLoadTypesAndZero(int? kilograms, bool added, LoadTargetType? expectedType)
    {
        var exercise = Exercise.NewBuiltIn("Pull Up", "Pull-up");
        var step = CreateStep(exercise, 8) with
        {
            Load = kilograms is { } value ? Load(value) : null,
            Attributes = added ? [Attribute(WorkoutImportAttributeType.AddedLoad, "true")] : []
        };

        var target = Assert.Single(MaterializeRow(exercise, step)).Prescription!.LoadTarget;
        Assert.Equal(expectedType, target?.Type);
        Assert.Equal((decimal?)kilograms, target?.Value);
        Assert.Equal(kilograms.HasValue ? LoadUnit.Kilogram : (LoadUnit?)null, target?.Unit);
    }

    [Fact]
    public void MapsVariableRepeatsInOrderAndRetainsSegmentIntentAndIntensity()
    {
        var exercise = Exercise.NewBuiltIn("C2 Bike", "Bike");
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var step = CreateStep(exercise, 30) with
        {
            Work = new WorkoutWorkImportDraft { TargetType = WorkTargetType.Calories, Value = 30 },
            Rate = Rate(650),
            Partition = new WorkoutWorkPartitionImportDraft
            {
                Strategy = WorkPartitionStrategy.VariableRepeats,
                RepeatCount = 2,
                RestBetweenRepeats = new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = 60 },
                RepeatDetails =
                [
                    new() { Work = new() { Value = 5, TargetType = WorkTargetType.Repetitions, Scope = WorkTargetScope.PerSide } },
                    new()
                    {
                        Load = Load(20),
                        Rate = Rate(600),
                        RestAfterRepeat = new WorkoutRestImportDraft { Policy = RestPolicy.None },
                        Notes = "Keep technique"
                    }
                ]
            }
        };
        var block = factory.CreateFromBlockDraft(new WorkoutBlockImportDraft
        {
            Name = "Training",
            Intensity = IntensityLevel.Low,
            Segments = [new() { Name = "Work", WorkIntent = WorkIntent.ForQuality, Steps = [step], RestAfterSegmentSeconds = 90 }]
        }, User.Admin());

        var segment = Assert.Single(block.Segments);
        Assert.Equal(1, segment.Sequence);
        Assert.Equal(RestTarget.Fixed(90), segment.RestAfterSegment);
        Assert.Equal(TargetIntensity.Qualitative(IntensityLevel.Low), segment.Intent.TargetIntensity);
        var prescription = Assert.Single(segment.Steps).Prescription!;
        Assert.Equal(WorkIntent.ForQuality, prescription.IntentOverride!.WorkIntent);
        Assert.Equal(TargetIntensity.CaloriesPerHour(650), prescription.IntentOverride.TargetIntensity);
        Assert.Equal(RestTarget.Fixed(60), prescription.Partition!.RestBetweenRepeats);
        Assert.Collection(prescription.Partition.RepeatDetails,
            repeat =>
            {
                Assert.Equal(1, repeat.Sequence);
                Assert.Equal(WorkTarget.ForRepsPerSide(5), repeat.WorkTarget);
                Assert.Null(repeat.RestAfterRepeat);
            },
            repeat =>
            {
                Assert.Equal(2, repeat.Sequence);
                Assert.Equal(20m, repeat.LoadTarget?.Value);
                Assert.Equal(TargetIntensity.CaloriesPerHour(600), repeat.TargetIntensity);
                Assert.Equal(RestTarget.None(), repeat.RestAfterRepeat);
                Assert.Equal("Keep technique", repeat.Notes);
            });
    }

    [Fact]
    public void PreservesProgressiveLoadsAsOrderedUnscheduledStepsAndReportsSelfPacedLimitation()
    {
        var exercise = Exercise.NewBuiltIn("Squat", "Squat");
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        int[] loads = [20, 40, 60, 70, 80];
        var steps = loads.Select(load => CreateStep(exercise, 1) with
        {
            Load = Load(load),
            Cadence = WorkoutCadenceImportDraft.Create(null, true)
        }).ToArray();

        var block = factory.CreateFromDraftRows([Row(steps)], User.Admin());

        var segment = Assert.Single(block.Segments);
        Assert.Null(segment.IntervalPrescription);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, segment.Steps.Select(step => step.Sequence));
        Assert.Equal(loads.Select(load => (decimal?)load), segment.Steps.Select(step => step.Prescription!.LoadTarget!.Value));
        Assert.All(segment.Steps, step =>
        {
            Assert.Null(step.Prescription!.Partition);
            Assert.Null(step.Prescription.RestAfterStep);
        });
        Assert.Contains("cannot store explicit self-paced intent", Assert.Single(factory.Warnings).Message);
    }

    [Fact]
    public async Task IntervalCadencePreventsMaterializationBeforeExerciseConfiguration()
    {
        var exercise = Exercise.NewBuiltIn("Back Squat", "Squat");
        var step = CreateStep(exercise, 1) with
        {
            Work = new WorkoutWorkImportDraft { TargetType = WorkTargetType.Repetitions, Value = 1, SetCount = 16 },
            Cadence = WorkoutCadenceImportDraft.Create(50, false),
            Load = Load(90),
            Attributes = [Attribute(WorkoutImportAttributeType.Equipment, "Weightlifting Belt")]
        };
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());

        var result = await materializer.MaterializeAsync(
            new WorkoutImportDraft { Rows = [Row([step])] },
            User.Admin(),
            WorkoutImportTestCatalogs.Create([exercise]));

        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidSegment, Assert.Single(result.Issues).Code);
        Assert.Contains("unresolved fixed interval scheduling", Assert.Single(result.Issues).Message);
        Assert.Null(result.MaterializedWorkout);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RetainsIntrinsicTopExecutionWithoutMutatingTheExercise(bool hold)
    {
        var exercise = Exercise.NewBuiltIn("Paused Shoulder Press", "Press with a top pause");
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var category = MovementCategory.NewBuiltIn("Press", "Fixture", BaseMovementCategory.Resistance);
        var movement = Movement.NewBuiltIn("Shoulder Press", category.Id, "Fixture",
            WorkTargetType.Repetitions, MovementLaterality.Bilateral);
        var top = movement.AddExecutionPosition("Top", MovementPositionType.Intermediate, true, true);
        var execution = RepExecutionDetails.New(positionExecutions:
        [
            hold
                ? RepPositionExecutionDetails.New(top.Id, RepPositionExecutionIntent.IsometricHold, 5)
                : RepPositionExecutionDetails.New(top.Id, RepPositionExecutionIntent.Pause)
        ]);
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1), executionDetails: execution, movement: movement);
        database.Db.AddRange(category, movement, exercise);
        await database.Db.SaveChangesAsync();

        var draft = CreateStep(exercise, 8) with
        {
            Execution = hold
                ? WorkoutExecutionImportDraft.Create(new WorkoutHoldImportDraft
                {
                    Position = WorkoutPausePosition.Top,
                    DurationSeconds = 5,
                    Scope = WorkoutExecutionScope.Rep
                }, null)
                : WorkoutExecutionImportDraft.Create(null, new WorkoutPauseImportDraft { Position = WorkoutPausePosition.Top })
        };

        var step = Assert.Single(MaterializeRow(exercise, draft));
        Assert.Same(exercise, step.Exercise);
        var exerciseStep = Assert.Single(exercise.Steps);
        Assert.Equal(execution, exerciseStep.ExecutionDetails);
        Assert.Equal(hold ? 5 : (int?)null, Assert.Single(exerciseStep.ExecutionDetails.PositionExecutions).DurationSeconds);
    }

    [Fact]
    public void DistinguishesAnExplicitUnbrokenPartitionFromAnUnspecifiedPartition()
    {
        var exercise = Exercise.NewBuiltIn("Squat", "Squat");
        var draft = CreateStep(exercise, 8);
        var steps = MaterializeRow(exercise, draft, draft with
        {
            Partition = new WorkoutWorkPartitionImportDraft { Strategy = WorkPartitionStrategy.Unbroken }
        });

        Assert.Null(steps[0].Prescription!.Partition);
        Assert.Equal(WorkPartitionStrategy.Unbroken, steps[1].Prescription!.Partition!.Strategy);
        Assert.Null(steps[1].Prescription!.Partition!.RestBetweenRepeats);
    }

    [Fact]
    public async Task UnsupportedPauseQuantityAndEquipmentRelationAreReportedWithoutCatalogMutation()
    {
        var exercise = Exercise.NewBuiltIn("Double Dumbbell Shoulder Press", "Two dumbbells");
        var step = CreateStep(exercise, 45) with
        {
            Load = Load(15),
            Execution = WorkoutExecutionImportDraft.Create(null, new WorkoutPauseImportDraft { Position = WorkoutPausePosition.Top }),
            Attributes =
            [
                Attribute(WorkoutImportAttributeType.Equipment, "Dumbbell"),
                Attribute(WorkoutImportAttributeType.EquipmentQuantity, "2"),
                Attribute(WorkoutImportAttributeType.Equipment, "Medicine Ball"),
                Attribute(WorkoutImportAttributeType.EquipmentRelation, "On"),
                Attribute(WorkoutImportAttributeType.Equipment, "Weightlifting Belt")
            ]
        };
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var originalSteps = exercise.Steps.ToArray();
        var equipment = new[] { "Dumbbell", "Medicine Ball", "Weightlifting Belt" }
            .Select(name => Equipment.NewBuiltIn(name, "Catalog equipment"))
            .ToArray();
        var catalogs = WorkoutImportTestCatalogs.Create([exercise], equipment);
        var result = await materializer.MaterializeAsync(
            new WorkoutImportDraft { Rows = [Row([step])] },
            User.Admin(),
            catalogs);

        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Contains("pause at Top", issue.Message);
        Assert.Contains("EquipmentQuantity = 2", issue.Message);
        Assert.Contains("Medicine Ball", issue.Message);
        Assert.Contains("EquipmentRelation = On", issue.Message);
        Assert.Contains("Weightlifting Belt", issue.Message);
        Assert.Equal(originalSteps, exercise.Steps);
        Assert.All(equipment, item => Assert.Same(item, catalogs.Equipment.GetRequiredById(item.Id)));
    }

    [Fact]
    public void ReportsUnmappedPerRepHoldAndBoxHeight()
    {
        var exercise = Exercise.NewBuiltIn("Dragon Squat", "Squat");
        var step = CreateStep(exercise, 5) with
        {
            Execution = WorkoutExecutionImportDraft.Create(
                new WorkoutHoldImportDraft { DurationSeconds = 5, Scope = WorkoutExecutionScope.Rep }, null),
            Attributes =
            [
                Attribute(WorkoutImportAttributeType.Equipment, "Plyometric Box"),
                Attribute(WorkoutImportAttributeType.EquipmentHeight, "61"),
                Attribute(WorkoutImportAttributeType.EquipmentUnit, "cm")
            ]
        };

        var issue = Assert.Throws<WorkoutImportMaterializationException>(() => MaterializeRow(exercise, step));
        Assert.Contains("5s hold (Rep scope)", issue.Message);
        Assert.Contains("EquipmentHeight = 61", issue.Message);
        Assert.Contains("EquipmentUnit = cm", issue.Message);
    }

    [Fact]
    public void OrdinaryAndExplicitSegmentsApplyTheSameStepOrderingAndPrescriptionMapping()
    {
        var exercise = Exercise.NewBuiltIn("Squat", "Squat");
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        WorkoutStepImportDraft[] steps =
        [
            CreateStep(exercise, 8) with { Order = 2, Load = Load(15) },
            CreateStep(exercise, 5) with { Order = 1, Load = Load(20) }
        ];
        var user = User.Admin();
        var ordinary = factory.CreateFromDraftRows([Row(steps), Row([CreateStep(exercise, 10)])], user);
        var explicitBlock = factory.CreateFromBlockDraft(new WorkoutBlockImportDraft
        {
            Name = "Training",
            Segments = [new() { Name = "Squats", WorkMode = WorkMode.FixedWork, Steps = steps }]
        }, user);

        Assert.Equal(new[] { 1, 2 }, ordinary.Segments.Select(segment => segment.Sequence));
        var ordinarySteps = ordinary.Segments.First().Steps;
        var explicitSteps = Assert.Single(explicitBlock.Segments).Steps;
        Assert.Equal(new[] { 1, 2 }, ordinarySteps.Select(step => step.Sequence));
        Assert.Equal(new[] { 5m, 8m }, ordinarySteps.Select(step => step.Prescription!.WorkTarget!.Value));
        Assert.Equal(
            ordinarySteps.Select(step => (step.Sequence, step.Prescription)),
            explicitSteps.Select(step => (step.Sequence, step.Prescription)));
    }

    [Fact]
    public void SeedExportAndReimportPreserveStructuredSplitRest()
    {
        var user = User.Admin();
        var exercise = Exercise.NewBuiltIn("Pull Up", "Pull-up");
        var catalogs = WorkoutImportTestCatalogs.Create([exercise]);
        var factory = new WorkoutImportBlockFactory(catalogs);
        var step = CreateStep(exercise, 25) with
        {
            Load = Load(0),
            Partition = new WorkoutWorkPartitionImportDraft
            {
                Strategy = WorkPartitionStrategy.SplitAnyhow,
                RestBetweenRepeats = new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = 120 }
            }
        };
        var materialized = factory.CreateFromDraftRows([Row([step])], user);
        var prescription = Assert.Single(Assert.Single(materialized.Segments).Steps).Prescription;
        var block = WorkoutBlock.NewBuiltIn("Pull ups", WorkoutBlockType.Custom);
        var segment = WorkoutBlockSegment.FixedWork(block.Id, "Pull ups", 1, WorkIntent.Normal);
        segment.AddStep(WorkoutBlockSegmentStep.NewExerciseStep(segment.Id, exercise, 1, prescription));
        block.AddSegment(segment);
        var workout = Workout.NewBuiltIn("Export", "Export fixture");
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        var json = JsonSerializer.Serialize(WorkoutSeedJsonDto.FromWorkout(workout));
        var exported = JsonSerializer.Deserialize<WorkoutSeedJsonDto>(json)!;
        var imported = Workout.NewBuiltIn("Reimport", "Reimport fixture");

        new WorkoutSeedRelationResolver().ApplyRelations(imported, exported, catalogs.Exercises,
            SeedExecutionOptions.Default with { IgnoreTopLevelIds = true }, user);

        var restored = Assert.Single(Assert.Single(Assert.Single(imported.Blocks).WorkoutBlock.Segments).Steps);
        Assert.Equal(RestTarget.AtLeast(120), restored.Prescription!.Partition!.RestBetweenRepeats);
        Assert.Equal(LoadTarget.ExternalLoad(0, LoadUnit.Kilogram), restored.Prescription.LoadTarget);
        Assert.Null(restored.Prescription.Notes);
    }

    private static IReadOnlyList<WorkoutBlockSegmentStep> MaterializeRow(
        Exercise exercise,
        params WorkoutStepImportDraft[] steps)
    {
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var block = factory.CreateFromDraftRows([Row(steps)], User.Admin());
        return Assert.Single(block.Segments).Steps.ToArray();
    }

    private static WorkoutImportRowDraft Row(IReadOnlyList<WorkoutStepImportDraft> steps) =>
        new() { SourceText = "Training row", SourceReference = "Sheet!A1", Steps = steps };

    private static WorkoutStepImportDraft CreateStep(Exercise exercise, int reps) =>
        new()
        {
            SourceText = exercise.Name,
            ExerciseName = exercise.Name,
            ExerciseId = exercise.Id,
            StepKind = WorkoutStepKind.Exercise,
            Work = new WorkoutWorkImportDraft { TargetType = WorkTargetType.Repetitions, Value = reps }
        };

    private static WorkoutImportAttributeAssignment Attribute(WorkoutImportAttributeType type, string value) =>
        new() { Type = type, Value = value };

    private static WorkoutLoadImportDraft Load(decimal kilograms) =>
        new() { Value = kilograms, Unit = LoadUnit.Kilogram };

    private static WorkoutRateImportDraft Rate(decimal caloriesPerHour) =>
        new() { Value = caloriesPerHour, Metric = WorkoutRateMetric.Calories, Period = WorkoutRatePeriod.Hour };
}
