using PRLab.Application.WorkoutImport;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Utilities;
using PRLab.Infrastructure.Utilities;
using PRLab.Application.WorkoutImport.Context;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Model.Validation;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Validation;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;
using static PRLab.Application.WorkoutImport.Model.Validation.WorkoutImportValidationCodes;

namespace PRLab.Tests.WorkoutImport.Validation;

public sealed class WorkoutImportValidationTests
{
    [Fact]
    public async Task AcceptsSupportedWorkZeroLoadAndEquipmentHeight()
    {
        var exercise = Exercise("Step Up", WorkTargetType.Repetitions);
        var box = Equipment("Plyometric Box", EquipmentConfigurationType.Height);
        var prescription = Prescription(exercise.Id, WorkTargetType.Repetitions, load: 0);
        var row = Row([prescription], [EquipmentSemantic(box.Id, box.Name, quantity: 1, height: 61)]);

        var validation = await ValidateAsync(row, Context([exercise], [box]));

        Assert.True(validation.IsValid);
        Assert.Empty(validation.Issues);
    }

    [Fact]
    public async Task ReportsUnknownExercisesUnsupportedWorkAndUnsupportedExternalLoads()
    {
        var stretch = Exercise("Couch Stretch", WorkTargetType.DurationSeconds) with { AllowedLoadTargetTypes = [LoadTargetType.BodyWeight] };
        var missing = ExerciseId.New();
        var unsupported = Prescription(stretch.Id, WorkTargetType.Repetitions, load: 80);
        var unknown = Prescription(missing, WorkTargetType.Repetitions) with { SourceReference = "Sheet!E3" };
        var row = Row([unsupported, unknown]);

        var validation = await ValidateAsync(row, Context([stretch]));

        Assert.False(validation.IsValid);
        AssertIssue(validation, UnknownExercise, "Sheet!E3");
        AssertIssue(validation, UnsupportedWorkTarget);
        AssertIssue(validation, UnsupportedExternalLoad);
    }

    [Fact]
    public async Task ReportsInvalidWorkLoadAndUnresolvedPrescriptionWithoutReadingFreeText()
    {
        var exercise = Exercise("Squat", WorkTargetType.Repetitions);
        var invalid = Prescription(exercise.Id, WorkTargetType.Repetitions, value: 0, load: -10);
        invalid = invalid with { Step = invalid.Step with { Work = invalid.Step.Work! with { SetCount = 0 } } };
        var unresolved = Prescription(null, WorkTargetType.Repetitions);
        var row = Row([invalid, unresolved]) with
        {
            UnconsumedText = [new WorkoutImportTextFragment("Sheet!E2", "3:20 note splits no vid")]
        };

        var validation = await ValidateAsync(row, Context([exercise]));

        Assert.Equal(3, validation.Issues.Count);
        AssertIssue(validation, InvalidWorkValue);
        AssertIssue(validation, InvalidLoad);
        AssertIssue(validation, MissingExercise);
        Assert.Equal("3:20 note splits no vid", Assert.Single(row.UnconsumedText).Text);
    }

    [Fact]
    public async Task WarnsAboutLoadWithoutWorkAndDetectsConflictingStandaloneLoads()
    {
        var exercise = Exercise("Squat", WorkTargetType.Repetitions) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
        var first = Prescription(exercise.Id, WorkTargetType.Repetitions, load: 20);
        var second = Prescription(exercise.Id, WorkTargetType.Repetitions, load: 40);
        var firstLoad = first with { Step = first.Step with { Work = null } };
        var secondLoad = second with { Step = second.Step with { Work = null } };

        var incomplete = await ValidateAsync(Row([firstLoad]), Context([exercise]));
        var conflicting = await ValidateAsync(Row([firstLoad, secondLoad]), Context([exercise]));
        var progression = await ValidateAsync(Row([first, second]), Context([exercise]));

        Assert.True(incomplete.IsValid);
        AssertIssue(incomplete, MissingWorkTarget, severity: WorkoutImportValidationSeverity.Warning);
        AssertIssue(conflicting, ConflictingLoad);
        Assert.Empty(progression.Issues);
    }

