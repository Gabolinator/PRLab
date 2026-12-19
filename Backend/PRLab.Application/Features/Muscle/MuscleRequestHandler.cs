using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using MuscleEntity = PRLab.Domain.Model.Entity.Muscle;

namespace PRLab.Application.Features.Muscle;

public sealed class MuscleRequestHandler(IMuscleRepository repository, ICurrentUserService userService) :
    IRequestHandler<GetMuscleQuery, MuscleEntity?>,
    IRequestHandler<ListMusclesQuery, IReadOnlyList<MuscleEntity>>,
    IRequestHandler<ListMusclesByFunctionsQuery, IReadOnlyList<MuscleEntity>>,
    IRequestHandler<CreateMuscleCommand, Result<MuscleEntity>>,
    IRequestHandler<UpdateMuscleCommand, Result<MuscleEntity>>,
    IRequestHandler<DeleteMuscleCommand, Result<bool>>,
    IRequestHandler<AddMuscleAntagonistCommand, Result<MuscleEntity>>,
    IRequestHandler<RemoveMuscleAntagonistCommand, Result<MuscleEntity>>,
    IRequestHandler<UpdateMuscleAntagonistsCommand, Result<MuscleEntity>>
{
    public Task<MuscleEntity?> Handle(GetMuscleQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);

    public Task<IReadOnlyList<MuscleEntity>> Handle(ListMusclesQuery request, CancellationToken cancellationToken) =>
        repository.ListAsync(cancellationToken);

    public Task<IReadOnlyList<MuscleEntity>> Handle(ListMusclesByFunctionsQuery request, CancellationToken cancellationToken) =>
        request.MatchAll
            ? repository.ListByAllFunctionsAsync(request.Functions, request.Roles, cancellationToken)
            : repository.ListByAnyFunctionsAsync(request.Functions, request.Roles, cancellationToken);

    public async Task<Result<MuscleEntity>> Handle(CreateMuscleCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length is < 2 or > 150)
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("name", "Name must contain between 2 and 150 characters."));
        }

        if (!Enum.IsDefined(request.BodySection))
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("bodySection", "Unknown body section."));
        }

        if (await repository.NameExistsAsync(request.Name, null, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "A muscle with this name already exists."));
        }

        var antagonistIds = request.AntagonistIds.Distinct().ToArray();
        if (antagonistIds.Any(id => id.Value == Guid.Empty))
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("antagonistIds", "Antagonist ids cannot contain empty values."));
        }

        if (!await repository.AllExistAsync(antagonistIds, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("antagonistIds", "One or more antagonist muscles were not found."));
        }

        var user = await userService.GetCurrentUserAsync(cancellationToken);
        var muscle = MuscleEntity.New(request.Name, request.LatinName, request.BodySection,
            Description.New(request.DescriptionContent, request.DescriptionLanguage), user);

        try
        {
            muscle.ReplaceFunctions(request.Functions, user);
        }
        catch (ArgumentException exception) when (exception.ParamName == "requestedFunctions")
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("functions", exception.Message));
        }

        foreach (var antagonistId in antagonistIds)
        {
            muscle.AddAntagonist(antagonistId, user);
        }

        return Result<MuscleEntity>.SuccessResult(await repository.CreateAsync(muscle, cancellationToken));
    }

    public async Task<Result<MuscleEntity>> Handle(UpdateMuscleCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("id", "Muscle id cannot be empty."));
        }

        if (request.Update.Name is { } name && (name.Trim().Length is < 2 or > 150))
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("name", "Name must contain between 2 and 150 characters."));
        }

        if (request.Update.BodySection is { } section && !Enum.IsDefined(section))
        {
            return Result<MuscleEntity>.Failure(ApplicationError.Validation("bodySection", "Unknown body section."));
        }

        var muscle = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (muscle is null)
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (!string.IsNullOrWhiteSpace(request.Update.Name) &&
            await repository.NameExistsAsync(request.Update.Name, request.Id, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Another muscle with this name already exists."));
        }

        if (request.AntagonistIds is { } antagonistIds)
        {
            if (antagonistIds.Any(id => id.Value == Guid.Empty))
            {
                return Result<MuscleEntity>.Failure(ApplicationError.Validation("antagonistIds", "Antagonist ids cannot contain empty values."));
            }

            if (antagonistIds.Contains(request.Id))
            {
                return Result<MuscleEntity>.Failure(ApplicationError.Validation("antagonistIds", "A muscle cannot be its own antagonist."));
            }

            if (!await repository.AllExistAsync(antagonistIds, cancellationToken))
            {
                return Result<MuscleEntity>.Failure(ApplicationError.Validation("antagonistIds", "One or more antagonist muscles were not found."));
            }
        }

        var user = await userService.GetCurrentUserAsync(cancellationToken);
        if (request.Functions is not null)
        {
            try
            {
                muscle.ReplaceFunctions(request.Functions, user);
            }
            catch (ArgumentException exception) when (exception.ParamName == "requestedFunctions")
            {
                return Result<MuscleEntity>.Failure(ApplicationError.Validation("functions", exception.Message));
            }
        }

        muscle.Update(new MuscleUpdate
        {
            Name = request.Update.Name,
            LatinName = request.Update.LatinName,
            LatinNameWasProvided = request.Update.LatinNameWasProvided,
            BodySection = request.Update.BodySection,
            DescriptionUpdate = request.Update.DescriptionUpdate,
            UpdatedBy = user
        });

        var antagonistsChanged = request.AntagonistIds is not null && muscle.ReplaceAntagonists(request.AntagonistIds, user);
        var updated = await repository.UpdateAsync(muscle, cancellationToken);
        if (antagonistsChanged)
        {
            // Newly added links may require loading the antagonist's display information.
            updated = (await repository.GetByIdAsync(request.Id, cancellationToken))!;
        }

        return Result<MuscleEntity>.SuccessResult(updated);
    }

    public async Task<Result<bool>> Handle(DeleteMuscleCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Muscle id cannot be empty."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var muscle = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (muscle is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Forbidden));
        }

        if (await repository.HasDependenciesAsync(request.Id, cancellationToken))
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Muscle is referenced by movements or antagonists and cannot be deleted."));
        }

        muscle.Delete(user);
        await repository.UpdateAsync(muscle, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }

    public async Task<Result<MuscleEntity>> Handle(AddMuscleAntagonistCommand request, CancellationToken cancellationToken)
    {
        var muscle = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (muscle is null)
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound, "Muscle was not found."));
        }

        if (!await repository.ExistsAsync(request.AntagonistId, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound, "Antagonist muscle was not found."));
        }

        muscle.AddAntagonist(request.AntagonistId);
        await repository.UpdateAsync(muscle, cancellationToken);
        return Result<MuscleEntity>.SuccessResult((await repository.GetByIdAsync(request.Id, cancellationToken))!);
    }

    public async Task<Result<MuscleEntity>> Handle(RemoveMuscleAntagonistCommand request, CancellationToken cancellationToken)
    {
        var muscle = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (muscle is null)
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        muscle.RemoveAntagonist(request.AntagonistId);
        return Result<MuscleEntity>.SuccessResult(await repository.UpdateAsync(muscle, cancellationToken));
    }

    public async Task<Result<MuscleEntity>> Handle(UpdateMuscleAntagonistsCommand request, CancellationToken cancellationToken)
    {
        if (!await repository.ExistsAsync(request.Id, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound, "Muscle was not found."));
        }

        if (!await repository.AllExistAsync(request.AntagonistIds, cancellationToken))
        {
            return Result<MuscleEntity>.Failure(new ApplicationError(ApplicationErrorKind.NotFound, "One or more antagonist muscles were not found."));
        }

        return Result<MuscleEntity>.SuccessResult(await repository.UpdateAntagonistsAsync(request.Id, request.AntagonistIds, cancellationToken));
    }
}
