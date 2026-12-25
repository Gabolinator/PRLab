using System.Collections.Immutable;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Equipment;

public sealed record LoadEquipmentAction
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadEquipmentSuccessAction(Guid RequestId, ImmutableArray<EquipmentGetDTO> Equipments);

public sealed record LoadEquipmentFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record LoadEquipmentDetailsAction(Guid EquipmentId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record LoadEquipmentDetailsSuccessAction(Guid RequestId, EquipmentGetDTO Equipment);

public sealed record LoadEquipmentDetailsFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record CreateEquipmentAction(Guid RequestId, EquipmentPostDTO Equipment);

public sealed record UpdateEquipmentAction(Guid RequestId, Guid EquipmentId, EquipmentPutDTO Equipment);

public sealed record EquipmentSubmissionSuccessAction(Guid RequestId, EquipmentGetDTO Equipment);

public sealed record EquipmentSubmissionFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed record ChangeEquipmentVisibilityAction(Guid EquipmentId, VisibilityScope Visibility)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}

public sealed record ChangeEquipmentVisibilitySuccessAction(Guid RequestId, Guid EquipmentId, VisibilityScope Visibility);

public sealed record ChangeEquipmentVisibilityFailureAction(Guid RequestId, Guid EquipmentId, ApiErrorResult Error);

public sealed record DeleteEquipmentAction(Guid EquipmentId)
{
    public Guid RequestId { get; } = Guid.NewGuid();
}
public sealed record DeleteEquipmentSuccessAction(Guid RequestId, Guid EquipmentId);
public sealed record DeleteEquipmentFailureAction(Guid RequestId, Guid EquipmentId, ApiErrorResult Error);

public sealed record EquipmentImportCommittedAction;
