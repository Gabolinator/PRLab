using PRLab.Application.WorkoutImport.Model.Profile;

namespace PRLab.Infrastructure.WorkoutImport.Profile;

public sealed record LoadedWorkoutImportProfile(string Identifier, WorkoutImportProfile Profile, string Fingerprint);
