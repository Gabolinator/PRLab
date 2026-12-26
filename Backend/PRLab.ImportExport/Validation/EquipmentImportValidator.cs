using PRLab.Domain;
using PRLab.Domain.Model.Value.Enum.System;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.ImportExport.FromJson.Dtos;

namespace PRLab.ImportExport.Validation;

public static class EquipmentImportValidator
{
    public static void Validate(EquipmentImportJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

        AliasImportValidator.Validate(seedDto.Name, seedDto.Aliases);
        ValidateConfigurationTypes(seedDto);

        var ownerUserId = seedDto.OwnerUserId.HasValue
            ? UserId.FromGuid(seedDto.OwnerUserId.Value)
            : (UserId?)null;

        try
        {
            DomainGuard.NotEmptyName(
                seedDto.Name,
                nameof(seedDto.Name));

            DomainGuard.ValidOptionalId(
                seedDto.Id,
                nameof(seedDto.Id));

            DataAccessPolicy.ValidateOwnership(
                seedDto.Origin,
                ownerUserId);

            DataAccessPolicy.ValidateVisibility(
                seedDto.Origin,
                seedDto.VisibilityScope);
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Equipment seed '{seedDto.Name}' is invalid: {exception.Message}",
                exception);
        }

        ValidateSeedSpecificRules(seedDto);
    }

    private static void ValidateConfigurationTypes(EquipmentImportJsonDto seedDto)
    {
        var configurationTypes = seedDto.SupportedConfigurationTypes ?? [];
        if (configurationTypes.Any(type => !Enum.IsDefined(type)))
        {
            throw new InvalidOperationException($"Equipment seed '{seedDto.Name}' contains an unknown configuration type.");
        }

        if (configurationTypes.Distinct().Count() != configurationTypes.Count)
        {
            throw new InvalidOperationException($"Equipment seed '{seedDto.Name}' contains duplicate configuration types.");
        }
    }

    private static void ValidateSeedSpecificRules(EquipmentImportJsonDto seedDto)
    {
        if (seedDto.Id.HasValue &&
            seedDto.Origin != DataOrigin.BuiltIn)
        {
            throw new InvalidOperationException(
                $"Equipment seed '{seedDto.Name}' has a fixed Id but is not BuiltIn. " +
                "Only built-in seed data should use stable seed ids for now.");
        }
    }
}
