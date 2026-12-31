using FluentAssertions;
using PRLab.UI.Helpers;

namespace PRLab.UI.Tests.Helpers;

public class CssStyleHelperTests
{
    [Fact]
    public void BuildsOrderedCssDeclarations()
    {
        CssStyleHelper.Build(
            ("--color", "var(--semantic-primary)"),
            ("--radius", "var(--radius-12)"))
            .Should().Be("--color: var(--semantic-primary); --radius: var(--radius-12);");
    }

    [Fact]
    public void EmptyDeclarationsReturnEmptyString()
    {
        CssStyleHelper.Build().Should().BeEmpty();
    }
}
