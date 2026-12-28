using PRLab.Formatting.Abstractions;
using PRLab.Formatting.Models;
using PRLab.Formatting.Options;

namespace PRLab.Formatting.Services;

public sealed class FormattingService<TPresentation>(IEnumerable<IFormatter<TPresentation>> formatters) : IFormattingService<TPresentation>
{
    private readonly IReadOnlyDictionary<DocumentFormat, IFormatter<TPresentation>> formattersByFormat =
        formatters.ToDictionary(formatter => formatter.Format.Format);

    public IReadOnlyCollection<DocumentFormatDefinition> Formats =>
        formattersByFormat.Values.Select(formatter => formatter.Format).ToArray();

    public FormattedDocument FormatDocument(IReadOnlyCollection<TPresentation> presentations, DocumentFormat format, FormattingOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(presentations);
        if (!formattersByFormat.TryGetValue(format, out var formatter))
        {
            throw new NotSupportedException($"No formatter is registered for {format}.");
        }

        return formatter.FormatDocument(presentations, options);
    }
}
