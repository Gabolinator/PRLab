using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;
using EquipmentEntity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed class EquipmentRequestHandler(
    IEquipmentRepository repository,
    ICurrentUserService userService) :
    IRequestHandler<GetEquipmentQuery, EquipmentEntity?>,
    IRequestHandler<ListEquipmentQuery, IReadOnlyCollection<EquipmentEntity>>,
    IRequestHandler<CreateEquipmentCommand, Result<EquipmentEntity>>,
    IRequestHandler<UpdateEquipmentCommand, Result<EquipmentEntity>>,
    IRequestHandler<DeleteEquipmentCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteEquipmentCommand request, CancellationToken cancellationToken)
    {
        if (request.EquipmentId.Value == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Equipment id cannot be empty."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var equipment = await repository.GetTrackedByIdAsync(request.EquipmentId, cancellationToken);
        if (equipment is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin && !equipment.Ownership.IsOwnedBy(user))
        {
            return Result<bool>.Failure(new ApplicationError(equipment.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound));
        }

        if (await repository.HasDependenciesAsync(request.EquipmentId, cancellationToken))
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Equipment is referenced by other entities and cannot be deleted."));
        }

        ((IAudited)equipment).MarkDeleted(user);
        await repository.UpdateAsync(equipment, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }
    public Task<EquipmentEntity?> Handle(GetEquipmentQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.EquipmentId, cancellationToken);

    public Task<IReadOnlyCollection<EquipmentEntity>> Handle(ListEquipmentQuery request, CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    public async Task<Result<EquipmentEntity>> Handle(CreateEquipmentCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<EquipmentEntity>.Failure(ApplicationError.Validation("name", "Name is required."));
        }

        if (await repository.NameExistsAsync(request.Name, null, cancellationToken))
        {
            return Result<EquipmentEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "An equipment with this name already exists."));
        }

        var activeUser = await userService.GetCurrentUserAsync(cancellationToken);
        if (activeUser is null)
        {
            return Result<EquipmentEntity>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        EquipmentEntity equipment;
        try
        {
            var description = Description.New(request.DescriptionContent, request.DescriptionLanguage);
            equipment = EquipmentEntity.NewUserCreated(request.Name, description, activeUser, request.VisibilityScope);
            equipment.UpdateAliases(request.Aliases ?? []);
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            return Result<EquipmentEntity>.Failure(ApplicationError.Validation("aliases", exception.Message));
        }

        var created = await repository.CreateAsync(equipment, cancellationToken);
        return Result<EquipmentEntity>.SuccessResult(created);
    }

    public async Task<Result<EquipmentEntity>> Handle(UpdateEquipmentCommand request, CancellationToken cancellationToken)
    {
        if (request.EquipmentId.Value == Guid.Empty)
        {
            return Result<EquipmentEntity>.Failure(ApplicationError.Validation("request", "Equipment id cannot be empty."));
        }

        if (request.Update.Name is { } requestedName && string.IsNullOrWhiteSpace(requestedName))
        {
            return Result<EquipmentEntity>.Failure(ApplicationError.Validation("name", "Name is required when provided."));
        }

        var equipment = await repository.GetTrackedByIdAsync(request.EquipmentId, cancellationToken);
        if (equipment is null)
        {
            return Result<EquipmentEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (request.Update.Name is { } name && await repository.NameExistsAsync(name, request.EquipmentId, cancellationToken))
        {
            return Result<EquipmentEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Another equipment with this name already exists."));
        }

        // The current update policy permits a missing user; the domain supplies the system audit identity.
        var activeUser = await userService.GetCurrentUserAsync(cancellationToken);
        try
        {
            equipment.Update(request.Update with { UpdatedBy = activeUser });
        }
        catch (ArgumentException exception) when (exception.ParamName == "aliases")
        {
            return Result<EquipmentEntity>.Failure(ApplicationError.Validation("aliases", exception.Message));
        }

        var updated = await repository.UpdateAsync(equipment, cancellationToken);
        return Result<EquipmentEntity>.SuccessResult(updated);
    }
}
