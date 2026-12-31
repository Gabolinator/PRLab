using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using PRLab.UI.Helpers;
using PRLab.UI.Mappers;
using PRLab.UI.Models.DesignTokens;
using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.ManualTest.Components.Pages;

public partial class DesignTokenPage : IAsyncDisposable
{
    [Inject]
    private IJSRuntime JSRuntime { get; set; } = null!;

    [CascadingParameter(Name = "PRLabTheme")]
    public string Theme { get; set; } = "mineral";

    private ElementReference _scope;
    private IJSObjectReference? _module;
    private string? _resolvedTheme;
    private Dictionary<string, string> _resolvedColors = new();

    private static IEnumerable<IGrouping<string, PaletteColor>> PaletteFamilies =>
        Enum.GetValues<PaletteColor>().GroupBy(color => new string(color.ToString().TakeWhile(char.IsLetter).ToArray()));

    private string ThemeName => Theme switch
    {
        "obsidian" => "Obsidian",
        "mineral-amber" => "Mineral Amber",
        _ => "Mineral"
    };

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_module is not null)
            {
                await _module.DisposeAsync();
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_resolvedTheme == Theme)
        {
            return;
        }

        var theme = Theme;
        _module ??= await JSRuntime.InvokeAsync<IJSObjectReference>("import", "./js/design-tokens.js");
        var names = ColorToken.All.Select(TokenName).ToArray();
        _resolvedColors = await _module.InvokeAsync<Dictionary<string, string>>("resolveColors", _scope, names);
        _resolvedTheme = theme;
        StateHasChanged();
    }

    private static string SizeStyle(BaseSize size) =>
        CssStyleHelper.Build(("width", BaseSizeMapper.GetCssValue(size)));

    private static string RadiusStyle(BaseRadius radius) =>
        CssStyleHelper.Build(("border-radius", BaseRadiusMapper.GetCssValue(radius)));

    private static string SwatchStyle(ColorToken color) =>
        CssStyleHelper.Build(("background-color", ColorTokenMapper.GetCssValue(color)));

    private static string TokenName(ColorToken color) => ColorTokenMapper.GetCssValue(color)[4..^1];

    private string ResolvedValue(ColorToken color) => _resolvedColors.GetValueOrDefault(TokenName(color), "…");
}
