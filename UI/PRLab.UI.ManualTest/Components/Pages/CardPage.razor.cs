using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Styles;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class CardPage
{
    private static TimerState ReadyTimer => TimerState.NotStarted(TimeSpan.FromSeconds(60));

    private static CardStyle ColoredStyle => new()
    {
        Colors = new() { BackgroundColor = SemanticColor.PrimarySubtle, TextColor = SemanticColor.OnPrimarySubtle }
    };

    private static CardStyle BorderStyle => new()
    {
        Radius = BaseRadius.Radius8,
        Padding = BaseSize.Size8,
        BorderWidth = CardBorderWidth.Thick,
        BorderStyle = CardBorderStyle.Dashed
    };

    private static readonly ExpansionIndicatorPreset StyledLabelPreset = ExpansionIndicatorPreset.Labels("Afficher les détails", "Masquer les détails") with
    {
        ExpandLabelTypography = new() { Size = TextSize.Medium, Weight = TextWeight.Bold },
        CollapseLabelTypography = new() { Size = TextSize.Large, Weight = TextWeight.Regular, Font = TextFont.SourceSansPro },
        ExpandLabelColor = SemanticColor.Primary,
        CollapseLabelColor = SemanticColor.ForegroundMuted
    };

    private static readonly ComponentTypography ExpandOverrideTypography = new()
    {
        Size = TextSize.Large,
        Weight = TextWeight.Bold,
        Font = TextFont.SourceSansPro
    };

    private static readonly ComponentTypography CollapseOverrideTypography = new()
    {
        Size = TextSize.XSmall,
        Weight = TextWeight.Medium
    };

    private static readonly ExpandableCardPreset[] ExercisePresets =
    [
        ExpandableCardPreset.Default with
        {
            Indicator = ExpansionIndicatorPreset.Chevron() with { ExpandLabel = "Afficher les détails", CollapseLabel = "Masquer les détails" }
        },
        ExpandableCardPreset.Default with
        {
            Card = CardPreset.Elevated(),
            Indicator = ExpansionIndicatorPreset.PlusMinus() with
            {
                ExpandedIconColor = SemanticColor.Error,
                CollapsedIconColor = SemanticColor.Primary,
                ToggleOnClick = true,
                ExpandLabel = "Afficher les détails",
                CollapseLabel = "Masquer les détails"
            },
            Animation = new() { Duration = TimeSpan.FromMilliseconds(600) }
        },
        ExpandableCardPreset.Default with { Indicator = StyledLabelPreset }
    ];

    private static readonly ExpansionIndicatorPreset SurfaceIndicatorPreset = ExpansionIndicatorPreset.None() with
    {
        ExpandAriaLabel = "Show surface-only details",
        CollapseAriaLabel = "Hide surface-only details"
    };

    private static readonly ExpansionIndicatorPreset DisabledSurfacePreset = ExpansionIndicatorPreset.None() with
    {
        ToggleOnClick = false
    };

    private static readonly ExpansionIndicatorPreset ClickableLabelPreset = StyledLabelPreset with { ToggleOnClick = true };

    private static readonly ExpansionIndicatorPreset HiddenIconPreset = ExpansionIndicatorPreset.PlusMinus() with
    {
        ShowIndicator = false,
        ExpandLabel = "Show details",
        CollapseLabel = "Hide details"
    };

    private readonly string[] _exercises = ["Squat", "Bench press", "Row"];
    private readonly bool[] _expanded = [true, false, false];
    private readonly string[] _notes = ["", "", ""];
    private readonly TimerState[] _timers = [ReadyTimer, ReadyTimer, ReadyTimer];
    private bool _standalone;
    private bool _longContent;
    private bool _animate = true;
    private int _current;
    private int _headerActions;
    private int _cardClicks;
    private bool _surfaceExpanded;
    private bool _emptyExpanded;
    private bool _disabledSurfaceExpanded;
    private bool _automaticOverrideExpanded;
    private bool _styledLabelExpanded;
    private bool _hiddenIconExpanded;
    private bool _showIconOverrideExpanded;
    private bool _hideIconOverrideExpanded;
    private bool _compositeExpanded;
    private bool _compositeOverrideExpanded;
    private string _surfaceNotes = string.Empty;

    private void ToggleStandalone() => _standalone = !_standalone;
    private void ToggleLong() => _longContent = !_longContent;
    private void RecordHeaderAction() => _headerActions++;
    private void RecordCardClick() => _cardClicks++;
    private void ToggleDisabledSurface() => _disabledSurfaceExpanded = !_disabledSurfaceExpanded;

    private void Advance()
    {
        _expanded[_current] = false;
        _current = (_current + 1) % _expanded.Length;
        _expanded[_current] = true;
    }

    private void StartTimer(int index) => _timers[index] = TimerState.Running(_timers[index].Duration, _timers[index].ElapsedTime);
    private void PauseTimer(int index) => _timers[index] = TimerState.Paused(_timers[index].Duration, _timers[index].ElapsedTime);
}
