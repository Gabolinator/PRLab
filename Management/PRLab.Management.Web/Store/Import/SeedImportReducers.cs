using System.Collections.Immutable;
using Fluxor;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Import;

public static class SeedImportReducers
{
    [ReducerMethod]
    public static SeedImportState Initialize(SeedImportState state, InitializeImportAction action) =>
        state.ExecutionLoading.IsLoading ? state : new SeedImportState { EntityType = action.EntityType };

    [ReducerMethod]
    public static SeedImportState SetEntity(SeedImportState state, SetImportEntityAction action) =>
        state.ExecutionLoading.IsLoading || state.EntityType == action.EntityType
            ? state : Invalidate(state with { EntityType = action.EntityType });

    [ReducerMethod]
    public static SeedImportState SetFile(SeedImportState state, SetImportFileAction action) =>
        state.ExecutionLoading.IsLoading ? state : Invalidate(state with { File = action.File });

    [ReducerMethod]
    public static SeedImportState SetMode(SeedImportState state, SetImportModeAction action) =>
        state.ExecutionLoading.IsLoading || state.Mode == action.Mode
            ? state : Invalidate(state with { Mode = action.Mode });

    [ReducerMethod]
    public static SeedImportState Select(SeedImportState state, SetImportSelectionAction action)
    {
        if (state.ExecutionLoading.IsLoading || state.Preview?.Items.Any(row => row.ItemId == action.ItemId && row.CanSelect) != true)
        {
            return state;
        }

        return state with { SelectedIds = action.Selected ? state.SelectedIds.Add(action.ItemId) : state.SelectedIds.Remove(action.ItemId) };
    }

    [ReducerMethod]
    public static SeedImportState SelectAll(SeedImportState state, SelectAllImportItemsAction action) =>
        state.ExecutionLoading.IsLoading || state.Preview is null ? state : state with
        {
            SelectedIds = action.Selected
                ? state.Preview.Items.Where(row => row.CanSelect).Select(row => row.ItemId).ToImmutableHashSet()
                : ImmutableHashSet<string>.Empty
        };

    [ReducerMethod]
    public static SeedImportState Preview(SeedImportState state, PreviewImportAction action) =>
        !state.CanPreview || !state.PreviewLoading.CanStart(action.RequestId) ? state :
            Invalidate(state) with { PreviewLoading = LoadingState.Loading(action.RequestId) };

    [ReducerMethod]
    public static SeedImportState CancelPreview(SeedImportState state, CancelImportPreviewAction action) =>
        state.PreviewLoading.IsLoading ? Invalidate(state) : state;

    [ReducerMethod]
    public static SeedImportState PreviewSuccess(SeedImportState state, PreviewImportSuccessAction action) =>
        !state.PreviewLoading.IsActiveRequest(action.RequestId) ? state : state with
        {
            PreviewLoading = LoadingState.Success(action.RequestId),
            Preview = action.Preview,
            SelectedIds = action.Preview.Items.Where(row => row.CanSelect).Select(row => row.ItemId).ToImmutableHashSet()
        };

    [ReducerMethod]
    public static SeedImportState PreviewFailure(SeedImportState state, PreviewImportFailureAction action) =>
        !state.PreviewLoading.IsActiveRequest(action.RequestId) ? state : state with
        {
            PreviewLoading = LoadingState.Failure(action.RequestId, action.Error.Message),
            Error = action.Error
        };

    [ReducerMethod]
    public static SeedImportState Execute(SeedImportState state, ExecuteImportAction action) =>
        !state.CanExecute || state.PreviewLoading.RequestId != action.PreviewRequestId ||
        !state.SelectedIds.SetEquals(action.SelectedIds) || !state.ExecutionLoading.CanStart(action.RequestId)
            ? state : state with { ExecutionLoading = LoadingState.Loading(action.RequestId), Batch = null, Error = null };

    [ReducerMethod]
    public static SeedImportState ExecuteSuccess(SeedImportState state, ExecuteImportSuccessAction action) =>
        !state.ExecutionLoading.IsActiveRequest(action.RequestId) ? state : Invalidate(state) with
        {
            Batch = action.Batch,
            ExecutionLoading = LoadingState.Success(action.RequestId)
        };

    [ReducerMethod]
    public static SeedImportState ExecuteFailure(SeedImportState state, ExecuteImportFailureAction action) =>
        !state.ExecutionLoading.IsActiveRequest(action.RequestId) ? state : Invalidate(state) with
        {
            ExecutionLoading = LoadingState.Failure(action.RequestId, action.Error.Message),
            Error = action.Error
        };

    private static SeedImportState Invalidate(SeedImportState state) => state with
    {
        Preview = null, Batch = null, SelectedIds = ImmutableHashSet<string>.Empty,
        PreviewLoading = LoadingState.Initial(), ExecutionLoading = LoadingState.Initial(), Error = null
    };
}
