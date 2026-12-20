using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Models.Forms.Movement;

public sealed record MovementEquipmentFormModel
{
    public Guid Key { get; init; } = Guid.NewGuid();
    public string GroupKey { get; set; } = string.Empty;
    public EquipmentRequirementKind Kind { get; set; } = EquipmentRequirementKind.RequiredGroup;
    public List<MovementReference> Equipment { get; set; } = [];

    public MovementEquipmentFormModel Copy() => this with { Equipment = [..Equipment] };
}
