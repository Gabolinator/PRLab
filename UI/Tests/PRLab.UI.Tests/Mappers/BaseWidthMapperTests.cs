using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class BaseWidthMapperTests
{
    [Fact]
    public void EveryWidthMapsToItsCssVariable()
    {
        foreach (var width in Enum.GetValues<BaseWidth>())
        {
            BaseWidthMapper.GetCssValue(width).Should().Be($"var(--width-{(int)width})");
        }
    }

    [Fact]
    public void UndefinedWidthThrows()
    {
        Action getWidth = () => BaseWidthMapper.GetCssValue((BaseWidth)int.MaxValue);
        getWidth.Should().Throw<ArgumentOutOfRangeException>();
    }
}
