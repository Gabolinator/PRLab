using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Common.Formatting;

internal static class PrescriptionLookup
{
    public static string EquipmentName(IEnumerable<EquipmentGetDTO> equipment, Guid id)
    {
        var name = equipment.FirstOrDefault(item => item.Id == id)?.Name;
        return string.IsNullOrWhiteSpace(name) ? id.ToString() : name;
    }

    public static string PositionName(IEnumerable<MovementGetDTO> movements, Guid? movementId, Guid id)
    {
        var movement = movements.FirstOrDefault(item => item.Id == movementId);
        var name = movement?.ExecutionPositions?.FirstOrDefault(position => position.Id == id)?.Name;
        return string.IsNullOrWhiteSpace(name) ? id.ToString() : name;
    }
}
