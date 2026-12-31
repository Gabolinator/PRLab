using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class DesignTokenMapperTests
{
    [Fact]
    public void EveryBaseColorMapsToAUniqueCssVariable()
    {
        var values = Enum.GetValues<BaseColor>().Select(BaseColorMapper.GetCssValue).ToList();

        values.Should().OnlyHaveUniqueItems();
        values.Should().AllSatisfy(value => value.Should().StartWith("var(--color-").And.EndWith(")"));
        BaseColorMapper.GetCssValue(BaseColor.Background).Should().Be("var(--color-bg)");
        BaseColorMapper.GetCssValue(BaseColor.AccentTint50).Should().Be("var(--color-accent-tint-50)");
    }

    [Fact]
    public void NullableColorsCanUseDefaultOrExplicitFallback()
    {
        BaseColorMapper.GetCssValueOrDefault(BaseColor.Accent).Should().Be("var(--color-accent)");
        BaseColorMapper.GetCssValueOrDefault(BaseColor.Accent, "black").Should().Be("var(--color-accent)");
        BaseColorMapper.GetCssValueOrDefault(null).Should().Be("transparent");
        BaseColorMapper.GetCssValueOrDefault(null, "black").Should().Be("black");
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
        Action getColor = () => BaseColorMapper.GetCssValue((BaseColor)int.MaxValue);
        Action getRadius = () => BaseRadiusMapper.GetCssValue((BaseRadius)int.MaxValue);

        getColor.Should().Throw<ArgumentOutOfRangeException>();
        getRadius.Should().Throw<ArgumentOutOfRangeException>();
    }
}
