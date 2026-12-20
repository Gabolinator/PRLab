using Microsoft.AspNetCore.Components;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.Localization;

namespace PRLab.Management.Web.Components.Pages.Movement;

public partial class MovementExecutionPositionDetails
{
    [Parameter, EditorRequired]
    public MovementGetDTO Movement { get; set; } = default!;

    private static string FormatSupport(bool supports) =>
        supports ? ManagementLabels.Columns.Yes : ManagementLabels.Columns.No;

    private string? GetDefaultPositionName(RepPositionExecutionIntent intent)
    {
        var positionId = Movement.DefaultExecutionPositions?.FirstOrDefault(entry => entry.Intent == intent)?.PositionId;
        return Movement.ExecutionPositions?.FirstOrDefault(position => position.Id == positionId)?.Name
            ?? positionId?.ToString();
    }
}
