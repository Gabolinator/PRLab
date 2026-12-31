using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Sliders;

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
    public void UnlockedBackgroundIsOptionalAndIndependentOfInterpolation()
    {
        var preset = SliderPreset.Resume() with
        {
            EndBackgroundColor = SemanticColor.Primary,
            UnlockedBackgroundColor = SemanticColor.Warning
        };
        var component = Render<SliderComponent>(parameters => parameters.Add(slider => slider.Preset, preset));

        var slider = component.Find(".prlab-slider");
        slider.GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--semantic-primary)")
            .And.Contain("--slider-unlocked-background: var(--semantic-warning)");
        slider.HasAttribute("data-unlocked-color").Should().BeTrue();
        slider.HasAttribute("data-unlocked").Should().BeFalse();

        component.Render(parameters => parameters
            .Add(slider => slider.UnlockedBackgroundColor, PaletteColor.Red500)
            .Add(slider => slider.Preset, preset));
        component.Find(".prlab-slider").GetAttribute("style").Should().Contain("--slider-unlocked-background: var(--palette-red-500)");

        component.Render(parameters => parameters
            .Add(slider => slider.UnlockedBackgroundColor, null)
            .Add(slider => slider.Preset, preset));
        slider = component.Find(".prlab-slider");
        slider.HasAttribute("data-unlocked-color").Should().BeFalse();
        slider.GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--semantic-primary)")
            .And.Contain("--slider-unlocked-background: initial");

        component.Render(parameters => parameters.Add(slider => slider.Preset, preset));
        component.Find(".prlab-slider").HasAttribute("data-unlocked-color").Should().BeTrue();

        component.Render(parameters => parameters.Add(slider => slider.Preset, SliderPreset.Default));
        component.Find(".prlab-slider").HasAttribute("data-unlocked-color").Should().BeFalse();
        SliderPreset.Default.UnlockedBackgroundColor.Should().BeNull();
    }

    [Fact]
    public void UnlockedLabelAndHandleColorsAreOptionalAndIndependentlyOverridable()
    {
        var preset = SliderPreset.Resume() with
        {
            UnlockedLabelColor = SemanticColor.OnWarning,
            UnlockedHandleBackgroundColor = SemanticColor.Warning,
            UnlockedHandleIconColor = SemanticColor.OnWarning,
            UnlockedHandleBorderColor = SemanticColor.Border
        };
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.UnlockedLabelColor, null)
            .Add(slider => slider.UnlockedHandleIconColor, PaletteColor.Primary500)
            .Add(slider => slider.Preset, preset));

        var track = component.Find(".prlab-slider");
        track.HasAttribute("data-unlocked-color").Should().BeFalse();
        track.HasAttribute("data-unlocked-label").Should().BeFalse();
        track.HasAttribute("data-unlocked-handle-background").Should().BeTrue();
        track.HasAttribute("data-unlocked-handle-icon").Should().BeTrue();
        track.HasAttribute("data-unlocked-handle-border").Should().BeTrue();
        track.GetAttribute("style").Should()
            .Contain("--slider-unlocked-label: initial")
            .And.Contain("--slider-unlocked-handle-background: var(--semantic-warning)")
            .And.Contain("--slider-unlocked-handle-icon: var(--palette-primary-500)")
            .And.Contain("--slider-unlocked-handle-border: var(--semantic-border)");
        component.FindComponent<TextComponent>().Instance.Color.Should().Be(preset.LabelColor);
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be(preset.HandleBackgroundColor);

        component.Render(parameters => parameters.Add(slider => slider.Preset, preset));
        component.Find(".prlab-slider").HasAttribute("data-unlocked-label").Should().BeTrue();

        component.Render(parameters => parameters.Add(slider => slider.Preset, SliderPreset.Default));
        track = component.Find(".prlab-slider");
        track.HasAttribute("data-unlocked-label").Should().BeFalse();
        track.HasAttribute("data-unlocked-handle-background").Should().BeFalse();
        track.HasAttribute("data-unlocked-handle-icon").Should().BeFalse();
        track.HasAttribute("data-unlocked-handle-border").Should().BeFalse();
    }

    [Fact]
    public void UnlockedLabelAndIconAreIndependentAndKeepOriginalContentAvailable()
    {
        var preset = SliderPreset.Resume() with
        {
            Label = "Slide to resume",
            HandleIcon = IconType.DoubleChevronRight,
            UnlockedLabel = "Unlocked",
            UnlockedHandleIcon = IconType.Checkmark
        };
        var component = Render<SliderComponent>(parameters => parameters.Add(slider => slider.Preset, preset));

        component.Find(".slider-label").TextContent.Should().Be("Slide to resume");
        component.Find(".slider-unlocked-label").TextContent.Should().Be("Unlocked");
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(IconType.DoubleChevronRight);
        component.Find(".slider-unlocked-icon [role=img]").GetAttribute("aria-label").Should().Be("Checkmark");
        component.Find(".slider-unlocked-icon").GetAttribute("aria-hidden").Should().Be("true");
        component.Find(".prlab-slider").HasAttribute("data-unlocked").Should().BeFalse();

        component.Render(parameters => parameters
            .Add(slider => slider.UnlockedLabel, "Ready")
            .Add(slider => slider.UnlockedHandleIcon, null)
            .Add(slider => slider.Preset, preset));
        component.Find(".slider-unlocked-label").TextContent.Should().Be("Ready");
        component.FindAll(".slider-unlocked-icon").Should().BeEmpty();
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(preset.HandleIcon);

        component.Render(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.UnlockedLabel, null)
            .Add(slider => slider.UnlockedHandleIcon, IconType.ArrowRight));
        component.FindAll(".slider-unlocked-label").Should().BeEmpty();
        component.Find(".slider-unlocked-icon [role=img]").GetAttribute("aria-label").Should().Be("ArrowRight");

        component.Render(parameters => parameters.Add(slider => slider.Preset, SliderPreset.Default));
        component.FindAll(".slider-unlocked-label, .slider-unlocked-icon").Should().BeEmpty();
        component.Find(".slider-label").TextContent.Should().Be(SliderPreset.Default.Label);
    }

    [Fact]
    public void UnlockedContentCanBeShownWithoutAnOriginalLabelOrIcon()
    {
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Label, null)
            .Add(slider => slider.HandleIcon, null)
            .Add(slider => slider.UnlockedLabel, "Ready")
            .Add(slider => slider.UnlockedHandleIcon, IconType.Checkmark));

        component.FindAll(".slider-label").Should().BeEmpty();
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().BeNull();
        component.Find(".slider-unlocked-label").TextContent.Should().Be("Ready");
        component.Find(".slider-unlocked-icon [role=img]").GetAttribute("aria-label").Should().Be("Checkmark");
    }

    [Fact]
    public void DragOptionsAndInertiaFlagFollowPresetAndExplicitParameterPrecedence()
    {
        var preset = SliderPreset.Default with
        {
            EnableInertia = true,
            DragOptions = new SliderDragOptions { InertiaDeceleration = 50, MinimumInertiaVelocity = 12, VelocitySampleWindowMilliseconds = 140 }
        };
        var options = new SliderDragOptions { InertiaDeceleration = 100, MinimumInertiaVelocity = 20, VelocitySampleWindowMilliseconds = 80 };
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.EnableInertia, false)
            .Add(slider => slider.DragOptions, options)
            .Add(slider => slider.Preset, preset));

        var track = component.Find(".prlab-slider");
        track.HasAttribute("data-inertia-enabled").Should().BeFalse();
        track.GetAttribute("data-inertia-deceleration").Should().Be("100");
        track.GetAttribute("data-inertia-minimum-velocity").Should().Be("20");
        track.GetAttribute("data-inertia-sample-window").Should().Be("80");

        component.Render(parameters => parameters.Add(slider => slider.Preset, preset).Add(slider => slider.DragOptions, null));
        track = component.Find(".prlab-slider");
        track.HasAttribute("data-inertia-enabled").Should().BeTrue();
        track.GetAttribute("data-inertia-deceleration").Should().Be("50");
        track.GetAttribute("data-inertia-minimum-velocity").Should().Be("12");
        track.GetAttribute("data-inertia-sample-window").Should().Be("140");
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
