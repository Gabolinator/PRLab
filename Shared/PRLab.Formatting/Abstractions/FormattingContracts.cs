using PRLab.Formatting.Models;
using PRLab.Formatting.Options;

namespace PRLab.Formatting.Abstractions;

public interface IPresentationBuilder<in TSource, out TPresentation>
{
    TPresentation Build(TSource source);
}

public interface IFormatter<TPresentation>
{
    DocumentFormatDefinition Format { get; }
    FormattedDocument FormatDocument(IReadOnlyCollection<TPresentation> presentations, FormattingOptions? options = null);
}

public interface IFormattingService<TPresentation>
{
    IReadOnlyCollection<DocumentFormatDefinition> Formats { get; }
    FormattedDocument FormatDocument(IReadOnlyCollection<TPresentation> presentations, DocumentFormat format, FormattingOptions? options = null);
}
