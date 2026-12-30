using Bunit;
using FluentAssertions;
using PRLab.UI.Components;
using PRLab.UI.Models;

namespace PRLab.UI.Tests.Components;

public class ButtonComponentTests : BunitContext
{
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
            .Add(button => button.Icon, Icon.Clipboard)
            .Add(button => button.IconPosition, ButtonIconPosition.Trailing)
            .Add(button => button.Color, BaseColor.Text)
            .Add(button => button.IconColor, BaseColor.Accent)
            .Add(button => button.BackgroundColor, null)
            .Add(button => button.BorderColor, BaseColor.Divider)
            .Add(button => button.Radius, BaseRadius.Radius24)
            .Add(button => button.Height, BaseHeight.Height56));

        var button = component.Find("button");
        button.GetAttribute("style").Should()
            .Contain("--button-background: transparent")
            .And.Contain("--button-border: var(--color-divider)")
            .And.Contain("--button-radius: var(--radius-24)")
            .And.Contain("--button-height: var(--height-56)");
        component.FindComponent<TextComponent>().Instance.Color.Should().Be(BaseColor.Text);
        component.FindComponent<IconComponent>().Instance.Color.Should().Be(BaseColor.Accent);
        var group = component.Find(".button-content");
        group.Children[0].TextContent.Should().Be("Log results");
        group.Children[1].QuerySelector("svg").Should().NotBeNull();
    }

    [Fact]
    public void IconOnlyButtonHasAccessibleNameAndUsesForegroundColorByDefault()
    {
        var component = Render<ButtonComponent<string>>(parameters => parameters
            .Add(button => button.Icon, Icon.Pause)
            .Add(button => button.AriaLabel, "Pause workout")
            .Add(button => button.Color, BaseColor.TimerText));

        component.Find("button").GetAttribute("aria-label").Should().Be("Pause workout");
        component.FindComponents<TextComponent>().Should().BeEmpty();
        component.FindComponent<IconComponent>().Instance.Color.Should().Be(BaseColor.TimerText);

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
            .Add(button => button.TextSize, TextSize.Size18)
            .Add(button => button.TextWeight, TextWeight.Bold)
            .Add(button => button.Value, -10)
            .Add(button => button.OnClick, value => adjustment = value));

        var labels = component.FindComponents<TextComponent>();
        labels.Select(label => label.Instance.Text).Should().Equal("−10", "sec");
        labels[0].Instance.Size.Should().Be(TextSize.Size18);
        labels[1].Instance.Size.Should().Be(TextSize.Size10);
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
            .Add(button => button.Icon, Icon.LightningBolt)
            .Add(button => button.Layout, ButtonLayout.QuickAction)
            .Add(button => button.Color, BaseColor.Text)
            .Add(button => button.DetailColor, BaseColor.Muted)
            .Add(button => button.Value, "quick-training")
            .Add(button => button.OnClick, value => returnedValue = value));

        component.Find("button").ClassList.Should().Contain("quick-action");
        var group = component.Find(".button-content");
        group.Children[0].QuerySelector("svg").Should().NotBeNull();
        group.QuerySelector(".button-title")!.TextContent.Should().Be("Quick training");
        group.QuerySelector(".button-detail")!.TextContent.Should().Be("Templates & favourites");
        component.FindComponents<TextComponent>()[1].Instance.Color.Should().Be(BaseColor.Muted);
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
}
