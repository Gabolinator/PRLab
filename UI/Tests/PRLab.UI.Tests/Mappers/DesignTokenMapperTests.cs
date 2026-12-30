using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models;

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

    [Theory]
    [InlineData(BaseRadius.Radius12, "var(--radius-12)")]
    [InlineData(BaseRadius.Radius16, "var(--radius-16)")]
    [InlineData(BaseRadius.Radius24, "var(--radius-24)")]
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
