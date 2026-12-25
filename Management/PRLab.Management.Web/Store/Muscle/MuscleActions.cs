using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Muscle;

public sealed record LoadMuscleAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMuscleSuccessAction(Guid RequestId, ImmutableArray<MuscleGetDTO> Muscles);

public sealed record LoadMuscleFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadMuscleDetailsAction(Guid MuscleId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadMuscleDetailsSuccessAction(Guid RequestId, MuscleGetDTO Muscle);

public sealed record LoadMuscleDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateMuscleAction(Guid RequestId, MusclePostDTO Muscle);

public sealed record UpdateMuscleAction(Guid RequestId, Guid MuscleId, MusclePutDTO Muscle);

public sealed record MuscleSubmissionSuccessAction(Guid RequestId, MuscleGetDTO Muscle);

public sealed record MuscleSubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record DeleteMuscleAction(Guid MuscleId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteMuscleSuccessAction(Guid RequestId, Guid MuscleId);
public sealed record DeleteMuscleFailureAction(Guid RequestId, Guid MuscleId, ApiErrorResult Error);


public sealed record MuscleImportCommittedAction;
