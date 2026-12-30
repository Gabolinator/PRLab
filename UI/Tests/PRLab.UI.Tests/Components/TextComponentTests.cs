using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Components;

public class TextComponentTests : BunitContext
{
    [Fact]
    public void TextRendersWithDefaultTokens()
    {
        var component = Render<TextComponent>(parameters => parameters.Add(item => item.Text, "Workout"));
        var text = component.Find("span");

        text.TextContent.Should().Be("Workout");
        text.GetAttribute("style").Should()
            .Contain("--text-size: var(--font-size-14)")
            .And.Contain("--text-weight: var(--font-weight-400)")
            .And.Contain("--text-font: var(--font-family-inter-tight)")
            .And.Contain("--text-color: var(--color-text)");
    }

    [Fact]
    public void UpdatedParametersChangeTextAndResolvedTokens()
    {
        var component = Render<TextComponent>(parameters => parameters.Add(item => item.Text, "Workout"));

        component.Render(parameters => parameters
            .Add(item => item.Text, "<Updated>")
            .Add(item => item.Size, TextSize.Size36)
            .Add(item => item.Weight, TextWeight.Bold)
            .Add(item => item.Font, TextFont.SourceSansPro)
            .Add(item => item.Color, BaseColor.Accent));

        var text = component.Find("span");
        text.TextContent.Should().Be("<Updated>");
        text.Children.Should().BeEmpty();
        text.GetAttribute("style").Should()
            .Contain($"--text-size: {TextSizeMapper.GetCssValue(TextSize.Size36)}")
            .And.Contain($"--text-weight: {TextWeightMapper.GetCssValue(TextWeight.Bold)}")
            .And.Contain($"--text-font: {TextFontMapper.GetCssValue(TextFont.SourceSansPro)}")
            .And.Contain($"--text-color: {BaseColorMapper.GetCssValue(BaseColor.Accent)}");
    }
}
