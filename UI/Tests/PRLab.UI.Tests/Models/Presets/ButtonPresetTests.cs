using PRLab.UI.Models.Content;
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
        ButtonPreset.Start().Should().Be(ButtonPreset.PrimaryWithIcon() with { Texts = new ButtonTexts { Text = "Start" }, Icon = Icon.Play });
        ButtonPreset.SaveSession().Should().Be(ButtonPreset.Primary() with { Texts = new ButtonTexts { Text = "Save session" } });
        ButtonPreset.ContinueTraining().Should().Be(ButtonPreset.Secondary() with { Texts = new ButtonTexts { Text = "Continue training" } });
        ButtonPreset.Cancel().Should().Be(ButtonPreset.SecondaryCompact() with { Texts = new ButtonTexts { Text = "Cancel" } });
        ButtonPreset.SkipSet().Should().Be(ButtonPreset.DestructiveOutline() with { Texts = new ButtonTexts { Text = "Skip set" } });
        ButtonPreset.OutlineOverview().Should().Be(ButtonPreset.Outline() with { Texts = new ButtonTexts { Text = "Overview" } });
        ButtonPreset.ViewWorkout().Should().Be(ButtonPreset.Transparent() with { Texts = new ButtonTexts { Text = "View workout" }, Icon = Icon.ArrowRight });
        ButtonPreset.Calendar().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Grid, Texts = new ButtonTexts { AriaLabel = "Calendar" } });
        ButtonPreset.Pause().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Pause, Texts = new ButtonTexts { AriaLabel = "Pause workout" }, Height = BaseSize.Size14, Radius = BaseRadius.Full });
        ButtonPreset.Close().Should().Be(ButtonPreset.IconOnly() with { Icon = Icon.Cross, Texts = new ButtonTexts { AriaLabel = "Close" }, Height = BaseSize.Size8, Radius = BaseRadius.Full });
        ButtonPreset.LogResults().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Log results" }, Icon = Icon.Clipboard });
        ButtonPreset.AdjustLoad().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Adjust load" }, Icon = Icon.Dumbbell });
        ButtonPreset.AdjustRest().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Adjust rest" }, Icon = Icon.Clock });
        ButtonPreset.Overview().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Overview" }, Icon = Icon.Document });
        ButtonPreset.QuickTraining().Should().Be(ButtonPreset.QuickAction() with { Texts = new ButtonTexts { Text = "Quick training", Detail = "Templates & favourites" }, Icon = Icon.LightningBolt });
    }

    [Fact]
    public void VisualPresetsRetainEstablishedDesignOptions()
    {
        ButtonPreset.PrimaryWithIcon().Height.Should().Be(BaseSize.Size13);
        ButtonPreset.PrimaryWithIcon().Radius.Should().Be(BaseRadius.Full);
        ButtonPreset.DestructiveOutline().BorderColor.Should().Be((ColorToken)SemanticColor.Error);
        ButtonPreset.Transparent().BackgroundColor.Should().BeNull();
        ButtonPreset.Transparent().IconPosition.Should().Be(ButtonIconPosition.Trailing);
        ButtonPreset.WorkoutAction().ContentAlignment.Should().Be(ButtonContentAlignment.Center);
        ButtonPreset.QuickAction().Layout.Should().Be(ButtonLayout.QuickAction);
        ButtonPreset.QuickAction().Height.Should().Be(BaseSize.Size20);
        ButtonPreset.QuickAction().DetailColor.Should().Be((ColorToken)SemanticColor.ForegroundMuted);
    }

    [Fact]
    public void BackToCurrentStepMatchesPenpotDimensionsAndColors()
    {
        var preset = ButtonPreset.BackToCurrentStep();

        preset.Texts.Text.Should().Be("Back to current step");
        preset.Icon.Should().Be(Icon.ArrowUp);
        preset.IconPosition.Should().Be(ButtonIconPosition.Leading);
        preset.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
        preset.Color.Should().Be((ColorToken)SemanticColor.ForegroundInverse);
        preset.Width.Should().Be(BaseSize.Size56);
        preset.Height.Should().Be(BaseSize.Size12);
        preset.Radius.Should().Be(BaseRadius.Full);
        preset.TextSize.Should().Be(TextSize.Small);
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
            Texts = new ButtonTexts { Text = expected, Detail = "sec" }
        });
    }
}
