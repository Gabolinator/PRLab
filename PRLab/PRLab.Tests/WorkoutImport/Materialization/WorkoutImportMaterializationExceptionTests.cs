using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Draft.Prescription;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.Prescription.Rest;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Workout;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Infrastructure.Utilities;
using PRLab.Infrastructure.WorkoutImport.Materialization;
using PRLab.Tests.InfrastructureTests;

namespace PRLab.Tests.WorkoutImport.Materialization;

public sealed class WorkoutImportMaterializationExceptionTests
{
    [Fact]
    public async Task UnassociatedBlockReturnsAnInvalidBlockIssue()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(database.Db, new PRLabLogger());
        var draft = new WorkoutImportDraft
        {
            Blocks = [new WorkoutBlockImportDraft { Name = "Metcon" }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidBlock, issue.Code);
        Assert.Equal(WorkoutImportMaterializationSeverity.Error, issue.Severity);
        Assert.Contains("could not be associated", issue.Message);
    }

    [Fact]
    public async Task UnknownExerciseReturnsAnExerciseNotFoundIssue()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(database.Db, new PRLabLogger());
        var draft = CreateAssociatedBlockDraft(WorkMode.FixedWork, new WorkoutStepImportDraft
        {
            SourceText = "bike",
            ExerciseName = "C2 Bike",
            ExerciseId = ExerciseId.New(),
            StepKind = WorkoutStepKind.Exercise
        });

        var result = await materializer.MaterializeAsync(draft, User.Admin());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.ExerciseNotFound, issue.Code);
        Assert.Contains("C2 Bike", issue.Message);
    }

    [Fact]
    public async Task InvalidRestReturnsAnInvalidPrescriptionIssue()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(database.Db, new PRLabLogger());
        var draft = CreateAssociatedBlockDraft(WorkMode.FixedWork, new WorkoutStepImportDraft
        {
            SourceText = "rest -5s",
            StepKind = WorkoutStepKind.Rest,
            Rest = new WorkoutRestImportDraft { Policy = RestPolicy.Fixed, Seconds = -5 }
        });

        var result = await materializer.MaterializeAsync(draft, User.Admin());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.InvalidPrescription, issue.Code);
        Assert.Contains("rest -5s", issue.Message);
        Assert.Contains("cannot be negative", issue.Message);
    }

    [Fact]
    public async Task UnimplementedMaterializationReturnsAnIssueAndCancellationPropagates()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(database.Db, new PRLabLogger());
        var draft = CreateAssociatedBlockDraft(WorkMode.MaxWorkInTime);
        var user = User.Admin();

        var result = await materializer.MaterializeAsync(draft, user);

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Contains(nameof(WorkMode.MaxWorkInTime), issue.Message);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => materializer.MaterializeAsync(draft, user, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task UnimplementedRowPrescriptionsReturnAnIssueWithTheSourceReference()
    {
        await using var database = await RepositoryTestDatabase.CreateAsync();
        var materializer = new WorkoutImportMaterializer(database.Db, new PRLabLogger());
        var draft = new WorkoutImportDraft
        {
            Rows = [new() { SourceText = "Back squat 3x5", SourceReference = "Sheet!D9" }]
        };

        var result = await materializer.MaterializeAsync(draft, User.Admin());

        Assert.False(result.IsSuccess);
        var issue = Assert.Single(result.Issues);
        Assert.Equal(WorkoutImportMaterializationIssueCode.NotImplemented, issue.Code);
        Assert.Contains("Sheet!D9", issue.Message);
    }

    private static WorkoutImportDraft CreateAssociatedBlockDraft(WorkMode mode, params WorkoutStepImportDraft[] steps)
    {
        const string name = "Test block";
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
                    Segments = [new() { Name = name, WorkMode = mode, WorkWindowSeconds = 60, Steps = steps }]
                }
            ]
        };
    }
}
