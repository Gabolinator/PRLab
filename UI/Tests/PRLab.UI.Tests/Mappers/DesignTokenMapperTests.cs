using System.ComponentModel;
using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class DesignTokenMapperTests
{
    [Fact]
    public void EveryPaletteAndSemanticColorMapsToAUniqueCssVariable()
    {
        var palette = Enum.GetValues<PaletteColor>().Select(PaletteColorMapper.GetCssValue).ToList();
        var semantic = Enum.GetValues<SemanticColor>().Select(SemanticColorMapper.GetCssValue).ToList();

        palette.Should().OnlyHaveUniqueItems();
        semantic.Should().OnlyHaveUniqueItems();
        palette.Should().AllSatisfy(value => value.Should().StartWith("var(--palette-").And.EndWith(")"));
        semantic.Should().AllSatisfy(value => value.Should().StartWith("var(--semantic-").And.EndWith(")"));
        palette.Concat(semantic).Should().OnlyHaveUniqueItems();
        ColorTokenMapper.GetCssValue(SemanticColor.Background).Should().Be("var(--semantic-background)");
        ColorTokenMapper.GetCssValue(PaletteColor.Primary500).Should().Be("var(--palette-primary-500)");
    }

    [Fact]
    public void AllColorTokensRoundTripThroughTheSelectionConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ColorToken));
        foreach (var color in ColorToken.All)
        {
            converter.ConvertFromInvariantString(color.ToString()).Should().Be(color);
            converter.ConvertToInvariantString(color).Should().Be(color.ToString());
        }
    }

    [Fact]
    public void NullableColorsCanUseDefaultOrExplicitFallback()
    {
        ColorTokenMapper.GetCssValueOrDefault(SemanticColor.Primary).Should().Be("var(--semantic-primary)");
        ColorTokenMapper.GetCssValueOrDefault(SemanticColor.Primary, "black").Should().Be("var(--semantic-primary)");
        ColorTokenMapper.GetCssValueOrDefault(null).Should().Be("transparent");
        ColorTokenMapper.GetCssValueOrDefault(null, "black").Should().Be("black");
    }

    [Theory]
    [InlineData(BaseRadius.Radius0, "var(--radius-0)")]
    [InlineData(BaseRadius.Radius2, "var(--radius-2)")]
    [InlineData(BaseRadius.Radius3, "var(--radius-3)")]
    [InlineData(BaseRadius.Radius4, "var(--radius-4)")]
    [InlineData(BaseRadius.Radius6, "var(--radius-6)")]
    [InlineData(BaseRadius.Radius10, "var(--radius-10)")]
    [InlineData(BaseRadius.Radius12, "var(--radius-12)")]
    [InlineData(BaseRadius.Radius16, "var(--radius-16)")]
    [InlineData(BaseRadius.Radius17, "var(--radius-17)")]
    [InlineData(BaseRadius.Radius18, "var(--radius-18)")]
    [InlineData(BaseRadius.Radius20, "var(--radius-20)")]
    [InlineData(BaseRadius.Radius22, "var(--radius-22)")]
    [InlineData(BaseRadius.Radius23, "var(--radius-23)")]
    [InlineData(BaseRadius.Radius24, "var(--radius-24)")]
    [InlineData(BaseRadius.Radius26, "var(--radius-26)")]
    [InlineData(BaseRadius.Radius28, "var(--radius-28)")]
    [InlineData(BaseRadius.Radius32, "var(--radius-32)")]
    public void BaseRadiusMapsToItsCssVariable(BaseRadius radius, string expected)
    {
        BaseRadiusMapper.GetCssValue(radius).Should().Be(expected);
    }

    [Fact]
    public void UndefinedTokensThrow()
    {
        Action getPalette = () => PaletteColorMapper.GetCssValue((PaletteColor)int.MaxValue);
        Action getSemantic = () => SemanticColorMapper.GetCssValue((SemanticColor)int.MaxValue);
        Action getRadius = () => BaseRadiusMapper.GetCssValue((BaseRadius)int.MaxValue);

        getPalette.Should().Throw<ArgumentOutOfRangeException>();
        getSemantic.Should().Throw<ArgumentOutOfRangeException>();
        getRadius.Should().Throw<ArgumentOutOfRangeException>();
    }
}
