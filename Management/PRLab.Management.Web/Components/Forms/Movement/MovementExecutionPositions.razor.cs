using Fluxor;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Mappers;
using PRLab.Management.Web.Models.Forms.Movement;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Movement;

namespace PRLab.Management.Web.Components.Forms.Movement;

public partial class MovementExecutionPositions
{
    private Guid? movementId;
    private Guid? positionId;
    private Guid? pendingRequestId;
    private MovementPositionFormModel? editor;
    private string? errorMessage;
    private bool confirming;

    [Inject] private IState<MovementState> State { get; set; } = default!;
    [Inject] private IDispatcher Dispatcher { get; set; } = default!;
    [Inject] private IDialogService DialogService { get; set; } = default!;
    [Inject] private ISnackbar Snackbar { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Parameter, EditorRequired] public MovementGetDTO Movement { get; set; } = default!;
    [Parameter] public EventCallback OnRefresh { get; set; }
    [Parameter] public bool Disabled { get; set; }

    private LoadingState? Operation => State.Value.PositionOperations.GetValueOrDefault(Movement.Id);
    private bool IsBusy => Disabled || confirming || pendingRequestId.HasValue || Operation?.IsLoading == true ||
        State.Value.DeletionOperations.GetValueOrDefault(Movement.Id)?.IsLoading == true;
    private string? DisplayError => errorMessage;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        SubscribeToAction<MovementPositionSuccessAction>(action =>
        {
            if (!Matches(action.MovementId, action.RequestId)) return;
            pendingRequestId = null;
            CloseEditor();
            Snackbar.Add("Execution positions updated.", Severity.Success);
            _ = InvokeAsync(() => OnRefresh.InvokeAsync());
        });
        SubscribeToAction<MovementPositionFailureAction>(action =>
        {
            if (!Matches(action.MovementId, action.RequestId)) return;
            pendingRequestId = null;
            errorMessage = action.Error.Message;
            _ = InvokeAsync(StateHasChanged);
        });
    }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (movementId != Movement.Id)
        {
            movementId = Movement.Id;
            pendingRequestId = null;
            confirming = false;
            CloseEditor();
        }
    }

    private bool Matches(Guid id, Guid requestId) =>
        id == Movement.Id && pendingRequestId == requestId && Operation?.RequestId == requestId;

    private void CreatePosition()
    {
        positionId = null;
        editor = new();
        ClearError();
    }

    private void EditPosition(MovementExecutionPositionGetDTO position)
    {
        positionId = position.Id;
        editor = MovementMapper.FromPosition(position);
        ClearError();
    }

    private void CloseEditor()
    {
        editor = null;
        positionId = null;
        ClearError();
    }

    private void ClearError() => errorMessage = null;

    private async Task SaveAsync()
    {
        if (IsBusy || editor is null) return;
        if (!editor.IsValid() || (Movement.ExecutionPositions ?? []).Any(position =>
                position.Id != positionId && StringNormalization.NormalizeNameKey(position.Name) == StringNormalization.NormalizeNameKey(editor.Name)))
        {
            errorMessage = "Enter a valid, unique execution position name and classification.";
            return;
        }
        var id = Movement.Id;
        var currentEditor = editor;
        if (positionId.HasValue && !await ConfirmAsync(ManagementLabels.Messages.ConfirmUpdateTitle,
            string.Format(ManagementLabels.Messages.ConfirmUpdateMessage, editor.Name), ManagementLabels.Actions.SaveChanges)) return;
        if (id != Movement.Id || currentEditor != editor || IsBusy) return;
        var action = new SaveMovementPositionAction(id, positionId, MovementMapper.ToPositionDto(editor));
        Dispatch(action, action.RequestId);
    }

    private async Task DeleteAsync(MovementExecutionPositionGetDTO position)
    {
        if (IsBusy) return;
        var id = Movement.Id;
        if (!await ConfirmAsync(ManagementLabels.Messages.ConfirmDeleteTitle, $"Delete execution position '{position.Name}'?",
                ManagementLabels.Actions.Delete, Color.Error) || id != Movement.Id || IsBusy) return;
        var action = new DeleteMovementPositionAction(id, position.Id);
        Dispatch(action, action.RequestId);
    }

    private Guid? GetDefaultPosition(RepPositionExecutionIntent intent) =>
        Movement.DefaultExecutionPositions?.FirstOrDefault(entry => entry.Intent == intent)?.PositionId;

    private static bool Supports(MovementExecutionPositionGetDTO position, RepPositionExecutionIntent intent) =>
        intent == RepPositionExecutionIntent.Pause ? position.SupportsPause : position.SupportsIsometricHold;

    private async Task ChangeDefaultAsync(RepPositionExecutionIntent intent, Guid? position)
    {
        if (IsBusy || position == GetDefaultPosition(intent)) return;
        var id = Movement.Id;
        if (!await ConfirmAsync(ManagementLabels.Messages.ConfirmUpdateTitle, $"Change the default {intent} position?",
                ManagementLabels.Actions.SaveChanges) || id != Movement.Id || IsBusy) return;
        var action = new ChangeMovementDefaultPositionAction(id, intent, position);
        Dispatch(action, action.RequestId);
    }

    private async Task<bool> ConfirmAsync(string title, string message, string label, Color color = Color.Primary)
    {
        var originatingUri = Navigation.Uri;
        confirming = true;
        try
        {
            return await PRLabConfirmationDialog.ShowAsync(DialogService, title, message, label, confirmationColor: color) &&
                Navigation.Uri == originatingUri;
        }
        finally
        {
            confirming = false;
        }
    }

    private void Dispatch(object action, Guid requestId)
    {
        ClearError();
        pendingRequestId = requestId;
        Dispatcher.Dispatch(action);
    }
}
