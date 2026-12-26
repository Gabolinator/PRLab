using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Store.Import;

namespace PRLab.Management.Web.Tests.Store.Import;

public sealed class SeedImportReducersTests
{
    [Fact]
    public void WorkoutImportInvalidatesPendingListAndDetailRequests()
    {
        var id = Guid.NewGuid();
        var listRequest = new PRLab.Management.Web.Store.Workout.LoadWorkoutAction();
        var detailRequest = new PRLab.Management.Web.Store.Workout.LoadWorkoutDetailsAction(id);
        var state = PRLab.Management.Web.Store.Workout.WorkoutReducers.ReduceLoadWorkout(new(), listRequest);
        state = PRLab.Management.Web.Store.Workout.WorkoutReducers.ReduceLoadWorkoutDetails(state, detailRequest);
        state = PRLab.Management.Web.Store.Workout.WorkoutReducers.InvalidateAfterImport(state, new());
        state.DetailsId.Should().BeNull();
        state.Details.Should().BeNull();
        state.ListLoadingState.IsLoading.Should().BeFalse();
        state.DetailsLoadingState.IsLoading.Should().BeFalse();
        PRLab.Management.Web.Store.Workout.WorkoutReducers.ReduceLoadWorkoutSuccess(state, new(listRequest.RequestId, [])).Should().BeSameAs(state);
        PRLab.Management.Web.Store.Workout.WorkoutReducers.ReduceLoadWorkoutDetailsSuccess(state, new(detailRequest.RequestId, new() { Id = id })).Should().BeSameAs(state);
    }

    [Fact]
    public void PreviewSelectsOnlyImportableRowsAndChangingModeInvalidatesSelection()
    {
        var state = WithPreview(out var requestId);
        state.SelectedIds.Should().BeEquivalentTo(new[] { "create", "update", "same" });
        state = SeedImportReducers.Select(state, new SetImportSelectionAction("invalid", true));
        state.SelectedIds.Should().NotContain("invalid");
        state = SeedImportReducers.SelectAll(state, new SelectAllImportItemsAction(false));
        state.CanExecute.Should().BeFalse();
        state = SeedImportReducers.SelectAll(state, new SelectAllImportItemsAction(true));
        state.CanExecute.Should().BeTrue();
        var preview = state.Preview!;
        state = SeedImportReducers.SetMode(state, new SetImportModeAction(SeedImportMode.FullReseed));
        state.Preview.Should().BeNull();
        state.SelectedIds.Should().BeEmpty();
        SeedImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId, preview)).Should().BeSameAs(state);
    }

    [Fact]
    public void ExecutionUsesCurrentSelectionAndOnlyCommittedResultsCanBeExported()
    {
        var state = WithPreview(out var previewId);
        var execution = new ExecuteImportAction(Guid.NewGuid(), previewId, ["create"]);
        SeedImportReducers.Execute(state, execution).Should().BeSameAs(state);
        state = SeedImportReducers.SelectAll(state, new SelectAllImportItemsAction(false));
        state = SeedImportReducers.Select(state, new SetImportSelectionAction("create", true));
        state = SeedImportReducers.Execute(state, execution);
        state.ExecutionLoading.IsLoading.Should().BeTrue();
        SeedImportReducers.SetFile(state, new SetImportFileAction(null)).Should().BeSameAs(state);
        var id = Guid.NewGuid();
        var batch = new ImportBatch(true, [Row("create", ImportItemStatus.Create) with { PersistedId = id }, Row("update", ImportItemStatus.NotSelected)], []);
        state = SeedImportReducers.ExecuteSuccess(state, new ExecuteImportSuccessAction(execution.RequestId, batch));
        state.Preview.Should().BeNull();
        state.SelectedIds.Should().BeEmpty();
        state.Batch!.ExportableIds.Should().Equal(id);
        (batch with { Committed = false }).ExportableIds.Should().BeEmpty();
    }

    [Fact]
    public void CancelledPreviewCannotAcceptLateResults()
    {
        var state = WithPreview(out _);
        var preview = state.Preview!;
        var requestId = Guid.NewGuid();
        state = SeedImportReducers.Preview(state, new PreviewImportAction(requestId, default));
        state = SeedImportReducers.CancelPreview(state, new CancelImportPreviewAction());
        state.CanPreview.Should().BeTrue();
        state.SelectedIds.Should().BeEmpty();
        SeedImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId, preview)).Should().BeSameAs(state);
    }

    private static SeedImportState WithPreview(out Guid requestId)
    {
        var state = SeedImportReducers.Initialize(new SeedImportState(), new InitializeImportAction(EntityType.Equipment));
        state = SeedImportReducers.SetFile(state, new SetImportFileAction(new SeedImportFile("equipment.seed.json", "[]")));
        requestId = Guid.NewGuid();
        state = SeedImportReducers.Preview(state, new PreviewImportAction(requestId, default));
        return SeedImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId,
            new ImportPreview([Row("create", ImportItemStatus.Create), Row("update", ImportItemStatus.Update),
                Row("same", ImportItemStatus.Unchanged), Row("invalid", ImportItemStatus.Invalid),
                Row("conflict", ImportItemStatus.Conflict), Row("ignored", ImportItemStatus.Ignored)], [])));
    }

    private static ImportRow Row(string id, ImportItemStatus status) =>
        new(id, 0, id, id, "CreateOrUpdate", status, [], [], [], [], [], "{}", null);
}
