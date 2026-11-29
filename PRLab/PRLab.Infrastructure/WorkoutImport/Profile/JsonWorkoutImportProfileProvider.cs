using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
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
        if (string.IsNullOrWhiteSpace(profileName))
        {
            logger.LogWarning(nameof(JsonWorkoutImportProfileProvider), "No workout import profile was specified.");
        }

        var resolvedProfile = string.IsNullOrWhiteSpace(profileName)
            ? options.DefaultProfile
            : profileName;

        if (string.IsNullOrWhiteSpace(resolvedProfile))
        {
            throw new InvalidOperationException(
                "No workout import profile was specified.");
        }

        logger.Log(
            nameof(JsonWorkoutImportProfileProvider),
            $"Getting workout import profile {resolvedProfile}");

        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            options.ProfileDirectory,
            $"{resolvedProfile}.json");

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"Workout import profile '{resolvedProfile}' was not found.",
                filePath);
        }

        var json = await File.ReadAllTextAsync(
            filePath,
            ct);

        var serializerOptions = CreateSerializerOptions();
        var profile = JsonSerializer.Deserialize<WorkoutImportProfile>(
            json,
            serializerOptions);

        if (profile is null)
        {
            logger.LogWarning(nameof(JsonWorkoutImportProfileProvider), $"Could not deserialize workout import profile. {resolvedProfile}");
            throw new InvalidOperationException($"Workout import profile '{resolvedProfile}' could not be deserialized.");
        }

        foreach (var mapping in profile.Mappings.Intensities)
        {
            if (!Enum.IsDefined(mapping.Value))
            {
                throw new JsonException($"Workout import profile '{profile.Name}' has an undefined intensity level for '{mapping.Key}'.");
            }
        }

        logger.Log(nameof(JsonWorkoutImportProfileProvider), $"Found  workout import profile: {profile.Name}");
        return profile;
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
