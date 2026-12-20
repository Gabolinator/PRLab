using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.Forms.Movement;

namespace PRLab.Management.Web.Components.Forms.Movement;

public partial class MovementPositionFields
{
    private static readonly MovementPositionType[] PositionRoles =
        [MovementPositionType.Start, MovementPositionType.Intermediate, MovementPositionType.End];

    [Parameter, EditorRequired]
    public MovementPositionFormModel Model { get; set; } = default!;

    [Parameter]
    public bool Disabled { get; set; }

    [Parameter]
    public EventCallback OnChanged { get; set; }

    private Task NotifyChangedAsync() => OnChanged.InvokeAsync();

    private Task ChangeRoleAsync(MovementPositionType role, bool enabled)
    {
        Model.PositionType = enabled ? Model.PositionType | role : Model.PositionType & ~role;
        return NotifyChangedAsync();
    }
}
