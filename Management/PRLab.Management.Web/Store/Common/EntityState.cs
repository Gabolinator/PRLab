using System.Collections.Immutable;

namespace PRLab.Management.Web.Store.Common;

public abstract record EntityState<TDto> where TDto : class
{
    public ImmutableArray<TDto> Items { get; init; } = [];
    public Guid? DetailsId { get; init; }
    public TDto? Details { get; init; }
    public LoadingState ListLoadingState { get; init; } = LoadingState.Initial();
    public LoadingState DetailsLoadingState { get; init; } = LoadingState.Initial();
    public LoadingState SubmissionLoadingState { get; init; } = LoadingState.Initial();
    public ImmutableDictionary<Guid, LoadingState> DeletionOperations { get; init; } = ImmutableDictionary<Guid, LoadingState>.Empty;
    public ImmutableDictionary<string, ImmutableArray<string>> SubmissionValidationErrors { get; init; } = ImmutableDictionary<string, ImmutableArray<string>>.Empty;
}
