using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using PRLab.Application.Utilities;
using PRLab.Application.WorkoutFingerprinting.Canonical.V1;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.WorkoutStructure;

namespace PRLab.Application.WorkoutFingerprinting;

public sealed class WorkoutFingerprintService : IWorkoutFingerprintService
{
    internal const string Convention = "workout-v1";

    private const string BlockConvention = "workout-block-v1";

    private static readonly JsonSerializerOptions CanonicalJson = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = JavaScriptEncoder.Default,
        PropertyNamingPolicy = null,
        WriteIndented = false
    };

    public string CalculateFingerprint(Workout workout)
    {
        ArgumentNullException.ThrowIfNull(workout);

        var canonical = WorkoutFingerprintProjector.Project(workout, Convention);
        return HashCanonical(canonical, Convention);
    }

    public string CalculateFingerprint(WorkoutBlock block)
    {
        ArgumentNullException.ThrowIfNull(block);

        var canonical = new CanonicalStandaloneBlock(BlockConvention, WorkoutFingerprintProjector.ProjectBlock(block));
        return HashCanonical(canonical, BlockConvention);
    }

    private static string HashCanonical<TCanonical>(TCanonical canonical, string convention)
    {
        var json = JsonSerializer.Serialize(canonical, CanonicalJson);
        return $"{convention}:{ContentFingerprintCalculator.Calculate(json)}";
    }
}
