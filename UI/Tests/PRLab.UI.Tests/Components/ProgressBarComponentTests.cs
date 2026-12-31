using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class ProgressBarComponentTests : BunitContext
{
    [Theory]
    [InlineData(-10, "0")]
    [InlineData(0, "0")]
    [InlineData(37.5, "37.5")]
    [InlineData(100, "100")]
    [InlineData(150, "100")]
    [InlineData(double.NaN, "0")]
    [InlineData(double.PositiveInfinity, "100")]
    public void ProgressValueIsClampedAndMatchesAccessibleValue(double value, string expected)
    {
        var component = Render<ProgressBarComponent>(parameters => parameters
            .Add(bar => bar.Value, value)
            .Add(bar => bar.AriaLabel, "Workout block"));

        var track = component.Find("[role=progressbar]");
        track.GetAttribute("aria-label").Should().Be("Workout block");
        track.GetAttribute("aria-valuemin").Should().Be("0");
        track.GetAttribute("aria-valuemax").Should().Be("100");
        track.GetAttribute("aria-valuenow").Should().Be(expected);
        track.GetAttribute("style").Should().Contain($"--progress-value: {expected}%;");
    }

    [Fact]
    public void PresetAppliesTimerDimensionsAndThemeColors()
    {
        var component = Render<ProgressBarComponent>(parameters => parameters
            .Add(bar => bar.Preset, ProgressBarPreset.Timer())
            .Add(bar => bar.Value, 40));

        component.Find("[role=progressbar]").GetAttribute("style").Should()
            .Contain("--progress-height: var(--size-1-5)")
            .And.Contain("--progress-radius: var(--radius-1)")
            .And.Contain("--progress-fill-radius: var(--radius-1)")
            .And.Contain("--progress-background: var(--semantic-surface-inverse-muted)")
            .And.Contain("--progress-fill: var(--progress-default-fill)");

        component.Render(parameters => parameters
            .Add(bar => bar.Preset, ProgressBarPreset.WorkoutBlock())
            .Add(bar => bar.Value, 75));

        component.Find("[role=progressbar]").GetAttribute("style").Should()
            .Contain("--progress-height: var(--size-2)")
            .And.Contain("--progress-radius: var(--radius-1)")
            .And.Contain("--progress-background: var(--semantic-surface-secondary)")
            .And.Contain("--progress-fill: var(--progress-default-fill)")
            .And.Contain("--progress-value: 75%");
    }

    [Fact]
    public void ExplicitColorsAndRadiiOverrideGroupsAndPresetIncludingNull()
    {
        var preset = ProgressBarPreset.WorkoutBlock() with { ProgressRadius = BaseRadius.Radius0Half };
        var component = Render<ProgressBarComponent>(parameters => parameters
            .Add(bar => bar.BackgroundColor, null)
            .Add(bar => bar.ProgressRadius, null)
            .Add(bar => bar.Colors, preset.Colors with { BackgroundColor = SemanticColor.Surface })
            .Add(bar => bar.Dimensions, preset.Dimensions with { Radius = BaseRadius.Radius1Half, Height = BaseSize.Size3 })
            .Add(bar => bar.ProgressColors, new ComponentColors { BackgroundColor = null })
            .Add(bar => bar.Preset, preset));

        component.Find("[role=progressbar]").GetAttribute("style").Should()
            .Contain("--progress-background: transparent")
            .And.Contain("--progress-fill: transparent")
            .And.Contain("--progress-height: var(--size-3)")
            .And.Contain("--progress-radius: var(--radius-1-5)")
            .And.Contain("--progress-fill-radius: var(--radius-1-5)");

        component.Render(parameters => parameters
            .Add(bar => bar.Preset, preset)
            .Add(bar => bar.ProgressColors, null)
            .Add(bar => bar.ProgressRadius, BaseRadius.Radius0));

        component.Find("[role=progressbar]").GetAttribute("style").Should()
            .Contain("--progress-background: var(--semantic-surface-secondary)")
            .And.Contain("--progress-fill: var(--progress-default-fill)")
            .And.Contain("--progress-fill-radius: var(--radius-0)");
        preset.ProgressRadius.Should().Be(BaseRadius.Radius0Half);
    }
}
