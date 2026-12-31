using PRLab.UI.Models.Enums.Timers;

namespace PRLab.UI.Models.Timers;

public sealed record TimerStateLayout
{
    public bool ShowLabel { get; init; } = true;
    public bool ShowAdjustments { get; init; }
    public bool ShowProgress { get; init; } = true;
    public bool ShowRestart { get; init; }
    public TimerControlLayout Controls { get; init; } = TimerControlLayout.Button;
}
