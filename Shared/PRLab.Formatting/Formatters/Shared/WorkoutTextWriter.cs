using System.Text;
using System.Text.RegularExpressions;

namespace PRLab.Formatting.Formatters.Shared;

internal sealed class WorkoutTextWriter(bool markdown)
{
    private static readonly Regex orderedListMarker = new(@"^\d{1,9}[.)](?=\s|$)", RegexOptions.CultureInvariant);
    private readonly StringBuilder text = new();
    private int? groupIndent;

    public bool IsMarkdown => markdown;

    public void StartBlock()
    {
        if (markdown)
            Paragraph("---");
        else
            text.AppendLine();
    }

    public void Heading(int level, string value)
    {
        if (markdown)
        {
            Paragraph(new string('#', level) + " " + Escape(value.ReplaceLineEndings(" ")));
        }
        else
        {
            Line(level == 3 ? 1 : 0, value);
        }
    }

    public void Line(int indent, string value)
    {
        if (!markdown)
        {
            text.Append(' ', indent * 2).AppendLine(value);
            return;
        }

        var escaped = EscapeBlockStart(value);
        if (indent < 3)
            Paragraph(escaped);
        else
            Bullet(indent, escaped);
    }

    public void Emphasized(int indent, string value)
    {
        if (markdown)
            Paragraph(FormatLines(value, line => Bold(Escape(line))));
        else
            PlainLines(indent, value);
    }

    public void Group(int indent, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (markdown)
        {
            groupIndent = null;
            Bullet(indent, FormatLines(value, line => Bold(Escape(line))));
            groupIndent = indent;
        }
        else
        {
            PlainLines(indent, value);
        }
    }

    public void Detail(int indent, string label, string? value, bool includePlainTextLabel = true)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!markdown)
        {
            PlainLines(indent, includePlainTextLabel ? $"{label}: {value}" : value);
            return;
        }

        var detail = Bold(Escape(label) + ":") + " " + FormatLines(value, EscapeBlockStart);
        if (indent < 3)
            Paragraph(detail);
        else
            Bullet(indent, detail);
    }

    public void Note(int indent, string? label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        var note = label is null ? value : $"{label}: {value}";
        if (!markdown)
        {
            PlainLines(indent, note);
            return;
        }

        var styled = FormatLines(note, line => Italic(Escape(line)));
        if (indent >= 4)
            Bullet(indent, styled);
        else
            Paragraph(styled);
    }

    public override string ToString() => text.ToString();

    private void PlainLines(int indent, string value)
    {
        foreach (var line in value.ReplaceLineEndings("\n").Split('\n'))
            Line(indent, line);
    }

    private void Paragraph(string value)
    {
        groupIndent = null;
        BlankLine();
        text.AppendLine(value);
        BlankLine();
    }

    private void Bullet(int indent, string value)
    {
        var nesting = groupIndent is { } parent && indent > parent ? 1 : 0;
        if (nesting == 0)
            groupIndent = null;

        var lines = value.ReplaceLineEndings("\n").Split('\n');
        text.Append(' ', nesting * 4).Append("- ").AppendLine(lines[0]);
        foreach (var line in lines.Skip(1))
            text.Append(' ', nesting * 4 + 2).AppendLine(line);
    }

    private void BlankLine()
    {
        if (text.Length == 0) return;
        if (text[^1] != '\n') text.AppendLine();
        var previous = text.Length - 2;
        if (previous >= 0 && text[previous] == '\r') previous--;
        if (previous < 0 || text[previous] != '\n') text.AppendLine();
    }

    private static string FormatLines(string value, Func<string, string> format) =>
        string.Join("  \n", value.ReplaceLineEndings("\n").Split('\n').Select(line =>
            string.IsNullOrWhiteSpace(line) ? string.Empty : format(line.Trim())));

    private static string Bold(string value) => $"**{value}**";

    private static string Italic(string value) => $"*{value}*";

    private static string EscapeBlockStart(string value)
    {
        var escaped = Escape(value.Trim());
        if (escaped.StartsWith('-') || escaped.StartsWith('+') || escaped.StartsWith('='))
            return "\\" + escaped;

        var marker = orderedListMarker.Match(escaped);
        return marker.Success ? escaped.Insert(marker.Length - 1, "\\") : escaped;
    }

    private static string Escape(string value)
    {
        var escaped = new StringBuilder();
        foreach (var character in value)
        {
            switch (character)
            {
                case '&': escaped.Append("&amp;"); break;
                case '<': escaped.Append("&lt;"); break;
                case '>': escaped.Append("&gt;"); break;
                default:
                    if ("\\`*_{}[]#!|~".Contains(character)) escaped.Append('\\');
                    escaped.Append(character);
                    break;
            }
        }
        return escaped.ToString();
    }
}
