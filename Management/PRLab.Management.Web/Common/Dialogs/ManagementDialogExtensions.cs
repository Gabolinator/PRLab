using MudBlazor;
using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Common.Dialogs;

public static class ManagementDialogExtensions
{
    public static Task ShowNotImplementedDialogAsync(this IDialogService dialogService, string methodName) =>
        dialogService.ShowMessageBox(
            ManagementLabels.Messages.NotImplementedTitle,
            string.Format(ManagementLabels.Messages.NotImplementedMessage, methodName),
            yesText: ManagementLabels.Actions.Close);
}
