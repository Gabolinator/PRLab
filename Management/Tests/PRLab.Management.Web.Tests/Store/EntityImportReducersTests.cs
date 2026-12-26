using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Store.Import;

namespace PRLab.Management.Web.Tests.Store.Import;

public sealed class EntityImportReducersTests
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
        state = EntityImportReducers.Select(state, new SetImportSelectionAction("invalid", true));
        state.SelectedIds.Should().NotContain("invalid");
        state = EntityImportReducers.SelectAll(state, new SelectAllImportItemsAction(false));
        state.CanExecute.Should().BeFalse();
        state = EntityImportReducers.SelectAll(state, new SelectAllImportItemsAction(true));
        state.CanExecute.Should().BeTrue();
        var preview = state.Preview!;
        state = EntityImportReducers.SetMode(state, new SetImportModeAction(EntityImportMode.FullReseed));
        state.Preview.Should().BeNull();
        state.SelectedIds.Should().BeEmpty();
        EntityImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId, preview)).Should().BeSameAs(state);
    }

    [Fact]
    public void ExecutionUsesCurrentSelectionAndOnlyCommittedResultsCanBeExported()
    {
        var state = WithPreview(out var previewId);
        var execution = new ExecuteImportAction(Guid.NewGuid(), previewId, ["create"]);
        EntityImportReducers.Execute(state, execution).Should().BeSameAs(state);
        state = EntityImportReducers.SelectAll(state, new SelectAllImportItemsAction(false));
        state = EntityImportReducers.Select(state, new SetImportSelectionAction("create", true));
        state = EntityImportReducers.Execute(state, execution);
        state.ExecutionLoading.IsLoading.Should().BeTrue();
        EntityImportReducers.SetFile(state, new SetImportFileAction(null)).Should().BeSameAs(state);
        var id = Guid.NewGuid();
        var batch = new ImportBatch(true, [Row("create", ImportItemStatus.Create) with { PersistedId = id }, Row("update", ImportItemStatus.NotSelected)], []);
        state = EntityImportReducers.ExecuteSuccess(state, new ExecuteImportSuccessAction(execution.RequestId, batch));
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
        state = EntityImportReducers.Preview(state, new PreviewImportAction(requestId, default));
        state = EntityImportReducers.CancelPreview(state, new CancelImportPreviewAction());
        state.CanPreview.Should().BeTrue();
        state.SelectedIds.Should().BeEmpty();
        EntityImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId, preview)).Should().BeSameAs(state);
    }

    private static EntityImportState WithPreview(out Guid requestId)
    {
        var state = EntityImportReducers.Initialize(new EntityImportState(), new InitializeImportAction(EntityType.Equipment));
        state = EntityImportReducers.SetFile(state, new SetImportFileAction(new EntityImportFile("equipment.seed.json", "[]")));
        requestId = Guid.NewGuid();
        state = EntityImportReducers.Preview(state, new PreviewImportAction(requestId, default));
        return EntityImportReducers.PreviewSuccess(state, new PreviewImportSuccessAction(requestId,
            new ImportPreview([Row("create", ImportItemStatus.Create), Row("update", ImportItemStatus.Update),
                Row("same", ImportItemStatus.Unchanged), Row("invalid", ImportItemStatus.Invalid),
                Row("conflict", ImportItemStatus.Conflict), Row("ignored", ImportItemStatus.Ignored)], [])));
    }

    private static ImportRow Row(string id, ImportItemStatus status) =>
        new(id, 0, id, id, "CreateOrUpdate", status, [], [], [], [], [], "{}", null);
}
