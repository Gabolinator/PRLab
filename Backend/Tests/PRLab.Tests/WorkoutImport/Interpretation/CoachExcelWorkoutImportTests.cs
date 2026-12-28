using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PRLab.Common.Utilities;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Movement;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Repetition;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Prescription.Intensity;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using PRLab.Domain.Utilities;
using PRLab.ImportExport.FromJson.Dtos;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;
using PRLab.Infrastructure.WorkoutImport.Profile;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Prescription.Rest;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Formatting.Formatters.PlainText;
using PRLab.Infrastructure.WorkoutImport.Materialization.Factories;

namespace PRLab.Tests.WorkoutImport.Interpretation;

public sealed class CoachExcelWorkoutImportTests
{
    [Fact]
    public async Task FingerprintsEachWorkoutInSourceOrderWithoutNotesOrCoordinates()
    {
        var logger = new PRLabLogger();
        logger.ToggleLogging(false);
        var profiles = new JsonWorkoutImportProfileProvider(Options.Create(new WorkoutImportOptions()), logger);
        var context = new WorkoutImportContext
        {
            UserId = UserId.New(),
            Profile = await profiles.GetAsync("crossfit-coach"),
            Catalogs = WorkoutImportTestCatalogs.CreateEmpty(),
            Exercises = [Reference("Back Squat", WorkTargetType.Repetitions)]
        };
        var interpreter = new CoachExcelWorkoutImportInterpreter(logger);
        var first = PrescriptionRow(2, "2026-11-28", "5 reps", "Felt easy");
        var second = PrescriptionRow(3, "2026-11-28", "7 reps", "Felt hard");
        var otherDate = PrescriptionRow(4, "2026-11-29", "5 reps", "No notes");

        var drafts = await interpreter.InterpretAsync(FingerprintSource(first, second, otherDate), context);
        var moved = await interpreter.InterpretAsync(FingerprintSource(
            PrescriptionRow(12, "2026-11-28", " 5 reps ", "New result"),
            PrescriptionRow(13, "2026-11-28", "7 reps", "New result"),
            otherDate), context);
        var changed = await interpreter.InterpretAsync(FingerprintSource(
            first, PrescriptionRow(3, "2026-11-28", "8 reps", "Felt hard"), otherDate), context);
        var reordered = await interpreter.InterpretAsync(FingerprintSource(second, first, otherDate), context);

        Assert.Equal(new[] { "2026-11-28", "2026-11-29" }, drafts.Select(draft => draft.SourceItemIdentifier));
        Assert.Equal(new DateOnly?[] { new(2026, 11, 28), new(2026, 11, 29) }, drafts.Select(draft => draft.SourceItemDate));
        Assert.Equal(ContentFingerprintCalculator.Calculate("10:back squat6:5 reps10:back squat6:7 reps"), drafts[0].ContentFingerprint);
        Assert.Equal(ContentFingerprintCalculator.Calculate("10:back squat6:5 reps"), drafts[1].ContentFingerprint);
        Assert.Equal(drafts.Select(draft => draft.ContentFingerprint), moved.Select(draft => draft.ContentFingerprint));
        Assert.NotEqual(drafts[0].ContentFingerprint, changed[0].ContentFingerprint);
        Assert.NotEqual(drafts[0].ContentFingerprint, reordered[0].ContentFingerprint);
        Assert.Equal(drafts[1].ContentFingerprint, changed[1].ContentFingerprint);
    }

    [Fact]
    public async Task ImportsStickWithoutCatalogEquipmentAndLeavesNotesUnconsumed()
    {
        const string exercise = "Lying On Belly On Floor Snatch Grip Overhead Hold";
        const string notes = "could not do it unbroken. had to stop at 90s take a few sec pause then continue";
        var draft = await ImportAsync(exercise, "stick | 1x120s", notes, [Reference(exercise, WorkTargetType.DurationSeconds)]);
        var row = Assert.Single(draft.Rows);
        var items = Assert.Single(row.ExerciseInterpretations).SemanticItems;

        Assert.Equal("Stick", Assert.Single(items.OfType<WorkoutEquipmentSemantic>()).Name);
        Assert.Equal(120m, Assert.Single(items.OfType<WorkoutWorkSemantic>()).Value);
        Assert.Contains(row.UnconsumedText, fragment => fragment.Text == notes);
    }

    [Fact]
    public async Task PreservesBackSquatCadenceAlongsideSetupEquipment()
    {
        var squat = Reference("Back Squat", WorkTargetType.Repetitions) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
        var draft = await ImportAsync("back squat", "on medball | belt | 16x1x90 0:50", null, [squat]);
        var row = Assert.Single(draft.Rows);
        var equipment = Assert.Single(row.ExerciseInterpretations).SemanticItems.OfType<WorkoutEquipmentSemantic>();

        Assert.Contains(equipment, item => item is { Name: "Medicine Ball", Relation: WorkoutEquipmentRelation.On });
        Assert.Contains(equipment, item => item.Name == "Weightlifting Belt");
        var step = Assert.Single(row.Prescriptions).Step;
        Assert.Equal(new WorkoutWorkImportDraft { Value = 1, SetCount = 16, TargetType = WorkTargetType.Repetitions }, step.Work);
        Assert.Equal(new WorkoutLoadImportDraft { Value = 90, Unit = LoadUnit.Kilogram }, step.Load);
        Assert.Equal(new WorkoutCadenceImportDraft { Type = WorkoutCadenceType.FixedInterval, IntervalSeconds = 50 }, step.Cadence);
        Assert.Null(step.Execution);
        Assert.Empty(step.MeasurementTargets);
        Assert.Null(step.Rest);
        var resolved = Assert.Single(row.Steps);
        Assert.Contains(resolved.EquipmentConfigurations, item => item is
            { Name: "Medicine Ball", Relation: WorkoutEquipmentRelation.On });
        Assert.Contains(resolved.EquipmentConfigurations, item => item is { Name: "Weightlifting Belt" });
    }

