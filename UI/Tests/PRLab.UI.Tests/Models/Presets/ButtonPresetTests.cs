using FluentAssertions;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Tests.Models.Presets;

public class ButtonPresetTests
{
    [Fact]
    public void ActionPresetsBuildOnTheirVisualPresets()
    {
        ButtonPreset.Start().Should().Be(ButtonPreset.PrimaryWithIcon() with { Text = "Start", Icon = Icon.Play });
        ButtonPreset.SaveSession().Should().Be(ButtonPreset.Primary() with { Text = "Save session" });
        ButtonPreset.ContinueTraining().Should().Be(ButtonPreset.Secondary() with { Text = "Continue training" });
        ButtonPreset.Cancel().Should().Be(ButtonPreset.SecondaryCompact() with { Text = "Cancel" });
        ButtonPreset.SkipSet().Should().Be(ButtonPreset.DestructiveOutline() with { Text = "Skip set" });
        ButtonPreset.OutlineOverview().Should().Be(ButtonPreset.Outline() with { Text = "Overview" });
        ButtonPreset.ViewWorkout().Should().Be(ButtonPreset.Transparent() with { Text = "View workout", Icon = Icon.ArrowRight });
        ButtonPreset.Calendar().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Grid, AriaLabel = "Calendar" });
        ButtonPreset.Pause().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Pause, AriaLabel = "Pause workout", Height = BaseHeight.Height56, Radius = BaseRadius.Radius28 });
        ButtonPreset.Close().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Cross, AriaLabel = "Close", Height = BaseHeight.Height34, Radius = BaseRadius.Radius17 });
        ButtonPreset.LogResults().Should().Be(ButtonPreset.WorkoutAction() with { Text = "Log results", Icon = Icon.Clipboard });
        ButtonPreset.AdjustLoad().Should().Be(ButtonPreset.WorkoutAction() with { Text = "Adjust load", Icon = Icon.Dumbbell });
        ButtonPreset.AdjustRest().Should().Be(ButtonPreset.WorkoutAction() with { Text = "Adjust rest", Icon = Icon.Clock });
        ButtonPreset.Overview().Should().Be(ButtonPreset.WorkoutAction() with { Text = "Overview", Icon = Icon.Document });
        ButtonPreset.QuickTraining().Should().Be(ButtonPreset.QuickAction() with { Text = "Quick training", Detail = "Templates & favourites", Icon = Icon.LightningBolt });
    }

    [Fact]
    public void VisualPresetsRetainEstablishedDesignOptions()
    {
        ButtonPreset.PrimaryWithIcon().Height.Should().Be(BaseHeight.Height52);
        ButtonPreset.PrimaryWithIcon().Radius.Should().Be(BaseRadius.Radius26);
        ButtonPreset.DestructiveOutline().BorderColor.Should().Be((ColorToken)SemanticColor.Error);
        ButtonPreset.Transparent().BackgroundColor.Should().BeNull();
        ButtonPreset.Transparent().IconPosition.Should().Be(ButtonIconPosition.Trailing);
        ButtonPreset.WorkoutAction().ContentAlignment.Should().Be(ButtonContentAlignment.Center);
        ButtonPreset.QuickAction().Layout.Should().Be(ButtonLayout.QuickAction);
        ButtonPreset.QuickAction().Height.Should().Be(BaseHeight.Height83);
        ButtonPreset.QuickAction().DetailColor.Should().Be((ColorToken)SemanticColor.ForegroundMuted);
    }

    [Fact]
    public void BackToCurrentStepMatchesPenpotDimensionsAndColors()
    {
        var preset = ButtonPreset.BackToCurrentStep();

        preset.Text.Should().Be("Back to current step");
        preset.Icon.Should().Be(Icon.ArrowUp);
        preset.IconPosition.Should().Be(ButtonIconPosition.Leading);
        preset.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
        preset.Color.Should().Be((ColorToken)SemanticColor.ForegroundInverse);
        preset.Width.Should().Be(BaseWidth.Width230);
        preset.Height.Should().Be(BaseHeight.Height46);
        preset.Radius.Should().Be(BaseRadius.Radius23);
        preset.TextSize.Should().Be(TextSize.Size14);
        preset.TextWeight.Should().Be(TextWeight.SemiBold);
        preset.ContentAlignment.Should().Be(ButtonContentAlignment.Center);
    }

    [Theory]
    [InlineData(-10, "−10")]
    [InlineData(10, "+10")]
    [InlineData(0, "0")]
    public void TimeAdjustmentFormatsValueAndUnit(int seconds, string expected)
    {
        ButtonPreset.TimeAdjustment(seconds).Should().Be(ButtonPreset.TimeAdjustment() with
        {
            Text = expected,
            Detail = "sec"
        });
    }
}
