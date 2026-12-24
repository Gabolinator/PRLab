namespace PRLab.Management.Web.Config;

public sealed class SectionExpansionOptions
{
    public WorkoutDetailsExpansionOptions WorkoutDetails { get; init; } = new();
    public WorkoutFormExpansionOptions WorkoutCreate { get; init; } = new()
    {
        BlocksExpandedByDefault = true,
        SegmentsExpandedByDefault = true,
        StepsExpandedByDefault = true
    };
    public WorkoutFormExpansionOptions WorkoutEdit { get; init; } = new();
    public ExerciseExpansionOptions ExerciseDetails { get; init; } = new();
    public ExerciseExpansionOptions ExerciseCreate { get; init; } = new();
    public ExerciseExpansionOptions ExerciseEdit { get; init; } = new();
}

public abstract class WorkoutHierarchyExpansionOptions
{
    public bool BlocksExpandedByDefault { get; init; }
    public bool SegmentsExpandedByDefault { get; init; }
    public bool StepsExpandedByDefault { get; init; }
    public bool InheritedExercisePrescriptionExpandedByDefault { get; init; }
}

public sealed class WorkoutDetailsExpansionOptions : WorkoutHierarchyExpansionOptions
{
    public bool ImportProvenanceExpandedByDefault { get; init; }
}

public sealed class WorkoutFormExpansionOptions : WorkoutHierarchyExpansionOptions
{
    public bool BlockRepeatPrescriptionExpandedByDefault { get; init; }
    public bool SegmentPrescriptionExpandedByDefault { get; init; }
    public bool StepPrescriptionOverridesExpandedByDefault { get; init; }
    public bool EquipmentExecutionAndAssistanceOverridesExpandedByDefault { get; init; }
}

public sealed class ExerciseExpansionOptions
{
    public bool StepsExpandedByDefault { get; init; } = true;
}