    [Theory]
    [InlineData("4x8 2:40", 4, 8, "2:40")]
    [InlineData("3x10 3:20", 3, 10, "3:20")]
    public async Task LeavesTimingAfterCompactRepetitionPairsUnconsumed(string details, int sets, int reps, string clock)
    {
        var reference = Reference("Strict Toes To Bar", WorkTargetType.Repetitions);
        var draft = await ImportAsync("strict toes to bar", details, null, [reference]);
        var row = Assert.Single(draft.Rows);
        var prescription = Assert.Single(row.Prescriptions, candidate => candidate.Step.Work is not null);
        Assert.Equal(sets, prescription.Step.Work!.SetCount);
        Assert.Equal(reps, prescription.Step.Work.Value);
        Assert.Null(Assert.Single(row.Steps).Cadence);
        Assert.Contains(row.UnconsumedText, fragment => fragment.Text.Contains(clock, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ImportsSpeedSquatCuesAndPreservesTheOrderedLoadSeries()
    {
        const string details = "amrap40' | max speed up | paused | oly shoes | on med ball | 1x20-40-60-70-80 eigene zeit";
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Back Squat", null);
        var movement = Assert.Single(exercise.Steps).Movement!;
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        movement.SetDefaultPausePosition(bottom.Id);
        var reference = Reference(exercise.Name, WorkTargetType.Repetitions) with
        {
            Id = exercise.Id,
            AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad]
        };
        var draft = await ImportAsync("speed squat", details, null, [reference]);
        var row = Assert.Single(draft.Rows);
        var items = Assert.Single(row.ExerciseInterpretations).SemanticItems;

        var dynamicCues = items.OfType<WorkoutDynamicExecutionSemantic>().ToArray();
        Assert.Equal(new[] { "speed", "max speed up" }, dynamicCues.Select(cue => cue.Origin.Source.Text));
        Assert.All(dynamicCues, cue =>
        {
            Assert.Equal(WorkoutExecutionPhase.Concentric, cue.Phase);
            Assert.Equal(RepPhaseExecutionIntent.Explosive, cue.Intent);
        });
        var pause = Assert.Single(items.OfType<WorkoutStationaryExecutionSemantic>());
        Assert.Equal("Default", pause.Position);
        Assert.Equal(1, pause.DurationSeconds);
        Assert.Single(items.OfType<WorkoutSelfPacedSemantic>());
        Assert.Contains(items.OfType<WorkoutEquipmentSemantic>(), item => item.Name == "Weightlifting Shoes");
        Assert.Contains(items.OfType<WorkoutEquipmentSemantic>(), item =>
            item is { Name: "Medicine Ball", Relation: WorkoutEquipmentRelation.On });
        var prescriptions = row.Prescriptions.Select(prescription => prescription.Step).ToList();
        var series = prescriptions.Where(step => step.Load is not null).ToList();
        var blockSteps = Assert.Single(Assert.Single(draft.Blocks).Segments).Steps;
        decimal?[] expectedLoads = [20, 40, 60, 70, 80];
        Assert.Equal(expectedLoads, series.Select(step => step.Load?.Value));
        Assert.Equal(expectedLoads, blockSteps.Select(step => step.Load?.Value));
        Assert.All(series, step => Assert.True(step.Work is { SetCount: 1, Value: 1 }));
        Assert.All(blockSteps, step =>
        {
            Assert.Contains(pause, step.Execution!.Cues);
            Assert.Single(step.Execution.Cues.OfType<WorkoutDynamicExecutionSemantic>());
            var execution = Assert.Single(WorkoutImportExecutionMapper.Resolve(
                step, exercise, WorkoutImportTestCatalogs.Create([exercise])));
            Assert.Equal(RepPhaseExecutionIntent.Explosive, execution.ExecutionDetails.Concentric?.Intent);
            Assert.Equal(RepPositionExecutionDetails.New(bottom.Id, RepPositionExecutionIntent.Pause, 1),
                Assert.Single(execution.ExecutionDetails.PositionExecutions));
            Assert.Equal(WorkoutCadenceType.SelfPaced, step.Cadence?.Type);
            Assert.Null(step.Cadence?.IntervalSeconds);
            Assert.Contains(step.EquipmentConfigurations, item => item is
                { Name: "Medicine Ball", Relation: WorkoutEquipmentRelation.On });
            Assert.Contains(step.EquipmentConfigurations, item => item is { Name: "Weightlifting Shoes" });
        });
        Assert.DoesNotContain(row.UnconsumedText, fragment => fragment.Text.Contains("max speed up", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, 2, null, 2)]
    [InlineData(RepPhaseExecutionIntent.Controlled, null, null, null)]
    [InlineData(RepPhaseExecutionIntent.Controlled, 2, null, 2)]
    [InlineData(RepPhaseExecutionIntent.Controlled, 2, "4s", 4)]
    [InlineData(null, 0, null, 0)]
    public async Task MaterializesDynamicQualifierDurations(
        RepPhaseExecutionIntent? intent,
        int? profileDuration,
        string? explicitDuration,
        int? expectedDuration)
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Back Squat", null);
        var reference = Reference(exercise.Name, WorkTargetType.Repetitions) with { Id = exercise.Id };
        var execution = new WorkoutImportExecutionProfile
        {
            DynamicQualifiers = new Dictionary<string, WorkoutDynamicExecutionQualifier>
            {
                ["lower"] = new(WorkoutExecutionPhase.Eccentric, intent, profileDuration)
            }
        };
        var details = explicitDuration is null ? "5 reps | lower" : $"5 reps | lower {explicitDuration}";
        var draft = await ImportAsync("back squat", details, null, [reference], execution: execution);
        var step = Assert.Single(Assert.Single(draft.Rows).Steps);
        var cue = Assert.IsType<WorkoutDynamicExecutionSemantic>(Assert.Single(step.Execution!.Cues));
        Assert.Equal(intent, cue.Intent);
        Assert.Equal(expectedDuration, cue.DurationSeconds);
        Assert.Equal(explicitDuration is not null, cue.HasExplicitDuration);
        Assert.Equal(5m, step.Work?.Value);

        var result = Assert.Single(WorkoutImportExecutionMapper.Resolve(
            step, exercise, WorkoutImportTestCatalogs.Create([exercise])));
        Assert.Equal(RepPhaseExecutionDetails.New(intent, expectedDuration), result.ExecutionDetails.Eccentric);
    }

    [Theory]
    [InlineData("speed squat")]
    [InlineData("squat | max speed up")]
    [InlineData("speed squat | max speed up")]
    public async Task ProducesOneConcentricInstructionForEachEquivalentSquatCue(string source)
    {
        var reference = Reference("Back Squat", WorkTargetType.Repetitions);
        var draft = await ImportAsync(source, "5 reps", null, [reference]);
        var step = Assert.Single(Assert.Single(draft.Rows).Steps);
        Assert.Equal(reference.Id, step.ExerciseId);
        var cue = Assert.IsType<WorkoutDynamicExecutionSemantic>(Assert.Single(step.Execution!.Cues));
        Assert.Equal(WorkoutExecutionPhase.Concentric, cue.Phase);
        Assert.Equal(RepPhaseExecutionIntent.Explosive, cue.Intent);
    }

    [Theory]
    [InlineData(false, null)]
    [InlineData(true, null)]
    [InlineData(true, "Standing")]
    public async Task AssociatesHoldWithRepsPerSideAndPreservesExactSpans(bool separateColumns, string? namedPosition)
    {
        const string exerciseText = "self supported dragon squat elbow on box";
        var holdText = namedPosition is null ? "5s hold" : $"5s hold at {namedPosition}";
        var prescriptionText = $"5x each side {holdText}";
        var source = separateColumns ? exerciseText : $"{exerciseText} {prescriptionText}";
        var workSource = separateColumns ? prescriptionText : source;
        var dragon = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Dragon Squat", null);
        var movement = Assert.Single(dragon.Steps).Movement!;
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        var standing = movement.AddExecutionPosition("Standing", MovementPositionType.Start, true, true);
        movement.SetDefaultPausePosition(bottom.Id);
        var reference = Reference("Dragon Squat", WorkTargetType.Repetitions) with { Id = dragon.Id };
        var draft = await ImportAsync(source, separateColumns ? prescriptionText : null, null,
            [reference, Reference("Squat", WorkTargetType.Repetitions)]);
        var row = Assert.Single(draft.Rows);
        var items = Assert.Single(row.ExerciseInterpretations).SemanticItems;
        var work = Assert.Single(items.OfType<WorkoutWorkSemantic>());
        var hold = Assert.Single(items.OfType<WorkoutHoldSemantic>());

        Assert.Equal("5x each side", work.Origin.Source.Text);
        Assert.Equal(workSource.IndexOf("5x each side", StringComparison.Ordinal), work.Origin.Source.Offset);
        Assert.Equal(holdText, hold.Origin.Source.Text);
        Assert.Equal(workSource.IndexOf(holdText, StringComparison.Ordinal), hold.Origin.Source.Offset);
        Assert.Equal(work.Origin, hold.WorkOrigin);
        var step = Assert.Single(row.Prescriptions).Step;
        Assert.Equal(new WorkoutWorkImportDraft
        {
            Value = 5,
            TargetType = WorkTargetType.Repetitions,
            Scope = WorkTargetScope.PerSide
        }, step.Work);
        Assert.Equal(new WorkoutHoldImportDraft
        {
            DurationSeconds = 5,
            Scope = WorkoutExecutionScope.Rep,
            Origin = hold.Origin,
            NamedPosition = namedPosition,
            UseMovementDefault = namedPosition is null
        }, step.Execution?.Hold);
        var equipment = Assert.Single(items.OfType<WorkoutEquipmentSemantic>());
        Assert.Equal("Plyometric Box", equipment.Name);
        Assert.Equal("on box", equipment.Origin.Source.Text);
        Assert.DoesNotContain(row.UnconsumedText, fragment => fragment.Text.Trim().EndsWith("elbow", StringComparison.Ordinal));
        Assert.Equal(dragon.Id, Assert.Single(row.ExerciseInterpretations).Exercise.Id);
        var resolved = Assert.Single(row.Steps);
        var assistance = Assert.Single(resolved.AssistanceRequirements);
        Assert.Equal("self supported", assistance.Origin.Source.Text);
        Assert.Equal("elbow on box", assistance.ContactSource?.Text);
        Assert.Equal(source.IndexOf("elbow", StringComparison.Ordinal), assistance.ContactSource?.Offset);
        var box = ReadEquipmentCatalog().Single(item => item.Name == "Plyometric Box");
        var boxEntity = Equipment.NewBuiltInWithId(box.Id, box.Name, Description.New("Fixture"));
        var catalogs = WorkoutImportTestCatalogs.Create([dragon], [boxEntity]);
        var equipmentOverrides = WorkoutImportEquipmentMapper.Resolve(resolved, dragon, catalogs.Equipment);
        Assert.Equal(EquipmentUsage.On, Assert.Single(equipmentOverrides).Configuration.Usage);
        var overrides = WorkoutImportAssistanceMapper.Resolve(resolved, dragon, catalogs.Equipment, equipmentOverrides);
        var configuration = Assert.Single(Assert.Single(overrides).Configurations);
        Assert.Equal(AssistanceConfiguration.New(AssistanceMechanism.SelfSupport, AssistanceEffect.None, box.Id, "Elbow on box"), configuration);
        if (namedPosition is null)
        {
            var failure = Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportMaterializationException>(
                () => WorkoutImportExecutionMapper.Resolve(resolved, dragon, catalogs));
            Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidPrescription, failure.Code);
            Assert.Contains("has no valid default position for IsometricHold", failure.Message);
        }

        movement.SetDefaultExecutionPosition(RepPositionExecutionIntent.IsometricHold, bottom.Id);
        var block = new WorkoutImportBlockFactory(catalogs).CreateFromDraftRows([row], User.Admin());
        var prescription = Assert.Single(Assert.Single(block.Segments).Steps).Prescription!;
        Assert.Equal(5m, prescription.WorkTarget?.Value);
        Assert.Equal(WorkTargetScope.PerSide, prescription.WorkTarget?.Scope);
        Assert.Equal(configuration, Assert.Single(Assert.Single(prescription.AssistanceOverrides).Configurations));
        var position = Assert.Single(Assert.Single(prescription.ExecutionOverrides).ExecutionDetails.PositionExecutions);
        Assert.Equal(namedPosition is null ? bottom.Id : standing.Id, position.PositionId);
        Assert.Equal(RepPositionExecutionIntent.IsometricHold, position.Intent);
        Assert.Equal(5, position.DurationSeconds);
        var unspecified = resolved with
        {
            Execution = resolved.Execution! with
            {
                Hold = resolved.Execution.Hold! with { NamedPosition = null, UseMovementDefault = false }
            }
        };
        var unresolved = Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportMaterializationException>(
            () => WorkoutImportExecutionMapper.Resolve(unspecified, dragon, catalogs));
        Assert.Contains("does not specify a position for IsometricHold", unresolved.Message);
    }

    [Theory]
    [InlineData("16x0 each side", 16, WorkTargetScope.PerSide, new int[] { 0 })]
    [InlineData("12x0-5 each side", 12, WorkTargetScope.PerSide, new int[] { 0, 5 })]
    [InlineData("12x0-5", 12, WorkTargetScope.Total, new int[] { 0, 5 })]
    public async Task PreservesBoxStepUpEquipmentLoadSeriesAndWorkScope(
        string workText, int reps, WorkTargetScope scope, int[] loads)
    {
        const string exercise = "Deep Lateral Box Step Up";
        var details = $"61cm | 1db | {workText}, own time";
        var catalog = ReadEquipmentCatalog();
        var box = catalog.Single(equipment => equipment.Name == "Plyometric Box");
        var domainExercise = Exercise.NewBuiltIn(exercise, "Fixture");
        domainExercise.AddStep(MovementId.New(), WorkTarget.ForReps(1), equipmentConfigurations:
            [EquipmentConfiguration.New(box.Id, 1)]);
        var boxStep = Reference(exercise, WorkTargetType.Repetitions) with { Id = domainExercise.Id, EquipmentIds = [box.Id] };
        var draft = await ImportAsync(exercise, details, null, [boxStep], catalog);
        var row = Assert.Single(draft.Rows);
        var equipment = Assert.Single(row.ExerciseInterpretations).SemanticItems.OfType<WorkoutEquipmentSemantic>();

        var height = Assert.Single(equipment, item => item.HeightCentimeters.HasValue);
        Assert.Equal(box.Id, height.EquipmentId);
        Assert.Equal(61m, height.HeightCentimeters);
        Assert.Equal("61cm", height.Origin.Source.Text);
        Assert.Contains(equipment, item => item is { Name: "Dumbbell", Quantity: 1 });
        var workItems = Assert.Single(row.ExerciseInterpretations).SemanticItems.OfType<WorkoutWorkSemantic>().ToArray();
        Assert.Equal(loads.Length, workItems.Length);
        Assert.All(workItems, item =>
        {
            Assert.Equal(reps, item.Value);
            Assert.Equal(scope, item.Scope);
            Assert.Equal(workText, item.Origin.Source.Text);
        });
        Assert.DoesNotContain(row.UnconsumedText, fragment => fragment.Text.Contains("each side", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(row.Prescriptions, entry => entry.Step.Cadence?.Type == WorkoutCadenceType.SelfPaced);

        Assert.Equal(loads.Select(load => (decimal?)load), row.Steps.Select(step => step.Load?.Value));
        Assert.All(row.Steps, resolved =>
        {
            Assert.Equal(reps, resolved.Work!.Value);
            Assert.Equal(scope, resolved.Work.Scope);
            Assert.Equal(WorkoutCadenceType.SelfPaced, resolved.Cadence?.Type);
            Assert.Contains(resolved.EquipmentConfigurations, item => item is { Name: "Dumbbell", Quantity: 1, Height: null });
            Assert.Contains(resolved.EquipmentConfigurations, item => item is { Name: "Plyometric Box", Height: 61, HeightUnit: EquipmentMeasurementUnit.Centimeters, Quantity: null });
        });
        var equipmentEntities = catalog.Select(reference => Equipment.NewBuiltInWithId(
            reference.Id, reference.Name, Description.New("Fixture"),
            supportedConfigurationTypes: reference.SupportedConfigurationTypes)).ToArray();
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([domainExercise], equipmentEntities));
        var materialized = Assert.Single(factory.CreateFromDraftRows([row], User.Admin()).Segments).Steps.OrderBy(step => step.Sequence).ToArray();
        Assert.Equal(loads.Select(load => (decimal?)load), materialized.Select(step => step.Prescription!.LoadTarget?.Value));
        Assert.All(materialized, step =>
        {
            var prescription = step.Prescription!;
            Assert.Equal(WorkTarget.New(reps, WorkTargetType.Repetitions, scope), prescription.WorkTarget);
            Assert.Null(prescription.SideExecution);
            Assert.Contains(prescription.EquipmentConfigurationOverrides,
                item => item.Configuration.EquipmentId == box.Id && item.Configuration.Measurement?.Value == 61
                    && item.Configuration.Quantity is null);
            Assert.Contains(prescription.EquipmentConfigurationOverrides,
                item => item.Configuration.EquipmentId == catalog.Single(reference => reference.Name == "Dumbbell").Id
                    && item.Configuration.Quantity == 1 && item.Configuration.Measurement is null);
        });
        Assert.Null(Assert.Single(Assert.Single(domainExercise.Steps).EquipmentConfigurations).Measurement);

        var withoutBox = await ImportAsync(exercise, "61cm", null, [boxStep with { EquipmentIds = [] }]);
        Assert.Contains(Assert.Single(withoutBox.Rows).UnconsumedText, fragment => fragment.Text == "61cm");
    }

    [Fact]
    public async Task ReusesIntrinsicDumbbellQuantityWhileReportingAnIndependentPause()
    {
        const string name = "Double Dumbbell Shoulder Press";
        var equipmentCatalog = ReadEquipmentCatalog();
        var dumbbell = equipmentCatalog.Single(item => item.Name == "Dumbbell");
        var exercise = Exercise.NewBuiltIn(name, "Fixture");
        exercise.AddStep(MovementId.New(), WorkTarget.ForReps(1), equipmentConfigurations:
            [EquipmentConfiguration.New(dumbbell.Id, 2, isQuantityFixed: true)]);
        var reference = Reference(name, WorkTargetType.Repetitions) with
        {
            Id = exercise.Id,
            EquipmentIds = [dumbbell.Id],
            AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad]
        };
        var draft = await ImportAsync("double dumbbell shoulder press", "paused top | 45x15 split anyhow", null, [reference], equipmentCatalog);
        var row = Assert.Single(draft.Rows);
        var step = Assert.Single(row.Steps);
        Assert.Contains(step.EquipmentConfigurations, item => item.Name == "Dumbbell" && item.Quantity == 2);
        var equipment = Equipment.NewBuiltInWithId(dumbbell.Id, dumbbell.Name, Description.New("Fixture"));
        var catalogs = WorkoutImportTestCatalogs.Create([exercise], [equipment]);
        Assert.Empty(WorkoutImportEquipmentMapper.Resolve(step, exercise, catalogs.Equipment));
        var factory = new WorkoutImportBlockFactory(catalogs);
        var failure = Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportMaterializationException>(
            () => factory.CreateFromDraftRows([row], User.Admin()));
        Assert.Equal(WorkoutImportMaterializationIssueCode.MovementNotFound, failure.Code);
        Assert.Contains("requires loaded movement positions", failure.Message);
        Assert.DoesNotContain("EquipmentQuantity", failure.Message);
    }

    [Fact]
    public async Task AddsDoubleDumbbellsToGenericBenchPressAndDeduplicatesGhdMentions()
    {
        var equipmentReferences = ReadEquipmentCatalog();
        var dumbbell = equipmentReferences.Single(item => item.Name == "Dumbbell");
        var ghd = equipmentReferences.Single(item => item.Name == "Glute Ham Developer");
        var benchPress = Exercise.NewBuiltIn("Bench Press", "Fixture");
        var backStretch = Exercise.NewBuiltIn("Back Stretch", "Fixture");
        var bench = Reference(benchPress.Name, WorkTargetType.Repetitions) with
        {
            Id = benchPress.Id,
            AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad]
        };
        var stretch = Reference(backStretch.Name, WorkTargetType.DurationSeconds) with { Id = backStretch.Id };
        var benchDraft = await ImportAsync("double dumbbell bench press", "50x17.5 split anyhow", null, [bench], equipmentReferences);
        var ghdDraft = await ImportAsync("ghd lean back stretch", "1x1' | ghd", null, [stretch], equipmentReferences);
        var catalogs = WorkoutImportTestCatalogs.Create([benchPress, backStretch],
        [
            Equipment.NewBuiltInWithId(dumbbell.Id, dumbbell.Name, Description.New("Fixture")),
            Equipment.NewBuiltInWithId(ghd.Id, ghd.Name, Description.New("Fixture"))
        ]);

        var benchEquipment = Assert.Single(WorkoutImportEquipmentMapper.Resolve(
            Assert.Single(Assert.Single(benchDraft.Rows).Steps), benchPress, catalogs.Equipment));
        Assert.Equal(dumbbell.Id, benchEquipment.Configuration.EquipmentId);
        Assert.Equal(2, benchEquipment.Configuration.Quantity);
        var ghdEquipment = Assert.Single(WorkoutImportEquipmentMapper.Resolve(
            Assert.Single(Assert.Single(ghdDraft.Rows).Steps), backStretch, catalogs.Equipment));
        Assert.Equal(ghd.Id, ghdEquipment.Configuration.EquipmentId);
    }

