using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Interface.Visibility;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Access;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Application.Services.Visibility;

public sealed class EntityVisibilityService(
    IEquipmentRepository equipmentRepository,
    IMovementRepository movementRepository,
    IMovementCategoryRepository movementCategoryRepository,
    IExerciseRepository exerciseRepository,
    IWorkoutRepository workoutRepository,
    ICurrentUserService userService) : IEntityVisibilityService
{
    public async Task<Result<bool>> ChangeVisibilityAsync(
        EntityType entityType, Guid entityId, VisibilityScope visibilityScope, CancellationToken ct = default)
    {
        if (entityId == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Entity id cannot be empty."));
        }

        if (!Enum.IsDefined(visibilityScope))
        {
            return Result<bool>.Failure(ApplicationError.Validation("visibilityScope", "Unknown visibility scope."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(ct) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        return entityType switch
        {
            EntityType.Equipment => await ChangeVisibilityAsync(
                await equipmentRepository.GetTrackedByIdAsync(new EquipmentId(entityId), ct), equipmentRepository.UpdateAsync, visibilityScope, user, ct),
            EntityType.Movement => await ChangeVisibilityAsync(
                await movementRepository.GetTrackedByIdAsync(new MovementId(entityId), ct), movementRepository.UpdateAsync, visibilityScope, user, ct),
            EntityType.MovementCategory => await ChangeVisibilityAsync(
                await movementCategoryRepository.GetTrackedByIdAsync(new MovementCategoryId(entityId), ct), movementCategoryRepository.UpdateAsync, visibilityScope, user, ct),
            EntityType.Exercise => await ChangeVisibilityAsync(
                await exerciseRepository.GetTrackedByIdAsync(new ExerciseId(entityId), ct), exerciseRepository.UpdateAsync, visibilityScope, user, ct),
            EntityType.Workout => await ChangeVisibilityAsync(
                await workoutRepository.GetTrackedByIdAsync(new WorkoutId(entityId), ct), workoutRepository.UpdateAsync, visibilityScope, user, ct),
            _ => Result<bool>.Failure(ApplicationError.Validation("entityType", "Visibility modification is not supported for this entity type."))
        };
    }

    private static async Task<Result<bool>> ChangeVisibilityAsync<TEntity>(
        TEntity? entity, Func<TEntity, CancellationToken, Task<TEntity>> persist, VisibilityScope scope, User user, CancellationToken ct)
        where TEntity : class, IOwnedData, IVisibilityScoped
    {
        if (entity is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin && !entity.Ownership.IsOwnedBy(user))
        {
            return Result<bool>.Failure(new ApplicationError(entity.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden
                : ApplicationErrorKind.NotFound));
        }

        bool changed;
        try
        {
            changed = entity.UpdateVisibility(VisibilityInfo.FromPreferenceOrDefault(entity.Ownership, scope), user);
        }
        catch (ArgumentException exception) when (exception.ParamName == "scope")
        {
            return Result<bool>.Failure(ApplicationError.Validation("visibilityScope", exception.Message));
        }

        if (changed)
        {
            await persist(entity, ct);
        }

        return Result<bool>.SuccessResult(changed);
    }
}
