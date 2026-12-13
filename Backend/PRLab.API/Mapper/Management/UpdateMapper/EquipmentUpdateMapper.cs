using PRLab.API.DTO.Management.Equipment;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Update;

namespace PRLab.API.Mapper.Management.UpdateMapper;

public static class EquipmentUpdateMapper
{
    public static EquipmentUpdate ToUpdate(EquipmentPutDTO payload, User? currentUser)
    {
        ArgumentNullException.ThrowIfNull(payload);

        return new EquipmentUpdate
        {
            Name = payload.Name,
            DescriptionUpdate = DescriptionUpdateMapper.ToUpdate(payload.Description),
            UpdatedBy = currentUser,
        };
    }
}