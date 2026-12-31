using PRLab.UI.Models.Enums;

namespace PRLab.UI.Content;

public static partial class UIDefaultTexts
{
    public static class Units
    {
        public const string Seconds = "sec";
    }

    public static class Icons
    {
        public static string Label(IconType icon) => icon.ToString();
    }

    public static class Progress
    {
        public const string Label = "Progress";
        public const string WorkoutBlockLabel = "Workout block progress";
        public const string SectionLabelFormat = "{0} {1}";
    }
}
