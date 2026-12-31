using Bunit;
using FluentAssertions;
using PRLab.UI.Components.Base;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.DesignTokens;

namespace PRLab.UI.Tests.Components;

public class IconComponentTests : BunitContext
{
    [Fact]
    public void EveryIconRendersItsMatchingAssetInBlackByDefault()
    {
        foreach (var icon in Enum.GetValues<IconType>())
        {
            var component = Render<IconComponent>(parameters => parameters.Add(item => item.Value, icon));
            var image = component.Find("[role=img]");

            image.GetAttribute("style").Should().Contain("--icon-color: black");
            image.QuerySelector("svg")!.OuterHtml.MarkupMatches(IconMapper.GetSvg(icon));
            image.GetAttribute("aria-label").Should().Be(icon.ToString());
        }
    }

    [Fact]
    public void EveryColorTokenCanBeAppliedToAnIcon()
    {
        var component = Render<IconComponent>(parameters => parameters.Add(item => item.Value, IconType.Checkmark));

        foreach (var color in ColorToken.All)
        {
            component.Render(parameters => parameters.Add(item => item.Color, color));

            component.Find("[role=img]").GetAttribute("style").Should()
                .Contain($"--icon-color: {ColorTokenMapper.GetCssValue(color)}");
        }

        component.Render(parameters => parameters.Add(item => item.Color, null));
        component.Find("[role=img]").GetAttribute("style").Should().Contain("--icon-color: black");
    }
}
