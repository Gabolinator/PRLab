using PRLab.ApiClient.Management;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Models.Navigation;
using PRLab.Management.Web.Store.Common;
using MudBlazor;
using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Common.Dialogs;

public static class ManagementDialogExtensions
{
    public static Task ShowNotImplementedDialogAsync(this IDialogService dialogService, string methodName) =>
        dialogService.ShowMessageBox(
            ManagementTexts.Messages.NotImplementedTitle,
            string.Format(ManagementTexts.Messages.NotImplementedMessage, methodName),
            yesText: ManagementTexts.Actions.Close);

    public static async Task ShowEntityExportAsync(this IDialogService dialogService, EntityPageDefinition pageDefinition, EntityType entityType, IEnumerable<Guid> selectedIds, string defaultFileName)
    {
        var ids = selectedIds.Distinct().ToArray();
        if (ids.Length == 0)
        {
            return;
        }

        var parameters = new DialogParameters<PRLabExportDialog>
        {
            { dialog => dialog.SelectedCount, ids.Length },
            { dialog => dialog.DefaultFileName, defaultFileName },
            { dialog => dialog.EntityType, entityType },
            { dialog => dialog.CreateExportAction, (Guid requestId, CancellationToken ct, string? format) =>
                new ExportImportOperation(requestId, entityType, ids, pageDefinition.Name, pageDefinition.SearchSubject, ct, format) }
        };
        var reference = await dialogService.ShowAsync<PRLabExportDialog>(
            $"{ManagementTexts.Actions.Export} {pageDefinition.Name}", parameters,
            new DialogOptions { CloseOnEscapeKey = true, BackdropClick = false });
        await reference.Result;
    }

}
