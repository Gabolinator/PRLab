using System.ComponentModel;
using System.Globalization;

using PRLab.UI.Models.Enums.DesignTokens;

namespace PRLab.UI.Models.DesignTokens;

public sealed class ColorTokenConverter : TypeConverter
{
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is string name)
        {
            if (Enum.TryParse<SemanticColor>(name, out var semantic) && Enum.IsDefined(semantic))
            {
                return (ColorToken)semantic;
            }

            if (Enum.TryParse<PaletteColor>(name, out var palette) && Enum.IsDefined(palette))
            {
                return (ColorToken)palette;
            }
        }

        return base.ConvertFrom(context, culture, value);
    }

    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        destinationType == typeof(string) && value is ColorToken color
            ? color.ToString()
            : base.ConvertTo(context, culture, value, destinationType);
}
