using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
using PRLab.Domain.Model.Value.Prescription.Measurement;
using FluentAssertions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Load;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Common.Logging;
using PRLab.Infrastructure.WorkoutImport.Materialization;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportDraftDiagnosticTests
{
    [Fact]
    public void ShowsExistingMetconAsOneDraftSegmentWithTwoSteps()
    {
        var bike = CreateExerciseStep(ExerciseId.New(), "C2 Bike", 30, WorkTargetType.Calories) with
        {
            MeasurementTargets = [MeasurementTarget.CaloriesPerHour(650)]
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
                    SourceRowReference = row.SourceReference,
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
        Assert.Contains("Step #1 · Exercise · C2 Bike · 30 Calories · 650 cal/h", diagnostic);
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
    public void ShowsResolvedExecutionEquipmentTimingAndStructuredRestAsDraftData()
    {
        var step = CreateExerciseStep(ExerciseId.New(), "Shoulder Press", 45, load: 15) with
        {
            Partition = new WorkoutWorkPartitionImportDraft
            {
                Strategy = WorkPartitionStrategy.SplitAnyhow,
                RestBetweenRepeats = new WorkoutRestImportDraft { Policy = RestPolicy.AtLeast, MinimumSeconds = 120 }
            },
            Cadence = WorkoutCadenceImportDraft.Create(null, true),
            Execution = WorkoutExecutionImportDraft.Create(
                new WorkoutHoldImportDraft { DurationSeconds = 5, Scope = WorkoutExecutionScope.Rep },
                new WorkoutPauseImportDraft { Position = WorkoutPausePosition.Top }),
            Attributes =
            [
                new() { Type = WorkoutImportAttributeType.Equipment, Value = "Dumbbell" },
                new() { Type = WorkoutImportAttributeType.EquipmentQuantity, Value = "2" },
                new() { Type = WorkoutImportAttributeType.EquipmentRelation, Value = "On" },
                new() { Type = WorkoutImportAttributeType.EquipmentHeight, Value = "61" },
                new() { Type = WorkoutImportAttributeType.EquipmentUnit, Value = "cm" },
                new() { Type = WorkoutImportAttributeType.MovementQuality, Value = "Speed" }
            ],
            Notes = "Note splits"
        };
        var draft = new WorkoutImportDraft
        {
            Rows = [CreateRow(1, "Sheet!E2", []) with { Steps = [step] }]
        };

        var diagnostic = WorkoutImportDraftDiagnosticFormatter.Format(draft);
        Assert.Contains("Shoulder Press · 45 reps @ 15 kg", diagnostic);
        Assert.Contains("Work partition: SplitAnyhow", diagnostic);
        Assert.Contains("Rest between partitions: minimum 2 min (120 s)", diagnostic);
        Assert.Contains("Timing: Self-paced", diagnostic);
        Assert.DoesNotContain("Cadence placement: UNRESOLVED", diagnostic);
        Assert.Contains("Execution: Paused at Top", diagnostic);
        Assert.Contains("Hold: 5 s per rep", diagnostic);
        Assert.Contains("Equipment: Dumbbell", diagnostic);
        Assert.Contains("Equipment quantity: 2", diagnostic);
        Assert.Contains("Equipment configuration: On", diagnostic);
        Assert.Contains("Equipment height: 61", diagnostic);
        Assert.Contains("Equipment unit: cm", diagnostic);
        Assert.Contains("Movement quality: Speed", diagnostic);
        Assert.Contains("Notes: Note splits", diagnostic);
    }

    [Fact]
    public async Task MaterializerReturnsFailureForFatalDraftWarnings()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();

        var draft = new WorkoutImportDraft
        {
            Warnings = [new WorkoutImportWarning { Severity = WorkoutImportIssueSeverity.Error, Message = "Invalid import." }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

        Assert.Equal(WorkoutImportMaterializationStatus.Failed, result.Status);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidDraft, issue.Code);
        Assert.Equal("Invalid import.", issue.Message);
    }

    [Fact]
    public async Task MaterializerReturnsAnExplicitFailureForAnUnimplementedPlan()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();

        var row = new WorkoutImportRowDraft { SourceText = "For time with cap", SourceReference = "Sheet!D9" };
        var segment = new WorkoutSegmentImportDraft
        {
            Name = "For time with cap",
            WorkMode = WorkMode.ForTimeWithCap,
            TimeCapSeconds = 60
        };
        var draft = new WorkoutImportDraft
        {
            Rows = [row],
            Blocks = [WorkoutBlockImportDraft.CreateFromRow(row, "Metcon", [segment])]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

        result.Status.Should().Be(WorkoutImportMaterializationStatus.Failed);
        result.MaterializedWorkout.Should().BeNull();
        var issue = result.Issues.Should().ContainSingle().Which;
        issue.Code.Should().Be(WorkoutImportMaterializationIssueCode.NotImplemented);
        issue.Severity.Should().Be(WorkoutImportMaterializationSeverity.Error);
        issue.Message.Should().Be("ForTimeWithCap segment materialization is not implemented.");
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
