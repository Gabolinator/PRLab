using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class TypographyMapperTests
{
    [Theory]
    [InlineData(TextSize.XXSmall, "var(--font-size-2xs)")]
    [InlineData(TextSize.XSmall, "var(--font-size-xs)")]
    [InlineData(TextSize.Small, "var(--font-size-sm)")]
    [InlineData(TextSize.Medium, "var(--font-size-md)")]
    [InlineData(TextSize.Large, "var(--font-size-lg)")]
    [InlineData(TextSize.XLarge, "var(--font-size-xl)")]
    [InlineData(TextSize.XXLarge, "var(--font-size-2xl)")]
    [InlineData(TextSize.XXXLarge, "var(--font-size-3xl)")]
    [InlineData(TextSize.Size4XL, "var(--font-size-4xl)")]
    [InlineData(TextSize.Size5XL, "var(--font-size-5xl)")]
    [InlineData(TextSize.Size6XL, "var(--font-size-6xl)")]
    [InlineData(TextSize.Size7XL, "var(--font-size-7xl)")]
    [InlineData(TextSize.Size8XL, "var(--font-size-8xl)")]
    public void TextSizeMapsToItsCssVariable(TextSize size, string expected)
    {
        TextSizeMapper.GetCssValue(size).Should().Be(expected);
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