    [Fact]
    public async Task ChecksEquipmentIdentitiesQuantitiesAndConfigurations()
    {
        var rope = Equipment("Jump Rope", EquipmentConfigurationType.Length);
        var box = Equipment("Plyometric Box", EquipmentConfigurationType.Height);
        var row = Row(semantics:
        [
            EquipmentSemantic(EquipmentId.New(), "Unknown Equipment", quantity: 0),
            EquipmentSemantic(rope.Id, rope.Name, height: 20),
            EquipmentSemantic(box.Id, box.Name, height: 51),
            EquipmentSemantic(box.Id, box.Name, height: 61),
            EquipmentSemantic(null, "Profile-only equipment", height: 61)
        ]);

        var validation = await ValidateAsync(row, Context(equipment: [rope, box]));

        AssertIssue(validation, UnknownEquipment);
        AssertIssue(validation, InvalidEquipmentQuantity);
        AssertIssue(validation, UnsupportedEquipmentConfiguration);
        AssertIssue(validation, ConflictingEquipment);
        AssertIssue(validation, MissingRequiredData);
        Assert.DoesNotContain(validation.Issues, issue => issue.Code == DuplicateEquipment);
    }

    [Fact]
    public async Task ValidatesBlockOnlyStepsAndReportsCopiedRowIssuesOnce()
    {
        var exercise = Exercise("Run", WorkTargetType.DurationSeconds);
        var prescription = Prescription(exercise.Id, WorkTargetType.Repetitions);
        var block = new WorkoutBlockImportDraft
        {
            Name = "Interval",
            Segments = [new WorkoutSegmentImportDraft { Name = "Work", Steps = [prescription.Step] }]
        };
        var validator = new DeterministicWorkoutImportDraftValidator();
        var context = Context([exercise]);
        var blockOnly = new WorkoutImportDraft { Blocks = [block], SourceReference = "Sheet" };
        var mirrored = blockOnly with { Rows = [Row([prescription])] };

        var blockIssues = await validator.ValidateAsync([blockOnly], context);
        var mirroredIssues = await validator.ValidateAsync([mirrored], context);

        AssertIssue(blockIssues, UnsupportedWorkTarget, "Sheet");
        AssertIssue(mirroredIssues, UnsupportedWorkTarget);
        Assert.Single(mirroredIssues.Issues);
    }

    [Fact]
    public async Task UsesDefaultWorkTypeAndChecksSeparatelyRecognizedEquipmentHeight()
    {
        var stretch = Exercise("Couch Stretch", WorkTargetType.DurationSeconds) with
        {
            AllowedWorkTargetTypes = null,
            DefaultWorkTargetType = WorkTargetType.DurationSeconds
        };
        var box = Equipment("Plyometric Box", EquipmentConfigurationType.Height);
        var equipment = EquipmentSemantic(box.Id, box.Name);
        var height = new WorkoutEquipmentHeightSemantic(equipment.Origin, 61);
        var context = Context([stretch], [box]);
        var duration = Prescription(stretch.Id, WorkTargetType.DurationSeconds);
        var repetitions = Prescription(stretch.Id, WorkTargetType.Repetitions);

        var valid = await ValidateAsync(Row([duration], [equipment, height]), context);
        var invalid = await ValidateAsync(Row([repetitions], [height]), context);

        Assert.Empty(valid.Issues);
        AssertIssue(invalid, UnsupportedWorkTarget);
        AssertIssue(invalid, MissingRequiredData);
    }

