using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.DataGrid;
using PRLab.Management.Web.Store.MovementCategory;

namespace PRLab.Management.Web.Components.Pages.MovementCategory;

public partial class MovementCategoryPage
{
    private readonly Dictionary<Guid, Guid> pendingVisibilityRequests = [];
    private readonly HashSet<Guid> confirmingDeletes = [];
    private readonly Dictionary<Guid, Guid> pendingDeletes = [];
    private static readonly IReadOnlyList<GridSearchField<MovementCategoryGetDTO>> SearchFields =
    [
        new("name", category => [category.Name]),
        new("description", category => [category.Description?.Content]),
        new("baseCategory", category => [category.BaseCategory.ToString()]),
    ];

    [Inject]
    private IState<MovementCategoryState> MovementCategoryState { get; set; } = default!;

    [Inject]
    private IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override void OnInitialized()
    {
        base.OnInitialized();

        SubscribeToAction<DeleteMovementCategorySuccessAction>(action =>
        {
            if (CompleteDelete(action.MovementCategoryId, action.RequestId))
                Snackbar.Add(ManagementPages.MovementCategory.Messages.Deleted, Severity.Success);
        });
        SubscribeToAction<DeleteMovementCategoryFailureAction>(action =>
        {
            if (CompleteDelete(action.MovementCategoryId, action.RequestId))
                Snackbar.Add(action.Error.Message, Severity.Error);
        });

        SubscribeToAction<ChangeMovementCategoryVisibilitySuccessAction>(action =>
        {
            if (CompleteVisibilityRequest(action.MovementCategoryId, action.RequestId))
            {
                Snackbar.Add(ManagementPages.MovementCategory.Messages.VisibilityUpdated, Severity.Success);
            }
        });
        SubscribeToAction<ChangeMovementCategoryVisibilityFailureAction>(action =>
        {
            if (CompleteVisibilityRequest(action.MovementCategoryId, action.RequestId))
            {
                Snackbar.Add(action.Error.Message, Severity.Error);
            }
        });

        var loadingState = MovementCategoryState.Value.MovementCategoryLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadMovementCategory();
        }
    }

    private void LoadMovementCategory() => Dispatcher.Dispatch(new LoadMovementCategoryAction());

    private void ChangeVisibility(MovementCategoryGetDTO category, VisibilityScope? visibility)
    {
        if (visibility is null || visibility == category.Visibility ||
            MovementCategoryState.Value.DeletionOperations.GetValueOrDefault(category.Id)?.IsLoading == true ||
            pendingVisibilityRequests.ContainsKey(category.Id) ||
            MovementCategoryState.Value.VisibilityOperations.GetValueOrDefault(category.Id)?.LoadingState.IsLoading == true)
        {
            return;
        }

        var action = new ChangeMovementCategoryVisibilityAction(category.Id, visibility.Value);
        pendingVisibilityRequests.Add(category.Id, action.RequestId);
        Dispatcher.Dispatch(action);
    }

    private async Task DeleteMovementCategoryAsync(MovementCategoryGetDTO category)
    {
        if (pendingDeletes.ContainsKey(category.Id) ||
            MovementCategoryState.Value.DeletionOperations.GetValueOrDefault(category.Id)?.IsLoading == true ||
            MovementCategoryState.Value.VisibilityOperations.GetValueOrDefault(category.Id)?.LoadingState.IsLoading == true ||
            !confirmingDeletes.Add(category.Id))
            return;

        try
        {
            if (!await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementLabels.Messages.ConfirmDeleteTitle,
                    ManagementPages.MovementCategory.Messages.GetConfirmDeleteMessage(category.Name), ManagementLabels.Actions.Delete,
                    confirmationColor: Color.Error))
                return;

            if (MovementCategoryState.Value.VisibilityOperations.GetValueOrDefault(category.Id)?.LoadingState.IsLoading == true ||
                !MovementCategoryState.Value.MovementCategories.Any(item => item.Id == category.Id))
                return;

            var action = new DeleteMovementCategoryAction(category.Id);
            pendingDeletes.Add(category.Id, action.RequestId);
            Dispatcher.Dispatch(action);
        }
        finally
        {
            confirmingDeletes.Remove(category.Id);
        }
    }

    private bool CompleteDelete(Guid id, Guid requestId) =>
        pendingDeletes.GetValueOrDefault(id) == requestId &&
        MovementCategoryState.Value.DeletionOperations.GetValueOrDefault(id)?.RequestId == requestId &&
        pendingDeletes.Remove(id);

    private bool CompleteVisibilityRequest(Guid categoryId, Guid requestId)
    {
        if (pendingVisibilityRequests.GetValueOrDefault(categoryId) != requestId ||
            MovementCategoryState.Value.VisibilityOperations.GetValueOrDefault(categoryId)?.LoadingState.RequestId != requestId)
        {
            return false;
        }

        return pendingVisibilityRequests.Remove(categoryId);
    }

    private void CreateMovementCategory() => Navigation.NavigateTo(ManagementRoutes.MovementCategory.Create);

    private void EditMovementCategory(MovementCategoryGetDTO category) => Navigation.NavigateTo(ManagementRoutes.MovementCategory.GetEdit(category.Id));

    private void ViewMovementCategory(MovementCategoryGetDTO category) => Navigation.NavigateTo(ManagementRoutes.MovementCategory.GetDetails(category.Id));
}

