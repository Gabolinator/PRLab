using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Infrastructure.WorkoutImport.Interpretation.Matching;

namespace PRLab.Infrastructure.WorkoutImport.Interpretation.CoachExcel;

internal sealed class WorkoutAssistanceRecognizer(IReadOnlyList<string> contactLabels)
{
    private readonly System.Text.RegularExpressions.Regex[] contactPatterns = contactLabels
        .Where(label => !string.IsNullOrWhiteSpace(label))
        .Select(label => WorkoutTextMatching.CreatePhrasePattern(label, WorkoutTextMatching.WordStart, @"(?=[^\S\r\n]*$)"))
        .ToArray();

    public void AssociateSupport(WorkoutRowCells row, List<WorkoutImportSemanticItem> items)
    {
        var equipment = items.OfType<WorkoutEquipmentSemantic>()
            .Where(item => item.Relation == WorkoutEquipmentRelation.On)
            .ToLookup(item => item.Origin.Target);
        var consumedContacts = new HashSet<(int Column, TextSpan Span)>();

        for (var index = 0; index < items.Count; index++)
        {
            if (items[index] is not WorkoutAssistanceSemantic assistance || assistance.Mechanism == AssistanceMechanism.Partner)
            {
                continue;
            }

            var candidates = equipment[assistance.Origin.Target]
                .Select(item => (Equipment: item, Contact: FindContact(row, item.Origin.Source)))
                .ToArray();
            var withContact = candidates.Where(candidate => candidate.Contact is not null).ToArray();
            var matches = (withContact.Length > 0 ? withContact : candidates)
                .DistinctBy(candidate => (candidate.Equipment.EquipmentId, candidate.Equipment.Name, candidate.Contact))
                .ToArray();

            if (matches is [var match])
            {
                items[index] = assistance with { SupportEquipment = match.Equipment, ContactSource = match.Contact };
                if (match.Contact is { ColumnIndex: int column } contact && match.Equipment.EquipmentId.HasValue)
                {
                    consumedContacts.Add((column, new TextSpan(contact.Offset, match.Equipment.Origin.Source.Offset - contact.Offset)));
                }
            }
            else if (matches.Length > 1)
            {
                items[index] = assistance with { AssociationIssue = "The source identifies multiple possible support items." };
            }
        }

        foreach (var (column, span) in consumedContacts)
        {
            row.Cells[column].Consume(span, ConsumptionKind.Attribute);
        }
    }

    private WorkoutSemanticSource? FindContact(WorkoutRowCells row, WorkoutSemanticSource equipment)
    {
        var column = equipment.ColumnIndex;
        if (column is null)
        {
            return null;
        }

        var preceding = row.Cells[column.Value].GetUnconsumedText()
            .FirstOrDefault(fragment => fragment.Span.End == equipment.Offset);
        if (preceding is null)
        {
            return null;
        }

        var match = contactPatterns.Select(pattern => pattern.Match(preceding.Text))
            .Where(candidate => candidate.Success)
            .MaxBy(candidate => candidate.Length);
        if (match is null)
        {
            return null;
        }

        var offset = preceding.Span.Start + match.Index;
        var text = row.Cells[column.Value].Text[offset..(equipment.Offset + equipment.Length)];
        return equipment with { Text = text, Offset = offset };
    }
}
