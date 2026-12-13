using System.Globalization;
using System.Text.RegularExpressions;
using PRLab.Domain.Model.Value.Enum.Equipment;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Infrastructure.WorkoutImport.Interpretation.Matching;
using PRLab.Infrastructure.WorkoutImport.Interpretation.Parsing;
using PRLab.Application.WorkoutImport.Exceptions;

namespace PRLab.Infrastructure.WorkoutImport.Interpretation.Recognition;

internal sealed class WorkoutSetupRecognizer(WorkoutImportProfile profile)
{
    private static readonly Regex executionDuration = new(
        @"\G[^\S\r\n]+(?<duration>[0-9]+)\s*" + WorkoutPrescriptionSyntax.DurationUnit + WorkoutTextMatching.WordEnd,
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex heightPattern = new(
        @"(?<![\p{L}\p{N}_.-])(?<height>[0-9]+(?:\.[0-9]+)?)\s*cm(?![\p{L}\p{N}_/])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static IEnumerable<EquipmentHeightTextMatch> FindEquipmentHeights(WorkoutSemanticSource source)
    {
        foreach (Match match in heightPattern.Matches(source.Text))
        {
            var heightText = match.Groups["height"].Value;
            if (decimal.TryParse(heightText, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var height) &&
                height > 0)
            {
                var matchedSource = source with { Text = match.Value, Offset = source.Offset + match.Index };
                yield return new EquipmentHeightTextMatch(matchedSource, height);
            }
        }
    }

    public static (WorkoutEquipmentSemantic? Equipment, string? Warning) RecognizeEquipmentHeight(
        EquipmentHeightTextMatch match,
        WorkoutExerciseSemanticTarget? target,
        IReadOnlyList<WorkoutImportEquipmentReference> equipment)
    {
        var configurableEquipment =
            equipment
                .Where(reference => reference.SupportedConfigurationTypes.Contains(EquipmentConfigurationType.Height))
                .ToList();
        if (configurableEquipment.Count == 0)
        {
            return (null, null);
        }

        if (configurableEquipment.Count > 1)
        {
            var names = string.Join(", ", configurableEquipment.Select(reference => reference.Name));
            return (null, $"Ambiguous equipment height '{match.Source.Text}': {names}.");
        }

        var reference = configurableEquipment[0];
        WorkoutSemanticTarget semanticTarget = target is null
            ? new WorkoutScopeSemanticTarget(WorkoutSemanticScope.Equipment)
            : target;
        var origin = new WorkoutSemanticOrigin(match.Source, semanticTarget);
        var configuredEquipment = new WorkoutEquipmentSemantic(origin, reference.Name, HeightCentimeters: match.Centimeters)
        {
            EquipmentId = reference.Id
        };

        return (configuredEquipment, null);
    }

    public IEnumerable<WorkoutImportSemanticItem> FindExerciseCues(
        WorkoutSemanticSource source,
        WorkoutExerciseSemanticTarget target)
    {
        foreach (var cue in FindExecutionCues(source, target))
        {
            yield return cue;
        }

        foreach (var match in FindPhrases(source.Text, profile.Aliases.SelfPaced))
        {
            yield return new WorkoutSelfPacedSemantic(CreateOrigin(source, target, match));
        }
    }

    public IEnumerable<WorkoutExecutionCueSemantic> FindExecutionCues(
        WorkoutSemanticSource source,
        WorkoutExerciseSemanticTarget target)
    {
        var candidates = FindExecutionCandidates(source, target)
            .OrderByDescending(cue => cue.Origin.Source.Length)
            .ThenBy(cue => cue.Origin.Source.Offset);
        var selected = new List<WorkoutExecutionCueSemantic>();
        foreach (var cue in candidates)
        {
            var span = cue.Origin.Source;
            if (selected.Any(item => item.Origin.Source.Offset < span.Offset + span.Length &&
                span.Offset < item.Origin.Source.Offset + item.Origin.Source.Length))
            {
                continue;
            }

            selected.Add(cue);
        }

        return selected.OrderBy(cue => cue.Origin.Source.Offset);
    }

    private IEnumerable<WorkoutExecutionCueSemantic> FindExecutionCandidates(
        WorkoutSemanticSource source,
        WorkoutExerciseSemanticTarget target)
    {
        foreach (var (match, qualifier) in FindAliases(source.Text, profile.Execution.DynamicQualifiers))
        {
            var (origin, seconds) = ReadExecutionDuration(source, target, match);
            yield return new WorkoutDynamicExecutionSemantic(
                origin,
                WorkoutExecutionScope.Rep,
                qualifier.Phase,
                qualifier.Intent,
                seconds ?? qualifier.DurationSeconds,
                seconds.HasValue);
        }

        foreach (var (match, qualifier) in FindAliases(source.Text, profile.Execution.StationaryQualifiers))
        {
            var (origin, seconds) = ReadExecutionDuration(source, target, match);
            yield return new WorkoutStationaryExecutionSemantic(
                origin,
                WorkoutExecutionScope.Rep,
                qualifier.Intent,
                qualifier.Position,
                seconds ?? qualifier.DurationSeconds,
                seconds.HasValue);
        }
    }

    private static (WorkoutSemanticOrigin Origin, int? Seconds) ReadExecutionDuration(
        WorkoutSemanticSource source,
        WorkoutExerciseSemanticTarget target,
        Match phrase)
    {
        var origin = CreateOrigin(source, target, phrase);
        var duration = executionDuration.Match(source.Text, phrase.Index + phrase.Length);
        if (!duration.Success)
        {
            return (origin, null);
        }

        if (!WorkoutPrescriptionSyntax.TryReadSeconds(duration, out var seconds))
        {
            throw new WorkoutImportInterpretationException(
                $"Execution duration '{duration.Value.Trim()}' at {source.Reference} is out of range.");
        }

        return (origin with { Source = origin.Source with { Text = phrase.Value + duration.Value } }, seconds);
    }

    public IReadOnlyList<WorkoutImportSemanticItem> RecognizeBlockHeading(WorkoutSemanticSource source)
    {
        var target = new WorkoutScopeSemanticTarget(WorkoutSemanticScope.Block);
        var blockTypes =
            FindAliases(source.Text, profile.Mappings.BlockTypes)
                .Select(entry => new WorkoutBlockTypeSemantic(CreateOrigin(source, target, entry.Match), entry.Value))
                .ToList();
        if (blockTypes.Count != 1)
        {
            return [];
        }

        var intensities = FindAliases(source.Text, profile.Mappings.Intensities)
            .Select(entry => new WorkoutIntensitySemantic(CreateOrigin(source, target, entry.Match), entry.Value));
        var headingItems =
            blockTypes.Cast<WorkoutImportSemanticItem>()
                .Concat(intensities)
                .OrderBy(item => item.Origin.Source.Offset)
                .ToList();
        var offset = 0;
        foreach (var item in headingItems)
        {
            var start = item.Origin.Source.Offset - source.Offset;
            if (start < offset || !string.IsNullOrWhiteSpace(source.Text[offset..start]))
            {
                return [];
            }

            offset = start + item.Origin.Source.Length;
        }

        return string.IsNullOrWhiteSpace(source.Text[offset..]) ? headingItems : [];
    }

    private static IEnumerable<(Match Match, TValue Value)> FindAliases<TValue>(
        string text,
        IReadOnlyDictionary<string, TValue> aliases)
    {
        foreach (var (phrase, value) in aliases)
        {
            if (string.IsNullOrWhiteSpace(phrase))
            {
                continue;
            }

            var pattern = WorkoutTextMatching.CreatePhrasePattern(
                phrase,
                WorkoutTextMatching.WordStart,
                WorkoutTextMatching.WordEnd);
            foreach (Match match in pattern.Matches(text))
            {
                yield return (match, value);
            }
        }
    }

    private static IEnumerable<Match> FindPhrases(string text, IReadOnlyList<string> phrases)
    {
        foreach (var phrase in phrases)
        {
            if (string.IsNullOrWhiteSpace(phrase))
            {
                continue;
            }

            var pattern = WorkoutTextMatching.CreatePhrasePattern(phrase, WorkoutTextMatching.WordStart, WorkoutTextMatching.WordEnd);
            foreach (Match match in pattern.Matches(text))
            {
                yield return match;
            }
        }
    }

    private static WorkoutSemanticOrigin CreateOrigin(WorkoutSemanticSource source, WorkoutSemanticTarget target, Match match)
    {
        var matchSource = source with { Text = match.Value, Offset = source.Offset + match.Index };

        return new WorkoutSemanticOrigin(matchSource, target);
    }
}

internal sealed record EquipmentHeightTextMatch(WorkoutSemanticSource Source, decimal Centimeters);
