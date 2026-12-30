using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;

using PRLab.UI.Models.Styles;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Tests.Components;

public class NumericStepperComponentTests : BunitContext
{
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
            .Add(stepper => stepper.InteractionColors, preset.InteractionColors with { HoverBackgroundColor = BaseColor.Accent, ClickTextColor = BaseColor.Accent })
            .Add(stepper => stepper.ControlDimensions, preset.ControlDimensions with { Height = BaseHeight.Height52 }));

        component.Instance.Step.Should().Be(0.25m);
        component.FindComponents<ButtonComponent<int>>().Should().OnlyContain(button =>
            button.Instance.BackgroundColor == null &&
            button.Instance.HoverBackgroundColor == null &&
            button.Instance.ClickTextColor == BaseColor.Accent &&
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
