using MediatR;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Results;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Update;
using Category = PRLab.Domain.Model.Entity.MovementCategory;

namespace PRLab.Application.Features.MovementCategory;

public sealed class MovementCategoryRequestHandler(IMovementCategoryRepository repository, ICurrentUserService userService) :
    IRequestHandler<GetMovementCategoryQuery, Category?>,
    IRequestHandler<GetMovementCategoryByNameQuery, Category?>,
    IRequestHandler<ListMovementCategoriesQuery, IReadOnlyCollection<Category>>,
    IRequestHandler<CreateMovementCategoryCommand, Result<Category>>,
    IRequestHandler<UpdateMovementCategoryCommand, Result<Category>>,
    IRequestHandler<DeleteMovementCategoryCommand, Result<bool>>
{
    public Task<Category?> Handle(GetMovementCategoryQuery request, CancellationToken cancellationToken) =>
        repository.GetByIdAsync(request.Id, cancellationToken);

    public Task<Category?> Handle(GetMovementCategoryByNameQuery request, CancellationToken cancellationToken) =>
        repository.GetByNameAsync(request.Name, cancellationToken);

    public Task<IReadOnlyCollection<Category>> Handle(ListMovementCategoriesQuery request, CancellationToken cancellationToken) =>
        request.BaseCategory is { } category
            ? repository.ListByBaseCategoryAsync(category, cancellationToken)
            : repository.ListAsync(cancellationToken);

    public async Task<Result<Category>> Handle(CreateMovementCategoryCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return Result<Category>.Failure(ApplicationError.Validation("name", "Name is required."));
        }

        if (!Enum.IsDefined(request.BaseCategory))
        {
            return Result<Category>.Failure(ApplicationError.Validation("baseCategory", "Unknown base movement category."));
        }

        if (!Enum.IsDefined(request.Visibility))
        {
            return Result<Category>.Failure(ApplicationError.Validation("visibility", "Unknown visibility scope."));
        }

        if (await repository.NameExistsAsync(request.Name, null, cancellationToken))
        {
            return Result<Category>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "A movement category with this name already exists."));
        }

        var user = await userService.GetCurrentUserAsync(cancellationToken);
        if (user is null)
        {
            return Result<Category>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var category = Category.NewUserCreated(request.Name, request.BaseCategory,
            Description.New(request.DescriptionContent, request.DescriptionLanguage), user, request.Visibility);
        return Result<Category>.SuccessResult(await repository.CreateAsync(category, cancellationToken));
    }

    public async Task<Result<Category>> Handle(UpdateMovementCategoryCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<Category>.Failure(ApplicationError.Validation("id", "Movement category id cannot be empty."));
        }

        if (request.Update.Name is { } name && string.IsNullOrWhiteSpace(name))
        {
            return Result<Category>.Failure(ApplicationError.Validation("name", "Name is required when provided."));
        }

        if (request.Update.BaseMovementCategory is { } baseCategory && !Enum.IsDefined(baseCategory))
        {
            return Result<Category>.Failure(ApplicationError.Validation("baseMovementCategory", "Unknown base movement category."));
        }

        var category = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result<Category>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (request.Update.Name is { } requestedName && await repository.NameExistsAsync(requestedName, request.Id, cancellationToken))
        {
            return Result<Category>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Another movement category with this name already exists."));
        }

        // Preserve the existing update policy and resolve the audit identity on the server.
        var user = await userService.GetCurrentUserAsync(cancellationToken);
        category.Update(new MovementCategoryUpdate
        {
            Name = request.Update.Name,
            BaseMovementCategory = request.Update.BaseMovementCategory,
            Description = request.Update.Description,
            UpdatedBy = user
        });

        return Result<Category>.SuccessResult(await repository.UpdateAsync(category, cancellationToken));
    }

    public async Task<Result<bool>> Handle(DeleteMovementCategoryCommand request, CancellationToken cancellationToken)
    {
        if (request.Id.Value == Guid.Empty)
        {
            return Result<bool>.Failure(ApplicationError.Validation("id", "Movement category id cannot be empty."));
        }

        var user = userService.IsAuthenticated ? await userService.GetCurrentUserAsync(cancellationToken) : null;
        if (user is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Unauthorized));
        }

        var category = await repository.GetTrackedByIdAsync(request.Id, cancellationToken);
        if (category is null)
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.NotFound));
        }

        if (user.Role != UserRole.Admin && !category.Ownership.IsOwnedBy(user))
        {
            return Result<bool>.Failure(new ApplicationError(category.Visibility.IsVisibleToUser(user.Id)
                ? ApplicationErrorKind.Forbidden : ApplicationErrorKind.NotFound));
        }

        if (await repository.HasDependenciesAsync(request.Id, cancellationToken))
        {
            return Result<bool>.Failure(new ApplicationError(ApplicationErrorKind.Conflict, "Movement category is referenced by movements and cannot be deleted."));
        }

        ((IAudited)category).MarkDeleted(user);
        await repository.UpdateAsync(category, cancellationToken);
        return Result<bool>.SuccessResult(true);
    }
}
