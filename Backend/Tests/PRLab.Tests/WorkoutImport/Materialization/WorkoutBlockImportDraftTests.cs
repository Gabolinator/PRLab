using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Normalization;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Intensity;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutBlockImportDraftTests
{
    [Theory]
    [InlineData("Sheet!D6", 6, true)]
    [InlineData("Sheet!D6", 7, false)]
    [InlineData("Sheet!D7", 6, false)]
    [InlineData(null, 6, false)]
    [InlineData("", 6, false)]
    [InlineData(" ", 6, false)]
    public void AssociatesBlocksByExplicitReferenceAndOrder(string? reference, int order, bool expected)
    {
        var row = CreateRow();
        var block = WorkoutBlockImportDraft.CreateFromWorkWindowRow(row) with
        {
            SourceRowReference = reference,
            Order = order
        };

        Assert.Equal(expected, block.IsFromRow(row));
        Assert.Equal(expected, (block with { Name = "Renamed", Segments = [] }).IsFromRow(row));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void RejectsBlankSourceReferencesAtRowBasedConstruction(string reference)
    {
        var row = CreateRow() with { SourceReference = reference };

        Assert.Throws<ArgumentException>(() => WorkoutBlockImportDraft.CreateFromWorkWindowRow(row));
        Assert.False(new WorkoutBlockImportDraft { Name = "AMRAP", SourceRowReference = reference, Order = row.Order }.IsFromRow(row));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothRowDerivedBlockPathsPreserveSourceIdentityAndSemanticProperties(bool interval)
    {
        var row = CreateRow();
        if (interval)
        {
            row = row with
            {
                WorkWindows = [],
                Steps =
                [
                    row.Steps[0] with
                    {
                        Work = new WorkoutWorkImportDraft { TargetType = WorkTargetType.Repetitions, Value = 1, SetCount = 16 },
                        Cadence = WorkoutCadenceImportDraft.Create(50, false)
                    }
                ]
            };
        }

        var block = interval
            ? Assert.Single(WorkoutImportStructureResolver.Resolve(new WorkoutImportDraft { Rows = [row] }).Blocks)
            : WorkoutBlockImportDraft.CreateFromWorkWindowRow(row);

        Assert.Equal(row.SourceReference, block.SourceRowReference);
        Assert.Equal(row.Order, block.Order);
        Assert.Equal(WorkoutBlockType.Metcon, block.BlockType);
        Assert.Equal(IntensityLevel.Low, block.Intensity);
        Assert.Equal(interval ? 16 : 1, block.RepeatCount);
        var segment = Assert.Single(block.Segments);
        Assert.Equal(interval ? WorkMode.Intervals : WorkMode.MaxWorkInTime, segment.WorkMode);
        Assert.Equal(interval ? 50 : 2400, segment.IntervalSeconds ?? segment.WorkWindowSeconds);
        Assert.Single(segment.Steps);
    }

    private static WorkoutImportRowDraft CreateRow()
    {
        const string reference = "Sheet!D6";
        var origin = new WorkoutSemanticOrigin(
            new WorkoutSemanticSource("Low intensity metcon", reference, 0),
            new WorkoutScopeSemanticTarget(WorkoutSemanticScope.Row));
        return new WorkoutImportRowDraft
        {
            SourceText = "Low intensity metcon",
            SourceReference = reference,
            Order = 6,
            RowSemanticItems =
            [
                new WorkoutBlockTypeSemantic(origin, WorkoutBlockType.Metcon),
                new WorkoutIntensitySemantic(origin, IntensityLevel.Low)
            ],
            Steps =
            [
                new WorkoutStepImportDraft
                {
                    SourceText = "Back Squat",
                    ExerciseName = "Back Squat",
                    ExerciseId = ExerciseId.New(),
                    StepKind = WorkoutStepKind.Exercise
                }
            ],
            WorkWindows = [new WorkoutWorkWindowDraft(WorkMode.MaxWorkInTime, 2400, "AMRAP 40", reference)]
        };
    }
}
