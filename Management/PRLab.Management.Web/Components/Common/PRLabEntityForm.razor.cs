using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabEntityForm
{
    private bool isInvokingSubmit;

    [Parameter, EditorRequired]
    public EditContext EditContext { get; set; } = default!;

    [Parameter, EditorRequired]
    public RenderFragment ChildContent { get; set; } = default!;

    [Parameter]
    public string SubmitLabel { get; set; } = ManagementLabels.Actions.Save;

    [Parameter]
    public LoadingState LoadingState { get; set; } = LoadingState.Initial();

    [Parameter]
    public EventCallback<EditContext> OnSubmit { get; set; }

    [Parameter]
    public EventCallback OnCancel { get; set; }

    [Parameter]
    public EventCallback OnReset { get; set; }

    private bool IsBusy => LoadingState.IsLoading || isInvokingSubmit;
    private string? DisplayError => LoadingState.ErrorMessage;

    private async Task SubmitAsync(EditContext context)
    {
        if (IsBusy)
        {
            return;
        }

        isInvokingSubmit = true;
        try
        {
            await OnSubmit.InvokeAsync(context);
        }
        finally
        {
            isInvokingSubmit = false;
        }
    }

    private Task CancelAsync() => IsBusy ? Task.CompletedTask : OnCancel.InvokeAsync();

    private Task ResetAsync() => IsBusy ? Task.CompletedTask : OnReset.InvokeAsync();
}
