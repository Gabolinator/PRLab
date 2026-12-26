using MediatR;
using PRLab.Application.Features.Equipment;
using PRLab.Application.Features.Exercise;
using PRLab.Application.Features.Movement;
using PRLab.Application.Features.MovementCategory;
using PRLab.Application.Features.Muscle;
using PRLab.Application.Features.Workout;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.Application.Features.EntityExport;

public sealed record ExportFormatCapability(string Id, string DisplayName, string Extension, string ContentType, EntityType[] EntityTypes);

public interface IDatasetExportFormat
{
    ExportFormatCapability Capability { get; }
    Task<byte[]> ConvertAsync<TEntity>(IReadOnlyCollection<TEntity> entities, CancellationToken ct);
}

public sealed record DatasetExportQuery(EntityType EntityType, string Format, DataOrigin? Origin,
    Guid? OwnerUserId, VisibilityScope? Visibility, bool Preview) : IRequest<Result<DatasetExportResult>>;

public sealed record DatasetExportResult(int Count, byte[]? Content, string ContentType);

public sealed class DatasetExportHandler(ISender sender, ICurrentUserService users, IEnumerable<IDatasetExportFormat> formats)
    : IRequestHandler<DatasetExportQuery, Result<DatasetExportResult>>
{
    public async Task<Result<DatasetExportResult>> Handle(DatasetExportQuery request, CancellationToken ct)
    {
        var user = users.IsAuthenticated ? await users.GetCurrentUserAsync(ct) : null;
        if (user is null)
        {
            return Result<DatasetExportResult>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var format = formats.SingleOrDefault(item => item.Capability.Id == request.Format);
        if (format is null || !format.Capability.EntityTypes.Contains(request.EntityType))
        {
            return Result<DatasetExportResult>.Failure(ApplicationError.Validation("format", "Unsupported export format or entity."));
        }

        if (request.Origin is { } origin && !Enum.IsDefined(origin) ||
            request.Visibility is { } visibility && !Enum.IsDefined(visibility) ||
            request.OwnerUserId == Guid.Empty ||
            request.EntityType == EntityType.Muscle && (request.Origin.HasValue || request.OwnerUserId.HasValue || request.Visibility.HasValue))
        {
            return Result<DatasetExportResult>.Failure(ApplicationError.Validation("filters", "Unsupported export filters."));
        }

        return request.EntityType switch
        {
            EntityType.Equipment => await ExportAsync(await sender.Send(new ListEquipmentQuery(), ct), request, user, format, ct),
            EntityType.MovementCategory => await ExportAsync(await sender.Send(new ListMovementCategoriesQuery(), ct), request, user, format, ct),
            EntityType.Muscle => await ExportAsync(await sender.Send(new ListMusclesQuery(), ct), request, user, format, ct),
            EntityType.Movement => await ExportAsync(await sender.Send(new ListMovementsQuery(), ct), request, user, format, ct),
            EntityType.Exercise => await ExportAsync(await sender.Send(new ListExercisesQuery(), ct), request, user, format, ct),
            EntityType.Workout => await ExportAsync(await sender.Send(new ListWorkoutsQuery(), ct), request, user, format, ct),
            _ => Result<DatasetExportResult>.Failure(ApplicationError.Validation("entityType", "Unsupported dataset."))
        };
    }

    private static async Task<Result<DatasetExportResult>> ExportAsync<TEntity>(IReadOnlyCollection<TEntity> entities,
        DatasetExportQuery request, User user, IDatasetExportFormat format, CancellationToken ct)
    {
        var matching = entities.Where(entity => Matches(entity, request, user)).ToArray();
        var content = request.Preview ? null : await format.ConvertAsync(matching, ct);
        return Result<DatasetExportResult>.SuccessResult(new DatasetExportResult(matching.Length, content, format.Capability.ContentType));
    }

    private static bool Matches<TEntity>(TEntity entity, DatasetExportQuery request, User user)
    {
        if (!SelectedEntityExport.CanRead(entity, user)) return false;
        if (request.Origin is { } origin && (entity is not IOwnedData owned || owned.Ownership.Origin != origin)) return false;
        if (request.OwnerUserId is { } owner && (entity is not IOwnedData ownerData || ownerData.Ownership.OwnerUserId?.Value != owner)) return false;
        return request.Visibility is not { } visibility || entity is IVisibilityScoped scoped && scoped.Visibility.Scope == visibility;
    }
}
