using System.Xml.Linq;
using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums;

namespace PRLab.UI.Tests.Mappers;

public class IconMapperTests
{
    [Fact]
    public void EveryIconMapsToAUniqueEmbeddedSvg()
    {
        var icons = Enum.GetValues<IconType>();
        var paths = icons.Select(IconMapper.GetPath).ToList();
        paths.Should().OnlyHaveUniqueItems();

        foreach (var icon in icons)
        {
            var path = IconMapper.GetPath(icon);
            path.Should().StartWith("_content/PRLab.UI/icons/").And.EndWith(".svg");

            var svg = IconMapper.GetSvg(icon);
            var document = XDocument.Parse(svg);
            document.Root!.Name.Should().Be(XName.Get("svg", "http://www.w3.org/2000/svg"));
            document.Root.Attributes("viewBox").Should().ContainSingle();
            svg.Should().Contain("currentColor");
        }
    }

    [Fact]
    public void MultiwordIconMapsToKebabCaseFileName()
    {
        IconMapper.GetPath(IconType.LightningBolt).Should().Be("_content/PRLab.UI/icons/lightning-bolt.svg");
    }

    [Fact]
    public void UndefinedIconThrows()
    {
        var invalid = (IconType)int.MaxValue;

        Action getPath = () => IconMapper.GetPath(invalid);
        Action getSvg = () => IconMapper.GetSvg(invalid);

        getPath.Should().Throw<ArgumentOutOfRangeException>();
        getSvg.Should().Throw<ArgumentOutOfRangeException>();
    }
}
