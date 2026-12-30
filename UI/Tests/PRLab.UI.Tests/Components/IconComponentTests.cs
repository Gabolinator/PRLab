using Bunit;
using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models;
using PRLab.UI.Components;

namespace PRLab.UI.Tests.Components;

public class IconComponentTests : BunitContext
{
    [Fact]
    public void EveryIconRendersItsMatchingAsset()
    {
        foreach (var icon in Enum.GetValues<Icon>())
        {
            var component = Render<IconComponent>(parameters => parameters.Add(item => item.Value, icon));
            var image = component.Find("img");

            image.GetAttribute("src").Should().Be(IconMapper.GetPath(icon));
            image.GetAttribute("alt").Should().Be(icon.ToString());
        }
    }
}