    [Fact]
    public async Task AssociatesHeightWithAnAdjacentEquipmentAliasInEitherOrder()
    {
        var catalog = ReadEquipmentCatalog();
        var box = catalog.Single(equipment => equipment.Name == "Plyometric Box");
        (string Text, int HeightOffset)[] examples = [("box 61cm", 4), ("61cm box", 0)];

        foreach (var example in examples)
        {
            var draft = await ImportAsync(string.Empty, example.Text, null, [], catalog);
            var row = Assert.Single(draft.Rows);
            var height = Assert.Single(row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>(), item => item.HeightCentimeters.HasValue);
            Assert.Equal(box.Id, height.EquipmentId);
            Assert.Equal(61m, height.HeightCentimeters);
            Assert.Equal("61cm", height.Origin.Source.Text);
            Assert.Equal(example.HeightOffset, height.Origin.Source.Offset);
            Assert.Empty(row.UnconsumedText);
        }
    }

    [Fact]
    public async Task LeavesHeightUnconsumedWhenEquipmentDoesNotSupportIt()
    {
        const string name = "Rope Jumps";
        var catalog = ReadEquipmentCatalog();
        var rope = catalog.Single(equipment => equipment.Name == "Jump Rope");
        var exercise = Reference(name, WorkTargetType.Repetitions) with { EquipmentIds = [rope.Id] };
        var draft = await ImportAsync(name, "20cm", null, [exercise], catalog);
        var row = Assert.Single(draft.Rows);

        Assert.Empty(Assert.Single(row.ExerciseInterpretations).SemanticItems.OfType<WorkoutEquipmentSemantic>());
        Assert.Contains(row.UnconsumedText, fragment => fragment.Text == "20cm");
        Assert.Empty(draft.Warnings);
    }

