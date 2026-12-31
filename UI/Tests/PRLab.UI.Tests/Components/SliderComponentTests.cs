using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class SliderComponentTests : BunitContext
{
    public SliderComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./_content/PRLab.UI/js/slider.js");
    }

    [Fact]
    public void SliderTypographyUsesTheGroupAndScalarOverridesForTheLabel()
    {
        var preset = SliderPreset.Resume() with
        {
            Typography = new ComponentTypography { Size = TextSize.Medium, Weight = TextWeight.Light }
        };
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.TextSize, TextSize.XLarge)
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.Typography, preset.Typography with { Font = TextFont.SourceSansPro }));

        var label = component.FindComponent<TextComponent>().Instance;
        label.Size.Should().Be(TextSize.XLarge);
        label.Weight.Should().Be(TextWeight.Light);
        label.Font.Should().Be(TextFont.SourceSansPro);

        component.Render(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.Typography, null));
        label = component.FindComponent<TextComponent>().Instance;
        label.Size.Should().Be(TextSize.Medium);
        label.Font.Should().Be(TextFont.InterTight);
    }

    [Fact]
    public void GroupedHandleStylesReachButtonAndNullOverridesWin()
    {
        var preset = SliderPreset.Resume();
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.HandleBackgroundColor, null)
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.Colors, preset.Colors with { BackgroundColor = null })
            .Add(slider => slider.HandleColors, preset.HandleColors with { IconColor = SemanticColor.Surface })
            .Add(slider => slider.HandleInteractionColors, preset.HandleInteractionColors with { ClickBackgroundColor = null })
            .Add(slider => slider.HandleDimensions, preset.HandleDimensions with { Radius = BaseRadius.Radius2 }));

        var handle = component.FindComponent<ButtonComponent<object>>().Instance;
        handle.Color.Should().Be((ColorToken)SemanticColor.Surface);
        handle.BackgroundColor.Should().BeNull();
        handle.ClickBackgroundColor.Should().BeNull();
        handle.HoverBackgroundColor.Should().Be(preset.HandleInteractionColors.HoverBackgroundColor);
        handle.Radius.Should().Be(BaseRadius.Radius2);
        component.Instance.BackgroundColor.Should().BeNull();
    }

    [Fact]
    public void DefaultSliderUsesDoubleChevronAndButtonHandle()
    {
        var component = Render<SliderComponent>();
        var handle = component.FindComponent<ButtonComponent<object>>();

        handle.Instance.Icon.Should().Be(IconType.DoubleChevronRight);
        handle.Instance.BackgroundColor.Should().Be((ColorToken)SemanticColor.OnPrimary);
        handle.Instance.IconColor.Should().BeNull();
        handle.Instance.Color.Should().Be((ColorToken)SemanticColor.SurfaceNeutral);
        handle.Instance.Height.Should().Be(BaseSize.Size12);
        handle.Instance.Radius.Should().Be(BaseRadius.Full);
        handle.Find("button").GetAttribute("aria-label").Should().Be("Slide to confirm");
    }

    [Fact]
    public void PresetAppliesColorsAndExplicitNullsOverrideIt()
    {
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Preset, SliderPreset.GoTo())
            .Add(slider => slider.Label, "Next exercise")
            .Add(slider => slider.BorderColor, null)
            .Add(slider => slider.HandleBackgroundColor, null)
            .Add(slider => slider.HandleIcon, IconType.ArrowRight)
            .Add(slider => slider.TrailingIcon, IconType.Checkmark));

        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-background: var(--semantic-surface-neutral)")
            .And.Contain("--slider-border: transparent")
            .And.Contain("--slider-height: var(--size-12)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().BeNull();
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(IconType.ArrowRight);
        component.FindComponent<TextComponent>().Instance.Text.Should().Be("Next exercise");
        component.Find(".slider-content [role=img]").GetAttribute("aria-label").Should().Be("Checkmark");

        component.Render(parameters => parameters.Add(slider => slider.Preset, SliderPreset.Caution()));
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(IconType.DoubleChevronRight);
        component.Instance.TrailingIcon.Should().BeNull();
        component.Instance.BackgroundColor.Should().Be((ColorToken)SemanticColor.Warning);
    }

    [Fact]
    public void BackgroundInterpolationUsesPresetTargetAndSupportsOverrides()
    {
        var preset = SliderPreset.Resume() with { EndBackgroundColor = SemanticColor.Primary };
        var component = Render<SliderComponent>(parameters => parameters.Add(slider => slider.Preset, preset));

        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-background: var(--semantic-surface-neutral)")
            .And.Contain("--slider-end-background: var(--semantic-primary)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be((ColorToken)PaletteColor.Neutral800);

        component.Render(parameters => parameters.Add(slider => slider.EndBackgroundColor, SemanticColor.Warning));
        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--semantic-warning)");

        component.Render(parameters => parameters.Add(slider => slider.Preset, preset).Add(slider => slider.EndBackgroundColor, null));
        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--slider-background)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be((ColorToken)PaletteColor.Neutral800);
    }

    [Fact]
    public void HandleInteractionColorsUsePresetAndExplicitOverrides()
    {
        var preset = SliderPreset.Resume() with
        {
            HandleHoverTextColor = SemanticColor.Surface,
            HandleHoverIconColor = SemanticColor.Primary,
            HandleClickTextColor = SemanticColor.Foreground,
            HandleClickIconColor = SemanticColor.ForegroundInverse
        };
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.HandleHoverIconColor, null)
            .Add(slider => slider.HandleClickBackgroundColor, SemanticColor.Primary));

        var handle = component.FindComponent<ButtonComponent<object>>().Instance;
        handle.HoverTextColor.Should().Be((ColorToken)SemanticColor.Surface);
        handle.HoverIconColor.Should().BeNull();
        handle.HoverBackgroundColor.Should().BeNull();
        component.Find(".slider-handle").HasAttribute("data-default-hover").Should().BeTrue();
        component.Find(".slider-handle").HasAttribute("data-default-click").Should().BeFalse();
        handle.ClickTextColor.Should().Be((ColorToken)SemanticColor.Foreground);
        handle.ClickIconColor.Should().Be((ColorToken)SemanticColor.ForegroundInverse);
        handle.ClickBackgroundColor.Should().Be((ColorToken)SemanticColor.Primary);

        component.Render(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.HandleHoverBackgroundColor, null)
            .Add(slider => slider.HandleClickBackgroundColor, null));

        handle.HoverBackgroundColor.Should().BeNull();
        handle.ClickBackgroundColor.Should().BeNull();
        component.Find(".slider-handle").HasAttribute("data-default-hover").Should().BeFalse();
        component.Find(".slider-handle").HasAttribute("data-default-click").Should().BeFalse();
    }

    [Fact]
    public async Task CompletedSlideInvokesParameterlessCallbackButHandleClickDoesNot()
    {
        var completions = 0;
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.OnCompleted, () => completions++));

        component.Find("button").Click();
        completions.Should().Be(0);
        await component.InvokeAsync(component.Instance.CompleteSlideAsync);
        completions.Should().Be(1);
    }

    [Fact]
    public async Task DisabledSliderRejectsCompletion()
    {
        var completions = 0;
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Preset, SliderPreset.DisabledSlider())
            .Add(slider => slider.OnCompleted, () => completions++));

        component.Find("button").HasAttribute("disabled").Should().BeTrue();
        await component.InvokeAsync(component.Instance.CompleteSlideAsync);
        completions.Should().Be(0);
    }

    [Fact]
    public async Task OverlappingCompletionsAreIgnoredUntilTheCallbackFinishes()
    {
        var completions = 0;
        var callback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.OnCompleted, EventCallback.Factory.Create(this, async () =>
            {
                completions++;
                await callback.Task;
            })));

        var first = component.InvokeAsync(component.Instance.CompleteSlideAsync);
        await component.InvokeAsync(component.Instance.CompleteSlideAsync);
        completions.Should().Be(1);
        callback.SetResult();
        await first;
        await component.InvokeAsync(component.Instance.CompleteSlideAsync);
        completions.Should().Be(2);
    }
}
