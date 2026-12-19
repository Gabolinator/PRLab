using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Forms.Equipment;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Components.Pages.Equipment;

public abstract class EquipmentFormPageBase : ComponentBase, IDisposable
{
    private EquipmentFormModel? originalModel;
    private ValidationMessageStore? serverMessages;
    private bool disposed;
    private bool isConfirming;

    [Inject]
    protected IState<EquipmentState> EquipmentState { get; set; } = default!;

    [Inject]
    protected IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected EquipmentFormModel? FormModel { get; private set; }
    protected EditContext? FormEditContext { get; private set; }
    protected LoadingState SubmissionLoadingState { get; private set; } = LoadingState.Initial();
    protected bool IsSubmitting => SubmissionLoadingState.IsLoading;
    protected abstract EntityFormMode Mode { get; }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        EquipmentState.StateChanged += StateChanged;
    }

    public void Dispose()
    {
        disposed = true;
        EquipmentState.StateChanged -= StateChanged;
        ReleaseEditContext();
    }

    protected void InitializeForm(EquipmentFormModel model)
    {
        originalModel = model.Copy();
        ResetForm();
    }

    protected void UpdateReadOnlyVisibility(VisibilityScope visibility)
    {
        if (Mode == EntityFormMode.Edit && originalModel is not null && FormModel is not null)
        {
            originalModel.Visibility = visibility;
            FormModel.Visibility = visibility;
        }
    }

    protected void ClearForm()
    {
        SubmissionLoadingState = LoadingState.Initial();
        originalModel = null;
        FormModel = null;
        ReleaseEditContext();
        FormEditContext = null;
    }

    protected void ResetForm()
    {
        if (originalModel is null || IsSubmitting)
        {
            return;
        }

        ReleaseEditContext();
        FormModel = originalModel.Copy();
        FormEditContext = new EditContext(FormModel);
        serverMessages = new ValidationMessageStore(FormEditContext);
        FormEditContext.OnFieldChanged += FieldChanged;
        FormEditContext.OnValidationRequested += ValidationRequested;
        SubmissionLoadingState = LoadingState.Initial();
    }

    protected async Task SubmitAsync(EditContext context)
    {
        if (IsSubmitting || isConfirming || FormModel is null || context != FormEditContext)
        {
            return;
        }

        if (Mode == EntityFormMode.Edit)
        {
            isConfirming = true;
            try
            {
                if (!await PRLabConfirmationDialog.ShowAsync(DialogService, ManagementLabels.Messages.ConfirmUpdateTitle,
                        string.Format(ManagementLabels.Messages.ConfirmUpdateMessage, FormModel.Name), ManagementLabels.Actions.SaveChanges) ||
                    disposed || context != FormEditContext || IsSubmitting)
                    return;
            }
            finally
            {
                isConfirming = false;
            }
        }

        var requestId = Guid.NewGuid();
        SubmissionLoadingState = LoadingState.Loading(requestId);
        DispatchSubmission(requestId, FormModel);
    }

    protected async Task CancelAsync()
    {
        if (IsSubmitting)
        {
            return;
        }

        var context = FormEditContext;
        if (context?.IsModified() == true)
        {
            var confirmed = await DialogService.ShowMessageBox(
                ManagementLabels.Messages.UnsavedChangesTitle,
                ManagementLabels.Messages.UnsavedChanges,
                yesText: ManagementLabels.Actions.Discard,
                cancelText: ManagementLabels.Actions.Cancel);
            if (confirmed != true || disposed || context != FormEditContext || IsSubmitting)
            {
                return;
            }
        }

        ResetForm();
        Navigation.NavigateTo(ManagementRoutes.Equipment.List);
    }

    protected abstract void DispatchSubmission(Guid requestId, EquipmentFormModel model);

    protected virtual void HandleDetailsState(EquipmentState state)
    {
    }

    private void StateChanged(object? sender, EventArgs args)
    {
        _ = InvokeAsync(() =>
        {
            if (disposed)
            {
                return;
            }

            var state = EquipmentState.Value;
            HandleDetailsState(state);
            HandleSubmissionState(state);
            StateHasChanged();
        });
    }

    private void HandleSubmissionState(EquipmentState state)
    {
        var loadingState = state.EquipmentSubmissionState;
        if (loadingState.RequestId is not { } requestId || !SubmissionLoadingState.IsActiveRequest(requestId) || loadingState.IsLoading)
        {
            return;
        }

        SubmissionLoadingState = loadingState;
        if (loadingState.IsLoaded && loadingState.ErrorMessage is null)
        {
            Snackbar.Add(Mode == EntityFormMode.Create ? ManagementPages.Equipment.CreatedMessage : ManagementPages.Equipment.UpdatedMessage, Severity.Success);
            Navigation.NavigateTo(ManagementRoutes.Equipment.List);
            return;
        }

        ApplyServerValidation(state);
    }

    private void ApplyServerValidation(EquipmentState state)
    {
        if (FormModel is null || FormEditContext is null || serverMessages is null)
        {
            return;
        }

        var generalErrors = new List<string>();
        foreach (var error in state.SubmissionValidationErrors)
        {
            var property = error.Key.TrimStart('$', '.').ToLowerInvariant() switch
            {
                "name" => nameof(EquipmentFormModel.Name),
                "descriptor" or "descriptor.content" or "description" or "description.content" => nameof(EquipmentFormModel.Description),
                "visibilityscope" => nameof(EquipmentFormModel.Visibility),
                "aliases" => nameof(EquipmentFormModel.Aliases),
                var field when field.StartsWith("aliases[", StringComparison.Ordinal) => nameof(EquipmentFormModel.Aliases),
                _ => null
            };
            if (property is null)
            {
                generalErrors.AddRange(error.Value);
            }
            else
            {
                serverMessages.Add(new FieldIdentifier(FormModel, property), error.Value);
            }
        }

        if (generalErrors.Count > 0)
        {
            SubmissionLoadingState = LoadingState.Failure(
                SubmissionLoadingState.RequestId!.Value,
                string.Join(" ", generalErrors.Prepend(SubmissionLoadingState.ErrorMessage)));
        }

        FormEditContext.NotifyValidationStateChanged();
    }

    private void FieldChanged(object? sender, FieldChangedEventArgs args)
    {
        serverMessages?.Clear(args.FieldIdentifier);
        ClearSubmissionError();
        FormEditContext?.NotifyValidationStateChanged();
    }

    private void ValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        serverMessages?.Clear();
        ClearSubmissionError();
    }

    private void ClearSubmissionError()
    {
        if (SubmissionLoadingState.ErrorMessage is not null)
        {
            SubmissionLoadingState = LoadingState.Initial();
            _ = InvokeAsync(StateHasChanged);
        }
    }

    private void ReleaseEditContext()
    {
        if (FormEditContext is not null)
        {
            FormEditContext.OnFieldChanged -= FieldChanged;
            FormEditContext.OnValidationRequested -= ValidationRequested;
        }

        serverMessages = null;
    }
}
