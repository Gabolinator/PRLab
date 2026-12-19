using Fluxor;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;
using System.Collections.Immutable;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.Forms;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;


namespace PRLab.Management.Web.Components.Pages;

public abstract class EntityFormPageBase<TModel, TState> : ComponentBase, IDisposable where TModel : class
{
    protected TModel? OriginalModel { get; private set; }
    private ValidationMessageStore? serverMessages;
    private bool disposed;
    private bool isConfirming;

    [Inject]
    protected IState<TState> EntityState { get; set; } = default!;

    [Inject]
    protected IDispatcher Dispatcher { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IDialogService DialogService { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected TModel? FormModel { get; private set; }
    protected EditContext? FormEditContext { get; private set; }
    protected LoadingState SubmissionLoadingState { get; private set; } = LoadingState.Initial();
    protected bool IsSubmitting => SubmissionLoadingState.IsLoading;
    protected abstract EntityFormMode Mode { get; }
    protected abstract EntityPageDefinition PageDefinition { get; }
    protected abstract TModel CopyModel(TModel model);
    protected abstract string GetModelName(TModel model);
    protected abstract LoadingState GetSubmissionState(TState state);
    protected abstract ImmutableDictionary<string, ImmutableArray<string>> GetValidationErrors(TState state);
    protected abstract string? GetValidationField(string field);

    protected override void OnInitialized()
    {
        base.OnInitialized();
        EntityState.StateChanged += StateChanged;
    }

    public void Dispose()
    {
        disposed = true;
        EntityState.StateChanged -= StateChanged;
        ReleaseEditContext();
    }

    protected void InitializeForm(TModel model)
    {
        OriginalModel = CopyModel(model);
        ResetForm();
    }

    protected void ClearForm()
    {
        SubmissionLoadingState = LoadingState.Initial();
        OriginalModel = null;
        FormModel = null;
        ReleaseEditContext();
        FormEditContext = null;
    }

    protected void ResetForm()
    {
        if (OriginalModel is null || IsSubmitting)
        {
            return;
        }

        ReleaseEditContext();
        FormModel = CopyModel(OriginalModel);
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
                        string.Format(ManagementLabels.Messages.ConfirmUpdateMessage, GetModelName(FormModel)), ManagementLabels.Actions.SaveChanges) ||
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
        Navigation.NavigateTo(PageDefinition.Route);
    }

    protected abstract void DispatchSubmission(Guid requestId, TModel model);

    protected virtual void HandleDetailsState(TState state)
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

            var state = EntityState.Value;
            HandleDetailsState(state);
            HandleSubmissionState(state);
            StateHasChanged();
        });
    }

    private void HandleSubmissionState(TState state)
    {
        var loadingState = GetSubmissionState(state);
        if (loadingState.RequestId is not { } requestId || !SubmissionLoadingState.IsActiveRequest(requestId) || loadingState.IsLoading)
        {
            return;
        }

        SubmissionLoadingState = loadingState;
        if (loadingState.IsLoaded && loadingState.ErrorMessage is null)
        {
            Snackbar.Add(Mode == EntityFormMode.Create ? PageDefinition.CreatedMessage : PageDefinition.UpdatedMessage, Severity.Success);
            Navigation.NavigateTo(PageDefinition.Route);
            return;
        }

        ApplyServerValidation(state);
    }

    private void ApplyServerValidation(TState state)
    {
        if (FormModel is null || FormEditContext is null || serverMessages is null)
        {
            return;
        }

        var generalErrors = new List<string>();
        foreach (var error in GetValidationErrors(state))
        {
            var property = GetValidationField(error.Key.TrimStart('$', '.').ToLowerInvariant());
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

