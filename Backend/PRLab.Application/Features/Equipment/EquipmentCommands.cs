using MediatR;
using PRLab.Application.Results;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;
using EquipmentEntity = PRLab.Domain.Model.Entity.Equipment;

namespace PRLab.Application.Features.Equipment;

public sealed record CreateEquipmentCommand(
    string Name,
    string? DescriptionContent = null,
    LocalizationHelper.Language? DescriptionLanguage = null,
    VisibilityScope? VisibilityScope = null,
    IReadOnlyCollection<string>? Aliases = null) : IRequest<Result<EquipmentEntity>>;

public sealed record UpdateEquipmentCommand(
    EquipmentId EquipmentId,
    EquipmentUpdate Update) : IRequest<Result<EquipmentEntity>>;

public sealed record DeleteEquipmentCommand(EquipmentId EquipmentId) : IRequest<Result<bool>>;