    [Fact]
    public async Task NormalizesOnlyIdenticalEquipmentFromTheSameSource()
    {
        var ghd = Equipment("Glute Ham Developer");
        var dumbbell = Equipment("Dumbbell");
        var box = Equipment("Plyometric Box", EquipmentConfigurationType.Height);
        var matchingEquipment = EquipmentSemantic(ghd.Id, ghd.Name);
        var sameSpan = matchingEquipment with
        {
            Name = "GHD",
            Origin = matchingEquipment.Origin with { Confidence = 0.8m }
        };
        var fromAnotherSpan = matchingEquipment with
        {
            Origin = matchingEquipment.Origin with { Source = matchingEquipment.Origin.Source with { Offset = 10 } }
        };
        var interpretations = new WorkoutImportExerciseInterpretation(
            Exercise("Back Stretch", WorkTargetType.DurationSeconds),
            matchingEquipment.Origin.Source,
            [matchingEquipment, sameSpan, fromAnotherSpan]);
        var row = Row(semantics:
        [
            EquipmentSemantic(dumbbell.Id, dumbbell.Name, quantity: 1),
            EquipmentSemantic(dumbbell.Id, dumbbell.Name, quantity: 2),
            EquipmentSemantic(box.Id, box.Name, height: 51),
            EquipmentSemantic(box.Id, box.Name, height: 61)
        ]) with { ExerciseInterpretations = [interpretations] };
        var context = Context([interpretations.Exercise], [ghd, dumbbell, box]);

        var result = new WorkoutImportDraftNormalizer().Normalize([new WorkoutImportDraft { Rows = [row] }], context);
        var normalized = Assert.Single(Assert.Single(result).Rows);
        var validation = await ValidateAsync(normalized, context);

        Assert.Equal([matchingEquipment, fromAnotherSpan], Assert.Single(normalized.ExerciseInterpretations).SemanticItems);
        Assert.Equal(row.RowSemanticItems, normalized.RowSemanticItems);
        Assert.Equal(3, interpretations.SemanticItems.Count);
        Assert.DoesNotContain(validation.Issues, issue => issue.Code == DuplicateEquipment);
        AssertIssue(validation, ConflictingEquipment);
    }

    [Fact]
    public async Task ValidatesLoadCapabilityOncePerExerciseAndReportsWorkoutLocation()
    {
        var squat = Exercise("Squat", WorkTargetType.Repetitions) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
        var bench = Exercise("Bench Press", WorkTargetType.Repetitions) with { AllowedLoadTargetTypes = [LoadTargetType.ExternalLoad] };
        var hamstring = Exercise("Standing Bent Over Hamstring Stretch", WorkTargetType.DurationSeconds) with
        {
            AllowedLoadTargetTypes = [LoadTargetType.BodyWeight, LoadTargetType.ExternalLoad]
        };
        var couch = Exercise("Couch Stretch", WorkTargetType.DurationSeconds) with { AllowedLoadTargetTypes = [LoadTargetType.BodyWeight] };
        var unknown = Exercise("Unconfigured movement", WorkTargetType.Repetitions);
        decimal[] loads = [20, 40, 60, 70, 80];
        var series =
            loads
                .Select(load => Prescription(squat.Id, WorkTargetType.Repetitions, load: load))
                .ToList();
        var unsupported =
            loads
                .Select(load => Prescription(couch.Id, WorkTargetType.DurationSeconds, load: load) with
                {
                    ExerciseSourceReference = "Feuille 2!D6",
                    ExerciseSourceOffset = 0
                })
                .ToList();
        var missingWorkSupport = Row([Prescription(unknown.Id, WorkTargetType.Repetitions, load: 20)]);
        var invalid = Row(unsupported) with { Order = 3, OriginalSourceText = "couch stretch | 20-80 kg" };
        var draft = new WorkoutImportDraft
        {
            Date = new DateTime(2026, 11, 23),
            Rows =
            [
                Row(series),
                Row([Prescription(bench.Id, WorkTargetType.Repetitions, load: 15)]),
                Row([Prescription(hamstring.Id, WorkTargetType.DurationSeconds, load: 20)]),
                missingWorkSupport,
                invalid
            ]
        };

        var result = await new DeterministicWorkoutImportDraftValidator()
            .ValidateAsync([draft], Context([squat, bench, hamstring, couch, unknown]));
        var issue = Assert.Single(result.Issues);

        Assert.Equal(UnsupportedExternalLoad, issue.Code);
        Assert.Equal(WorkoutImportValidationSeverity.Error, issue.Severity);
        Assert.Equal(new WorkoutImportValidationLocation
        {
            WorkoutDate = new DateOnly(2026, 11, 23),
            Order = 3,
            ExerciseName = couch.Name,
            SourceReference = "Feuille 2!D6",
            SourceText = "couch stretch | 20-80 kg"
        }, issue.Location);
    }

