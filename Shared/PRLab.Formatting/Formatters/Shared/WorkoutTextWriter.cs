using System.Text;

namespace PRLab.Formatting.Formatters.Shared;

internal sealed class WorkoutTextWriter(bool markdown)
{
    private readonly StringBuilder text = new();
    private int baseIndent;

    public void AppendLine() => text.AppendLine();

    public void Heading(int level, string value)
    {
        if (markdown)
        {
            baseIndent = level - 1;
            text.Append('#', level).Append(' ').AppendLine(Escape(value.ReplaceLineEndings(" "))).AppendLine();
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

        if (indent == 0)
        {
            text.AppendLine(Escape(value)).AppendLine();
            return;
        }

        text.Append(' ', Math.Max(0, indent - baseIndent) * 4).Append("- ").AppendLine(Escape(value));
    }

    public override string ToString() => text.ToString();

    private static string Escape(string value)
    {
        var escaped = new StringBuilder();
        foreach (var character in value)
        {
            if ("\\`*_{}[]()#+-.!|<>~".Contains(character)) escaped.Append('\\');
            escaped.Append(character);
        }
        return escaped.ToString();
    }
}
