using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Muscle;

[FeatureState]
public sealed record MuscleState
{
    public ImmutableArray<MuscleGetDTO> Muscles { get; init; } = [];

    public LoadingState MuscleLoadingState { get; init; } = LoadingState.Initial();
    public Guid? DetailsMuscleId { get; init; }
    public MuscleGetDTO? MuscleDetails { get; init; }
    public LoadingState MuscleDetailsLoadingState { get; init; } = LoadingState.Initial();
    public LoadingState MuscleSubmissionState { get; init; } = LoadingState.Initial();
    public ImmutableDictionary<Guid, LoadingState> DeletionOperations { get; init; } = ImmutableDictionary<Guid, LoadingState>.Empty;
    public ImmutableDictionary<string, ImmutableArray<string>> SubmissionValidationErrors { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;
}

