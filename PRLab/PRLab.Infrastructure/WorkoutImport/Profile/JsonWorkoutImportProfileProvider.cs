using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Domain.Utilities.Interface;
using PRLab.Application.WorkoutImport.Model.Profile;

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

        logger.Log(nameof(JsonWorkoutImportProfileProvider), $"Found  workout import profile: {profile.Name}");
        return profile;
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
