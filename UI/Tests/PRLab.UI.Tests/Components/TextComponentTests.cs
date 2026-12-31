using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

using PRLab.UI.Models.Styles;

namespace PRLab.UI.Tests.Components;

public class TextComponentTests : BunitContext
{
    [Fact]
    public void TypographyAppliesBeforeIndividualOverridesAndCanReset()
    {
        var typography = new ComponentTypography
        {
            Size = TextSize.XXLarge,
            Weight = TextWeight.SemiBold,
            Font = TextFont.SourceSansPro
        };
        var component = Render<TextComponent>(parameters => parameters
            .Add(text => text.Text, "Workout")
            .Add(text => text.Weight, TextWeight.Bold)
            .Add(text => text.Typography, typography));

        component.Instance.Size.Should().Be(TextSize.XXLarge);
        component.Instance.Weight.Should().Be(TextWeight.Bold);
        component.Instance.Font.Should().Be(TextFont.SourceSansPro);
        typography.Weight.Should().Be(TextWeight.SemiBold);

        component.Render(parameters => parameters.Add(text => text.Typography, null));
        component.Instance.Size.Should().Be(TextSize.Small);
        component.Instance.Weight.Should().Be(TextWeight.Regular);
        component.Instance.Font.Should().Be(TextFont.InterTight);
    }

    [Fact]
    public void TextRendersWithDefaultTokens()
    {
        var component = Render<TextComponent>(parameters => parameters.Add(item => item.Text, "Workout"));
        var text = component.Find("span");

        text.TextContent.Should().Be("Workout");
        text.GetAttribute("style").Should()
            .Contain("--text-size: var(--font-size-sm)")
            .And.Contain("--text-weight: var(--font-weight-400)")
            .And.Contain("--text-font: var(--font-family-inter-tight)")
            .And.Contain("--text-color: var(--semantic-foreground)");
    }

    [Fact]
    public void UpdatedParametersChangeTextAndResolvedTokens()
    {
        var component = Render<TextComponent>(parameters => parameters.Add(item => item.Text, "Workout"));

        component.Render(parameters => parameters
            .Add(item => item.Text, "<Updated>")
            .Add(item => item.Size, TextSize.Size5XL)
            .Add(item => item.Weight, TextWeight.Bold)
            .Add(item => item.Font, TextFont.SourceSansPro)
            .Add(item => item.Color, SemanticColor.Primary));

        var text = component.Find("span");
        text.TextContent.Should().Be("<Updated>");
        text.Children.Should().BeEmpty();
        text.GetAttribute("style").Should()
            .Contain($"--text-size: {TextSizeMapper.GetCssValue(TextSize.Size5XL)}")
            .And.Contain($"--text-weight: {TextWeightMapper.GetCssValue(TextWeight.Bold)}")
            .And.Contain($"--text-font: {TextFontMapper.GetCssValue(TextFont.SourceSansPro)}")
            .And.Contain($"--text-color: {ColorTokenMapper.GetCssValue(SemanticColor.Primary)}");
    }
}
