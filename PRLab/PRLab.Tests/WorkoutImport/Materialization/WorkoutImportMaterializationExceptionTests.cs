using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Materialization;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializationExceptionTests
{
    [Fact]
    public async Task UnassociatedBlockReturnsAnInvalidBlockIssue()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = new WorkoutImportDraft
        {
            Blocks = [new WorkoutBlockImportDraft { Name = "Metcon" }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidBlock, issue.Code);
        Assert.Equal(WorkoutImportMaterializationSeverity.Error, issue.Severity);
        Assert.Contains("could not be associated", issue.Message);
    }

    [Fact]
    public async Task UnknownExerciseReturnsAnExerciseNotFoundIssue()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = CreateAssociatedBlockDraft(WorkMode.FixedWork, new WorkoutStepImportDraft
        {
            SourceText = "bike",
            ExerciseName = "C2 Bike",
            ExerciseId = ExerciseId.New(),
            StepKind = WorkoutStepKind.Exercise
        });

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.ExerciseNotFound, issue.Code);
        Assert.Contains("C2 Bike", issue.Message);
    }

    [Fact]
    public async Task ResolvesExerciseFromSuppliedCatalogBeforeBuildingItsPrescription()
    {
        var exercise = Exercise.NewBuiltIn("C2 Bike", "Indoor bike");
        var exerciseCatalog = new RecordingExerciseCatalog(new EntityCatalog<ExerciseId, Exercise>(
            [exercise],
            item => item.Id,
            item => item.NameKey));
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty() with { Exercises = exerciseCatalog };
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var draft = CreateAssociatedBlockDraft(WorkMode.FixedWork, new WorkoutStepImportDraft
        {
            SourceText = "bike",
            ExerciseId = exercise.Id,
            StepKind = WorkoutStepKind.Exercise
        });

        await materializer.MaterializeAsync(draft, User.Admin(), catalogs);

        Assert.Same(exercise, Assert.Single(exerciseCatalog.ResolvedExercises));
    }

    [Fact]
    public async Task InvalidRestReturnsAnInvalidPrescriptionIssue()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = CreateAssociatedBlockDraft(WorkMode.FixedWork, new WorkoutStepImportDraft
        {
            SourceText = "rest -5s",
            StepKind = WorkoutStepKind.Rest,
            Rest = new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = -5 }
        });

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidPrescription, issue.Code);
        Assert.Contains("rest -5s", issue.Message);
        Assert.Contains("cannot be negative", issue.Message);
    }

    [Fact]
    public async Task UnimplementedMaterializationReturnsAnIssueAndCancellationPropagates()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = CreateAssociatedBlockDraft(WorkMode.ForTime);
        var user = User.Admin();

        var result = await materializer.MaterializeAsync(draft, user, catalogs);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Contains(nameof(WorkMode.ForTime), issue.Message);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => materializer.MaterializeAsync(draft, user, catalogs, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task RowsWithoutExecutableStepsReturnAnIssueWithTheSourceReference()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = new WorkoutImportDraft
        {
            Rows = [new() { SourceText = "Back squat 3x5", SourceReference = "Sheet!D9" }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidDraft, issue.Code);
        Assert.Contains("Sheet!D9", issue.Message);
    }

    [Fact]
    public async Task DeduplicatesWarningsBeforeALaterFailureAndIsolatesMaterializationCalls()
    {
        var exercise = Exercise.NewBuiltIn("Squat", "Fixture");
        var catalogs = WorkoutImportTestCatalogs.Create([exercise]);
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var selfPaced = new WorkoutStepImportDraft
        {
            SourceText = "Squat own time",
            ExerciseId = exercise.Id,
            StepKind = WorkoutStepKind.Exercise,
            Cadence = WorkoutCadenceImportDraft.Create(null, true)
        };
        var invalidRest = new WorkoutStepImportDraft { SourceText = "Unspecified rest", StepKind = WorkoutStepKind.Rest };
        var failingDraft = new WorkoutImportDraft
        {
            Rows = [new() { SourceText = "Training", SourceReference = "Sheet!E2", Steps = [selfPaced, selfPaced, invalidRest] }]
        };

        var result = await materializer.MaterializeAsync(failingDraft, User.Admin(), catalogs);
        var nextResult = await materializer.MaterializeAsync(new WorkoutImportDraft(), User.Admin(), catalogs);

        Assert.Collection(result.Issues,
            error =>
            {
                Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidPrescription, error.Code);
                Assert.Contains("requires a rest prescription", error.Message);
            },
            warning =>
            {
                Assert.Equal(WorkoutImportMaterializationSeverity.Warning, warning.Severity);
                Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, warning.Code);
                Assert.Equal("'Squat': the domain uses unscheduled timing and cannot store explicit self-paced intent.", warning.Message);
            });
        Assert.False(nextResult.HasWarnings);
    }

    private static WorkoutImportDraft CreateAssociatedBlockDraft(WorkMode mode, params WorkoutStepImportDraft[] steps)
    {
        const string name = "Test block";
        if (mode == WorkMode.FixedWork)
        {
            return new WorkoutImportDraft
            {
                Rows = [new() { SourceText = name, SourceReference = "Sheet!E2", Steps = steps }]
            };
        }

        return new WorkoutImportDraft
        {
            Rows =
            [
                new()
                {
                    SourceText = name,
                    SourceReference = "Sheet!E2",
                    WorkWindows = [new WorkoutWorkWindowDraft(mode, 60, name, "Sheet!E2")]
                }
            ],
            Blocks =
            [
                new()
                {
                    Name = name,
                    SourceRowReference = "Sheet!E2",
                    Segments = [new() { Name = name, WorkMode = mode, WorkWindowSeconds = 60, Steps = steps }]
                }
            ]
        };
    }

    private sealed class RecordingExerciseCatalog(EntityCatalog<ExerciseId, Exercise> catalog) : ExerciseSeedCatalog(catalog)
    {
        public List<Exercise> ResolvedExercises { get; } = [];

        public override Exercise GetRequiredById(ExerciseId id)
        {
            var exercise = base.GetRequiredById(id);
            ResolvedExercises.Add(exercise);
            return exercise;
        }
    }
}
