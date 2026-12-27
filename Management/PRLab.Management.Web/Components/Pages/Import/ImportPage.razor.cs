using System.Collections.Immutable;
using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Dialogs;
using PRLab.Management.Web.Common.Import;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.Import;
using PRLab.Management.Web.Store.Import;

namespace PRLab.Management.Web.Components.Pages.Import;

public partial class ImportPage
{
    [Inject] private IState<EntityImportState> ImportState { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "entity")] public string? Entity { get; set; }
    [SupplyParameterFromQuery(Name = "from")] public string? Origin { get; set; }

    private EntityImportState State => ImportState.Value;
    private CancellationTokenSource? previewCancellation;
    private bool confirming;
    private bool analysisOpen;
    private bool analysisHandoff;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        var entity = Enum.TryParse<EntityType>(Entity, true, out var selected) && ImportTargets.Find(selected) is not null
            ? selected : ImportTargets.All.First().EntityType;
        Dispatcher.Dispatch(new InitializeImportAction(entity));
    }

    private void AnalysisHandoff(WorkoutReviewGenerationDTO generation)
    {
        if (generation.Json is null || generation.Preview is null) return;
        CancelPreview();
        analysisHandoff = true;
        Dispatcher.Dispatch(new AnalysisImportHandoffAction(new EntityImportFile("workouts.import.json", generation.Json),
            PRLab.Management.Web.Models.Import.Adapters.WorkoutImportAdapter.MapPreview(generation.Preview), Guid.NewGuid()));
    }

    private void AnalysisChanged()
    {
        if (!analysisHandoff) return;
        analysisHandoff = false;
        SetFile(null);
    }

    private void SetEntity(EntityType? entity)
    {
        if (State.EntityType == entity) return;
        CancelPreview();
        Dispatcher.Dispatch(new SetImportEntityAction(entity));
    }

    private void SetFile(EntityImportFile? file)
    {
        CancelPreview();
        Dispatcher.Dispatch(new SetImportFileAction(file));
    }

    private void SetMode(EntityImportMode mode)
    {
        if (State.Mode == mode) return;
        CancelPreview();
        Dispatcher.Dispatch(new SetImportModeAction(mode));
    }

    private void Preview()
    {
        if (!State.CanPreview || confirming)
        {
            return;
        }

        CancelPreview();
        previewCancellation = new CancellationTokenSource();
        Dispatcher.Dispatch(new PreviewImportAction(Guid.NewGuid(), previewCancellation.Token));
    }

    private void ChangeSelection((string ItemId, bool Selected) change) =>
        Dispatcher.Dispatch(new SetImportSelectionAction(change.ItemId, change.Selected));

    private void SelectAll(bool selected) => Dispatcher.Dispatch(new SelectAllImportItemsAction(selected));

    private async Task ConfirmAndExecuteAsync()
    {
        if (!State.CanExecute || confirming || State.PreviewLoading.RequestId is not Guid previewId)
        {
            return;
        }

        var ids = State.SelectedIds.ToImmutableArray();
        var mode = State.Mode;
        confirming = true;
        try
        {
            var confirmed = await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementTexts.Import.ConfirmTitle,
                $"Import {ids.Length} selected entries?", ManagementTexts.Actions.Import);
            if (!confirmed || !IsCurrent(previewId, ids, mode))
            {
                return;
            }

            if (mode == EntityImportMode.FullReseed &&
                !await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementTexts.Import.ConfirmFullTitle,
                    ManagementTexts.Import.ConfirmFullMessage, ManagementTexts.Import.ConfirmFull, confirmationColor: Color.Error))
            {
                return;
            }

            if (IsCurrent(previewId, ids, mode))
            {
                Dispatcher.Dispatch(new ExecuteImportAction(Guid.NewGuid(), previewId, ids));
            }
        }
        finally
        {
            confirming = false;
        }
    }

    private bool IsCurrent(Guid previewId, ImmutableArray<string> ids, EntityImportMode mode) =>
        State.CanExecute && State.PreviewLoading.RequestId == previewId && State.Mode == mode && State.SelectedIds.SetEquals(ids);

    private Task ExportImportedAsync()
    {
        var target = ImportTargets.Find(State.EntityType);
        return target is null || State.Batch is null ? Task.CompletedTask :
            DialogService.ShowEntityExportAsync(target.Page, target.EntityType, State.Batch.ExportableIds, target.ImportFileName);
    }

    private void Back()
    {
        CancelPreview();
        Navigation.NavigateTo(ManagementRoutes.Import.GetBackRoute(Origin));
    }

    private void CancelPreviewRequest()
    {
        CancelPreview();
        Dispatcher.Dispatch(new CancelImportPreviewAction());
    }

    private void CancelPreview()
    {
        previewCancellation?.Cancel();
        previewCancellation?.Dispose();
        previewCancellation = null;
    }
}
