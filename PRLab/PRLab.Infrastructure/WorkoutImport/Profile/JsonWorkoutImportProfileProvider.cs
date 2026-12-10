using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Domain.Utilities.Interface;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Application.WorkoutImport.Value.Enum;

namespace PRLab.Infrastructure.WorkoutImport.Profile;

public sealed class JsonWorkoutImportProfileProvider(
    IOptions<WorkoutImportOptions> options,
    IAppLogger logger)
    : IWorkoutImportProfileProvider
{
    private readonly WorkoutImportOptions options = options.Value;

    public async Task<WorkoutImportProfile> GetAsync(
        string? profileName = null,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var resolvedProfile = string.IsNullOrWhiteSpace(profileName)
            ? options.DefaultProfile
            : profileName;

        if (string.IsNullOrWhiteSpace(resolvedProfile))
        {
            throw new WorkoutImportInterpretationException(
                "No workout import profile was specified.");
        }

        logger.Log(
            nameof(JsonWorkoutImportProfileProvider),
            $"Getting workout import profile {resolvedProfile}");

        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            options.ProfileDirectory,
            $"{resolvedProfile}.json");

        var profile = await ReadProfileAsync(resolvedProfile, filePath, ct);

        if (profile.SourceProfiles is null || profile.Mappings?.Intensities is null)
        {
            throw new WorkoutImportInterpretationException(
                $"Workout import profile '{profile.Name}' has a null source profile collection or intensity mapping.");
        }

        foreach (var mapping in profile.Mappings.Intensities)
        {
            if (!Enum.IsDefined(mapping.Value))
            {
                throw new WorkoutImportInterpretationException(
                    $"Workout import profile '{profile.Name}' has an undefined intensity level for '{mapping.Key}'.");
            }
        }

        ValidateExecution(profile);
        ValidateAssistance(profile);

        logger.Log(nameof(JsonWorkoutImportProfileProvider), $"Found  workout import profile: {profile.Name}");
        return profile;
    }

    private static void ValidateAssistance(WorkoutImportProfile profile)
    {
        var assignments = profile.Aliases.Attributes.Values.SelectMany(rule => rule.Assignments)
            .Where(item => item.Type == WorkoutImportAttributeType.Assistance);
        foreach (var assignment in assignments)
        {
            if (!Enum.TryParse<AssistanceMechanism>(assignment.Value, true, out var mechanism) ||
                !Enum.IsDefined(mechanism) ||
                (assignment.AssistanceEffect & ~(AssistanceEffect.Stability | AssistanceEffect.ForceReduction)) != 0)
            {
                throw new WorkoutImportInterpretationException(
                    $"Workout import profile '{profile.Name}' has an invalid assistance qualifier '{assignment.Value}'.");
            }
        }
    }

    private static void ValidateExecution(WorkoutImportProfile profile)
    {
        var execution = profile.Execution;
        if (execution?.DynamicQualifiers is null || execution.StationaryQualifiers is null ||
            execution.PositionMappings is null ||
            execution.DynamicQualifiers.Any(item => string.IsNullOrWhiteSpace(item.Key) || item.Value is null ||
                !Enum.IsDefined(item.Value.Phase)) ||
            execution.StationaryQualifiers.Any(item => string.IsNullOrWhiteSpace(item.Key) || item.Value is null ||
                !Enum.IsDefined(item.Value.Intent) || item.Value.DurationSeconds is <= 0 ||
                item.Value.Position is not null && string.IsNullOrWhiteSpace(item.Value.Position)) ||
            execution.PositionMappings.Any(item => string.IsNullOrWhiteSpace(item.Key) || item.Value is null ||
                item.Value.Any(position => string.IsNullOrWhiteSpace(position.Key) || string.IsNullOrWhiteSpace(position.Value))))
        {
            throw new WorkoutImportInterpretationException($"Workout import profile '{profile.Name}' has invalid execution configuration.");
        }

        foreach (var (phrase, qualifier) in execution.DynamicQualifiers)
        {
            try
            {
                RepPhaseExecutionDetails.New(qualifier.Intent, qualifier.DurationSeconds);
            }
            catch (ArgumentException exception)
            {
                throw new WorkoutImportInterpretationException(
                    $"Workout import profile '{profile.Name}' has an invalid dynamic execution qualifier '{phrase}'.",
                    exception);
            }
        }

        var phrases = execution.DynamicQualifiers.Keys.Concat(execution.StationaryQualifiers.Keys).ToArray();
        if (phrases.DistinctBy(PRLab.Domain.Utilities.FormatingUtilities.NormalizeNameKey).Count() != phrases.Length)
        {
            throw new WorkoutImportInterpretationException($"Workout import profile '{profile.Name}' has duplicate execution qualifier phrases.");
        }
    }

    private static async Task<WorkoutImportProfile> ReadProfileAsync(
        string profileName,
        string filePath,
        CancellationToken ct)
    {
        try
        {
            var json = await File.ReadAllTextAsync(filePath, ct);
            var profile = JsonSerializer.Deserialize<WorkoutImportProfile>(json, CreateSerializerOptions());

            return profile ?? throw new WorkoutImportInterpretationException(
                $"Workout import profile '{profileName}' could not be deserialized.");
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException
            or UnauthorizedAccessException or PathTooLongException or JsonException)
        {
            throw new WorkoutImportInterpretationException(
                $"Could not load workout import profile '{profileName}': {exception.Message}",
                exception);
        }
    }

    private static JsonSerializerOptions CreateSerializerOptions() =>
        new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters =
            {
                new JsonStringEnumConverter(),
                new WorkoutImportSourceProfileJsonConverter()
            }
        };
}
