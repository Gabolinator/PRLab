namespace PRLab.UI.ManualTest.Components.Pages;

public partial class WorkoutBlockProgressPage
{
    private double FirstProgress { get; set; } = 50;
    private double SecondProgress { get; set; }
    private double ThirdProgress { get; set; }

    private double OverallProgress { get; set; } = 50;
    private int SectionCount { get; set; } = 3;

    private IReadOnlyList<double> IndividualProgressValues => new[] { FirstProgress, SecondProgress, ThirdProgress };
}
