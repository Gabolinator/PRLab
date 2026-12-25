using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.MovementCategory;

public sealed record MovementCategoryImportCommittedAction;

public sealed record LoadMovementCategoryAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMovementCategorySuccessAction(Guid RequestId, ImmutableArray<MovementCategoryGetDTO> MovementCategories);

public sealed record LoadMovementCategoryFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadMovementCategoryDetailsAction(Guid MovementCategoryId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMovementCategoryDetailsSuccessAction(Guid RequestId, MovementCategoryGetDTO MovementCategory);

public sealed record LoadMovementCategoryDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateMovementCategoryAction(Guid RequestId, MovementCategoryPostDTO MovementCategory);

public sealed record UpdateMovementCategoryAction(Guid RequestId, Guid MovementCategoryId, MovementCategoryPutDTO MovementCategory);

public sealed record MovementCategorySubmissionSuccessAction(Guid RequestId, MovementCategoryGetDTO MovementCategory);

public sealed record MovementCategorySubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record ChangeMovementCategoryVisibilityAction(Guid MovementCategoryId, VisibilityScope Visibility)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeMovementCategoryVisibilitySuccessAction(Guid RequestId, Guid MovementCategoryId, VisibilityScope Visibility);

public sealed record ChangeMovementCategoryVisibilityFailureAction(Guid RequestId, Guid MovementCategoryId, ApiErrorResult Error);

public sealed record DeleteMovementCategoryAction(Guid MovementCategoryId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteMovementCategorySuccessAction(Guid RequestId, Guid MovementCategoryId);
public sealed record DeleteMovementCategoryFailureAction(Guid RequestId, Guid MovementCategoryId, ApiErrorResult Error);
