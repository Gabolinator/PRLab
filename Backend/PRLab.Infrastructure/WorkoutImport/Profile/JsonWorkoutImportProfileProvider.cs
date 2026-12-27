using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using PRLab.Application.WorkoutImport.Config;
using PRLab.Application.WorkoutImport.Exceptions;
using PRLab.Application.WorkoutImport.Interfaces;
using PRLab.Common.Logging;
using PRLab.Application.WorkoutImport.Model.Profile;
using PRLab.Domain.Model.Value.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Work;
using PRLab.Domain.Model.Value.Enum.Prescription.Measurement;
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

        return (await LoadAsync(resolvedProfile, ct)).Profile;
    }

    public IReadOnlyList<string> Discover() =>
        Directory.Exists(ProfileDirectory)
            ? Directory.EnumerateFiles(ProfileDirectory, "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>().Order().ToArray()
            : [];

    public string? DefaultProfile => options.DefaultProfile;

    public async Task<LoadedWorkoutImportProfile> LoadAsync(string profileId, CancellationToken ct)
    {
        if (!Discover().Contains(profileId, StringComparer.Ordinal))
            throw new WorkoutImportInterpretationException($"Unknown workout import profile '{profileId}'.");

        try
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(ProfileDirectory, profileId + ".json"), ct);
            return Parse(bytes, profileId);
        }
        catch (IOException exception)
        {
            throw new WorkoutImportInterpretationException($"Could not read workout import profile '{profileId}'.", exception);
        }
    }

    public static LoadedWorkoutImportProfile Parse(byte[] content, string? identifier = null)
    {
        WorkoutImportProfile profile;
        try
        {
            using var stream = new MemoryStream(content);
            profile = JsonSerializer.Deserialize<WorkoutImportProfile>(stream, CreateSerializerOptions())
                ?? throw new JsonException("Profile is empty.");
        }
        catch (JsonException exception)
        {
            throw new WorkoutImportInterpretationException($"Invalid analyzer profile '{identifier ?? "uploaded profile"}': {exception.Message}", exception);
        }

        if (string.IsNullOrWhiteSpace(profile.Name) || !Enum.IsDefined(profile.PreferredMeasurementSystem))
            throw new WorkoutImportInterpretationException("Profile Name and PreferredMeasurementSystem must be valid.");

        Validate(profile);
        profile.ContentFingerprint = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(content));
        return new LoadedWorkoutImportProfile(identifier ?? profile.Name, profile, profile.ContentFingerprint);
    }

    private string ProfileDirectory => Path.Combine(AppContext.BaseDirectory, options.ProfileDirectory);

    private static void Validate(WorkoutImportProfile profile)
    {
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

        if (profile.Aliases?.Attributes is null || profile.Parsing is null || profile.Execution is null ||
            profile.Aliases.Equipment is null || profile.Aliases.Exercises is null ||
            profile.Aliases.PrescriptionHints is null || profile.Aliases.CountedEquipment is null ||
            profile.Aliases.EquipmentOn is null || profile.Aliases.SelfPaced is null ||
            profile.Aliases.AssistanceContactLabels is null || profile.Parsing.Separators is null ||
            profile.Parsing.IgnoredLabels is null || profile.Mappings.BlockTypes is null ||
            profile.Mappings.BlockTypes.Any(item => !Enum.IsDefined(item.Value)) ||
            profile.Parsing.CompactPairRepLoadInstruction is { } instruction && !Enum.IsDefined(instruction) ||
            profile.Aliases.Exercises.Any(item => string.IsNullOrWhiteSpace(item.Key) || item.Value is null ||
                item.Value.Any(string.IsNullOrWhiteSpace)) ||
            profile.Aliases.PrescriptionHints.Any(item => !Enum.IsDefined(item.Value)) ||
            profile.Aliases.Attributes.Any(item => item.Value is null || !Enum.IsDefined(item.Value.MatchMode) ||
                item.Value.Assignments is null || item.Value.Assignments.Any(assignment => assignment is null || !Enum.IsDefined(assignment.Type))))
            throw new WorkoutImportInterpretationException("Profile aliases, parsing and execution must be valid objects.");
        ValidateExecution(profile);
        ValidateAssistance(profile);
        if (profile.Parsing.RoundPrescriptions is null || profile.Mappings.StandaloneBlockHeadings is null ||
            profile.Parsing.CircuitSeparators is null || profile.Parsing.CircuitSeparators.Any(string.IsNullOrWhiteSpace) ||
            profile.Parsing.CircuitNotePrefixes is null || profile.Parsing.CircuitNotePrefixes.Any(string.IsNullOrWhiteSpace) ||
            profile.Parsing.TrailingCircuitRestScope is { } restScope && !Enum.IsDefined(restScope) ||
            profile.Parsing.MeasurementAliases is null || profile.Parsing.MeasurementAliases.Any(entry => string.IsNullOrWhiteSpace(entry.Key) ||
                entry.Value is null || !Enum.IsDefined(entry.Value.Type) ||
                entry.Value.Type is MeasurementType.Pace or MeasurementType.Qualitative ||
                entry.Value.Scale <= 0 || entry.Value.Divisor <= 0) ||
            HasDuplicatePhrases(profile.Parsing.MeasurementAliases.Keys) ||
            HasDuplicatePhrases(profile.Parsing.CircuitNotePrefixes) ||
            profile.Parsing.RoundPrescriptions.Any(entry => string.IsNullOrWhiteSpace(entry.Key) || !Enum.IsDefined(entry.Value)) ||
            profile.Mappings.StandaloneBlockHeadings.Any(entry => string.IsNullOrWhiteSpace(entry.Key) || entry.Value is null ||
                !Enum.IsDefined(entry.Value.BlockType) || entry.Value.Intensity is { } intensity && !Enum.IsDefined(intensity)) ||
            HasDuplicatePhrases(profile.Parsing.RoundPrescriptions.Keys) || HasDuplicatePhrases(profile.Mappings.StandaloneBlockHeadings.Keys))
        {
            throw new WorkoutImportInterpretationException("Profile circuit prescription aliases and standalone block headings must be valid and unique.");
        }

        var excel = profile.SourceProfiles.OfType<Excel.ExcelWorkoutImportSourceProfile>().ToArray();
        if (excel.Length != 1 || profile.SourceProfiles.Count != 1 ||
            excel[0].Columns is null || excel[0].Columns.Any(column => column is null || column.CellIndex < 0 || !Enum.IsDefined(column.Property)) ||
            excel[0].Columns.GroupBy(column => column.Property).Any(group => group.Count() > 1) ||
            !excel[0].Columns.Any(column => column.Property == WorkoutImportProperty.Exercise))
            throw new WorkoutImportInterpretationException("Profile requires one Excel source profile with valid, unique column mappings, including Exercise.");
    }

    private static bool HasDuplicatePhrases(IEnumerable<string> phrases) =>
        phrases.GroupBy(PRLab.Common.Formatting.StringNormalization.NormalizeNonNullString).Any(group => group.Count() > 1);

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
                item.Value.Any(position => string.IsNullOrWhiteSpace(position.Key) || string.IsNullOrWhiteSpace(position.Value)) ||
                item.Value.Keys.DistinctBy(PRLab.Domain.Utilities.FormatingUtilities.NormalizeNameKey).Count() != item.Value.Count) ||
            execution.PositionMappings.Keys.DistinctBy(PRLab.Domain.Utilities.FormatingUtilities.NormalizeNameKey).Count() != execution.PositionMappings.Count)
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
