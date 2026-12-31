using System.Text.RegularExpressions;
using FluentAssertions;
using PRLab.UI.Mappers;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Tests.Mappers;

public class DesignTokenStylesheetTests
{
    [Fact]
    public void PaletteAndSemanticMappersResolveOnlyDefinedTokens()
    {
        var directory = FindDesignTokenDirectory();
        var palette = ReadDeclarations(Path.Combine(directory, "palette.css"));
        var semantic = ReadDeclarations(Path.Combine(directory, "semantic-colors.css"));

        palette.Keys.Should().BeEquivalentTo(Enum.GetValues<PaletteColor>().Select(color => VariableName(PaletteColorMapper.GetCssValue(color))));
        palette.Values.Should().OnlyHaveUniqueItems();
        palette.Values.Should().OnlyContain(value => Regex.IsMatch(value, "^#[0-9A-Fa-f]{6}$"));

        semantic.Keys.Should().BeEquivalentTo(Enum.GetValues<SemanticColor>().Select(color => VariableName(SemanticColorMapper.GetCssValue(color))));
        semantic.Values.Should().OnlyContain(value => value.StartsWith("var(--palette-") && palette.ContainsKey(VariableName(value)));
    }

    [Fact]
    public void ThemeMappingsUseTheExistingPaletteAndAmberOnlyOverridesWorkoutProgress()
    {
        var directory = FindDesignTokenDirectory();
        var palette = ReadDeclarations(Path.Combine(directory, "palette.css"));
        var semantic = ReadDeclarations(Path.Combine(directory, "semantic-colors.css"));
        var obsidian = ReadDeclarations(Path.Combine(directory, "themes", "obsidian.css"));
        var amber = ReadDeclarations(Path.Combine(directory, "themes", "mineral-amber.css"));

        obsidian.Keys.Should().OnlyContain(key => semantic.ContainsKey(key));
        obsidian.Values.Should().OnlyContain(value => value.StartsWith("var(--palette-") && palette.ContainsKey(VariableName(value)));
        obsidian["--semantic-primary"].Should().Be(PaletteColorMapper.GetCssValue(PaletteColor.Purple500));
        obsidian["--semantic-surface"].Should().Be(PaletteColorMapper.GetCssValue(PaletteColor.Slate900));
        obsidian["--semantic-foreground-inverse-muted"].Should().Be(obsidian["--semantic-surface-inverse-muted"]);
        semantic["--semantic-foreground-inverse-muted"].Should().Be(semantic["--semantic-surface-inverse-muted"]);
        amber.Should().ContainSingle().Which.Key.Should().Be("--workout-progress-theme-fill");
        amber["--workout-progress-theme-fill"].Should().Be(SemanticColorMapper.GetCssValue(SemanticColor.Warning));
    }

    private static string VariableName(string cssValue) => cssValue[4..^1];

    private static Dictionary<string, string> ReadDeclarations(string path) =>
        Regex.Matches(File.ReadAllText(path), @"(--[\w-]+)\s*:\s*([^;]+);")
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value.Trim());

    private static string FindDesignTokenDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "PRLab.UI", "wwwroot", "css", "design-tokens");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new DirectoryNotFoundException("PRLab.UI design tokens were not found.");
    }
}
