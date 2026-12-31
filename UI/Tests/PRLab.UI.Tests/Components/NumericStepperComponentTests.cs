using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;

using PRLab.UI.Models.Styles;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Tests.Components;

public class NumericStepperComponentTests : BunitContext
{
    [Fact]
    public void InputAndButtonsUseIndependentPresetColors()
    {
        var preset = NumericStepperPreset.Load() with
        {
            InputColors = new ComponentColors
            {
                TextColor = SemanticColor.ForegroundInverse,
                BackgroundColor = SemanticColor.SurfaceInverse,
                BorderColor = SemanticColor.Primary
            },
            ButtonColors = new ComponentColors
            {
                TextColor = SemanticColor.OnPrimary,
                BackgroundColor = SemanticColor.Primary,
                BorderColor = SemanticColor.Border
            }
        };

        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Load")
            .Add(stepper => stepper.Preset, preset));

        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-color: var(--semantic-foreground-inverse)")
            .And.Contain("--stepper-control-background: var(--semantic-surface-inverse)")
            .And.Contain("--stepper-border: var(--semantic-primary)");
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.Color == SemanticColor.OnPrimary &&
            button.Instance.BackgroundColor == SemanticColor.Primary &&
            button.Instance.BorderColor == SemanticColor.Border);

        component.Render(parameters => parameters
            .Add(stepper => stepper.InputColors, preset.InputColors with { BackgroundColor = null, BorderColor = null })
            .Add(stepper => stepper.ButtonColors, preset.ButtonColors with { BackgroundColor = SemanticColor.Surface, BorderColor = null }));

        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-control-background: transparent")
            .And.Contain("--stepper-border: transparent");
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == SemanticColor.Surface &&
            button.Instance.BorderColor == null);

        component.Render(parameters => parameters
            .Add(stepper => stepper.InputColors, null)
            .Add(stepper => stepper.ButtonColors, null));

        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-control-background: var(--semantic-surface-inverse)");
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == SemanticColor.Primary &&
            button.Instance.BorderColor == SemanticColor.Border);
        preset.InputColors.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
    }

    [Fact]
    public void SharedColorOverridesRemainCompatibleAndSpecificGroupsTakePrecedence()
    {
        var preset = NumericStepperPreset.Default with
        {
            ControlColors = NumericStepperPreset.Default.ControlColors with { BackgroundColor = SemanticColor.SurfaceInverse }
        };
        preset.InputColors.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
        preset.ButtonColors.BackgroundColor.Should().Be((ColorToken)SemanticColor.SurfaceInverse);
        preset.ButtonColors.BorderColor.Should().BeNull();

        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Color, SemanticColor.Foreground)
            .Add(stepper => stepper.ControlBackgroundColor, null)
            .Add(stepper => stepper.InputColors, preset.InputColors with { BackgroundColor = SemanticColor.Surface, BorderColor = SemanticColor.Primary })
            .Add(stepper => stepper.ButtonColors, preset.ButtonColors with { BackgroundColor = SemanticColor.SurfaceSecondary, BorderColor = SemanticColor.Primary })
            .Add(stepper => stepper.ControlColors, preset.ControlColors)
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.Label, "Load"));

        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-control-background: transparent")
            .And.Contain("--stepper-border: var(--semantic-primary)");
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == null &&
            button.Instance.BorderColor == SemanticColor.Primary);

        component.Render(parameters => parameters
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.ControlColors, preset.ControlColors)
            .Add(stepper => stepper.InputColors, preset.InputColors with { BackgroundColor = SemanticColor.Surface })
            .Add(stepper => stepper.ButtonColors, preset.ButtonColors with { BackgroundColor = SemanticColor.Primary }));

        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-control-background: var(--semantic-surface)");
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == SemanticColor.Primary);
    }

    [Fact]
    public void TypographyDefaultsMatchTheExistingStepperDesign()
    {
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Reps"));

        var label = component.FindComponents<TextComponent>().First().Instance;
        label.Size.Should().Be(TextSize.Size13);
        label.Weight.Should().Be(TextWeight.SemiBold);
        label.Font.Should().Be(TextFont.InterTight);

        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.TextSize == TextSize.Size22 &&
            button.Instance.TextWeight == TextWeight.Medium &&
            button.Instance.Font == TextFont.InterTight);
        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-input-size: var(--font-size-21)")
            .And.Contain("--stepper-input-weight: var(--font-weight-700)")
            .And.Contain("--stepper-input-font: var(--font-family-inter-tight)");
    }

    [Fact]
    public void TypographyGroupsOverridePresetsIndependentlyAndNullRestoresPreset()
    {
        var preset = NumericStepperPreset.Load() with
        {
            LabelTypography = new ComponentTypography { Size = TextSize.Size15, Weight = TextWeight.Light },
            InputTypography = new ComponentTypography { Size = TextSize.Size20, Weight = TextWeight.Medium },
            ButtonTypography = new ComponentTypography { Size = TextSize.Size18, Weight = TextWeight.Bold }
        };

        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Load")
            .Add(stepper => stepper.LabelTypography, preset.LabelTypography with { Font = TextFont.SourceSansPro })
            .Add(stepper => stepper.InputTypography, preset.InputTypography with { Size = TextSize.Size24, Font = TextFont.SourceSansPro })
            .Add(stepper => stepper.ButtonTypography, preset.ButtonTypography with { Weight = TextWeight.Regular, Font = TextFont.SourceSansPro })
            .Add(stepper => stepper.Preset, preset));

        var label = component.FindComponents<TextComponent>().First().Instance;
        label.Size.Should().Be(TextSize.Size15);
        label.Weight.Should().Be(TextWeight.Light);
        label.Font.Should().Be(TextFont.SourceSansPro);
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.TextSize == TextSize.Size18 &&
            button.Instance.TextWeight == TextWeight.Regular &&
            button.Instance.Font == TextFont.SourceSansPro);
        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-input-size: var(--font-size-24)")
            .And.Contain("--stepper-input-weight: var(--font-weight-500)")
            .And.Contain("--stepper-input-font: var(--font-family-source-sans-pro)");

        component.Render(parameters => parameters
            .Add(stepper => stepper.LabelTypography, null)
            .Add(stepper => stepper.InputTypography, null)
            .Add(stepper => stepper.ButtonTypography, null));

        component.FindComponents<TextComponent>().First().Instance.Font.Should().Be(TextFont.InterTight);
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.TextWeight == TextWeight.Bold &&
            button.Instance.Font == TextFont.InterTight);
        component.Find(".numeric-stepper").GetAttribute("style").Should()
            .Contain("--stepper-input-size: var(--font-size-20)");
        preset.InputTypography.Size.Should().Be(TextSize.Size20);
    }

    [Fact]
    public void PresetAndGroupedStylesRespectExplicitNullAndStepOverrides()
    {
        var preset = NumericStepperPreset.Load();
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Load")
            .Add(stepper => stepper.HoverBackgroundColor, null)
            .Add(stepper => stepper.Preset, preset)
            .Add(stepper => stepper.Step, 0.25m)
            .Add(stepper => stepper.ControlColors, preset.ControlColors with { BackgroundColor = null })
            .Add(stepper => stepper.InteractionColors, preset.InteractionColors with { HoverBackgroundColor = SemanticColor.Primary, ClickTextColor = SemanticColor.Primary })
            .Add(stepper => stepper.ControlDimensions, preset.ControlDimensions with { Height = BaseHeight.Height52 }));

        component.Instance.Step.Should().Be(0.25m);
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == null &&
            button.Instance.HoverBackgroundColor == null &&
            button.Instance.ClickTextColor == SemanticColor.Primary &&
            button.Instance.Height == BaseHeight.Height52);
        component.Find(".numeric-stepper").GetAttribute("style").Should().Contain("--stepper-control-background: transparent");
    }

    [Fact]
    public void ButtonsAndInputUpdateBoundDecimalValueWithinBounds()
    {
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Load")
            .Add(stepper => stepper.Value, 5m)
            .Add(stepper => stepper.Min, 0m)
            .Add(stepper => stepper.Max, 8m)
            .Add(stepper => stepper.Step, 2.5m));

        var changes = new List<decimal>();
        component.Render(parameters => parameters.Add(stepper => stepper.ValueChanged, value =>
        {
            changes.Add(value);
            component.Render(updated => updated.Add(stepper => stepper.Value, value));
        }));

        component.Find("button[aria-label='Increase Load']").Click();
        component.Find("button[aria-label='Increase Load']").Click();
        component.Find("button[aria-label='Increase Load']").HasAttribute("disabled").Should().BeTrue();
        component.Find("input").Change("1.5");
        component.Find("button[aria-label='Decrease Load']").Click();
        component.Find("button[aria-label='Decrease Load']").HasAttribute("disabled").Should().BeTrue();
        changes.Should().Equal(7.5m, 8m, 1.5m, 0m);

        component.Find("input").Change("100");
        changes.Should().Equal(7.5m, 8m, 1.5m, 0m, 8m);
    }

    [Fact]
    public void IntegerModeRejectsFractionalEntryAndUsesSharedStep()
    {
        var changes = new List<decimal>();
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Reps")
            .Add(stepper => stepper.InputMode, NumericInputMode.Integer)
            .Add(stepper => stepper.Value, 5m)
            .Add(stepper => stepper.Step, 2m)
            .Add(stepper => stepper.ValueChanged, value => changes.Add(value)));

        component.Find("input").GetAttribute("step").Should().Be("1");
        component.Find("input").GetAttribute("inputmode").Should().Be("numeric");
        component.Find("input").Change("5.5");
        changes.Should().BeEmpty();

        component.Find("button[aria-label='Increase Reps']").Click();
        component.Find("button[aria-label='Decrease Reps']").Click();
        component.Find("input").Change("8");
        changes.Should().Equal(7m, 3m, 8m);
    }

    [Fact]
    public void IntegerModeRejectsFractionalStep()
    {
        var render = () => Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.InputMode, NumericInputMode.Integer)
            .Add(stepper => stepper.Step, 0.5m));

        render.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void DisabledStepperDisablesBothButtonsAndInput()
    {
        var component = Render<NumericStepperComponent>(parameters => parameters
            .Add(stepper => stepper.Label, "Reps")
            .Add(stepper => stepper.Value, 5m)
            .Add(stepper => stepper.Disabled, true));

        component.FindAll("button").Should().OnlyContain(button => button.HasAttribute("disabled"));
        component.Find("input").HasAttribute("disabled").Should().BeTrue();
    }
}
