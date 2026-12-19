using Microsoft.AspNetCore.Components;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabConfirmationDialog
{
    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Parameter]
    public string Message { get; set; } = string.Empty;

    [Parameter]
    public string ConfirmationLabel { get; set; } = ManagementLabels.Actions.Save;

    [Parameter]
    public string CancellationLabel { get; set; } = ManagementLabels.Actions.Cancel;

    [Parameter]
    public Color ConfirmationColor { get; set; } = Color.Primary;

    public static async Task<bool> ShowAsync(IDialogService service, string title, string message, string confirmationLabel,
        string cancellationLabel = ManagementLabels.Actions.Cancel, Color confirmationColor = Color.Primary)
    {
        var parameters = new DialogParameters<PRLabConfirmationDialog>
        {
            { dialog => dialog.Message, message },
            { dialog => dialog.ConfirmationLabel, confirmationLabel },
            { dialog => dialog.CancellationLabel, cancellationLabel },
            { dialog => dialog.ConfirmationColor, confirmationColor }
        };
        var reference = await service.ShowAsync<PRLabConfirmationDialog>(title, parameters, new DialogOptions { CloseButton = true, CloseOnEscapeKey = true });
        return await reference.Result is { Canceled: false, Data: true };
    }

    private void Confirm() => Dialog.Close(DialogResult.Ok(true));

    private void Cancel() => Dialog.Cancel();
}
