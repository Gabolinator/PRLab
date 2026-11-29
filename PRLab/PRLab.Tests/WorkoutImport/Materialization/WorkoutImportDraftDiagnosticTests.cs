using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportDraftDiagnosticTests
{
    [Fact]
    public void ShowsExistingMetconAsOneDraftSegmentWithTwoSteps()
    {
        var bike = CreateExerciseStep(ExerciseId.New(), "C2 Bike", 30, WorkTargetType.Calories) with
        {
            Rate = new WorkoutRateImportDraft { Value = 650, Metric = WorkoutRateMetric.Calories, Period = WorkoutRatePeriod.Hour }
        };
        var skierg = CreateExerciseStep(ExerciseId.New(), "Ski Erg", 20, WorkTargetType.Calories);
        var row = new WorkoutImportRowDraft
        {
            SourceText = "low intensity metcon | amrap40'",
            SourceReference = "Sheet!E13",
            Order = 2,
            WorkWindows = [new WorkoutWorkWindowDraft(WorkMode.MaxWorkInTime, 2400, "amrap40'", "Sheet!E13")]
        };
        var draft = new WorkoutImportDraft
        {
            Date = new DateTime(2026, 11, 25),
            Rows = [row],
            Blocks =
            [
                new WorkoutBlockImportDraft
                {
                    Name = "amrap40'",
                    Order = row.Order,
                    BlockType = WorkoutBlockType.Metcon,
                    Intensity = IntensityLevel.Low,
                    Segments =
                    [
                        new WorkoutSegmentImportDraft
                        {
                            Name = "amrap40'",
                            WorkMode = WorkMode.MaxWorkInTime,
                            WorkWindowSeconds = 2400,
                            Steps = [bike, skierg]
                        }
                    ]
                }
            ]
        };

        var diagnostic = WorkoutImportDraftDiagnosticFormatter.Format(draft);

        Assert.Contains("Materialization plan · 2026-11-25", diagnostic);
        Assert.Contains("Block candidate #1 · existing draft", diagnostic);
        Assert.Contains("Source row: #2 · Sheet!E13", diagnostic);
        Assert.Contains("Block type: Metcon", diagnostic);
        Assert.Contains("Intensity: Low", diagnostic);
        Assert.Contains("Draft segment count: 1", diagnostic);
        Assert.Contains("Work mode: AMRAP", diagnostic);
        Assert.Contains("Work window: 40 min", diagnostic);
        Assert.Contains("Draft step count: 2", diagnostic);
        Assert.Contains("Step #1 · Exercise · C2 Bike · 30 Calories · Intensity: 650 cal/h", diagnostic);
        Assert.Contains("Step #2 · Exercise · Ski Erg · 20 Calories", diagnostic);
        Assert.DoesNotContain("Unassigned source rows", diagnostic);
        Assert.DoesNotContain(row.SourceText, diagnostic);
    }

    [Fact]
    public void ExposesPendingRepeatCadenceAndProgressionDecisions()
    {
        var squatId = ExerciseId.New();
        var backSquat = CreateExerciseStep(ExerciseId.New(), "Back Squat", 1, sets: 16, load: 90) with
        {
            Cadence = new WorkoutCadenceImportDraft { Type = WorkoutCadenceType.FixedInterval, IntervalSeconds = 50 }
        };
        var stretch = CreateExerciseStep(ExerciseId.New(), "Lunge Stretch", 120, WorkTargetType.DurationSeconds);
        var progression =
            new[] { 20m, 40m, 60m, 70m, 80m }
                .Select(load => CreateExerciseStep(squatId, "Squat", 1, load: load))
                .ToList();
        var draft = new WorkoutImportDraft
        {
            Rows =
            [
                CreateRow(1, "Sheet!D4", [backSquat]),
                CreateRow(2, "Sheet!D5", [stretch]),
                CreateRow(3, "Sheet!D6", progression)
            ]
        };

        var diagnostic = WorkoutImportDraftDiagnosticFormatter.Format(draft);

        Assert.Contains("Source row: #1 · Sheet!D4", diagnostic);
        Assert.Contains("Exercise step candidate: Back Squat · 1 rep @ 90 kg", diagnostic);
        Assert.Contains("Repeat strategy: UNRESOLVED · 16 sets detected", diagnostic);
        Assert.Contains("Cadence placement: UNRESOLVED · Every 50 s", diagnostic);
        Assert.Contains("Exercise step candidate: Lunge Stretch · 120 seconds", diagnostic);
        Assert.Contains("Ordered load progression (5 entries): 20 kg → 40 kg → 60 kg → 70 kg → 80 kg", diagnostic);
        Assert.Contains("Step count and progression strategy: UNRESOLVED", diagnostic);
        Assert.Contains("Block grouping: UNRESOLVED", diagnostic);
        Assert.Contains("Segment structure: UNRESOLVED", diagnostic);
        Assert.DoesNotContain("Block candidate #", diagnostic);
        Assert.DoesNotContain("Matched:", diagnostic);
        Assert.DoesNotContain("Equipment:", diagnostic);
        Assert.DoesNotContain("Unconsumed:", diagnostic);
    }

    [Fact]
    public async Task MaterializerReturnsFailureForFatalDraftWarnings()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(
            database.Db,
            new PRLabLogger());

        var draft = new WorkoutImportDraft
        {
            Warnings = [new WorkoutImportWarning { Severity = WorkoutImportIssueSeverity.Error, Message = "Invalid import." }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin());

        Assert.Equal(WorkoutImportMaterializationStatus.Failed, result.Status);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidDraft, issue.Code);
        Assert.Equal("Invalid import.", issue.Message);
    }

    [Fact]
    public async Task MaterializerReturnsAnExplicitFailureForAnUnimplementedPlan()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(
            database.Db,
            new PRLabLogger());


        var result = await materializer.MaterializeAsync(new WorkoutImportDraft(), User.Admin());

        Assert.Equal(WorkoutImportMaterializationStatus.Failed, result.Status);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, Assert.Single(result.Issues).Code);
    }

    private static WorkoutStepImportDraft CreateExerciseStep(
        ExerciseId id, string name, decimal value, WorkTargetType type = WorkTargetType.Repetitions,
        int? sets = null, decimal? load = null) =>
        new()
        {
            SourceText = name,
            ExerciseName = name,
            ExerciseId = id,
            StepKind = WorkoutStepKind.Exercise,
            Work = new WorkoutWorkImportDraft { Value = value, TargetType = type, SetCount = sets },
            Load = load is { } weight ? new WorkoutLoadImportDraft { Value = weight, Unit = LoadUnit.Kilogram } : null
        };

    private static WorkoutImportRowDraft CreateRow(
        int order, string source, IReadOnlyList<WorkoutStepImportDraft> steps) =>
        new()
        {
            Order = order,
            SourceReference = source,
            SourceText = "Original spreadsheet text",
            Prescriptions =
                steps.Select(step => new WorkoutImportPrescriptionDraft(source, step)
                {
                    ExerciseId = step.ExerciseId,
                    ExerciseSourceReference = source,
                    ExerciseSourceOffset = 0
                }).ToList()
        };
}
