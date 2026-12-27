using System.Text.Json;
using PRLab.Application.Models.DB.Seeding;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Time;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Load;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Prescription.Workout;
using PRLab.Domain.Model.Value.WorkoutValue;
using PRLab.Domain.Policies;
using PRLab.ImportExport.FromJson.Dtos.WorkoutJsons;
using PRLab.ImportExport.FromJson.Relations;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportIntervalTests
{
    [Fact]
    public void MaterializesBackSquatWithClockCadenceAndPreservedEquipment()
    {
        var squat = Exercise.NewBuiltIn("Back Squat", "Fixture");
        var barbell = Equipment.NewBuiltIn("Barbell", "Fixture");
        var rack = Equipment.NewBuiltIn("Squat Rack", "Fixture");
        var ball = Equipment.NewBuiltIn("Medicine Ball", "Fixture");
        var belt = Equipment.NewBuiltIn("Weightlifting Belt", "Fixture");
        EquipmentConfiguration[] catalogConfigurations =
            [EquipmentConfiguration.New(barbell.Id, 1), EquipmentConfiguration.New(rack.Id)];
        squat.AddStep(MovementId.New(), WorkTarget.ForReps(1), equipmentConfigurations: catalogConfigurations);
        var origin = new WorkoutSemanticOrigin(
            new WorkoutSemanticSource("on med ball | belt", "Feuille 2!D4", 9),
            new WorkoutExerciseSemanticTarget(squat.Id, "Feuille 2!D4", 0));
        var row = CreateRow(squat, 1, sets: 16, seconds: 50, load: 90) with { SourceReference = "Feuille 2!D4" };
        var original = row.Steps[0] with
        {
            SourceReference = row.SourceReference,
            SourceOffset = 9,
            Notes = "Stay upright",
            EquipmentConfigurations =
            [
                new(ball.Id, ball.Name, origin, Relation: WorkoutEquipmentRelation.On),
                new(belt.Id, belt.Name, origin)
            ]
        };
        row = row with { Steps = [original] };
        var resolved = WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [row] });
        var blockDraft = Assert.Single(resolved.Blocks);
        var segmentDraft = Assert.Single(blockDraft.Segments);
        Assert.Same(row, Assert.Single(resolved.Rows));
        Assert.True(blockDraft.IsFromRow(row));
        Assert.Equal(16, blockDraft.RepeatCount);
        Assert.Equal(50, segmentDraft.IntervalSeconds);
        Assert.Equal(IntervalScope.PerBlockRepeat, segmentDraft.IntervalScope);
        Assert.Equal(original with { Work = original.Work! with { SetCount = null }, Cadence = null },
            Assert.Single(segmentDraft.Steps));
        Assert.Same(resolved, WorkoutImportStructureResolver.Resolve(resolved));

        var user = User.Admin();
        var catalogs = WorkoutImportTestCatalogs.Create([squat], [barbell, rack, ball, belt]);
        var block = Assert.Single(WorkoutImportMaterializer.CreateWorkoutBlocks(
            resolved, user, new WorkoutImportBlockFactory(catalogs), default));
        var segment = Assert.Single(block.Segments);
        var step = Assert.Single(segment.Steps);
        var prescription = Assert.IsType<WorkoutStepPrescription>(step.Prescription);
        Assert.Equal(WorkoutBlockType.Custom, block.BlockType);
        Assert.Equal(16, block.BlockRepeatPrescription.RepeatCount);
        Assert.Null(block.BlockRepeatPrescription.RestBetweenRepeats);
        Assert.Equal(WorkMode.Intervals, segment.WorkMode);
        Assert.Equal(1, segment.Sequence);
        Assert.Equal(1, step.Sequence);
        Assert.Equal(TimeSpan.FromSeconds(50), segment.IntervalPrescription!.Duration);
        Assert.Equal(IntervalScope.PerBlockRepeat, segment.IntervalPrescription.Scope);
        Assert.True(segment.IntervalPrescription.StartsOnClock);
        Assert.Equal(WorkoutScoreType.Completed, segment.ScoreType);
        Assert.Null(segment.TimeConstraint);
        Assert.Null(segment.EstimatedSegmentDuration);
        Assert.Null(segment.RestAfterSegment);
        Assert.Equal(WorkTarget.ForReps(1), prescription.WorkTarget);
        Assert.Equal(16m, block.BlockRepeatPrescription.RepeatCount * prescription.WorkTarget!.Value);
        Assert.Equal(LoadTarget.ExternalLoad(90, LoadUnit.Kilogram), prescription.LoadTarget);
        Assert.Equal("Stay upright", step.Notes);
        Assert.Null(prescription.Partition);
        Assert.Null(prescription.RestAfterStep);
        Assert.Collection(prescription.EquipmentConfigurationOverrides,
            item =>
            {
                Assert.Equal(ball.Id, item.Configuration.EquipmentId);
                Assert.Equal(EquipmentUsage.On, item.Configuration.Usage);
            },
            item => Assert.Equal(belt.Id, item.Configuration.EquipmentId));
        Assert.Equal(catalogConfigurations, Assert.Single(squat.Steps).EquipmentConfigurations);
        var effective = ExerciseEquipmentResolver.Resolve(squat, prescription.EquipmentConfigurationOverrides);
        var effectiveConfigurations = Assert.Single(effective.Steps).Configurations;
        Assert.Contains(effectiveConfigurations, item => item.EquipmentId == ball.Id && item.Usage == EquipmentUsage.On);
        Assert.Contains(effectiveConfigurations, item => item.EquipmentId == belt.Id);
        Assert.Contains(effectiveConfigurations, item => item.EquipmentId == rack.Id);
        Assert.Contains(effectiveConfigurations, item => item.EquipmentId == barbell.Id && item.Quantity == 1);

        var workout = Workout.NewBuiltIn("Export", "Fixture");
        block.UpdateVisibility(VisibilityInfo.Public(), user);
        workout.AddBlock(WorkoutBlockAssignment.New(workout.Id, block, 1));
        var json = JsonSerializer.Serialize(WorkoutImportJsonDto.FromWorkout(workout, catalogs.Equipment));
        var restored = Workout.NewBuiltIn("Reimport", "Fixture");
        new WorkoutImportRelationResolver().ApplyRelations(
            restored, JsonSerializer.Deserialize<WorkoutImportJsonDto>(json)!, catalogs.Exercises,
            SeedExecutionOptions.Default with { IgnoreTopLevelIds = true }, user, catalogs.Equipment);
        var restoredBlock = Assert.Single(restored.Blocks).WorkoutBlock;
        Assert.Equal(block.BlockRepeatPrescription, restoredBlock.BlockRepeatPrescription);
        Assert.Equal(segment.IntervalPrescription, Assert.Single(restoredBlock.Segments).IntervalPrescription);
    }

    [Theory]
    [InlineData(1, 8, 160, null)]
    [InlineData(5, 3, 120, 100)]
    [InlineData(4, 8, 160, null)]
    public void ResolvesGenericIntervals(int sets, int reps, int seconds, int? load)
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var row = CreateRow(exercise, 1, sets, seconds, reps, load);
        var resolved = WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [row] });
        var block = Assert.Single(resolved.Blocks);
        var segment = Assert.Single(block.Segments);
        Assert.Equal(sets, block.RepeatCount);
        Assert.Equal(seconds, segment.IntervalSeconds);
        Assert.Equal(WorkMode.Intervals, segment.WorkMode);
        Assert.Equal(IntervalScope.PerBlockRepeat, segment.IntervalScope);
        var step = Assert.Single(segment.Steps);
        Assert.Equal(reps, step.Work!.Value);
        Assert.Equal((decimal?)load, step.Load?.Value);
    }

    [Fact]
    public void InterleavesOrdinaryAndConsecutiveIntervalRowsWithExistingBlocks()
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var explicitRow = CreateRow(exercise, 6) with
        {
            WorkWindows = [new(WorkMode.MaxWorkInTime, 2400, "AMRAP 40", "Sheet!D6")]
        };
        var explicitBlock = WorkoutBlockImportDraft.CreateFromWorkWindowRow(explicitRow);
        var draft = new WorkoutImportDraft
        {
            Rows =
            [
                CreateRow(exercise, 1), CreateRow(exercise, 2, 16, 50),
                CreateRow(exercise, 3), CreateRow(exercise, 4), CreateRow(exercise, 5, 5, 120),
                CreateRow(exercise, 7, 4, 160), explicitRow, CreateRow(exercise, 8)
            ],
            Blocks = [explicitBlock]
        };
        var resolved = WorkoutImportStructureResolver.Resolve(draft);
        Assert.Same(explicitBlock, resolved.Blocks[0]);
        var blocks = WorkoutImportMaterializer.CreateWorkoutBlocks(resolved, User.Admin(),
            new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise])), default);
        Assert.Equal(new[] { 1, 16, 1, 5, 4, 1, 1 }, blocks.Select(block => block.BlockRepeatPrescription.RepeatCount));
        Assert.Equal(new[] { 1, 1, 2, 1, 1, 1, 1 }, blocks.Select(block => block.Segments.Count));
        Assert.Equal(WorkMode.MaxWorkInTime, Assert.Single(blocks[5].Segments).WorkMode);
        Assert.Equal(TimeSpan.FromMinutes(40), Assert.Single(blocks[5].Segments).TimeConstraint!.Duration);
        var diagnostic = WorkoutImportDraftDiagnosticFormatter.Format(resolved);
        Assert.Contains("Every 50 s · Scope: PerBlockRepeat", diagnostic);
        Assert.DoesNotContain("Cadence placement: UNRESOLVED", diagnostic);
        Assert.DoesNotContain("Repeat strategy: UNRESOLVED", diagnostic);
    }

    [Fact]
    public void RefusesAmbiguousAssociationsBeforeMaterializingAnyInterval()
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var row = CreateRow(exercise, 1, 16, 50);
        var ambiguous = new WorkoutImportDraft { Rows = [row, row] };
        Assert.Empty(WorkoutImportStructureResolver.Resolve(ambiguous).Blocks);

        var resolved = WorkoutImportStructureResolver.Resolve(ambiguous with { Rows = [row] });
        ambiguous = resolved with { Rows = [row, row] };
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var issue = Assert.Throws<WorkoutImportMaterializationException>(
            () => WorkoutImportMaterializer.CreateWorkoutBlocks(ambiguous, User.Admin(), factory, default));
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidBlock, issue.Code);
        Assert.Contains("unambiguous block association", issue.Message);
    }

    [Fact]
    public void KeepsAnExistingBlockAssignedBySourceIdentity()
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var row = CreateRow(exercise, 1, 16, 50);
        var block = WorkoutBlockImportDraft.CreateFromRow(row, "Existing structure", []);
        var draft = new WorkoutImportDraft { Rows = [row], Blocks = [block] };

        Assert.Same(draft, WorkoutImportStructureResolver.Resolve(draft));
    }

    [Theory]
    [InlineData(null, 16, false, false, false, false)]
    [InlineData(0, 16, false, false, false, false)]
    [InlineData(-1, 16, false, false, false, false)]
    [InlineData(50, null, false, false, false, false)]
    [InlineData(50, 0, false, false, false, false)]
    [InlineData(50, 16, true, false, false, false)]
    [InlineData(50, 16, false, true, false, false)]
    [InlineData(50, 16, false, false, true, false)]
    [InlineData(50, 16, false, false, false, true)]
    public async Task ReportsUnresolvedIntervalRows(
        int? seconds, int? sets, bool selfPaced, bool partition, bool extraStep, bool rest)
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var row = CreateRow(exercise, 1, sets, seconds);
        var step = row.Steps[0] with
        {
            Cadence = new WorkoutCadenceImportDraft
            {
                IntervalSeconds = seconds,
                Type = selfPaced ? WorkoutCadenceType.FixedInterval | WorkoutCadenceType.SelfPaced : WorkoutCadenceType.FixedInterval
            },
            Partition = partition ? new WorkoutWorkPartitionImportDraft { Strategy = WorkPartitionStrategy.Repeated, RepeatCount = 16 } : null,
            Rest = rest ? new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = 15 } : null
        };
        row = row with { Steps = extraStep ? [step, step] : [step] };
        var resolved = WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [row] });
        Assert.Empty(resolved.Blocks);
        Assert.Same(row, Assert.Single(resolved.Rows));
        var result = await new DeterministicWorkoutImportDraftValidator().ValidateAsync([resolved], new WorkoutImportContext
        {
            UserId = User.Admin().Id,
            Profile = new WorkoutImportProfile { Name = "Fixture" },
            Catalogs = WorkoutImportTestCatalogs.Create([exercise])
        });
        var code = partition || extraStep || rest
            ? WorkoutImportValidationCodes.UnsupportedIntervalScheduling
            : WorkoutImportValidationCodes.InvalidIntervalScheduling;
        var issue = Assert.Single(result.Issues, issue => issue.Code == code);
        Assert.Equal(row.SourceReference, issue.Location!.SourceReference);
        if (rest)
        {
            Assert.Contains("rest", issue.Message);
        }
    }

    [Fact]
    public void KeepsUnscheduledSetsAndSelfPacedRowsInGeneralTraining()
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var row = CreateRow(exercise, 1, 4, reps: 8);
        var step = row.Steps[0] with
        {
            Work = row.Steps[0].Work! with { SetCount = null },
            Partition = new WorkoutWorkPartitionImportDraft { Strategy = WorkPartitionStrategy.Repeated, RepeatCount = 4 }
        };
        row = row with { Steps = [step, step with { Cadence = WorkoutCadenceImportDraft.Create(null, true) }] };
        var resolved = WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [row] });
        Assert.Empty(resolved.Blocks);
        Assert.Same(row, Assert.Single(resolved.Rows));
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var block = Assert.Single(WorkoutImportMaterializer.CreateWorkoutBlocks(resolved, User.Admin(), factory, default));
        Assert.Equal(1, block.BlockRepeatPrescription.RepeatCount);
        Assert.All(Assert.Single(block.Segments).Steps, item => Assert.Equal(4, item.Prescription!.Partition!.RepeatCount));
        Assert.Contains("self-paced", Assert.Single(factory.Warnings).Message);
    }

    [Theory]
    [InlineData(null, IntervalScope.PerBlockRepeat, null, null, "positive interval")]
    [InlineData(0, IntervalScope.PerBlockRepeat, null, null, "positive interval")]
    [InlineData(-1, IntervalScope.PerBlockRepeat, null, null, "positive interval")]
    [InlineData(50, null, null, null, "valid interval scope")]
    [InlineData(50, (IntervalScope)99, null, null, "valid interval scope")]
    [InlineData(50, IntervalScope.PerBlockRepeat, 60, null, "incompatible work window or time cap")]
    [InlineData(50, IntervalScope.PerBlockRepeat, null, 60, "incompatible work window or time cap")]
    public void RejectsInvalidResolvedScheduling(int? seconds, IntervalScope? scope, int? window, int? cap, string message)
    {
        var factory = new WorkoutImportSegmentFactory(new WorkoutImportStepFactory(WorkoutImportTestCatalogs.CreateEmpty(), []));
        var segment = new WorkoutSegmentImportDraft
        {
            Name = "Fixture", WorkMode = WorkMode.Intervals, IntervalSeconds = seconds,
            IntervalScope = scope, WorkWindowSeconds = window, TimeCapSeconds = cap
        };
        var issue = Assert.Throws<WorkoutImportMaterializationException>(
            () => factory.CreateSegmentFromDraft(WorkoutBlockId.New(), 1, segment));
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidSegment, issue.Code);
        Assert.Contains(message, issue.Message);
    }

    [Theory]
    [InlineData(IntervalScope.PerStep)]
    [InlineData(IntervalScope.PerSegment)]
    public void RejectsUnsupportedIntervalScopes(IntervalScope scope)
    {
        var factory = new WorkoutImportSegmentFactory(new WorkoutImportStepFactory(WorkoutImportTestCatalogs.CreateEmpty(), []));
        var segment = new WorkoutSegmentImportDraft
        {
            Name = "Fixture", WorkMode = WorkMode.Intervals, IntervalSeconds = 50, IntervalScope = scope
        };
        var issue = Assert.Throws<WorkoutImportMaterializationException>(
            () => factory.CreateSegmentFromDraft(WorkoutBlockId.New(), 1, segment));
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Equal($"{scope} interval materialization for segment 'Fixture' is not implemented.", issue.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PreservesExplicitScoreIntentRestAndIntensity(bool explicitIntensity)
    {
        var exercise = Exercise.NewBuiltIn("Fixture", "Fixture");
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var draft = WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [CreateRow(exercise, 1, 16, 50)] });
        var block = Assert.Single(draft.Blocks);
        var intensity = MeasurementTarget.CaloriesPerHour(650);
        var segment = Assert.Single(block.Segments) with
        {
            WorkIntent = WorkIntent.ForQuality,
            ScoreType = WorkoutScoreType.Quality,
            MeasurementTargets = explicitIntensity ? [intensity] : [],
            RestAfterSegmentSeconds = 15
        };
        block = block with { Intensity = IntensityLevel.Low, Segments = [segment] };
        var materialized = Assert.Single(factory.CreateFromBlockDraft(block, User.Admin()).Segments);
        Assert.Equal(WorkoutScoreType.Quality, materialized.ScoreType);
        Assert.Equal(WorkIntent.ForQuality, materialized.Intent.WorkIntent);
        Assert.Contains(MeasurementTarget.Qualitative(IntensityLevel.Low), materialized.Intent.MeasurementTargets); if (explicitIntensity) Assert.Contains(intensity, materialized.Intent.MeasurementTargets);
        Assert.Equal(RestTarget.Fixed(15), materialized.RestAfterSegment);

        Assert.Throws<WorkoutImportMaterializationException>(() => factory.CreateFromBlockDraft(
            block with { RepeatCount = 0 }, User.Admin()));
        Assert.Throws<WorkoutImportMaterializationException>(() => factory.CreateFromBlockDraft(
            block with { RestBetweenRepeatsSeconds = 15 }, User.Admin()));
    }

    private static WorkoutImportRowDraft CreateRow(
        Exercise exercise, int order, int? sets = null, int? seconds = null, int reps = 1, int? load = null) =>
        new()
        {
            SourceText = exercise.Name,
            SourceReference = $"Sheet!D{order}",
            Order = order,
            Steps =
            [
                new WorkoutStepImportDraft
                {
                    SourceText = exercise.Name,
                    ExerciseName = exercise.Name,
                    ExerciseId = exercise.Id,
                    StepKind = WorkoutStepKind.Exercise,
                    Work = new WorkoutWorkImportDraft { Value = reps, TargetType = WorkTargetType.Repetitions, SetCount = sets },
                    Load = load is { } kilograms ? new WorkoutLoadImportDraft { Value = kilograms, Unit = LoadUnit.Kilogram } : null,
                    Cadence = WorkoutCadenceImportDraft.Create(seconds, false)
                }
            ]
        };
}
