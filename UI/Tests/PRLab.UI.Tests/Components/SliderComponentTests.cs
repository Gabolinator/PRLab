using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using PRLab.UI.Components.Base;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;

namespace PRLab.UI.Tests.Components;

public class SliderComponentTests : BunitContext
{
    public SliderComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./_content/PRLab.UI/js/slider.js");
    }

    [Fact]
    public void DefaultSliderUsesDoubleChevronAndButtonHandle()
    {
        var component = Render<SliderComponent>();
        var handle = component.FindComponent<ButtonComponent<object>>();

        handle.Instance.Icon.Should().Be(Icon.DoubleChevronRight);
        handle.Instance.BackgroundColor.Should().Be(BaseColor.OnAccent);
        handle.Instance.IconColor.Should().BeNull();
        handle.Instance.Color.Should().Be(BaseColor.ActionNeutral);
        handle.Instance.Height.Should().Be(BaseHeight.Height46);
        handle.Instance.Radius.Should().Be(BaseRadius.Radius23);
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
            .Add(slider => slider.HandleIcon, Icon.ArrowRight)
            .Add(slider => slider.TrailingIcon, Icon.Checkmark));

        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-background: var(--color-action-neutral)")
            .And.Contain("--slider-border: transparent")
            .And.Contain("--slider-height: var(--height-46)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().BeNull();
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(Icon.ArrowRight);
        component.FindComponent<TextComponent>().Instance.Text.Should().Be("Next exercise");
        component.Find(".slider-content [role=img]").GetAttribute("aria-label").Should().Be("Checkmark");

        component.Render(parameters => parameters.Add(slider => slider.Preset, SliderPreset.Caution()));
        component.FindComponent<ButtonComponent<object>>().Instance.Icon.Should().Be(Icon.DoubleChevronRight);
        component.Instance.TrailingIcon.Should().BeNull();
        component.Instance.BackgroundColor.Should().Be(BaseColor.ActionCaution);
    }

    [Fact]
    public void BackgroundInterpolationUsesPresetTargetAndSupportsOverrides()
    {
        var preset = SliderPreset.Resume() with { EndBackgroundColor = BaseColor.Accent };
        var component = Render<SliderComponent>(parameters => parameters.Add(slider => slider.Preset, preset));

        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-background: var(--color-action-neutral)")
            .And.Contain("--slider-end-background: var(--color-accent)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be(BaseColor.SliderResumeHandle);

        component.Render(parameters => parameters.Add(slider => slider.EndBackgroundColor, BaseColor.ActionCaution));
        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--color-action-caution)");

        component.Render(parameters => parameters.Add(slider => slider.Preset, preset).Add(slider => slider.EndBackgroundColor, null));
        component.Find(".prlab-slider").GetAttribute("style").Should()
            .Contain("--slider-end-background: var(--slider-background)");
        component.FindComponent<ButtonComponent<object>>().Instance.BackgroundColor.Should().Be(BaseColor.SliderResumeHandle);
    }

    [Fact]
    public void HandleInteractionColorsUsePresetAndExplicitOverrides()
    {
        var preset = SliderPreset.Resume() with
        {
            HandleHoverTextColor = BaseColor.Surface,
            HandleHoverIconColor = BaseColor.Accent,
            HandleClickTextColor = BaseColor.Text,
            HandleClickIconColor = BaseColor.TimerText
        };
        var component = Render<SliderComponent>(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.HandleHoverIconColor, null)
            .Add(slider => slider.HandleClickBackgroundColor, BaseColor.Accent));

        var handle = component.FindComponent<ButtonComponent<object>>().Instance;
        handle.HoverTextColor.Should().Be(BaseColor.Surface);
        handle.HoverIconColor.Should().BeNull();
        handle.HoverBackgroundColor.Should().Be(BaseColor.SliderResumeHandleHover);
        handle.ClickTextColor.Should().Be(BaseColor.Text);
        handle.ClickIconColor.Should().Be(BaseColor.TimerText);
        handle.ClickBackgroundColor.Should().Be(BaseColor.Accent);

        component.Render(parameters => parameters
            .Add(slider => slider.Preset, preset)
            .Add(slider => slider.HandleHoverBackgroundColor, null)
            .Add(slider => slider.HandleClickBackgroundColor, null));

        handle.HoverBackgroundColor.Should().BeNull();
        handle.ClickBackgroundColor.Should().BeNull();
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
