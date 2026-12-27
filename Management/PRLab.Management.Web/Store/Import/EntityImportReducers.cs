using PRLab.ApiClient.Management;
using System.Collections.Immutable;
using Fluxor;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Import;

public static class EntityImportReducers
{
    [ReducerMethod]
    public static EntityImportState Initialize(EntityImportState state, InitializeImportAction action) =>
        state.ExecutionLoading.IsLoading ? state : new EntityImportState { EntityType = action.EntityType };

    [ReducerMethod]
    public static EntityImportState SetEntity(EntityImportState state, SetImportEntityAction action) =>
        state.ExecutionLoading.IsLoading || state.EntityType == action.EntityType
            ? state : Invalidate(state with { EntityType = action.EntityType });

    [ReducerMethod]
    public static EntityImportState SetFile(EntityImportState state, SetImportFileAction action) =>
        state.ExecutionLoading.IsLoading ? state : Invalidate(state with { File = action.File });

    [ReducerMethod]
    public static EntityImportState SetMode(EntityImportState state, SetImportModeAction action) =>
        state.ExecutionLoading.IsLoading || state.Mode == action.Mode
            ? state : Invalidate(state with { Mode = action.Mode });

    [ReducerMethod]
    public static EntityImportState Select(EntityImportState state, SetImportSelectionAction action)
    {
        if (state.ExecutionLoading.IsLoading || state.Preview?.Items.Any(row => row.ItemId == action.ItemId && row.CanSelect) != true)
        {
            return state;
        }

        return state with { SelectedIds = action.Selected ? state.SelectedIds.Add(action.ItemId) : state.SelectedIds.Remove(action.ItemId) };
    }

    [ReducerMethod]
    public static EntityImportState SelectAll(EntityImportState state, SelectAllImportItemsAction action) =>
        state.ExecutionLoading.IsLoading || state.Preview is null ? state : state with
        {
            SelectedIds = action.Selected
                ? state.Preview.Items.Where(row => row.CanSelect).Select(row => row.ItemId).ToImmutableHashSet()
                : ImmutableHashSet<string>.Empty
        };

    [ReducerMethod]
    public static EntityImportState Preview(EntityImportState state, PreviewImportAction action) =>
        !state.CanPreview || !state.PreviewLoading.CanStart(action.RequestId) ? state :
            Invalidate(state) with { PreviewLoading = LoadingState.Loading(action.RequestId) };

    [ReducerMethod]
    public static EntityImportState CancelPreview(EntityImportState state, CancelImportPreviewAction action) =>
        state.PreviewLoading.IsLoading ? Invalidate(state) : state;

    [ReducerMethod]
    public static EntityImportState PreviewSuccess(EntityImportState state, PreviewImportSuccessAction action) =>
        !state.PreviewLoading.IsActiveRequest(action.RequestId) ? state : state with
        {
            PreviewLoading = LoadingState.Success(action.RequestId),
            Preview = action.Preview,
            SelectedIds = action.Preview.Items.Where(row => row.CanSelect).Select(row => row.ItemId).ToImmutableHashSet()
        };

    [ReducerMethod]
    public static EntityImportState PreviewFailure(EntityImportState state, PreviewImportFailureAction action) =>
        !state.PreviewLoading.IsActiveRequest(action.RequestId) ? state : state with
        {
            PreviewLoading = LoadingState.Failure(action.RequestId, action.Error.Message),
            Error = action.Error
        };

    [ReducerMethod]
    public static EntityImportState Execute(EntityImportState state, ExecuteImportAction action) =>
        !state.CanExecute || state.PreviewLoading.RequestId != action.PreviewRequestId ||
        !state.SelectedIds.SetEquals(action.SelectedIds) || !state.ExecutionLoading.CanStart(action.RequestId)
            ? state : state with { ExecutionLoading = LoadingState.Loading(action.RequestId), Batch = null, Error = null };

    [ReducerMethod]
    public static EntityImportState ExecuteSuccess(EntityImportState state, ExecuteImportSuccessAction action) =>
        !state.ExecutionLoading.IsActiveRequest(action.RequestId) ? state : Invalidate(state) with
        {
            Batch = action.Batch,
            ExecutionLoading = LoadingState.Success(action.RequestId)
        };

    [ReducerMethod]
    public static EntityImportState ExecuteFailure(EntityImportState state, ExecuteImportFailureAction action) =>
        !state.ExecutionLoading.IsActiveRequest(action.RequestId) ? state : Invalidate(state) with
        {
            ExecutionLoading = LoadingState.Failure(action.RequestId, action.Error.Message),
            Error = action.Error
        };

    [ReducerMethod]
    public static EntityImportState AnalysisHandoff(EntityImportState state, AnalysisImportHandoffAction action) =>
        state.ExecutionLoading.IsLoading ? state : Invalidate(state) with
        {
            EntityType = EntityType.Workout, File = action.File, Mode = EntityImportMode.RespectDocumentOperations,
            Preview = action.Preview, PreviewLoading = LoadingState.Success(action.RequestId),
            SelectedIds = action.Preview.Items.Where(row => row.CanSelect).Select(row => row.ItemId).ToImmutableHashSet()
        };

    private static EntityImportState Invalidate(EntityImportState state) => state with
    {
        Preview = null, Batch = null, SelectedIds = ImmutableHashSet<string>.Empty,
        PreviewLoading = LoadingState.Initial(), ExecutionLoading = LoadingState.Initial(), Error = null
    };
}
