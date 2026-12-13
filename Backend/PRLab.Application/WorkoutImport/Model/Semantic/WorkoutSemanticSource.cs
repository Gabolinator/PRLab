namespace PRLab.Application.WorkoutImport.Model.Semantic;

public sealed record WorkoutSemanticSource(string Text, string? Reference, int Offset, int? ColumnIndex = null)
{
    public int Length => Text.Length;
}
