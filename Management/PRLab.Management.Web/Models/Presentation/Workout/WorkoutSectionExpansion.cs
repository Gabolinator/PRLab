namespace PRLab.Management.Web.Models.Presentation.Workout;

public sealed class WorkoutSectionExpansion
{
    private readonly HashSet<object> exceptions = new(ReferenceEqualityComparer.Instance);
    private bool defaultExpanded;

    public bool IsExpanded(object section) =>
        exceptions.Contains(section) ? !defaultExpanded : defaultExpanded;

    public void SetExpanded(object section, bool expanded)
    {
        if (expanded == defaultExpanded)
        {
            exceptions.Remove(section);
        }
        else
        {
            exceptions.Add(section);
        }
    }

    public void SetAll(bool expanded)
    {
        defaultExpanded = expanded;
        exceptions.Clear();
    }
}