    [Fact]
    public async Task WarnsOnAmbiguousHeightAndUsesAnExplicitNameToDisambiguate()
    {
        const string name = "Platform Step";
        var platform = EquipmentReference("Adjustable Platform") with
        {
            SupportedConfigurationTypes = [EquipmentConfigurationType.Height]
        };
        var bench = EquipmentReference("Adjustable Bench", "bench") with
        {
            SupportedConfigurationTypes = [EquipmentConfigurationType.Height, EquipmentConfigurationType.Angle]
        };
        var exercise = Reference(name, WorkTargetType.Repetitions) with { EquipmentIds = [platform.Id, bench.Id] };
        var ambiguous = await ImportAsync(name, "61cm", null, [exercise], [platform, bench]);
        var ambiguousRow = Assert.Single(ambiguous.Rows);

        Assert.Contains(ambiguousRow.UnconsumedText, fragment => fragment.Text == "61cm");
        Assert.Empty(Assert.Single(ambiguousRow.ExerciseInterpretations).SemanticItems.OfType<WorkoutEquipmentSemantic>());
        var warning = Assert.Single(ambiguous.Warnings);
        Assert.Contains("Ambiguous equipment height '61cm'", warning.Message);
        Assert.Contains(platform.Name, warning.Message);
        Assert.Contains(bench.Name, warning.Message);

        var explicitDraft = await ImportAsync($"{name} bench 61cm", null, null, [exercise], [platform, bench]);
        var explicitExercise = Assert.Single(Assert.Single(explicitDraft.Rows).ExerciseInterpretations);
        var height = Assert.Single(explicitExercise.SemanticItems.OfType<WorkoutEquipmentSemantic>(), item => item.HeightCentimeters.HasValue);
        Assert.Equal(bench.Id, height.EquipmentId);
        Assert.Equal(61m, height.HeightCentimeters);
        Assert.Empty(explicitDraft.Warnings);
    }

    [Fact]
    public async Task ComposesMetconHeadingAndKeepsAmrapWorkAndPace()
    {
        const string details = "amrap40' 30*calc2bike (650 cal/h) + 20*calskierg (600 cal/h)";
        const string notes = "note avg hr, total rounds and time per exercise in last round";
        var equipment = ReadEquipmentCatalog()
            .Where(item => item.Name is "C2 Bike" or "Ski Erg")
            .Select(item => Equipment.NewBuiltInWithId(item.Id, item.Name, Description.New("Fixture")))
            .ToArray();
        var bikeExercise = CreateErgExercise(equipment.Single(item => item.Name == "C2 Bike"));
        var skiExercise = CreateErgExercise(equipment.Single(item => item.Name == "Ski Erg"));
        var draft = await ImportAsync("low intensity metcon", details, notes,
            [
                Reference("C2 Bike", WorkTargetType.Calories) with { Id = bikeExercise.Id },
                Reference("SkiErg", WorkTargetType.Calories) with { Id = skiExercise.Id }
            ]);
        var block = Assert.Single(draft.Blocks);
        var segment = Assert.Single(block.Segments);

        Assert.Equal(WorkoutBlockType.Metcon, block.BlockType);
        Assert.Equal(IntensityLevel.Low, block.Intensity);
        Assert.Equal(2400, segment.WorkWindowSeconds);
        Assert.Equal(new decimal?[] { 30, 20 }, segment.Steps.Select(step => step.Work?.Value));
        Assert.Equal(new decimal?[] { 650, 600 }, segment.Steps.Select(step => step.MeasurementTargets.Single().Value));
        Assert.Equal(
            new[] { MeasurementTarget.CaloriesPerHour(650), MeasurementTarget.CaloriesPerHour(600) },
            segment.Steps.Select(step => step.MeasurementTargets.Single()));
        Assert.All(segment.Steps, step =>
        {
            Assert.Equal(WorkTargetType.Calories, step.Work?.TargetType);
            Assert.True(step.MeasurementTargets.Single().Type == MeasurementType.CaloriesPerHour);
        });
        var bike = draft.Rows.Single().ExerciseInterpretations.First();
        var bikeEquipment = Assert.Single(bike.SemanticItems.OfType<WorkoutEquipmentSemantic>());
        Assert.Equal("C2 Bike", bikeEquipment.Name);
        Assert.NotNull(bikeEquipment.EquipmentId);
        Assert.Equal(WorkTargetType.Calories, bikeEquipment.WorkTargetHint);
        Assert.Equal("calc2bike", bikeEquipment.Origin.Source.Text);
        Assert.Empty(draft.Warnings);
        Assert.Contains(Assert.Single(draft.Rows).UnconsumedText, item => item.Text == notes);

        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([bikeExercise, skiExercise], equipment));
        var materializedBlock = factory.CreateFromBlockDraft(block, User.Admin());
        var materializedSegment = Assert.Single(materializedBlock.Segments);

