using PRLab.UI.Models.Content;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Enums.Timers;
using PRLab.UI.Models.Timers;

namespace PRLab.UI.Models.Presets;

public sealed partial record TimerPreset
{
    public static TimerPreset NotStarted(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Running(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Paused(TimerTexts? texts = null) => WithAdjustments(texts);

    public static TimerPreset Completed(TimerTexts? texts = null) => WithoutAdjustments(texts);

    public static TimerPreset WithAdjustments(TimerTexts? texts = null) => Default with { Texts = texts ?? Default.Texts };

    public static TimerPreset WithoutAdjustments(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { ShowAdjustments = false },
            Running = Default.LayoutPolicy.Running with { ShowAdjustments = false }
        }
    };

    public static TimerPreset WithoutCompletionSlider(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Running = Default.LayoutPolicy.Running with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset StartWithSlider(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            NotStarted = Default.LayoutPolicy.NotStarted with { Controls = TimerControlLayout.Slider }
        }
    };

    public static TimerPreset ResumeWithButton(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Paused = Default.LayoutPolicy.Paused with { Controls = TimerControlLayout.Button }
        }
    };

    public static TimerPreset RestartWithSlider(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Completed = TimerStateLayout.Completed() with { Controls = TimerControlLayout.Slider }
        }
    };

    public static TimerPreset RunningTimeOnly(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        LayoutPolicy = Default.LayoutPolicy with
        {
            Running = new TimerStateLayout { ShowLabel = false, ShowProgress = false, Controls = TimerControlLayout.None }
        }
    };

    public static TimerPreset LightPausedText(TimerTexts? texts = null) => WithAdjustments(texts) with
    {
        PausedColors = Default.PausedColors with { TextColor = PaletteColor.Neutral450 }
    };
}
