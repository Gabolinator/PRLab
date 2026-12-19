using System.Collections.Immutable;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.MovementCategory;

[FeatureState]
public sealed record MovementCategoryState
{
    public ImmutableArray<MovementCategoryGetDTO> MovementCategories { get; init; } = [];

    public LoadingState MovementCategoryLoadingState { get; init; } = LoadingState.Initial();
    public Guid? DetailsMovementCategoryId { get; init; }
    public MovementCategoryGetDTO? MovementCategoryDetails { get; init; }
    public LoadingState MovementCategoryDetailsLoadingState { get; init; } = LoadingState.Initial();
    public LoadingState MovementCategorySubmissionState { get; init; } = LoadingState.Initial();
    public ImmutableDictionary<Guid, LoadingState> DeletionOperations { get; init; } = ImmutableDictionary<Guid, LoadingState>.Empty;
    public ImmutableDictionary<Guid, MovementCategoryVisibilityOperation> VisibilityOperations { get; init; } = ImmutableDictionary<Guid, MovementCategoryVisibilityOperation>.Empty;
    public ImmutableDictionary<string, ImmutableArray<string>> SubmissionValidationErrors { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;
}