    [Fact]
    public async Task ServiceReturnsNormalizedDraftsAndValidationErrors()
    {
        var equipment = Equipment("Glute Ham Developer");
        var duplicate = EquipmentSemantic(equipment.Id, equipment.Name);
        var row = Row([Prescription(null, WorkTargetType.Repetitions)], [duplicate, duplicate]);
        var logger = new PRLabLogger();
        var source = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            NormalizedText = string.Empty,
            Sheets = []
        };
        var service = new WorkoutImportService(
            null!,
            new StubInterpreter([new WorkoutImportDraft { Rows = [row] }]),
            null!,
            new WorkoutImportDraftNormalizer(),
            new DeterministicWorkoutImportDraftValidator(),
            new WorkoutImportTestClock(),
            logger);

        var result = await service.InterpretAsync(source, Context(equipment: [equipment]));

        Assert.Same(source, result.ExtractedSource);
        Assert.False(result.Validation.IsValid);
        AssertIssue(result.Validation, MissingExercise);
        Assert.Single(result.Validation.Issues);
        Assert.Single(Assert.Single(Assert.Single(result.Drafts).Rows).RowSemanticItems);
        Assert.Equal(2, row.RowSemanticItems.Count);
    }

    [Fact]
    public async Task ServiceResolvesAnIntervalAfterStepsAndBeforeFinalValidation()
    {
        var exercise = Exercise("Back Squat", WorkTargetType.Repetitions);
        var prescription = Prescription(exercise.Id, WorkTargetType.Repetitions, value: 1);
        var row = Row([prescription with
        {
            Step = prescription.Step with
            {
                Work = prescription.Step.Work! with { SetCount = 1 },
                Cadence = WorkoutCadenceImportDraft.Create(50, false)
            }
        }]);
        var service = new WorkoutImportService(
            null!,
            new StubInterpreter([new WorkoutImportDraft
            {
                Rows = [row],
                SourceItemIdentifier = "item",
                ContentFingerprint = "fingerprint"
            }]),
            null!,
            new WorkoutImportDraftNormalizer(),
            new DeterministicWorkoutImportDraftValidator(),
            new WorkoutImportTestClock(),
            new PRLabLogger());
        var source = new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            SourceName = @"C:\Coach\Training.xlsx",
            NormalizedText = string.Empty,
            Sheets = []
        };

        var context = Context(exercises: [exercise]);
        var result = await service.InterpretAsync(source, context);

        Assert.True(result.Validation.IsValid);
        Assert.Equal(ImportSourceType.File, result.ImportProvenance.SourceType);
        Assert.Equal("Training.xlsx", result.ImportProvenance.SourceName);
        Assert.Equal(context.Profile.Name, result.ImportProvenance.ImportProfile);
        Assert.Equal(new WorkoutImportTestClock().UtcNow, result.ImportProvenance.ImportedAt);
        Assert.Null(result.ImportProvenance.SourceIdentifier);
        Assert.Null(result.ImportProvenance.SourceItemIdentifier);
        Assert.Null(result.ImportProvenance.ContentFingerprint);
        var draft = Assert.Single(result.Drafts);
        Assert.Equal("item", draft.SourceItemIdentifier);
        Assert.Equal("fingerprint", draft.ContentFingerprint);
        var block = Assert.Single(draft.Blocks);
        Assert.Equal(1, block.RepeatCount);
        var segment = Assert.Single(block.Segments);
        Assert.Equal(WorkMode.Intervals, segment.WorkMode);
        Assert.Equal(50, segment.IntervalSeconds);
        Assert.Null(Assert.Single(segment.Steps).Cadence);
        var normalizedAgain = Assert.Single(new WorkoutImportDraftNormalizer().Normalize([draft], context));
        Assert.Same(block, Assert.Single(WorkoutImportStructureResolver.Resolve(normalizedAgain).Blocks));
    }

    private static Task<WorkoutImportValidationResult> ValidateAsync(WorkoutImportRowDraft row, WorkoutImportContext context) =>
        new DeterministicWorkoutImportDraftValidator().ValidateAsync([new WorkoutImportDraft { Rows = [row] }], context);

    private static WorkoutImportRowDraft Row(
        IReadOnlyList<WorkoutImportPrescriptionDraft>? prescriptions = null,
        IReadOnlyList<WorkoutImportSemanticItem>? semantics = null) =>
        new()
        {
            SourceText = "Imported row",
            SourceReference = "Sheet!D2",
            Prescriptions = prescriptions ?? [],
            RowSemanticItems = semantics ?? []
        };

    private static WorkoutImportPrescriptionDraft Prescription(
        ExerciseId? exerciseId,
        WorkTargetType type,
        decimal value = 16,
        decimal? load = null) =>
        new("Sheet!D2", new WorkoutStepImportDraft
        {
            SourceText = "Prescription",
            StepKind = WorkoutStepKind.Exercise,
            ExerciseId = exerciseId,
            Work = new WorkoutWorkImportDraft { Value = value, TargetType = type },
            Load = load.HasValue ? new WorkoutLoadImportDraft { Value = load.Value, Unit = LoadUnit.Kilogram } : null
        })
        {
            ExerciseId = exerciseId
        };

    private static WorkoutEquipmentSemantic EquipmentSemantic(
        EquipmentId? id,
        string name,
        int? quantity = null,
        decimal? height = null) =>
        new(
            new WorkoutSemanticOrigin(new WorkoutSemanticSource(name, "Sheet!D2", 0),
                new WorkoutScopeSemanticTarget(WorkoutSemanticScope.Equipment)),
            name,
            Quantity: quantity,
            HeightCentimeters: height)
        {
            EquipmentId = id
        };

    private static WorkoutImportExerciseReference Exercise(string name, WorkTargetType type) =>
        new() { Id = ExerciseId.New(), Name = name, NameKey = FormatingUtilities.NormalizeNameKey(name), AllowedWorkTargetTypes = [type] };

    private static WorkoutImportEquipmentReference Equipment(string name, params EquipmentConfigurationType[] configurations) =>
        new() { Id = EquipmentId.New(), Name = name, NameKey = FormatingUtilities.NormalizeNameKey(name), SupportedConfigurationTypes = configurations };

    private static WorkoutImportContext Context(
        IReadOnlyList<WorkoutImportExerciseReference>? exercises = null,
        IReadOnlyList<WorkoutImportEquipmentReference>? equipment = null) =>
        new()
        {
            UserId = UserId.New(),
            Profile = new WorkoutImportProfile { Name = "Test" },
            Catalogs = WorkoutImportTestCatalogs.CreateEmpty(),
            Exercises = exercises ?? [],
            Equipment = equipment ?? []
        };

    private static void AssertIssue(
        WorkoutImportValidationResult result,
        string code,
        string source = "Sheet!D2",
        WorkoutImportValidationSeverity severity = WorkoutImportValidationSeverity.Error)
    {
        var issue = Assert.Single(result.Issues, issue => issue.Code == code);
        Assert.Equal(source, issue.SourceReference);
        Assert.Equal(severity, issue.Severity);
    }

    private sealed class StubInterpreter(IReadOnlyList<WorkoutImportDraft> drafts) : IWorkoutImportInterpreterCoordinator
    {
        public Task<IReadOnlyList<WorkoutImportDraft>> InterpretAsync(
            IExtractedWorkoutSource source,
            WorkoutImportContext context,
            CancellationToken ct = default) =>
            Task.FromResult(drafts);
    }
}
