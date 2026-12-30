using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class TypographyMapperTests
{
    [Fact]
    public void EveryTextSizeMapsToItsCssVariable()
    {
        foreach (var size in Enum.GetValues<TextSize>())
        {
            TextSizeMapper.GetCssValue(size).Should().Be($"var(--font-size-{(int)size})");
        }
    }

    [Fact]
    public void EveryTextWeightMapsToItsCssVariable()
    {
        foreach (var weight in Enum.GetValues<TextWeight>())
        {
            TextWeightMapper.GetCssValue(weight).Should().Be($"var(--font-weight-{(int)weight})");
        }
    }

    [Theory]
    [InlineData(TextFont.InterTight, "var(--font-family-inter-tight)")]
    [InlineData(TextFont.SourceSansPro, "var(--font-family-source-sans-pro)")]
    public void TextFontMapsToItsCssVariable(TextFont font, string expected)
    {
        TextFontMapper.GetCssValue(font).Should().Be(expected);
    }

    [Fact]
    public void UndefinedTypographyTokensThrow()
    {
        Action getSize = () => TextSizeMapper.GetCssValue((TextSize)int.MaxValue);
        Action getWeight = () => TextWeightMapper.GetCssValue((TextWeight)int.MaxValue);
        Action getFont = () => TextFontMapper.GetCssValue((TextFont)int.MaxValue);

        getSize.Should().Throw<ArgumentOutOfRangeException>();
        getWeight.Should().Throw<ArgumentOutOfRangeException>();
        getFont.Should().Throw<ArgumentOutOfRangeException>();
    }
}
