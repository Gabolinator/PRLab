using System.Globalization;
using System.Text;
using System.Xml;
using ExcelDataReader;
using ExcelDataReader.Exceptions;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Model.Source;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Infrastructure.WorkoutImport.Extraction.Excel.Model;

namespace PRLab.Infrastructure.WorkoutImport.Extraction.Excel;

public sealed class ExcelWorkoutSourceExtractor(
    IAppLogger logger)
    : IWorkoutSourceExtractor
{
    public static IReadOnlyList<string> SupportedExtensions { get; } = Array.AsReadOnly<string>([".xls",
        ".xlsx",
        ".xlsb"]);

    static ExcelWorkoutSourceExtractor()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public bool CanHandle(WorkoutImportSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source.Type != ImportSourceType.File ||
            string.IsNullOrWhiteSpace(source.FileName) ||
            source.Content is null)
        {
            return false;
        }

        var extension = Path.GetExtension(source.FileName);

        return SupportedExtensions.Contains(
            extension,
            StringComparer.OrdinalIgnoreCase);
    }

    public Task<IExtractedWorkoutSource> ExtractAsync(
        WorkoutImportSource source,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ct.ThrowIfCancellationRequested();

        if (!CanHandle(source))
        {
            throw new WorkoutImportExtractionException(
                $"Excel workout extraction does not support source '{source.SourceReference ?? source.FileName ?? source.Type.ToString()}'.");
        }

        logger.Log(
            nameof(ExcelWorkoutSourceExtractor),
            $"Extracting workout source: {source.FileName}");

        try
        {
            return Task.FromResult(ExtractWorkbook(source, ct));
        }
        catch (Exception exception) when (exception is ExcelReaderException or InvalidDataException
            or EndOfStreamException or XmlException)
        {
            throw new WorkoutImportExtractionException(
                $"Could not read Excel workout workbook '{source.SourceReference ?? source.FileName}': {exception.Message}",
                exception);
        }
    }

    private static IExtractedWorkoutSource ExtractWorkbook(WorkoutImportSource source, CancellationToken ct)
    {
        using var stream = new MemoryStream(source.Content!);
        using var reader = ExcelReaderFactory.CreateReader(stream);

        var sections = new List<ExtractedWorkoutSheet>();
        var normalizedText = new StringBuilder();

        var sheetSequence = 1;

        do
        {
            ct.ThrowIfCancellationRequested();

            var section = ExtractSheet(
                reader,
                sheetSequence,
                ct);

            if (section is not null)
            {
                sections.Add(section);

                if (normalizedText.Length > 0)
                {
                    normalizedText.AppendLine();
                    normalizedText.AppendLine();
                }

                normalizedText.AppendLine(
                    $"## {section.Name}");

                normalizedText.Append(section.RawText);
            }

            sheetSequence++;
        }
        while (reader.NextResult());

        return new ExtractedExcelWorkoutSource
        {
            SourceType = ImportSourceType.File,
            SourceName = source.SourceReference ?? source.FileName,
            NormalizedText = normalizedText.ToString().Trim(),
            Sheets = sections,
            Metadata = new Dictionary<string, string>
            {
                ["FileName"] = source.FileName!,
                ["SheetCount"] = sections.Count.ToString()
            }
        };
    }

    private static ExtractedWorkoutSheet? ExtractSheet(
        IExcelDataReader reader,
        int sequence,
        CancellationToken ct)
    {
        var rows = new List<ExtractedWorkoutRow>();
        var rawText = new StringBuilder();

        var rowNumber = 0;

        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();

            rowNumber++;

            var cells = ReadRow(
                reader,
                rowNumber);

            if (cells.Count == 0)
            {
                continue;
            }

            var rowText = string.Join(
                " | ",
                cells.Select(cell => cell.Value));

            rawText.AppendLine(rowText);

            rows.Add(
                new ExtractedWorkoutRow
                {
                    RowNumber = rowNumber,
                    Cells = cells,
                    RawText = rowText
                });
        }

        if (rows.Count == 0)
        {
            return null;
        }

        return new ExtractedWorkoutSheet
        {
            Name = reader.Name,
            Sequence = sequence,
            RawText = rawText.ToString().Trim(),
            Rows = rows,
            SourceReference = reader.Name
        };
    }

    private static IReadOnlyList<ExtractedWorkoutCell> ReadRow(
        IExcelDataReader reader,
        int rowNumber)
    {
        var cells = new List<ExtractedWorkoutCell>();

        for (var columnIndex = 0;
             columnIndex < reader.FieldCount;
             columnIndex++)
        {
            var rawValue = reader.GetValue(columnIndex);

            if (rawValue is null)
            {
                continue;
            }

            var value = FormatCellValue(rawValue);

            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var columnName = GetExcelColumnName(columnIndex);

            cells.Add(
                new ExtractedWorkoutCell
                {
                    ColumnIndex = columnIndex,
                    ColumnName = columnName,
                    Value = value,
                    SourceReference =
                        $"{reader.Name}!{columnName}{rowNumber}"
                });
        }

        return cells;
    }

    private static string FormatCellValue(object value)
    {
        return value switch
        {
            DateTime dateTime =>
                dateTime.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture),

            double number =>
                number.ToString(
                    CultureInfo.InvariantCulture),

            float number =>
                number.ToString(
                    CultureInfo.InvariantCulture),

            decimal number =>
                number.ToString(
                    CultureInfo.InvariantCulture),

            bool boolean =>
                boolean ? "true" : "false",

            _ =>
                value.ToString()?.Trim()
                ?? string.Empty
        };
    }

    private static string GetExcelColumnName(
        int columnIndex)
    {
        var columnNumber = columnIndex + 1;
        var columnName = string.Empty;

        while (columnNumber > 0)
        {
            columnNumber--;

            columnName =
                (char)('A' + columnNumber % 26) +
                columnName;

            columnNumber /= 26;
        }

        return columnName;
    }
}
