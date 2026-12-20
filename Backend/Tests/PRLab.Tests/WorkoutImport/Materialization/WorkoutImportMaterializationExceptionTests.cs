using FluentAssertions;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.Models.DB.Seeding.Catalog;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Catalog;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Common.Logging;
using PRLab.Infrastructure.WorkoutImport.Materialization;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializationExceptionTests
{
    public static TheoryData<WorkoutImportMaterializationIssueCode> IssueCodes
    {
        get
        {
            var data = new TheoryData<WorkoutImportMaterializationIssueCode>();
            foreach (var code in Enum.GetValues<WorkoutImportMaterializationIssueCode>())
            {
                data.Add(code);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(IssueCodes))]
    public void EachIssueCodeHasANamedFactoryThatPreservesExceptionDetails(WorkoutImportMaterializationIssueCode code)
    {
        const string message = "Materialization issue";
        var innerException = new InvalidOperationException("Underlying failure");
        var factory = typeof(WorkoutImportMaterializationException).GetMethod(
            code.ToString(),
            [typeof(string), typeof(Exception)]);

        Assert.NotNull(factory);
        Assert.True(factory.IsPublic && factory.IsStatic);
        var exception = Assert.IsType<WorkoutImportMaterializationException>(
            factory.Invoke(null, [message, Type.Missing]));
        var wrapped = Assert.IsType<WorkoutImportMaterializationException>(
            factory.Invoke(null, [message, innerException]));

        Assert.Equal(code, exception.Code);
        Assert.Equal(message, exception.Message);
        Assert.Null(exception.InnerException);
        Assert.Equal(code, wrapped.Code);
        Assert.Equal(message, wrapped.Message);
        Assert.Same(innerException, wrapped.InnerException);
    }

    [Fact]
    public async Task UnassociatedBlockReturnsAnInvalidBlockIssue()
    {
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());
        var catalogs = WorkoutImportTestCatalogs.CreateEmpty();
        var draft = new WorkoutImportDraft
        {
            Blocks = [new WorkoutBlockImportDraft { Name = "Metcon" }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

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

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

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

        await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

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

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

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

        var result = await materializer.MaterializeAsync(draft, user, catalogs, WorkoutImportTestCatalogs.CreateProvenance());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Contains(nameof(WorkMode.ForTime), issue.Message);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => materializer.MaterializeAsync(draft, user, catalogs, WorkoutImportTestCatalogs.CreateProvenance(), new CancellationToken(canceled: true)));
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

        var result = await materializer.MaterializeAsync(draft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidDraft, issue.Code);
        Assert.Contains("Sheet!D9", issue.Message);
    }

    [Theory]
    [InlineData(false, "Row 'Sheet!E2' has a 90-second time cap that requires segment scheduling.")]
    [InlineData(true, "Row 'Sheet!E2' has equipment 'Barbell' with no resolved exercise assignment.")]
    public async Task ReportsUnresolvedRowFeaturesBeforeBuildingSegments(bool hasEquipment, string message)
    {
        var origin = new WorkoutSemanticOrigin(
            new WorkoutSemanticSource("Training", "Sheet!E2", 0),
            new WorkoutScopeSemanticTarget(WorkoutSemanticScope.Row));
        var timeCap = new WorkoutTimeCapSemantic(origin, 90);
        var row = new WorkoutImportRowDraft
        {
            SourceText = "Training",
            SourceReference = "Sheet!E2",
            RowSemanticItems = hasEquipment ? [timeCap, new WorkoutEquipmentSemantic(origin, "Barbell")] : [timeCap]
        };
        var materializer = new WorkoutImportMaterializer(new PRLabLogger());

        var result = await materializer.MaterializeAsync(
            new WorkoutImportDraft { Rows = [row] }, User.Admin(), WorkoutImportTestCatalogs.CreateEmpty(), WorkoutImportTestCatalogs.CreateProvenance());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Equal(WorkoutImportMaterializationSeverity.Error, issue.Severity);
        Assert.Equal(message, issue.Message);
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

        var fixedWorkDraft = CreateAssociatedBlockDraft(WorkMode.FixedWork, selfPaced);
        var row = fixedWorkDraft.Rows.Single();
        var aggregateFailureDraft = fixedWorkDraft with
        {
            Blocks =
            [
                WorkoutBlockImportDraft.CreateFromRow(row, "Training",
                [
                    new() { Name = "Fixed work", WorkMode = WorkMode.FixedWork, Steps = [selfPaced] },
                    new() { Name = "For time", WorkMode = WorkMode.ForTime }
                ])
            ]
        };
        var validRest = new WorkoutStepImportDraft
        {
            SourceText = "Rest 5s",
            StepKind = WorkoutStepKind.Rest,
            Rest = new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = 5 }
        };

        var result = await materializer.MaterializeAsync(failingDraft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());
        var aggregateFailure = await materializer.MaterializeAsync(
            aggregateFailureDraft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());
        var fixedWorkResult = await materializer.MaterializeAsync(
            fixedWorkDraft, User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());
        var nextResult = await materializer.MaterializeAsync(
            CreateAssociatedBlockDraft(WorkMode.FixedWork, validRest), User.Admin(), catalogs, WorkoutImportTestCatalogs.CreateProvenance());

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
        result.IsSuccess.Should().BeFalse();
        result.MaterializedWorkout.Should().BeNull();
        nextResult.Status.Should().Be(WorkoutImportMaterializationStatus.Success);
        nextResult.Issues.Should().BeEmpty();
        nextResult.HasWarnings.Should().BeFalse();
        fixedWorkResult.Status.Should().Be(WorkoutImportMaterializationStatus.SuccessWithWarnings);
        fixedWorkResult.Issues.Should().ContainSingle().Which.Should().Be(result.Issues[1]);
        fixedWorkResult.MaterializedWorkout!.Blocks.Should().ContainSingle().Which.WorkoutBlock.Segments
            .Should().ContainSingle().Which.WorkMode.Should().Be(WorkMode.FixedWork);
        Assert.False(aggregateFailure.IsSuccess);
        aggregateFailure.MaterializedWorkout.Should().BeNull();
        Assert.Collection(aggregateFailure.Issues,
            error =>
            {
                Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, error.Code);
                Assert.Equal("ForTime segment materialization is not implemented.", error.Message);
                Assert.Equal(WorkoutImportMaterializationSeverity.Error, error.Severity);
            },
            warning => Assert.Equal(result.Issues[1], warning));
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
