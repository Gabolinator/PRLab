using PRLab.ApiClient.Management;
using PRLab.Common.Formatting;

namespace PRLab.Management.Web.Models.Forms.Movement;

public sealed record MovementPositionFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public MovementPositionType PositionType { get; set; }
    public bool SupportsPause { get; set; }
    public bool SupportsIsometricHold { get; set; }

    public bool IsValid() =>
        !string.IsNullOrWhiteSpace(Name) &&
        Name.Trim().Length <= 150 &&
        StringNormalization.NormalizeNameKey(Name).Length is > 0 and <= 150 &&
        (PositionType & ~(MovementPositionType.Start | MovementPositionType.Intermediate | MovementPositionType.End)) == 0;

    public bool Supports(RepPositionExecutionIntent intent) => intent switch
    {
        RepPositionExecutionIntent.Pause => SupportsPause,
        RepPositionExecutionIntent.IsometricHold => SupportsIsometricHold,
        _ => false
    };
}
