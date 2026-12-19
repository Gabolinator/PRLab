using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Components.Common;

public partial class PRLabVisibilitySelector
{
    [Parameter]
    public VisibilityScope? Value { get; set; }

    [Parameter]
    public EventCallback<VisibilityScope?> ValueChanged { get; set; }

    [Parameter]
    public IReadOnlyList<VisibilityScope> Options { get; set; } = Enum.GetValues<VisibilityScope>();

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public LoadingState? LoadingState { get; set; }

    [Parameter]
    public Expression<Func<VisibilityScope?>>? For { get; set; }

    [Parameter]
    public bool Clearable { get; set; }

    [Parameter]
    public bool Dense { get; set; }

    [Parameter]
    public string? Label { get; set; } = ManagementLabels.Columns.Visibility;

    private Task ChangeValueAsync(VisibilityScope? value) =>
        Disabled || LoadingState?.IsLoading == true || value == Value || (value is null ? !Clearable : !Options.Contains(value.Value))
            ? Task.CompletedTask
            : ValueChanged.InvokeAsync(value);
}
