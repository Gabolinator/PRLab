using MediatR;
using PRLab.Domain.Model.Value.Identifier;
using EquipmentEntity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed record GetEquipmentQuery(EquipmentId EquipmentId) : IRequest<EquipmentEntity?>;

public sealed record ListEquipmentQuery : IRequest<IReadOnlyCollection<EquipmentEntity>>;
