using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value.Enum.Movement;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private HashSet<MovementPattern> PatternValues => Patterns
        .Select(patternTag => patternTag.Pattern)
        .ToHashSet();

    public void AddPattern(
        MovementPattern pattern,
        User? changedBy = null)
    {
        if (pattern == MovementPattern.Complex)
        {
            throw new ArgumentException(
                "Complex should be used as a primary pattern summary, not as a specific pattern tag.",
                nameof(pattern));
        }

        if (PatternValues.Contains(pattern))
        {
            return;
        }

        patterns.Add(
            MovementPatternTag.New(Id, pattern)
        );

        AutoResolvePrimaryPatternWithoutAudit();

        MarkUpdated(changedBy);
    }

    public void RemovePattern(
        MovementPattern pattern,
        User? changedBy = null)
    {
        if (!PatternValues.Contains(pattern))
        {
            return;
        }

        var patternTag = patterns
            .FirstOrDefault(patternTag => patternTag.Pattern == pattern);

        if (patternTag is null)
        {
            return;
        }

        patterns.Remove(patternTag);

        AutoResolvePrimaryPatternWithoutAudit();

        MarkUpdated(changedBy);
    }

    public void SetPrimaryPattern(
        MovementPattern pattern,
        User? changedBy = null)
    {
        if (pattern != MovementPattern.Complex
            && !PatternValues.Contains(pattern))
        {
            patterns.Add(
                MovementPatternTag.New(Id, pattern)
            );
        }

        PrimaryPattern = pattern;
        MarkUpdated(changedBy);
    }

    public void ClearPrimaryPattern(User? changedBy = null)
    {
        if (PrimaryPattern is null)
        {
            return;
        }

        PrimaryPattern = null;
        MarkUpdated(changedBy);
    }

    public void AutoResolvePrimaryPattern(User? changedBy = null)
    {
        var resolvedPrimaryPattern = ResolvePrimaryPatternOrNull();

        if (PrimaryPattern == resolvedPrimaryPattern)
        {
            return;
        }

        PrimaryPattern = resolvedPrimaryPattern;
        MarkUpdated(changedBy);
    }

    private MovementPattern? ResolvePrimaryPatternOrNull()
    {
        return patterns.Count switch
        {
            0 => null,
            1 => patterns[0].Pattern,
            _ => MovementPattern.Complex,
        };
    }
    
    private void AutoResolvePrimaryPatternWithoutAudit()
    {
        PrimaryPattern = ResolvePrimaryPatternOrNull();
    }
    
    private void SetPrimaryPatternWithoutAudit(MovementPattern pattern)
    {
        if (pattern != MovementPattern.Complex
            && !PatternValues.Contains(pattern))
        {
            patterns.Add(
                MovementPatternTag.New(Id, pattern)
            );
        }

        PrimaryPattern = pattern;
    }

    private bool ReplacePatterns(IReadOnlyCollection<MovementPatternTag> updatedPatterns)
    {
        var updatedPatternValues = updatedPatterns
            .Select(patternTag => patternTag.Pattern)
            .ToHashSet();

        if (updatedPatternValues.Contains(MovementPattern.Complex))
        {
            throw new ArgumentException(
                "Complex should be used as a primary pattern summary, not as a specific pattern tag.",
                nameof(updatedPatterns));
        }

        if (PatternValues.SetEquals(updatedPatternValues))
        {
            return false;
        }

        patterns.Clear();

        foreach (var pattern in updatedPatternValues)
        {
            patterns.Add(
                MovementPatternTag.New(Id, pattern)
            );
        }

        if (PrimaryPattern.HasValue
            && PrimaryPattern.Value != MovementPattern.Complex
            && !updatedPatternValues.Contains(PrimaryPattern.Value))
        {
            PrimaryPattern = ResolvePrimaryPatternOrNull();
        }

        return true;
    }
}
