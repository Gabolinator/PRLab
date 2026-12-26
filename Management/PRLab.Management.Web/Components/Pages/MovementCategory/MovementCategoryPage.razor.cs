using PRLab.Management.Web.Common.Dialogs;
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
    private static readonly IReadOnlyList<GridSearchField<MovementCategoryGetDTO>> AllSearchFields =
    [
        new("name", category => [category.Name]),
        new("description", category => [category.Description?.Content]),
        new("baseCategory", category => [category.BaseCategory.ToString()]),
    ];

    protected override void OnInitialized()
    {
        base.OnInitialized();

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

        var loadingState = MovementCategoryState.Value.ListLoadingState;
        if (loadingState is { IsLoaded: false, IsLoading: false })
        {
            LoadMovementCategory();
        }
    }

    private Task ExportMovementCategoryAsync(IReadOnlyCollection<MovementCategoryGetDTO> selection) =>
        DialogService.ShowEntityExportAsync(PageDefinition, EntityType.MovementCategory, selection.Select(entity => entity.Id), PRLab.Common.Formatting.EntityExportFileNames.MovementCategory);

    private void ImportMovementCategory() => Navigation.NavigateTo(ManagementRoutes.Import.ForEntity(nameof(EntityType.MovementCategory), ManagementRoutes.MovementCategory.List));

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

    private Task DeleteMovementCategoryAsync(MovementCategoryGetDTO category) =>
        DeleteAsync(category.Id, category.Name, () => MovementCategoryState.Value.Items.Any(item => item.Id == category.Id));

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

    private void EditMovementCategory(MovementCategoryGetDTO category) => EditEntity(category.Id);

    private void ViewMovementCategory(MovementCategoryGetDTO category) => Navigation.NavigateTo(ManagementRoutes.MovementCategory.GetDetails(category.Id));
}

