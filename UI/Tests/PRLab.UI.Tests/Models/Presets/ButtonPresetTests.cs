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
        ButtonPreset.Start().Should().Be(ButtonPreset.PrimaryWithIcon() with { Texts = new ButtonTexts { Text = "Start" }, Icon = IconType.Play });
        ButtonPreset.SaveSession().Should().Be(ButtonPreset.Primary() with { Texts = new ButtonTexts { Text = "Save session" } });
        ButtonPreset.ContinueTraining().Should().Be(ButtonPreset.Secondary() with { Texts = new ButtonTexts { Text = "Continue training" } });
        ButtonPreset.Cancel().Should().Be(ButtonPreset.SecondaryCompact() with { Texts = new ButtonTexts { Text = "Cancel" } });
        ButtonPreset.SkipSet().Should().Be(ButtonPreset.DestructiveOutline() with { Texts = new ButtonTexts { Text = "Skip set" } });
        ButtonPreset.OutlineOverview().Should().Be(ButtonPreset.Outline() with { Texts = new ButtonTexts { Text = "Overview" } });
        ButtonPreset.ViewWorkout().Should().Be(ButtonPreset.Transparent() with { Texts = new ButtonTexts { Text = "View workout" }, Icon = IconType.ArrowRight });
        ButtonPreset.Calendar().Should().Be(ButtonPreset.IconOnly() with { Icon = IconType.Grid, Texts = new ButtonTexts { AriaLabel = "Calendar" } });
        ButtonPreset.Pause().Should().Be(ButtonPreset.IconOnly() with { Icon = IconType.Pause, Texts = new ButtonTexts { AriaLabel = "Pause workout" }, Height = BaseSize.Size14, Radius = BaseRadius.Full });
        ButtonPreset.Play().Should().Be(ButtonPreset.IconOnly() with { Icon = IconType.Play, Texts = new ButtonTexts { AriaLabel = "Start workout" }, Height = BaseSize.Size14, Radius = BaseRadius.Full, BackgroundColor = PaletteColor.Primary500 });
        ButtonPreset.Close().Should().Be(ButtonPreset.IconOnly() with { Icon = IconType.Cross, Texts = new ButtonTexts { AriaLabel = "Close" }, Height = BaseSize.Size8, Radius = BaseRadius.Full });
        ButtonPreset.LogResults().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Log results" }, Icon = IconType.Clipboard });
        ButtonPreset.AdjustLoad().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Adjust load" }, Icon = IconType.Dumbbell });
        ButtonPreset.AdjustRest().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Adjust rest" }, Icon = IconType.Clock });
        ButtonPreset.Overview().Should().Be(ButtonPreset.WorkoutAction() with { Texts = new ButtonTexts { Text = "Overview" }, Icon = IconType.Document });
        ButtonPreset.QuickTraining().Should().Be(ButtonPreset.QuickAction() with { Texts = new ButtonTexts { Text = "Quick training", Detail = "Templates & favourites" }, Icon = IconType.LightningBolt });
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
    public void SharedFamiliesForwardIconsAndContentWithoutChangingVisualDefaults()
    {
        var texts = new ButtonTexts { Text = "Continuer", Detail = "Aujourd’hui", AriaLabel = "Reprendre" };
        var icon = IconType.Checkmark;

        ButtonPreset.IconOnly(icon, texts).Should().Be(ButtonPreset.IconOnly() with { Icon = icon, Texts = texts });
        ButtonPreset.PrimaryWithIcon(icon, texts).Should().Be(ButtonPreset.PrimaryWithIcon() with { Icon = icon, Texts = texts });
        ButtonPreset.WorkoutAction(icon, texts).Should().Be(ButtonPreset.WorkoutAction() with { Icon = icon, Texts = texts });
        ButtonPreset.QuickAction(icon, texts).Should().Be(ButtonPreset.QuickAction() with { Icon = icon, Texts = texts });
        ButtonPreset.Transparent(icon, texts).Should().Be(ButtonPreset.Transparent() with { Icon = icon, Texts = texts });
        ButtonPreset.TimerControl(texts).Should().Be(ButtonPreset.TimerControl() with { Texts = texts });
        ButtonPreset.TimerControl(icon, texts).Should().Be(ButtonPreset.TimerControl() with { Icon = icon, Texts = texts });
        ButtonPreset.TimerControl(null, texts).Should().Be(ButtonPreset.TimerControl(texts));
        ButtonPreset.TimerControl(icon).Should().Be(ButtonPreset.TimerControl() with { Icon = icon });

        ButtonPreset.Primary(texts).Should().Be(ButtonPreset.Primary() with { Texts = texts });
        ButtonPreset.Secondary(texts).Should().Be(ButtonPreset.Secondary() with { Texts = texts });
        ButtonPreset.SecondaryCompact(texts).Should().Be(ButtonPreset.SecondaryCompact() with { Texts = texts });
        ButtonPreset.Outline(texts).Should().Be(ButtonPreset.Outline() with { Texts = texts });
        ButtonPreset.DestructiveOutline(texts).Should().Be(ButtonPreset.DestructiveOutline() with { Texts = texts });
        ButtonPreset.TimeAdjustment(texts).Should().Be(ButtonPreset.TimeAdjustment() with { Texts = texts });
        ButtonPreset.TimeAdjustment(10, texts).Should().Be(ButtonPreset.TimeAdjustment(texts));
    }

    [Fact]
    public void NamedFactoriesRetainExplicitContentAndStateSpecificIcons()
    {
        var texts = new ButtonTexts { Text = null, Detail = string.Empty, AriaLabel = "Action personnalisée" };

        ButtonPreset.Play(texts).Should().Be(ButtonPreset.TimerControl(IconType.Play, texts) with { BackgroundColor = PaletteColor.Primary500 });
        ButtonPreset.Pause(texts).Should().Be(ButtonPreset.TimerControl(IconType.Pause, texts));
        ButtonPreset.LogResults(texts).Should().Be(ButtonPreset.WorkoutAction(IconType.Clipboard, texts));
        ButtonPreset.AdjustLoad(texts).Should().Be(ButtonPreset.WorkoutAction(IconType.Dumbbell, texts));
        ButtonPreset.AdjustRest(texts).Should().Be(ButtonPreset.WorkoutAction(IconType.Clock, texts));
        ButtonPreset.Overview(texts).Should().Be(ButtonPreset.WorkoutAction(IconType.Document, texts));
        ButtonPreset.QuickTraining(texts).Should().Be(ButtonPreset.QuickAction(IconType.LightningBolt, texts));
        ButtonPreset.Start(texts).Should().Be(ButtonPreset.PrimaryWithIcon(IconType.Play, texts));
        ButtonPreset.Calendar(texts).Should().Be(ButtonPreset.IconOnly(IconType.Grid, texts));
        ButtonPreset.Close(texts).Should().Be(ButtonPreset.IconOnly(IconType.Cross, texts) with { Height = BaseSize.Size8 });
        ButtonPreset.SaveSession(texts).Should().Be(ButtonPreset.Primary(texts));
        ButtonPreset.ContinueTraining(texts).Should().Be(ButtonPreset.Secondary(texts));
        ButtonPreset.SkipSet(texts).Should().Be(ButtonPreset.DestructiveOutline(texts));
        ButtonPreset.OutlineOverview(texts).Should().Be(ButtonPreset.Outline(texts));
        ButtonPreset.Cancel(texts).Should().Be(ButtonPreset.SecondaryCompact(texts));
        ButtonPreset.ViewWorkout(texts).Should().Be(ButtonPreset.Transparent(IconType.ArrowRight, texts));
        ButtonPreset.BackToCurrentStep(texts).Should().Be(ButtonPreset.BackToCurrentStep() with { Texts = texts });

        ButtonPreset.Default.Texts.Should().Be(new ButtonTexts());
    }

    [Fact]
    public void BackToCurrentStepMatchesPenpotDimensionsAndColors()
    {
        var preset = ButtonPreset.BackToCurrentStep();

        preset.Texts.Text.Should().Be("Back to current step");
        preset.Icon.Should().Be(IconType.ArrowUp);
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
