using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class BaseHeightMapperTests
{
    [Fact]
    public void EveryHeightMapsToItsCssVariable()
    {
        foreach (var height in Enum.GetValues<BaseHeight>())
        {
            BaseHeightMapper.GetCssValue(height).Should().Be($"var(--height-{(int)height})");
        }
    }

    [Fact]
    public void UndefinedHeightThrows()
    {
        Action getHeight = () => BaseHeightMapper.GetCssValue((BaseHeight)int.MaxValue);
        getHeight.Should().Throw<ArgumentOutOfRangeException>();
    }
}
