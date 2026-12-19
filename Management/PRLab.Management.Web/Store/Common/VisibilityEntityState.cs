using System.Collections.Immutable;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Store.Common;

public abstract record VisibilityEntityState<TDto> : EntityState<TDto> where TDto : class
{
    public ImmutableDictionary<Guid, EntityVisibilityOperation> VisibilityOperations { get; init; } =
        ImmutableDictionary<Guid, EntityVisibilityOperation>.Empty;

    internal EntityVisibilityOperation? StartVisibilityOperation(Guid entityId, Guid requestId)
    {
        var operation = VisibilityOperations.GetValueOrDefault(entityId) ?? new EntityVisibilityOperation(LoadingState.Initial());
        if (!operation.LoadingState.CanStart(requestId) ||
            DeletionOperations.GetValueOrDefault(entityId) is { IsLoading: true } or { IsLoaded: true })
        {
            return null;
        }

        return operation with { LoadingState = LoadingState.Loading(requestId, operation.LoadingState.IsLoaded) };
    }

    internal bool IsVisibilityRequestActive(Guid entityId, Guid requestId) =>
        VisibilityOperations.GetValueOrDefault(entityId)?.LoadingState.IsActiveRequest(requestId) == true;

    internal EntityVisibilityOperation? ConfirmVisibilityOperation(Guid entityId, Guid requestId, VisibilityScope visibility)
    {
        if (!IsVisibilityRequestActive(entityId, requestId))
        {
            return null;
        }

        return new EntityVisibilityOperation(
            LoadingState.Success(requestId),
            visibility,
            ListLoadingState.IsLoading ? ListLoadingState.RequestId : null,
            DetailsLoadingState.IsLoading ? DetailsLoadingState.RequestId : null,
            SubmissionLoadingState.IsLoading ? SubmissionLoadingState.RequestId : null);
    }

    internal EntityVisibilityOperation? FailVisibilityOperation(Guid entityId, Guid requestId, string errorMessage)
    {
        var operation = VisibilityOperations.GetValueOrDefault(entityId);
        if (operation?.LoadingState.IsActiveRequest(requestId) != true)
        {
            return null;
        }

        return operation with { LoadingState = LoadingState.Failure(requestId, errorMessage, operation.LoadingState.IsLoaded) };
    }

    internal (ImmutableArray<TDto> Items, TDto? Details) CopyConfirmedVisibility(
        Guid entityId,
        VisibilityScope visibility,
        Func<TDto, Guid> getId,
        Func<TDto, VisibilityScope, TDto> withVisibility)
    {
        var existing = Items.FirstOrDefault(item => getId(item) == entityId);
        var items = existing is null ? Items : Items.Replace(existing, withVisibility(existing, visibility));
        var details = Details is not null && getId(Details) == entityId
            ? withVisibility(Details, visibility)
            : Details;
        return (items, details);
    }

    internal TDto PreserveVisibility(
        TDto item,
        Guid entityId,
        Guid requestId,
        Func<EntityVisibilityOperation, Guid?> getRequestId,
        Func<TDto, VisibilityScope, TDto> withVisibility)
    {
        var operation = VisibilityOperations.GetValueOrDefault(entityId);
        return operation?.ConfirmedVisibility is { } visibility && getRequestId(operation) == requestId
            ? withVisibility(item, visibility)
            : item;
    }
}
