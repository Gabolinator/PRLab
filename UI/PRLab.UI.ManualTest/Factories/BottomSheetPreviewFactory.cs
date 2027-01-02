using PRLab.UI.Models.Content;
using System.Collections.Immutable;
using PRLab.UI.Models.BottomSheets;
using PRLab.UI.Models.Enums;
using PRLab.UI.Models.Enums.DesignTokens;
using PRLab.UI.Models.Presets;
using PRLab.UI.Models.Styles;

namespace PRLab.UI.ManualTest.Factories;

internal static class BottomSheetPreviewFactory
{
    public static ImmutableArray<BottomSheetHeight> ViewportSnapPoints { get; } =
        [BottomSheetHeight.Relative(0.25), BottomSheetHeight.Relative(0.65), BottomSheetHeight.Full];

    public static ImmutableArray<BottomSheetHeight> MixedSnapPoints { get; } =
        [BottomSheetHeight.Fixed(BaseSize.Size56), BottomSheetHeight.Auto, BottomSheetHeight.Full];

    public static ButtonPreset SummaryAction(IconType icon) => ButtonPreset.Secondary() with
    {
        Icon = icon,
        Height = BaseSize.Size9,
        TextSize = TextSize.Small
    };

    public static BottomSheetPreset Customize(BottomSheetPreset preset) => preset with
    {
        Colors = new ComponentColors { BackgroundColor = SemanticColor.SurfaceSecondary },
        Dimensions = preset.Dimensions with { Width = BaseSize.Size88, Radius = BaseRadius.Radius4 },
        HandleColors = preset.HandleColors with { BackgroundColor = SemanticColor.Primary },
        HandleDimensions = preset.HandleDimensions with { Width = BaseSize.Size16 },
        Texts = new BottomSheetTexts
        {
            AriaLabel = "Modifier les paramètres de la série",
            DismissLabel = "Fermer le panneau de modification",
            CollapseLabel = "Réduire le panneau de modification",
            ExpandLabel = "Développer le panneau de modification"
        }
    };
}

