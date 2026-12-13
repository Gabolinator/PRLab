using System.Text.RegularExpressions;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Common.Formatting;
using PRLab.Domain.Utilities;
using PRLab.Application.WorkoutImport.Model.Draft;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Application.WorkoutImport.Model.Reference;
using PRLab.Application.WorkoutImport.Value.Enum;
using PRLab.Application.WorkoutImport.Model.Semantic;
using PRLab.Infrastructure.WorkoutImport.Interpretation.Recognition;

namespace PRLab.Infrastructure.WorkoutImport.Interpretation.Matching;

internal sealed class ExerciseInterpreter(
    WorkoutImportProfile profile, IReadOnlyList<WorkoutImportExerciseReference> exercises)
{
    private readonly AttributeInterpreter attributes = new(profile);
    private readonly IReadOnlyList<ExerciseCandidate> candidates = BuildExerciseCandidates(profile, exercises);

    public IReadOnlyList<ExerciseTextMatch> Interpret(string text)
    {
        var matches = new List<ExerciseTextMatch>();
        var (candidate, start, end) = FindNextExercise(text, 0);

        while (candidate is not null)
        {
            var span = new TextSpan(start, end - start);
            var matchedText = span.Read(text);
            var (nextCandidate, nextStart, nextEnd) = FindNextExercise(text, end);
            var remainingText = text[end..nextStart].Trim();
            var selected = ResolveSharedAlias(candidate, text, span, nextStart, matches.Count == 0);
            var part = CreateExercisePart(text, selected, matchedText, remainingText);
            matches.Add(new ExerciseTextMatch(part, span));
            (candidate, start, end) = (nextCandidate, nextStart, nextEnd);
        }

        return matches;
    }

    private static WorkoutImportExercisePart CreateExercisePart(
        string sourceText, ExerciseCandidate candidate, string matchedText, string remainingText) =>
        new()
        {
            SourceText = sourceText,
            MatchedText = matchedText,
            RemainingText = remainingText.Length == 0 ? null : remainingText,
            ExerciseName = candidate.Exercise?.Name,
            ExerciseId = candidate.Exercise?.Id,
            ExpectedAttributes = GetExpectedAttributeForExercises(candidate.Exercise),
            Warning = GetExerciseMatchWarning(candidate, matchedText)
        };

    private static IReadOnlyList<WorkoutImportAttributeAssignment> GetExpectedAttributeForExercises(WorkoutImportExerciseReference? exerciseRef)
    {
        if (exerciseRef == null || exerciseRef.AllowedWorkTargetTypes == null)
        {
            return [];
        }

        var list = new List<WorkoutImportAttributeAssignment>();
        foreach (var type in exerciseRef.AllowedWorkTargetTypes)
        {
            list.Add(new WorkoutImportAttributeAssignment
            {
                Type   = WorkoutImportAttributeType.WorkType,
                Value = type.ToString(),
             });
        }

        return list;

    }

    private static string? GetExerciseMatchWarning(ExerciseCandidate candidate, string matchedText) =>
        candidate.Ambiguous
            ? $"Exercise name or alias '{matchedText}' is ambiguous."
            : candidate.Exercise is null
                ? $"Exercise alias '{matchedText}' points to a missing catalog exercise."
                : null;

    private static IReadOnlyList<ExerciseCandidate> BuildExerciseCandidates(
        WorkoutImportProfile profile,
        IReadOnlyList<WorkoutImportExerciseReference> exercises)
    {
        var exercisesByKey = exercises.ToLookup(exercise => exercise.NameKey);
        var names = exercises.Select(exercise => (Text: exercise.Name, Key: exercise.NameKey, Priority: 0));
        var domainAliases =
            exercises
                .SelectMany(exercise => exercise.Aliases
                    .Select(alias => (Text: alias, Key: exercise.NameKey, Priority: 1)));
        var profileAliases =
            profile.Aliases.Exercises
                .SelectMany(entry => entry.Value
                    .Select(alias => (Text: alias, Key: FormatingUtilities.NormalizeNameKey(entry.Key), Priority: 2)));

        var namesAndAliases =
            names
                .Concat(domainAliases)
                .Concat(profileAliases);
        var entriesByMatchText =
            namesAndAliases
                .Where(entry => !string.IsNullOrWhiteSpace(entry.Text))
                .GroupBy(entry => StringNormalization.NormalizeNonNullString(entry.Text));

        return entriesByMatchText
            .Select(group =>
            {
                var priority = group.Min(entry => entry.Priority);
                var targetKeys =
                    group
                        .Where(entry => entry.Priority == priority)
                        .Select(entry => entry.Key);
                return CreateExerciseCandidate(group.Key, targetKeys, exercisesByKey);
            })
            .ToList();
    }

    private static ExerciseCandidate CreateExerciseCandidate(
        string matchText,
        IEnumerable<string> targetKeys,
        ILookup<string, WorkoutImportExerciseReference> exercisesByKey)
    {
        var keys =
            targetKeys
                .Distinct()
                .ToList();
        var matches =
            keys
                .SelectMany(key => exercisesByKey[key])
                .ToList();

        var ambiguous = keys.Count > 1 || matches.Count > 1;
        var pattern = WorkoutTextMatching.CreatePhrasePattern(matchText, WorkoutTextMatching.WordStart, WorkoutTextMatching.WordEnd);
        var exercise = ambiguous ? null : matches.SingleOrDefault();
        return new ExerciseCandidate(pattern, exercise, ambiguous, matches);
    }

    private ExerciseCandidate ResolveSharedAlias(
        ExerciseCandidate candidate,
        string text,
        TextSpan span,
        int nextStart,
        bool isFirstMatch)
    {
        if (!candidate.Ambiguous || candidate.Matches.Count < 2)
        {
            return candidate;
        }

        var first = candidate.Matches[0];
        if (first.SingleMovementFamilyId is null || candidate.Matches.Any(item =>
                item.SingleMovementFamilyId != first.SingleMovementFamilyId ||
                item.SingleMovementLaterality != first.SingleMovementLaterality ||
                !item.EquipmentIds.ToHashSet().SetEquals(first.EquipmentIds)))
        {
            return candidate;
        }

        var qualifiers = attributes.Recognize(
            new WorkoutSemanticSource(text, null, 0),
            new WorkoutExerciseSemanticTarget(first.Id, null, span.Start),
            span,
            nextStart,
            isFirstMatch);
        var required = qualifiers.Items.OfType<WorkoutTechniqueSemantic>()
            .Select(item => item.RequiredTechnique)
            .Distinct()
            .ToArray();
        if (required is not [{ } technique])
        {
            return candidate;
        }

        var compatible = candidate.Matches.Where(item => item.SingleMovementTechnique == technique).Take(2).ToArray();
        return compatible.Length == 1
            ? candidate with { Exercise = compatible[0], Ambiguous = false }
            : candidate;
    }

    private (ExerciseCandidate? Candidate, int Start, int End) FindNextExercise(string text, int offset)
    {
        ExerciseCandidate? bestCandidate = null;
        var bestStart = text.Length;
        var bestLength = 0;

        foreach (var candidate in candidates)
        {
            var match = candidate.Pattern.Match(text, offset);
            if (!match.Success)
            {
                continue;
            }

            var startsEarlier = match.Index < bestStart;
            var isLongerAtSameStart = match.Index == bestStart && match.Length > bestLength;
            if (startsEarlier || isLongerAtSameStart)
            {
                bestCandidate = candidate;
                bestStart = match.Index;
                bestLength = match.Length;
            }
        }

        return (bestCandidate, bestStart, bestStart + bestLength);
    }

    private sealed record ExerciseCandidate(
        Regex Pattern,
        WorkoutImportExerciseReference? Exercise,
        bool Ambiguous,
        IReadOnlyList<WorkoutImportExerciseReference> Matches);

}

internal sealed record ExerciseTextMatch(WorkoutImportExercisePart Part, TextSpan Span);
