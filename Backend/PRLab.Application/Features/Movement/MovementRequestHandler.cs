using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using MovementEntity = PRLab.Domain.Model.Entity.Movement;

namespace PRLab.Application.Features.Movement;

public sealed class MovementRequestHandler(IMovementRepository repository, IMovementCategoryRepository categories,
    IEquipmentRepository equipment, IMuscleRepository muscles, ICurrentUserService userService) :
    IRequestHandler<CreateMovementCommand, Result<MovementEntity>>,
    IRequestHandler<UpdateMovementCommand, Result<MovementEntity>>
{
    public async Task<Result<MovementEntity>> Handle(CreateMovementCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Result<MovementEntity>.Failure(ApplicationError.Validation("name", "Name is required."));
        if (request.MovementCategoryId.Value == Guid.Empty)
            return Result<MovementEntity>.Failure(ApplicationError.Validation("movementCategoryId", "Movement category is required."));

        var user = await userService.GetCurrentUserAsync(cancellationToken);
        if (user is null)
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        if (await repository.NameExistsAsync(request.Name, null, cancellationToken))
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "A movement with this name already exists."));

        var referenceError = await ValidateReferencesAsync(request.MovementCategoryId, request.VariantOfMovementId,
            request.EquipmentRequirements.SelectMany(requirement => requirement.EquipmentIds),
            request.Muscles.Select(muscle => muscle.MuscleId), cancellationToken);
        if (referenceError is not null)
            return Result<MovementEntity>.Failure(referenceError);

        try
        {
            var movement = MovementFactory.Create(request, user);
            var created = await repository.CreateAsync(movement, cancellationToken);
            return Result<MovementEntity>.SuccessResult(await repository.GetByIdAsync(created.Id, cancellationToken) ?? created);
        }
        catch (ArgumentException exception)
        {
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Validation, exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, exception.Message));
        }
    }

    public async Task<Result<MovementEntity>> Handle(UpdateMovementCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
            return Result<MovementEntity>.Failure(ApplicationError.Validation("id", "Movement id cannot be empty."));
        if (string.IsNullOrWhiteSpace(request.Update.Name))
            return Result<MovementEntity>.Failure(ApplicationError.Validation("name", "Name is required."));
        if (request.Update.MovementCategoryId is null || request.Update.MovementCategoryId.Value.Value == Guid.Empty)
            return Result<MovementEntity>.Failure(ApplicationError.Validation("movementCategoryId", "Movement category is required."));

        var movement = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (movement is null)
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));

        if (await repository.NameExistsAsync(request.Update.Name, request.Id, cancellationToken))
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Another movement with this name already exists."));

        if (request.Update.VariantOfId == request.Id)
            return Result<MovementEntity>.Failure(ApplicationError.Validation("variantOfMovementId", "A movement cannot be a variant of itself."));

        var referenceError = await ValidateReferencesAsync(request.Update.MovementCategoryId.Value, request.Update.VariantOfId,
            request.Update.EquipmentRequirements?.Select(requirement => requirement.EquipmentId) ?? [],
            request.Update.Muscles?.Select(muscle => muscle.MuscleId) ?? [], cancellationToken);
        if (referenceError is not null)
            return Result<MovementEntity>.Failure(referenceError);

        // Preserve the existing update policy and resolve the audit identity on the server.
        var user = await userService.GetCurrentUserAsync(cancellationToken);
        try
        {
            movement.Update(new MovementUpdate
            {
                Name = request.Update.Name,
                MovementCategoryId = request.Update.MovementCategoryId,
                Description = request.Update.Description,
                DefaultWorkTargetType = request.Update.DefaultWorkTargetType,
                Laterality = request.Update.Laterality,
                AllowedWorkTargetTypes = request.Update.AllowedWorkTargetTypes,
                AllowedLoadTargetTypes = request.Update.AllowedLoadTargetTypes,
                Aliases = request.Update.Aliases,
                EquipmentRequirements = request.Update.EquipmentRequirements,
                Muscles = request.Update.Muscles,
                PrimaryPattern = request.Update.PrimaryPattern,
                WasPrimaryPatternProvided = request.Update.WasPrimaryPatternProvided,
                Patterns = request.Update.Patterns,
                Technique = request.Update.Technique,
                WasTechniqueProvided = request.Update.WasTechniqueProvided,
                VariantOfId = request.Update.VariantOfId,
                WasVariantOfProvided = request.Update.WasVariantOfProvided,
                UpdatedBy = user
            });
            var updated = await repository.UpdateAsync(movement, cancellationToken);
            return Result<MovementEntity>.SuccessResult(await repository.GetByIdAsync(updated.Id, cancellationToken) ?? updated);
        }
        catch (ArgumentException exception)
        {
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Validation, exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return Result<MovementEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, exception.Message));
        }
    }

    private async Task<ApplicationError?> ValidateReferencesAsync(
        MovementCategoryId categoryId,
        MovementId? variantId,
        IEnumerable<EquipmentId> equipmentIds,
        IEnumerable<MuscleId> muscleIds,
        CancellationToken ct)
    {
        if (!await categories.ExistsAsync(categoryId, ct))
            return ApplicationError.Validation("movementCategoryId", "Movement category was not found.");

        if (variantId is { } variant && (variant.Value == Guid.Empty || !await repository.ExistsAsync(variant, ct)))
            return ApplicationError.Validation("variantOfMovementId", "Variant movement was not found.");

        foreach (var id in equipmentIds.Distinct())
        {
            if (id.Value == Guid.Empty || !await equipment.ExistsAsync(id, ct))
                return ApplicationError.Validation("equipmentRequirements", "One or more equipment options were not found.");
        }

        foreach (var id in muscleIds.Distinct())
        {
            if (id.Value == Guid.Empty || !await muscles.ExistsAsync(id, ct))
                return ApplicationError.Validation("muscles", "One or more muscles were not found.");
        }

        return null;
    }
}
