using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.Buttons;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class ButtonComponentTests : BunitContext
{
    [Fact]
    public void ButtonTypographyUsesPresetGroupsAndExplicitIndividualOverrides()
    {
        var preset = ButtonPreset.QuickTraining() with
        {
            Typography = new ComponentTypography { Size = TextSize.XXLarge, Weight = TextWeight.Bold },
            DetailTypography = new ComponentTypography { Size = TextSize.XSmall, Weight = TextWeight.Light, Font = TextFont.SourceSansPro }
        };
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.TextWeight, TextWeight.Medium)
            .Add(button => button.Preset, preset)
            .Add(button => button.Typography, preset.Typography with { Size = TextSize.Large }));

        var text = component.FindComponents<TextComponent>();
        text[0].Instance.Size.Should().Be(TextSize.Large);
        text[0].Instance.Weight.Should().Be(TextWeight.Medium);
        text[1].Instance.Size.Should().Be(TextSize.XSmall);
        text[1].Instance.Font.Should().Be(TextFont.SourceSansPro);

        component.Render(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Typography, null)
            .Add(button => button.DetailTypography, preset.DetailTypography with { Weight = TextWeight.Bold })
            .Add(button => button.Font, TextFont.InterTight));
        text = component.FindComponents<TextComponent>();
        text[0].Instance.Size.Should().Be(TextSize.XXLarge);
        text[1].Instance.Weight.Should().Be(TextWeight.Bold);
        text[1].Instance.Font.Should().Be(TextFont.InterTight);
        preset.DetailTypography.Font.Should().Be(TextFont.SourceSansPro);
    }

    [Fact]
    public void GroupedStylesOverridePresetAndExplicitScalarsWinRegardlessOfOrder()
    {
        var preset = ButtonPreset.Start() with
        {
            Colors = ButtonPreset.Start().Colors with { BorderColor = SemanticColor.Border },
            InteractionColors = new() { HoverBackgroundColor = SemanticColor.SurfaceSecondary }
        };
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.BackgroundColor, null)
            .Add(button => button.HoverBackgroundColor, null)
            .Add(button => button.Preset, preset)
            .Add(button => button.Colors, preset.Colors with { BackgroundColor = SemanticColor.Surface })
            .Add(button => button.InteractionColors, new InteractionColors { HoverBackgroundColor = SemanticColor.Primary })
            .Add(button => button.Dimensions, preset.Dimensions with { Height = BaseSize.Size8 }));

        component.Instance.BackgroundColor.Should().BeNull();
        component.Instance.HoverBackgroundColor.Should().BeNull();
        component.Instance.BorderColor.Should().Be((ColorToken)SemanticColor.Border);
        component.Instance.Height.Should().Be(BaseSize.Size8);

        component.Render(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Colors, preset.Colors with { BorderColor = null }));
        component.Instance.BorderColor.Should().BeNull();
        component.Instance.BackgroundColor.Should().Be(preset.Colors.BackgroundColor);
        preset.Colors.BorderColor.Should().Be((ColorToken)SemanticColor.Border);
    }

    [Fact]
    public void ClickReturnsTheConfiguredValue()
    {
        var returnedValues = new List<string?>();
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Text, "Start")
            .Add(button => button.Value, "workout-1")
            .Add(button => button.OnClick, value => returnedValues.Add(value)));

        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Value, "workout-2"));
        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Value, null));
        component.Find("button").Click();

        returnedValues.Should().Equal("workout-1", "workout-2", null);
    }

    [Fact]
    public void ClickReturnsNullableValueTypeAndSupportsDisabledState()
    {
        var returnedValues = new List<int?>();
        var component = Render<ButtonComponent<int?>>(parameters => parameters
            .Add(button => button.Text, "Start")
            .Add(button => button.Value, 42)
            .Add(button => button.OnClick, value => returnedValues.Add(value)));

        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Value, null));
        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Disabled, true));
        component.Find("button").Click();

        returnedValues.Should().Equal(42, null);
        component.Find("button").HasAttribute("disabled").Should().BeTrue();
    }

    [Fact]
    public void RendersOptionalIconAndTextUsingConfiguredColors()
    {
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Text, "Log results")
            .Add(button => button.Icon, IconType.Clipboard)
            .Add(button => button.IconPosition, ButtonIconPosition.Trailing)
            .Add(button => button.Color, SemanticColor.Foreground)
            .Add(button => button.IconColor, SemanticColor.Primary)
            .Add(button => button.BackgroundColor, null)
            .Add(button => button.BorderColor, SemanticColor.Border)
            .Add(button => button.Radius, BaseRadius.Radius6)
            .Add(button => button.Height, BaseSize.Size14));

        var button = component.Find("button");
        button.GetAttribute("style").Should()
            .Contain("--button-background: transparent")
            .And.Contain("--button-border: var(--semantic-border)")
            .And.Contain("--button-radius: var(--radius-6)")
            .And.Contain("--button-height: var(--size-14)");
        component.FindComponent<TextComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.Foreground);
        component.FindComponent<IconComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.Primary);
        var group = component.Find(".button-content");
        group.Children[0].TextContent.Should().Be("Log results");
        group.Children[1].QuerySelector("svg").Should().NotBeNull();
    }

    [Fact]
    public void IconOnlyButtonHasAccessibleNameAndUsesForegroundColorByDefault()
    {
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Icon, IconType.Pause)
            .Add(button => button.AriaLabel, "Pause workout")
            .Add(button => button.Color, SemanticColor.ForegroundInverse));

        component.Find("button").GetAttribute("aria-label").Should().Be("Pause workout");
        component.FindComponents<TextComponent>().Should().BeEmpty();
        component.FindComponent<IconComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.ForegroundInverse);

        component.Render(parameters => parameters.Add(button => button.AriaLabel, null));
        component.Find("button").GetAttribute("aria-label").Should().Be("Pause");
    }

    [Fact]
    public void TimeAdjustmentRendersTwoLabelsAndReturnsTypedValue()
    {
        int? adjustment = null;
        var component = Render<ButtonComponent<int?>>(parameters => parameters
            .Add(button => button.Text, "−10")
            .Add(button => button.Detail, "sec")
            .Add(button => button.TextSize, TextSize.Large)
            .Add(button => button.TextWeight, TextWeight.Bold)
            .Add(button => button.Value, -10)
            .Add(button => button.OnClick, value => adjustment = value));

        var labels = component.FindComponents<TextComponent>();
        labels.Select(label => label.Instance.Text).Should().Equal("−10", "sec");
        labels[0].Instance.Size.Should().Be(TextSize.Large);
        labels[1].Instance.Size.Should().Be(TextSize.XXSmall);
        labels[1].Instance.Weight.Should().Be(TextWeight.Medium);
        component.Find("button").Click();
        adjustment.Should().Be(-10);
    }

    [Fact]
    public void QuickActionContainsIconTitleAndDetailWithIndependentColor()
    {
        string? returnedValue = null;
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Text, "Quick training")
            .Add(button => button.Detail, "Templates & favourites")
            .Add(button => button.Icon, IconType.LightningBolt)
            .Add(button => button.Layout, ButtonLayout.QuickAction)
            .Add(button => button.Color, SemanticColor.Foreground)
            .Add(button => button.DetailColor, SemanticColor.ForegroundMuted)
            .Add(button => button.Value, "quick-training")
            .Add(button => button.OnClick, value => returnedValue = value));

        component.Find("button").ClassList.Should().Contain("quick-action");
        var group = component.Find(".button-content");
        group.Children[0].QuerySelector("svg").Should().NotBeNull();
        group.QuerySelector(".button-title")!.TextContent.Should().Be("Quick training");
        group.QuerySelector(".button-detail")!.TextContent.Should().Be("Templates & favourites");
        component.FindComponents<TextComponent>()[1].Instance.Color.Should().Be((ColorToken)SemanticColor.ForegroundMuted);
        component.Find("button").Click();
        returnedValue.Should().Be("quick-training");
    }

    [Fact]
    public void TextOnlyButtonDoesNotRenderAnIcon()
    {
        var component = Render<ButtonComponent<string>>(parameters => parameters.Add(button => button.Text, "Start"));

        component.FindComponent<TextComponent>().Instance.Text.Should().Be("Start");
        component.FindComponents<IconComponent>().Should().BeEmpty();
    }

    [Fact]
    public void PresetSuppliesOmittedParametersAndExplicitParametersTakePrecedence()
    {
        var preset = ButtonPreset.Start();
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Text, "Resume workout")
            .Add(button => button.Radius, BaseRadius.Radius3)
            .Add(button => button.FullWidth, false));

        component.FindComponent<TextComponent>().Instance.Text.Should().Be("Resume workout");
        component.FindComponent<TextComponent>().Instance.Size.Should().Be(TextSize.XXLarge);
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Play);
        component.FindComponent<IconComponent>().Instance.Color.Should().Be((ColorToken)SemanticColor.Foreground);
        component.Find("button").GetAttribute("style").Should()
            .Contain("--button-background: var(--semantic-primary)")
            .And.Contain("--button-height: var(--size-13)")
            .And.Contain("--button-radius: var(--radius-3)");
        component.Find("button").ClassList.Should().NotContain("full-width");
        preset.Texts.Text.Should().Be("Start");
        preset.Radius.Should().Be(BaseRadius.Full);
    }

    [Fact]
    public void ExplicitNullOverridesEveryNullablePresentationParameter()
    {
        var preset = ButtonPreset.QuickTraining() with
        {
            IconColor = SemanticColor.Primary,
            BorderColor = SemanticColor.Border,
            Texts = ButtonPreset.QuickTraining().Texts with { AriaLabel = "Quick training" }
        };

        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Text, null)
            .Add(button => button.Detail, null)
            .Add(button => button.DetailColor, null)
            .Add(button => button.Icon, null)
            .Add(button => button.IconColor, null)
            .Add(button => button.BackgroundColor, null)
            .Add(button => button.BorderColor, null)
            .Add(button => button.AriaLabel, null));

        component.Instance.Text.Should().BeNull();
        component.Instance.Detail.Should().BeNull();
        component.Instance.DetailColor.Should().BeNull();
        component.Instance.Icon.Should().BeNull();
        component.Instance.IconColor.Should().BeNull();
        component.Instance.BackgroundColor.Should().BeNull();
        component.Instance.BorderColor.Should().BeNull();
        component.Instance.AriaLabel.Should().BeNull();
        component.FindComponents<TextComponent>().Should().BeEmpty();
        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Find("button").GetAttribute("style").Should()
            .Contain("--button-background: transparent")
            .And.Contain("--button-border: transparent");
    }

    [Fact]
    public void ResupplyingPresetReplacesOldOverridesAndSwitchingPresetUsesNewValues()
    {
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Preset, ButtonPreset.Start())
            .Add(button => button.Icon, null)
            .Add(button => button.Text, "Resume"));

        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.Render(parameters => parameters.Add(button => button.Preset, ButtonPreset.Start()));
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.Play);
        component.FindComponent<TextComponent>().Instance.Text.Should().Be("Start");

        component.Render(parameters => parameters.Add(button => button.Preset, ButtonPreset.QuickTraining()));
        component.Find("button").ClassList.Should().Contain("quick-action");
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.LightningBolt);
        component.FindComponents<TextComponent>()[1].Instance.Text.Should().Be("Templates & favourites");

        component.Render(parameters => parameters.Add(button => button.Preset, null));
        component.FindComponents<IconComponent>().Should().BeEmpty();
        component.FindComponents<TextComponent>().Should().BeEmpty();
        component.Find("button").ClassList.Should().NotContain("quick-action").And.NotContain("full-width");
        component.Find("button").GetAttribute("style").Should().Contain("--button-height: var(--size-14)");
    }

    [Fact]
    public void PresetDoesNotChangeCallbackOrValueAndDisabledCanBeOverridden()
    {
        var returnedValues = new List<int?>();
        var preset = ButtonPreset.SkipSet() with { Disabled = true };
        var component = Render<ButtonComponent<int?>>(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.Disabled, false)
            .Add(button => button.Value, 42)
            .Add(button => button.OnClick, value => returnedValues.Add(value)));

        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Preset, ButtonPreset.TimeAdjustment(-10)));
        component.Find("button").Click();
        component.Render(parameters => parameters.Add(button => button.Value, null));
        component.Find("button").Click();

        returnedValues.Should().Equal(42, 42, null);
        component.FindComponents<TextComponent>()[0].Instance.Text.Should().Be("−10");
    }

    [Fact]
    public void BackToCurrentStepPresetWidthCanBeExplicitlyOverriddenOrCleared()
    {
        var preset = ButtonPreset.BackToCurrentStep();
        var component = Render<ButtonComponent<string>>(parameters => parameters.Add(button => button.Preset, preset));

        component.Find("button").GetAttribute("style").Should()
            .Contain("--button-width: var(--size-56)")
            .And.Contain("--button-height: var(--size-12)")
            .And.Contain("--button-background: var(--semantic-surface-inverse)");
        component.FindComponent<IconComponent>().Instance.Value.Should().Be(IconType.ArrowUp);

        component.Render(parameters => parameters.Add(button => button.Preset, preset).Add(button => button.Width, BaseSize.Size44));
        component.Find("button").GetAttribute("style").Should().Contain("--button-width: var(--size-44)");

        component.Render(parameters => parameters.Add(button => button.Preset, preset).Add(button => button.Width, null));
        component.Find("button").GetAttribute("style").Should().Contain("--button-width: auto");
    }

    [Fact]
    public void InteractionColorsUsePresetValuesAndAcceptExplicitNullOverrides()
    {
        var preset = ButtonPreset.Start() with
        {
            HoverTextColor = SemanticColor.ForegroundMuted,
            HoverIconColor = SemanticColor.Warning,
            HoverBackgroundColor = SemanticColor.PrimarySubtle,
            ClickTextColor = SemanticColor.ForegroundInverse,
            ClickIconColor = SemanticColor.Surface,
            ClickBackgroundColor = SemanticColor.SurfaceInverse
        };

        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Preset, preset)
            .Add(button => button.HoverTextColor, null)
            .Add(button => button.ClickBackgroundColor, null)
            .Add(button => button.ClickIconColor, SemanticColor.Primary));

        component.Find("button").GetAttribute("style").Should()
            .Contain("--button-hover-text-color: initial")
            .And.Contain("--button-hover-icon-color: var(--semantic-warning)")
            .And.Contain("--button-hover-background-color: var(--semantic-primary-subtle)")
            .And.Contain("--button-click-text-color: var(--semantic-foreground-inverse)")
            .And.Contain("--button-click-icon-color: var(--semantic-primary)")
            .And.Contain("--button-click-background-color: initial");

        component.Render(parameters => parameters.Add(button => button.Preset, ButtonPreset.Start()));
        var style = component.Find("button").GetAttribute("style");
        style.Should()
            .Contain("--button-hover-text-color: initial")
            .And.Contain("--button-hover-icon-color: initial")
            .And.Contain("--button-hover-background-color: initial")
            .And.Contain("--button-click-text-color: initial")
            .And.Contain("--button-click-icon-color: initial")
            .And.Contain("--button-click-background-color: initial");
    }
}