        Assert.Equal(WorkoutBlockType.Metcon, materializedBlock.BlockType);
        Assert.Equal(1, materializedBlock.BlockRepeatPrescription.RepeatCount);
        Assert.Equal(WorkMode.MaxWorkInTime, materializedSegment.WorkMode);
        Assert.Equal(TimeSpan.FromMinutes(40), materializedSegment.TimeConstraint?.Duration);
        Assert.Equal(WorkoutScoreType.CompletedRoundsAndExtraReps, materializedSegment.ScoreType);
        Assert.Equal(MeasurementTarget.Qualitative(IntensityLevel.Low), materializedSegment.Intent.MeasurementTargets.Single());
        var steps = materializedSegment.Steps.ToArray();
        Assert.Equal(new[] { 1, 2 }, steps.Select(step => step.Sequence));
        Assert.Equal(new[] { bikeExercise.Id, skiExercise.Id }, steps.Select(step => step.ExerciseId!.Value));
        Assert.Equal(new[] { WorkTarget.ForCalories(30), WorkTarget.ForCalories(20) },
            steps.Select(step => step.Prescription?.WorkTarget));
        Assert.Equal(new[] { MeasurementTarget.CaloriesPerHour(650), MeasurementTarget.CaloriesPerHour(600) },
            steps.Select(step => step.Prescription?.MeasurementOverrides.Single().Target));
        foreach (var (step, erg) in steps.Zip(new[] { bikeExercise, skiExercise }))
        {
            Assert.Same(erg, step.Exercise);
            Assert.Equal(equipment.Single(item => item.Name == erg.Name).Id,
                Assert.Single(Assert.Single(erg.Steps).EquipmentConfigurations).EquipmentId);
            Assert.Empty(step.Prescription!.EquipmentConfigurationOverrides);
        }
    }

    private static Exercise CreateErgExercise(Equipment equipment)
    {
        var exercise = Exercise.NewBuiltIn(equipment.Name, "Fixture");
        exercise.AddStep(MovementId.New(), WorkTarget.ForCalories(1),
            equipmentConfigurations: [EquipmentConfiguration.New(equipment.Id)]);
        return exercise;
    }

    [Theory]
    [InlineData("5rfq", 5, WorkIntent.ForQuality)]
    [InlineData("5 rfq", 5, WorkIntent.ForQuality)]
    [InlineData("5rfq of", 5, WorkIntent.ForQuality)]
    [InlineData("10rfq of", 10, WorkIntent.ForQuality)]
    [InlineData("5 rounds of", 5, WorkIntent.Normal)]
    public async Task RepeatsWholeCircuitWithIndependentWorkIntent(string prefix, int repeats, WorkIntent intent)
    {
        var first = Exercise.NewBuiltIn("Double Under", "Fixture");
        first.AddStep(MovementId.New(), WorkTarget.ForReps(1));
        var second = Exercise.NewBuiltIn("Air Squat", "Fixture");
        second.AddStep(MovementId.New(), WorkTarget.ForReps(1));
        var draft = await ImportAsync("metcon squat", $"{prefix} 20*du + 15*as (rest 4') (note total time)", null,
            [Reference(first.Name, WorkTargetType.Repetitions) with { Id = first.Id },
             Reference(second.Name, WorkTargetType.Repetitions) with { Id = second.Id }]);

        var block = Assert.Single(draft.Blocks);
        var segment = Assert.Single(block.Segments);
        Assert.Equal(repeats, block.RepeatCount);
        Assert.Equal(240, block.RestBetweenRepeatsSeconds);
        Assert.Equal(WorkMode.FixedWork, segment.WorkMode);
        Assert.Equal(intent, segment.WorkIntent);
        Assert.Equal(new decimal?[] { 20, 15 }, segment.Steps.Select(step => step.Work?.Value));
        Assert.All(segment.Steps, step => Assert.Null(step.Work?.SetCount));
        Assert.DoesNotContain(Assert.Single(draft.Rows).UnconsumedText, fragment => fragment.Text.Contains(prefix));
        Assert.Contains("note total time", draft.Description);

        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([first, second], []));
        var materialized = factory.CreateFromBlockDraft(block, User.Admin());
        Assert.Equal(repeats, materialized.BlockRepeatPrescription.RepeatCount);
        Assert.Equal(RestTarget.SecondsDuration(240), materialized.BlockRepeatPrescription.RestBetweenRepeats);
        Assert.Null(materialized.BlockRepeatPrescription.RestAfterBlock);
        var actual = Assert.Single(materialized.Segments);
        Assert.Equal(intent, actual.Intent.WorkIntent);
        Assert.Equal(2, actual.Steps.Count);
    }

    [Theory]
    [InlineData("grundlagenausdauer", "10rfq of 20*calab(50rpm) + 25*calskierg(650cal/h) + 5*mbbj (note avg hr, total time and time per exercise in the last round)", 10, 20, 25, 5)]
    [InlineData("metcon", "5rfq of 20*calc2bike + 50*du (note times in last round)", 5, 20, 50, null)]
    [InlineData("grundlagenausdauer", "5rfq of 60*calrow + 50*calskierg + 10*lbob (note avg hr, total time and time per exercise in the last round)", 5, 60, 50, 10)]
    [InlineData("metcon squat", "5 rounds of 15*calc2bike + 15*as(mb) + 14*altbsu51cm (rest 4')", 5, 15, 15, 14)]
    public async Task InterpretsDecemberWorkbookCircuits(string heading, string details, int repeats, int first, int second, int? third)
    {
        var draft = await ImportAsync(heading, details, null,
            [Reference("Assault Bike", WorkTargetType.Calories), Reference("SkiErg", WorkTargetType.Calories),
             Reference("C2 Bike", WorkTargetType.Calories), Reference("Row", WorkTargetType.Calories),
             Reference("Burpee Broad Jump", WorkTargetType.Repetitions), Reference("Double Under", WorkTargetType.Repetitions),
             Reference("Lateral Burpee Over Barbell", WorkTargetType.Repetitions), Reference("Air Squat", WorkTargetType.Repetitions),
             Reference("Alternating Box Step Up", WorkTargetType.Repetitions), Reference("Back Squat", WorkTargetType.Repetitions)]);

        var block = Assert.Single(draft.Blocks);
        var segment = Assert.Single(block.Segments);
        Assert.Equal(repeats, block.RepeatCount);
        Assert.Equal(third.HasValue ? new decimal?[] { first, second, third } : [first, second], segment.Steps.Select(step => step.Work?.Value));
        Assert.DoesNotContain(segment.Steps, step => step.ExerciseName == "Back Squat");
        Assert.All(segment.Steps, step => Assert.Equal(WorkoutStepKind.Exercise, step.StepKind));
        if (heading == "metcon squat")
        {
            Assert.Equal(WorkIntent.Normal, segment.WorkIntent);
            Assert.Equal(240, block.RestBetweenRepeatsSeconds);
            Assert.DoesNotContain(draft.Warnings, warning => warning.Message.Contains("rest scope is ambiguous"));
            Assert.DoesNotContain(draft.Rows.Single().UnconsumedText, fragment => fragment.Text.Contains("rest 4'"));
        }
        else
        {
            Assert.Equal(WorkIntent.ForQuality, segment.WorkIntent);
            if (details.Contains("50rpm"))
            {
                Assert.Equal(MeasurementTarget.New(MeasurementType.CyclingCadence, 50), segment.Steps[0].MeasurementTargets.Single());
                Assert.Equal(650, segment.Steps[1].MeasurementTargets.Single().Value);
                Assert.DoesNotContain(segment.Steps[1].MeasurementTargets, target => target.Type == MeasurementType.CyclingCadence);
                Assert.DoesNotContain(draft.Rows.Single().UnconsumedText, fragment => fragment.Text.Contains("50rpm"));
            }
        }
    }

    [Theory]
    [InlineData("50rpm")]
    [InlineData("50 rpm")]
    [InlineData("(50rpm)")]
    [InlineData("(50 rpm)")]
    public async Task MaterializesNumericCadenceAlongsideCaloriesAndCircuitRest(string cadence)
    {
        var equipment = ReadEquipmentCatalog().Single(item => item.Name == "Assault Bike");
        var bikeEquipment = Equipment.NewBuiltInWithId(equipment.Id, equipment.Name, Description.New("Fixture"));
        var bike = CreateErgExercise(bikeEquipment);
        var draft = await ImportAsync("metcon", $"3rfq of 20*calab {cadence} (rest 2')", null,
            [Reference(bike.Name, WorkTargetType.Calories) with { Id = bike.Id }]);
        var materialized = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([bike], [bikeEquipment]))
            .CreateFromBlockDraft(Assert.Single(draft.Blocks), User.Admin());
        Assert.Equal(3, materialized.BlockRepeatPrescription.RepeatCount);
        Assert.Equal(RestTarget.SecondsDuration(120), materialized.BlockRepeatPrescription.RestBetweenRepeats);
        Assert.Null(materialized.BlockRepeatPrescription.RestAfterBlock);
        var segment = Assert.Single(materialized.Segments);
        Assert.Equal(WorkIntent.ForQuality, segment.Intent.WorkIntent);
        var step = Assert.Single(segment.Steps);
        Assert.Equal(WorkTarget.ForCalories(20), step.Prescription!.WorkTarget);
        Assert.Equal(MeasurementTarget.New(MeasurementType.CyclingCadence, 50), step.Prescription.MeasurementOverrides.Single().Target);
        Assert.Null(step.Prescription.RestAfterStep);
        Assert.Empty(draft.Warnings);
        var workout = Workout.NewBuiltIn("Cadence circuit", "Fixture");
        workout.AddBlock(PRLab.Domain.Model.Join.WorkoutBlockAssignment.New(workout.Id, materialized, 1));
        var formatted = new PlainTextWorkoutFormatter().FormatWorkout(workout);
        Assert.Contains("Target: 50 rpm", formatted);
        Assert.Contains("Rest between block repeats: 2 min", formatted);
        Assert.DoesNotContain("Rest after block", formatted);
    }

    [Theory]
    [InlineData("0rpm")]
    [InlineData("50spm")]
    public async Task UnsupportedCadenceRemainsVisibleForReview(string cadence)
    {
        var draft = await ImportAsync("metcon", $"5rfq of 20*calab ({cadence})", null,
            [Reference("Assault Bike", WorkTargetType.Calories)]);
        Assert.Empty(Assert.Single(Assert.Single(draft.Blocks).Segments).Steps.Single().MeasurementTargets);
        Assert.Contains(draft.Warnings, warning => warning.Message.Contains(cadence));
        Assert.Contains(draft.Rows.Single().UnconsumedText, fragment => fragment.Text.Contains(cadence));
    }

    [Fact]
    public async Task RecognizesSimultaneousMeasurementsAndConvertsSpeedUnits()
    {
        var draft = await ImportAsync("metcon",
            "5rfq of 20*calab(50rpm 200w 140-150bpm 18km/h) + 25*calskierg(600-650cal/h)", null,
            [Reference("Assault Bike", WorkTargetType.Calories), Reference("SkiErg", WorkTargetType.Calories)]);
        var steps = Assert.Single(Assert.Single(draft.Blocks).Segments).Steps;
        Assert.Equal(2, steps.Count);
        Assert.Equal(20, steps[0].Work!.Value);
        Assert.Contains(MeasurementTarget.New(MeasurementType.CyclingCadence, 50), steps[0].MeasurementTargets);
        Assert.Contains(MeasurementTarget.Watts(200), steps[0].MeasurementTargets);
        Assert.Contains(MeasurementTarget.HeartRateRange(140, 150), steps[0].MeasurementTargets);
        Assert.Contains(MeasurementTarget.New(MeasurementType.Speed, 5), steps[0].MeasurementTargets);
        Assert.Equal(MeasurementTarget.CaloriesPerHourRange(600, 650), Assert.Single(steps[1].MeasurementTargets));
    }

    [Fact]
    public async Task CircuitRestWithoutTrailingRoundScopeRemainsAmbiguous()
    {
        var draft = await ImportAsync("metcon", "5rfq of 20*calab (rest 4') + 50*du", null,
            [Reference("Assault Bike", WorkTargetType.Calories), Reference("Double Under", WorkTargetType.Repetitions)]);
        Assert.Null(Assert.Single(draft.Blocks).RestBetweenRepeatsSeconds);
        Assert.Contains(draft.Warnings, warning => warning.Message.Contains("rest scope is ambiguous"));
        Assert.Equal(2, Assert.Single(draft.Blocks.Single().Segments).Steps.Count);
    }

    [Fact]
    public async Task StandaloneHeadingSeparatesAdjacentTrainingRowsThroughMaterialization()
    {
        var logger = new PRLabLogger();
        logger.ToggleLogging(false);
        var profile = await new JsonWorkoutImportProfileProvider(Options.Create(new WorkoutImportOptions()), logger)
            .GetAsync("crossfit-coach");
        var squat = Exercise.NewBuiltIn("Back Squat", "Fixture");
        squat.AddStep(MovementId.New(), WorkTarget.ForReps(1));
        var doubleUnder = Exercise.NewBuiltIn("Double Under", "Fixture");
        doubleUnder.AddStep(MovementId.New(), WorkTarget.ForReps(1));
        var catalogs = WorkoutImportTestCatalogs.Create([squat, doubleUnder], []);
        var context = new WorkoutImportContext
        {
            Profile = profile,
            UserId = UserId.New(),
            Catalogs = catalogs,
            Exercises = [Reference(squat.Name, WorkTargetType.Repetitions) with { Id = squat.Id },
                Reference(doubleUnder.Name, WorkTargetType.Repetitions) with { Id = doubleUnder.Id }]
        };
        var circuit = PrescriptionRow(3, "2026-12-24", "20*du", "") with
        {
            Cells = [Cell(0, "2026-12-24"), Cell(2, "metcon squat"), Cell(3, "20*du")]
        };
        var draft = Assert.Single(await new CoachExcelWorkoutImportInterpreter(logger).InterpretAsync(
            FingerprintSource(PrescriptionRow(2, "2026-12-24", "5 reps", ""), circuit,
                PrescriptionRow(4, "2026-12-24", "7 reps", "")), context));

        var blocks = WorkoutImportMaterializer.CreateWorkoutBlocks(draft, User.Admin(), new WorkoutImportBlockFactory(catalogs), default);
        Assert.Equal(new[] { WorkoutBlockType.Custom, WorkoutBlockType.Metcon, WorkoutBlockType.Custom }, blocks.Select(block => block.BlockType));
        Assert.Equal(new[] { squat.Id, doubleUnder.Id, squat.Id }, blocks.Select(block => Assert.Single(Assert.Single(block.Segments).Steps).ExerciseId!.Value));
        Assert.Equal(1, blocks[1].BlockRepeatPrescription.RepeatCount);
    }

    [Fact]
    public async Task ResolvesDomainEquipmentNamesAndQuantitiesWithoutAnExercise()
    {
        var equipment = ReadEquipmentCatalog();
        (string Text, string Name, int? Quantity)[] cases =
        [
            ("DB", "Dumbbell", null),
            ("db", "Dumbbell", null),
            ("Dumb Bell", "Dumbbell", null),
            ("Dumbbell", "Dumbbell", null),
            ("KB", "Kettlebell", null),
            ("MED BALL", "Medicine Ball", null),
            ("Medball", "Medicine Ball", null),
            ("BikeErg", "C2 Bike", null),
            ("Bike Erg", "C2 Bike", null),
            ("SkiErg", "Ski Erg", null),
            ("1db", "Dumbbell", 1),
            ("2 db", "Dumbbell", 2),
            ("1 kb", "Kettlebell", 1),
            ("on med ball", "Medicine Ball", null)
        ];

        foreach (var expected in cases)
        {
            var draft = await ImportAsync(string.Empty, $"setup: {expected.Text}", null, [], equipment);
            var row = Assert.Single(draft.Rows);
            var match = Assert.Single(row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>());
            Assert.Empty(row.ExerciseInterpretations);
            Assert.Equal(expected.Name, match.Name);
            Assert.Equal(equipment.Single(entry => entry.Name == expected.Name).Id, match.EquipmentId);
            Assert.Equal(expected.Quantity, match.Quantity);
            Assert.Equal(expected.Text, match.Origin.Source.Text);
            Assert.Equal(7, match.Origin.Source.Offset);
            Assert.Equal("column-3", match.Origin.Source.Reference);
            Assert.Equal(expected.Text.StartsWith("on ", StringComparison.Ordinal)
                ? WorkoutEquipmentRelation.On
                : (WorkoutEquipmentRelation?)null, match.Relation);
            Assert.DoesNotContain(row.UnconsumedText, fragment => fragment.Text.Contains(expected.Text, StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task RejectsShortAliasesInsideWordsAndPrefersTheLongestMatch()
    {
        var equipment = ReadEquipmentCatalog()
            .Append(EquipmentReference("Other Ball", "Ball"))
            .ToList();
        var draft = await ImportAsync(string.Empty, "webb addb DBZ pre_db 1dbx | medicine ball", null, [], equipment);
        var row = Assert.Single(draft.Rows);
        var match = Assert.Single(row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>());

        Assert.Equal("Medicine Ball", match.Name);
        Assert.Equal("medicine ball", match.Origin.Source.Text);
        Assert.Contains(row.UnconsumedText, fragment => fragment.Text.Contains("webb addb DBZ pre_db 1dbx", StringComparison.Ordinal));
    }

    [Fact]
    public async Task WarnsOnAmbiguousDomainAliasesAndGivesCanonicalNamesPriority()
    {
        var dumbbell = EquipmentReference("Dumbbell", "DB", "Medicine Ball");
        var other = EquipmentReference("Training Weight", "db");
        var medicineBall = EquipmentReference("Medicine Ball");
        var draft = await ImportAsync(string.Empty, "DB | Medicine Ball", null, [], [dumbbell, other, medicineBall]);
        var row = Assert.Single(draft.Rows);
        var match = Assert.Single(row.RowSemanticItems.OfType<WorkoutEquipmentSemantic>());

        Assert.Equal(medicineBall.Id, match.EquipmentId);
        Assert.Contains(row.UnconsumedText, fragment => fragment.SourceOffset == 0 &&
            fragment.Text.StartsWith("DB |", StringComparison.Ordinal));
        var warning = Assert.Single(draft.Warnings);
        Assert.Contains("Ambiguous equipment 'DB'", warning.Message);
        Assert.Contains("Dumbbell", warning.Message);
        Assert.Contains("Training Weight", warning.Message);
    }

    [Fact]
    public async Task PreservesTopPauseAndBothCadenceCuesInComposedSteps()
    {
        var squat = Reference("Back Squat", WorkTargetType.Repetitions) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
        var draft = await ImportAsync("back squat", "amrap40' | paused top | 16x1x90 0:50 | own time", null, [squat]);
        var row = Assert.Single(draft.Rows);
        var pause = Assert.Single(Assert.Single(row.ExerciseInterpretations).SemanticItems.OfType<WorkoutStationaryExecutionSemantic>());
        var step = Assert.Single(Assert.Single(Assert.Single(draft.Blocks).Segments).Steps);

        Assert.Equal("paused top", pause.Origin.Source.Text);
        Assert.Equal("Top", pause.Position);
        Assert.Equal(pause, Assert.Single(step.Execution!.Cues));
        Assert.Equal(WorkoutCadenceType.FixedInterval | WorkoutCadenceType.SelfPaced, step.Cadence?.Type);
        Assert.Equal(50, step.Cadence?.IntervalSeconds);
    }

    [Theory]
    [InlineData("paused back squat", "5 reps", "Default", 1)]
    [InlineData("back squat paused", "5 reps", "Default", 1)]
    [InlineData("back squat | paused", "5 reps", "Default", 1)]
    [InlineData("paused squat", "5 reps", "Default", 1)]
    [InlineData("squat | paused top", "5 reps", "Top", 1)]
    [InlineData("back squat", "5 reps | paused 3s", "Default", 3)]
    [InlineData("back squat", "5 reps | paused bottom", "Bottom", 1)]
    [InlineData("back squat", "5 reps | paused top 3s", "Top", 3)]
    public async Task RecognizesPauseWithoutCreatingAnotherWorkTarget(
        string exercise,
        string details,
        string selector,
        int duration)
    {
        var draft = await ImportAsync(exercise, details, null, [Reference("Back Squat", WorkTargetType.Repetitions)]);
        var row = Assert.Single(draft.Rows);
        var step = Assert.Single(row.Steps);
        var pause = Assert.IsType<WorkoutStationaryExecutionSemantic>(Assert.Single(step.Execution!.Cues));
        Assert.Equal(selector, pause.Position);
        Assert.Equal(duration, pause.DurationSeconds);
        Assert.Equal(duration == 3, pause.HasExplicitDuration);
        Assert.Equal(WorkTargetType.Repetitions, step.Work?.TargetType);
        Assert.Equal(5m, step.Work?.Value);
        Assert.DoesNotContain(row.UnconsumedText, item => item.Text.Contains("paused", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task UsesMappedPositionBeforeCanonicalNameAndPrioritizesExplicitDuration()
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Back Squat", null);
        var movement = Assert.Single(exercise.Steps).Movement!;
        var bottom = movement.AddExecutionPosition("Bottom", MovementPositionType.Intermediate, true, true);
        var standing = movement.AddExecutionPosition("Standing", MovementPositionType.End, true, false);
        movement.AddExecutionPosition("Top", MovementPositionType.Intermediate, true, true);
        movement.SetDefaultPausePosition(bottom.Id);
        var reference = Reference(exercise.Name, WorkTargetType.Repetitions) with { Id = exercise.Id };
        var catalogs = WorkoutImportTestCatalogs.Create([exercise]) with
        {
            ExecutionPositions = new Dictionary<(MovementId, string), MovementExecutionPositionId>
            {
                [(movement.Id, FormatingUtilities.NormalizeNameKey("Top"))] = standing.Id
            }
        };
        var draft = await ImportAsync("squat", "5 reps | paused | paused bottom 3s | paused top", null, [reference]);
        var step = Assert.Single(Assert.Single(draft.Rows).Steps);
        var execution = Assert.Single(WorkoutImportExecutionMapper.Resolve(step, exercise, catalogs));
        Assert.Equal(2, execution.ExecutionDetails.PositionExecutions.Count);
        Assert.Contains(RepPositionExecutionDetails.New(bottom.Id, RepPositionExecutionIntent.Pause, 3),
            execution.ExecutionDetails.PositionExecutions);
        Assert.Contains(RepPositionExecutionDetails.New(standing.Id, RepPositionExecutionIntent.Pause, 1),
            execution.ExecutionDetails.PositionExecutions);
        Assert.Throws<ArgumentException>(() => WorkoutImportExecutionMapper.ResolvePosition(
            movement, "invented position", RepPositionExecutionIntent.Pause, catalogs));
        Assert.Throws<ArgumentException>(() => WorkoutImportExecutionMapper.ResolvePosition(
            movement, null, RepPositionExecutionIntent.IsometricHold, catalogs));
        Assert.Throws<ArgumentException>(() => WorkoutImportExecutionMapper.ResolvePosition(
            movement, "Top", RepPositionExecutionIntent.IsometricHold, catalogs));

        movement.ClearDefaultPausePosition();
        Assert.Throws<ArgumentException>(() => WorkoutImportExecutionMapper.ResolvePosition(
            movement, "Default", RepPositionExecutionIntent.Pause, catalogs));
        exercise.AddStep(movement.Id, WorkTarget.ForReps(1));
        var ambiguous = Assert.Throws<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportMaterializationException>(
            () => WorkoutImportExecutionMapper.Resolve(step, exercise, catalogs));
        Assert.Contains("identify one internal exercise step", ambiguous.Message);
    }

    [Theory]
    [InlineData("""{"Phase":"Eccentric"}""")]
    [InlineData("""{"Phase":"Eccentric","DurationSeconds":-1}""")]
    public async Task RejectsDynamicQualifierWithoutValidPhaseDetails(string qualifier)
    {
        var directory = Directory.CreateTempSubdirectory("prlab-execution-profile-");
        try
        {
            var profilePath = Path.Combine(directory.FullName, "test.json");
            await File.WriteAllTextAsync(profilePath, """{"Name":"Test","Execution":{"DynamicQualifiers":{"lower":""" +
                qualifier + "}}}");
            var options = Options.Create(new WorkoutImportOptions { ProfileDirectory = directory.FullName });
            var provider = new JsonWorkoutImportProfileProvider(options, new PRLabLogger());
            var error = await Assert.ThrowsAsync<PRLab.Application.WorkoutImport.Exceptions.WorkoutImportInterpretationException>(
                () => provider.GetAsync("test"));
            Assert.Contains("invalid dynamic execution qualifier 'lower'", error.Message);
        }
        finally
        {
            File.Delete(Path.Combine(directory.FullName, "test.json"));
            directory.Delete();
        }
    }

    [Fact]
    public async Task PreservesExistingWorkLoadAndRestInterpretations()
    {
        (string Text, WorkTargetType Type, decimal Value, int? Sets, decimal? Load)[] examples =
        [
            ("25", WorkTargetType.Repetitions, 25, null, null),
            ("4x8", WorkTargetType.Repetitions, 8, 4, null),
            ("1x90s", WorkTargetType.DurationSeconds, 90, 1, null),
            ("45x15 split anyhow", WorkTargetType.Repetitions, 45, null, 15),
            ("50x17.5 split anyhow", WorkTargetType.Repetitions, 50, null, 17.5m)
        ];

        foreach (var example in examples)
        {
            var exercise = Reference("Squat", example.Type) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
            var draft = await ImportAsync("squat", example.Text, null, [exercise]);
            var row = Assert.Single(draft.Rows);
            var step = Assert.Single(row.Prescriptions, prescription => prescription.Step.Work is not null).Step;
            Assert.Equal(example.Value, step.Work!.Value);
            Assert.Equal(example.Type, step.Work.TargetType);
            Assert.Equal(example.Sets, step.Work.SetCount);
            Assert.Equal(example.Load, step.Load?.Value);
            Assert.Equal(example.Load.HasValue ? LoadUnit.Kilogram : (LoadUnit?)null, step.Load?.Unit);

            var resolved = Assert.Single(row.Steps);
            Assert.Equal(example.Value, resolved.Work?.Value);
            Assert.Null(resolved.Work?.SetCount);
            Assert.Equal(example.Load, resolved.Load?.Value);
            var expectedStrategy = example.Sets > 1 ? WorkPartitionStrategy.Repeated
                : example.Text.Contains("split anyhow", StringComparison.Ordinal) ? WorkPartitionStrategy.SplitAnyhow
                : (WorkPartitionStrategy?)null;
            Assert.Equal(expectedStrategy, resolved.Partition?.Strategy);
            Assert.Equal(example.Sets > 1 ? example.Sets : null, resolved.Partition?.RepeatCount);
        }

        var loadAndRest = await ImportAsync(
            "squat",
            "20kg | rest 120s | 120s+ rest",
            null,
            [Reference("Squat", WorkTargetType.Repetitions)]);
        var steps =
            Assert.Single(loadAndRest.Rows).Prescriptions
                .Select(prescription => prescription.Step)
                .ToList();

        var load = Assert.Single(steps, step => step.Load is not null);
        Assert.Equal(new WorkoutLoadImportDraft { Value = 20, Unit = LoadUnit.Kilogram }, load.Load);
        Assert.Null(load.Work);
        Assert.Collection(
            steps.Where(step => step.StepKind == WorkoutStepKind.Rest),
            exact => Assert.Equal(new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = 120 }, exact.Rest),
            minimum => Assert.Equal(new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = 120 }, minimum.Rest));
    }

    [Fact]
    public async Task ResolvesSplitAnyhowWithMinimumRestIntoOneExerciseStep()
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Pull Up", MovementTechnique.Strict);
        var reference = Reference(exercise.Name, WorkTargetType.Repetitions) with { Id = exercise.Id };
        var draft = await ImportAsync(
            "strict pull up",
            "25 split anyhow, note splits, 2'+ rest",
            null,
            [reference]);
        var row = Assert.Single(draft.Rows);
        var step = Assert.Single(row.Steps);

        Assert.Equal(3, row.Prescriptions.Count);
        Assert.Equal(25m, step.Work?.Value);
        Assert.Null(step.Work?.SetCount);
        Assert.Equal(WorkPartitionStrategy.SplitAnyhow, step.Partition?.Strategy);
        Assert.Contains("note splits", step.Notes);
        Assert.Equal(
            new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = 120 },
            step.Partition?.RestBetweenRepeats);

        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var block = factory.CreateFromDraftRows([row], User.Admin());
        var domainStep = Assert.Single(Assert.Single(block.Segments).Steps);
        Assert.Equal(WorkTarget.ForReps(25), domainStep.Prescription?.WorkTarget);
        Assert.Equal(RestTarget.AtLeast(120), domainStep.Prescription?.Partition?.RestBetweenRepeats);
        Assert.Null(domainStep.Prescription?.RestAfterStep);
        Assert.Equal("note splits", domainStep.Notes);
    }

    [Fact]
    public async Task MaterializesFourSetsOfEightForAnIntrinsicStrictExercise()
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique("Toes To Bar", MovementTechnique.Strict);
        var reference = Reference(exercise.Name, WorkTargetType.Repetitions) with { Id = exercise.Id };
        var draft = await ImportAsync("strict toes to bar", "4x8", null, [reference]);
        var row = Assert.Single(draft.Rows);

        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        var block = factory.CreateFromDraftRows([row], User.Admin());
        var prescription = Assert.Single(Assert.Single(block.Segments).Steps).Prescription!;
        Assert.Equal(WorkTarget.ForReps(8), prescription.WorkTarget);
        Assert.Equal(WorkPartitionStrategy.Repeated, prescription.Partition!.Strategy);
        Assert.Equal(4, prescription.Partition.RepeatCount);
        Assert.Null(Assert.Single(row.Steps).Work?.SetCount);
    }

    [Theory]
    [InlineData("kipping pull up", "Kipping Pull Up", MovementTechnique.Kipping)]
    [InlineData("butterfly pull up", "Butterfly Pull Up", MovementTechnique.Butterfly)]
    [InlineData("strict p-bar dip", "Strict P-Bar Dip", MovementTechnique.Strict)]
    public async Task SelectsTheNamedCatalogVariantAndRetainsTheRecognizedTechnique(
        string source, string exerciseName, MovementTechnique technique)
    {
        var exercise = await WorkoutImportTestCatalogs.CreateExerciseWithTechnique(exerciseName, technique);
        var reference = Reference(exerciseName, WorkTargetType.Repetitions) with { Id = exercise.Id };
        var draft = await ImportAsync(source, "20 reps", null,
            [Reference("Pull Up", WorkTargetType.Repetitions), reference]);
        var row = Assert.Single(draft.Rows);
        var step = Assert.Single(row.Steps);
        Assert.Equal(exercise.Id, step.ExerciseId);
        Assert.Contains(step.TechniqueRequirements, item => item.RequiredTechnique == technique);
        var factory = new WorkoutImportBlockFactory(WorkoutImportTestCatalogs.Create([exercise]));
        Assert.Single(Assert.Single(factory.CreateFromDraftRows([row], User.Admin()).Segments).Steps);
    }

    [Fact]
    public async Task KeepsRepeatedExerciseOccurrencesInSourceOrder()
    {
        var pullUp = Reference("Pull Up", WorkTargetType.Repetitions);
        var pushUp = Reference("Push Up", WorkTargetType.Repetitions);
        var draft = await ImportAsync("20 pull up + 30 push up + 10 pull up", null, null, [pullUp, pushUp]);

        var steps = Assert.Single(draft.Rows).Steps;
        Assert.Equal(new[] { pullUp.Id, pushUp.Id, pullUp.Id }, steps.Select(step => step.ExerciseId!.Value));
        Assert.Equal(new[] { 20m, 30m, 10m }, steps.Select(step => step.Work!.Value));
    }

    private static WorkoutImportEquipmentReference EquipmentReference(string name, params string[] aliases) =>
        new()
        {
            Id = EquipmentId.New(),
            Name = name,
            NameKey = FormatingUtilities.NormalizeNameKey(name),
            Aliases = aliases
        };

    private static IReadOnlyList<WorkoutImportEquipmentReference> ReadEquipmentCatalog()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "SeedData", "equipment.seed.json"));
        var options = new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } };
        var entries = PRLab.ImportExport.FromJson.Factory.JsonEquipmentImportFactory.Deserialize(json).ToArray();

        return entries
            .Select(entry => new WorkoutImportEquipmentReference
            {
                Id = EquipmentId.FromGuid(entry.Id!.Value),
                Name = entry.Name,
                NameKey = entry.NameKey,
                Aliases = entry.Aliases,
                SupportedConfigurationTypes = entry.SupportedConfigurationTypes
            })
            .ToList();
    }

    private static WorkoutImportExerciseReference Reference(string name, WorkTargetType workType) =>
        new()
        {
            Id = new ExerciseId(Guid.NewGuid()),
            Name = name,
            NameKey = FormatingUtilities.NormalizeNameKey(name),
            DefaultWorkTargetType = workType,
            AllowedWorkTargetTypes = [workType]
        };

    private static async Task<WorkoutImportDraft> ImportAsync(
        string exercise,
        string? details,
        string? notes,
        IReadOnlyList<WorkoutImportExerciseReference> exercises,
        IReadOnlyList<WorkoutImportEquipmentReference>? equipment = null,
        WorkoutImportExecutionProfile? execution = null)
    {
        var logger = new PRLabLogger();
        logger.ToggleLogging(false);
        var profiles = new JsonWorkoutImportProfileProvider(Options.Create(new WorkoutImportOptions()), logger);
        var profile = await profiles.GetAsync("crossfit-coach");
        if (execution is not null)
        {
            profile = new WorkoutImportProfile
            {
                Name = profile.Name,
                Aliases = profile.Aliases,
                Parsing = profile.Parsing,
                Mappings = profile.Mappings,
                SourceProfiles = profile.SourceProfiles,
                Execution = execution
            };
        }
        var context = new WorkoutImportContext
        {
            UserId = new UserId(Guid.NewGuid()),
            Profile = profile,
            Catalogs = WorkoutImportTestCatalogs.CreateEmpty(),
            Exercises = exercises,
            Equipment = equipment ?? ReadEquipmentCatalog()
        };

        var row = new ExtractedWorkoutRow
        {
            Cells = [Cell(0, "2026-11-28"), Cell(2, exercise), Cell(3, details), Cell(4, notes)]
        };
        var source = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty,
            Sheets = [new ExtractedWorkoutSheet { Name = "Coach", RawText = string.Empty, Rows = [row] }]
        };

        var drafts = await new CoachExcelWorkoutImportInterpreter(logger).InterpretAsync(source, context);
        return Assert.Single(drafts);
    }

    private static ExtractedWorkoutCell Cell(int column, string? text) =>
        new() { ColumnIndex = column, Value = text ?? string.Empty, SourceReference = $"column-{column}" };

    private static ExtractedWorkoutRow PrescriptionRow(int rowNumber, string date, string details, string notes) =>
        new()
        {
            RowNumber = rowNumber,
            Cells = new[] { Cell(0, date), Cell(2, "back squat"), Cell(3, details), Cell(4, notes) }
                .Select(cell => cell with { SourceReference = $"row-{rowNumber}-column-{cell.ColumnIndex}" })
                .ToArray()
        };

    private static ExtractedExcelWorkoutSource FingerprintSource(params ExtractedWorkoutRow[] rows) =>
        new()
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty,
            Sheets = [new ExtractedWorkoutSheet { Name = "Coach", RawText = string.Empty, Rows = rows }]
        };
}
